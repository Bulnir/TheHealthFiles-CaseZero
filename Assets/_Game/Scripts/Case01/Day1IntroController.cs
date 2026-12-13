using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles
{
    /// <summary>
    /// Handles the Day 1 Morning Arrival Intro & PC Cold-Boot Sequence (zero edits to OfficeScene.unity):
    /// 1. Morning title card + swinging Glass Entrance Door + gentle head-bob walk-in to VP_Desk.
    /// 2. Cold office state (Desk Lamp OFF, PC Tower & Monitor OFF, PSU rear cord unplugged).
    /// 3. Interactive rear PSU plug-in triggers a 7.5s UEFI BIOS POST -> HealthOS 26.2 boot on the 3D Monitor.
    /// 4. Once boot finishes & Lock Screen appears, Director Elena Ferretti's phone rings immediately.
    /// </summary>
    public class Day1IntroController : MonoBehaviour
    {
        public static Day1IntroController Instance { get; private set; }

        public bool HasStartedIntro { get; private set; }
        public bool IsWalkInPlaying { get; private set; }
        public bool IsWaitingForPower { get; private set; }
        public bool IsBooting { get; private set; }
        public bool IsIntroComplete { get; private set; }
        public bool IsWaitingForMorningNews { get; private set; }
        public bool HasReadMorningNews { get; private set; }
        public bool IsBlockingPhone => !IsIntroComplete || IsWaitingForMorningNews;

        private Coroutine morningNewsCallRoutine;

        private Canvas overlayCanvas;
        private CanvasGroup fadeGroup;
        private Image fadeBg;
        private GameObject titleBannerObj;
        private Text titleBannerText;

        private static readonly string[] BiosPostLines =
        {
            "DHIO-UEFI v4.21  (Workstation-12)  ·  POLIMI eHealth Lab",
            "CPU: Intel Core i7-13700 @ 2.10GHz   |   RAM: 32768 MB DDR5 OK",
            "NVMe0: DHIO_CASE_VAULT (Encrypted)   |   TPM 2.0: Verified",
            "USB-1: DHIO Crypto Token Detected    |   NIC ETH0: Link Ready",
            "PCIe-0: DisplayPort / HDMI Output Connected (1920x1080)",
            "<color=#6EE7B7>POST Complete — Booting HealthOS 26.2 LTS...</color>"
        };

        private static readonly string[] BootStages =
        {
            "Initializing HealthOS 26.2 Kernel...",
            "Mounting Encrypted DHIO Case Vault...",
            "Loading HealthFind Browser & Defender Signatures...",
            "Preparing Lock Screen & Office Telemetry..."
        };

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            BuildIntroCanvas();
        }

        private void Start()
        {
            if (!IsIntroComplete)
            {
                Case01ShiftManager.Instance?.SetInitialPoweredOffState();
                OfficePropInteractions.Instance?.SetDeskLampOn(true, playSound: false);
                WorldSpaceMonitorOS.Instance?.SetPowerBootVisual(MonitorPowerVisual.PoweredOff, 0f, "", "", 1f);
                Case01HardwarePanel.Instance?.RefreshAll();
                CaseZeroHUD.Instance?.RefreshObjectiveDisplay();
            }
        }

        public string GetActiveIntroObjective()
        {
            if (IsWaitingForPower)
            {
                return "Turn on your computer||Check the back of the PC tower";
            }
            if (IsBooting)
            {
                return "Your computer is starting||Give it a few seconds";
            }
            if (IsWaitingForMorningNews)
            {
                return "Read the morning news||Open the browser on your computer";
            }
            return null;
        }

        public void NotifyOpenedMorningNews()
        {
            if (!IsWaitingForMorningNews || morningNewsCallRoutine != null) return;
            morningNewsCallRoutine = StartCoroutine(MorningNewsToCallRoutine());
        }

        private IEnumerator MorningNewsToCallRoutine()
        {
            yield return new WaitForSecondsRealtime(4.0f);
            IsWaitingForMorningNews = false;
            HasReadMorningNews = true;
            morningNewsCallRoutine = null;

            CaseZeroHUD.Instance?.RefreshObjectiveDisplay();
            RingingPhoneEffect.Instance?.TriggerImmediateRing();
            MissionManager.Instance?.NotifyStatus("Incoming call on Desk Telephone (EXT. 5001 — Dir. Elena Ferretti)! Step out and answer your phone.");

            if (Case01DesktopOS.Instance != null && Case01DesktopOS.Instance.IsOpen)
            {
                Case01DesktopOS.Instance.ShowOSToast(
                    "INCOMING CALL — EXT. 5001",
                    "Director Elena Ferretti is calling on your Desk Phone! Click here or press [Esc] to answer.",
                    false,
                    () => Case01DesktopOS.Instance?.CloseToOffice(true));
            }
        }

        public void PlayMorningArrivalIntro(System.Action onScreenCovered = null)
        {
            if (HasStartedIntro || IsIntroComplete) return;
            HasStartedIntro = true;
            StartCoroutine(MorningArrivalRoutine(onScreenCovered));
        }

        public void OnPcPoweredOnFromRear()
        {
            if (IsBooting || IsIntroComplete) return;
            StartCoroutine(PcBootSequenceRoutine());
        }

        public void PlayWarmRebootSequence()
        {
            if (IsBooting) return;
            StartCoroutine(WarmRebootRoutine());
        }

        public void ForceCompleteForReplayOrDay2()
        {
            StopAllCoroutines();
            HasStartedIntro = true;
            IsWalkInPlaying = false;
            IsWaitingForPower = false;
            IsBooting = false;
            IsIntroComplete = true;
            IsWaitingForMorningNews = false;
            HasReadMorningNews = true;
            morningNewsCallRoutine = null;

            if (overlayCanvas != null) overlayCanvas.gameObject.SetActive(false);
            if (CameraViewpointController.Instance != null)
            {
                CameraViewpointController.Instance.ClearTemporaryOverridePose();
                CameraViewpointController.Instance.IsCameraLockedByModal = false;
            }

            Case01ShiftManager.Instance?.ForcePcOnline();
            WorldSpaceMonitorOS.Instance?.SetPowerBootVisual(MonitorPowerVisual.Online, 1f, "", "", 0f);
            WorldSpaceMonitorOS.Instance?.RefreshLiveMirror();
            Case01HardwarePanel.Instance?.RefreshAll();
            CaseZeroHUD.Instance?.RefreshIntroState();
        }

        private IEnumerator MorningArrivalRoutine(System.Action onScreenCovered)
        {
            IsWalkInPlaying = true;
            var camCtrl = CameraViewpointController.Instance;
            if (camCtrl != null)
            {
                camCtrl.IsCameraLockedByModal = true;
            }
            CaseZeroHUD.Instance?.RefreshIntroState();

            overlayCanvas.gameObject.SetActive(true);
            fadeBg.color = new Color(0.035f, 0.05f, 0.09f, 1f);
            fadeGroup.alpha = 0f;
            titleBannerObj.SetActive(true);
            titleBannerText.text =
                "<size=16><color=#FDE047>DAY 1  •  08:50 AM</color></size>\n\n" +
                "<b>DHIO Investigation Office — Room 504</b>\n" +
                "<size=18><color=#94A3B8>First Morning Shift  •  Workstation Setup</color></size>";

            float fadeIn = 0f;
            while (fadeIn < 0.35f)
            {
                fadeIn += Time.unscaledDeltaTime;
                fadeGroup.alpha = Mathf.Clamp01(fadeIn / 0.35f);
                yield return null;
            }
            fadeGroup.alpha = 1f;
            onScreenCovered?.Invoke();

            // Resolve live VP_Desk pose so walk-in lands seamlessly on the active desk viewpoint
            Vector3 deskPos = new Vector3(0f, 1.44f, 0.36f);
            Quaternion deskRot = Quaternion.LookRotation(new Vector3(0f, 1.05f, 1.45f) - deskPos);
            if (camCtrl != null)
            {
                foreach (CameraViewpoint vp in camCtrl.Viewpoints)
                {
                    if (vp != null && vp.viewpointId == "Desk")
                    {
                        deskPos = vp.transform.position;
                        deskRot = vp.transform.rotation;
                        break;
                    }
                }
            }

            // Start outside in the hallway (~1.2m in front of the Glass Entrance Door), walk forward to beside the chair, then sit & pivot to desk
            Vector3 p0 = new Vector3(-1.75f, 1.62f, 4.75f);
            Vector3 p1 = new Vector3(-1.72f, 1.61f, 3.05f);
            Vector3 p2 = new Vector3(-1.52f, 1.59f, 0.85f);
            Vector3 p3 = new Vector3(deskPos.x - 0.52f, deskPos.y + 0.14f, deskPos.z);

            Quaternion startLook = ComputeForwardWalkRotation(p0, p1, p2, p3, 0f);
            if (camCtrl != null)
            {
                camCtrl.SetTemporaryOverridePose(p0, startLook);
            }
            if (Camera.main != null)
            {
                Camera.main.transform.SetPositionAndRotation(p0, startLook);
            }

            yield return new WaitForSecondsRealtime(0.95f);

            // Swing Glass Entrance Door inward (+Y around left hinge) & reveal hallway threshold
            titleBannerObj.SetActive(false);
            Transform doorPivot = OfficeWorldEnricher.Instance != null ? OfficeWorldEnricher.Instance.DoorSwingPivot : null;
            SoundManager.Instance?.Play("drawer_slide", 0.35f);

            float openElapsed = 0f;
            while (openElapsed < 0.55f)
            {
                openElapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(openElapsed / 0.55f);
                if (doorPivot != null)
                {
                    doorPivot.localRotation = Quaternion.Euler(0f, Mathf.SmoothStep(0f, 62f, u), 0f);
                }
                fadeGroup.alpha = 1f - Mathf.SmoothStep(0f, 1f, u);
                yield return null;
            }
            fadeGroup.alpha = 0f;

            // Phase A (u: 0.00 -> 0.76): Walk purely forward along smooth curve into Room 504 around desk to side of chair
            // Phase B (u: 0.76 -> 1.00): Sit down into chair & smoothly pivot ~90 deg left to face the monitor (VP_Desk)
            const float totalDuration = 4.25f;
            const float walkSplit = 0.76f;
            float walkElapsed = 0f;
            int lastStepIdx = -1;
            Quaternion arriveRot = ComputeForwardWalkRotation(p0, p1, p2, p3, 1f);

            while (walkElapsed < totalDuration)
            {
                walkElapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(walkElapsed / totalDuration);

                // Close glass entrance door gently behind us once cleanly inside Room 504
                if (doorPivot != null && u >= 0.36f)
                {
                    float closeU = Mathf.Clamp01((u - 0.36f) / 0.26f);
                    doorPivot.localRotation = Quaternion.Euler(0f, Mathf.SmoothStep(62f, 0f, closeU), 0f);
                }

                Vector3 camPos;
                Quaternion camRot;

                if (u <= walkSplit)
                {
                    float rawWalkU = Mathf.Clamp01(u / walkSplit);
                    float walkU = Mathf.SmoothStep(0f, 1f, rawWalkU);
                    Vector3 basePos = EvaluateWalkSpline(p0, p1, p2, p3, walkU);

                    float walkWeight = 1f - Mathf.SmoothStep(0.78f, 1.0f, rawWalkU);
                    float stepPhase = rawWalkU * 5.0f;
                    int stepIdx = Mathf.FloorToInt(stepPhase);
                    if (stepIdx > lastStepIdx && rawWalkU < 0.92f)
                    {
                        lastStepIdx = stepIdx;
                        Case01AudioSynth.Instance?.PlayFootstep(stepIdx % 2 == 1);
                    }

                    float bobY = Mathf.Abs(Mathf.Sin(stepPhase * Mathf.PI)) * 0.025f * walkWeight;
                    float swayX = Mathf.Sin(stepPhase * Mathf.PI) * 0.011f * walkWeight;
                    camPos = basePos + new Vector3(swayX, bobY, 0f);
                    camRot = ComputeForwardWalkRotation(p0, p1, p2, p3, walkU);
                }
                else
                {
                    float sitT = Mathf.SmoothStep(0f, 1f, (u - walkSplit) / (1f - walkSplit));
                    float sitDip = -0.020f * Mathf.Sin(sitT * Mathf.PI);
                    camPos = Vector3.Lerp(p3, deskPos, sitT) + new Vector3(0f, sitDip, 0f);
                    camRot = Quaternion.Slerp(arriveRot, deskRot, sitT);
                }

                camCtrl?.SetTemporaryOverridePose(camPos, camRot);
                yield return null;
            }

            if (doorPivot != null) doorPivot.localRotation = Quaternion.identity;
            overlayCanvas.gameObject.SetActive(false);

            if (camCtrl != null)
            {
                camCtrl.ClearTemporaryOverridePose();
                camCtrl.JumpToViewpointImmediate("Desk");
                camCtrl.IsCameraLockedByModal = false;
            }

            IsWalkInPlaying = false;
            IsWaitingForPower = true;
            CaseZeroHUD.Instance?.RefreshIntroState();
            MissionManager.Instance?.NotifyStatus("Welcome to Room 504! Your workstation is powered OFF — click the PC Tower (right) to plug in the power cord.");
        }

        private IEnumerator PcBootSequenceRoutine()
        {
            IsWaitingForPower = false;
            IsBooting = true;
            Case01ShiftManager.Instance?.SetPcBooting(true);
            CaseZeroHUD.Instance?.RefreshObjectiveDisplay();

            yield return BootVisualsRoutine();

            IsBooting = false;
            IsIntroComplete = true;
            IsWaitingForMorningNews = true;
            HasReadMorningNews = false;
            Case01ShiftManager.Instance?.SetPcBooting(false);
            WorldSpaceMonitorOS.Instance?.SetPowerBootVisual(MonitorPowerVisual.Online, 1f, "", "", 0f);
            WorldSpaceMonitorOS.Instance?.RefreshLiveMirror();
            Case01HardwarePanel.Instance?.RefreshAll();
            CaseZeroHUD.Instance?.RefreshObjectiveDisplay();

            yield return PostBootRoutine();
        }

        /// <summary>Plays only the monitor boot animation (BIOS -> HealthOS splash), without any Day 1 story flags. Used by Day 0.</summary>
        public void PlayBootVisualsOnly(System.Action onDone)
        {
            StartCoroutine(BootVisualsOnlyRoutine(onDone));
        }

        private IEnumerator BootVisualsOnlyRoutine(System.Action onDone)
        {
            Case01ShiftManager.Instance?.SetPcBooting(true);
            yield return BootVisualsRoutine();
            Case01ShiftManager.Instance?.SetPcBooting(false);
            WorldSpaceMonitorOS.Instance?.SetPowerBootVisual(MonitorPowerVisual.Online, 1f, "", "", 0f);
            WorldSpaceMonitorOS.Instance?.RefreshLiveMirror();
            Case01HardwarePanel.Instance?.RefreshAll();
            onDone?.Invoke();
        }

        private IEnumerator BootVisualsRoutine()
        {
            // Phase 1: UEFI BIOS POST (0.0s -> 2.6s)
            const float biosDuration = 2.6f;
            float elapsed = 0f;
            bool beepPlayed = false;
            int lastShownLines = -1;

            while (elapsed < biosDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                if (!beepPlayed && elapsed >= 0.45f)
                {
                    beepPlayed = true;
                    Case01AudioSynth.Instance?.PlayBiosBeep();
                }

                int linesToShow = Mathf.Clamp(Mathf.FloorToInt((elapsed / 2.25f) * BiosPostLines.Length) + 1, 1, BiosPostLines.Length);
                if (linesToShow != lastShownLines)
                {
                    lastShownLines = linesToShow;
                    StringBuilder sb = new StringBuilder();
                    for (int i = 0; i < linesToShow; i++)
                    {
                        sb.AppendLine(BiosPostLines[i]);
                    }
                    WorldSpaceMonitorOS.Instance?.SetPowerBootVisual(MonitorPowerVisual.BiosPost, 0f, sb.ToString(), "", 1f);
                }
                yield return null;
            }

            // Phase 2: HealthOS 26.2 Loading Splash (2.6s -> 7.0s)
            const float loadDuration = 4.4f;
            elapsed = 0f;
            while (elapsed < loadDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / loadDuration);
                float eased = Mathf.SmoothStep(0f, 1f, u);
                int stageIdx = Mathf.Clamp(Mathf.FloorToInt(u * BootStages.Length), 0, BootStages.Length - 1);
                WorldSpaceMonitorOS.Instance?.SetPowerBootVisual(MonitorPowerVisual.OsLoading, eased, "", BootStages[stageIdx], 1f);
                yield return null;
            }

            // Phase 3: Startup Chime + Smooth Cross-fade into 09:00 Lock Screen (7.0s -> 7.5s)
            Case01AudioSynth.Instance?.PlayOsStartupChime();
            const float fadeOutDuration = 0.5f;
            elapsed = 0f;
            while (elapsed < fadeOutDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float alpha = 1f - Mathf.Clamp01(elapsed / fadeOutDuration);
                WorldSpaceMonitorOS.Instance?.SetPowerBootVisual(MonitorPowerVisual.OsLoading, 1f, "", "Welcome to HealthOS 26.2", alpha);
                yield return null;
            }
        }

        private IEnumerator PostBootRoutine()
        {
            yield return new WaitForSecondsRealtime(0.45f);
            MissionManager.Instance?.NotifyStatus("HealthOS 26.2 online! Click your Office Computer to read today's HealthWire Daily headlines.");
        }

        private IEnumerator WarmRebootRoutine()
        {
            IsBooting = true;
            Case01ShiftManager.Instance?.SetPcBooting(true);
            Case01HardwarePanel.Instance?.RefreshAll();
            CaseZeroHUD.Instance?.RefreshObjectiveDisplay();

            string[] warmLines =
            {
                "DHIO-UEFI v4.21  (Workstation-12)  ·  WARM REBOOT",
                "CPU & Memory Check: 32768 MB DDR5 OK",
                "Flushing Volatile Browser & Adware Session Buffers...",
                "<color=#6EE7B7>Hard Reset Clean — Transient Adware Purged. Booting HealthOS 26.2...</color>"
            };

            const float biosDur = 1.7f;
            float elapsed = 0f;
            bool beepPlayed = false;
            int lastShown = -1;
            while (elapsed < biosDur)
            {
                elapsed += Time.unscaledDeltaTime;
                if (!beepPlayed && elapsed >= 0.30f)
                {
                    beepPlayed = true;
                    Case01AudioSynth.Instance?.PlayBiosBeep();
                }
                int linesToShow = Mathf.Clamp(Mathf.FloorToInt((elapsed / 1.40f) * warmLines.Length) + 1, 1, warmLines.Length);
                if (linesToShow != lastShown)
                {
                    lastShown = linesToShow;
                    StringBuilder sb = new StringBuilder();
                    for (int i = 0; i < linesToShow; i++) sb.AppendLine(warmLines[i]);
                    WorldSpaceMonitorOS.Instance?.SetPowerBootVisual(MonitorPowerVisual.BiosPost, 0f, sb.ToString(), "", 1f);
                }
                yield return null;
            }

            const float loadDur = 2.7f;
            elapsed = 0f;
            while (elapsed < loadDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / loadDur);
                float eased = Mathf.SmoothStep(0f, 1f, u);
                int stageIdx = Mathf.Clamp(Mathf.FloorToInt(u * BootStages.Length), 0, BootStages.Length - 1);
                WorldSpaceMonitorOS.Instance?.SetPowerBootVisual(MonitorPowerVisual.OsLoading, eased, "", BootStages[stageIdx], 1f);
                yield return null;
            }

            Case01AudioSynth.Instance?.PlayOsStartupChime();
            const float fadeDur = 0.4f;
            elapsed = 0f;
            while (elapsed < fadeDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float alpha = 1f - Mathf.Clamp01(elapsed / fadeDur);
                WorldSpaceMonitorOS.Instance?.SetPowerBootVisual(MonitorPowerVisual.OsLoading, 1f, "", "Resuming HealthOS 26.2 Session...", alpha);
                yield return null;
            }

            IsBooting = false;
            IsIntroComplete = true;
            Case01ShiftManager.Instance?.SetPcBooting(false);
            WorldSpaceMonitorOS.Instance?.SetPowerBootVisual(MonitorPowerVisual.Online, 1f, "", "", 0f);
            WorldSpaceMonitorOS.Instance?.RefreshLiveMirror();
            Case01HardwarePanel.Instance?.RefreshAll();
            CaseZeroHUD.Instance?.RefreshObjectiveDisplay();
            MissionManager.Instance?.NotifyStatus("HealthOS 26.2 reboot complete — transient adware pop-ups cleared!");
        }

        private static Vector3 EvaluateWalkSpline(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            // Gentle clamped phantom endpoints so Catmull-Rom keeps the path cleanly outside the desk (x <= -1.35)
            Vector3 g0 = p0 + (p0 - p1) * 0.5f;
            Vector3 g3 = p3 + (p3 - p2) * 0.5f;

            t = Mathf.Clamp01(t);
            if (t < 1f / 3f)
            {
                return EvaluateCatmullRom(g0, p0, p1, p2, t * 3f);
            }
            if (t < 2f / 3f)
            {
                return EvaluateCatmullRom(p0, p1, p2, p3, (t - 1f / 3f) * 3f);
            }
            return EvaluateCatmullRom(p1, p2, p3, g3, (t - 2f / 3f) * 3f);
        }

        private static Vector3 EvaluateCatmullRom(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (
                (2f * b) +
                (-a + c) * t +
                (2f * a - 5f * b + 4f * c - d) * t2 +
                (-a + 3f * b - 3f * c + d) * t3);
        }

        private static Quaternion ComputeForwardWalkRotation(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float walkU)
        {
            Vector3 ahead = EvaluateWalkSpline(p0, p1, p2, p3, Mathf.Min(1f, walkU + 0.03f));
            Vector3 behind = EvaluateWalkSpline(p0, p1, p2, p3, Mathf.Max(0f, walkU - 0.01f));
            Vector3 moveDir = ahead - behind;
            moveDir.y = 0f;
            if (moveDir.sqrMagnitude < 0.0001f) moveDir = Vector3.back;
            moveDir.Normalize();
            Vector3 lookDir = (moveDir + Vector3.down * 0.11f).normalized;
            return Quaternion.LookRotation(lookDir, Vector3.up);
        }

        private void BuildIntroCanvas()
        {
            GameObject cGo = new GameObject("Day1IntroCanvas");
            cGo.transform.SetParent(transform, false);
            overlayCanvas = cGo.AddComponent<Canvas>();
            overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            overlayCanvas.sortingOrder = 42;

            CanvasScaler scaler = cGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            cGo.AddComponent<GraphicRaycaster>();
            fadeGroup = cGo.AddComponent<CanvasGroup>();

            GameObject bgGo = new GameObject("FadeBackdrop");
            bgGo.transform.SetParent(cGo.transform, false);
            RectTransform bgRt = bgGo.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
            fadeBg = bgGo.AddComponent<Image>();
            fadeBg.color = new Color(0.035f, 0.05f, 0.09f, 1f);

            GameObject tGo = new GameObject("MorningTitleBanner");
            tGo.transform.SetParent(cGo.transform, false);
            RectTransform tRt = tGo.AddComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.15f, 0.35f); tRt.anchorMax = new Vector2(0.85f, 0.65f);
            tRt.offsetMin = Vector2.zero; tRt.offsetMax = Vector2.zero;
            titleBannerText = tGo.AddComponent<Text>();
            titleBannerText.font = Case01Palette.LoadCrispFont();
            titleBannerText.fontSize = 32;
            titleBannerText.color = Color.white;
            titleBannerText.alignment = TextAnchor.MiddleCenter;
            titleBannerText.supportRichText = true;
            titleBannerObj = tGo;
            titleBannerObj.SetActive(false);

            overlayCanvas.gameObject.SetActive(false);
        }
    }
}
