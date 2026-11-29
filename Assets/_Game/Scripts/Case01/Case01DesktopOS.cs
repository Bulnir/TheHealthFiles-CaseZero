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
    /// Modern 1920x1080 Screen-Space HealthOS 26.2 Desktop Shell.
    /// Features bespoke anti-aliased icons (Case01IconLibrary), dark-glass taskbar with active pills,
    /// live LAN/Module/Defender system tray, Windows-11 Start Menu, and seamless 3D office transitions.
    /// </summary>
    public class Case01DesktopOS : MonoBehaviour
    {
        public static Case01DesktopOS Instance { get; private set; }

        public bool IsOpen { get; private set; }
        public bool IsTransitioning => isTransitioning;
        public static int LastEscapeConsumedFrame { get; set; } = -1;
        public string ActiveAppId { get; private set; } = ""; // "" = Desktop visible
        public string LastWindowAppId { get; private set; } = "";
        public event Action<bool> OnWorkstationVisibilityChanged;

        private Canvas rootCanvas;
        private CanvasGroup rootGroup;
        private RectTransform desktopRootRect;
        private Font uiFont;
        private Font monoFont;
        private Sprite roundedSprite;

        // Window Chrome & Containers
        private GameObject appWindowFrame;
        private Image appWindowTitleIcon;
        private Text appWindowTitleText;
        private GameObject startMenuObj;
        private readonly Dictionary<string, GameObject> appContainers = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, Button> taskbarAppBtns = new Dictionary<string, Button>();
        private readonly Dictionary<string, Image> taskbarAppBgs = new Dictionary<string, Image>();
        private readonly Dictionary<string, GameObject> taskbarUnderlines = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, Text> badgeTexts = new Dictionary<string, Text>();
        private readonly Dictionary<string, GameObject> badgeObjs = new Dictionary<string, GameObject>();

        // Desktop Widget & Tray
        private Text desktopWidgetText;
        private Text trayClockText;
        private Image trayClockBg;
        private readonly Image[] trayCitationDots = new Image[Case01ShiftManager.MaxCitations];
        private Button trayLanBtn;
        private Image trayLanBg;
        private Image trayLanIcon;
        private Text trayLanText;
        private Button trayDefenderBtn;
        private Image trayDefenderBg;
        private Text trayDefenderText;
        private Button trayMuteBtn;
        private Image trayMuteIcon;
        private Button trayCallBtn;

        // Bottom-right Live OS Toast
        private RectTransform osToastRect;
        private Image osToastBg;
        private Text osToastTitleText;
        private Text osToastBodyText;
        private Button osToastActionBtn;
        private Button osToastCloseBtn;
        private Action osToastCallback;
        private Coroutine toastRoutine;

        private RectTransform threatOverlayRoot;
        private bool isTransitioning;
        private float trayRefreshTimer;
        private Coroutine transitionRoutine;
        private Coroutine shakeRoutine;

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
            roundedSprite = Case01IconLibrary.CrispCardSprite;

            BuildDesktopOS();
            rootCanvas.gameObject.SetActive(false);
        }

        private void Start()
        {
            if (Case01DesktopApps.Instance != null)
            {
                Case01DesktopApps.Instance.BuildAllApps(
                    appContainers["mail"].transform,
                    appContainers["chat"].transform,
                    appContainers["files"].transform,
                    appContainers["policy"].transform,
                    appContainers["notes"].transform,
                    appContainers["recycle"].transform,
                    uiFont, monoFont, roundedSprite);
            }

            if (Case01BreachMinigame.Instance != null)
            {
                Case01BreachMinigame.Instance.BuildInto(appContainers["defender"].transform, uiFont, monoFont, roundedSprite);
            }

            if (Case01WorkstationUI.Instance != null)
            {
                Case01WorkstationUI.Instance.MountIntoBrowserContainer(appContainers["browser"].transform, uiFont, monoFont, roundedSprite);
            }

            if (Case01ThreatController.Instance != null)
            {
                Case01ThreatController.Instance.InitializeOverlay(threatOverlayRoot, uiFont, monoFont, roundedSprite);
            }

            if (Case01ShiftManager.Instance != null)
            {
                Case01ShiftManager.Instance.OnShiftStateChanged += RefreshSystemTrayAndBadges;
                Case01ShiftManager.Instance.OnInfectionChanged += HandleInfectionChanged;
                Case01ShiftManager.Instance.OnHardwareStateChanged += RefreshSystemTrayAndBadges;
                Case01ShiftManager.Instance.OnShiftFailed += HandleShiftFailed;
            }
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.OnAudioSettingsChanged += RefreshSystemTrayAndBadges;
            }

            RefreshSystemTrayAndBadges();
        }

        private void OnDestroy()
        {
            if (Case01ShiftManager.Instance != null)
            {
                Case01ShiftManager.Instance.OnShiftStateChanged -= RefreshSystemTrayAndBadges;
                Case01ShiftManager.Instance.OnInfectionChanged -= HandleInfectionChanged;
                Case01ShiftManager.Instance.OnHardwareStateChanged -= RefreshSystemTrayAndBadges;
                Case01ShiftManager.Instance.OnShiftFailed -= HandleShiftFailed;
            }
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.OnAudioSettingsChanged -= RefreshSystemTrayAndBadges;
            }
        }

        private void HandleShiftFailed(string reason)
        {
            if (IsOpen && ActiveAppId != "browser")
            {
                OpenApp("browser", playSound: false);
            }
            RefreshSystemTrayAndBadges();
        }

        private void HandleInfectionChanged(bool infected)
        {
            RefreshSystemTrayAndBadges();
            Case01BreachMinigame.Instance?.RefreshView();
        }

        private void Update()
        {
            if (!IsOpen) return;

            trayRefreshTimer += Time.unscaledDeltaTime;
            if (trayRefreshTimer >= 0.25f)
            {
                trayRefreshTimer = 0f;
                RefreshSystemTrayAndBadges();
            }

            if (isTransitioning) return;

            bool esc = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) esc = true;
#else
            if (Input.GetKeyDown(KeyCode.Escape)) esc = true;
#endif
            if (esc)
            {
                LastEscapeConsumedFrame = Time.frameCount;
                if (startMenuObj != null && startMenuObj.activeSelf)
                {
                    startMenuObj.SetActive(false);
                    SoundManager.Instance?.Play("ui_click", 0.35f);
                }
                else if (ActiveAppId == "browser" && Case01WorkstationUI.Instance != null && Case01WorkstationUI.Instance.TryConsumeEscape())
                {
                    SoundManager.Instance?.Play("ui_click", 0.30f);
                }
                else
                {
                    CloseToOffice(returnToDesk: true);
                }
            }
        }

        public void OpenFromMonitorClick()
        {
            if (IsOpen || isTransitioning) return;
            if (Case01HardwarePanel.Instance != null && (Case01HardwarePanel.Instance.IsOpen || Case01HardwarePanel.Instance.IsRebooting)) return;
            if (Case01ShiftManager.Instance != null && !Case01ShiftManager.Instance.IsDisplayCableConnected)
            {
                SoundManager.Instance?.Play("wrong_buzz", 0.55f);
                MissionManager.Instance?.NotifyStatus("Monitor shows NO SIGNAL — click the PC Tower on your desk and plug the Display/HDMI cable back in!");
                return;
            }
            if (transitionRoutine != null) StopCoroutine(transitionRoutine);
            transitionRoutine = StartCoroutine(OpenRoutine());
        }

        public void CloseToOffice(bool returnToDesk = true, bool triggerPhoneAfter = false)
        {
            if (!IsOpen || isTransitioning) return;
            if (transitionRoutine != null) StopCoroutine(transitionRoutine);
            transitionRoutine = StartCoroutine(CloseRoutine(returnToDesk, triggerPhoneAfter));
        }

        private IEnumerator OpenRoutine()
        {
            isTransitioning = true;
            if (shakeRoutine != null) { StopCoroutine(shakeRoutine); shakeRoutine = null; }
            if (desktopRootRect != null) desktopRootRect.anchoredPosition = Vector2.zero;

            if (CameraViewpointController.Instance != null)
            {
                CameraViewpointController.Instance.MoveToViewpoint("Computer");
                CameraViewpointController.Instance.IsCameraLockedByModal = true;
            }

            yield return new WaitForSecondsRealtime(0.32f);
            Case01ShiftManager.Instance?.StartShiftIfReady();

            IsOpen = true;
            OnWorkstationVisibilityChanged?.Invoke(true);
            rootCanvas.gameObject.SetActive(true);
            rootGroup.alpha = 0f;
            desktopRootRect.anchoredPosition = Vector2.zero;
            desktopRootRect.localScale = new Vector3(0.96f, 0.96f, 1f);
            Case01AudioSynth.Instance?.PlayMonitorHum(true);

            if (!string.IsNullOrEmpty(LastWindowAppId))
            {
                OpenApp(LastWindowAppId, playSound: false);
            }
            else
            {
                MinimizeToDesktop(playSound: false);
            }
            RefreshSystemTrayAndBadges();

            yield return Case01Palette.TweenUnscaled(0.20f, t =>
            {
                rootGroup.alpha = t;
                float s = Mathf.Lerp(0.96f, 1f, t);
                desktopRootRect.localScale = new Vector3(s, s, 1f);
            }, Case01Palette.OutCubic);

            desktopRootRect.localScale = Vector3.one;
            isTransitioning = false;
            transitionRoutine = null;
        }

        private IEnumerator CloseRoutine(bool returnToDesk, bool triggerPhoneAfter)
        {
            isTransitioning = true;
            DismissOSToast();
            if (shakeRoutine != null) { StopCoroutine(shakeRoutine); shakeRoutine = null; }
            if (desktopRootRect != null) desktopRootRect.anchoredPosition = Vector2.zero;
            if (startMenuObj != null) startMenuObj.SetActive(false);
            Case01AudioSynth.Instance?.PlayMonitorHum(false);

            yield return Case01Palette.TweenUnscaled(0.16f, t =>
            {
                rootGroup.alpha = 1f - t;
                float s = Mathf.Lerp(1f, 0.96f, t);
                desktopRootRect.localScale = new Vector3(s, s, 1f);
            }, Case01Palette.OutCubic);

            desktopRootRect.localScale = Vector3.one;
            desktopRootRect.anchoredPosition = Vector2.zero;
            rootCanvas.gameObject.SetActive(false);
            IsOpen = false;
            OnWorkstationVisibilityChanged?.Invoke(false);

            if (CameraViewpointController.Instance != null)
            {
                CameraViewpointController.Instance.IsCameraLockedByModal = false;
                if (returnToDesk) CameraViewpointController.Instance.MoveToViewpoint("Desk");
            }

            WorldSpaceMonitorOS.Instance?.RefreshLiveMirror();
            isTransitioning = false;
            transitionRoutine = null;

            if (triggerPhoneAfter)
            {
                yield return new WaitForSecondsRealtime(0.25f);
                MissionManager.Instance?.HandleInteractableClicked("desk_phone");
            }
        }

        public void OpenApp(string appId, bool playSound = true)
        {
            if (playSound) SoundManager.Instance?.Play("ui_click", 0.45f);
            if (startMenuObj != null) startMenuObj.SetActive(false);

            if (!appContainers.ContainsKey(appId))
            {
                MinimizeToDesktop(false);
                return;
            }

            ActiveAppId = appId;
            LastWindowAppId = appId;
            appWindowFrame.SetActive(true);

            foreach (var kv in appContainers)
            {
                kv.Value.SetActive(kv.Key == appId);
            }

            if (appWindowTitleIcon != null)
            {
                appWindowTitleIcon.sprite = Case01IconLibrary.GetIcon(appId);
                appWindowTitleIcon.color = GetAppAccent(appId);
            }
            appWindowTitleText.text = GetWindowTitle(appId);

            if (appId == "browser") Case01WorkstationUI.Instance?.RefreshAll();
            else if (appId == "defender") Case01BreachMinigame.Instance?.RefreshView();
            else Case01DesktopApps.Instance?.OnAppOpened(appId);

            RefreshSystemTrayAndBadges();
            WorldSpaceMonitorOS.Instance?.RefreshLiveMirror();
        }

        public void MinimizeToDesktop(bool playSound = true)
        {
            if (playSound) SoundManager.Instance?.Play("ui_click", 0.40f);
            if (startMenuObj != null) startMenuObj.SetActive(false);
            ActiveAppId = "";
            LastWindowAppId = "";
            appWindowFrame.SetActive(false);
            RefreshSystemTrayAndBadges();
            WorldSpaceMonitorOS.Instance?.RefreshLiveMirror();
        }

        public string GetMirrorAppLabel()
        {
            if (string.IsNullOrEmpty(ActiveAppId)) return "HEALTHOS DESKTOP";
            switch (ActiveAppId)
            {
                case "browser": return "HEALTHWIRE BROWSER";
                case "mail": return "DHIO MAIL";
                case "chat": return "DHIO CHAT";
                case "defender": return "HEALTHOS DEFENDER";
                case "files": return "CASE FILES";
                case "policy": return "PRIVACYPOLICY_v4.2.PDF";
                case "notes": return "CASENOTES.TXT";
                default: return "RECYCLE BIN";
            }
        }

        public void ShowOSToast(string title, string body, bool isPhishingTrap, Action onActionClick)
        {
            if (osToastRect == null) return;
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            osToastCallback = onActionClick;
            osToastTitleText.text = title;
            osToastBodyText.text = body;
            osToastBg.color = isPhishingTrap ? new Color(0.24f, 0.10f, 0.12f, 0.97f) : Case01Palette.GlassElevated;
            osToastActionBtn.gameObject.SetActive(onActionClick != null);
            osToastActionBtn.GetComponentInChildren<Text>().text = isPhishingTrap ? "INSTALL PATCH" : "OPEN";
            osToastActionBtn.GetComponent<Image>().color = isPhishingTrap ? Case01Palette.WarningOchre : Case01Palette.VerifiedPine;
            toastRoutine = StartCoroutine(ToastSlideRoutine(isPhishingTrap));
        }

        private IEnumerator ToastSlideRoutine(bool isTrap)
        {
            osToastRect.gameObject.SetActive(true);
            yield return Case01Palette.TweenUnscaled(0.24f, t =>
            {
                osToastRect.anchoredPosition = new Vector2(-24f, Mathf.Lerp(-180f, 82f, t));
            }, Case01Palette.OutBack);

            yield return new WaitForSecondsRealtime(isTrap ? 8.5f : 5.5f);
            DismissOSToast();
        }

        private void DismissOSToast()
        {
            if (toastRoutine != null) { StopCoroutine(toastRoutine); toastRoutine = null; }
            if (osToastRect != null) osToastRect.gameObject.SetActive(false);
        }

        public void ShakeDesktop(float amplitude = 10f, float duration = 0.28f)
        {
            if (desktopRootRect != null && IsOpen && !isTransitioning)
            {
                if (shakeRoutine != null)
                {
                    StopCoroutine(shakeRoutine);
                    desktopRootRect.anchoredPosition = Vector2.zero;
                }
                shakeRoutine = StartCoroutine(ShakeDesktopRoutine(amplitude, duration));
            }
        }

        private IEnumerator ShakeDesktopRoutine(float amplitude, float duration)
        {
            yield return Case01Palette.ShakeRect(desktopRootRect, amplitude, duration);
            if (desktopRootRect != null) desktopRootRect.anchoredPosition = Vector2.zero;
            shakeRoutine = null;
        }

        public void RefreshSystemTrayAndBadges()
        {
            var sm = Case01ShiftManager.Instance;
            var apps = Case01DesktopApps.Instance;

            int unreadMail = apps != null ? apps.UnreadMailCount : 0;
            int unreadChat = apps != null ? apps.UnreadChatCount : 0;
            bool infected = sm != null && sm.IsInfected;
            bool lanOn = sm == null || sm.IsLanConnected;
            int modCount = sm != null ? sm.InstalledModuleCount : 0;

            SetBadge("mail", unreadMail > 0, unreadMail.ToString());
            SetBadge("chat", unreadChat > 0, unreadChat.ToString());
            SetBadge("defender", infected, "!");

            if (desktopWidgetText != null)
            {
                string clock = sm != null ? sm.ShiftClockFormatted : "09:00";
                string netStr = lanOn ? "<color=#6EE7B7>LAN ONLINE</color>" : "<color=#FCD34D>AIR-GAPPED (OFFLINE)</color>";
                string phaseInfo = sm == null || sm.Phase == ShiftPhase.LockedPreShift
                    ? "Collect Alex's Envelope (Drawer B-02)"
                    : (sm.Phase == ShiftPhase.ShiftCompleted
                        ? "CASE 01 AUDIT COMPLETE (9/9)  •  Call Alex on Desk Phone!"
                        : $"Wave {sm.CurrentWave}/3  •  File {sm.CurrentFileIndex + 1}/9  •  Modules {modCount}/3");
                var buffs = new List<string>();
                if (sm != null && sm.IsFocusActive) buffs.Add($"Focus {Mathf.CeilToInt(sm.FocusTimeRemaining)}s");
                if (sm != null && sm.IsHydrationActive) buffs.Add($"Hydrated {Mathf.CeilToInt(sm.HydrationTimeRemaining)}s");
                if (sm != null && sm.IsClearSightActive) buffs.Add($"EyeBreak {Mathf.CeilToInt(sm.ClearSightTimeRemaining)}s");
                string buffLine = buffs.Count > 0 ? $"   |   <color=#67E8F9>{string.Join(" · ", buffs)}</color>" : "";
                desktopWidgetText.text =
                    $"<b>DHIO WORKSTATION-12</b>   |   <color=#7DD3FC>{clock}</color>   |   {netStr}{buffLine}\n" +
                    "Specialist: <b>Grade III Cyber-Literacy Investigator</b>\n" +
                    $"<color=#CBD5E1>{phaseInfo}   •   Mail: {unreadMail}   •   Chat: {unreadChat}</color>";
            }

            if (trayLanBg != null && trayLanIcon != null && trayLanText != null)
            {
                trayLanBg.color = lanOn ? new Color(0.10f, 0.22f, 0.20f, 1f) : new Color(0.32f, 0.22f, 0.08f, 1f);
                trayLanIcon.sprite = Case01IconLibrary.GetIcon(lanOn ? "lan_on" : "lan_off");
                trayLanIcon.color = lanOn ? new Color(0.45f, 0.95f, 0.72f) : new Color(0.98f, 0.78f, 0.30f);
                trayLanText.text = lanOn ? "LAN" : "OFFLINE";
            }

            if (sm != null && trayClockText != null && trayClockBg != null)
            {
                if (sm.IsInfected)
                {
                    trayClockBg.color = Case01Palette.MalwareRed;
                    trayClockText.text = $"{sm.ShiftClockFormatted} (2×)";
                }
                else if (sm.IsFocusActive)
                {
                    trayClockBg.color = Case01Palette.FocusCyan;
                    trayClockText.text = $"FOCUS {sm.ShiftClockFormatted}";
                }
                else if (sm.IsHydrationActive || sm.IsClearSightActive)
                {
                    trayClockBg.color = new Color(0.11f, 0.25f, 0.28f, 1f);
                    trayClockText.text = $"{(sm.IsClearSightActive ? "CALM" : "HYDR")} {sm.ShiftClockFormatted}";
                }
                else
                {
                    trayClockBg.color = new Color(0.13f, 0.17f, 0.24f, 1f);
                    trayClockText.text = $"{sm.ShiftClockFormatted} / 17:00";
                }
            }

            for (int i = 0; i < trayCitationDots.Length; i++)
            {
                if (trayCitationDots[i] != null && sm != null)
                {
                    trayCitationDots[i].color = i < sm.Citations ? Case01Palette.MalwareRed : new Color(0.26f, 0.31f, 0.38f, 1f);
                }
            }

            if (trayDefenderBg != null && trayDefenderText != null)
            {
                if (infected)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.2f);
                    trayDefenderBg.color = Color.Lerp(new Color(0.55f, 0.14f, 0.16f, 1f), new Color(0.74f, 0.18f, 0.20f, 1f), pulse);
                    trayDefenderText.text = sm != null && sm.IsC2NetworkLocked ? "C2 LOCK!" : "BREACH!";
                }
                else
                {
                    trayDefenderBg.color = Case01Palette.VerifiedPine;
                    trayDefenderText.text = modCount > 0 ? $"SAFE +{modCount}" : "SAFE";
                }
            }

            if (trayCallBtn != null)
            {
                bool supCall = sm != null && sm.HasPendingSupervisorCall;
                bool alexCall = MissionManager.Instance != null && MissionManager.Instance.CurrentState == MissionState.Alex_ObjectionCall;
                trayCallBtn.gameObject.SetActive(supCall || alexCall);
                Text cTxt = trayCallBtn.GetComponentInChildren<Text>();
                if (cTxt != null) cTxt.text = alexCall ? "CALL ALEX" : "CALL";
            }

            if (trayMuteIcon != null && SoundManager.Instance != null)
            {
                trayMuteIcon.sprite = Case01IconLibrary.GetIcon(SoundManager.Instance.IsMuted ? "audio_off" : "audio_on");
                trayMuteIcon.color = SoundManager.Instance.IsMuted ? new Color(0.95f, 0.45f, 0.45f) : Color.white;
            }

            foreach (var kv in taskbarAppBgs)
            {
                bool isActive = ActiveAppId == kv.Key;
                if (kv.Key == "defender" && infected)
                {
                    kv.Value.color = new Color(0.68f, 0.14f, 0.16f, 0.95f);
                }
                else
                {
                    kv.Value.color = isActive ? new Color(0.20f, 0.28f, 0.40f, 1f) : new Color(0.11f, 0.14f, 0.20f, 0.92f);
                }
                if (taskbarUnderlines.TryGetValue(kv.Key, out GameObject ul) && ul != null)
                {
                    ul.SetActive(isActive);
                }
            }
        }

        private void SetBadge(string id, bool visible, string label)
        {
            if (badgeObjs.TryGetValue(id, out GameObject go) && go != null) go.SetActive(visible);
            if (badgeTexts.TryGetValue(id, out Text txt) && txt != null) txt.text = label;
        }

        private static Color GetAppAccent(string appId)
        {
            switch (appId)
            {
                case "browser": return new Color(0.38f, 0.72f, 0.98f);
                case "mail": return new Color(0.32f, 0.84f, 0.72f);
                case "chat": return new Color(0.64f, 0.56f, 0.96f);
                case "defender": return new Color(0.96f, 0.42f, 0.42f);
                case "files": return new Color(0.95f, 0.76f, 0.34f);
                case "policy": return new Color(0.94f, 0.46f, 0.48f);
                case "notes": return new Color(0.56f, 0.78f, 0.96f);
                default: return new Color(0.75f, 0.80f, 0.88f);
            }
        }

        private static string GetWindowTitle(string appId)
        {
            switch (appId)
            {
                case "browser": return "HealthWire Browser  —  HealthFind & DHIO Audit Portal";
                case "mail": return "DHIO Agency Mail  —  investigator@dhio.europa.eu";
                case "chat": return "DHIO Internal Chat  —  #floor5-analysts";
                case "defender": return "HealthOS Defender  —  Endpoint Modules & Breach Protocol";
                case "files": return "File Explorer  —  DHIO Case Archive";
                case "policy": return "VitaPulse_Privacy_Policy_v4.2.pdf";
                case "notes": return "CaseNotes.txt  —  Auto-Synced Investigator Log";
                case "recycle": return "Recycle Bin  —  Previous Workstation Files";
                default: return "HealthOS 26.2";
            }
        }

        // ================= 1920x1080 MODERN DARK-GLASS OS SHELL =================

        private void BuildDesktopOS()
        {
            GameObject cGo = new GameObject("HealthOS_1080p_Desktop_Canvas");
            rootCanvas = cGo.AddComponent<Canvas>();
            rootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            rootCanvas.sortingOrder = 15;

            CanvasScaler scaler = cGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            cGo.AddComponent<GraphicRaycaster>();
            rootGroup = cGo.AddComponent<CanvasGroup>();

            // Wallpaper
            GameObject rootGo = new GameObject("DesktopRoot");
            rootGo.transform.SetParent(cGo.transform, false);
            desktopRootRect = rootGo.AddComponent<RectTransform>();
            SetFill(desktopRootRect, 0f, 0f);
            RawImage wall = rootGo.AddComponent<RawImage>();
            Texture2D tex = Resources.Load<Texture2D>("Textures/os_wallpaper");
            wall.texture = tex != null ? tex : MakeFallbackWallpaper();
            wall.color = Color.white;

            // Top-Right Frosted Workstation Telemetry Widget
            RectTransform wid = MakePanel(desktopRootRect, "DesktopWidget", Case01Palette.GlassDark, false, true);
            wid.anchorMin = new Vector2(1f, 1f); wid.anchorMax = new Vector2(1f, 1f); wid.pivot = new Vector2(1f, 1f);
            wid.sizeDelta = new Vector2(610f, 114f); wid.anchoredPosition = new Vector2(-32f, -28f);
            Outline wOl = wid.gameObject.AddComponent<Outline>();
            wOl.effectColor = Case01Palette.GlassBorder; wOl.effectDistance = new Vector2(1.5f, -1.5f);
            desktopWidgetText = MakeText(wid, "WidTxt", "", Case01Palette.FontBody, Case01Palette.TextLight, TextAnchor.MiddleLeft, false);
            SetFill(desktopWidgetText.GetComponent<RectTransform>(), 24f, 12f);

            // Desktop Icons (2 clean columns, zero raw emojis)
            BuildDesktopIcon("browser",  "HealthWire\nBrowser", new Vector2(40f, -38f),  new Color(0.14f, 0.36f, 0.62f));
            BuildDesktopIcon("mail",     "DHIO Mail",           new Vector2(40f, -206f), new Color(0.12f, 0.44f, 0.38f));
            BuildDesktopIcon("chat",     "DHIO Chat",           new Vector2(40f, -374f), new Color(0.32f, 0.26f, 0.58f));
            BuildDesktopIcon("defender", "HealthOS\nDefender",  new Vector2(40f, -542f), new Color(0.58f, 0.16f, 0.20f));

            BuildDesktopIcon("files",    "Case Files",          new Vector2(208f, -38f),  new Color(0.60f, 0.42f, 0.14f));
            BuildDesktopIcon("policy",   "Policy_v4.2\n.pdf",   new Vector2(208f, -206f), new Color(0.52f, 0.18f, 0.22f));
            BuildDesktopIcon("notes",    "CaseNotes\n.txt",     new Vector2(208f, -374f), new Color(0.18f, 0.32f, 0.46f));
            BuildDesktopIcon("recycle",  "Recycle Bin",         new Vector2(208f, -542f), new Color(0.22f, 0.26f, 0.32f));

            // Shared Application Window Chrome (pinned strictly 10px above 64px taskbar at ALL aspect ratios!)
            RectTransform win = MakePanel(desktopRootRect, "OS_WindowChrome", Case01Palette.GlassDark, true, true);
            win.anchorMin = new Vector2(0.014f, 0f);
            win.anchorMax = new Vector2(0.986f, 1f);
            win.offsetMin = new Vector2(0f, 74f);
            win.offsetMax = new Vector2(0f, -14f);
            Outline winOl = win.gameObject.AddComponent<Outline>();
            winOl.effectColor = Case01Palette.GlassBorder; winOl.effectDistance = new Vector2(2f, -2f);

            RectTransform tBar = MakePanel(win, "TitleBar", Case01Palette.GlassElevated, false, false);
            tBar.anchorMin = new Vector2(0f, 1f); tBar.anchorMax = new Vector2(1f, 1f); tBar.pivot = new Vector2(0.5f, 1f);
            tBar.sizeDelta = new Vector2(0f, 50f); tBar.anchoredPosition = Vector2.zero;

            appWindowTitleIcon = Case01IconLibrary.AttachIcon(tBar, "browser", 24f, Color.white);
            RectTransform tiRt = appWindowTitleIcon.GetComponent<RectTransform>();
            tiRt.anchorMin = new Vector2(0f, 0.5f); tiRt.anchorMax = new Vector2(0f, 0.5f); tiRt.pivot = new Vector2(0f, 0.5f);
            tiRt.anchoredPosition = new Vector2(18f, 0f);

            appWindowTitleText = MakeText(tBar, "WinTitle", "HealthOS", 18, Case01Palette.TextLight, TextAnchor.MiddleLeft, true);
            RectTransform wtRt = appWindowTitleText.GetComponent<RectTransform>();
            wtRt.anchorMin = Vector2.zero; wtRt.anchorMax = Vector2.one;
            wtRt.offsetMin = new Vector2(54f, 4f); wtRt.offsetMax = new Vector2(-130f, -4f);

            Button minBtn = MakeButton(tBar, "MinBtn", "—", new Color(0.20f, 0.24f, 0.31f, 1f), Color.white, 18, () => MinimizeToDesktop(true));
            RectTransform mbRt = minBtn.GetComponent<RectTransform>();
            mbRt.anchorMin = new Vector2(1f, 0.5f); mbRt.anchorMax = new Vector2(1f, 0.5f); mbRt.pivot = new Vector2(1f, 0.5f);
            mbRt.sizeDelta = new Vector2(44f, 34f); mbRt.anchoredPosition = new Vector2(-62f, 0f);

            Button clsBtn = MakeButton(tBar, "CloseBtn", "✕", Case01Palette.AlertCrimson, Color.white, 18, () => MinimizeToDesktop(true));
            RectTransform cbRt = clsBtn.GetComponent<RectTransform>();
            cbRt.anchorMin = new Vector2(1f, 0.5f); cbRt.anchorMax = new Vector2(1f, 0.5f); cbRt.pivot = new Vector2(1f, 0.5f);
            cbRt.sizeDelta = new Vector2(44f, 34f); cbRt.anchoredPosition = new Vector2(-10f, 0f);

            RectTransform winBody = MakePanel(win, "WindowBody", new Color(0.07f, 0.09f, 0.13f, 1f), false, false);
            winBody.anchorMin = Vector2.zero; winBody.anchorMax = Vector2.one;
            winBody.offsetMin = new Vector2(8f, 8f); winBody.offsetMax = new Vector2(-8f, -52f);

            string[] appIds = { "browser", "mail", "chat", "defender", "files", "policy", "notes", "recycle" };
            foreach (string id in appIds)
            {
                GameObject cont = new GameObject("Container_" + id);
                cont.transform.SetParent(winBody, false);
                SetFill(cont.AddComponent<RectTransform>(), 0f, 0f);
                cont.SetActive(false);
                appContainers[id] = cont;
            }

            appWindowFrame = win.gameObject;
            appWindowFrame.SetActive(false);

            BuildStartMenu(desktopRootRect);
            BuildTaskbar(desktopRootRect);
            BuildOSToast(desktopRootRect);

            GameObject threatGo = new GameObject("ThreatOverlayRoot");
            threatGo.transform.SetParent(desktopRootRect, false);
            threatOverlayRoot = threatGo.AddComponent<RectTransform>();
            SetFill(threatOverlayRoot, 0f, 0f);
        }

        private void BuildDesktopIcon(string appId, string label, Vector2 pos, Color iconBg)
        {
            RectTransform rt = MakePanel(desktopRootRect, "Icon_" + appId, new Color(0.07f, 0.10f, 0.16f, 0.50f), true, true);
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(142f, 144f); rt.anchoredPosition = pos;
            Outline ol = rt.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0.35f, 0.46f, 0.62f, 0.25f); ol.effectDistance = new Vector2(1f, -1f);

            Button btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = rt.GetComponent<Image>();
            btn.onClick.AddListener(() => OpenApp(appId));
            rt.gameObject.AddComponent<UIHoverFX>().Configure(1.04f, rt.GetComponent<Image>(), new Color(0.14f, 0.20f, 0.30f, 0.80f));

            RectTransform tile = MakePanel(rt, "Tile", iconBg, false, true);
            tile.anchorMin = new Vector2(0.5f, 1f); tile.anchorMax = new Vector2(0.5f, 1f); tile.pivot = new Vector2(0.5f, 1f);
            tile.sizeDelta = new Vector2(74f, 74f); tile.anchoredPosition = new Vector2(0f, -12f);
            Case01IconLibrary.AttachIcon(tile, appId, 46f, Color.white);

            Text lbl = MakeText(rt, "Label", label, 15, Case01Palette.TextLight, TextAnchor.UpperCenter, true);
            RectTransform lRt = lbl.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0f, 0f); lRt.anchorMax = new Vector2(1f, 0f); lRt.pivot = new Vector2(0.5f, 0f);
            lRt.sizeDelta = new Vector2(0f, 44f); lRt.anchoredPosition = new Vector2(0f, 6f);

            if (appId == "mail" || appId == "chat" || appId == "defender")
            {
                RectTransform badge = MakePanel(tile, "Badge", Case01Palette.MalwareRed, false, true);
                badge.anchorMin = new Vector2(1f, 1f); badge.anchorMax = new Vector2(1f, 1f); badge.pivot = new Vector2(0.5f, 0.5f);
                badge.sizeDelta = new Vector2(28f, 28f); badge.anchoredPosition = new Vector2(-2f, -2f);
                Text bTxt = MakeText(badge, "BT", "1", 14, Color.white, TextAnchor.MiddleCenter, true);
                SetFill(bTxt.GetComponent<RectTransform>(), 0f, 0f);
                badgeObjs[appId] = badge.gameObject;
                badgeTexts[appId] = bTxt;
                badge.gameObject.SetActive(false);
            }
        }

        private void BuildStartMenu(Transform parent)
        {
            RectTransform menu = MakePanel(parent, "StartMenu", Case01Palette.GlassDark, true, true);
            menu.anchorMin = new Vector2(0f, 0f); menu.anchorMax = new Vector2(0f, 0f); menu.pivot = new Vector2(0f, 0f);
            menu.sizeDelta = new Vector2(540f, 560f); menu.anchoredPosition = new Vector2(18f, 76f);
            Outline ol = menu.gameObject.AddComponent<Outline>();
            ol.effectColor = Case01Palette.GlassBorder; ol.effectDistance = new Vector2(2f, -2f);

            VerticalLayoutGroup vLay = menu.gameObject.AddComponent<VerticalLayoutGroup>();
            vLay.padding = new RectOffset(24, 24, 22, 20); vLay.spacing = 16;
            vLay.childControlWidth = true; vLay.childForceExpandWidth = true;
            vLay.childControlHeight = false; vLay.childForceExpandHeight = false;

            Text hdr = MakeText(menu, "Hdr", "HEALTHOS 26.2  •  AGENCY WORKSPACE", Case01Palette.FontCaption, Case01Palette.TextMuted, TextAnchor.MiddleLeft, true);
            hdr.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 26f);

            GameObject gridGo = new GameObject("StartGrid");
            gridGo.transform.SetParent(menu, false);
            gridGo.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 340f);
            GridLayoutGroup grid = gridGo.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(152f, 102f);
            grid.spacing = new Vector2(14f, 14f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;

            AddStartTile(gridGo.transform, "browser",  "Browser",   new Color(0.14f, 0.34f, 0.56f));
            AddStartTile(gridGo.transform, "mail",     "DHIO Mail", new Color(0.14f, 0.42f, 0.36f));
            AddStartTile(gridGo.transform, "chat",     "DHIO Chat", new Color(0.30f, 0.24f, 0.52f));
            AddStartTile(gridGo.transform, "defender", "Defender",  new Color(0.54f, 0.16f, 0.20f));
            AddStartTile(gridGo.transform, "files",    "Files",     new Color(0.50f, 0.36f, 0.14f));
            AddStartTile(gridGo.transform, "policy",   "Policy",    new Color(0.44f, 0.18f, 0.22f));
            AddStartTile(gridGo.transform, "notes",    "Notes",     new Color(0.20f, 0.30f, 0.42f));
            AddStartTile(gridGo.transform, "recycle",  "Recycle",   new Color(0.24f, 0.26f, 0.32f));

            RectTransform foot = MakePanel(menu, "Footer", Case01Palette.GlassElevated, false, true);
            foot.sizeDelta = new Vector2(0f, 64f);
            Text usr = MakeText(foot, "User", "Investigator  •  DHIO Forensics (Grade III)", 15, Case01Palette.TextLight, TextAnchor.MiddleLeft, true);
            SetFill(usr.GetComponent<RectTransform>(), 16f, 4f);

            Button pwr = MakeIconButton(foot, "StepOutBtn", "power", "Office", Case01Palette.AlertCrimson, Color.white, 15, () => CloseToOffice(true));
            RectTransform pRt = pwr.GetComponent<RectTransform>();
            pRt.anchorMin = new Vector2(1f, 0.5f); pRt.anchorMax = new Vector2(1f, 0.5f); pRt.pivot = new Vector2(1f, 0.5f);
            pRt.sizeDelta = new Vector2(130f, 42f); pRt.anchoredPosition = new Vector2(-12f, 0f);

            startMenuObj = menu.gameObject;
            startMenuObj.SetActive(false);
        }

        private void AddStartTile(Transform parent, string appId, string label, Color bg)
        {
            MakeIconButton(parent, "Start_" + appId, appId, label, bg, Color.white, 16, () => OpenApp(appId));
        }

        private void BuildTaskbar(Transform parent)
        {
            RectTransform bar = MakePanel(parent, "Taskbar", Case01Palette.TaskbarGlass, true, false);
            bar.anchorMin = new Vector2(0f, 0f); bar.anchorMax = new Vector2(1f, 0f); bar.pivot = new Vector2(0.5f, 0f);
            bar.sizeDelta = new Vector2(0f, 64f); bar.anchoredPosition = Vector2.zero;

            RectTransform topLine = MakePanel(bar, "TopHairline", Case01Palette.GlassBorder, false, false);
            topLine.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            topLine.anchorMin = new Vector2(0f, 1f); topLine.anchorMax = new Vector2(1f, 1f);
            topLine.pivot = new Vector2(0.5f, 1f);
            topLine.sizeDelta = new Vector2(0f, 1f);
            topLine.anchoredPosition = Vector2.zero;

            HorizontalLayoutGroup hLay = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            hLay.padding = new RectOffset(12, 12, 8, 8); hLay.spacing = 6;
            hLay.childControlWidth = true; hLay.childForceExpandWidth = false;
            hLay.childControlHeight = true; hLay.childForceExpandHeight = true;

            Button startBtn = MakeIconButton(bar, "StartBtn", "start", "Start", new Color(0.16f, 0.25f, 0.38f, 1f), Color.white, 15, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.4f);
                startMenuObj.SetActive(!startMenuObj.activeSelf);
            });
            SetFixedWidth(startBtn.gameObject, 104f);

            AddTaskbarAppBtn(bar, "browser",  "Browser",  122f);
            AddTaskbarAppBtn(bar, "mail",     "Mail",     100f);
            AddTaskbarAppBtn(bar, "chat",     "Chat",     100f);
            AddTaskbarAppBtn(bar, "defender", "Defender", 124f);
            AddTaskbarAppBtn(bar, "files",    "Files",    98f);
            AddTaskbarAppBtn(bar, "notes",    "Notes",    100f);

            GameObject spacer = new GameObject("TraySpacer");
            spacer.transform.SetParent(bar, false);
            spacer.AddComponent<RectTransform>();
            LayoutElement spLe = spacer.AddComponent<LayoutElement>();
            spLe.minWidth = 0f; spLe.preferredWidth = 0f; spLe.flexibleWidth = 1f;

            // System Tray: Strikes + LAN Status + Defender Shield + Clock + Call + Mute + Office
            RectTransform citBox = MakePanel(bar, "TrayCitations", new Color(0.12f, 0.15f, 0.21f, 1f), false, true);
            SetFixedWidth(citBox.gameObject, 152f);
            HorizontalLayoutGroup cLay = citBox.gameObject.AddComponent<HorizontalLayoutGroup>();
            cLay.padding = new RectOffset(10, 10, 6, 6); cLay.spacing = 6;
            cLay.childControlWidth = false; cLay.childForceExpandWidth = false;
            cLay.childControlHeight = false; cLay.childForceExpandHeight = false;
            cLay.childAlignment = TextAnchor.MiddleCenter;
            MakeText(citBox, "CLbl", "STRIKES", 13, Case01Palette.TextMuted, TextAnchor.MiddleLeft, true)
                .GetComponent<RectTransform>().sizeDelta = new Vector2(64f, 24f);
            for (int i = 0; i < trayCitationDots.Length; i++)
            {
                RectTransform dot = MakePanel(citBox, $"TDot_{i}", new Color(0.26f, 0.31f, 0.38f, 1f), false, true);
                dot.sizeDelta = new Vector2(15f, 15f);
                trayCitationDots[i] = dot.GetComponent<Image>();
            }

            // LAN Status Tray Button (guides player to PC Tower when needed)
            RectTransform lanRt = MakePanel(bar, "TrayLanBtn", new Color(0.10f, 0.22f, 0.20f, 1f), true, true);
            SetFixedWidth(lanRt.gameObject, 108f);
            trayLanBg = lanRt.GetComponent<Image>();
            trayLanBtn = lanRt.gameObject.AddComponent<Button>();
            trayLanBtn.targetGraphic = trayLanBg;
            trayLanBtn.onClick.AddListener(() =>
            {
                bool lanOn = Case01ShiftManager.Instance == null || Case01ShiftManager.Instance.IsLanConnected;
                ShowOSToast(
                    lanOn ? "ETH0 Network Online" : "ETH0 Network Air-Gapped",
                    lanOn ? "Press [Esc] and click the PC Tower on your desk to unplug Ethernet." : "Press [Esc] and click the PC Tower to plug Ethernet back in.",
                    false,
                    () => CloseToOffice(true));
            });
            HorizontalLayoutGroup lanLay = lanRt.gameObject.AddComponent<HorizontalLayoutGroup>();
            lanLay.padding = new RectOffset(10, 10, 4, 4); lanLay.spacing = 6;
            lanLay.childControlWidth = true; lanLay.childForceExpandWidth = false;
            lanLay.childControlHeight = false; lanLay.childForceExpandHeight = false;
            lanLay.childAlignment = TextAnchor.MiddleCenter;
            trayLanIcon = Case01IconLibrary.AttachIcon(lanRt, "lan_on", 18f, Color.white);
            LayoutElement liLe = trayLanIcon.gameObject.AddComponent<LayoutElement>();
            liLe.minWidth = 18f; liLe.preferredWidth = 18f; liLe.flexibleWidth = 0f; liLe.minHeight = 18f; liLe.preferredHeight = 18f; liLe.flexibleHeight = 0f;
            trayLanText = MakeText(lanRt, "LanTxt", "LAN", 13, Color.white, TextAnchor.MiddleLeft, true);
            trayLanText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            trayLanText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 26f);

            trayDefenderBtn = MakeIconButton(bar, "TrayDefBtn", "defender", "SAFE", Case01Palette.VerifiedPine, Color.white, 13, () => OpenApp("defender"));
            SetFixedWidth(trayDefenderBtn.gameObject, 122f);
            trayDefenderBg = trayDefenderBtn.GetComponent<Image>();
            trayDefenderText = trayDefenderBtn.GetComponentInChildren<Text>();

            RectTransform clk = MakePanel(bar, "TrayClock", new Color(0.13f, 0.17f, 0.24f, 1f), false, true);
            SetFixedWidth(clk.gameObject, 152f);
            trayClockBg = clk.GetComponent<Image>();
            trayClockText = MakeText(clk, "ClkTxt", "09:00 / 17:00", 15, Case01Palette.TextLight, TextAnchor.MiddleCenter, true);
            if (monoFont != null) trayClockText.font = monoFont;
            SetFill(trayClockText.GetComponent<RectTransform>(), 6f, 2f);

            trayCallBtn = MakeIconButton(bar, "TrayCallBtn", "phone", "CALL", Case01Palette.WarningOchre, Color.white, 13, () => CloseToOffice(true, true));
            SetFixedWidth(trayCallBtn.gameObject, 122f);
            trayCallBtn.gameObject.SetActive(false);

            RectTransform muteRt = MakePanel(bar, "TrayMute", new Color(0.16f, 0.20f, 0.26f, 1f), true, true);
            SetFixedWidth(muteRt.gameObject, 44f);
            trayMuteBtn = muteRt.gameObject.AddComponent<Button>();
            trayMuteBtn.targetGraphic = muteRt.GetComponent<Image>();
            trayMuteBtn.onClick.AddListener(() =>
            {
                SoundManager.Instance?.ToggleMute();
                RefreshSystemTrayAndBadges();
            });
            trayMuteIcon = Case01IconLibrary.AttachIcon(muteRt, "audio_on", 20f, Color.white);

            Button offBtn = MakeIconButton(bar, "TrayOffice", "power", "OFFICE [Esc]", new Color(0.22f, 0.26f, 0.34f, 1f), Case01Palette.TextLight, 13, () => CloseToOffice(true));
            SetFixedWidth(offBtn.gameObject, 142f);
        }

        private static void SetFixedWidth(GameObject go, float width)
        {
            LayoutElement le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            le.minWidth = width;
            le.preferredWidth = width;
            le.flexibleWidth = 0f;
        }

        private void AddTaskbarAppBtn(Transform bar, string appId, string label, float minW)
        {
            RectTransform rt = MakePanel(bar, "Task_" + appId, new Color(0.11f, 0.14f, 0.20f, 0.92f), true, true);
            SetFixedWidth(rt.gameObject, minW);
            Button btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = rt.GetComponent<Image>();
            btn.onClick.AddListener(() =>
            {
                if (ActiveAppId == appId) MinimizeToDesktop(true);
                else OpenApp(appId);
            });
            rt.gameObject.AddComponent<UIHoverFX>().Configure(1.03f);

            HorizontalLayoutGroup hl = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.padding = new RectOffset(10, 10, 4, 4); hl.spacing = 6;
            hl.childControlWidth = true; hl.childForceExpandWidth = false;
            hl.childControlHeight = false; hl.childForceExpandHeight = false;
            hl.childAlignment = TextAnchor.MiddleCenter;
            Image ic = Case01IconLibrary.AttachIcon(rt, appId, 18f, GetAppAccent(appId));
            LayoutElement icLe = ic.gameObject.AddComponent<LayoutElement>();
            icLe.minWidth = 18f; icLe.preferredWidth = 18f; icLe.flexibleWidth = 0f; icLe.minHeight = 18f; icLe.preferredHeight = 18f; icLe.flexibleHeight = 0f;
            Text lbl = MakeText(rt, "Lbl", label, 14, Case01Palette.TextLight, TextAnchor.MiddleLeft, true);
            lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            lbl.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 28f);

            // Active underline accent pill
            RectTransform ul = MakePanel(rt, "ActivePill", Case01Palette.FocusCyan, false, true);
            ul.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            ul.anchorMin = new Vector2(0.20f, 0f); ul.anchorMax = new Vector2(0.80f, 0f);
            ul.pivot = new Vector2(0.5f, 0f); ul.sizeDelta = new Vector2(0f, 3f); ul.anchoredPosition = new Vector2(0f, 2f);
            ul.gameObject.SetActive(false);

            taskbarAppBtns[appId] = btn;
            taskbarAppBgs[appId] = rt.GetComponent<Image>();
            taskbarUnderlines[appId] = ul.gameObject;
        }

        private void BuildOSToast(Transform parent)
        {
            RectTransform tRt = MakePanel(parent, "OSToast", Case01Palette.GlassElevated, true, true);
            tRt.anchorMin = new Vector2(1f, 0f); tRt.anchorMax = new Vector2(1f, 0f); tRt.pivot = new Vector2(1f, 0f);
            tRt.sizeDelta = new Vector2(460f, 150f); tRt.anchoredPosition = new Vector2(-24f, -180f);
            Outline ol = tRt.gameObject.AddComponent<Outline>();
            ol.effectColor = Case01Palette.HighlightGold; ol.effectDistance = new Vector2(2f, -2f);

            osToastBg = tRt.GetComponent<Image>();
            osToastTitleText = MakeText(tRt, "TT", "", 17, Case01Palette.HighlightGold, TextAnchor.UpperLeft, true);
            RectTransform ttRt = osToastTitleText.GetComponent<RectTransform>();
            ttRt.anchorMin = new Vector2(0f, 0.65f); ttRt.anchorMax = new Vector2(0.86f, 0.94f);
            ttRt.offsetMin = new Vector2(18f, 0f); ttRt.offsetMax = Vector2.zero;

            osToastCloseBtn = MakeButton(tRt, "TClose", "✕", new Color(0.22f, 0.26f, 0.33f, 1f), Color.white, 15, DismissOSToast);
            RectTransform tcRt = osToastCloseBtn.GetComponent<RectTransform>();
            tcRt.anchorMin = new Vector2(1f, 1f); tcRt.anchorMax = new Vector2(1f, 1f); tcRt.pivot = new Vector2(1f, 1f);
            tcRt.sizeDelta = new Vector2(34f, 30f); tcRt.anchoredPosition = new Vector2(-10f, -10f);

            osToastBodyText = MakeText(tRt, "TB", "", 15, Case01Palette.TextLight, TextAnchor.UpperLeft, false);
            RectTransform tbRt = osToastBodyText.GetComponent<RectTransform>();
            tbRt.anchorMin = new Vector2(0f, 0.32f); tbRt.anchorMax = new Vector2(1f, 0.68f);
            tbRt.offsetMin = new Vector2(18f, 0f); tbRt.offsetMax = new Vector2(-18f, 0f);

            osToastActionBtn = MakeButton(tRt, "TAct", "OPEN", Case01Palette.VerifiedPine, Color.white, 15, () =>
            {
                Action cb = osToastCallback;
                DismissOSToast();
                cb?.Invoke();
            });
            RectTransform taRt = osToastActionBtn.GetComponent<RectTransform>();
            taRt.anchorMin = new Vector2(0.54f, 0.09f); taRt.anchorMax = new Vector2(0.95f, 0.33f);
            taRt.offsetMin = Vector2.zero; taRt.offsetMax = Vector2.zero;

            osToastRect = tRt;
            tRt.gameObject.SetActive(false);
        }

        private static Texture2D MakeFallbackWallpaper()
        {
            Texture2D tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++)
            {
                Color c = Color.Lerp(new Color(0.05f, 0.08f, 0.14f), new Color(0.10f, 0.20f, 0.30f), y / 63f);
                for (int x = 0; x < 64; x++) tex.SetPixel(x, y, c);
            }
            tex.Apply();
            return tex;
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
            t.color = col; t.alignment = align;
            t.supportRichText = true; t.raycastTarget = false; t.text = content;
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

        private Button MakeIconButton(Transform parent, string name, string iconId, string label, Color bgCol, Color txtCol, int size, UnityEngine.Events.UnityAction onClick)
        {
            RectTransform rt = MakePanel(parent, name, bgCol, true, true);
            Button btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = rt.GetComponent<Image>();
            btn.onClick.AddListener(onClick);
            rt.gameObject.AddComponent<UIHoverFX>().Configure(1.03f);

            HorizontalLayoutGroup hl = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.padding = new RectOffset(10, 10, 4, 4); hl.spacing = 6;
            hl.childControlWidth = true; hl.childForceExpandWidth = false;
            hl.childControlHeight = false; hl.childForceExpandHeight = false;
            hl.childAlignment = TextAnchor.MiddleCenter;
            Image ic = Case01IconLibrary.AttachIcon(rt, iconId, 18f, txtCol);
            LayoutElement icLe = ic.gameObject.AddComponent<LayoutElement>();
            icLe.minWidth = 18f; icLe.preferredWidth = 18f; icLe.flexibleWidth = 0f; icLe.minHeight = 18f; icLe.preferredHeight = 18f; icLe.flexibleHeight = 0f;
            Text t = MakeText(rt, "Lbl", label, size, txtCol, TextAnchor.MiddleLeft, true);
            t.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            t.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 28f);
            return btn;
        }

        private static void SetFill(RectTransform rt, float padX, float padY)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY); rt.offsetMax = new Vector2(-padX, -padY);
        }
    }
}
