using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HealthFiles
{
    /// <summary>
    /// Physical 3D ATX PC Tower Rear Motherboard I/O, GPU & PSU Panel (100% 3D in-world).
    /// Clicking 'desk_pc_tower' swings the camera cleanly to the rear of the PC Tower ('PCBack' viewpoint):
    /// - Matte gunmetal ATX rear chassis + spinning 120mm exhaust fan + cable management clip
    /// - RJ-45 Ethernet (ETH0) Cat6 cable (unplug physically to break Wave 3 C2 Network Lock!)
    /// - GPU DisplayPort/HDMI cable (unplug -> 3D Monitor shows NO SIGNAL)
    /// - USB-1 DHIO Crypto Token (required for stamping audits)
    /// - USB-2 Rogue BadUSB Dongle (Wave 3 anomaly — click to confiscate!)
    /// - 3.5mm 3-Jack Audio panel (physical Mute/Unmute toggle)
    /// - PSU Master Switch [I/O] & Power Cord (Hard Reboot clears transient pop-ups)
    /// Unplugged cables smoothly pull out & drop below the desk; clicking the empty socket flies them back in.
    /// </summary>
    public class Case01HardwarePanel : MonoBehaviour
    {
        public static Case01HardwarePanel Instance { get; private set; }

        public bool IsOpen { get; private set; }
        public bool IsRebooting => isRebooting;
        public bool IsPoweringOn => isPoweringOn;
        public event Action<bool> OnHardwarePanelVisibilityChanged;

        private GameObject pcTower;
        private Collider towerOuterCollider;
        private InteractableObject towerInteractable;
        private Renderer towerPowerLedRenderer;
        private GameObject rearAssemblyRoot;
        private Light rearInspectionLight;
        private Transform fanBladesTransform;
        private Transform cableClipTransform;

        // Animated 3D plug transforms, pull/drop states (1 = plugged, 0 = stowed below desk) & cables
        private Transform lanPlugTransform;
        private Vector3 lanPlugInLocalPos;
        private float lanAnimT = 1f;
        private LineRenderer lanCableLine;
        private Transform lanCableAnchor;
        private Renderer lanLinkLed;
        private Renderer lanActLed;
        private Renderer lanC2AlertLed;
        private InteractableObject lanInteractable;

        private Transform hdmiPlugTransform;
        private Vector3 hdmiPlugInLocalPos;
        private float hdmiAnimT = 1f;
        private LineRenderer hdmiCableLine;
        private Transform hdmiCableAnchor;
        private InteractableObject hdmiInteractable;

        private Transform cryptoPlugTransform;
        private Vector3 cryptoPlugInLocalPos;
        private float cryptoAnimT = 1f;
        private Renderer cryptoLed;
        private InteractableObject cryptoInteractable;

        private GameObject rogueUsbObj;
        private Transform roguePlugTransform;
        private Vector3 roguePlugInLocalPos;
        private float rogueAnimT = 1f;
        private Renderer rogueUsbLed;

        private Transform audioPlugTransform;
        private Vector3 audioPlugInLocalPos;
        private float audioAnimT = 1f;
        private LineRenderer audioCableLine;
        private Transform audioCableAnchor;
        private InteractableObject audioInteractable;

        private Transform psuRockerTransform;
        private Transform psuPlugTransform;
        private Vector3 psuPlugInLocalPos;
        private float psuAnimT = 1f;
        private LineRenderer psuCableLine;
        private Transform psuCableAnchor;
        private InteractableObject psuInteractable;

        private Vector3 bundleDropWorldPos;
        private readonly List<Material> runtimeMaterials = new List<Material>();
        private float blinkTimer;
        private float currentFanSpeed = 320f;
        private bool isRebooting;
        private bool isPoweringOn;
        private bool assemblyBuilt;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            pcTower = GameObject.Find("PCTower");
            if (pcTower != null)
            {
                EnsureTowerFrontAligned(pcTower);
                towerOuterCollider = pcTower.GetComponent<Collider>();
                towerInteractable = pcTower.GetComponent<InteractableObject>();

                GameObject led = GameObject.Find("PC_PowerLED");
                if (led != null)
                {
                    towerPowerLedRenderer = led.GetComponent<Renderer>();
                    Vector3 lp = led.transform.localPosition;
                    led.transform.localPosition = new Vector3(0.224f, lp.y, lp.z);
                }

                BuildRear3DAssembly();

                if (Case01ShiftManager.Instance != null)
                {
                    if (!Case01ShiftManager.Instance.IsPcPoweredOn)
                    {
                        psuAnimT = 0f;
                        currentFanSpeed = 0f;
                    }
                    rogueAnimT = Case01ShiftManager.Instance.IsRogueUsbPresent ? 1f : 0f;
                }
            }

            if (Case01ShiftManager.Instance != null)
            {
                Case01ShiftManager.Instance.OnHardwareStateChanged += RefreshAll;
                Case01ShiftManager.Instance.OnShiftStateChanged += RefreshAll;
            }
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.OnAudioSettingsChanged += RefreshAll;
            }
            RefreshAll();
        }

        private void OnDestroy()
        {
            if (Case01ShiftManager.Instance != null)
            {
                Case01ShiftManager.Instance.OnHardwareStateChanged -= RefreshAll;
                Case01ShiftManager.Instance.OnShiftStateChanged -= RefreshAll;
            }
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.OnAudioSettingsChanged -= RefreshAll;
            }
            foreach (Material m in runtimeMaterials)
            {
                if (m != null) Destroy(m);
            }
            runtimeMaterials.Clear();
        }

        private void Update()
        {
            blinkTimer += Time.unscaledDeltaTime;
            Update3DTowerLed();

            if (!assemblyBuilt) return;

            var sm = Case01ShiftManager.Instance;
            bool pcPowered = sm == null || sm.IsPcPoweredOn;
            bool lanOn = sm == null || sm.IsLanConnected;
            bool hdmiOn = sm == null || sm.IsDisplayCableConnected;
            bool cryptoOn = sm == null || sm.IsCryptoKeyPlugged;
            bool rogueOn = sm != null && sm.IsRogueUsbPresent;
            bool c2Locked = sm != null && sm.IsC2NetworkLocked;
            bool audioOn = SoundManager.Instance == null || !SoundManager.Instance.IsMuted;

            float dt = Time.unscaledDeltaTime;

            // Smooth spin-up/down of rear 120mm exhaust fan
            float targetFanSpeed = (pcPowered && !isRebooting) ? 320f : 0f;
            currentFanSpeed = Mathf.MoveTowards(currentFanSpeed, targetFanSpeed, dt * 260f);
            if (fanBladesTransform != null && currentFanSpeed > 0.5f)
            {
                fanBladesTransform.Rotate(Vector3.right, currentFanSpeed * dt, Space.Self);
            }

            // Distinct parallel cable lanes curving OUT past the back desk edge (x = -0.24) before dropping down (zero desk clipping!)
            // Looking at rear face (-X -> +X): +Z is LEFT, -Z is RIGHT.
            Transform rt = rearAssemblyRoot.transform;
            Vector3 lanGuide   = rt.TransformPoint(new Vector3(-0.145f, 0.080f, -0.105f)); // sweeps cleanly outside right edge of I/O!
            Vector3 lanDrop    = rt.TransformPoint(new Vector3(-0.245f, -0.24f, -0.095f));
            Vector3 audioGuide = rt.TransformPoint(new Vector3(-0.140f, 0.055f, -0.068f)); // stays neatly right of PSU cord
            Vector3 audioDrop  = rt.TransformPoint(new Vector3(-0.240f, -0.24f, -0.064f));
            Vector3 hdmiGuide  = rt.TransformPoint(new Vector3(-0.140f, 0.055f,  0.008f)); // clean center-left lane
            Vector3 hdmiDrop   = rt.TransformPoint(new Vector3(-0.240f, -0.24f,  0.004f));
            Vector3 psuGuide   = rt.TransformPoint(new Vector3(-0.145f, 0.025f, -0.042f)); // clears desk surface before dropping!
            Vector3 psuDrop    = rt.TransformPoint(new Vector3(-0.245f, -0.24f, -0.036f));

            // 2-stage realistic pull-out -> drop-down / fly-in -> plug-in animation for every removable cable/dongle
            lanAnimT = Mathf.MoveTowards(lanAnimT, lanOn ? 1f : 0f, dt * 2.8f);
            AnimateRemovablePlug(lanPlugTransform, lanPlugInLocalPos, lanAnimT, lanCableLine, lanCableAnchor, lanGuide, lanDrop);

            hdmiAnimT = Mathf.MoveTowards(hdmiAnimT, hdmiOn ? 1f : 0f, dt * 2.8f);
            AnimateRemovablePlug(hdmiPlugTransform, hdmiPlugInLocalPos, hdmiAnimT, hdmiCableLine, hdmiCableAnchor, hdmiGuide, hdmiDrop);

            cryptoAnimT = Mathf.MoveTowards(cryptoAnimT, cryptoOn ? 1f : 0f, dt * 3.1f);
            AnimateRemovablePlug(cryptoPlugTransform, cryptoPlugInLocalPos, cryptoAnimT, null, null, Vector3.zero, Vector3.zero);

            rogueAnimT = Mathf.MoveTowards(rogueAnimT, rogueOn ? 1f : 0f, dt * 3.1f);
            AnimateRemovablePlug(roguePlugTransform, roguePlugInLocalPos, rogueAnimT, null, null, Vector3.zero, Vector3.zero);

            audioAnimT = Mathf.MoveTowards(audioAnimT, audioOn ? 1f : 0f, dt * 3.0f);
            AnimateRemovablePlug(audioPlugTransform, audioPlugInLocalPos, audioAnimT, audioCableLine, audioCableAnchor, audioGuide, audioDrop);

            psuAnimT = Mathf.MoveTowards(psuAnimT, pcPowered ? 1f : 0f, dt * 2.4f);
            AnimateRemovablePlug(psuPlugTransform, psuPlugInLocalPos, psuAnimT, psuCableLine, psuCableAnchor, psuGuide, psuDrop);

            if (psuRockerTransform != null)
            {
                Quaternion targetRot = Quaternion.Euler(0f, 0f, (!pcPowered || isRebooting) ? -22f : 18f);
                psuRockerTransform.localRotation = Quaternion.Slerp(psuRockerTransform.localRotation, targetRot, dt * 12f);
            }

            // Live subtle port LEDs
            bool blink = Mathf.FloorToInt(blinkTimer * 5f) % 2 == 0;
            bool slowPulse = Mathf.Sin(blinkTimer * 3.2f) > 0f;
            if (lanActLed != null)
            {
                bool activeLan = pcPowered && lanOn && !isRebooting;
                SetEmissive(lanActLed, activeLan
                    ? (blink ? new Color(0.95f, 0.72f, 0.16f) : new Color(0.20f, 0.16f, 0.06f))
                    : new Color(0.12f, 0.13f, 0.15f), activeLan && blink ? 1.0f : 0f);
            }
            if (lanC2AlertLed != null)
            {
                lanC2AlertLed.gameObject.SetActive(pcPowered && c2Locked && lanOn);
                if (pcPowered && c2Locked && lanOn)
                {
                    SetEmissive(lanC2AlertLed, slowPulse ? new Color(0.95f, 0.18f, 0.18f) : new Color(0.40f, 0.06f, 0.06f), slowPulse ? 1.5f : 0.25f);
                }
            }
            if (rogueUsbLed != null && rogueOn)
            {
                SetEmissive(rogueUsbLed, pcPowered && blink ? new Color(0.96f, 0.18f, 0.18f) : new Color(0.26f, 0.05f, 0.05f), pcPowered && blink ? 1.4f : 0.2f);
            }

            if (!IsOpen || isRebooting || isPoweringOn) return;

            bool esc = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) esc = true;
#else
            if (Input.GetKeyDown(KeyCode.Escape)) esc = true;
#endif
            if (esc)
            {
                Case01DesktopOS.LastEscapeConsumedFrame = Time.frameCount;
                ClosePanel();
            }
        }

        private static void AnimateRemovablePlug(
            Transform plugTf, Vector3 inLocalPos, float t,
            LineRenderer cableLine, Transform cableAnchor,
            Vector3 clipWorld, Vector3 dropWorld)
        {
            if (plugTf == null) return;

            bool visible = t > 0.02f;
            if (plugTf.gameObject.activeSelf != visible)
            {
                plugTf.gameObject.SetActive(visible);
            }
            if (!visible) return;

            // Smooth 2-phase motion:
            // [1.0 -> 0.60]: pull straight back out of socket (-X by 4.8cm)
            // [0.60 -> 0.0]: drop smoothly down below the desk out of camera view
            Vector3 pulledPos = inLocalPos + new Vector3(-0.048f, 0f, 0f);
            Vector3 stowedPos = inLocalPos + new Vector3(-0.16f, -0.44f, 0f);

            if (t >= 0.60f)
            {
                float u = Mathf.SmoothStep(0f, 1f, (t - 0.60f) / 0.40f);
                plugTf.localPosition = Vector3.Lerp(pulledPos, inLocalPos, u);
                plugTf.localRotation = Quaternion.identity;
            }
            else
            {
                float u = Mathf.SmoothStep(0f, 1f, t / 0.60f);
                plugTf.localPosition = Vector3.Lerp(stowedPos, pulledPos, u);
                plugTf.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(26f, 0f, u));
            }

            if (cableLine != null && cableAnchor != null)
            {
                UpdateBundledCableCurve(cableLine, cableAnchor, clipWorld, dropWorld);
            }
        }

        private void Update3DTowerLed()
        {
            if (towerPowerLedRenderer == null) return;
            var sm = Case01ShiftManager.Instance;
            bool pcPowered = sm == null || sm.IsPcPoweredOn;
            bool pcBooting = sm != null && sm.IsPcBooting;

            if (!pcPowered || isRebooting)
            {
                SetEmissive(towerPowerLedRenderer, new Color(0.10f, 0.11f, 0.13f), 0f);
                return;
            }

            if (pcBooting)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(blinkTimer * 5f);
                Color bootCol = Color.Lerp(new Color(0.08f, 0.36f, 0.52f), new Color(0.22f, 0.85f, 1.00f), pulse);
                SetEmissive(towerPowerLedRenderer, bootCol, Mathf.Lerp(0.45f, 1.45f, pulse));
                return;
            }

            Color ledCol = new Color(0.22f, 0.96f, 0.42f);
            if (sm != null)
            {
                bool blink = Mathf.FloorToInt(blinkTimer * 3f) % 2 == 0;
                if (sm.IsC2NetworkLocked || sm.IsRogueUsbPresent)
                    ledCol = blink ? new Color(1f, 0.20f, 0.20f) : new Color(0.32f, 0.06f, 0.06f);
                else if (!sm.IsLanConnected)
                    ledCol = new Color(0.96f, 0.68f, 0.14f);
            }

            SetEmissive(towerPowerLedRenderer, ledCol, 1.35f);
        }

        public void OpenPanel()
        {
            if (IsOpen || isRebooting || isPoweringOn) return;
            if (Case01DesktopOS.Instance != null && (Case01DesktopOS.Instance.IsOpen || Case01DesktopOS.Instance.IsTransitioning)) return;
            if (!assemblyBuilt || CameraViewpointController.Instance == null) return;

            IsOpen = true;
            if (towerOuterCollider != null) towerOuterCollider.enabled = false;
            if (rearInspectionLight != null) rearInspectionLight.enabled = true;
            SoundManager.Instance?.Play("ui_click", 0.55f);

            CameraViewpointController.Instance.MoveToViewpoint("PCBack");
            OnHardwarePanelVisibilityChanged?.Invoke(true);

            var sm = Case01ShiftManager.Instance;
            if (sm != null && !sm.IsPcPoweredOn)
            {
                MissionManager.Instance?.NotifyStatus("PC Rear I/O: Power cord is unplugged! Click the bottom PSU module to plug it in & switch power [I] ON.");
            }
            else if (sm != null && sm.IsC2NetworkLocked)
            {
                MissionManager.Instance?.NotifyStatus("C2 Lock Active! Click the blue RJ-45 LAN cable behind the PC Tower to unplug it.");
            }
            else if (sm != null && sm.IsRogueUsbPresent)
            {
                MissionManager.Instance?.NotifyStatus("Inspecting Rear I/O: Spot the blinking red BadUSB dongle in USB-2 and click to confiscate!");
            }
            else
            {
                MissionManager.Instance?.NotifyStatus("PC Rear I/O Panel — Hover any port to inspect, click to unplug/reconnect ([Esc] to return).");
            }
            RefreshAll();
        }

        public void ClosePanel()
        {
            if (!IsOpen || isRebooting || isPoweringOn) return;
            NotifyExitedPCBackView();
            SoundManager.Instance?.Play("ui_click", 0.45f);
            if (CameraViewpointController.Instance != null && CameraViewpointController.Instance.CurrentViewpointId == "PCBack")
            {
                CameraViewpointController.Instance.MoveToViewpoint("Desk");
            }
            WorldSpaceMonitorOS.Instance?.RefreshLiveMirror();
        }

        public void NotifyExitedPCBackView()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (towerOuterCollider != null) towerOuterCollider.enabled = true;
            if (rearInspectionLight != null) rearInspectionLight.enabled = false;
            OnHardwarePanelVisibilityChanged?.Invoke(false);
            WorldSpaceMonitorOS.Instance?.RefreshLiveMirror();
        }

        public void HandleRearInteractable(string id)
        {
            if (isRebooting || isPoweringOn) return;
            switch (id)
            {
                case "pc_rear_lan": ToggleLanCable(); break;
                case "pc_rear_hdmi": ToggleDisplayCable(); break;
                case "pc_rear_crypto_usb": ToggleCryptoUsb(); break;
                case "pc_rear_rogue_usb": ConfiscateRogueUsb(); break;
                case "pc_rear_audio": ToggleAudioJack(); break;
                case "pc_rear_psu": HandlePsuClicked(); break;
            }
        }

        public void RefreshAll()
        {
            if (!assemblyBuilt) return;
            var sm = Case01ShiftManager.Instance;
            bool pcPowered = sm == null || sm.IsPcPoweredOn;
            bool pcBooting = sm != null && sm.IsPcBooting;
            bool lanOn = sm == null || sm.IsLanConnected;
            bool hdmiOn = sm == null || sm.IsDisplayCableConnected;
            bool cryptoOn = sm == null || sm.IsCryptoKeyPlugged;
            bool rogueOn = sm != null && sm.IsRogueUsbPresent;
            bool audioOn = SoundManager.Instance == null || !SoundManager.Instance.IsMuted;

            if (towerInteractable != null)
            {
                towerInteractable.displayLabel = !pcPowered
                    ? "PC Tower (Powered OFF — Click to Plug In PSU Cord)"
                    : (pcBooting
                        ? "PC Tower (Booting HealthOS 26.2...)"
                        : "Workstation PC Tower (Inspect Rear I/O & Cables)");
            }

            if (lanLinkLed != null)
            {
                bool linkGlow = pcPowered && lanOn;
                SetEmissive(lanLinkLed, linkGlow ? new Color(0.20f, 0.90f, 0.46f) : new Color(0.12f, 0.13f, 0.16f), linkGlow ? 1.1f : 0f);
            }
            if (lanInteractable != null)
                lanInteractable.displayLabel = lanOn
                    ? "ETH0 (LAN) — Connected (Click to Unplug Cable)"
                    : "ETH0 (LAN) — Empty Socket (Click to Plug Cable Back In)";

            if (hdmiInteractable != null)
                hdmiInteractable.displayLabel = hdmiOn
                    ? "GPU HDMI — Monitor Connected (Click to Unplug Cable)"
                    : "GPU HDMI — Empty Socket (Click to Plug Cable Back In)";

            if (cryptoLed != null)
            {
                bool cryptoGlow = pcPowered && cryptoOn;
                SetEmissive(cryptoLed, cryptoGlow ? new Color(0.22f, 0.90f, 0.54f) : new Color(0.14f, 0.16f, 0.18f), cryptoGlow ? 1.0f : 0f);
            }
            if (cryptoInteractable != null)
                cryptoInteractable.displayLabel = cryptoOn
                    ? "USB-1 — DHIO Crypto Token Inserted (Click to Remove)"
                    : "USB-1 — Empty Slot (Click to Re-Insert Crypto Token)";

            if (rogueUsbObj != null && roguePlugTransform == null) rogueUsbObj.SetActive(rogueOn);

            if (audioInteractable != null)
                audioInteractable.displayLabel = audioOn
                    ? "3.5mm Audio Out — Connected (Click to Unplug / Mute)"
                    : "3.5mm Audio Out — Empty Jack (Click to Plug Back In)";

            if (psuInteractable != null)
            {
                psuInteractable.displayLabel = !pcPowered
                    ? "PSU Power Socket [O] — Unplugged! Click to Plug Power Cord & Turn ON"
                    : (pcBooting
                        ? "PSU Power [I] — Booting HealthOS 26.2..."
                        : "PSU Master Switch [I / O] — Click for Hard Reboot (+4s)");
            }
        }

        private void ToggleLanCable()
        {
            var sm = Case01ShiftManager.Instance;
            if (sm == null) return;
            bool next = !sm.IsLanConnected;
            sm.SetLanConnected(next);
            if (next) Case01AudioSynth.Instance?.PlayCablePlug();
            else Case01AudioSynth.Instance?.PlayCableUnplug();
            MissionManager.Instance?.NotifyStatus(next
                ? "RJ-45 LAN cable plugged back into ETH0 — network link restored."
                : "RJ-45 LAN cable unplugged — Workstation-12 is physically air-gapped.");
            RefreshAll();
            WorldSpaceMonitorOS.Instance?.RefreshLiveMirror();
        }

        private void ToggleDisplayCable()
        {
            var sm = Case01ShiftManager.Instance;
            if (sm == null) return;
            bool next = !sm.IsDisplayCableConnected;
            sm.SetDisplayCableConnected(next);
            if (next) Case01AudioSynth.Instance?.PlayCablePlug();
            else Case01AudioSynth.Instance?.PlayCableUnplug();
            MissionManager.Instance?.NotifyStatus(next
                ? "HDMI cable plugged back into GPU — Monitor signal restored."
                : "HDMI cable unplugged — Monitor now displays NO SIGNAL!");
            RefreshAll();
            WorldSpaceMonitorOS.Instance?.RefreshLiveMirror();
        }

        private void ToggleCryptoUsb()
        {
            var sm = Case01ShiftManager.Instance;
            if (sm == null) return;
            bool next = !sm.IsCryptoKeyPlugged;
            sm.SetCryptoKeyPlugged(next);
            Case01AudioSynth.Instance?.PlayUsbEvent(next);
            MissionManager.Instance?.NotifyStatus(next
                ? "DHIO Crypto Token re-inserted into USB-1 (Ready to stamp audits)."
                : "Removed DHIO Crypto Token from USB-1 (Required to stamp official audits!).");
            RefreshAll();
        }

        private void ConfiscateRogueUsb()
        {
            var sm = Case01ShiftManager.Instance;
            if (sm == null || !sm.RemoveRogueUsb()) return;
            Case01AudioSynth.Instance?.PlayUsbEvent(false);
            Case01AudioSynth.Instance?.PlayFirewallPurge();
            MissionManager.Instance?.NotifyStatus("Removed Unknown USB Device from USB-2! Sabotage neutralized — pop-up rate cut by 50% (+10 Privacy DHLI)!");
            RefreshAll();
        }

        private void ToggleAudioJack()
        {
            SoundManager.Instance?.ToggleMute();
            bool muted = SoundManager.Instance != null && SoundManager.Instance.IsMuted;
            if (!muted) Case01AudioSynth.Instance?.PlayCablePlug();
            else Case01AudioSynth.Instance?.PlayCableUnplug();
            MissionManager.Instance?.NotifyStatus(muted
                ? "3.5mm Audio cable unplugged — Workstation audio muted."
                : "3.5mm Audio cable plugged back in — Workstation audio restored.");
            RefreshAll();
        }

        private void HandlePsuClicked()
        {
            if (isRebooting || isPoweringOn) return;
            var sm = Case01ShiftManager.Instance;
            if (sm != null && !sm.IsPcPoweredOn)
            {
                StartCoroutine(ColdPowerOnRoutine());
                return;
            }
            if (sm != null && sm.IsPcBooting)
            {
                MissionManager.Instance?.NotifyStatus("Workstation-12 is booting HealthOS 26.2 — please wait!");
                return;
            }
            TriggerHardReboot();
        }

        private IEnumerator ColdPowerOnRoutine()
        {
            isPoweringOn = true;
            var sm = Case01ShiftManager.Instance;
            sm?.SetPcPoweredOn(true);
            Case01AudioSynth.Instance?.PlayCablePlug();
            yield return new WaitForSecondsRealtime(0.38f);

            Case01AudioSynth.Instance?.PlayPcPowerOn();
            MissionManager.Instance?.NotifyStatus("Power cord plugged in & PSU switched ON [I] — Workstation-12 booting up!");
            RefreshAll();
            yield return new WaitForSecondsRealtime(0.65f);

            isPoweringOn = false;
            if (IsOpen) ClosePanel();
            Day1IntroController.Instance?.OnPcPoweredOnFromRear();
        }

        private void TriggerHardReboot()
        {
            if (isRebooting) return;
            StartCoroutine(HardRebootRoutine());
        }

        private IEnumerator HardRebootRoutine()
        {
            isRebooting = true;
            Case01AudioSynth.Instance?.PlayCableUnplug();
            WorldSpaceMonitorOS.Instance?.SetPowerBootVisual(MonitorPowerVisual.PoweredOff, 0f, "", "", 1f);
            MissionManager.Instance?.NotifyStatus("PSU Master Switch [O] — Cutting power for Hard Reboot (+4s)...");
            yield return new WaitForSecondsRealtime(0.85f);

            Case01ThreatController.Instance?.ClearPopupsOnly();
            Case01ShiftManager.Instance?.AddClockPenaltySeconds(4f);
            Case01AudioSynth.Instance?.PlayPcPowerOn();
            isRebooting = false;
            if (IsOpen) ClosePanel();
            RefreshAll();

            if (Day1IntroController.Instance != null)
            {
                Day1IntroController.Instance.PlayWarmRebootSequence();
            }
            else
            {
                WorldSpaceMonitorOS.Instance?.RefreshLiveMirror();
                MissionManager.Instance?.NotifyStatus("BIOS POST complete — Transient adware pop-ups cleared.");
            }
        }

        // ================= SHARED ORIENTATION & 3D ATX REAR BUILDER =================

        /// <summary>
        /// Preserves the user's saved PC Tower mesh orientation in OfficeScene.unity (no automatic flipping).
        /// </summary>
        public static void EnsureTowerFrontAligned(GameObject tower)
        {
            // Intentionally left as a no-op so manual scene orientation edits on PCTower are always respected.
        }

        /// <summary>
        /// Builds the exact visual ATX rear panel directly in Edit Mode so Scene View matches Play Mode 1:1.
        /// </summary>
        public static void BuildEditorPreviewOnTower(GameObject tower)
        {
            if (tower == null) return;
            EnsureTowerFrontAligned(tower);

            Transform led = tower.transform.Find("PC_PowerLED");
            if (led != null)
            {
                Vector3 lp = led.localPosition;
                led.localPosition = new Vector3(0.224f, lp.y, lp.z);
            }

            // Build using a temporary helper call into the same layout builder
            GameObject tempHost = new GameObject("__TempRearBuilder");
            tempHost.hideFlags = HideFlags.HideAndDontSave;
            Case01HardwarePanel builder = tempHost.AddComponent<Case01HardwarePanel>();
            builder.pcTower = tower;
            builder.BuildRear3DAssembly(isEditorPreview: true);
            builder.runtimeMaterials.Clear(); // keep materials alive on preview meshes
            DestroyImmediate(tempHost);
        }

        private void BuildRear3DAssembly(bool isEditorPreview = false)
        {
            // Clean any prior Edit-Mode preview so Play Mode starts 100% fresh with live references
            Transform oldRear = pcTower.transform.Find("PC_RearHardwareAssembly");
            if (oldRear != null)
            {
                if (isEditorPreview) DestroyImmediate(oldRear.gameObject);
                else Destroy(oldRear.gameObject);
            }
            Transform oldVp = pcTower.transform.Find("VP_PCBack");
            if (oldVp != null)
            {
                if (isEditorPreview) DestroyImmediate(oldVp.gameObject);
                else Destroy(oldVp.gameObject);
            }

            BoxCollider bc = pcTower.GetComponent<BoxCollider>();
            Bounds lb = bc != null
                ? new Bounds(bc.center, bc.size)
                : new Bounds(new Vector3(0f, 0.204f, 0f), new Vector3(0.456f, 0.408f, 0.225f));

            float rearX = lb.min.x + 0.012f; // flush against the matte rear face of the PC chassis
            float minY = lb.min.y;
            float sizeY = Mathf.Max(0.36f, lb.size.y);
            float centerZ = lb.center.z;
            float sizeZ = Mathf.Max(0.19f, lb.size.z - 0.018f);

            rearAssemblyRoot = new GameObject("PC_RearHardwareAssembly");
            rearAssemblyRoot.transform.SetParent(pcTower.transform, false);
            rearAssemblyRoot.transform.localPosition = new Vector3(rearX, minY, centerZ);

            // Clean downward bundle target just behind & below the back edge of the walnut desk
            bundleDropWorldPos = pcTower.transform.TransformPoint(new Vector3(rearX - 0.11f, -0.26f, centerZ - 0.01f));

            // Matte anodized ATX palette (low smoothness so room/sun light NEVER blows out text!)
            Color chassisMatte   = new Color(0.10f, 0.11f, 0.13f);
            Color ioShieldDark   = new Color(0.18f, 0.20f, 0.23f);
            Color socketCavity   = new Color(0.05f, 0.055f, 0.065f);
            Color metalRim       = new Color(0.34f, 0.36f, 0.40f);
            Color gpuBracket     = new Color(0.24f, 0.26f, 0.30f);
            Color screwSteel     = new Color(0.44f, 0.46f, 0.50f);
            Color cat6Blue       = new Color(0.15f, 0.42f, 0.76f);
            Color cableCharcoal  = new Color(0.12f, 0.13f, 0.15f);
            Color usbTeal        = new Color(0.10f, 0.46f, 0.48f);
            Color rogueRed       = new Color(0.70f, 0.14f, 0.16f);
            Color audioGreen     = new Color(0.24f, 0.64f, 0.26f);
            Color audioPink      = new Color(0.74f, 0.34f, 0.44f);
            Color audioBlue      = new Color(0.24f, 0.46f, 0.72f);

            // 1. Matte Charcoal ATX Rear Backplate + Subtle Beveled Trim Frame + 4 Corner Hex Screws
            CreateBox(rearAssemblyRoot.transform, "RearBackplate", new Vector3(-0.004f, sizeY * 0.5f, 0f),
                new Vector3(0.009f, sizeY * 0.96f, sizeZ * 0.92f), chassisMatte, 0.15f, isEditorPreview);
            Color trimEdge = new Color(0.16f, 0.17f, 0.20f);
            float bw = sizeZ * 0.92f, bh = sizeY * 0.96f;
            CreateBox(rearAssemblyRoot.transform, "FrameTop", new Vector3(-0.009f, sizeY * 0.975f, 0f), new Vector3(0.003f, 0.006f, bw), trimEdge, 0.22f, isEditorPreview);
            CreateBox(rearAssemblyRoot.transform, "FrameBot", new Vector3(-0.009f, sizeY * 0.025f, 0f), new Vector3(0.003f, 0.006f, bw), trimEdge, 0.22f, isEditorPreview);
            CreateBox(rearAssemblyRoot.transform, "FrameL",   new Vector3(-0.009f, sizeY * 0.500f,  bw * 0.495f), new Vector3(0.003f, bh, 0.005f), trimEdge, 0.22f, isEditorPreview);
            CreateBox(rearAssemblyRoot.transform, "FrameR",   new Vector3(-0.009f, sizeY * 0.500f, -bw * 0.495f), new Vector3(0.003f, bh, 0.005f), trimEdge, 0.22f, isEditorPreview);

            float sx = -0.010f;
            float syTop = sizeY * 0.94f, syBot = sizeY * 0.06f, szEdge = sizeZ * 0.42f;
            CreateBox(rearAssemblyRoot.transform, "Screw_TL", new Vector3(sx, syTop,  szEdge), new Vector3(0.004f, 0.007f, 0.007f), screwSteel, 0.45f, isEditorPreview);
            CreateBox(rearAssemblyRoot.transform, "Screw_TR", new Vector3(sx, syTop, -szEdge), new Vector3(0.004f, 0.007f, 0.007f), screwSteel, 0.45f, isEditorPreview);
            CreateBox(rearAssemblyRoot.transform, "Screw_BL", new Vector3(sx, syBot,  szEdge), new Vector3(0.004f, 0.007f, 0.007f), screwSteel, 0.45f, isEditorPreview);
            CreateBox(rearAssemblyRoot.transform, "Screw_BR", new Vector3(sx, syBot, -szEdge), new Vector3(0.004f, 0.007f, 0.007f), screwSteel, 0.45f, isEditorPreview);

            // 2. Upper-Left 120mm Rear Exhaust Fan (recessed shroud + 5 spinning blades + concentric wire guard + 4 screws)
            float fanY = sizeY * 0.77f;
            float fanZ = sizeZ * 0.16f;
            CreateBox(rearAssemblyRoot.transform, "FanSquareFrame", new Vector3(-0.0085f, fanY, fanZ),
                new Vector3(0.003f, 0.094f, 0.094f), new Color(0.14f, 0.15f, 0.18f), 0.18f, isEditorPreview);
            GameObject fanRim = CreateCylinder(rearAssemblyRoot.transform, "FanShroud", new Vector3(-0.0092f, fanY, fanZ),
                new Vector3(0.086f, 0.0012f, 0.086f), socketCavity, 0.12f, isEditorPreview);
            fanRim.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            GameObject fanSpin = new GameObject("RearFanBlades");
            fanSpin.transform.SetParent(rearAssemblyRoot.transform, false);
            fanSpin.transform.localPosition = new Vector3(-0.0105f, fanY, fanZ);
            fanBladesTransform = fanSpin.transform;
            CreateCylinder(fanSpin.transform, "FanHub", Vector3.zero, new Vector3(0.022f, 0.0018f, 0.022f), new Color(0.16f, 0.17f, 0.20f), 0.25f, isEditorPreview)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            for (int b = 0; b < 5; b++)
            {
                GameObject blade = CreateBox(fanSpin.transform, $"FanBlade_{b}", Vector3.zero,
                    new Vector3(0.003f, 0.070f, 0.011f), new Color(0.20f, 0.22f, 0.26f), 0.22f, isEditorPreview);
                blade.transform.localRotation = Quaternion.Euler(b * 36f, 0f, 0f);
            }
            // Classic diagonal X wire guard + horizontal bars
            Color wireCol = new Color(0.28f, 0.30f, 0.34f);
            GameObject diag1 = CreateBox(rearAssemblyRoot.transform, "FanDiag1", new Vector3(-0.0128f, fanY, fanZ), new Vector3(0.002f, 0.0022f, 0.088f), wireCol, 0.35f, isEditorPreview);
            diag1.transform.localRotation = Quaternion.Euler(45f, 0f, 0f);
            GameObject diag2 = CreateBox(rearAssemblyRoot.transform, "FanDiag2", new Vector3(-0.0128f, fanY, fanZ), new Vector3(0.002f, 0.0022f, 0.088f), wireCol, 0.35f, isEditorPreview);
            diag2.transform.localRotation = Quaternion.Euler(-45f, 0f, 0f);
            for (int g = -2; g <= 2; g++)
            {
                CreateBox(rearAssemblyRoot.transform, $"FanBar_{g}", new Vector3(-0.0125f, fanY + g * 0.016f, fanZ),
                    new Vector3(0.002f, 0.0020f, 0.080f), wireCol, 0.30f, isEditorPreview);
            }
            foreach (float dy in new[] { -0.041f, 0.041f })
            foreach (float dz in new[] { -0.041f, 0.041f })
                CreateBox(rearAssemblyRoot.transform, "FanScrew", new Vector3(-0.0105f, fanY + dy, fanZ + dz),
                    new Vector3(0.003f, 0.0055f, 0.0055f), screwSteel, 0.45f, isEditorPreview);

            // Corporate DHIO Asset Tag Sticker between fan and GPU bay
            CreateBox(rearAssemblyRoot.transform, "AssetTagBg", new Vector3(-0.0095f, sizeY * 0.585f, fanZ),
                new Vector3(0.002f, 0.022f, 0.068f), new Color(0.84f, 0.83f, 0.78f), 0.15f, isEditorPreview);
            CreatePortTag(rearAssemblyRoot.transform, new Vector3(-0.0112f, sizeY * 0.585f, fanZ), "DHIO-WS12", new Color(0.12f, 0.14f, 0.18f));

            // 3. Upper-Right Matte Gunmetal Motherboard I/O Shield
            float ioZ = -sizeZ * 0.24f;
            CreateBox(rearAssemblyRoot.transform, "MoboIOBezel", new Vector3(-0.009f, sizeY * 0.70f, ioZ),
                new Vector3(0.004f, sizeY * 0.46f, sizeZ * 0.34f), socketCavity, 0.10f, isEditorPreview);
            CreateBox(rearAssemblyRoot.transform, "MoboIOShield", new Vector3(-0.0105f, sizeY * 0.70f, ioZ),
                new Vector3(0.003f, sizeY * 0.44f, sizeZ * 0.31f), ioShieldDark, 0.16f, isEditorPreview);

            // 4. PORT 1 (Top of I/O): RJ-45 Ethernet (ETH0) + Slim Blue Cat6 Cable
            float lanY = sizeY * 0.855f;
            GameObject lanGroup = new GameObject("Port_ETH0");
            lanGroup.transform.SetParent(rearAssemblyRoot.transform, false);
            lanGroup.transform.localPosition = new Vector3(-0.013f, lanY, ioZ);
            CreateBox(lanGroup.transform, "LanFrame", Vector3.zero, new Vector3(0.008f, 0.023f, 0.025f), metalRim, 0.35f, isEditorPreview);
            CreateBox(lanGroup.transform, "LanCavity", new Vector3(-0.003f, -0.001f, 0f), new Vector3(0.005f, 0.016f, 0.017f), socketCavity, 0.1f, isEditorPreview);
            lanLinkLed = CreateBox(lanGroup.transform, "LanLinkLed", new Vector3(-0.005f, 0.009f, -0.008f), new Vector3(0.003f, 0.004f, 0.004f), new Color(0.20f, 0.90f, 0.46f), 0.2f, isEditorPreview).GetComponent<Renderer>();
            lanActLed = CreateBox(lanGroup.transform, "LanActLed", new Vector3(-0.005f, 0.009f, 0.008f), new Vector3(0.003f, 0.004f, 0.004f), new Color(0.95f, 0.72f, 0.16f), 0.2f, isEditorPreview).GetComponent<Renderer>();
            lanC2AlertLed = CreateBox(lanGroup.transform, "LanC2Alert", new Vector3(-0.005f, 0.016f, 0f), new Vector3(0.004f, 0.006f, 0.020f), rogueRed, 0.2f, isEditorPreview).GetComponent<Renderer>();
            lanC2AlertLed.gameObject.SetActive(false);

            GameObject lanPlug = new GameObject("LanPlug");
            lanPlug.transform.SetParent(lanGroup.transform, false);
            lanPlugInLocalPos = new Vector3(-0.012f, -0.001f, 0f);
            lanPlug.transform.localPosition = lanPlugInLocalPos;
            lanPlugTransform = lanPlug.transform;
            CreateBox(lanPlug.transform, "RJ45Head", Vector3.zero, new Vector3(0.016f, 0.013f, 0.014f), new Color(0.70f, 0.80f, 0.88f), 0.35f, isEditorPreview);
            CreateBox(lanPlug.transform, "RJ45Boot", new Vector3(-0.012f, 0f, 0f), new Vector3(0.014f, 0.011f, 0.012f), cat6Blue, 0.22f, isEditorPreview);
            GameObject lanAnchorGo = new GameObject("LanCableAnchor");
            lanAnchorGo.transform.SetParent(lanPlug.transform, false);
            lanAnchorGo.transform.localPosition = new Vector3(-0.019f, 0f, 0f);
            lanCableAnchor = lanAnchorGo.transform;
            lanCableLine = CreateCableLine(lanPlug.transform, "LanCableLine", cat6Blue, 0.0048f);
            lanInteractable = AddRearInteractable(lanGroup, "pc_rear_lan", "ETH0 (LAN)", new Vector3(0.065f, 0.036f, 0.042f), new Vector3(-0.020f, 0f, 0f), isEditorPreview);
            CreatePortTag(lanGroup.transform, new Vector3(-0.003f, 0.020f, 0f), "ETH0", new Color(0.68f, 0.88f, 1f));

            // 5. PORT 2 (Mid-Upper I/O): USB-1 DHIO Crypto Token (sculpted metallic collar, grip ridges, eyelet & recessed LED)
            float usb1Y = sizeY * 0.725f;
            GameObject usb1Group = new GameObject("Port_USB1_Crypto");
            usb1Group.transform.SetParent(rearAssemblyRoot.transform, false);
            usb1Group.transform.localPosition = new Vector3(-0.013f, usb1Y, ioZ);
            CreateBox(usb1Group.transform, "Usb1Frame", Vector3.zero, new Vector3(0.007f, 0.012f, 0.021f), metalRim, 0.35f, isEditorPreview);
            CreateBox(usb1Group.transform, "Usb1Slot", new Vector3(-0.003f, 0f, 0f), new Vector3(0.004f, 0.008f, 0.016f), socketCavity, 0.1f, isEditorPreview);

            GameObject cryptoPlug = new GameObject("CryptoDongle");
            cryptoPlug.transform.SetParent(usb1Group.transform, false);
            cryptoPlugInLocalPos = new Vector3(-0.018f, 0f, 0f);
            cryptoPlug.transform.localPosition = cryptoPlugInLocalPos;
            cryptoPlugTransform = cryptoPlug.transform;
            // Stepped silver USB-A metal shield + seam band
            CreateBox(cryptoPlug.transform, "DongleMetal", new Vector3(0.012f, 0f, 0f), new Vector3(0.011f, 0.0072f, 0.0145f), new Color(0.76f, 0.79f, 0.84f), 0.58f, isEditorPreview);
            CreateBox(cryptoPlug.transform, "DongleSeam", new Vector3(0.0065f, 0f, 0f), new Vector3(0.002f, 0.0082f, 0.0155f), socketCavity, 0.18f, isEditorPreview);
            // Sculpted brushed-teal metallic body + tapered tail + DHIO silver emblem + grip ribs
            CreateBox(cryptoPlug.transform, "DongleBody", new Vector3(-0.004f, 0f, 0f), new Vector3(0.022f, 0.0102f, 0.0172f), usbTeal, 0.32f, isEditorPreview);
            CreateBox(cryptoPlug.transform, "DongleCapTrim", new Vector3(-0.0145f, 0f, 0f), new Vector3(0.005f, 0.0088f, 0.0156f), new Color(0.14f, 0.17f, 0.21f), 0.28f, isEditorPreview);
            CreateBox(cryptoPlug.transform, "DongleBadge", new Vector3(-0.003f, 0.0053f, 0f), new Vector3(0.010f, 0.0012f, 0.009f), new Color(0.84f, 0.87f, 0.91f), 0.50f, isEditorPreview);
            for (int r = -1; r <= 1; r++)
            {
                CreateBox(cryptoPlug.transform, $"DongleGrip_{r}", new Vector3(-0.004f + r * 0.0045f, 0f, 0f),
                    new Vector3(0.0020f, 0.0065f, 0.0184f), new Color(0.06f, 0.30f, 0.32f), 0.20f, isEditorPreview);
            }
            // Rear lanyard loop
            CreateBox(cryptoPlug.transform, "DongleEyelet", new Vector3(-0.0185f, 0f, 0f), new Vector3(0.004f, 0.005f, 0.008f), new Color(0.18f, 0.20f, 0.24f), 0.35f, isEditorPreview);
            cryptoLed = CreateBox(cryptoPlug.transform, "CryptoLed", new Vector3(-0.0125f, 0.0056f, 0f), new Vector3(0.0045f, 0.002f, 0.005f), new Color(0.22f, 0.90f, 0.54f), 0.2f, isEditorPreview).GetComponent<Renderer>();
            cryptoInteractable = AddRearInteractable(usb1Group, "pc_rear_crypto_usb", "USB-1 (DHIO Crypto Token)", new Vector3(0.065f, 0.026f, 0.038f), new Vector3(-0.020f, 0f, 0f), isEditorPreview);
            CreatePortTag(usb1Group.transform, new Vector3(-0.003f, 0.014f, 0f), "USB-1", new Color(0.56f, 0.92f, 0.80f));

            // 6. PORT 3 (Mid-Lower I/O): USB-2 Slot — Sabotage Unknown USB Device (active from Day 1 start!)
            float usb2Y = sizeY * 0.635f;
            GameObject usb2Socket = new GameObject("Port_USB2_Slot");
            usb2Socket.transform.SetParent(rearAssemblyRoot.transform, false);
            usb2Socket.transform.localPosition = new Vector3(-0.013f, usb2Y, ioZ);
            CreateBox(usb2Socket.transform, "Usb2Frame", Vector3.zero, new Vector3(0.007f, 0.012f, 0.021f), metalRim, 0.35f, isEditorPreview);
            CreateBox(usb2Socket.transform, "Usb2Slot", new Vector3(-0.003f, 0f, 0f), new Vector3(0.004f, 0.008f, 0.016f), socketCavity, 0.1f, isEditorPreview);
            CreatePortTag(usb2Socket.transform, new Vector3(-0.003f, 0.013f, 0f), "USB-2", new Color(0.74f, 0.78f, 0.84f));

            rogueUsbObj = new GameObject("RogueBadUsbDongle");
            rogueUsbObj.transform.SetParent(usb2Socket.transform, false);
            roguePlugInLocalPos = new Vector3(-0.018f, 0f, 0f);
            rogueUsbObj.transform.localPosition = roguePlugInLocalPos;
            roguePlugTransform = rogueUsbObj.transform;
            // Gunmetal USB-A collar + matte carbon-black stealth casing + grip ribs + exposed tiny copper/red circuit notch
            CreateBox(rogueUsbObj.transform, "RogueMetal", new Vector3(0.012f, 0f, 0f), new Vector3(0.011f, 0.0072f, 0.0145f), new Color(0.45f, 0.48f, 0.52f), 0.50f, isEditorPreview);
            CreateBox(rogueUsbObj.transform, "RogueBody", new Vector3(-0.004f, 0f, 0f), new Vector3(0.025f, 0.0104f, 0.0170f), new Color(0.11f, 0.11f, 0.13f), 0.18f, isEditorPreview);
            CreateBox(rogueUsbObj.transform, "RogueNotch", new Vector3(-0.003f, 0.0053f, 0.0045f), new Vector3(0.012f, 0.0014f, 0.004f), new Color(0.76f, 0.34f, 0.14f), 0.42f, isEditorPreview);
            CreateBox(rogueUsbObj.transform, "RogueStripe", new Vector3(-0.006f, 0f, 0f), new Vector3(0.007f, 0.0112f, 0.0176f), rogueRed, 0.25f, isEditorPreview);
            for (int r = -1; r <= 1; r++)
            {
                CreateBox(rogueUsbObj.transform, $"RogueRib_{r}", new Vector3(-0.011f + r * 0.0032f, 0f, 0f),
                    new Vector3(0.0018f, 0.0078f, 0.0180f), new Color(0.19f, 0.19f, 0.22f), 0.16f, isEditorPreview);
            }
            rogueUsbLed = CreateBox(rogueUsbObj.transform, "RogueLed", new Vector3(-0.0145f, 0.0056f, -0.003f), new Vector3(0.004f, 0.002f, 0.004f), new Color(1f, 0.24f, 0.20f), 0.2f, isEditorPreview).GetComponent<Renderer>();
            AddRearInteractable(rogueUsbObj, "pc_rear_rogue_usb", "USB-2 — Unknown USB Device (Unrecognized Hardware — Click to Remove)", new Vector3(0.058f, 0.030f, 0.036f), Vector3.zero, isEditorPreview);
            rogueUsbObj.SetActive(true);

            // 7. PORT 4 (Bottom of I/O): Classic 3-Jack 3.5mm Audio Row (Pink / Green / Blue)
            float audioY = sizeY * 0.535f;
            GameObject audioGroup = new GameObject("Port_Audio");
            audioGroup.transform.SetParent(rearAssemblyRoot.transform, false);
            audioGroup.transform.localPosition = new Vector3(-0.013f, audioY, ioZ);
            CreateBox(audioGroup.transform, "AudioBlock", Vector3.zero, new Vector3(0.007f, 0.016f, 0.044f), socketCavity, 0.12f, isEditorPreview);
            CreateBox(audioGroup.transform, "RingPink",  new Vector3(-0.0035f, 0f,  0.014f), new Vector3(0.003f, 0.010f, 0.010f), audioPink,  0.25f, isEditorPreview);
            CreateBox(audioGroup.transform, "RingGreen", new Vector3(-0.0035f, 0f,  0.000f), new Vector3(0.003f, 0.010f, 0.010f), audioGreen, 0.25f, isEditorPreview);
            CreateBox(audioGroup.transform, "RingBlue",  new Vector3(-0.0035f, 0f, -0.014f), new Vector3(0.003f, 0.010f, 0.010f), audioBlue,  0.25f, isEditorPreview);

            GameObject audioPlug = new GameObject("AudioPlug");
            audioPlug.transform.SetParent(audioGroup.transform, false);
            audioPlugInLocalPos = new Vector3(-0.013f, 0f, 0f);
            audioPlug.transform.localPosition = audioPlugInLocalPos;
            audioPlugTransform = audioPlug.transform;
            CreateBox(audioPlug.transform, "AudioGrip", Vector3.zero, new Vector3(0.018f, 0.0085f, 0.0085f), cableCharcoal, 0.22f, isEditorPreview);
            CreateBox(audioPlug.transform, "AudioCollar", new Vector3(0.007f, 0f, 0f), new Vector3(0.004f, 0.0095f, 0.0095f), audioGreen, 0.25f, isEditorPreview);
            GameObject audioAnchorGo = new GameObject("AudioCableAnchor");
            audioAnchorGo.transform.SetParent(audioPlug.transform, false);
            audioAnchorGo.transform.localPosition = new Vector3(-0.009f, 0f, 0f);
            audioCableAnchor = audioAnchorGo.transform;
            audioCableLine = CreateCableLine(audioPlug.transform, "AudioCableLine", cableCharcoal, 0.0036f);
            audioInteractable = AddRearInteractable(audioGroup, "pc_rear_audio", "3.5mm Audio Jack", new Vector3(0.060f, 0.028f, 0.048f), new Vector3(-0.016f, 0f, 0f), isEditorPreview);
            CreatePortTag(audioGroup.transform, new Vector3(-0.003f, 0.015f, 0f), "AUDIO", new Color(0.68f, 0.92f, 0.68f));

            // 8. PORT 5 (Middle-Left GPU / PCIe Expansion Zone): Dedicated GPU Slot with HDMI + Secondary DP Cutout + Thumbscrews
            float gpuY = sizeY * 0.455f;
            float pcieZ = sizeZ * 0.08f;
            for (int p = 0; p < 3; p++)
            {
                float py = gpuY - p * 0.026f;
                CreateBox(rearAssemblyRoot.transform, $"PCIeSlot_{p}", new Vector3(-0.010f, py, pcieZ),
                    new Vector3(0.005f, 0.017f, sizeZ * 0.44f), gpuBracket, 0.24f, isEditorPreview);
                CreateBox(rearAssemblyRoot.transform, $"PCIeScrew_{p}", new Vector3(-0.012f, py, pcieZ - sizeZ * 0.24f),
                    new Vector3(0.004f, 0.006f, 0.006f), screwSteel, 0.45f, isEditorPreview);
                if (p > 0)
                {
                    // Perforated airflow vent strips on unused expansion brackets
                    CreateBox(rearAssemblyRoot.transform, $"PCIeVent_{p}", new Vector3(-0.0125f, py, pcieZ + 0.008f),
                        new Vector3(0.002f, 0.006f, 0.052f), socketCavity, 0.1f, isEditorPreview);
                }
            }
            // Unused secondary DisplayPort cutout on GPU bracket for authentic workstation look
            CreateBox(rearAssemblyRoot.transform, "GpuDpUnused", new Vector3(-0.013f, gpuY, pcieZ + 0.022f),
                new Vector3(0.004f, 0.007f, 0.016f), socketCavity, 0.1f, isEditorPreview);

            GameObject hdmiGroup = new GameObject("Port_HDMI");
            hdmiGroup.transform.SetParent(rearAssemblyRoot.transform, false);
            hdmiGroup.transform.localPosition = new Vector3(-0.014f, gpuY, pcieZ - 0.012f);
            CreateBox(hdmiGroup.transform, "HdmiFrame", Vector3.zero, new Vector3(0.007f, 0.011f, 0.023f), metalRim, 0.35f, isEditorPreview);
            CreateBox(hdmiGroup.transform, "HdmiSlot", new Vector3(-0.003f, 0f, 0f), new Vector3(0.004f, 0.007f, 0.018f), socketCavity, 0.1f, isEditorPreview);

            GameObject hdmiPlug = new GameObject("HdmiPlug");
            hdmiPlug.transform.SetParent(hdmiGroup.transform, false);
            hdmiPlugInLocalPos = new Vector3(-0.014f, 0f, 0f);
            hdmiPlug.transform.localPosition = hdmiPlugInLocalPos;
            hdmiPlugTransform = hdmiPlug.transform;
            CreateBox(hdmiPlug.transform, "HdmiBody", Vector3.zero, new Vector3(0.020f, 0.011f, 0.019f), cableCharcoal, 0.22f, isEditorPreview);
            CreateBox(hdmiPlug.transform, "HdmiBoot", new Vector3(-0.013f, 0f, 0f), new Vector3(0.010f, 0.008f, 0.012f), new Color(0.20f, 0.22f, 0.26f), 0.2f, isEditorPreview);
            GameObject hdmiAnchorGo = new GameObject("HdmiCableAnchor");
            hdmiAnchorGo.transform.SetParent(hdmiPlug.transform, false);
            hdmiAnchorGo.transform.localPosition = new Vector3(-0.018f, 0f, 0f);
            hdmiCableAnchor = hdmiAnchorGo.transform;
            hdmiCableLine = CreateCableLine(hdmiPlug.transform, "HdmiCableLine", new Color(0.18f, 0.20f, 0.24f), 0.0054f);
            hdmiInteractable = AddRearInteractable(hdmiGroup, "pc_rear_hdmi", "GPU HDMI", new Vector3(0.068f, 0.028f, 0.044f), new Vector3(-0.020f, 0f, 0f), isEditorPreview);
            CreatePortTag(hdmiGroup.transform, new Vector3(-0.002f, 0.016f, 0f), "HDMI", new Color(0.92f, 0.88f, 0.68f));

            // 9. Rear 4-Lane Cable Organizer Comb (right-edge + bottom guide keeps cables in neat non-overlapping lanes!)
            GameObject clipGo = new GameObject("RearCableClip");
            clipGo.transform.SetParent(rearAssemblyRoot.transform, false);
            clipGo.transform.localPosition = new Vector3(-0.013f, sizeY * 0.275f, -sizeZ * 0.34f);
            CreateBox(clipGo.transform, "ClipBase", Vector3.zero, new Vector3(0.008f, 0.014f, 0.028f), new Color(0.08f, 0.09f, 0.10f), 0.2f, isEditorPreview);
            CreateBox(clipGo.transform, "ClipArch", new Vector3(-0.008f, 0f, 0f), new Vector3(0.010f, 0.008f, 0.024f), new Color(0.16f, 0.17f, 0.20f), 0.22f, isEditorPreview);
            cableClipTransform = clipGo.transform;

            // 10. PORT 6 (Bottom): Matte-Black PSU Module + Vent Grille + IEC Cord + Red [I/O] Rocker Switch
            float psuY = sizeY * 0.14f;
            GameObject psuGroup = new GameObject("PSU_Module");
            psuGroup.transform.SetParent(rearAssemblyRoot.transform, false);
            psuGroup.transform.localPosition = new Vector3(-0.010f, psuY, 0f);
            CreateBox(psuGroup.transform, "PsuHousing", Vector3.zero, new Vector3(0.010f, sizeY * 0.22f, sizeZ * 0.82f), new Color(0.085f, 0.09f, 0.105f), 0.14f, isEditorPreview);
            // Slotted vent grille on upper-left of PSU
            for (int v = 0; v < 4; v++)
            {
                CreateBox(psuGroup.transform, $"PsuVent_{v}", new Vector3(-0.0055f, 0.022f - v * 0.012f, sizeZ * 0.18f),
                    new Vector3(0.002f, 0.005f, 0.048f), socketCavity, 0.1f, isEditorPreview);
            }
            // IEC C13 Power Cord on right side of PSU (removable plug group for Day 1 cold plug-in animation!)
            CreateBox(psuGroup.transform, "PsuCordSocket", new Vector3(-0.006f, -0.004f, -sizeZ * 0.18f), new Vector3(0.008f, 0.022f, 0.028f), socketCavity, 0.12f, isEditorPreview);
            GameObject psuPlug = new GameObject("PsuCordPlugGroup");
            psuPlug.transform.SetParent(psuGroup.transform, false);
            psuPlugInLocalPos = new Vector3(-0.018f, -0.004f, -sizeZ * 0.18f);
            psuPlug.transform.localPosition = psuPlugInLocalPos;
            psuPlugTransform = psuPlug.transform;
            CreateBox(psuPlug.transform, "PsuCordPlug", Vector3.zero, new Vector3(0.022f, 0.020f, 0.026f), cableCharcoal, 0.18f, isEditorPreview);
            GameObject psuAnchorGo = new GameObject("PsuCableAnchor");
            psuAnchorGo.transform.SetParent(psuPlug.transform, false);
            psuAnchorGo.transform.localPosition = new Vector3(-0.012f, 0f, 0f);
            psuCableAnchor = psuAnchorGo.transform;
            psuCableLine = CreateCableLine(psuPlug.transform, "PsuCableLine", new Color(0.07f, 0.075f, 0.085f), 0.0072f);

            // Tactile Red Rocker Switch [I/O] on bottom-left of PSU
            CreateBox(psuGroup.transform, "SwitchBezel", new Vector3(-0.006f, -0.018f, sizeZ * 0.18f), new Vector3(0.006f, 0.022f, 0.018f), socketCavity, 0.15f, isEditorPreview);
            GameObject rocker = CreateBox(psuGroup.transform, "PsuRockerSwitch", new Vector3(-0.010f, -0.018f, sizeZ * 0.18f), new Vector3(0.008f, 0.016f, 0.013f), new Color(0.76f, 0.16f, 0.16f), 0.25f, isEditorPreview);
            rocker.transform.localRotation = Quaternion.Euler(0f, 0f, 18f);
            psuRockerTransform = rocker.transform;
            psuInteractable = AddRearInteractable(psuGroup, "pc_rear_psu", "PSU Master Switch [I / O] (Hard Reboot)", new Vector3(0.055f, sizeY * 0.24f, sizeZ * 0.82f), new Vector3(-0.014f, 0f, 0f), isEditorPreview);
            CreatePortTag(psuGroup.transform, new Vector3(-0.007f, 0.035f, sizeZ * 0.18f), "PSU I/O", new Color(0.98f, 0.72f, 0.72f));

            // 11. Subtle cool fill light (low intensity so text & matte metal stay razor-crisp with ZERO washout!)
            GameObject lightGo = new GameObject("PCBackInspectionLight");
            lightGo.transform.SetParent(rearAssemblyRoot.transform, false);
            lightGo.transform.localPosition = new Vector3(-0.42f, sizeY * 0.56f, 0.04f);
            rearInspectionLight = lightGo.AddComponent<Light>();
            rearInspectionLight.type = LightType.Point;
            rearInspectionLight.color = new Color(0.88f, 0.93f, 1f);
            rearInspectionLight.intensity = 0.22f;
            rearInspectionLight.range = 1.25f;
            rearInspectionLight.shadows = LightShadows.None;
            rearInspectionLight.enabled = false;

            // 12. Centered, well-framed 'PCBack' CameraViewpoint (PC Tower sits cleanly in center of frame!)
            GameObject vpGo = new GameObject("VP_PCBack");
            vpGo.transform.SetParent(pcTower.transform, false);
            Vector3 rearMidLocal = new Vector3(rearX - 0.01f, minY + sizeY * 0.50f, centerZ);
            vpGo.transform.localPosition = rearMidLocal + new Vector3(-0.56f, 0.07f, 0.02f);
            vpGo.transform.LookAt(pcTower.transform.TransformPoint(rearMidLocal), Vector3.up);
            CameraViewpoint vp = vpGo.AddComponent<CameraViewpoint>();
            vp.viewpointId = "PCBack";
            vp.displayName = "PC Rear I/O";
            vp.customParallaxMaxYaw = 2.5f;
            if (!isEditorPreview)
            {
                CameraViewpointController.Instance?.RegisterViewpoint(vp);
            }

            // Initialize non-overlapping parallel cable curves draping cleanly over the back desk edge (zero clipping!)
            Transform rtf = rearAssemblyRoot.transform;
            UpdateBundledCableCurve(lanCableLine, lanCableAnchor,
                rtf.TransformPoint(new Vector3(-0.145f, 0.080f, -0.105f)),
                rtf.TransformPoint(new Vector3(-0.245f, -0.24f, -0.095f)));
            UpdateBundledCableCurve(hdmiCableLine, hdmiCableAnchor,
                rtf.TransformPoint(new Vector3(-0.140f, 0.055f, 0.008f)),
                rtf.TransformPoint(new Vector3(-0.240f, -0.24f, 0.004f)));
            UpdateBundledCableCurve(audioCableLine, audioCableAnchor,
                rtf.TransformPoint(new Vector3(-0.140f, 0.055f, -0.068f)),
                rtf.TransformPoint(new Vector3(-0.240f, -0.24f, -0.064f)));
            UpdateBundledCableCurve(psuCableLine, psuCableAnchor,
                rtf.TransformPoint(new Vector3(-0.145f, 0.025f, -0.042f)),
                rtf.TransformPoint(new Vector3(-0.245f, -0.24f, -0.036f)));

            assemblyBuilt = true;
        }

        private InteractableObject AddRearInteractable(GameObject target, string id, string label, Vector3 boxSize, Vector3 boxCenter, bool isEditorPreview)
        {
            BoxCollider bc = target.GetComponent<BoxCollider>();
            if (bc == null) bc = target.AddComponent<BoxCollider>();
            bc.size = boxSize;
            bc.center = boxCenter;
            if (isEditorPreview) return null;

            InteractableObject io = target.GetComponent<InteractableObject>();
            if (io == null) io = target.AddComponent<InteractableObject>();
            io.interactableId = id;
            io.displayLabel = label;
            io.requiredViewpointId = "PCBack";
            io.focusViewpointId = "";
            return io;
        }

        private LineRenderer CreateCableLine(Transform parent, string name, Color col, float width)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 12;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.useWorldSpace = true;
            lr.numCapVertices = 3;
            lr.numCornerVertices = 3;
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            Material mat = new Material(sh);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            else mat.color = col;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.22f);
            runtimeMaterials.Add(mat);
            lr.sharedMaterial = mat;
            return lr;
        }

        private static void UpdateBundledCableCurve(LineRenderer lr, Transform startAnchor, Vector3 clipWorld, Vector3 dropWorld)
        {
            if (lr == null || startAnchor == null) return;
            Vector3 p0 = startAnchor.position;
            Vector3 outDir = -startAnchor.right; // local -X away from rear face
            Vector3 p1 = p0 + outDir * 0.045f + Vector3.down * 0.015f;
            Vector3 p2 = clipWorld;
            Vector3 p3 = dropWorld;

            int n = lr.positionCount;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)(n - 1);
                float u = 1f - t;
                Vector3 pos = (u * u * u) * p0 +
                              (3f * u * u * t) * p1 +
                              (3f * u * t * t) * p2 +
                              (t * t * t) * p3;
                lr.SetPosition(i, pos);
            }
        }

        private static void CreatePortTag(Transform parent, Vector3 localPos, string label, Color col)
        {
            GameObject go = new GameObject($"Tag_{label}");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

            const float pxPerMeter = 2400f;
            Canvas cv = go.AddComponent<Canvas>();
            cv.renderMode = RenderMode.WorldSpace;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0.048f * pxPerMeter, 0.013f * pxPerMeter);
            rt.localScale = new Vector3(1f / pxPerMeter, 1f / pxPerMeter, 1f / pxPerMeter);

            GameObject txtGo = new GameObject("Txt");
            txtGo.transform.SetParent(go.transform, false);
            RectTransform tRt = txtGo.AddComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero; tRt.anchorMax = Vector2.one;
            tRt.offsetMin = Vector2.zero; tRt.offsetMax = Vector2.zero;

            Text t = txtGo.AddComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.text = $"<b>{label}</b>";
            t.fontSize = 20;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 10;
            t.resizeTextMaxSize = 22;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = col;
            t.raycastTarget = false;
        }

        private GameObject CreateBox(Transform parent, string name, Vector3 localPos, Vector3 scale, Color color, float smoothness = 0.18f, bool isEditorPreview = false)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            obj.transform.localScale = scale;
            Collider c = obj.GetComponent<Collider>();
            if (c != null)
            {
                if (isEditorPreview) DestroyImmediate(c);
                else Destroy(c);
            }
            ApplyColor(obj.GetComponent<Renderer>(), color, smoothness);
            return obj;
        }

        private GameObject CreateCylinder(Transform parent, string name, Vector3 localPos, Vector3 scale, Color color, float smoothness = 0.18f, bool isEditorPreview = false)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            obj.transform.localScale = scale;
            Collider c = obj.GetComponent<Collider>();
            if (c != null)
            {
                if (isEditorPreview) DestroyImmediate(c);
                else Destroy(c);
            }
            ApplyColor(obj.GetComponent<Renderer>(), color, smoothness);
            return obj;
        }

        private void ApplyColor(Renderer r, Color c, float smoothness = 0.18f)
        {
            if (r == null) return;
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            Material mat = new Material(sh);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            else mat.color = c;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            runtimeMaterials.Add(mat);
            r.sharedMaterial = mat;
        }

        private static void SetEmissive(Renderer r, Color c, float emissionStrength)
        {
            if (r == null) return;
            Material m = r.material;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_EmissionColor"))
            {
                if (emissionStrength > 0.01f)
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", c * emissionStrength);
                }
                else
                {
                    m.SetColor("_EmissionColor", Color.black);
                }
            }
        }
    }
}
