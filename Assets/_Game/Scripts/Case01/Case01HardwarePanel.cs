using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HealthFiles
{
    /// <summary>
    /// Physical 3D PC Tower Rear Motherboard I/O & PSU Panel (opened by clicking 'desk_pc_tower').
    /// Allows physically unplugging/plugging the RJ-45 Ethernet cable (required to sever C2 persistence!),
    /// confiscating a Rogue BadUSB dongle in Wave 3, toggling the DHIO Crypto Key, and hard-rebooting via PSU.
    /// Also syncs the 3D PC_PowerLED color on the desk tower mesh.
    /// </summary>
    public class Case01HardwarePanel : MonoBehaviour
    {
        public static Case01HardwarePanel Instance { get; private set; }

        public bool IsOpen { get; private set; }
        public event Action<bool> OnHardwarePanelVisibilityChanged;

        private GameObject canvasObj;
        private CanvasGroup canvasGroup;
        private RectTransform panelRoot;
        private Font uiFont;
        private Font monoFont;
        private Sprite roundedSprite;

        // Interactive Hardware Controls
        private Button lanPortBtn;
        private Image lanPortBg;
        private RectTransform lanPlugRect;
        private Image lanLinkLed;
        private Image lanActLed;
        private Text lanStatusText;
        private GameObject lanC2CalloutObj;

        private Button cryptoUsbBtn;
        private Image cryptoUsbLed;
        private Text cryptoUsbText;

        private Button rogueUsbBtn;
        private Image rogueUsbBg;
        private Image rogueUsbLed;
        private Text rogueUsbText;

        private Button psuSwitchBtn;
        private Image psuSwitchBg;
        private Text psuSwitchText;

        private Text diagnosticsText;
        private Text actionFeedbackText;
        private GameObject rebootCurtainObj;
        private Text rebootCurtainText;

        private Renderer towerPowerLedRenderer;
        private float blinkTimer;
        private bool isRebooting;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            uiFont = Case01Palette.LoadCrispFont();
            monoFont = Case01Palette.LoadMonoFont(uiFont);
            roundedSprite = Case01Palette.CreateRoundedSprite(64, 12);

            BuildHardwarePanelUI();
            canvasObj.SetActive(false);
        }

        private void Start()
        {
            GameObject led = GameObject.Find("PC_PowerLED");
            if (led != null) towerPowerLedRenderer = led.GetComponent<Renderer>();

            if (Case01ShiftManager.Instance != null)
            {
                Case01ShiftManager.Instance.OnHardwareStateChanged += RefreshAll;
                Case01ShiftManager.Instance.OnShiftStateChanged += RefreshAll;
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
        }

        private void Update()
        {
            blinkTimer += Time.unscaledDeltaTime;
            Update3DTowerLed();

            if (!IsOpen) return;

            // Animate LEDs live while panel is open
            var sm = Case01ShiftManager.Instance;
            bool blink = Mathf.FloorToInt(blinkTimer * 5f) % 2 == 0;
            if (lanActLed != null && sm != null)
            {
                lanActLed.color = sm.IsLanConnected
                    ? (blink ? new Color(0.95f, 0.72f, 0.16f) : new Color(0.28f, 0.22f, 0.08f))
                    : new Color(0.16f, 0.17f, 0.20f);
            }
            if (rogueUsbLed != null && sm != null && sm.IsRogueUsbPresent)
            {
                rogueUsbLed.color = blink ? Case01Palette.MalwareRed : new Color(0.32f, 0.06f, 0.08f);
            }

            if (isRebooting) return;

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

        private void Update3DTowerLed()
        {
            if (towerPowerLedRenderer == null) return;
            var sm = Case01ShiftManager.Instance;
            Color ledCol = new Color(0.22f, 0.96f, 0.42f);
            if (sm != null)
            {
                bool blink = Mathf.FloorToInt(blinkTimer * 4f) % 2 == 0;
                if (sm.IsC2NetworkLocked || sm.IsRogueUsbPresent)
                    ledCol = blink ? new Color(1f, 0.16f, 0.16f) : new Color(0.25f, 0.04f, 0.04f);
                else if (!sm.IsLanConnected)
                    ledCol = new Color(0.96f, 0.68f, 0.14f);
            }

            Material mat = towerPowerLedRenderer.material;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", ledCol);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", ledCol * 1.4f);
            }
        }

        public void OpenPanel()
        {
            if (IsOpen) return;
            if (Case01DesktopOS.Instance != null && (Case01DesktopOS.Instance.IsOpen || Case01DesktopOS.Instance.IsTransitioning)) return;
            IsOpen = true;
            OnHardwarePanelVisibilityChanged?.Invoke(true);
            SoundManager.Instance?.Play("ui_click", 0.55f);
            if (CameraViewpointController.Instance != null)
            {
                CameraViewpointController.Instance.IsCameraLockedByModal = true;
            }
            canvasObj.SetActive(true);
            RefreshAll();
            StartCoroutine(Case01Palette.TweenUnscaled(0.18f, t =>
            {
                canvasGroup.alpha = t;
                float s = Mathf.Lerp(0.96f, 1f, t);
                panelRoot.localScale = new Vector3(s, s, 1f);
            }, Case01Palette.OutCubic));
        }

        public void ClosePanel()
        {
            if (!IsOpen || isRebooting) return;
            IsOpen = false;
            OnHardwarePanelVisibilityChanged?.Invoke(false);
            SoundManager.Instance?.Play("ui_click", 0.45f);
            canvasObj.SetActive(false);
            if (CameraViewpointController.Instance != null)
            {
                CameraViewpointController.Instance.IsCameraLockedByModal = false;
                CameraViewpointController.Instance.MoveToViewpoint("Desk");
            }
            WorldSpaceMonitorOS.Instance?.RefreshLiveMirror();
        }

        public void RefreshAll()
        {
            if (canvasObj == null) return;
            var sm = Case01ShiftManager.Instance;
            bool lanOn = sm == null || sm.IsLanConnected;
            bool cryptoOn = sm == null || sm.IsCryptoKeyPlugged;
            bool rogueOn = sm != null && sm.IsRogueUsbPresent;
            bool c2Locked = sm != null && sm.IsC2NetworkLocked;

            if (lanPortBg != null)
                lanPortBg.color = lanOn ? new Color(0.11f, 0.24f, 0.19f, 1f) : new Color(0.24f, 0.18f, 0.10f, 1f);
            if (lanLinkLed != null)
                lanLinkLed.color = lanOn ? new Color(0.20f, 0.92f, 0.48f) : new Color(0.18f, 0.20f, 0.24f);
            if (lanPlugRect != null)
                lanPlugRect.anchoredPosition = lanOn ? new Vector2(0f, 0f) : new Vector2(0f, -26f);
            if (lanStatusText != null)
            {
                lanStatusText.text = lanOn
                    ? "<b>RJ-45 ETHERNET (ETH0):  PLUGGED IN</b>\n<color=#86EFAC>1000 Mbps Full-Duplex  •  Click latch to UNPLUG</color>"
                    : "<b>RJ-45 ETHERNET (ETH0):  UNPLUGGED (AIR-GAPPED)</b>\n<color=#FCD34D>Offline Mode Active  •  Click cable to PLUG BACK IN</color>";
            }
            if (lanC2CalloutObj != null) lanC2CalloutObj.SetActive(c2Locked && lanOn);

            if (cryptoUsbLed != null)
                cryptoUsbLed.color = cryptoOn ? new Color(0.22f, 0.90f, 0.50f) : new Color(0.30f, 0.30f, 0.32f);
            if (cryptoUsbText != null)
                cryptoUsbText.text = cryptoOn
                    ? "USB-1: DHIO CRYPTO TOKEN [INSERTED]  •  Required for Audit Stamps"
                    : "USB-1: DHIO CRYPTO TOKEN [REMOVED]  •  Re-insert to Stamp!";

            if (rogueUsbBtn != null) rogueUsbBtn.gameObject.SetActive(rogueOn);
            if (rogueUsbText != null) rogueUsbText.text = "USB-2: UNKNOWN HID DONGLE (BadUSB) — CLICK TO CONFISCATE!";

            if (diagnosticsText != null)
            {
                string netStr = lanOn ? "<color=#6EE7B7>ONLINE (DHIO VLAN-5)</color>" : "<color=#FCD34D>OFFLINE (AIR-GAPPED)</color>";
                string secStr = c2Locked
                    ? "<color=#FCA5A5>C2 REMOTE LOCK ACTIVE — UNPLUG LAN CABLE!</color>"
                    : (sm != null && sm.IsInfected ? "<color=#FCA5A5>LOCAL INFECTION — SOLVE IN DEFENDER</color>" : "<color=#6EE7B7>NOMINAL</color>");
                string usbStr = rogueOn
                    ? "<color=#FCA5A5>ALERT: Unauthorized HID Dongle in USB-2!</color>"
                    : (sm != null && sm.IsRogueUsbRemoved ? "<color=#6EE7B7>Rogue BadUSB Confiscated ✓</color>" : "Standard Peripherals Only");
                diagnosticsText.text =
                    "<b>TOWER-12 HARDWARE TELEMETRY</b>\n" +
                    "Motherboard: DHIO-Q670 Enterprise ATX\n\n" +
                    $"• Network Adapter:  {netStr}\n" +
                    $"• Threat Status:  {secStr}\n" +
                    $"• USB Bus Audit:  {usbStr}\n" +
                    $"• Crypto Token:  {(cryptoOn ? "Present (Valid)" : "<color=#FCD34D>Unplugged</color>")}\n\n" +
                    "<color=#94A3B8><i>Field Tip: C2 network-locked trojans re-inject over LAN until you physically pull the Ethernet plug. Always reconnect LAN afterward to browse!</i></color>";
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
            SetFeedback(next
                ? "RJ-45 cable snapped into ETH0. Network connection restored."
                : "RJ-45 cable unplugged! Workstation is now physically air-gapped.", next ? Case01Palette.VerifiedPine : Case01Palette.WarningOchre);
        }

        private void ToggleCryptoUsb()
        {
            var sm = Case01ShiftManager.Instance;
            if (sm == null) return;
            bool next = !sm.IsCryptoKeyPlugged;
            sm.SetCryptoKeyPlugged(next);
            Case01AudioSynth.Instance?.PlayUsbEvent(next);
            SetFeedback(next
                ? "DHIO Crypto Key re-inserted into USB-1."
                : "Removed DHIO Crypto Key (re-insert before stamping official audits).", next ? Case01Palette.VerifiedPine : Case01Palette.WarningOchre);
        }

        private void ConfiscateRogueUsb()
        {
            var sm = Case01ShiftManager.Instance;
            if (sm == null || !sm.RemoveRogueUsb()) return;
            Case01AudioSynth.Instance?.PlayUsbEvent(false);
            Case01AudioSynth.Instance?.PlayFirewallPurge();
            SetFeedback("Confiscated Rogue BadUSB dongle from USB-2! (+8 Privacy DHLI)", Case01Palette.VerifiedPine);
        }

        private void TriggerHardReboot()
        {
            if (isRebooting) return;
            StartCoroutine(HardRebootRoutine());
        }

        private IEnumerator HardRebootRoutine()
        {
            isRebooting = true;
            SoundManager.Instance?.Play("ui_click", 0.6f);
            if (rebootCurtainObj != null) rebootCurtainObj.SetActive(true);
            if (rebootCurtainText != null) rebootCurtainText.text = "POWERING DOWN PSU RAIL...\nClearing volatile browser pop-ups";
            yield return new WaitForSecondsRealtime(0.85f);

            Case01ThreatController.Instance?.ClearPopupsOnly();
            Case01ShiftManager.Instance?.AddClockPenaltySeconds(4f);
            Case01AudioSynth.Instance?.PlayBiosBeep();
            if (rebootCurtainText != null) rebootCurtainText.text = "DHIO BIOS POST OK  •  HEALTHOS READY\n(+4s boot time)";
            yield return new WaitForSecondsRealtime(1.1f);

            if (rebootCurtainObj != null) rebootCurtainObj.SetActive(false);
            isRebooting = false;
            SetFeedback("Hard Reboot complete — cleared transient adware pop-ups.", Case01Palette.FocusCyan);
        }

        private void SetFeedback(string msg, Color col)
        {
            if (actionFeedbackText == null) return;
            actionFeedbackText.color = col;
            actionFeedbackText.text = msg;
        }

        private void BuildHardwarePanelUI()
        {
            canvasObj = new GameObject("Case01_HardwarePanel_Canvas");
            Canvas c = canvasObj.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 16;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();
            canvasGroup = canvasObj.AddComponent<CanvasGroup>();

            // Dimmed backdrop
            RectTransform bg = MakePanel(canvasObj.transform, "Backdrop", new Color(0.03f, 0.05f, 0.08f, 0.82f), true, false);
            SetFill(bg, 0f, 0f);

            // Main Chassis Panel
            panelRoot = MakePanel(bg, "ChassisFrame", Case01Palette.GlassDark, true, true);
            panelRoot.anchorMin = new Vector2(0.08f, 0.08f);
            panelRoot.anchorMax = new Vector2(0.92f, 0.92f);
            panelRoot.offsetMin = Vector2.zero; panelRoot.offsetMax = Vector2.zero;
            Outline ol = panelRoot.gameObject.AddComponent<Outline>();
            ol.effectColor = Case01Palette.GlassBorder; ol.effectDistance = new Vector2(2f, -2f);

            // Header Bar
            RectTransform hdr = MakePanel(panelRoot, "Header", Case01Palette.GlassElevated, false, false);
            hdr.anchorMin = new Vector2(0f, 1f); hdr.anchorMax = new Vector2(1f, 1f); hdr.pivot = new Vector2(0.5f, 1f);
            hdr.sizeDelta = new Vector2(0f, 64f); hdr.anchoredPosition = Vector2.zero;
            Text title = MakeText(hdr, "Title", "WORKSTATION TOWER-12  —  REAR MOTHERBOARD I/O & PSU PANEL", 20, Case01Palette.TextLight, TextAnchor.MiddleLeft, true);
            SetFill(title.GetComponent<RectTransform>(), 28f, 4f);

            Button closeBtn = MakeButton(hdr, "CloseBtn", "BACK TO DESK [Esc]", Case01Palette.AlertCrimson, Color.white, 15, ClosePanel);
            RectTransform cbRt = closeBtn.GetComponent<RectTransform>();
            cbRt.anchorMin = new Vector2(1f, 0.5f); cbRt.anchorMax = new Vector2(1f, 0.5f); cbRt.pivot = new Vector2(1f, 0.5f);
            cbRt.sizeDelta = new Vector2(210f, 40f); cbRt.anchoredPosition = new Vector2(-16f, 0f);

            // Body Split: Left Physical I/O Shield (60%) | Right Telemetry (40%)
            RectTransform ioSide = MakePanel(panelRoot, "MotherboardIOShield", new Color(0.11f, 0.13f, 0.16f, 1f), false, true);
            ioSide.anchorMin = new Vector2(0.025f, 0.11f); ioSide.anchorMax = new Vector2(0.59f, 0.89f);
            ioSide.offsetMin = Vector2.zero; ioSide.offsetMax = Vector2.zero;
            Outline ioOl = ioSide.gameObject.AddComponent<Outline>();
            ioOl.effectColor = new Color(0.32f, 0.36f, 0.44f, 0.7f); ioOl.effectDistance = new Vector2(2f, -2f);

            VerticalLayoutGroup ioLay = ioSide.gameObject.AddComponent<VerticalLayoutGroup>();
            ioLay.padding = new RectOffset(24, 24, 22, 22); ioLay.spacing = 16;
            ioLay.childControlWidth = true; ioLay.childForceExpandWidth = true;
            ioLay.childControlHeight = false; ioLay.childForceExpandHeight = false;

            MakeText(ioSide, "IoLbl", "MOTHERBOARD REAR I/O SHIELD (CLICK PORTS TO UNPLUG / TOGGLE)", 15, Case01Palette.TextMuted, TextAnchor.MiddleLeft, true)
                .GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 26f);

            // 1. RJ-45 Ethernet Port
            RectTransform lanCard = MakePanel(ioSide, "LanPortCard", new Color(0.11f, 0.24f, 0.19f, 1f), true, true);
            lanCard.sizeDelta = new Vector2(0f, 128f);
            lanPortBg = lanCard.GetComponent<Image>();
            lanPortBtn = lanCard.gameObject.AddComponent<Button>();
            lanPortBtn.targetGraphic = lanPortBg;
            lanPortBtn.onClick.AddListener(ToggleLanCable);
            lanCard.gameObject.AddComponent<UIHoverFX>().Configure(1.02f);

            // Visual RJ-45 Socket + Sliding Cable Plug
            RectTransform socket = MakePanel(lanCard, "RJ45Socket", new Color(0.06f, 0.08f, 0.10f, 1f), false, true);
            socket.anchorMin = new Vector2(0f, 0.5f); socket.anchorMax = new Vector2(0f, 0.5f); socket.pivot = new Vector2(0f, 0.5f);
            socket.sizeDelta = new Vector2(94f, 88f); socket.anchoredPosition = new Vector2(18f, 0f);
            lanLinkLed = MakePanel(socket, "LinkLED", new Color(0.20f, 0.92f, 0.48f), false, false).GetComponent<Image>();
            RectTransform llRt = lanLinkLed.GetComponent<RectTransform>();
            llRt.anchorMin = new Vector2(0f, 1f); llRt.anchorMax = new Vector2(0f, 1f); llRt.sizeDelta = new Vector2(14f, 10f); llRt.anchoredPosition = new Vector2(16f, -12f);
            lanActLed = MakePanel(socket, "ActLED", new Color(0.95f, 0.72f, 0.16f), false, false).GetComponent<Image>();
            RectTransform alRt = lanActLed.GetComponent<RectTransform>();
            alRt.anchorMin = new Vector2(1f, 1f); alRt.anchorMax = new Vector2(1f, 1f); alRt.sizeDelta = new Vector2(14f, 10f); alRt.anchoredPosition = new Vector2(-16f, -12f);

            lanPlugRect = MakePanel(socket, "RJ45Plug", new Color(0.24f, 0.56f, 0.78f, 1f), false, true);
            lanPlugRect.sizeDelta = new Vector2(56f, 44f);
            Case01IconLibrary.AttachIcon(lanPlugRect, "lan_on", 28f, Color.white);

            lanStatusText = MakeText(lanCard, "LanTxt", "", 17, Case01Palette.TextLight, TextAnchor.MiddleLeft, false);
            RectTransform ltRt = lanStatusText.GetComponent<RectTransform>();
            ltRt.anchorMin = Vector2.zero; ltRt.anchorMax = Vector2.one;
            ltRt.offsetMin = new Vector2(130f, 8f); ltRt.offsetMax = new Vector2(-16f, -8f);

            // C2 Callout badge
            RectTransform c2Call = MakePanel(lanCard, "C2Callout", Case01Palette.MalwareRed, false, true);
            c2Call.anchorMin = new Vector2(1f, 1f); c2Call.anchorMax = new Vector2(1f, 1f); c2Call.pivot = new Vector2(1f, 1f);
            c2Call.sizeDelta = new Vector2(280f, 30f); c2Call.anchoredPosition = new Vector2(-12f, -10f);
            Text c2Txt = MakeText(c2Call, "C2T", "UNPLUG TO BREAK C2 LOCK!", 13, Color.white, TextAnchor.MiddleCenter, true);
            SetFill(c2Txt.GetComponent<RectTransform>(), 4f, 2f);
            lanC2CalloutObj = c2Call.gameObject;
            lanC2CalloutObj.SetActive(false);

            // 2. USB-A Bus Stack
            RectTransform usb1 = MakePanel(ioSide, "USB1_Crypto", new Color(0.14f, 0.18f, 0.24f, 1f), true, true);
            usb1.sizeDelta = new Vector2(0f, 70f);
            cryptoUsbBtn = usb1.gameObject.AddComponent<Button>();
            cryptoUsbBtn.targetGraphic = usb1.GetComponent<Image>();
            cryptoUsbBtn.onClick.AddListener(ToggleCryptoUsb);
            usb1.gameObject.AddComponent<UIHoverFX>().Configure(1.02f);
            cryptoUsbLed = MakePanel(usb1, "Led", new Color(0.22f, 0.90f, 0.50f), false, true).GetComponent<Image>();
            RectTransform cuLedRt = cryptoUsbLed.GetComponent<RectTransform>();
            cuLedRt.anchorMin = new Vector2(0f, 0.5f); cuLedRt.anchorMax = new Vector2(0f, 0.5f);
            cuLedRt.sizeDelta = new Vector2(14f, 14f); cuLedRt.anchoredPosition = new Vector2(26f, 0f);
            Image u1Icon = Case01IconLibrary.AttachIcon(usb1, "usb", 28f, new Color(0.55f, 0.85f, 1f));
            RectTransform u1IconRt = u1Icon.GetComponent<RectTransform>();
            u1IconRt.anchorMin = new Vector2(0f, 0.5f); u1IconRt.anchorMax = new Vector2(0f, 0.5f);
            u1IconRt.pivot = new Vector2(0.5f, 0.5f);
            u1IconRt.anchoredPosition = new Vector2(54f, 0f);
            cryptoUsbText = MakeText(usb1, "Txt", "USB-1: DHIO CRYPTO TOKEN [INSERTED]", 16, Case01Palette.TextLight, TextAnchor.MiddleLeft, true);
            SetFill(cryptoUsbText.GetComponent<RectTransform>(), 82f, 4f);

            // Rogue BadUSB Slot (Wave 3 Surprise!)
            RectTransform usb2 = MakePanel(ioSide, "USB2_Rogue", new Color(0.32f, 0.08f, 0.10f, 1f), true, true);
            usb2.sizeDelta = new Vector2(0f, 72f);
            rogueUsbBg = usb2.GetComponent<Image>();
            rogueUsbBtn = usb2.gameObject.AddComponent<Button>();
            rogueUsbBtn.targetGraphic = rogueUsbBg;
            rogueUsbBtn.onClick.AddListener(ConfiscateRogueUsb);
            usb2.gameObject.AddComponent<UIHoverFX>().Configure(1.025f);
            rogueUsbLed = MakePanel(usb2, "Led", Case01Palette.MalwareRed, false, true).GetComponent<Image>();
            RectTransform ruLedRt = rogueUsbLed.GetComponent<RectTransform>();
            ruLedRt.anchorMin = new Vector2(0f, 0.5f); ruLedRt.anchorMax = new Vector2(0f, 0.5f);
            ruLedRt.sizeDelta = new Vector2(14f, 14f); ruLedRt.anchoredPosition = new Vector2(26f, 0f);
            rogueUsbText = MakeText(usb2, "Txt", "USB-2: UNKNOWN HID DONGLE (BadUSB) — CLICK TO CONFISCATE!", 16, Color.white, TextAnchor.MiddleLeft, true);
            SetFill(rogueUsbText.GetComponent<RectTransform>(), 54f, 4f);
            usb2.gameObject.SetActive(false);

            // 3. DisplayPort + Audio + Peripherals Strip
            RectTransform miscRow = MakePanel(ioSide, "MiscIO", new Color(0.14f, 0.16f, 0.21f, 1f), false, true);
            miscRow.sizeDelta = new Vector2(0f, 74f);
            HorizontalLayoutGroup mLay = miscRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            mLay.padding = new RectOffset(10, 10, 10, 10); mLay.spacing = 12;
            mLay.childControlWidth = true; mLay.childForceExpandWidth = true; mLay.childControlHeight = true; mLay.childForceExpandHeight = true;

            MakeButton(miscRow, "DPBtn", "DP-1: Monitor Signal OK", new Color(0.18f, 0.22f, 0.28f), Case01Palette.TextLight, 14, () =>
                SetFeedback("DisplayPort locked to 1920x1080 @ 60Hz.", Case01Palette.FocusCyan));
            MakeButton(miscRow, "AudioBtn", "3.5mm Audio: Mute/Unmute", new Color(0.18f, 0.22f, 0.28f), Case01Palette.TextLight, 14, () =>
            {
                SoundManager.Instance?.ToggleMute();
                SetFeedback(SoundManager.Instance != null && SoundManager.Instance.IsMuted ? "Audio line muted." : "Audio line active.", Case01Palette.TextLight);
            });

            // 4. PSU Master Switch
            RectTransform psuCard = MakePanel(ioSide, "PSUBackplate", new Color(0.15f, 0.16f, 0.19f, 1f), true, true);
            psuCard.sizeDelta = new Vector2(0f, 92f);
            psuSwitchBg = psuCard.GetComponent<Image>();
            psuSwitchBtn = psuCard.gameObject.AddComponent<Button>();
            psuSwitchBtn.targetGraphic = psuSwitchBg;
            psuSwitchBtn.onClick.AddListener(TriggerHardReboot);
            psuCard.gameObject.AddComponent<UIHoverFX>().Configure(1.02f);
            psuSwitchText = MakeText(psuCard, "PsuTxt",
                "<b>PSU MASTER SWITCH  [ I / O ]  —  HARD REBOOT</b>\n<color=#CBD5E1>Clears transient browser pop-ups (+4s shift time) — does not purge active Defender breaches</color>",
                15, Case01Palette.TextLight, TextAnchor.MiddleLeft, false);
            SetFill(psuSwitchText.GetComponent<RectTransform>(), 20f, 6f);

            // Right Side: Hardware Diagnostics & Status
            RectTransform diagSide = MakePanel(panelRoot, "DiagnosticsPanel", Case01Palette.GlassPanel, false, true);
            diagSide.anchorMin = new Vector2(0.61f, 0.11f); diagSide.anchorMax = new Vector2(0.975f, 0.89f);
            diagSide.offsetMin = Vector2.zero; diagSide.offsetMax = Vector2.zero;
            Outline dOl = diagSide.gameObject.AddComponent<Outline>();
            dOl.effectColor = Case01Palette.GlassBorder; dOl.effectDistance = new Vector2(1.5f, -1.5f);

            diagnosticsText = MakeText(diagSide, "DiagTxt", "", 17, Case01Palette.TextLight, TextAnchor.UpperLeft, false);
            if (monoFont != null) diagnosticsText.font = monoFont;
            SetFill(diagnosticsText.GetComponent<RectTransform>(), 24f, 24f);

            // Bottom Feedback Strip
            RectTransform foot = MakePanel(panelRoot, "FooterBar", new Color(0.08f, 0.10f, 0.14f, 1f), false, false);
            foot.anchorMin = new Vector2(0f, 0f); foot.anchorMax = new Vector2(1f, 0.09f);
            foot.offsetMin = Vector2.zero; foot.offsetMax = Vector2.zero;
            actionFeedbackText = MakeText(foot, "FbTxt", "Click any rear I/O port to inspect or disconnect.", 16, Case01Palette.TextMuted, TextAnchor.MiddleLeft, true);
            SetFill(actionFeedbackText.GetComponent<RectTransform>(), 28f, 4f);

            // Reboot Curtain
            RectTransform rCurtain = MakePanel(panelRoot, "RebootCurtain", new Color(0.02f, 0.03f, 0.05f, 0.96f), true, false);
            SetFill(rCurtain, 0f, 0f);
            rebootCurtainText = MakeText(rCurtain, "RTxt", "REBOOTING...", 24, Case01Palette.FocusCyan, TextAnchor.MiddleCenter, true);
            if (monoFont != null) rebootCurtainText.font = monoFont;
            SetFill(rebootCurtainText.GetComponent<RectTransform>(), 40f, 40f);
            rebootCurtainObj = rCurtain.gameObject;
            rebootCurtainObj.SetActive(false);
        }

        private RectTransform MakePanel(Transform parent, string name, Color col, bool raycast, bool rounded)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            Image img = go.AddComponent<Image>();
            img.color = col; img.raycastTarget = raycast;
            if (rounded && roundedSprite != null) { img.sprite = roundedSprite; img.type = Image.Type.Sliced; }
            return rt;
        }

        private Text MakeText(Transform parent, string name, string content, int size, Color col, TextAnchor align, bool bold)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            Text t = go.AddComponent<Text>();
            t.font = uiFont; t.fontSize = size;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.color = col; t.alignment = align; t.supportRichText = true; t.raycastTarget = false; t.text = content;
            return t;
        }

        private Button MakeButton(Transform parent, string name, string label, Color bgCol, Color txtCol, int size, UnityEngine.Events.UnityAction onClick)
        {
            RectTransform rt = MakePanel(parent, name, bgCol, true, true);
            Button btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = rt.GetComponent<Image>();
            btn.onClick.AddListener(onClick);
            rt.gameObject.AddComponent<UIHoverFX>().Configure(1.03f);
            Text t = MakeText(rt, "Lbl", label, size, txtCol, TextAnchor.MiddleCenter, true);
            SetFill(t.GetComponent<RectTransform>(), 8f, 4f);
            return btn;
        }

        private static void SetFill(RectTransform rt, float padX, float padY)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY); rt.offsetMax = new Vector2(-padX, -padY);
        }
    }
}
