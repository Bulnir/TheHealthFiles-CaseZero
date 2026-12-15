using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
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
    public partial class Case01DesktopOS : MonoBehaviour
    {
        public static Case01DesktopOS Instance { get; private set; }

        public bool IsOpen { get; private set; }
        public bool IsTransitioning => isTransitioning;
        public static int LastEscapeConsumedFrame { get; set; } = -1;

        /// <summary>How many Day 2-3 PC apps (HealthGram, San Rocco portal...) are on top of the desktop right now.</summary>
        public static int ExternalAppCount { get; set; }
        public string ActiveAppId { get; private set; } = ""; // "" = Desktop visible
        public string LastWindowAppId { get; private set; } = "";
        private string previousAppId = "";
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
        private GameObject calendarFlyoutObj;
        private Text calClockBigText;
        private Text calDateFullText;
        private Text calAgendaText;
        private readonly Dictionary<string, GameObject> appContainers = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, Button> taskbarAppBtns = new Dictionary<string, Button>();
        private readonly Dictionary<string, Image> taskbarAppBgs = new Dictionary<string, Image>();
        private readonly Dictionary<string, GameObject> taskbarUnderlines = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, Text> badgeTexts = new Dictionary<string, Text>();
        private readonly Dictionary<string, GameObject> badgeObjs = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, Text> taskbarBadgeTexts = new Dictionary<string, Text>();
        private readonly Dictionary<string, GameObject> taskbarBadgeObjs = new Dictionary<string, GameObject>();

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
        private bool opening;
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

            if (isTransitioning)
            {
                // a stopped transition coroutine must never leave HealthOS deaf to Esc.
                if (transitionRoutine == null && Time.unscaledTime - lastTransitionStart > 1.5f) { isTransitioning = false; opening = false; }
                else return;
            }
            MonitorHostedApps();

            bool esc = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) esc = true;
#else
            if (Input.GetKeyDown(KeyCode.Escape)) esc = true;
#endif
            if (esc)
            {
                LastEscapeConsumedFrame = Time.frameCount;
                // a second Esc within 0.8 s always leaves the PC, whatever card or field used the first one
                // (only Vito's Day 4 takeover still holds the screen on purpose).
                bool doubleTap = Time.unscaledTime - lastEscTime < 0.8f;
                lastEscTime = Time.unscaledTime;
                bool laterDayEsc = CampaignStateManager.Instance != null && CampaignStateManager.Instance.ActiveDay >= 2;
                if (doubleTap && laterDayEsc && !IsTakeoverActive)
                {
                    Debug.Log("[HealthOS] Esc (double): back to the desk.");
                    if (startMenuObj != null) startMenuObj.SetActive(false);
                    CloseToOffice(returnToDesk: true);
                    return;
                }
                if (calendarFlyoutObj != null && calendarFlyoutObj.activeInHierarchy)
                {
                    calendarFlyoutObj.SetActive(false);
                    SoundManager.Instance?.Play("ui_click", 0.35f);
                }
                else if (startMenuObj != null && startMenuObj.activeInHierarchy)
                {
                    startMenuObj.SetActive(false);
                    SoundManager.Instance?.Play("ui_click", 0.35f);
                }
                else if (TryConsumeDayEscape())
                {
                    // Vito's chat / takeover / a hosted app card used the key.
                    Debug.Log("[HealthOS] Esc used by a Day 2-4 card (Vito, profile card...). Press Esc again to leave.");
                }
                else if (ActiveAppId == "browser" && Case01WorkstationUI.Instance != null &&
                         (laterDayEsc ? Case01WorkstationUI.Instance.TryConsumeEscapeLight() : Case01WorkstationUI.Instance.TryConsumeEscape()))
                {
                    Debug.Log("[HealthOS] Esc used by the browser (popover / page card). Press Esc again to leave.");
                    SoundManager.Instance?.Play("ui_click", 0.30f);
                }
                else if (ExternalAppCount > 0 && (CampaignStateManager.Instance == null || CampaignStateManager.Instance.ActiveDay < 2))
                {
                    // A Day 2-3 app is on top: it closes with its own button, the desktop stays behind it.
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
            if (Case01HardwarePanel.Instance != null && (Case01HardwarePanel.Instance.IsRebooting || Case01HardwarePanel.Instance.IsPoweringOn)) return;
            var sm = Case01ShiftManager.Instance;
            if (sm != null && !sm.IsPcPoweredOn)
            {
                SoundManager.Instance?.Play("wrong_buzz", 0.35f);
                MissionManager.Instance?.NotifyStatus("The computer is off. Check the power cable at the back of the PC tower.");
                return;
            }
            if (sm != null && sm.IsPcBooting)
            {
                MissionManager.Instance?.NotifyStatus("The computer is starting. Give it a few seconds.");
                return;
            }
            if (sm != null && !sm.IsDisplayCableConnected)
            {
                SoundManager.Instance?.Play("wrong_buzz", 0.55f);
                MissionManager.Instance?.NotifyStatus("Monitor shows NO SIGNAL — click the PC Tower on your desk and plug the Display/HDMI cable back in!");
                return;
            }
            if (Case01HardwarePanel.Instance != null && Case01HardwarePanel.Instance.IsOpen)
            {
                Case01HardwarePanel.Instance.NotifyExitedPCBackView();
            }
            if (transitionRoutine != null) StopCoroutine(transitionRoutine);
            transitionRoutine = StartCoroutine(OpenRoutine());
        }

        /// <summary>
        /// Opens HealthOS to the plain desktop behind a Day 2-3 PC app (PcScreenHost): same zoom, desktop, taskbar
        /// and hum as Day 1, but no power checks and no Day 1 shift start.
        /// </summary>
        public void OpenForExternalApp()
        {
            if (isTransitioning && opening) return; // already opening
            if (IsOpen && !isTransitioning)
            {
                MinimizeToDesktop(false);
                return;
            }
            if (transitionRoutine != null) StopCoroutine(transitionRoutine);
            transitionRoutine = StartCoroutine(OpenRoutine(external: true));

            // First time the PC is used today: the same power-on and HealthOS chime as Day 1's boot.
            int today = CampaignStateManager.Instance != null ? CampaignStateManager.Instance.ActiveDay : 0;
            if (today != lastBootChimeDay)
            {
                lastBootChimeDay = today;
                Case01AudioSynth.Instance?.PlayPcPowerOn();
                StartCoroutine(PlayChimeAfter(0.9f));
            }
        }

        private int lastBootChimeDay = -1;

        private IEnumerator PlayChimeAfter(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            Case01AudioSynth.Instance?.PlayOsStartupChime();
        }

        /// <summary>Back to the office after the last Day 2-3 PC app closed (also mid-animation).</summary>
        public void CloseAfterExternalApp()
        {
            if (!IsOpen && !isTransitioning) return;
            if (transitionRoutine != null) StopCoroutine(transitionRoutine);
            transitionRoutine = StartCoroutine(CloseRoutine(true, false, keepCameraOverride: true));
        }

        public void CloseToOffice(bool returnToDesk = true, bool triggerPhoneAfter = false)
        {
            if (!IsOpen || isTransitioning)
            {
                if (IsOpen) Debug.Log("[HealthOS] Close ignored: the PC is still opening/closing.");
                return;
            }
            if (IsTakeoverActive)
            {
                SoundManager.Instance?.Play("ui_click", 0.3f);
                ShowOSToast("Screen locked", "VitaPulse Companion has taken over this screen. Answer Vito first.", false, null);
                return;
            }
            if (Day0TutorialController.Instance != null && Day0TutorialController.Instance.BlocksPcExit &&
                (CampaignStateManager.Instance == null || CampaignStateManager.Instance.ActiveDay < 1))
            {
                SoundManager.Instance?.Play("ui_click", 0.3f);
                ShowOSToast("Tutorial in progress", "Finish the tutorial to log off.", false, null);
                return;
            }
            if (transitionRoutine != null) StopCoroutine(transitionRoutine);
            transitionRoutine = StartCoroutine(CloseRoutine(returnToDesk, triggerPhoneAfter));
        }

        private IEnumerator OpenRoutine(bool external = false)
        {
            lastTransitionStart = Time.unscaledTime;
            isTransitioning = true;
            opening = true;
            if (shakeRoutine != null) { StopCoroutine(shakeRoutine); shakeRoutine = null; }
            if (desktopRootRect != null) desktopRootRect.anchoredPosition = Vector2.zero;

            if (CameraViewpointController.Instance != null)
            {
                CameraViewpointController.Instance.MoveToViewpoint("Computer");
                CameraViewpointController.Instance.IsCameraLockedByModal = true;
            }

            yield return new WaitForSecondsRealtime(0.32f);
            if (!external) Case01ShiftManager.Instance?.StartShiftIfReady();

            IsOpen = true;
            OnWorkstationVisibilityChanged?.Invoke(true);
            rootCanvas.gameObject.SetActive(true);
            rootGroup.alpha = 0f;
            desktopRootRect.anchoredPosition = Vector2.zero;
            desktopRootRect.localScale = new Vector3(0.96f, 0.96f, 1f);
            Case01AudioSynth.Instance?.PlayMonitorHum(true);

            bool laterDay = CampaignStateManager.Instance != null && CampaignStateManager.Instance.ActiveDay >= 2;
            if (external || laterDay)
            {
                // Days 2-4: start on the clean desktop, never on Day 1's finished audit window.
                MinimizeToDesktop(playSound: false);
            }
            else if (Day1IntroController.Instance != null && Day1IntroController.Instance.IsWaitingForMorningNews)
            {
                OpenApp("browser", playSound: false);
                Case01WorkstationUI.Instance?.GoHome();
            }
            else if (!string.IsNullOrEmpty(LastWindowAppId))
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
            opening = false;
            transitionRoutine = null;

            Action after = pendingAfterOpen;
            pendingAfterOpen = null;
            after?.Invoke();
        }

        private IEnumerator CloseRoutine(bool returnToDesk, bool triggerPhoneAfter, bool keepCameraOverride = false)
        {
            lastTransitionStart = Time.unscaledTime;
            isTransitioning = true;
            opening = false;
            DismissOSToast();
            if (shakeRoutine != null) { StopCoroutine(shakeRoutine); shakeRoutine = null; }
            if (desktopRootRect != null) desktopRootRect.anchoredPosition = Vector2.zero;
            if (startMenuObj != null) startMenuObj.SetActive(false);
            if (calendarFlyoutObj != null) calendarFlyoutObj.SetActive(false);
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
                // keepCameraOverride: a Day 2-3 scene may already have moved the camera (e.g. Sofia walking in).
                bool sceneOwnsCamera = keepCameraOverride && CameraViewpointController.Instance.HasOverridePose;
                if (returnToDesk && !sceneOwnsCamera) CameraViewpointController.Instance.MoveToViewpoint("Desk");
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
            if (calendarFlyoutObj != null) calendarFlyoutObj.SetActive(false);

            if (!appContainers.ContainsKey(appId))
            {
                MinimizeToDesktop(false);
                return;
            }

            if (!string.IsNullOrEmpty(ActiveAppId) && ActiveAppId != appId)
                previousAppId = ActiveAppId;
            ActiveAppId = appId;
            LastWindowAppId = appId;
            appWindowFrame.SetActive(true);

            foreach (var kv in appContainers)
            {
                kv.Value.SetActive(kv.Key == appId);
            }

            if (appWindowTitleIcon != null)
            {
                appWindowTitleIcon.sprite = Case01IconLibrary.GetIcon(HostedIconFor(appId));
                appWindowTitleIcon.color = HostedAccentFor(appId);
            }
            appWindowTitleText.text = HostedTitleFor(appId);

            if (appId == "browser") Case01WorkstationUI.Instance?.RefreshAll();
            else if (appId == "defender") { Case01BreachMinigame.Instance?.RefreshView(); OnDefenderOpenedForDay(); }
            else if (TryOpenHostedApp(appId)) { }
            else Case01DesktopApps.Instance?.OnAppOpened(appId);

            RefreshSystemTrayAndBadges();
            WorldSpaceMonitorOS.Instance?.RefreshLiveMirror();
        }

        public void MinimizeToDesktop(bool playSound = true)
        {
            if (playSound) SoundManager.Instance?.Play("ui_click", 0.40f);
            if (startMenuObj != null) startMenuObj.SetActive(false);
            if (calendarFlyoutObj != null) calendarFlyoutObj.SetActive(false);
            ActiveAppId = "";
            LastWindowAppId = "";
            appWindowFrame.SetActive(false);
            RefreshSystemTrayAndBadges();
            WorldSpaceMonitorOS.Instance?.RefreshLiveMirror();
        }

        /// <summary>Day 0 spotlight targets: taskbar, taskbar:APPID, icon:APPID, tray_defender, window.</summary>
        public RectTransform GetTutorialAnchor(string key)
        {
            if (string.IsNullOrEmpty(key) || desktopRootRect == null) return null;
            if (key == "window") return appWindowFrame != null && appWindowFrame.activeInHierarchy ? appWindowFrame.GetComponent<RectTransform>() : null;
            if (key == "taskbar") return desktopRootRect.Find("Taskbar") as RectTransform;
            if (key == "tray_defender") return trayDefenderBtn != null ? trayDefenderBtn.GetComponent<RectTransform>() : null;
            if (key.StartsWith("taskbar:"))
            {
                string id = key.Substring(8);
                return taskbarAppBtns.TryGetValue(id, out Button b) && b != null ? b.GetComponent<RectTransform>() : null;
            }
            if (key.StartsWith("icon:"))
            {
                return desktopRootRect.Find("Icon_" + key.Substring(5)) as RectTransform;
            }
            return null;
        }

        public string GetMirrorAppLabel()
        {
            if (string.IsNullOrEmpty(ActiveAppId)) return "HEALTHOS DESKTOP";
            string hostedLabel = HostedMirrorLabel();
            if (!string.IsNullOrEmpty(hostedLabel)) return hostedLabel;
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
            osToastRect.SetAsLastSibling();
            yield return Case01Palette.TweenUnscaled(0.22f, t =>
            {
                osToastRect.anchoredPosition = new Vector2(Mathf.Lerp(ToastW + 40f, -14f, t), ToastY);
            }, Case01Palette.OutBack);

            yield return new WaitForSecondsRealtime(isTrap ? 7f : 4.5f);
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
                    string bonus = sm.BonusPoints > 0 ? $"  ★{sm.BonusPoints}" : "";
                    trayClockText.text = sm.IsTrainingMode ? "TRAINING" + bonus : $"{sm.ShiftClockFormatted} / 17:00{bonus}";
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
            if (taskbarBadgeObjs.TryGetValue(id, out GameObject tGo) && tGo != null) tGo.SetActive(visible);
            if (taskbarBadgeTexts.TryGetValue(id, out Text tTxt) && tTxt != null) tTxt.text = label;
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

            Button clsBtn = MakeButton(tBar, "CloseBtn", "✕", Case01Palette.AlertCrimson, Color.white, 18, () =>
            {
                if (ActiveAppId == "policy" && previousAppId == "browser")
                {
                    previousAppId = "";
                    OpenApp("browser");
                }
                else
                {
                    previousAppId = "";
                    MinimizeToDesktop(true);
                }
            });
            RectTransform cbRt = clsBtn.GetComponent<RectTransform>();
            cbRt.anchorMin = new Vector2(1f, 0.5f); cbRt.anchorMax = new Vector2(1f, 0.5f); cbRt.pivot = new Vector2(1f, 0.5f);
            cbRt.sizeDelta = new Vector2(44f, 34f); cbRt.anchoredPosition = new Vector2(-10f, 0f);

            RectTransform winBody = MakePanel(win, "WindowBody", new Color(0.07f, 0.09f, 0.13f, 1f), false, false);
            winBody.anchorMin = Vector2.zero; winBody.anchorMax = Vector2.one;
            winBody.offsetMin = new Vector2(8f, 8f); winBody.offsetMax = new Vector2(-8f, -52f);
            appWindowBody = winBody;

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
            BuildCalendarFlyout(desktopRootRect);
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
            // Authentic Windows 11 Dark-Glass Start Menu
            RectTransform menu = MakePanel(parent, "StartMenu", new Color(0.08f, 0.11f, 0.16f, 0.96f), true, true);
            menu.anchorMin = new Vector2(0f, 0f); menu.anchorMax = new Vector2(0f, 0f); menu.pivot = new Vector2(0f, 0f);
            menu.sizeDelta = new Vector2(540f, 566f); menu.anchoredPosition = new Vector2(14f, 74f);
            Outline ol = menu.gameObject.AddComponent<Outline>();
            ol.effectColor = Case01Palette.GlassBorder; ol.effectDistance = new Vector2(1.5f, -1.5f);

            VerticalLayoutGroup vLay = menu.gameObject.AddComponent<VerticalLayoutGroup>();
            vLay.padding = new RectOffset(0, 0, 0, 0); vLay.spacing = 0;
            vLay.childControlWidth = true; vLay.childForceExpandWidth = true;
            vLay.childControlHeight = true; vLay.childForceExpandHeight = false;

            // Upper Content Area (Search + Pinned + Recommended)
            GameObject topContent = new GameObject("StartContent");
            topContent.transform.SetParent(menu, false);
            topContent.AddComponent<RectTransform>();
            LayoutElement tcLe = topContent.AddComponent<LayoutElement>();
            tcLe.flexibleHeight = 1f; tcLe.minHeight = 400f;
            VerticalLayoutGroup tcLay = topContent.AddComponent<VerticalLayoutGroup>();
            tcLay.padding = new RectOffset(26, 26, 22, 16); tcLay.spacing = 14;
            tcLay.childControlWidth = true; tcLay.childForceExpandWidth = true;
            tcLay.childControlHeight = false; tcLay.childForceExpandHeight = false;

            // 1. Windows 11 Search Pill
            RectTransform searchPill = MakePanel(topContent.transform, "StartSearch", new Color(0.13f, 0.17f, 0.24f, 0.96f), false, true);
            searchPill.sizeDelta = new Vector2(0f, 40f);
            Outline spOl = searchPill.gameObject.AddComponent<Outline>();
            spOl.effectColor = new Color(0.32f, 0.44f, 0.60f, 0.45f); spOl.effectDistance = new Vector2(1f, -1f);
            Text spTxt = MakeText(searchPill, "SpTxt", "🔍   Search for apps, settings, and case files", 14, new Color(0.70f, 0.76f, 0.84f, 1f), TextAnchor.MiddleLeft, false);
            SetFill(spTxt.GetComponent<RectTransform>(), 16f, 2f);

            // 2. Pinned Apps Header
            GameObject pinHdrRow = new GameObject("PinnedHdrRow");
            pinHdrRow.transform.SetParent(topContent.transform, false);
            pinHdrRow.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 24f);
            HorizontalLayoutGroup phLay = pinHdrRow.AddComponent<HorizontalLayoutGroup>();
            phLay.childControlWidth = true; phLay.childForceExpandWidth = false;
            phLay.childControlHeight = true; phLay.childForceExpandHeight = true;
            Text pinLbl = MakeText(pinHdrRow.transform, "PinLbl", "Pinned", 14, Color.white, TextAnchor.MiddleLeft, true);
            pinLbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Text allLbl = MakeText(pinHdrRow.transform, "AllLbl", "All apps  ›", 12, Case01Palette.TextMuted, TextAnchor.MiddleRight, false);
            LayoutElement alLe = allLbl.gameObject.AddComponent<LayoutElement>();
            alLe.minWidth = 80f; alLe.preferredWidth = 80f; alLe.flexibleWidth = 0f;

            // 3. Pinned 4x2 Clean Icon Grid (Windows 11 style — icon tile + crisp label below!)
            GameObject gridGo = new GameObject("StartGrid");
            gridGo.transform.SetParent(topContent.transform, false);
            gridGo.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 198f);
            GridLayoutGroup grid = gridGo.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(114f, 92f);
            grid.spacing = new Vector2(10f, 10f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;

            AddStartTile(gridGo.transform, "browser",  "Browser",    new Color(0.14f, 0.42f, 0.72f));
            AddStartTile(gridGo.transform, "mail",     "DHIO Mail",  new Color(0.11f, 0.48f, 0.40f));
            AddStartTile(gridGo.transform, "chat",     "DHIO Chat",  new Color(0.36f, 0.28f, 0.64f));
            AddStartTile(gridGo.transform, "defender", "Defender",   new Color(0.66f, 0.18f, 0.22f));
            AddStartTile(gridGo.transform, "files",    "Case Files", new Color(0.64f, 0.46f, 0.14f));
            AddStartTile(gridGo.transform, "policy",   "Policy PDF", new Color(0.58f, 0.20f, 0.26f));
            AddStartTile(gridGo.transform, "notes",    "Notepad",    new Color(0.20f, 0.42f, 0.62f));
            AddStartTile(gridGo.transform, "recycle",  "Recycle Bin",new Color(0.26f, 0.30f, 0.38f));

            // 4. Recommended Recent Files Section (just like Windows 11!)
            Text recLbl = MakeText(topContent.transform, "RecLbl", "Recommended", 14, Color.white, TextAnchor.MiddleLeft, true);
            recLbl.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 22f);

            GameObject recRow = new GameObject("RecGrid");
            recRow.transform.SetParent(topContent.transform, false);
            recRow.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 62f);
            HorizontalLayoutGroup rrLay = recRow.AddComponent<HorizontalLayoutGroup>();
            rrLay.spacing = 12; rrLay.childControlWidth = true; rrLay.childForceExpandWidth = true;
            rrLay.childControlHeight = true; rrLay.childForceExpandHeight = true;

            AddStartRecommendedItem(recRow.transform, "policy", new Color(0.58f, 0.20f, 0.26f), "Policy_v4.2.pdf", "Recently opened", () => OpenApp("policy"));
            AddStartRecommendedItem(recRow.transform, "notes",  new Color(0.20f, 0.42f, 0.62f), "CaseNotes.txt",   "Auto-saved log",  () => OpenApp("notes"));

            // 5. Bottom Windows 11 Footer Strip (Avatar + Name | Power / Step Back Icon)
            RectTransform footDiv = MakePanel(menu, "FootDiv", Case01Palette.GlassBorder, false, false);
            LayoutElement fdLe = footDiv.gameObject.AddComponent<LayoutElement>();
            fdLe.preferredHeight = 1f; fdLe.minHeight = 1f; fdLe.flexibleHeight = 0f;

            RectTransform foot = MakePanel(menu, "Footer", new Color(0.06f, 0.08f, 0.12f, 0.98f), false, false);
            LayoutElement fLe = foot.gameObject.AddComponent<LayoutElement>();
            fLe.preferredHeight = 64f; fLe.minHeight = 64f; fLe.flexibleHeight = 0f;

            HorizontalLayoutGroup footLay = foot.gameObject.AddComponent<HorizontalLayoutGroup>();
            footLay.padding = new RectOffset(24, 20, 10, 10); footLay.spacing = 12;
            footLay.childControlWidth = true; footLay.childForceExpandWidth = false;
            footLay.childControlHeight = false; footLay.childForceExpandHeight = false;
            footLay.childAlignment = TextAnchor.MiddleLeft;

            RectTransform av = MakePanel(foot, "UserAvatar", new Color(0.18f, 0.46f, 0.68f, 1f), false, true);
            av.sizeDelta = new Vector2(36f, 36f);
            LayoutElement avLe = av.gameObject.AddComponent<LayoutElement>();
            avLe.minWidth = 36f; avLe.preferredWidth = 36f; avLe.flexibleWidth = 0f; avLe.minHeight = 36f; avLe.preferredHeight = 36f;
            Text avTxt = MakeText(av, "AvTxt", "IN", 13, Color.white, TextAnchor.MiddleCenter, true);
            SetFill(avTxt.GetComponent<RectTransform>(), 0f, 0f);

            Text usr = MakeText(foot, "User", "<b>Investigator</b>   <color=#94A3B8>·  DHIO Grade III</color>", 14, Case01Palette.TextLight, TextAnchor.MiddleLeft, false);
            usr.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 34f);
            usr.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            RectTransform pwrRt = MakePanel(foot, "StepOutBtn", new Color(0.14f, 0.18f, 0.26f, 1f), true, true);
            pwrRt.sizeDelta = new Vector2(40f, 40f);
            LayoutElement pwrLe = pwrRt.gameObject.AddComponent<LayoutElement>();
            pwrLe.minWidth = 40f; pwrLe.preferredWidth = 40f; pwrLe.flexibleWidth = 0f; pwrLe.minHeight = 40f; pwrLe.preferredHeight = 40f;
            Button pwrBtn = pwrRt.gameObject.AddComponent<Button>();
            pwrBtn.targetGraphic = pwrRt.GetComponent<Image>();
            pwrBtn.onClick.AddListener(() => CloseToOffice(true));
            pwrRt.gameObject.AddComponent<UIHoverFX>().Configure(1.08f);
            Image pwrIc = Case01IconLibrary.AttachIcon(pwrRt, "power", 20f, Color.white);
            pwrIc.rectTransform.anchorMin = new Vector2(0.5f, 0.5f); pwrIc.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            pwrIc.rectTransform.anchoredPosition = Vector2.zero;
            AttachTaskbarTooltip(pwrRt, "Step Back to Office [Esc]");

            startMenuObj = menu.gameObject;
            startMenuObj.SetActive(false);
        }

        private void AddStartTile(Transform parent, string appId, string label, Color badgeCol)
        {
            RectTransform rt = MakePanel(parent, "Start_" + appId, new Color(1f, 1f, 1f, 0.04f), true, true);
            Button btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = rt.GetComponent<Image>();
            ColorBlock cb = btn.colors;
            cb.normalColor = new Color(1f, 1f, 1f, 0.04f);
            cb.highlightedColor = new Color(1f, 1f, 1f, 0.13f);
            cb.pressedColor = new Color(1f, 1f, 1f, 0.18f);
            btn.colors = cb;
            btn.onClick.AddListener(() => OpenApp(appId));
            rt.gameObject.AddComponent<UIHoverFX>().Configure(1.04f);

            VerticalLayoutGroup vl = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(6, 6, 10, 6); vl.spacing = 6;
            vl.childControlWidth = false; vl.childForceExpandWidth = false;
            vl.childControlHeight = false; vl.childForceExpandHeight = false;
            vl.childAlignment = TextAnchor.MiddleCenter;

            RectTransform sq = MakePanel(rt, "IconSq", badgeCol, false, true);
            sq.sizeDelta = new Vector2(42f, 42f);
            Image ic = Case01IconLibrary.AttachIcon(sq, appId, 24f, Color.white);
            ic.rectTransform.anchorMin = new Vector2(0.5f, 0.5f); ic.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            ic.rectTransform.anchoredPosition = Vector2.zero;

            Text t = MakeText(rt, "Lbl", label, 12, Case01Palette.TextLight, TextAnchor.MiddleCenter, false);
            t.GetComponent<RectTransform>().sizeDelta = new Vector2(102f, 22f);
        }

        private void AddStartRecommendedItem(Transform parent, string iconId, Color badgeCol, string title, string subtitle, UnityEngine.Events.UnityAction onClick)
        {
            RectTransform rt = MakePanel(parent, "Rec_" + title, new Color(1f, 1f, 1f, 0.04f), true, true);
            Button btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = rt.GetComponent<Image>();
            ColorBlock cb = btn.colors;
            cb.normalColor = new Color(1f, 1f, 1f, 0.04f);
            cb.highlightedColor = new Color(1f, 1f, 1f, 0.12f);
            btn.colors = cb;
            btn.onClick.AddListener(onClick);

            HorizontalLayoutGroup hl = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.padding = new RectOffset(10, 10, 8, 8); hl.spacing = 10;
            hl.childControlWidth = true; hl.childForceExpandWidth = false;
            hl.childControlHeight = false; hl.childForceExpandHeight = false;
            hl.childAlignment = TextAnchor.MiddleLeft;

            RectTransform sq = MakePanel(rt, "RecIc", badgeCol, false, true);
            sq.sizeDelta = new Vector2(32f, 32f);
            LayoutElement sqLe = sq.gameObject.AddComponent<LayoutElement>();
            sqLe.minWidth = 32f; sqLe.preferredWidth = 32f; sqLe.flexibleWidth = 0f; sqLe.minHeight = 32f; sqLe.preferredHeight = 32f;
            Image ic = Case01IconLibrary.AttachIcon(sq, iconId, 18f, Color.white);
            ic.rectTransform.anchorMin = new Vector2(0.5f, 0.5f); ic.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            ic.rectTransform.anchoredPosition = Vector2.zero;

            Text t = MakeText(rt, "RecTxt", $"<b>{title}</b>\n<size=11><color=#94A3B8>{subtitle}</color></size>", 13, Case01Palette.TextLight, TextAnchor.MiddleLeft, false);
            t.lineSpacing = 1.12f;
            t.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 40f);
            t.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        }

        private void BuildCalendarFlyout(Transform parent)
        {
            // Authentic Windows 11 Dark-Glass Calendar & Shift Agenda Flyout
            RectTransform fly = MakePanel(parent, "CalendarFlyout", new Color(0.08f, 0.11f, 0.16f, 0.96f), true, true);
            fly.anchorMin = new Vector2(1f, 0f); fly.anchorMax = new Vector2(1f, 0f); fly.pivot = new Vector2(1f, 0f);
            fly.sizeDelta = new Vector2(364f, 444f); fly.anchoredPosition = new Vector2(-14f, 74f);
            Outline ol = fly.gameObject.AddComponent<Outline>();
            ol.effectColor = Case01Palette.GlassBorder; ol.effectDistance = new Vector2(1.5f, -1.5f);

            VerticalLayoutGroup v = fly.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(20, 20, 18, 18); v.spacing = 10;
            v.childControlWidth = true; v.childForceExpandWidth = true;
            v.childControlHeight = false; v.childForceExpandHeight = false;

            calClockBigText = MakeText(fly, "CalClock", "09:00", 34, Color.white, TextAnchor.MiddleLeft, true);
            calClockBigText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 38f);

            calDateFullText = MakeText(fly, "CalDate", DateTime.Now.ToString("dddd, MMMM d, yyyy", System.Globalization.CultureInfo.InvariantCulture), 14, Case01Palette.FocusCyan, TextAnchor.MiddleLeft, true);
            calDateFullText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 22f);

            RectTransform div1 = MakePanel(fly, "Div1", Case01Palette.GlassBorder, false, false);
            div1.sizeDelta = new Vector2(0f, 1f);

            // Month header
            Text monthHdr = MakeText(fly, "MonthHdr", DateTime.Now.ToString("MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture), 14, Color.white, TextAnchor.MiddleLeft, true);
            monthHdr.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 24f);

            // 7-column calendar grid
            GameObject gridGo = new GameObject("CalGrid");
            gridGo.transform.SetParent(fly, false);
            gridGo.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 214f);
            GridLayoutGroup grid = gridGo.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(42f, 28f);
            grid.spacing = new Vector2(4f, 4f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 7;

            string[] days = { "Mo", "Tu", "We", "Th", "Fr", "Sa", "Su" };
            foreach (string d in days)
            {
                MakeText(gridGo.transform, "D_" + d, d, 12, Case01Palette.TextMuted, TextAnchor.MiddleCenter, true);
            }

            DateTime now = DateTime.Now;
            DateTime firstOfMonth = new DateTime(now.Year, now.Month, 1);
            int offset = ((int)firstOfMonth.DayOfWeek + 6) % 7; // Monday = 0
            int daysInMonth = DateTime.DaysInMonth(now.Year, now.Month);

            for (int i = 0; i < offset; i++)
            {
                MakeText(gridGo.transform, "Pad_" + i, "", 12, Color.clear, TextAnchor.MiddleCenter, false);
            }
            for (int day = 1; day <= daysInMonth; day++)
            {
                bool isToday = day == now.Day;
                RectTransform cell = MakePanel(gridGo.transform, "Day_" + day, isToday ? Case01Palette.FocusCyan : Color.clear, false, true);
                Text dt = MakeText(cell, "T", day.ToString(), 13, isToday ? Color.white : Case01Palette.TextLight, TextAnchor.MiddleCenter, isToday);
                SetFill(dt.GetComponent<RectTransform>(), 0f, 0f);
            }

            RectTransform div2 = MakePanel(fly, "Div2", Case01Palette.GlassBorder, false, false);
            div2.sizeDelta = new Vector2(0f, 1f);

            // Today's DHIO Shift Agenda card
            RectTransform agCard = MakePanel(fly, "AgendaCard", new Color(0.12f, 0.16f, 0.23f, 1f), false, true);
            agCard.sizeDelta = new Vector2(0f, 68f);
            calAgendaText = MakeText(agCard, "AgendaTxt", "", 13, Case01Palette.TextLight, TextAnchor.MiddleLeft, false);
            calAgendaText.lineSpacing = 1.22f;
            SetFill(calAgendaText.GetComponent<RectTransform>(), 12f, 6f);

            calendarFlyoutObj = fly.gameObject;
            calendarFlyoutObj.SetActive(false);
        }

        private void RefreshCalendarFlyout()
        {
            var sm = Case01ShiftManager.Instance;
            var apps = Case01DesktopApps.Instance;
            if (calClockBigText != null)
                calClockBigText.text = sm != null && sm.Phase != ShiftPhase.LockedPreShift ? sm.ShiftClockFormatted : "09:00";
            if (calDateFullText != null)
                calDateFullText.text = DateTime.Now.ToString("dddd, MMMM d, yyyy", System.Globalization.CultureInfo.InvariantCulture);
            if (calAgendaText != null)
            {
                string status = sm == null || sm.Phase == ShiftPhase.LockedPreShift
                    ? "Day 1 Shift Standby  •  Drawer B-02"
                    : $"Wave {sm.CurrentWave}/3  •  File {sm.CurrentFileIndex + 1}/9 Active";
                int mail = apps != null ? apps.UnreadMailCount : 0;
                int chat = apps != null ? apps.UnreadChatCount : 0;
                calAgendaText.text = $"<b>TODAY'S DHIO SCHEDULE</b>\n<color=#94A3B8>{status}</color>\n<color=#67E8F9>Unread: {mail} Mail  ·  {chat} Chat</color>";
            }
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

            // Windows-11 style Start icon button
            RectTransform startRt = MakePanel(bar, "StartBtn", new Color(0.16f, 0.25f, 0.38f, 0.96f), true, true);
            SetFixedWidth(startRt.gameObject, 50f);
            Button startBtn = startRt.gameObject.AddComponent<Button>();
            startBtn.targetGraphic = startRt.GetComponent<Image>();
            startBtn.onClick.AddListener(() =>
            {
                SoundManager.Instance?.Play("ui_click", 0.4f);
                if (calendarFlyoutObj != null) calendarFlyoutObj.SetActive(false);
                startMenuObj.SetActive(!startMenuObj.activeSelf);
            });
            startRt.gameObject.AddComponent<UIHoverFX>().Configure(1.06f);
            Image startIc = Case01IconLibrary.AttachIcon(startRt, "start", 24f, new Color(0.55f, 0.85f, 1f));
            startIc.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            startIc.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            startIc.rectTransform.anchoredPosition = Vector2.zero;
            AttachTaskbarTooltip(startRt, "Start");

            // Real PC Taskbar pinned app icons (vibrant squircle icons + hover tooltips + live badges)
            AddTaskbarAppBtn(bar, "browser",  "HealthWire Browser", 52f);
            AddTaskbarAppBtn(bar, "mail",     "DHIO Mail",          52f);
            AddTaskbarAppBtn(bar, "chat",     "Team Chat",          52f);
            AddTaskbarAppBtn(bar, "defender", "DHIO Defender",      52f);
            AddTaskbarAppBtn(bar, "files",    "Case Files",         52f);
            AddTaskbarAppBtn(bar, "notes",    "Notepad",            52f);

            GameObject spacer = new GameObject("TraySpacer");
            spacer.transform.SetParent(bar, false);
            taskbarRect = bar;
            taskbarSpacer = spacer.transform;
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

            RectTransform clk = MakePanel(bar, "TrayClock", new Color(0.13f, 0.17f, 0.24f, 1f), true, true);
            SetFixedWidth(clk.gameObject, 152f);
            trayClockBg = clk.GetComponent<Image>();
            Button clkBtn = clk.gameObject.AddComponent<Button>();
            clkBtn.targetGraphic = trayClockBg;
            clkBtn.onClick.AddListener(() =>
            {
                SoundManager.Instance?.Play("ui_click", 0.4f);
                if (startMenuObj != null) startMenuObj.SetActive(false);
                if (calendarFlyoutObj != null)
                {
                    bool next = !calendarFlyoutObj.activeSelf;
                    calendarFlyoutObj.SetActive(next);
                    if (next) RefreshCalendarFlyout();
                }
            });
            clk.gameObject.AddComponent<UIHoverFX>().Configure(1.03f);
            AttachTaskbarTooltip(clk, "Calendar & Shift Schedule");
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
            rt.gameObject.AddComponent<UIHoverFX>().Configure(1.07f);

            // Vibrant Windows-11 / macOS style squircle app icon badge
            Color accent = GetAppAccent(appId);
            RectTransform badgeBg = MakePanel(rt, "AppIconBadge", new Color(accent.r * 0.85f, accent.g * 0.85f, accent.b * 0.85f, 1f), false, true);
            badgeBg.anchorMin = new Vector2(0.5f, 0.5f);
            badgeBg.anchorMax = new Vector2(0.5f, 0.5f);
            badgeBg.pivot = new Vector2(0.5f, 0.5f);
            badgeBg.sizeDelta = new Vector2(34f, 34f);
            badgeBg.anchoredPosition = new Vector2(0f, 1f);

            Image ic = Case01IconLibrary.AttachIcon(badgeBg, appId, 22f, Color.white);
            ic.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            ic.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            ic.rectTransform.anchoredPosition = Vector2.zero;

            // Unread / alert notification badge on top-right of taskbar icon
            RectTransform tBadge = MakePanel(rt, "TaskBadge", Case01Palette.AlertCrimson, false, true);
            tBadge.anchorMin = new Vector2(1f, 1f); tBadge.anchorMax = new Vector2(1f, 1f);
            tBadge.pivot = new Vector2(1f, 1f);
            tBadge.sizeDelta = new Vector2(18f, 18f);
            tBadge.anchoredPosition = new Vector2(-2f, -2f);
            Text tBadgeTxt = MakeText(tBadge, "TBNum", "1", 11, Color.white, TextAnchor.MiddleCenter, true);
            SetFill(tBadgeTxt.GetComponent<RectTransform>(), 1f, 0f);
            tBadge.gameObject.SetActive(false);
            taskbarBadgeObjs[appId] = tBadge.gameObject;
            taskbarBadgeTexts[appId] = tBadgeTxt;

            // Active underline accent pill
            RectTransform ul = MakePanel(rt, "ActivePill", Case01Palette.FocusCyan, false, true);
            ul.anchorMin = new Vector2(0.24f, 0f); ul.anchorMax = new Vector2(0.76f, 0f);
            ul.pivot = new Vector2(0.5f, 0f); ul.sizeDelta = new Vector2(0f, 3f); ul.anchoredPosition = new Vector2(0f, 2f);
            ul.gameObject.SetActive(false);

            AttachTaskbarTooltip(rt, label);

            taskbarAppBtns[appId] = btn;
            taskbarAppBgs[appId] = rt.GetComponent<Image>();
            taskbarUnderlines[appId] = ul.gameObject;
        }

        private void AttachTaskbarTooltip(RectTransform parent, string label)
        {
            RectTransform tip = MakePanel(parent, "HoverTooltip", new Color(0.06f, 0.09f, 0.14f, 0.96f), false, true);
            tip.anchorMin = new Vector2(0.5f, 1f);
            tip.anchorMax = new Vector2(0.5f, 1f);
            tip.pivot = new Vector2(0.5f, 0f);
            float tipW = Mathf.Max(78f, label.Length * 7.6f + 22f);
            tip.sizeDelta = new Vector2(tipW, 28f);
            tip.anchoredPosition = new Vector2(0f, 10f);

            Outline tipOut = tip.gameObject.AddComponent<Outline>();
            tipOut.effectColor = Case01Palette.GlassBorder;
            tipOut.effectDistance = new Vector2(1f, -1f);

            Text tipTxt = MakeText(tip, "TipTxt", label, 12, Color.white, TextAnchor.MiddleCenter, true);
            SetFill(tipTxt.GetComponent<RectTransform>(), 8f, 2f);
            tip.gameObject.SetActive(false);

            parent.gameObject.AddComponent<TaskbarIconTooltip>().Configure(tip.gameObject);
        }

        // Compact notification strip, top-right just under the window title bar: that corner of the tab/URL bars
        // is always empty, so it never covers stamps, claims or the taskbar.
        private const float ToastW = 480f, ToastH = 88f, ToastY = -50f;

        private void BuildOSToast(Transform parent)
        {
            RectTransform tRt = MakePanel(parent, "OSToast", Case01Palette.GlassElevated, true, true);
            tRt.anchorMin = new Vector2(1f, 1f); tRt.anchorMax = new Vector2(1f, 1f); tRt.pivot = new Vector2(1f, 1f);
            tRt.sizeDelta = new Vector2(ToastW, ToastH); tRt.anchoredPosition = new Vector2(ToastW + 40f, ToastY);
            Outline ol = tRt.gameObject.AddComponent<Outline>();
            ol.effectColor = Case01Palette.HighlightGold; ol.effectDistance = new Vector2(1.5f, -1.5f);

            osToastBg = tRt.GetComponent<Image>();
            osToastTitleText = MakeText(tRt, "TT", "", 16, Case01Palette.HighlightGold, TextAnchor.MiddleLeft, true);
            RectTransform ttRt = osToastTitleText.GetComponent<RectTransform>();
            ttRt.anchorMin = new Vector2(0f, 0.5f); ttRt.anchorMax = new Vector2(1f, 1f);
            ttRt.offsetMin = new Vector2(16f, 0f); ttRt.offsetMax = new Vector2(-128f, -6f);
            osToastTitleText.horizontalOverflow = HorizontalWrapMode.Wrap; osToastTitleText.verticalOverflow = VerticalWrapMode.Truncate;

            osToastBodyText = MakeText(tRt, "TB", "", 14, Case01Palette.TextLight, TextAnchor.UpperLeft, false);
            RectTransform tbRt = osToastBodyText.GetComponent<RectTransform>();
            tbRt.anchorMin = new Vector2(0f, 0f); tbRt.anchorMax = new Vector2(1f, 0.52f);
            tbRt.offsetMin = new Vector2(16f, 6f); tbRt.offsetMax = new Vector2(-128f, 0f);
            osToastBodyText.horizontalOverflow = HorizontalWrapMode.Wrap; osToastBodyText.verticalOverflow = VerticalWrapMode.Truncate;
            osToastBodyText.resizeTextForBestFit = true; osToastBodyText.resizeTextMinSize = 11; osToastBodyText.resizeTextMaxSize = 14;

            osToastActionBtn = MakeButton(tRt, "TAct", "OPEN", Case01Palette.VerifiedPine, Color.white, 14, () =>
            {
                Action cb = osToastCallback;
                DismissOSToast();
                cb?.Invoke();
            });
            RectTransform taRt = osToastActionBtn.GetComponent<RectTransform>();
            taRt.anchorMin = taRt.anchorMax = new Vector2(1f, 0.5f); taRt.pivot = new Vector2(1f, 0.5f);
            taRt.sizeDelta = new Vector2(78f, 36f); taRt.anchoredPosition = new Vector2(-44f, 0f);

            osToastCloseBtn = MakeButton(tRt, "TClose", "✕", new Color(0.22f, 0.26f, 0.33f, 1f), Color.white, 12, DismissOSToast);
            RectTransform tcRt = osToastCloseBtn.GetComponent<RectTransform>();
            tcRt.anchorMin = tcRt.anchorMax = new Vector2(1f, 0.5f); tcRt.pivot = new Vector2(1f, 0.5f);
            tcRt.sizeDelta = new Vector2(30f, 30f); tcRt.anchoredPosition = new Vector2(-8f, 0f);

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

    internal class TaskbarIconTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private GameObject tooltipObj;

        public void Configure(GameObject tooltip)
        {
            tooltipObj = tooltip;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (tooltipObj != null) tooltipObj.SetActive(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (tooltipObj != null) tooltipObj.SetActive(false);
        }

        private void OnDisable()
        {
            if (tooltipObj != null) tooltipObj.SetActive(false);
        }
    }
}
