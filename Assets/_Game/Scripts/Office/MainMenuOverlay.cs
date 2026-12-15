using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace HealthFiles
{
    /// <summary>
    /// Editorial Aged-Parchment Main Menu (matching the case system's Esc Pause Menu aesthetic 1:1!)
    /// - Transparent over the live 3D Detective Office with smooth multi-angle cinematic camera shots
    /// - Plays chill lo-fi detective ambient music ('Audio/menu_chill') while muting in-game SFX/phone ring
    /// - Includes Settings (Volume slider, Mute, Graphics Quality Low/Med/High, Fullscreen) & Visual Keycap Controls!
    /// </summary>
    public class MainMenuOverlay : MonoBehaviour
    {
        public static MainMenuOverlay Instance { get; private set; }

        private static readonly Color PaperBase      = new Color(0.945f, 0.918f, 0.859f, 0.98f); // Warm Parchment (#F1EAE0)
        private static readonly Color PaperCream     = new Color(0.980f, 0.965f, 0.933f, 0.99f); // Crisp Editorial Ivory (#FAF6EE)
        private static readonly Color PaperCard      = new Color(0.898f, 0.855f, 0.784f, 0.98f); // Soft Warm Parchment Card
        private static readonly Color PaperBorder    = new Color(0.56f,  0.49f,  0.39f,  0.95f);
        private static readonly Color InkPrimary     = new Color(0.11f,  0.08f,  0.09f,  1f);    // Warm Espresso Ink (#1C1417)
        private static readonly Color InkMuted       = new Color(0.32f,  0.26f,  0.27f,  1f);
        private static readonly Color AccentBurgundy = new Color(0.388f, 0.122f, 0.173f, 1f);    // Warm Merlot Wine (#631F2C)
        private static readonly Color AccentWineBtn  = new Color(0.502f, 0.169f, 0.231f, 1f);    // Warm Wine CTA (#802B3B)
        private static readonly Color AccentSage     = new Color(0.106f, 0.420f, 0.302f, 1f);    // Refined Pine ON badge (#1B6B4D)
        private static readonly Color AccentOchre    = new Color(0.58f,  0.39f,  0.12f,  1f);
        private static readonly Color GoldTrim       = new Color(0.76f,  0.60f,  0.28f,  1f);    // Antique Gold (#C29947)
        private static readonly Color KeycapBg       = new Color(0.98f,  0.96f,  0.93f,  1f);

        private GameObject menuCanvasObj;
        private GameObject settingsCardObj;
        private GameObject controlsCardObj;
        private GameObject inGameHudCanvas;
        private AudioSource musicSource;
        private bool isMenuActive = true;
        private float shotTimer;
        private int currentShotIndex;

        // Live Settings UI refs
        private Image mutePillBg;
        private Text mutePillLabel;
        private readonly Image[] qualitySegBgs = new Image[3];
        private readonly Text[] qualitySegLabels = new Text[3];
        private readonly Image[] displaySegBgs = new Image[2];
        private readonly Text[] displaySegLabels = new Text[2];
        private Image settingsNavBg;
        private Image controlsNavBg;

        private readonly Vector3[] shotStarts =
        {
            new Vector3(-1.35f, 1.82f, -1.25f),
            new Vector3( 0.85f, 1.62f, -1.40f),
            new Vector3(-0.30f, 1.75f,  1.65f)
        };
        private readonly Vector3[] shotEnds =
        {
            new Vector3( 0.95f, 1.68f, -0.85f),
            new Vector3( 1.25f, 1.48f,  0.55f),
            new Vector3(-0.65f, 1.55f, -0.45f)
        };
        private readonly Vector3[] shotTargets =
        {
            new Vector3( 0.05f, 1.02f,  1.85f),
            new Vector3( 3.10f, 1.48f, -0.40f),
            new Vector3(-3.00f, 1.32f,  0.95f)
        };

        public static bool IsActive => Instance != null && Instance.isMenuActive;

        private void Awake()
        {
            Instance = this;
            BuildMainMenuUI();
            SetupMenuMusic();
            GameSettings.EnsureLoaded();
            GameSettings.Changed += ApplyCardLayout;
            ApplyCardLayout();
        }

        private void OnDestroy()
        {
            GameSettings.Changed -= ApplyCardLayout;
        }

        private static void SetAnchors(GameObject go, float x0, float y0, float x1, float y1)
        {
            if (go == null) return;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(x0, y0); rt.anchorMax = new Vector2(x1, y1);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        /// <summary>With Large text the whole menu zooms in, so the cards get taller to keep everything inside.</summary>
        private void ApplyCardLayout()
        {
            bool large = GameSettings.LargeText;
            Transform left = menuCanvasObj != null ? menuCanvasObj.transform.Find("TransparentBlocker/MainMenuDossierCard") : null;
            if (large)
            {
                SetAnchors(left != null ? left.gameObject : null, 0.03f, 0.03f, 0.40f, 0.97f);
                SetAnchors(settingsCardObj, 0.42f, 0.03f, 0.96f, 0.97f);
                SetAnchors(controlsCardObj, 0.42f, 0.06f, 0.97f, 0.94f);
                SetAnchors(todayCardObj, 0.42f, 0.08f, 0.96f, 0.92f);
            }
            else
            {
                SetAnchors(left != null ? left.gameObject : null, 0.045f, 0.11f, 0.385f, 0.89f);
                SetAnchors(settingsCardObj, 0.43f, 0.10f, 0.92f, 0.90f);
                SetAnchors(controlsCardObj, 0.43f, 0.21f, 0.93f, 0.79f);
                SetAnchors(todayCardObj, 0.43f, 0.21f, 0.92f, 0.81f);
            }
        }

        /// <summary>
        /// A day chosen from the menu while a game was running. The office scene is reloaded so every day starts
        /// from a clean state; after the reload the new menu starts that day by itself. -1 = nothing pending.
        /// </summary>
        private static int pendingStartDay = -1;

        private void Start()
        {
            isMenuActive = true;
            HideOtherHudCanvases(true);
            if (CameraViewpointController.Instance != null)
            {
                CameraViewpointController.Instance.IsCameraLockedByModal = true;
            }
            if (pendingStartDay >= 0)
            {
                int day = pendingStartDay;
                pendingStartDay = -1;
                if (menuCanvasObj != null) menuCanvasObj.SetActive(false);
                StartCoroutine(StartPendingDayRoutine(day));
            }
        }

        /// <summary>Waits until the day controllers (Day 2, Day 3, Day 4) have been created by the reload, then starts the day.</summary>
        private System.Collections.IEnumerator StartPendingDayRoutine(int day)
        {
            yield return new WaitForSecondsRealtime(0.6f);
            StartAtDay(day);
        }

        /// <summary>From the end of the game (Case Closed file): reload the office scene and show the title screen.</summary>
        public static void ReturnToTitle()
        {
            SoundManager.Instance?.Play("ui_click", 0.7f);
            pendingStartDay = -1;
            if (DayEndReportScreen.Instance != null) Destroy(DayEndReportScreen.Instance.gameObject);
            CampaignStateManager.Instance?.ClearClockPauses();
            Time.timeScale = 1f;
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            UnityEngine.SceneManagement.SceneManager.LoadScene(scene.name);
        }

        /// <summary>Choosing a day while a game is running: reload the office scene and start that day after the reload.</summary>
        private void RestartAtDay(int day)
        {
            SoundManager.Instance?.Play("ui_click", 0.7f);
            pendingStartDay = Mathf.Clamp(day, 0, 4);
            // The Day End report lives outside the scene (DontDestroyOnLoad): close it so it does not stay on screen.
            if (DayEndReportScreen.Instance != null) Destroy(DayEndReportScreen.Instance.gameObject);
            CampaignStateManager.Instance?.ClearClockPauses();
            Time.timeScale = 1f;
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            UnityEngine.SceneManagement.SceneManager.LoadScene(scene.name);
        }

        private Text startBtnLabel;
        private bool openedFromGame;
        private string resumeViewpoint = "Desk";
        private bool resumeCameraLocked;

        /// <summary>Esc menu → Main Menu: shows the title screen over the office; START becomes CONTINUE.</summary>
        /// <summary>In-game Esc menu: same screen as the title menu, but no camera tour/music, the game clock is paused, a TODAY card is shown.</summary>
        public void ShowAsPause()
        {
            if (isMenuActive) return;
            ShowFromGame();
            SetPauseMode(true);
        }

        private bool pauseMode;
        private GameObject backToTitleBtnObj;
        private GameObject chooseDayBtnObj;
        private GameObject daysCardObj;
        private GameObject todayCardObj;
        private Text todayBodyText;
        private Text subtitleText;

        private void SetPauseMode(bool on)
        {
            pauseMode = on;
            if (backToTitleBtnObj != null) backToTitleBtnObj.SetActive(on);
            // Choosing a day only makes sense from the title screen, not in the middle of a game.
            if (chooseDayBtnObj != null) chooseDayBtnObj.SetActive(!on);
            if (on && daysCardObj != null) daysCardObj.SetActive(false);
            if (subtitleText != null) subtitleText.text = on ? "Case Zero  ·  Paused" : "Case Zero";
            RefreshTodayCard();
            if (todayCardObj != null) todayCardObj.SetActive(on && (settingsCardObj == null || !settingsCardObj.activeSelf) && (controlsCardObj == null || !controlsCardObj.activeSelf));
            if (on)
            {
                if (musicSource != null && musicSource.isPlaying) musicSource.Stop();
            }
            else
            {
                shotTimer = 0f;
                if (musicSource != null && musicSource.clip != null && !musicSource.isPlaying) { musicSource.volume = 0f; musicSource.Play(); }
            }
        }

        private void RefreshTodayCard()
        {
            if (todayBodyText == null) return;
            var sb = new System.Text.StringBuilder();
            var cs = CampaignStateManager.Instance;
            int day = cs != null ? cs.ActiveDay : 0;
            sb.Append($"<b>DAY {day}</b>\n\n");
            if (cs != null && cs.Objectives.Count > 0)
            {
                foreach (var o in cs.Objectives)
                    sb.Append(o.Completed ? $"<color=#1B6B4D>☑</color>  <color=#8A7E72>{o.Label}</color>\n" : $"☐  {o.Label}\n");
            }
            else sb.Append("<i>Your goals for today will appear here.</i>\n");
            var pm = PersonalizationManager.Instance;
            if (pm != null)
                sb.Append($"\n<color=#631F2C><b>DHLI</b></color>   Reliability {pm.reliabilityScore}   ·   Privacy {pm.privacyScore}   ·   Navigation {pm.navigationScore}");
            todayBodyText.text = sb.ToString();
        }

        public void ShowFromGame()
        {
            if (isMenuActive) return;
            openedFromGame = true;
            isMenuActive = true;
            CampaignStateManager.Instance?.PushClockPause("menu");
            SetPauseMode(false);
            if (CameraViewpointController.Instance != null)
            {
                resumeViewpoint = CameraViewpointController.Instance.CurrentViewpointId ?? "Desk";
                resumeCameraLocked = CameraViewpointController.Instance.IsCameraLockedByModal;
                CameraViewpointController.Instance.IsCameraLockedByModal = true;
            }
            if (startBtnLabel != null) startBtnLabel.text = "▶   CONTINUE";
            if (menuCanvasObj != null) menuCanvasObj.SetActive(true);
            if (settingsCardObj != null) settingsCardObj.SetActive(false);
            if (controlsCardObj != null) controlsCardObj.SetActive(false);
            RefreshNavHighlights();
            RefreshSettingsWidgets();
            HideOtherHudCanvases(true);
            shotTimer = 0f;
            if (musicSource != null && musicSource.clip != null && !musicSource.isPlaying) { musicSource.volume = 0f; musicSource.Play(); }
        }

        private void ResumeGame()
        {
            isMenuActive = false;
            openedFromGame = false;
            pauseMode = false;
            if (todayCardObj != null) todayCardObj.SetActive(false);
            if (backToTitleBtnObj != null) backToTitleBtnObj.SetActive(false);
            if (musicSource != null && musicSource.isPlaying) musicSource.Stop();
            CampaignStateManager.Instance?.PopClockPause("menu");
            SoundManager.Instance?.Play("ui_click", 0.7f);
            if (menuCanvasObj != null) menuCanvasObj.SetActive(false);
            if (inGameHudCanvas != null) inGameHudCanvas.SetActive(true);
            if (CameraViewpointController.Instance != null)
            {
                CameraViewpointController.Instance.ClearTemporaryOverridePose();
                CameraViewpointController.Instance.JumpToViewpointImmediate(string.IsNullOrEmpty(resumeViewpoint) ? "Desk" : resumeViewpoint);
                CameraViewpointController.Instance.IsCameraLockedByModal = resumeCameraLocked;
            }
        }

        private void HideOtherHudCanvases(bool hide)
        {
            if (inGameHudCanvas == null)
            {
                CaseZeroHUD hud = FindFirstObjectByType<CaseZeroHUD>();
                if (hud != null)
                {
                    if (hud.HudCanvasObject != null)
                    {
                        inGameHudCanvas = hud.HudCanvasObject;
                    }
                    else
                    {
                        Canvas[] all = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                        foreach (Canvas c in all)
                        {
                            if (c.gameObject != menuCanvasObj &&
                                c.renderMode == RenderMode.ScreenSpaceOverlay &&
                                c.gameObject.name == "CaseZero_HUD_Canvas")
                            {
                                inGameHudCanvas = c.gameObject;
                                break;
                            }
                        }
                    }
                }
            }
            if (inGameHudCanvas != null)
            {
                inGameHudCanvas.SetActive(!hide);
            }
        }

        private void SetupMenuMusic()
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.spatialBlend = 0f;
            musicSource.volume = 0.42f;
            AudioClip chill = Resources.Load<AudioClip>("Audio/menu_chill");
            if (chill != null)
            {
                musicSource.clip = chill;
                musicSource.Play();
            }
        }

        private void Update()
        {
            if (!isMenuActive)
            {
                if (musicSource != null && musicSource.isPlaying)
                {
                    if (IntroBriefingSequence.IsPlaying)
                    {
                        musicSource.volume = Mathf.MoveTowards(musicSource.volume, 0.14f * GameSettings.Music, Time.unscaledDeltaTime * 0.6f);
                        return;
                    }
                    musicSource.volume = Mathf.MoveTowards(musicSource.volume, 0f, Time.deltaTime * 0.8f);
                    if (musicSource.volume <= 0.005f) musicSource.Stop();
                }
                return;
            }

            if (pauseMode)
            {
                bool esc = false;
#if ENABLE_INPUT_SYSTEM
                esc = UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame;
#endif
                if (esc)
                {
                    if ((settingsCardObj != null && settingsCardObj.activeSelf) || (controlsCardObj != null && controlsCardObj.activeSelf))
                    {
                        settingsCardObj.SetActive(false); controlsCardObj.SetActive(false);
                        RefreshNavHighlights();
                        if (todayCardObj != null) todayCardObj.SetActive(true);
                    }
                    else ResumeGame();
                }
                if (inGameHudCanvas == null || inGameHudCanvas.activeSelf) HideOtherHudCanvases(true);
                return;
            }
            if (musicSource != null && musicSource.isPlaying) musicSource.volume = Mathf.MoveTowards(musicSource.volume, 0.42f * GameSettings.Music, Time.unscaledDeltaTime * 0.8f);
            if (CameraViewpointController.Instance == null) return;
            if (inGameHudCanvas == null || inGameHudCanvas.activeSelf) HideOtherHudCanvases(true);

            const float shotDuration = 8.5f;
            shotTimer += Time.deltaTime;
            if (shotTimer >= shotDuration)
            {
                shotTimer = 0f;
                currentShotIndex = (currentShotIndex + 1) % shotStarts.Length;
            }

            float t = Mathf.SmoothStep(0f, 1f, shotTimer / shotDuration);
            Vector3 pos = Vector3.Lerp(shotStarts[currentShotIndex], shotEnds[currentShotIndex], t);
            Vector3 look = shotTargets[currentShotIndex];
            CameraViewpointController.Instance.SetTemporaryOverridePose(pos, Quaternion.LookRotation(look - pos));
        }

        public void StartGame()
        {
            if (!isMenuActive) return;
            if (openedFromGame)
            {
                ResumeGame();
                return;
            }
            isMenuActive = false;
            SoundManager.Instance?.Play("ui_click", 0.7f);
            if (menuCanvasObj != null) menuCanvasObj.SetActive(false);

            bool startsDay0 = Day0TutorialController.Instance != null &&
                (MissionManager.Instance == null || MissionManager.Instance.CurrentState < MissionState.Sofia_Ready);
            if (startsDay0 && !IntroBriefingSequence.IsPlaying)
            {
                IntroBriefingSequence.Play(() => ContinueIntoGame(true));
                return;
            }
            ContinueIntoGame(startsDay0);
        }

        private void ContinueIntoGame(bool startDay0)
        {
            if (inGameHudCanvas != null) inGameHudCanvas.SetActive(true);
            if (CameraViewpointController.Instance != null)
            {
                CameraViewpointController.Instance.ClearTemporaryOverridePose();
                CameraViewpointController.Instance.MoveToViewpoint("Desk");
            }

            if (startDay0 && Day0TutorialController.Instance != null &&
                (MissionManager.Instance == null || MissionManager.Instance.CurrentState < MissionState.Sofia_Ready))
            {
                Day0TutorialController.Instance.BeginDay0();
            }
        }

        private void RefreshNavHighlights()
        {
            bool sOpen = settingsCardObj != null && settingsCardObj.activeSelf;
            bool cOpen = controlsCardObj != null && controlsCardObj.activeSelf;
            if (settingsNavBg != null) settingsNavBg.color = sOpen ? new Color(0.90f, 0.84f, 0.77f, 1f) : PaperCard;
            if (controlsNavBg != null) controlsNavBg.color = cOpen ? new Color(0.90f, 0.84f, 0.77f, 1f) : PaperCard;
        }

        private void BuildMainMenuUI()
        {
            Font fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Font headingFont = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Cambria", "Times New Roman" }, 28) ?? fallback;
            Font bodyFont = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Calibri", "Arial" }, 14) ?? fallback;
            Font monoFont = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Courier New", "Arial" }, 13) ?? fallback;

            menuCanvasObj = new GameObject("MainMenu_Overlay_Canvas");
            Canvas canvas = menuCanvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60;

            CanvasScaler scaler = menuCanvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            menuCanvasObj.AddComponent<GraphicRaycaster>();

            GameObject blocker = new GameObject("TransparentBlocker");
            blocker.transform.SetParent(menuCanvasObj.transform, false);
            Image bImg = blocker.AddComponent<Image>();
            bImg.color = new Color(0.06f, 0.05f, 0.04f, 0.14f);
            bImg.raycastTarget = true;
            SetFill(blocker.GetComponent<RectTransform>(), 0, 0);

            Sprite rounded = Case01IconLibrary.CrispCardSprite;
            Sprite crispKeySprite = CreateSmallRadiusSprite(4);
            Sprite crispRowSprite = CreateSmallRadiusSprite(6);

            // Floating Editorial Aged-Parchment Dossier Card on the left (Design #1: Editorial Dossier)
            GameObject card = new GameObject("MainMenuDossierCard");
            card.transform.SetParent(blocker.transform, false);
            Image cardBg = card.AddComponent<Image>();
            if (rounded != null) { cardBg.sprite = rounded; cardBg.type = Image.Type.Sliced; }
            cardBg.color = PaperBase;
            Outline ol = card.AddComponent<Outline>();
            ol.effectColor = PaperBorder; ol.effectDistance = new Vector2(1.8f, -1.8f);
            Shadow cardSh = card.AddComponent<Shadow>();
            cardSh.effectColor = new Color(0f, 0f, 0f, 0.34f); cardSh.effectDistance = new Vector2(4f, -6f);
            RectTransform cRt = card.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.045f, 0.11f); cRt.anchorMax = new Vector2(0.385f, 0.89f);
            cRt.offsetMin = Vector2.zero; cRt.offsetMax = Vector2.zero;

            GameObject topBar = new GameObject("EditorialTopBar");
            topBar.transform.SetParent(card.transform, false);
            topBar.AddComponent<Image>().color = AccentBurgundy;
            RectTransform tbRt = topBar.GetComponent<RectTransform>();
            tbRt.anchorMin = new Vector2(0f, 1f); tbRt.anchorMax = new Vector2(1f, 1f); tbRt.pivot = new Vector2(0.5f, 1f);
            tbRt.sizeDelta = new Vector2(0f, 8f); tbRt.anchoredPosition = Vector2.zero;

            GameObject goldBar = new GameObject("EditorialGoldRule");
            goldBar.transform.SetParent(card.transform, false);
            goldBar.AddComponent<Image>().color = GoldTrim;
            RectTransform gbRt = goldBar.GetComponent<RectTransform>();
            gbRt.anchorMin = new Vector2(0f, 1f); gbRt.anchorMax = new Vector2(1f, 1f); gbRt.pivot = new Vector2(0.5f, 1f);
            gbRt.sizeDelta = new Vector2(0f, 2.5f); gbRt.anchoredPosition = new Vector2(0f, -8f);

            GameObject col = new GameObject("MenuCol");
            col.transform.SetParent(card.transform, false);
            SetFill(col.AddComponent<RectTransform>(), 28, 24);
            VerticalLayoutGroup lay = col.AddComponent<VerticalLayoutGroup>();
            lay.spacing = 10f;
            lay.childControlWidth = true; lay.childForceExpandWidth = true;
            lay.childControlHeight = false; lay.childForceExpandHeight = false;

            CreateLabel(col.transform, "Tag", "CASE FILE #00  ·  MEDORA HEALTH AUTHORITY", monoFont, 11, AccentWineBtn, FontStyle.Bold, 20f);
            CreateLabel(col.transform, "Title", "THE HEALTH FILES", headingFont, 34, InkPrimary, FontStyle.Bold, 44f);
            subtitleText = CreateLabel(col.transform, "Sub", "Case Zero", headingFont, 18, AccentBurgundy, FontStyle.Italic, 24f);

            GameObject div = new GameObject("Divider");
            div.transform.SetParent(col.transform, false);
            div.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 2f);
            LayoutElement dle = div.AddComponent<LayoutElement>(); dle.minHeight = 2f; dle.preferredHeight = 2f;
            div.AddComponent<Image>().color = new Color(0.76f, 0.60f, 0.28f, 0.65f);

            CreateLabel(col.transform, "Desc",
                "Your first week in Room 504. Check viral health claims, protect people's data, and find out what's really behind VitaPulse.",
                bodyFont, 13, InkMuted, FontStyle.Normal, 64f);

            Button startBtn = CreateMenuButton(col.transform, "BtnStart", "▶   START INVESTIGATION", bodyFont, rounded, AccentBurgundy, PaperCream, 48f, StartGame);
            startBtnLabel = startBtn.GetComponentInChildren<Text>();
            Outline startOl = startBtn.GetComponent<Outline>();
            if (startOl != null) { startOl.effectColor = GoldTrim; startOl.effectDistance = new Vector2(1.5f, -1.5f); }

            Button setBtn = CreateMenuButton(col.transform, "BtnSettings", "⚙   SETTINGS", bodyFont, rounded, PaperCard, InkPrimary, 40f, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.55f);
                bool show = !settingsCardObj.activeSelf;
                controlsCardObj.SetActive(false);
                if (daysCardObj != null) daysCardObj.SetActive(false);
                settingsCardObj.SetActive(show);
                if (todayCardObj != null) todayCardObj.SetActive(pauseMode && !show);
                RefreshNavHighlights();
            });
            settingsNavBg = setBtn.GetComponent<Image>();

            Button ctlBtn = CreateMenuButton(col.transform, "BtnControls", "⌨   CONTROLS", bodyFont, rounded, PaperCard, InkPrimary, 40f, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.55f);
                bool show = !controlsCardObj.activeSelf;
                settingsCardObj.SetActive(false);
                if (daysCardObj != null) daysCardObj.SetActive(false);
                controlsCardObj.SetActive(show);
                if (todayCardObj != null) todayCardObj.SetActive(pauseMode && !show);
                RefreshNavHighlights();
            });
            controlsNavBg = ctlBtn.GetComponent<Image>();

            // Jump straight to one day of the week (for graders and testers: the full week takes about an hour).
            Button dayBtn = CreateMenuButton(col.transform, "BtnChooseDay", "☰   CHOOSE A DAY", bodyFont, rounded, PaperCard, InkPrimary, 40f, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.55f);
                bool show = !daysCardObj.activeSelf;
                settingsCardObj.SetActive(false);
                controlsCardObj.SetActive(false);
                daysCardObj.SetActive(show);
                RefreshNavHighlights();
            });
            chooseDayBtnObj = dayBtn.gameObject;

            // Understated editorial Quit button (harmonizes with wine palette instead of harsh red block!)
            Button backToTitle = CreateMenuButton(col.transform, "BtnBackToTitle", "⌂   MAIN MENU", bodyFont, rounded, PaperCard, InkPrimary, 40f, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.55f);
                settingsCardObj.SetActive(false); controlsCardObj.SetActive(false);
                RefreshNavHighlights();
                SetPauseMode(false);
            });
            backToTitleBtnObj = backToTitle.gameObject;
            backToTitleBtnObj.SetActive(false);

            CreateMenuButton(col.transform, "BtnQuit", "✕   QUIT", bodyFont, rounded, PaperCream, AccentWineBtn, 36f, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.55f);
#if UNITY_EDITOR
                EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            });

            CreateLabel(col.transform, "Footer", "Esc in game opens the pause menu  ·  POLIMI eHealth Lab", bodyFont, 11, InkMuted, FontStyle.Italic, 20f);
            CreateLabel(col.transform, "Fiction", "A work of fiction: every person, app, company and website in this game is invented. Real institutions appear only in fictional roles.", bodyFont, 10, InkMuted, FontStyle.Italic, 30f);

            // === RIGHT PANEL 1: SETTINGS (AUDIO + GRAPHICS + FULLSCREEN) ===
            BuildSettingsCard(blocker.transform, headingFont, bodyFont, monoFont, rounded);

            // === RIGHT PANEL 2: VISUAL KEYCAP CONTROLS ===
            BuildVisualControlsCard(blocker.transform, headingFont, bodyFont, monoFont, rounded, crispRowSprite, crispKeySprite);
            BuildTodayCard(blocker.transform, bodyFont, monoFont, rounded);
            BuildDaysCard(blocker.transform, bodyFont, monoFont, rounded);
        }

        private void BuildDaysCard(Transform parent, Font bodyFont, Font monoFont, Sprite rounded)
        {
            GameObject card = new GameObject("ChooseDayCard");
            card.transform.SetParent(parent, false);
            Image bg = card.AddComponent<Image>();
            if (rounded != null) { bg.sprite = rounded; bg.type = Image.Type.Sliced; }
            bg.color = PaperCream;
            Outline ol = card.AddComponent<Outline>(); ol.effectColor = PaperBorder; ol.effectDistance = new Vector2(1.8f, -1.8f);
            Shadow sh = card.AddComponent<Shadow>(); sh.effectColor = new Color(0f, 0f, 0f, 0.34f); sh.effectDistance = new Vector2(4f, -6f);
            RectTransform rt = card.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.43f, 0.14f); rt.anchorMax = new Vector2(0.92f, 0.86f);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

            VerticalLayoutGroup outerV = card.AddComponent<VerticalLayoutGroup>();
            outerV.childControlWidth = true; outerV.childForceExpandWidth = true;
            outerV.childControlHeight = true; outerV.childForceExpandHeight = false;

            BuildRightCardRibbon(card.transform, "CHOOSE A DAY", monoFont, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.5f);
                daysCardObj.SetActive(false);
                RefreshNavHighlights();
            });

            GameObject col = new GameObject("DaysCol");
            col.transform.SetParent(card.transform, false);
            col.AddComponent<RectTransform>();
            LayoutElement le = col.AddComponent<LayoutElement>();
            le.flexibleHeight = 1f; le.preferredHeight = 430f;
            VerticalLayoutGroup lay = col.AddComponent<VerticalLayoutGroup>();
            lay.padding = new RectOffset(26, 26, 18, 16); lay.spacing = 10f;
            lay.childControlWidth = true; lay.childForceExpandWidth = true;
            lay.childControlHeight = false; lay.childForceExpandHeight = false;

            CreateLabel(col.transform, "DaysNote",
                "Start the week from any day. Earlier days count as played well: you get their evidence. During a game, this leaves the current day.",
                bodyFont, 12, InkMuted, FontStyle.Italic, 50f);

            string[] days =
            {
                "DAY 0  ·  Monday  ·  First morning (tutorial)",
                "DAY 1  ·  Tuesday  ·  Alex: the hidden letter",
                "DAY 2  ·  Wednesday  ·  Sofia: the viral reel",
                "DAY 3  ·  Thursday  ·  Daniel: the false portal",
                "DAY 4  ·  Friday  ·  The final report"
            };
            for (int i = 0; i < days.Length; i++)
            {
                int day = i;
                CreateMenuButton(col.transform, "BtnDay" + i, days[i], bodyFont, rounded, PaperCard, InkPrimary, 46f, () => StartAtDay(day));
            }

            daysCardObj = card;
            daysCardObj.SetActive(false);
        }

        /// <summary>Title screen → straight into one day of the week (no opening film, no Day 0 for later days).</summary>
        public void StartAtDay(int day)
        {
            if (!isMenuActive) return;
            if (openedFromGame)
            {
                // From the in-game menu: the current day is left and the chosen day starts fresh.
                RestartAtDay(day);
                return;
            }
            if (daysCardObj != null) daysCardObj.SetActive(false);
            if (day <= 0)
            {
                StartGame();
                return;
            }

            isMenuActive = false;
            SoundManager.Instance?.Play("ui_click", 0.7f);
            if (menuCanvasObj != null) menuCanvasObj.SetActive(false);
            ContinueIntoGame(false);

            switch (day)
            {
                case 1:
                    DayBriefingAndTvOverlay.Instance?.StopAllCoroutines();
                    Day0TutorialController.Instance?.ForceSkipDay0();
                    if (CameraViewpointController.Instance != null) CameraViewpointController.Instance.IsCameraLockedByModal = false;
                    MissionManager.Instance?.BeginDay1FromDay0();
                    break;
                case 2:
                    HealthFiles.Day2.SofiaCaseController.SkipToDay2Morning();
                    break;
                case 3:
                    HealthFiles.Day3.DanielCaseController.SkipToDay3Morning();
                    break;
                default:
                    HealthFiles.Day4.FinalDayController.SkipToFinalDay();
                    break;
            }
        }

        private void BuildSettingsCard(Transform parent, Font headingFont, Font bodyFont, Font monoFont, Sprite rounded)
        {
            GameObject sCard = new GameObject("SettingsDossierCard");
            sCard.transform.SetParent(parent, false);
            Image sBg = sCard.AddComponent<Image>();
            if (rounded != null) { sBg.sprite = rounded; sBg.type = Image.Type.Sliced; }
            sBg.color = PaperCream;
            Outline ol = sCard.AddComponent<Outline>(); ol.effectColor = PaperBorder; ol.effectDistance = new Vector2(1.8f, -1.8f);
            Shadow sh = sCard.AddComponent<Shadow>(); sh.effectColor = new Color(0f, 0f, 0f, 0.34f); sh.effectDistance = new Vector2(4f, -6f);
            RectTransform rt = sCard.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.43f, 0.10f); rt.anchorMax = new Vector2(0.92f, 0.90f);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

            VerticalLayoutGroup outerV = sCard.AddComponent<VerticalLayoutGroup>();
            outerV.padding = new RectOffset(0, 0, 0, 0); outerV.spacing = 0f;
            outerV.childControlWidth = true; outerV.childForceExpandWidth = true;
            outerV.childControlHeight = true; outerV.childForceExpandHeight = false;

            // Wine Ribbon Header + Close Button
            BuildRightCardRibbon(sCard.transform, "SETTINGS", monoFont, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.5f);
                settingsCardObj.SetActive(false);
                RefreshNavHighlights();
            });

            GameObject col = new GameObject("SettingsCol");
            col.transform.SetParent(sCard.transform, false);
            col.AddComponent<RectTransform>();
            LayoutElement sColLe = col.AddComponent<LayoutElement>();
            sColLe.flexibleHeight = 1f; sColLe.preferredHeight = 470f;
            VerticalLayoutGroup lay = col.AddComponent<VerticalLayoutGroup>();
            lay.padding = new RectOffset(26, 26, 18, 16); lay.spacing = 12f;
            lay.childControlWidth = true; lay.childForceExpandWidth = true;
            lay.childControlHeight = false; lay.childForceExpandHeight = false;

            // 1. Three volume sliders (saved, shared with the in-game Esc menu)
            BuildVolumeRow(col.transform, rounded, bodyFont, "Master", () => GameSettings.Master, GameSettings.SetMaster);
            BuildVolumeRow(col.transform, rounded, bodyFont, "Music", () => GameSettings.Music, GameSettings.SetMusic);
            BuildVolumeRow(col.transform, rounded, bodyFont, "Effects", () => GameSettings.Sfx, GameSettings.SetSfx);

            // 2. Sound on/off pill row
            GameObject muteRow = new GameObject("MuteRow");
            muteRow.transform.SetParent(col.transform, false);
            muteRow.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 36f);
            LayoutElement mrLe = muteRow.AddComponent<LayoutElement>(); mrLe.minHeight = 36f; mrLe.preferredHeight = 36f;
            Image mrBg = muteRow.AddComponent<Image>();
            if (rounded != null) { mrBg.sprite = rounded; mrBg.type = Image.Type.Sliced; }
            mrBg.color = PaperBase;
            Outline mrOl = muteRow.AddComponent<Outline>(); mrOl.effectColor = new Color(0.76f, 0.68f, 0.58f, 0.85f); mrOl.effectDistance = new Vector2(1f, -1f);
            Button muteRowBtn = muteRow.AddComponent<Button>(); muteRowBtn.targetGraphic = mrBg;
            HorizontalLayoutGroup mrH = muteRow.AddComponent<HorizontalLayoutGroup>();
            mrH.padding = new RectOffset(14, 12, 5, 5); mrH.spacing = 10f;
            mrH.childAlignment = TextAnchor.MiddleLeft;
            mrH.childControlWidth = true; mrH.childForceExpandWidth = false;
            mrH.childControlHeight = true; mrH.childForceExpandHeight = true;

            Text muteTitle = CreateLabel(muteRow.transform, "MuteTitle", "Sound", bodyFont, 14, InkPrimary, FontStyle.Bold, 26f);
            muteTitle.GetComponent<LayoutElement>().flexibleWidth = 1f;

            GameObject pill = new GameObject("MutePill");
            pill.transform.SetParent(muteRow.transform, false);
            pill.AddComponent<RectTransform>().sizeDelta = new Vector2(96f, 24f);
            LayoutElement pLe = pill.AddComponent<LayoutElement>(); pLe.minWidth = 96f; pLe.preferredWidth = 96f;
            mutePillBg = pill.AddComponent<Image>();
            if (rounded != null) { mutePillBg.sprite = rounded; mutePillBg.type = Image.Type.Sliced; }
            mutePillLabel = CreateLabel(pill.transform, "PillTxt", "ON", monoFont, 12, PaperCream, FontStyle.Bold, 22f);
            mutePillLabel.alignment = TextAnchor.MiddleCenter;
            SetFill(mutePillLabel.GetComponent<RectTransform>(), 4, 0);
            muteRowBtn.onClick.AddListener(() =>
            {
                GameSettings.SetMuted(!GameSettings.Muted);
                SoundManager.Instance?.Play("ui_click", 0.5f);
                RefreshSettingsWidgets();
            });

            // 3. Graphics
            CreateLabel(col.transform, "QualLbl", "Graphics", bodyFont, 13, InkMuted, FontStyle.Bold, 18f);
            GameObject qRow = SegRow(col.transform, "QualitySegRow");
            string[] qNames = { "LOW", "MEDIUM", "HIGH" };
            for (int i = 0; i < 3; i++)
            {
                int tier = i;
                CreateSegmentButton(qRow.transform, "QSeg_" + i, qNames[i], bodyFont, rounded, () =>
                {
                    SoundManager.Instance?.Play("ui_click", 0.55f);
                    GameSettings.SetGraphics(tier);
                    RefreshSettingsWidgets();
                }, out qualitySegBgs[i], out qualitySegLabels[i]);
            }

            // 4. Display
            CreateLabel(col.transform, "DispLbl", "Display", bodyFont, 13, InkMuted, FontStyle.Bold, 18f);
            GameObject dRow = SegRow(col.transform, "DisplaySegRow");
            string[] dNames = { "WINDOWED", "FULLSCREEN" };
            for (int i = 0; i < 2; i++)
            {
                bool wantFs = (i == 1);
                CreateSegmentButton(dRow.transform, "DSeg_" + i, dNames[i], bodyFont, rounded, () =>
                {
                    SoundManager.Instance?.Play("ui_click", 0.55f);
                    GameSettings.SetFullscreen(wantFs);
                    displayWantFs = wantFs;
                    RefreshSettingsWidgets();
                }, out displaySegBgs[i], out displaySegLabels[i]);
            }

            // 5. Text size
            CreateLabel(col.transform, "TextLbl", "Text size", bodyFont, 13, InkMuted, FontStyle.Bold, 18f);
            GameObject tRow = SegRow(col.transform, "TextSegRow");
            string[] tNames = { "NORMAL", "LARGE" };
            for (int i = 0; i < 2; i++)
            {
                bool large = (i == 1);
                CreateSegmentButton(tRow.transform, "TSeg_" + i, tNames[i], bodyFont, rounded, () =>
                {
                    SoundManager.Instance?.Play("ui_click", 0.55f);
                    GameSettings.SetLargeText(large);
                    RefreshSettingsWidgets();
                }, out textSegBgs[i], out textSegLabels[i]);
            }

            displayWantFs = GameSettings.IsFullscreen;
            RefreshSettingsWidgets();

            settingsCardObj = sCard;
            settingsCardObj.SetActive(false);
        }

        private bool displayWantFs = true;
        private readonly Image[] textSegBgs = new Image[2];
        private readonly Text[] textSegLabels = new Text[2];
        private readonly System.Collections.Generic.List<System.Action> volumeRefreshers = new System.Collections.Generic.List<System.Action>();

        private GameObject SegRow(Transform parent, string name)
        {
            GameObject row = new GameObject(name);
            row.transform.SetParent(parent, false);
            row.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 32f);
            LayoutElement le = row.AddComponent<LayoutElement>(); le.minHeight = 32f; le.preferredHeight = 32f;
            HorizontalLayoutGroup h = row.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 8f; h.childControlWidth = true; h.childForceExpandWidth = true; h.childControlHeight = true; h.childForceExpandHeight = true;
            return row;
        }

        /// <summary>Keeps every settings widget in sync with GameSettings (also after changes made in the Esc menu).</summary>
        public void RefreshSettingsWidgets()
        {
            foreach (var r in volumeRefreshers) r();
            bool muted = GameSettings.Muted;
            if (mutePillBg != null) mutePillBg.color = muted ? AccentWineBtn : AccentSage;
            if (mutePillLabel != null) mutePillLabel.text = muted ? "OFF" : "ON";
            for (int i = 0; i < 3; i++)
            {
                bool on = i == GameSettings.GraphicsTier;
                if (qualitySegBgs[i] != null) qualitySegBgs[i].color = on ? AccentBurgundy : PaperBase;
                if (qualitySegLabels[i] != null) qualitySegLabels[i].color = on ? PaperCream : InkPrimary;
            }
            for (int i = 0; i < 2; i++)
            {
                bool on = (i == 1) == displayWantFs;
                if (displaySegBgs[i] != null) displaySegBgs[i].color = on ? AccentBurgundy : PaperBase;
                if (displaySegLabels[i] != null) displaySegLabels[i].color = on ? PaperCream : InkPrimary;
                bool tOn = (i == 1) == GameSettings.LargeText;
                if (textSegBgs[i] != null) textSegBgs[i].color = tOn ? AccentBurgundy : PaperBase;
                if (textSegLabels[i] != null) textSegLabels[i].color = tOn ? PaperCream : InkPrimary;
            }
        }

        private void BuildVolumeRow(Transform parent, Sprite rounded, Font bodyFont, string label, System.Func<float> get, System.Action<float> set)
        {
            GameObject row = new GameObject(label + "Row");
            row.transform.SetParent(parent, false);
            row.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 24f);
            LayoutElement rle = row.AddComponent<LayoutElement>(); rle.minHeight = 24f; rle.preferredHeight = 24f; rle.flexibleHeight = 0f;
            HorizontalLayoutGroup h = row.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 12f; h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = true; h.childForceExpandWidth = false; h.childControlHeight = true; h.childForceExpandHeight = true;

            Text name = CreateLabel(row.transform, "Lbl", label, bodyFont, 14, InkPrimary, FontStyle.Bold, 24f);
            LayoutElement nle = name.GetComponent<LayoutElement>(); nle.minWidth = 78f; nle.preferredWidth = 78f;

            GameObject sGo = new GameObject("Slider");
            sGo.transform.SetParent(row.transform, false);
            sGo.AddComponent<RectTransform>();
            LayoutElement le = sGo.AddComponent<LayoutElement>(); le.flexibleWidth = 1f; le.minHeight = 20f; le.preferredHeight = 20f;

            GameObject bg = new GameObject("Bg"); bg.transform.SetParent(sGo.transform, false);
            RectTransform bgRt = bg.AddComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.5f); bgRt.anchorMax = new Vector2(1f, 0.5f); bgRt.sizeDelta = new Vector2(0f, 6f); bgRt.anchoredPosition = Vector2.zero;
            Image bgImg = bg.AddComponent<Image>();
            bgImg.color = PaperCard;

            GameObject fillArea = new GameObject("FillArea"); fillArea.transform.SetParent(sGo.transform, false);
            RectTransform faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.5f); faRt.anchorMax = new Vector2(1f, 0.5f); faRt.sizeDelta = new Vector2(0f, 6f); faRt.anchoredPosition = Vector2.zero;
            GameObject fill = new GameObject("Fill"); fill.transform.SetParent(fillArea.transform, false);
            RectTransform fillRt = fill.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero; fillRt.anchorMax = Vector2.one; fillRt.offsetMin = Vector2.zero; fillRt.offsetMax = Vector2.zero;
            Image fImg = fill.AddComponent<Image>();
            fImg.color = AccentBurgundy;

            GameObject handleArea = new GameObject("HandleArea"); handleArea.transform.SetParent(sGo.transform, false);
            RectTransform haRt = handleArea.AddComponent<RectTransform>();
            haRt.anchorMin = new Vector2(0f, 0.5f); haRt.anchorMax = new Vector2(1f, 0.5f); haRt.sizeDelta = new Vector2(-14f, 14f); haRt.anchoredPosition = Vector2.zero;
            GameObject handle = new GameObject("Handle"); handle.transform.SetParent(handleArea.transform, false);
            RectTransform hRt = handle.AddComponent<RectTransform>(); hRt.anchorMin = new Vector2(0f, 0f); hRt.anchorMax = new Vector2(0f, 1f); hRt.sizeDelta = new Vector2(14f, 0f);
            Image hImg = handle.AddComponent<Image>();
            hImg.color = AccentBurgundy;
            Outline hOl = handle.AddComponent<Outline>(); hOl.effectColor = PaperCream; hOl.effectDistance = new Vector2(1.5f, -1.5f);

            Text val = CreateLabel(row.transform, "Val", "", bodyFont, 13, AccentBurgundy, FontStyle.Bold, 24f);
            LayoutElement vle = val.GetComponent<LayoutElement>(); vle.minWidth = 44f; vle.preferredWidth = 44f;
            val.alignment = TextAnchor.MiddleRight;

            Slider sl = sGo.AddComponent<Slider>();
            sl.fillRect = fill.GetComponent<RectTransform>();
            sl.handleRect = hRt;
            sl.targetGraphic = hImg;
            sl.minValue = 0f; sl.maxValue = 1f;
            sl.SetValueWithoutNotify(get());
            val.text = Mathf.RoundToInt(get() * 100f) + "%";
            sl.onValueChanged.AddListener(v => { set(v); val.text = Mathf.RoundToInt(v * 100f) + "%"; });
            volumeRefreshers.Add(() => { sl.SetValueWithoutNotify(get()); val.text = Mathf.RoundToInt(get() * 100f) + "%"; });
        }

        private void BuildVisualControlsCard(Transform parent, Font headingFont, Font bodyFont, Font monoFont, Sprite rounded, Sprite rowSprite, Sprite keySprite)
        {
            GameObject cCard = new GameObject("ControlsDossierCard");
            cCard.transform.SetParent(parent, false);
            Image cBg = cCard.AddComponent<Image>();
            if (rowSprite != null) { cBg.sprite = rowSprite; cBg.type = Image.Type.Sliced; }
            cBg.color = PaperCream;
            Outline ol = cCard.AddComponent<Outline>(); ol.effectColor = PaperBorder; ol.effectDistance = new Vector2(1.6f, -1.6f);
            Shadow sh = cCard.AddComponent<Shadow>(); sh.effectColor = new Color(0f, 0f, 0f, 0.32f); sh.effectDistance = new Vector2(4f, -6f);
            RectTransform rt = cCard.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.43f, 0.21f); rt.anchorMax = new Vector2(0.93f, 0.79f);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

            VerticalLayoutGroup outerV = cCard.AddComponent<VerticalLayoutGroup>();
            outerV.padding = new RectOffset(0, 0, 0, 0); outerV.spacing = 0f;
            outerV.childControlWidth = true; outerV.childForceExpandWidth = true;
            outerV.childControlHeight = true; outerV.childForceExpandHeight = false;

            BuildRightCardRibbon(cCard.transform, "CONTROLS  ·  OFFICE KEYBINDINGS", monoFont, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.5f);
                controlsCardObj.SetActive(false);
                RefreshNavHighlights();
            });

            GameObject col = new GameObject("ControlsCol");
            col.transform.SetParent(cCard.transform, false);
            col.AddComponent<RectTransform>();
            LayoutElement cColLe = col.AddComponent<LayoutElement>();
            cColLe.flexibleHeight = 1f; cColLe.preferredHeight = 360f;
            VerticalLayoutGroup lay = col.AddComponent<VerticalLayoutGroup>();
            lay.padding = new RectOffset(22, 22, 14, 14); lay.spacing = 8f;
            lay.childControlWidth = true; lay.childForceExpandWidth = true;
            lay.childControlHeight = false; lay.childForceExpandHeight = false;

            // Category 1: Office Interaction
            CreateLabel(col.transform, "Cat1", "OFFICE INTERACTION", monoFont, 11, AccentWineBtn, FontStyle.Bold, 16f);
            AddKeycapRow(col.transform, "Free Look", "Gentle look-around inside Room 504", new[] { "MOUSE" }, bodyFont, monoFont, rowSprite, keySprite);
            AddKeycapRow(col.transform, "Interact", "Phone, 3D Monitor, Books, Drawers & Board", new[] { "LMB" }, bodyFont, monoFont, rowSprite, keySprite);

            // Category 2: Navigation & Menu
            CreateLabel(col.transform, "Cat2", "NAVIGATION & MENU", monoFont, 11, AccentWineBtn, FontStyle.Bold, 18f);
            AddKeycapRow(col.transform, "Turn Chair Left / Right", "Rotate smoothly between office stations", new[] { "Q", "E", "/", "◄", "►" }, bodyFont, monoFont, rowSprite, keySprite);
            AddKeycapRow(col.transform, "Desk & Pause Menu", "Step back to Desk or open Options", new[] { "ESC" }, bodyFont, monoFont, rowSprite, keySprite);

            controlsCardObj = cCard;
            controlsCardObj.SetActive(false);
        }

        private void BuildTodayCard(Transform parent, Font bodyFont, Font monoFont, Sprite rounded)
        {
            GameObject card = new GameObject("TodayDossierCard");
            card.transform.SetParent(parent, false);
            Image bg = card.AddComponent<Image>();
            if (rounded != null) { bg.sprite = rounded; bg.type = Image.Type.Sliced; }
            bg.color = PaperCream;
            Outline ol = card.AddComponent<Outline>(); ol.effectColor = PaperBorder; ol.effectDistance = new Vector2(1.8f, -1.8f);
            Shadow sh = card.AddComponent<Shadow>(); sh.effectColor = new Color(0f, 0f, 0f, 0.34f); sh.effectDistance = new Vector2(4f, -6f);
            RectTransform rt = card.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.43f, 0.21f); rt.anchorMax = new Vector2(0.92f, 0.81f);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            VerticalLayoutGroup v = card.AddComponent<VerticalLayoutGroup>();
            v.childControlWidth = true; v.childForceExpandWidth = true; v.childControlHeight = true; v.childForceExpandHeight = false;

            BuildRightCardRibbon(card.transform, "TODAY", monoFont, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.5f);
                ResumeGame();
            });

            GameObject body = new GameObject("TodayBody");
            body.transform.SetParent(card.transform, false);
            body.AddComponent<RectTransform>();
            LayoutElement le = body.AddComponent<LayoutElement>(); le.flexibleHeight = 1f;
            todayBodyText = CreateLabel(body.transform, "TodayText", "", bodyFont, 15, InkPrimary, FontStyle.Normal, 300f);
            todayBodyText.supportRichText = true;
            todayBodyText.alignment = TextAnchor.UpperLeft;
            todayBodyText.lineSpacing = 1.25f;
            todayBodyText.resizeTextForBestFit = true;
            todayBodyText.resizeTextMinSize = 10;
            todayBodyText.resizeTextMaxSize = 15;
            todayBodyText.verticalOverflow = VerticalWrapMode.Truncate;
            SetFill(todayBodyText.GetComponent<RectTransform>(), 26, 18);

            todayCardObj = card;
            todayCardObj.SetActive(false);
        }

        private void BuildRightCardRibbon(Transform parent, string title, Font monoFont, UnityEngine.Events.UnityAction onClose)
        {
            GameObject rib = new GameObject("CardRibbon");
            rib.transform.SetParent(parent, false);
            rib.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 42f);
            LayoutElement rLe = rib.AddComponent<LayoutElement>();
            rLe.minHeight = 42f; rLe.preferredHeight = 42f; rLe.flexibleHeight = 0f;
            rib.AddComponent<Image>().color = AccentBurgundy;
            HorizontalLayoutGroup rh = rib.AddComponent<HorizontalLayoutGroup>();
            rh.padding = new RectOffset(20, 12, 0, 0); rh.spacing = 8f;
            rh.childAlignment = TextAnchor.MiddleLeft;
            rh.childControlWidth = true; rh.childForceExpandWidth = false;
            rh.childControlHeight = false; rh.childForceExpandHeight = false;

            Text rTxt = CreateLabel(rib.transform, "RibTitle", title, monoFont, 13, PaperCream, FontStyle.Bold, 30f);
            rTxt.GetComponent<LayoutElement>().flexibleWidth = 1f;

            GameObject closeGo = new GameObject("CloseBtn");
            closeGo.transform.SetParent(rib.transform, false);
            closeGo.AddComponent<RectTransform>().sizeDelta = new Vector2(28f, 28f);
            LayoutElement cLe = closeGo.AddComponent<LayoutElement>();
            cLe.minWidth = 28f; cLe.preferredWidth = 28f; cLe.flexibleWidth = 0f;
            cLe.minHeight = 28f; cLe.preferredHeight = 28f; cLe.flexibleHeight = 0f;
            Image cImg = closeGo.AddComponent<Image>(); cImg.color = new Color(1f, 1f, 1f, 0.12f);
            Button cBtn = closeGo.AddComponent<Button>(); cBtn.targetGraphic = cImg; cBtn.onClick.AddListener(onClose);
            Text cTxt = CreateLabel(closeGo.transform, "X", "✕", monoFont, 14, new Color(0.95f, 0.80f, 0.48f, 1f), FontStyle.Bold, 26f);
            cTxt.alignment = TextAnchor.MiddleCenter;
            SetFill(cTxt.GetComponent<RectTransform>(), 0, 0);

            GameObject rule = new GameObject("GoldRule");
            rule.transform.SetParent(parent, false);
            rule.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 2.5f);
            LayoutElement gLe = rule.AddComponent<LayoutElement>();
            gLe.minHeight = 2.5f; gLe.preferredHeight = 2.5f; gLe.flexibleHeight = 0f;
            rule.AddComponent<Image>().color = GoldTrim;
        }

        private static Button CreateSegmentButton(Transform parent, string name, string label, Font font, Sprite rounded, UnityEngine.Events.UnityAction onClick, out Image bgImg, out Text txt)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 34f);
            bgImg = go.AddComponent<Image>();
            if (rounded != null) { bgImg.sprite = rounded; bgImg.type = Image.Type.Sliced; }
            bgImg.color = PaperBase;
            Outline ol = go.AddComponent<Outline>(); ol.effectColor = new Color(0.76f, 0.68f, 0.58f, 0.90f); ol.effectDistance = new Vector2(1f, -1f);
            Button btn = go.AddComponent<Button>(); btn.targetGraphic = bgImg; btn.onClick.AddListener(onClick);
            txt = CreateLabel(go.transform, "Lbl", label, font, 12, InkPrimary, FontStyle.Bold, 30f);
            txt.alignment = TextAnchor.MiddleCenter;
            SetFill(txt.GetComponent<RectTransform>(), 6, 2);
            return btn;
        }

        private void AddKeycapRow(Transform parent, string title, string subtitle, string[] keys, Font bodyFont, Font monoFont, Sprite rowSprite, Sprite keySprite)
        {
            GameObject row = new GameObject("KeyRow_" + title);
            row.transform.SetParent(parent, false);
            row.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 54f);
            LayoutElement rle = row.AddComponent<LayoutElement>();
            rle.minHeight = 54f; rle.preferredHeight = 54f; rle.flexibleHeight = 0f;
            Image rowBg = row.AddComponent<Image>();
            if (rowSprite != null) { rowBg.sprite = rowSprite; rowBg.type = Image.Type.Sliced; }
            rowBg.color = new Color(0.935f, 0.900f, 0.835f, 1f);
            Outline rowOl = row.AddComponent<Outline>(); rowOl.effectColor = new Color(0.76f, 0.69f, 0.58f, 0.95f); rowOl.effectDistance = new Vector2(1.2f, -1.2f);

            HorizontalLayoutGroup hl = row.AddComponent<HorizontalLayoutGroup>();
            hl.padding = new RectOffset(14, 14, 7, 7); hl.spacing = 6f;
            hl.childAlignment = TextAnchor.MiddleLeft;
            hl.childControlWidth = true; hl.childForceExpandWidth = false;
            hl.childControlHeight = false; hl.childForceExpandHeight = false;

            // Left: Title + Subtitle Stack
            GameObject txtCol = new GameObject("TextCol");
            txtCol.transform.SetParent(row.transform, false);
            txtCol.AddComponent<RectTransform>().sizeDelta = new Vector2(200f, 40f);
            LayoutElement tcLe = txtCol.AddComponent<LayoutElement>();
            tcLe.flexibleWidth = 1f; tcLe.minHeight = 40f; tcLe.preferredHeight = 40f;
            VerticalLayoutGroup tv = txtCol.AddComponent<VerticalLayoutGroup>();
            tv.spacing = 1f; tv.childControlWidth = true; tv.childForceExpandWidth = true;
            tv.childControlHeight = true; tv.childForceExpandHeight = false;

            CreateLabel(txtCol.transform, "Title", title, bodyFont, 14, InkPrimary, FontStyle.Bold, 20f);
            CreateLabel(txtCol.transform, "Sub", subtitle, bodyFont, 12, new Color(0.32f, 0.26f, 0.27f, 1f), FontStyle.Normal, 17f);

            // Right: Crisp Square-Cornered 3D Tactile Keyboard Keycaps
            foreach (string k in keys)
            {
                if (k == "/")
                {
                    Text slash = CreateLabel(row.transform, "Slash", "/", monoFont, 12, PaperBorder, FontStyle.Bold, 28f);
                    LayoutElement sLe = slash.GetComponent<LayoutElement>();
                    sLe.minWidth = 12f; sLe.preferredWidth = 12f; sLe.flexibleWidth = 0f;
                    slash.alignment = TextAnchor.MiddleCenter;
                    continue;
                }

                GameObject cap = new GameObject("Key_" + k);
                cap.transform.SetParent(row.transform, false);
                float w = Mathf.Max(28f, k.Length * 9f + 16f);
                cap.AddComponent<RectTransform>().sizeDelta = new Vector2(w, 28f);
                LayoutElement kle = cap.AddComponent<LayoutElement>();
                kle.minWidth = w; kle.preferredWidth = w; kle.flexibleWidth = 0f;
                kle.minHeight = 28f; kle.preferredHeight = 28f; kle.flexibleHeight = 0f;

                Image capImg = cap.AddComponent<Image>();
                if (keySprite != null) { capImg.sprite = keySprite; capImg.type = Image.Type.Sliced; }
                capImg.color = PaperCream;
                Outline kol = cap.AddComponent<Outline>(); kol.effectColor = AccentBurgundy; kol.effectDistance = new Vector2(1.4f, -1.4f);
                Shadow ksh = cap.AddComponent<Shadow>(); ksh.effectColor = new Color(0.56f, 0.49f, 0.39f, 0.95f); ksh.effectDistance = new Vector2(0f, -2.5f);

                GameObject kt = new GameObject("KT"); kt.transform.SetParent(cap.transform, false);
                SetFill(kt.AddComponent<RectTransform>(), 2, 1);
                Text t = kt.AddComponent<Text>();
                t.font = monoFont; t.text = k; t.fontSize = 12; t.fontStyle = FontStyle.Bold;
                t.color = AccentBurgundy; t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false;
            }
        }

        private static Sprite CreateSmallRadiusSprite(int radius)
        {
            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int dx = x < radius ? radius - x : (x >= size - radius ? x - (size - 1 - radius) : 0);
                    int dy = y < radius ? radius - y : (y >= size - radius ? y - (size - 1 - radius) : 0);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius + 0.5f - dist);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            int b = radius + 2;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        private static void SetFill(RectTransform rt, float px, float py)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(px, py); rt.offsetMax = new Vector2(-px, -py);
        }

        private static Text CreateLabel(Transform parent, string name, string text, Font font, int size, Color col, FontStyle style, float height)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, height);
            LayoutElement le = go.AddComponent<LayoutElement>();
            le.minHeight = height; le.preferredHeight = height;
            Text t = go.AddComponent<Text>();
            t.font = font; t.text = text; t.fontSize = size; t.color = col; t.fontStyle = style;
            t.alignment = TextAnchor.MiddleLeft; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        private static Button CreateMenuButton(Transform parent, string name, string label, Font font, Sprite rounded, Color bg, Color txtCol, float height, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, height);
            LayoutElement le = go.AddComponent<LayoutElement>();
            le.minHeight = height; le.preferredHeight = height;
            Image img = go.AddComponent<Image>();
            if (rounded != null) { img.sprite = rounded; img.type = Image.Type.Sliced; }
            img.color = bg;
            Outline ol = go.AddComponent<Outline>(); ol.effectColor = PaperBorder; ol.effectDistance = new Vector2(1.2f, -1.2f);
            Button btn = go.AddComponent<Button>(); btn.targetGraphic = img; btn.onClick.AddListener(onClick);

            GameObject tGo = new GameObject("Label");
            tGo.transform.SetParent(go.transform, false);
            SetFill(tGo.AddComponent<RectTransform>(), 16, 4);
            Text t = tGo.AddComponent<Text>();
            t.font = font; t.text = label; t.fontSize = 14; t.fontStyle = FontStyle.Bold;
            t.color = txtCol; t.alignment = TextAnchor.MiddleLeft; t.raycastTarget = false;
            return btn;
        }
    }
}
