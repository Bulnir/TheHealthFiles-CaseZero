using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HealthFiles
{
    /// <summary>
    /// Core & Office Unified Detective HUD for The Health Files: Case Zero:
    /// - Aged Parchment Editorial Dossier UI with Georgia/Segoe UI/Consolas typography & crisp 9-slice rounded corners
    /// - Investigator Badge Setup (3-question DHLI onboarding) + Color-Coded DHLI Skill Bars + Investigator Rank
    /// - 2-Column Case Dossier Pause & Options Menu (Esc / Menu) with Volume, Mute, Display & Controls
    /// - Effortless Left / Right Screen Turn Arrows (◄ / ►) + 'Back to Desk' pill
    /// - Live 3D WorldSpace Monitor OS (zooms directly onto the 3D monitor glass)
    /// - Interactive Two-Page Open Book Reader + Sticky Notes, Printer Paper-Jam Mini-Game & Physical Clipboard
    /// - Click-to-Skip Phone Typewriter + Character Voice Blips + Case 01 Complete Summary Modal
    /// </summary>
    public class CaseZeroHUD : MonoBehaviour
    {
        public static CaseZeroHUD Instance { get; private set; }

        private Font uiFont;
        private Font headingFont;
        private Font monoFont;
        private Font handwritingFont;
        private Sprite roundedSprite;
        private Sprite pillSprite;
        private readonly Dictionary<string, Texture2D> portraits = new Dictionary<string, Texture2D>();

        // Rich Aged Parchment Dossier Palette (warmer, lower-glare, tactile game feel)
        private static readonly Color PaperBase      = new Color(0.875f, 0.835f, 0.765f, 0.99f);
        private static readonly Color PaperCard      = new Color(0.824f, 0.773f, 0.686f, 1f);
        private static readonly Color PaperBtn       = new Color(0.765f, 0.706f, 0.612f, 1f);
        private static readonly Color PaperBorder    = new Color(0.56f, 0.49f, 0.39f, 0.95f);
        private static readonly Color InkPrimary     = new Color(0.11f, 0.12f, 0.14f, 1f);
        private static readonly Color InkMuted       = new Color(0.30f, 0.29f, 0.27f, 1f);
        private static readonly Color AccentBurgundy = new Color(0.49f, 0.15f, 0.16f, 1f);
        private static readonly Color AccentSage     = new Color(0.122f, 0.431f, 0.400f, 1f); // Rich Emerald-Teal (#1F6E66)
        private static readonly Color AccentOchre    = new Color(0.58f, 0.39f, 0.12f, 1f);
        private static readonly Color PaperWhite     = new Color(0.95f, 0.92f, 0.86f, 1f);

        // Minimal HUD
        private GameObject hudCanvasObj;
        public GameObject HudCanvasObject => hudCanvasObj;
        private GameObject objectivePillObj;
        private GameObject rumorMeterPillObj;
        private Image rumorMeterFillImg;
        private Text rumorMeterValueText;
        private Outline rumorMeterBorder;
        private GameObject activeBuffsPillObj;
        private Text activeBuffsText;
        private GameObject topRightBarObj;
        private Text objectiveText;
        private Text evidenceCountBtnText;
        private Text muteBtnText;
        private GameObject toastBanner;
        private Text toastText;
        private Coroutine toastRoutine;
        private GameObject hoverPill;
        private Text hoverLabelText;

        // Effortless Chair-Turn Arrows + Back to Desk
        private GameObject leftTurnBtnObj;
        private GameObject rightTurnBtnObj;
        private GameObject backToDeskBtnObj;

        // Collapsible drawers
        private GameObject inventoryDrawer;
        private Transform inventoryListParent;
        private Text evidenceDetailText;
        private GameObject dhliDrawer;
        private Text dhliSubtitleText;
        private Image relBarFill;
        private Text relBarLabel;
        private Image privBarFill;
        private Text privBarLabel;
        private Image navBarFill;
        private Text navBarLabel;
        private Text dhliDetailText;

        // Modals
        private GameObject modalBackdrop;
        private GameObject onboardingBackdropObj;
        private GameObject welcomePanel;
        private GameObject onboardingPanel;
        private readonly int[] onboardingAnswers = { 0, 0, 0 }; // 0=Unselected, 1=Low, 2=Medium, 3=High
        private int onboardingStep; // 0..2 = questions, 3 = badge summary
        private Text onboardingStepBadgeText;
        private readonly Image[] onboardingProgressSegments = new Image[4];
        private GameObject onboardingQuestionView;
        private GameObject onboardingBadgeView;
        private Text onboardingDomainTagText;
        private Text onboardingQuestionText;
        private readonly Image[] onboardingChoiceImages = new Image[3];
        private readonly Text[] onboardingChoiceTexts = new Text[3];
        private Text onboardingBadgeModeText;
        private Text onboardingBadgeDescText;
        private Outline onboardingBadgeOutline;
        private readonly Image[] onboardingBadgeBarFills = new Image[3];
        private readonly Text[] onboardingBadgeBarLabels = new Text[3];
        private Button onboardingSaveBtn;
        private Text onboardingSaveBtnText;
        private Image onboardingSaveBtnBg;
        private Text onboardingBackBtnText;
        private bool returnToPauseAfterOnboarding;

        private static readonly string[] onboardingDomains =
        {
            "01  ·  SOURCE RELIABILITY",
            "02  ·  APP PRIVACY",
            "03  ·  PORTAL NAVIGATION"
        };

        private static readonly string[] onboardingPrompts =
        {
            "A viral post claims a new supplement cures fatigue overnight. What's your first instinct?",
            "A free symptom-diary app asks for Contacts, GPS Location & Microphone access. You...",
            "You need official clinical guidance on an unfamiliar hospital portal. Usually it feels..."
        };

        private static readonly string[,] onboardingChoiceTitles =
        {
            { "Take it at face value", "Skim & double-check later", "Verify source & evidence first" },
            { "Tap \"Allow All\" quickly", "Check a few permissions", "Allow only what's essential" },
            { "Confusing & overwhelming", "Manageable with a bit of time", "Clear & straightforward" }
        };

        private static readonly string[,] onboardingChoiceDescs =
        {
            {
                "If thousands shared it, there's probably some truth to it.",
                "I stay skeptical, but don't always trace the original study.",
                "Check author credentials, dates, and traceable medical sources."
            },
            {
                "Just get into the app — permission details can wait.",
                "I block obvious ones, though background access might slip by.",
                "Deny Contacts, GPS & Mic unless a feature truly requires them."
            },
            {
                "Too many menus and look-alike links — easy to lose track.",
                "I find what I need after clicking around for a minute.",
                "I spot verified domains and official guidance right away."
            }
        };

        private GameObject phonePanel;
        private RectTransform phoneModalRect;
        private RectTransform phoneRowRect;
        private RectTransform phoneBodyBoxRect;
        private RawImage phonePortraitImage;
        private GameObject phonePortraitFrame;
        private Text phoneSpeakerText;
        private Text phoneBodyText;
        private Text phoneSkipHintText;
        private Text phoneFeedbackText;
        private Transform objectionButtonContainer;
        private Coroutine typewriterRoutine;
        private string currentFullDialogue = "";
        private bool isTypingDialogue;

        // Timed 3-Round Alex Interrogation
        private GameObject phonePatienceBarObj;
        private Image phonePatienceFill;
        private Text phonePatienceLabel;
        private bool interrogationActive;
        private int interrogationRound; // 1, 2, 3
        private float interrogationTimer;
        private const float InterrogationRoundSeconds = 30f;

        private GameObject caseCompletePanel;
        private Text caseCompleteSummaryText;
        private RawImage caseCompletePortrait;

        // Pause & Options Menu
        private GameObject pausePanel;
        private GameObject pauseMainView;
        private GameObject pauseOptionsView;
        private Text pauseRankText;
        private Text pauseProgressLabel;
        private Image pauseProgressFill;
        private Text pauseNextObjectiveText;
        private Text pauseCluesAndDhliText;
        private Text optionsVolumeText;
        private Text optionsMuteBtnText;
        private Text optionsFullscreenBtnText;
        private Slider optionsVolumeSlider;

        private GameObject docModalPanel;
        private Text docModalTitle;
        private Text docModalBody;
        private ScrollRect docModalScrollRect;

        // Interactive Two-Page Open Book Reader + Sticky Notes
        private GameObject bookModalPanel;
        private Image bookCoverBorder;
        private Text bookTitleBanner;
        private Text bookLeftPageText;
        private Text bookRightPageText;
        private Text bookLeftPageNumText;
        private Text bookRightPageNumText;
        private Text bookPageCounterText;
        private Button bookPrevBtn;
        private Button bookNextBtn;
        private Text bookCloseBtnText;
        private Action onBookClosedCallback;
        private GameObject stickyNoteObj;
        private Text stickyNoteText;
        private BookSpread[] activeBookSpreads;
        private int activeSpreadIndex;

        // Printer Paper-Jam Mini-Game + Crumpled A4 Photocopy
        private GameObject printerJamModal;
        private GameObject printerJamPhaseObj;
        private GameObject printerPhotocopyPhaseObj;
        private RectTransform jammedPaperRect;
        private Text printerJamStatusText;
        private Text printerPullBtnText;
        private Text detectiveCommentText;
        private RawImage photocopyRawImage;
        private Texture2D photocopyTexture;
        private int printerPullCount;

        // Styled Physical Clipboard-in-Hand & Alex's Handwritten Letter Modals
        private GameObject clipboardModalPanel;
        private GameObject deskClipboard3D;
        private GameObject alexLetterModalPanel;
        private RawImage letterEnvelopeBackImg;
        private Image letterEnvelopePocketImg;
        private Image letterKeepBtnImg;
        private Texture2D kraftEnvelopeTex;
        private Texture2D tintedEnvelopeTex;
        private Color lastTintedEnvelopeColor;
        private Action onLetterKeepCallback;
        private readonly HashSet<string> bonusBooksRead = new HashSet<string>();

        // OBJECTION! Splash (unified across Days 1-4 on top-most overlay canvas)
        private GameObject objectionSplashPanel;
        private RectTransform objectionSplashRect;
        private CanvasGroup objectionSplashGroup;
        private Text objectionSplashText;
        private Coroutine objectionSplashRoutine;

        private struct BookSpread
        {
            public string leftPage;
            public string rightPage;
            public string stickyNote;
        }

        private void Awake()
        {
            Instance = this;
            ClearGuides(); // static: a scene reload must not keep yesterday's guides
            Font fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            uiFont = LoadBestFont(new[] { "Segoe UI", "Calibri", "Helvetica Neue", "Arial" }, 14, fallback);
            headingFont = LoadBestFont(new[] { "Georgia", "Palatino Linotype", "Cambria", "Times New Roman" }, 22, uiFont);
            monoFont = LoadBestFont(new[] { "Consolas", "Courier New", "Menlo" }, 13, uiFont);
            handwritingFont = LoadBestFont(new[] { "Ink Free", "Segoe Script", "Bradley Hand ITC", "Gabriola", "Georgia" }, 18, headingFont);

            roundedSprite = CreateRoundedSprite(128, 28);
            pillSprite = CreateRoundedSprite(64, 12);

            foreach (string key in new[] { "alex", "sofia", "daniel", "supervisor" })
            {
                Texture2D tex = Resources.Load<Texture2D>("Portraits/" + key);
                if (tex != null) portraits[key] = tex;
            }
            photocopyTexture = Resources.Load<Texture2D>("Textures/printer_photocopy_jam");
            BuildCanvasUI();
        }

        private static Font LoadBestFont(string[] candidates, int size, Font fallback)
        {
            try
            {
                Font f = Font.CreateDynamicFontFromOSFont(candidates, size);
                if (f != null) return f;
            }
            catch
            {
                // Fall back safely on platforms without these OS fonts
            }
            return fallback;
        }

        private void Start()
        {
            if (MissionManager.Instance != null)
            {
                MissionManager.Instance.OnMissionChanged += HandleMissionChanged;
                MissionManager.Instance.OnStatusMessage += ShowToast;
                MissionManager.Instance.OnPhoneCallRequested += HandlePhoneCallRequested;
                MissionManager.Instance.OnMailLogOpened += OpenMailLogModal;
                MissionManager.Instance.OnAlexLetterOpened += OpenAlexLetterModal;
                MissionManager.Instance.OnExtraLetterOpened += OpenExtraCitizenLetterModal;
                MissionManager.Instance.OnBookOpened += OpenBookReader;
                MissionManager.Instance.OnPrinterJamOpened += OpenPrinterJamModal;
                MissionManager.Instance.OnObjectionSplash += TriggerObjectionSplash;

                HandleMissionChanged(MissionManager.Instance.CurrentState, "");
            }
            if (Case01ShiftManager.Instance != null)
            {
                Case01ShiftManager.Instance.OnShiftStateChanged += RefreshObjectiveDisplay;
            }

            if (CameraViewpointController.Instance != null)
            {
                CameraViewpointController.Instance.OnViewpointChanged += HandleViewpointChanged;
                RefreshTurnArrows();
            }
            SlidingDrawer.OnAnyDrawerStateChanged += HandleDrawerStateChanged;

            if (EvidenceManager.Instance != null)
            {
                EvidenceManager.Instance.OnInventoryChanged += RefreshInventoryUI;
                RefreshInventoryUI();
            }

            if (PersonalizationManager.Instance != null)
            {
                PersonalizationManager.Instance.OnProfileUpdated += RefreshDhliDrawer;
                RefreshDhliDrawer();
            }

            if (OfficeRaycaster.Instance != null)
            {
                OfficeRaycaster.Instance.OnHoverLabelChanged += HandleHoverChanged;
            }

            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.OnAudioSettingsChanged += RefreshAudioUI;
                RefreshAudioUI();
            }

            if (Case01DesktopOS.Instance != null)
            {
                Case01DesktopOS.Instance.OnWorkstationVisibilityChanged += SetWorkstationVisibility;
            }
            if (CampaignStateManager.Instance != null)
            {
                CampaignStateManager.Instance.OnRumorChanged += HandleCampaignRumorChanged;
                CampaignStateManager.Instance.OnActiveDayChanged += HandleCampaignActiveDayChanged;
            }

            SyncDeskClipboardVisualToLegalPad();
            EnhanceAlexEnvelopeClickability();
            PolishMainMenuOverlay();
            PolishBookshelfVisuals();

            // Spec rule: DHLI self-check now runs once on Day 0 (step 3) via Day0TutorialController, not on startup.
            RefreshObjectiveDisplay();
            RefreshRumorMeterPill();
        }

        private float lastTopHudWidth = -1f;
        private bool lastRumorShown;

        /// <summary>
        /// Lays out the top row for the current canvas width: objective card (left), rumor meter, segmented bar (right).
        /// The objective card shrinks first; if there is still no room, the rumor meter moves under the right bar.
        /// </summary>
        private void RelayoutTopHud()
        {
            if (hudCanvasObj == null || objectivePillObj == null || topRightBarObj == null) return;
            RectTransform canvasRt = hudCanvasObj.GetComponent<RectTransform>();
            float w = canvasRt.rect.width;
            bool rumorShown = rumorMeterPillObj != null && rumorMeterPillObj.activeSelf;
            if (Mathf.Approximately(w, lastTopHudWidth) && rumorShown == lastRumorShown) return;
            lastTopHudWidth = w; lastRumorShown = rumorShown;

            const float margin = 14f, gap = 10f, rumorW = 224f;
            RectTransform obj = objectivePillObj.GetComponent<RectTransform>();
            RectTransform bar = topRightBarObj.GetComponent<RectTransform>();
            float barLeft = w - margin - bar.sizeDelta.x;
            float avail = barLeft - margin - gap - (rumorShown ? rumorW + gap : 0f);
            bool rumorBelow = rumorShown && avail < 380f;
            if (rumorBelow) avail = barLeft - margin - gap;
            float objW = Mathf.Clamp(avail, 300f, 540f);
            obj.sizeDelta = new Vector2(objW, obj.sizeDelta.y);

            if (rumorMeterPillObj != null)
            {
                RectTransform rum = rumorMeterPillObj.GetComponent<RectTransform>();
                if (rumorBelow)
                {
                    rum.anchorMin = rum.anchorMax = new Vector2(1f, 1f); rum.pivot = new Vector2(1f, 1f);
                    rum.anchoredPosition = new Vector2(-margin, -10f - bar.sizeDelta.y - 6f);
                }
                else
                {
                    rum.anchorMin = rum.anchorMax = new Vector2(0f, 1f); rum.pivot = new Vector2(0f, 1f);
                    rum.anchoredPosition = new Vector2(margin + objW + gap, -10f);
                }
            }
            if (activeBuffsPillObj != null)
            {
                RectTransform buff = activeBuffsPillObj.GetComponent<RectTransform>();
                buff.sizeDelta = new Vector2(Mathf.Min(460f, objW), buff.sizeDelta.y);
            }
            // the note line is inside the objective pill, so it follows the pill automatically.
        }

        private void Update()
        {
            RefreshActiveBuffsPill();
            RefreshTurnArrows();
            RelayoutTopHud();

            if ((Case01DesktopOS.Instance != null && (Case01DesktopOS.Instance.IsOpen || Case01DesktopOS.Instance.IsTransitioning)) ||
                (Case01WorkstationUI.Instance != null && Case01WorkstationUI.Instance.IsOpen) ||
                (Case01HardwarePanel.Instance != null && (Case01HardwarePanel.Instance.IsOpen || Case01HardwarePanel.Instance.IsRebooting)) ||
                (DayTransitionController.Instance != null && DayTransitionController.Instance.IsPlaying) ||
                (Day1IntroController.Instance != null && Day1IntroController.Instance.IsWalkInPlaying) ||
                (DayBriefingAndTvOverlay.Instance != null && DayBriefingAndTvOverlay.Instance.IsOpen) ||
                (Day0TutorialController.Instance != null && Day0TutorialController.Instance.IsModalOpen) ||
                Case01DesktopOS.LastEscapeConsumedFrame == Time.frameCount ||
                MainMenuOverlay.IsActive || IntroBriefingSequence.IsPlaying ||
                (DailyBriefClipboard.Instance != null && DailyBriefClipboard.Instance.IsOpen))
            {
                return;
            }

            if (interrogationActive && phonePanel != null && phonePanel.activeSelf && Time.timeScale > 0.001f)
            {
                interrogationTimer = Mathf.Max(0f, interrogationTimer - Time.deltaTime);
                if (phonePatienceFill != null)
                {
                    float frac = Mathf.Clamp01(interrogationTimer / InterrogationRoundSeconds);
                    phonePatienceFill.rectTransform.anchorMax = new Vector2(frac, 1f);
                    phonePatienceFill.color = frac > 0.45f ? AccentSage : (frac > 0.2f ? AccentOchre : AccentBurgundy);
                }
                if (phonePatienceLabel != null)
                {
                    phonePatienceLabel.text = $"ALEX PATIENCE (ROUND {interrogationRound}/{InterrogationTotalRounds}):  {Mathf.CeilToInt(interrogationTimer)}s";
                }
                if (interrogationTimer <= 0f)
                {
                    HandleInterrogationTimeout();
                }
            }

            bool escPressed = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                escPressed = true;
#else
            if (Input.GetKeyDown(KeyCode.Escape))
                escPressed = true;
#endif
            if (!escPressed) return;

            if (pausePanel != null && pausePanel.activeSelf)
            {
                if (pauseOptionsView != null && pauseOptionsView.activeSelf)
                {
                    SoundManager.Instance?.Play("ui_click", 0.45f);
                    pauseOptionsView.SetActive(false);
                    pauseMainView.SetActive(true);
                }
                else
                {
                    ClosePauseMenu();
                }
                return;
            }

            if (onboardingPanel != null && onboardingPanel.activeSelf && returnToPauseAfterOnboarding)
            {
                OpenPauseMenu();
                return;
            }

            bool anyOverlayOpen =
                (welcomePanel != null && welcomePanel.activeSelf) ||
                (onboardingPanel != null && onboardingPanel.activeSelf) ||
                (caseCompletePanel != null && caseCompletePanel.activeSelf) ||
                (phonePanel != null && phonePanel.activeSelf) ||
                (docModalPanel != null && docModalPanel.activeSelf) ||
                (bookModalPanel != null && bookModalPanel.activeSelf) ||
                (printerJamModal != null && printerJamModal.activeSelf) ||
                (clipboardModalPanel != null && clipboardModalPanel.activeSelf) ||
                (alexLetterModalPanel != null && alexLetterModalPanel.activeSelf) ||
                (inventoryDrawer != null && inventoryDrawer.activeSelf) ||
                (dhliDrawer != null && dhliDrawer.activeSelf);

            if (anyOverlayOpen)
            {
                SoundManager.Instance?.Play("ui_click", 0.45f);
                CloseAllModals();
            }
            else if (SlidingDrawer.IsAnyDrawerOpen)
            {
                SoundManager.Instance?.Play("drawer_slide", 0.34f);
                SlidingDrawer.CloseAllOpenDrawers();
            }
            else if (CameraViewpointController.Instance != null && CameraViewpointController.Instance.CurrentViewpointId != "Desk")
            {
                // If zoomed into Monitor/Cabinet/Bookshelf/Printer, let Esc step back to Desk first (3D office feel)
                CameraViewpointController.Instance.MoveToViewpoint("Desk");
            }
            else
            {
                OpenPauseMenu();
            }
        }

        private void OnDestroy()
        {
            if (MissionManager.Instance != null)
            {
                MissionManager.Instance.OnMissionChanged -= HandleMissionChanged;
                MissionManager.Instance.OnStatusMessage -= ShowToast;
                MissionManager.Instance.OnPhoneCallRequested -= HandlePhoneCallRequested;
                MissionManager.Instance.OnMailLogOpened -= OpenMailLogModal;
                MissionManager.Instance.OnAlexLetterOpened -= OpenAlexLetterModal;
                MissionManager.Instance.OnExtraLetterOpened -= OpenExtraCitizenLetterModal;
                MissionManager.Instance.OnBookOpened -= OpenBookReader;
                MissionManager.Instance.OnPrinterJamOpened -= OpenPrinterJamModal;
                MissionManager.Instance.OnObjectionSplash -= TriggerObjectionSplash;
            }
            if (CameraViewpointController.Instance != null) CameraViewpointController.Instance.OnViewpointChanged -= HandleViewpointChanged;
            if (Case01ShiftManager.Instance != null) Case01ShiftManager.Instance.OnShiftStateChanged -= RefreshObjectiveDisplay;
            SlidingDrawer.OnAnyDrawerStateChanged -= HandleDrawerStateChanged;
            if (EvidenceManager.Instance != null) EvidenceManager.Instance.OnInventoryChanged -= RefreshInventoryUI;
            if (PersonalizationManager.Instance != null) PersonalizationManager.Instance.OnProfileUpdated -= RefreshDhliDrawer;
            if (OfficeRaycaster.Instance != null) OfficeRaycaster.Instance.OnHoverLabelChanged -= HandleHoverChanged;
            if (SoundManager.Instance != null) SoundManager.Instance.OnAudioSettingsChanged -= RefreshAudioUI;
            if (Case01DesktopOS.Instance != null) Case01DesktopOS.Instance.OnWorkstationVisibilityChanged -= SetWorkstationVisibility;
            if (CampaignStateManager.Instance != null)
            {
                CampaignStateManager.Instance.OnRumorChanged -= HandleCampaignRumorChanged;
                CampaignStateManager.Instance.OnActiveDayChanged -= HandleCampaignActiveDayChanged;
            }
        }

        private void SetWorkstationVisibility(bool workstationOpen)
        {
            if (objectivePillObj != null) objectivePillObj.SetActive(!workstationOpen);
            if (rumorMeterPillObj != null && workstationOpen) rumorMeterPillObj.SetActive(false);
            if (activeBuffsPillObj != null && workstationOpen) activeBuffsPillObj.SetActive(false);
            if (topRightBarObj != null) topRightBarObj.SetActive(!workstationOpen);
            if (hoverPill != null && workstationOpen) hoverPill.SetActive(false);
            if (workstationOpen)
            {
                if (leftTurnBtnObj != null) leftTurnBtnObj.SetActive(false);
                if (rightTurnBtnObj != null) rightTurnBtnObj.SetActive(false);
                if (backToDeskBtnObj != null) backToDeskBtnObj.SetActive(false);
                if (inventoryDrawer != null) inventoryDrawer.SetActive(false);
                if (dhliDrawer != null) dhliDrawer.SetActive(false);
            }
            else
            {
                RefreshRumorMeterPill();
                RefreshTurnArrows();
            }
        }

        private void StopActiveSpeech()
        {
            if (typewriterRoutine != null)
            {
                StopCoroutine(typewriterRoutine);
                typewriterRoutine = null;
            }
            isTypingDialogue = false;
            if (phoneSkipHintText != null) phoneSkipHintText.gameObject.SetActive(false);
            SoundManager.Instance?.StopVoice();
        }

        public bool HasAnyModalOpen { get; private set; }

        private void SyncModalLock()
        {
            bool hudDialogOrDocOpen =
                (welcomePanel != null && welcomePanel.activeSelf) ||
                (onboardingPanel != null && onboardingPanel.activeSelf) ||
                (caseCompletePanel != null && caseCompletePanel.activeSelf) ||
                (pausePanel != null && pausePanel.activeSelf) ||
                (phonePanel != null && phonePanel.activeSelf) ||
                (docModalPanel != null && docModalPanel.activeSelf) ||
                (bookModalPanel != null && bookModalPanel.activeSelf) ||
                (printerJamModal != null && printerJamModal.activeSelf) ||
                (clipboardModalPanel != null && clipboardModalPanel.activeSelf) ||
                (alexLetterModalPanel != null && alexLetterModalPanel.activeSelf);

            HasAnyModalOpen = hudDialogOrDocOpen;

            // Spec rule: Pause the shift clock while any phone call, conversation, manual, or document is open.
            if (CampaignStateManager.Instance != null)
            {
                if (hudDialogOrDocOpen) CampaignStateManager.Instance.PushClockPause("hud_modal");
                else CampaignStateManager.Instance.PopClockPause("hud_modal");
            }

            bool anyOpen =
                hudDialogOrDocOpen ||
                (Day1IntroController.Instance != null && Day1IntroController.Instance.IsWalkInPlaying) ||
                (DayBriefingAndTvOverlay.Instance != null && DayBriefingAndTvOverlay.Instance.IsOpen) ||
                (Day0TutorialController.Instance != null && Day0TutorialController.Instance.IsModalOpen);

            if (CameraViewpointController.Instance != null)
            {
                CameraViewpointController.Instance.IsCameraLockedByModal = anyOpen;
            }
            RefreshTurnArrows();
        }

        public void CloseAllModals()
        {
            bool wasBookOpen = bookModalPanel != null && bookModalPanel.activeSelf;
            interrogationActive = false;
            StopActiveSpeech();
            if (modalBackdrop != null) modalBackdrop.SetActive(false);
            if (onboardingBackdropObj != null) onboardingBackdropObj.SetActive(false);
            if (welcomePanel != null) welcomePanel.SetActive(false);
            if (onboardingPanel != null) onboardingPanel.SetActive(false);
            if (caseCompletePanel != null) caseCompletePanel.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(false);
            if (phonePanel != null) phonePanel.SetActive(false);
            if (docModalPanel != null) docModalPanel.SetActive(false);
            if (bookModalPanel != null) bookModalPanel.SetActive(false);
            if (printerJamModal != null) printerJamModal.SetActive(false);
            if (clipboardModalPanel != null) clipboardModalPanel.SetActive(false);
            if (alexLetterModalPanel != null) alexLetterModalPanel.SetActive(false);
            if (deskClipboard3D != null) deskClipboard3D.SetActive(true);
            ClipboardPickupAnimator.Instance?.SetHeld(false);
            if (inventoryDrawer != null) inventoryDrawer.SetActive(false);
            if (dhliDrawer != null) dhliDrawer.SetActive(false);
            SyncModalLock();
            if (wasBookOpen)
            {
                InvokeAndResetBookCloseCallback();
            }
        }

        private void InvokeAndResetBookCloseCallback()
        {
            if (bookCloseBtnText != null) bookCloseBtnText.text = "Close Book";
            Action cb = onBookClosedCallback;
            onBookClosedCallback = null;
            cb?.Invoke();
        }

        private void RefreshActiveBuffsPill()
        {
            if (activeBuffsPillObj == null || activeBuffsText == null) return;
            var sm = Case01ShiftManager.Instance;
            bool wsOpen = Case01DesktopOS.Instance != null && Case01DesktopOS.Instance.IsOpen;
            if (sm == null || wsOpen || (!sm.IsFocusActive && !sm.IsHydrationActive && !sm.IsClearSightActive))
            {
                if (activeBuffsPillObj.activeSelf) activeBuffsPillObj.SetActive(false);
                return;
            }

            var parts = new List<string>();
            if (sm.IsFocusActive) parts.Add($"★ FOCUS {Mathf.CeilToInt(sm.FocusTimeRemaining)}s");
            if (sm.IsHydrationActive) parts.Add($"● HYDRATED {Mathf.CeilToInt(sm.HydrationTimeRemaining)}s");
            if (sm.IsClearSightActive) parts.Add($"◎ EYE BREAK {Mathf.CeilToInt(sm.ClearSightTimeRemaining)}s");
            activeBuffsText.text = string.Join("   •   ", parts);
            if (!activeBuffsPillObj.activeSelf) activeBuffsPillObj.SetActive(true);
        }

        private void HandleViewpointChanged(CameraViewpoint _) => RefreshTurnArrows();
        private void HandleDrawerStateChanged(SlidingDrawer _) => RefreshTurnArrows();

        private void RefreshTurnArrows()
        {
            var ctrl = CameraViewpointController.Instance;
            if (ctrl == null) return;
            bool inCinematic = ctrl.HasOverridePose ||
                (Day0TutorialController.Instance != null && (Day0TutorialController.Instance.IsCinematicPlaying || !Day0TutorialController.Instance.IsSeatedInOffice)) ||
                (DayTransitionController.Instance != null && DayTransitionController.Instance.IsPlaying) ||
                (Day1IntroController.Instance != null && Day1IntroController.Instance.IsWalkInPlaying) ||
                MainMenuOverlay.IsActive || IntroBriefingSequence.IsPlaying;
            bool locked = inCinematic || ctrl.IsCameraLockedByModal || (Day0TutorialController.Instance != null && Day0TutorialController.Instance.IsModalOpen);
            bool onPC = ctrl.CurrentViewpointId == "Computer" || ctrl.CurrentViewpointId == "PCBack";
            bool drawerOpen = SlidingDrawer.IsAnyDrawerOpen;

            if (leftTurnBtnObj != null) leftTurnBtnObj.SetActive(!locked && !onPC && !drawerOpen && ctrl.CanTurnLeft());
            if (rightTurnBtnObj != null) rightTurnBtnObj.SetActive(!locked && !onPC && !drawerOpen && ctrl.CanTurnRight());
            if (leftTurnLabel != null) leftTurnLabel.text = CameraViewpointController.GetViewpointDisplayName(ctrl.GetTurnTargetId(true));
            if (rightTurnLabel != null) rightTurnLabel.text = CameraViewpointController.GetViewpointDisplayName(ctrl.GetTurnTargetId(false));
            if (backToDeskBtnObj != null)
            {
                backToDeskBtnObj.SetActive(!locked && (ctrl.CurrentViewpointId != "Desk" || drawerOpen));
                Text btnTxt = backToDeskBtnObj.GetComponentInChildren<Text>();
                if (btnTxt != null)
                {
                    btnTxt.text = drawerOpen ? "↓ Close Drawer (Esc)" : "↓ Back to Desk (Esc)";
                }
            }
        }

        private void OpenPauseMenu()
        {
            CloseAllModals();
            if (MainMenuOverlay.Instance != null)
            {
                SoundManager.Instance?.Play("ui_click", 0.5f);
                MainMenuOverlay.Instance.ShowAsPause();
                return;
            }
            if (pausePanel == null) return;
            SoundManager.Instance?.Play("ui_click", 0.5f);
            if (pauseMainView != null) pauseMainView.SetActive(true);
            if (pauseOptionsView != null) pauseOptionsView.SetActive(false);
            pauseWantFullscreen = GameSettings.IsFullscreen;
            RefreshAudioUI();
            RefreshPauseDossier();
            if (modalBackdrop != null) modalBackdrop.SetActive(true);
            pausePanel.SetActive(true);
            AnimateModalPopIn(pausePanel);
            SyncModalLock();
        }

        private void ClosePauseMenu()
        {
            SoundManager.Instance?.Play("ui_click", 0.45f);
            if (pausePanel != null) pausePanel.SetActive(false);
            if (modalBackdrop != null) modalBackdrop.SetActive(false);
            SyncModalLock();
        }

        private void AnimateModalPopIn(GameObject modalObj)
        {
            if (modalObj == null) return;
            RectTransform rt = modalObj.GetComponent<RectTransform>();
            if (rt != null) StartCoroutine(PopInRoutine(rt));
        }

        private static IEnumerator PopInRoutine(RectTransform rt)
        {
            const float duration = 0.14f;
            float elapsed = 0f;
            rt.localScale = new Vector3(0.94f, 0.94f, 1f);
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                float s = Mathf.Lerp(0.94f, 1f, eased);
                rt.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            rt.localScale = Vector3.one;
        }

        private void RefreshAudioUI()
        {
            bool muted = SoundManager.Instance != null && SoundManager.Instance.IsMuted;
            float vol = SoundManager.Instance != null ? SoundManager.Instance.MasterVolume : 1f;
            int pct = Mathf.RoundToInt(vol * 100f);

            if (muteBtnText != null)
                muteBtnText.text = muted ? "♪ Off" : "♪ On";

            if (optionsMuteBtnText != null)
                optionsMuteBtnText.text = muted ? "Sound: OFF" : "Sound: ON";

            if (optionsVolumeText != null)
                optionsVolumeText.text = $"Volume:  <b>{(muted ? 0 : pct)}%</b>";

            if (optionsVolumeSlider != null)
                optionsVolumeSlider.SetValueWithoutNotify(vol);

            if (optionsFullscreenBtnText != null)
                optionsFullscreenBtnText.text = pauseWantFullscreen ? "Display: Fullscreen" : "Display: Windowed";
            if (optionsGraphicsBtnText != null)
                optionsGraphicsBtnText.text = "Graphics: " + (GameSettings.GraphicsTier == 0 ? "Low" : (GameSettings.GraphicsTier == 1 ? "Medium" : "High"));
            if (optionsTextSizeBtnText != null)
                optionsTextSizeBtnText.text = "Text size: " + (GameSettings.LargeText ? "Large" : "Normal");
            foreach (var r in pauseSliderRefreshers) r();
            MainMenuOverlay.Instance?.RefreshSettingsWidgets();
        }

        private Text optionsGraphicsBtnText, optionsTextSizeBtnText;
        private bool pauseWantFullscreen = true;
        private readonly List<System.Action> pauseSliderRefreshers = new List<System.Action>();

        private void CreatePauseSliderRow(Transform parent, string label, System.Func<float> get, System.Action<float> set)
        {
            GameObject row = new GameObject(label + "Row");
            row.transform.SetParent(parent, false);
            row.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 24f);
            HorizontalLayoutGroup h = row.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 8; h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = true; h.childForceExpandWidth = false; h.childControlHeight = true; h.childForceExpandHeight = true;

            Text name = CreateText(row.transform, "Lbl", label, 13, InkPrimary, TextAnchor.MiddleLeft, false);
            name.fontStyle = FontStyle.Bold;
            LayoutElement nle = name.gameObject.AddComponent<LayoutElement>(); nle.minWidth = 62f; nle.preferredWidth = 62f;

            GameObject sliderGo = new GameObject("Slider");
            sliderGo.transform.SetParent(row.transform, false);
            sliderGo.AddComponent<RectTransform>();
            LayoutElement sle = sliderGo.AddComponent<LayoutElement>(); sle.flexibleWidth = 1f; sle.minHeight = 20f;
            RectTransform bgRt = CreatePanel(sliderGo.transform, "Background", PaperBtn, raycast: false, rounded: false);
            bgRt.anchorMin = new Vector2(0f, 0.3f); bgRt.anchorMax = new Vector2(1f, 0.7f); bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
            GameObject fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(sliderGo.transform, false);
            RectTransform fa = fillArea.AddComponent<RectTransform>();
            fa.anchorMin = new Vector2(0f, 0.3f); fa.anchorMax = new Vector2(1f, 0.7f); fa.offsetMin = Vector2.zero; fa.offsetMax = Vector2.zero;
            RectTransform fillRt = CreatePanel(fillArea.transform, "Fill", AccentBurgundy, raycast: false, rounded: false);
            fillRt.anchorMin = Vector2.zero; fillRt.anchorMax = Vector2.one; fillRt.offsetMin = Vector2.zero; fillRt.offsetMax = Vector2.zero;
            GameObject handleArea = new GameObject("HandleSlideArea");
            handleArea.transform.SetParent(sliderGo.transform, false);
            SetFill(handleArea.AddComponent<RectTransform>(), 7f, 0f);
            RectTransform handleRt = CreatePanel(handleArea.transform, "Handle", InkPrimary, raycast: true);
            handleRt.sizeDelta = new Vector2(14f, 18f);

            Text val = CreateText(row.transform, "Val", "", 12, AccentBurgundy, TextAnchor.MiddleRight, false);
            val.fontStyle = FontStyle.Bold;
            LayoutElement vle = val.gameObject.AddComponent<LayoutElement>(); vle.minWidth = 40f; vle.preferredWidth = 40f;

            Slider sl = sliderGo.AddComponent<Slider>();
            sl.fillRect = fillRt; sl.handleRect = handleRt; sl.targetGraphic = handleRt.GetComponent<Image>();
            sl.minValue = 0f; sl.maxValue = 1f;
            sl.SetValueWithoutNotify(get());
            val.text = Mathf.RoundToInt(get() * 100f) + "%";
            sl.onValueChanged.AddListener(v => { set(v); val.text = Mathf.RoundToInt(v * 100f) + "%"; });
            pauseSliderRefreshers.Add(() => { sl.SetValueWithoutNotify(get()); val.text = Mathf.RoundToInt(get() * 100f) + "%"; });
        }

        private static readonly Color HudCard = new Color(0.13f, 0.09f, 0.09f, 0.90f);
        private static readonly Color HudSeg = new Color(0.20f, 0.14f, 0.13f, 0.95f);
        private static readonly Color HudGold = new Color(0.76f, 0.60f, 0.28f, 0.55f);
        private Text leftTurnLabel, rightTurnLabel, dhliBtnText;

        private void AddHudAccent(RectTransform card)
        {
            RectTransform bar = CreatePanel(card, "Accent", AccentBurgundy, raycast: false, rounded: false);
            bar.anchorMin = new Vector2(0f, 0f); bar.anchorMax = new Vector2(0f, 1f); bar.pivot = new Vector2(0f, 0.5f);
            bar.sizeDelta = new Vector2(6f, -8f); bar.anchoredPosition = new Vector2(5f, 0f);
        }

        /// <summary>Round burgundy turn button with a gold ring; hovering shows where it leads.</summary>
        private GameObject BuildTurnArrow(Transform parent, bool left, out Text destinationLabel)
        {
            GameObject root = new GameObject(left ? "TurnLeftArrow" : "TurnRightArrow");
            root.transform.SetParent(parent, false);
            RectTransform rt = root.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(left ? 0f : 1f, 0.5f);
            rt.pivot = new Vector2(left ? 0f : 1f, 0.5f);
            rt.sizeDelta = new Vector2(58f, 58f);
            rt.anchoredPosition = new Vector2(left ? 16f : -16f, 0f);

            Image ring = root.AddComponent<Image>();
            ring.sprite = CircleSprite();
            ring.color = new Color(0.76f, 0.60f, 0.28f, 0.85f);
            Button btn = root.AddComponent<Button>();
            btn.targetGraphic = ring;
            btn.onClick.AddListener(() =>
            {
                SoundManager.Instance?.Play("ui_click", 0.4f);
                if (left) CameraViewpointController.Instance?.TurnLeft();
                else CameraViewpointController.Instance?.TurnRight();
            });
            root.AddComponent<UIHoverFX>().Configure(1.08f);

            GameObject inner = new GameObject("Inner");
            inner.transform.SetParent(root.transform, false);
            RectTransform irt = inner.AddComponent<RectTransform>();
            irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one; irt.offsetMin = new Vector2(3f, 3f); irt.offsetMax = new Vector2(-3f, -3f);
            Image innerImg = inner.AddComponent<Image>();
            innerImg.sprite = CircleSprite();
            innerImg.color = new Color(0.388f, 0.122f, 0.173f, 0.92f);
            innerImg.raycastTarget = false;

            Text chevron = CreateText(inner.transform, "Chevron", left ? "‹" : "›", 40, new Color(0.98f, 0.95f, 0.88f), TextAnchor.MiddleCenter, false);
            chevron.fontStyle = FontStyle.Bold;
            RectTransform crt = chevron.GetComponent<RectTransform>();
            crt.anchorMin = Vector2.zero; crt.anchorMax = Vector2.one; crt.offsetMin = new Vector2(left ? -2f : 2f, 4f); crt.offsetMax = new Vector2(left ? -2f : 2f, 4f);
            chevron.raycastTarget = false;

            destinationLabel = null;
            return root;
        }

        private static Sprite cachedCircle;
        private static Sprite CircleSprite()
        {
            if (cachedCircle != null) return cachedCircle;
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float r = size * 0.5f - 1f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size * 0.5f, size * 0.5f));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(r - d + 0.5f)));
                }
            tex.Apply();
            cachedCircle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return cachedCircle;
        }

        private static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void RefreshPauseDossier()
        {
            var pm = PersonalizationManager.Instance;
            int evCount = EvidenceManager.Instance != null ? EvidenceManager.Instance.CollectedEvidence.Count : 0;
            MissionState st = MissionManager.Instance != null ? MissionManager.Instance.CurrentState : MissionState.Prologue_SupervisorCall;

            if (pauseRankText != null && pm != null)
            {
                string rank = pm.GetInvestigatorRank(evCount);
                pauseRankText.text =
                    $"<b>RANK:  <color=#7D2629>{rank.ToUpper()}</color></b>\n" +
                    $"Mode: <b>{pm.GetAssignedModeLabel()}</b>  •  Focus: <b>{pm.GetWeakestDomain()}</b>";
            }

            int stepNum = st switch
            {
                MissionState.Prologue_SupervisorCall => 1,
                MissionState.Prologue_FindManual => 2,
                MissionState.Alex_AnswerFirstCall => 3,
                MissionState.Alex_FindHiddenLetter => 4,
                MissionState.Alex_InspectBlogAndPolicy => 5,
                MissionState.Alex_ObjectionCall => 6,
                MissionState.Alex_PinPolicyClause => 7,
                _ => 7
            };
            bool case01Done = st >= MissionState.Sofia_Ready;
            float pct = case01Done ? 1f : (stepNum - 1) / 7f;
            int pctInt = Mathf.RoundToInt(pct * 100f);

            if (pauseProgressLabel != null)
            {
                pauseProgressLabel.text = case01Done
                    ? "<b>CASE 01: ALEX</b>  •  <color=#2B5E4D>100% ✓</color>"
                    : $"<b>CASE 01: ALEX</b>  •  Step {stepNum}/7 ({pctInt}%)";
            }

            if (pauseProgressFill != null)
            {
                RectTransform fillRt = pauseProgressFill.GetComponent<RectTransform>();
                fillRt.anchorMin = Vector2.zero;
                fillRt.anchorMax = new Vector2(Mathf.Max(0.05f, pct), 1f);
                fillRt.offsetMin = Vector2.zero;
                fillRt.offsetMax = Vector2.zero;
                pauseProgressFill.color = case01Done ? AccentSage : AccentBurgundy;
            }

            if (pauseNextObjectiveText != null)
            {
                string introObj = Day1IntroController.Instance?.GetActiveIntroObjective();
                string d0Obj = Day0TutorialController.Instance != null && Day0TutorialController.Instance.IsActive ? Day0TutorialController.Instance.GetActiveObjectiveText() : null;
                string nextTip = DailyBriefClipboard.IsPending ? DailyBriefClipboard.PendingObjectiveTitle + "||" + DailyBriefClipboard.PendingObjectiveHint
                    : (!string.IsNullOrEmpty(d0Obj) ? d0Obj
                    : (!string.IsNullOrEmpty(introObj) ? introObj
                    : (GetDay1Objective(st) ?? MissionManager.GetObjectiveText(st))));
                nextTip = (nextTip ?? "").Replace("||", " — ");
                pauseNextObjectiveText.text = $"<b>NEXT:</b>  {nextTip}";
            }

            if (pauseCluesAndDhliText != null && pm != null)
            {
                string rHex = ColorUtility.ToHtmlStringRGB(GetDhliColor(pm.reliabilityScore));
                string pHex = ColorUtility.ToHtmlStringRGB(GetDhliColor(pm.privacyScore));
                string nHex = ColorUtility.ToHtmlStringRGB(GetDhliColor(pm.navigationScore));
                var today = new System.Text.StringBuilder("<b>TODAY</b>\n");
                var csm = CampaignStateManager.Instance;
                if (csm != null && csm.Objectives.Count > 0)
                {
                    foreach (var o in csm.Objectives)
                        today.Append(o.Completed ? $"<color=#1F5E48>☑</color> <color=#8A7E72>{o.Label}</color>\n" : $"☐ {o.Label}\n");
                }
                else today.Append("<i>No goals yet.</i>\n");
                pauseCluesAndDhliText.text =
                    today.ToString() +
                    $"\n<color=#{rHex}>● R {pm.reliabilityScore}</color>   " +
                    $"<color=#{pHex}>● P {pm.privacyScore}</color>   " +
                    $"<color=#{nHex}>● N {pm.navigationScore}</color>   ·   Clues {evCount}";
            }
        }

        public void RefreshIntroState()
        {
            SyncModalLock();
            RefreshObjectiveDisplay();
        }

        public void RefreshObjectiveDisplay()
        {
            RefreshTurnArrows();
            MissionState st = MissionManager.Instance != null ? MissionManager.Instance.CurrentState : MissionState.Prologue_SupervisorCall;
            HandleMissionChanged(st, "");
        }

        private void HandleMissionChanged(MissionState state, string _)
        {
            RefreshRumorMeterPill();
            bool hideForDay0Modal = Day0TutorialController.Instance != null && Day0TutorialController.Instance.IsModalOpen;
            if (objectivePillObj != null && (Case01DesktopOS.Instance == null || !Case01DesktopOS.Instance.IsOpen))
            {
                objectivePillObj.SetActive(!hideForDay0Modal);
            }
            if (topRightBarObj != null && (Case01DesktopOS.Instance == null || !Case01DesktopOS.Instance.IsOpen))
            {
                topRightBarObj.SetActive(!hideForDay0Modal);
            }
            if (objectiveText == null) return;
            if (Day0TutorialController.Instance != null && Day0TutorialController.Instance.IsActive)
            {
                string d0 = Day0TutorialController.Instance.GetActiveObjectiveText();
                if (!string.IsNullOrEmpty(d0))
                {
                    objectiveText.text = FormatObjective("DAY 0", d0);
                    return;
                }
            }
            if (TryGetGuide(out string guide))
            {
                int gd = CampaignStateManager.Instance != null ? CampaignStateManager.Instance.ActiveDay : 1;
                objectiveText.text = FormatObjective($"DAY {gd}", guide);
                return;
            }
            if (DailyBriefClipboard.IsPending)
            {
                int d = CampaignStateManager.Instance != null ? CampaignStateManager.Instance.ActiveDay : 1;
                objectiveText.text = FormatObjective($"DAY {d}", DailyBriefClipboard.PendingObjectiveTitle + "||" + DailyBriefClipboard.PendingObjectiveHint);
                return;
            }
            string introObj = Day1IntroController.Instance?.GetActiveIntroObjective();
            if (!string.IsNullOrEmpty(introObj))
            {
                objectiveText.text = FormatObjective("DAY 1", introObj);
                return;
            }
            string day1 = GetDay1Objective(state);
            objectiveText.text = day1 != null ? FormatObjective(GetDay1Tag(state), day1) : MissionManager.GetObjectiveText(state);
        }

        /// <summary>"Title||Hint" → bold title on line 1, small grey hint on line 2.</summary>
        public static string FormatObjective(string tag, string titleAndHint)
        {
            string title = titleAndHint ?? "";
            string hint = "";
            int sep = title.IndexOf("||", StringComparison.Ordinal);
            if (sep >= 0)
            {
                hint = title.Substring(sep + 2);
                title = title.Substring(0, sep);
            }
            string line1 = string.IsNullOrEmpty(tag) ? $"<b>{title}</b>" : $"<color=#FDE047>{tag}</color>   <b>{title}</b>";
            return string.IsNullOrEmpty(hint) ? line1 : $"{line1}\n<size=11><color=#C8CDD6>{hint}</color></size>";
        }

        private static string GetDay1Tag(MissionState state)
        {
            int step = state switch
            {
                MissionState.Alex_AnswerFirstCall => 1,
                MissionState.Alex_FindHiddenLetter => 2,
                MissionState.Alex_InspectBlogAndPolicy => 3,
                MissionState.Alex_ObjectionCall => 4,
                MissionState.Alex_PinPolicyClause => 5,
                _ => 0
            };
            return step > 0 ? $"DAY 1 · {step}/5" : "DAY 1";
        }

        /// <summary>Day 1 objective lines ("Title||Hint"); null for states outside Day 1.</summary>
        public static string GetDay1Objective(MissionState state)
        {
            var sm = Case01ShiftManager.Instance;
            switch (state)
            {
                case MissionState.Prologue_SupervisorCall:
                case MissionState.Prologue_FindManual:
                    // Day 1 before the brief is read (walking in, then the clipboard)
                    return "Read today's brief||The clipboard on your desk";
                case MissionState.Alex_AnswerFirstCall:
                    return "Answer the phone||Alex Moretti is calling";
                case MissionState.Alex_FindHiddenLetter:
                    return "Find Alex's letter||Filing cabinet, Drawer B-02 (key 3)";
                case MissionState.Alex_InspectBlogAndPolicy:
                    if (sm != null && sm.HasPendingSupervisorCall) return "Answer the phone||Director Ferretti is calling";
                    if (sm != null && sm.Phase == ShiftPhase.ShiftFailed) return "Shift failed||Retry from the start of this batch";
                    int done = sm != null ? sm.FilesAuditedCount : 0;
                    return $"Check the 9 websites ({done}/9)||Open the browser on your computer (key 2)";
                case MissionState.Alex_ObjectionCall:
                    return "Call Alex back||Show him the evidence (key 1)";
                case MissionState.Alex_PinPolicyClause:
                    return "Pin the evidence on the board||The cork board behind your desk (key 6)";
                case MissionState.Sofia_Ready:
                    return MissionManager.Instance != null && MissionManager.Instance.HasCompletedDay1Commute
                        ? null
                        : "Head home||Click the office door";
                default:
                    return null;
            }
        }

        // ------------------------------------------------------------------ one guidance channel (top left)

        private static readonly List<KeyValuePair<string, string>> guideStack = new List<KeyValuePair<string, string>>();

        /// <summary>
        /// Shows a temporary guide ("Title||Hint") in the top-left objective pill, above the day's own objective
        /// (lights, network cable, back from the café...). The newest guide wins. Remove it with PopGuide(key).
        /// </summary>
        public static void PushGuide(string key, string titleAndHint)
        {
            if (string.IsNullOrEmpty(key)) return;
            guideStack.RemoveAll(g => g.Key == key);
            guideStack.Add(new KeyValuePair<string, string>(key, titleAndHint ?? ""));
            Instance?.RefreshObjectiveDisplay();
        }

        public static void PopGuide(string key)
        {
            if (guideStack.RemoveAll(g => g.Key == key) > 0) Instance?.RefreshObjectiveDisplay();
        }

        public static bool HasGuide(string key) => guideStack.Exists(g => g.Key == key);

        public static bool TryGetGuide(out string titleAndHint)
        {
            titleAndHint = guideStack.Count > 0 ? guideStack[guideStack.Count - 1].Value : null;
            return titleAndHint != null;
        }

        public static void ClearGuides() => guideStack.Clear();

        public void ShowToast(string msg)
        {
            if (string.IsNullOrEmpty(msg)) return;
            // the HUD canvas sits under HealthOS. While the PC is open, show the message as an OS notification.
            Case01DesktopOS os = Case01DesktopOS.Instance;
            bool laterDay = CampaignStateManager.Instance != null && CampaignStateManager.Instance.ActiveDay >= 2;
            if (laterDay && os != null && os.IsOpen && !os.IsTransitioning)
            {
                os.ShowOSToast("Notice", msg, false, null);
                return;
            }
            if (toastBanner == null) return;
            // The same sentence as the objective hint adds nothing: skip it.
            if (objectiveText != null && objectiveText.text.Contains(msg)) return;
            toastText.text = msg;
            SetNoteVisible(true);
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(HideToastAfter(4.5f));
        }

        /// <summary>the note is a third line inside the objective pill; the pill grows while it shows.</summary>
        private void SetNoteVisible(bool on)
        {
            toastBanner.SetActive(on);
            if (objectivePillObj != null)
            {
                RectTransform pill = objectivePillObj.GetComponent<RectTransform>();
                pill.sizeDelta = new Vector2(pill.sizeDelta.x, on ? 72f : 44f);
            }
            if (activeBuffsPillObj != null)
                activeBuffsPillObj.GetComponent<RectTransform>().anchoredPosition = new Vector2(14f, on ? -86f : -58f);
        }

        private IEnumerator HideToastAfter(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            SetNoteVisible(false);
        }

        private void HandleHoverChanged(string label)
        {
            if (hoverPill == null) return;
            bool onPC = CameraViewpointController.Instance != null && CameraViewpointController.Instance.CurrentViewpointId == "Computer";
            bool show = !string.IsNullOrEmpty(label) && !onPC && (CameraViewpointController.Instance == null || !CameraViewpointController.Instance.IsCameraLockedByModal
                                                                  || HealthFiles.Day2.CafeAuroraScene.IsInside);
            if (Day0TutorialController.Instance != null && Day0TutorialController.Instance.IsTourInfoBarActive) show = false;
            hoverPill.SetActive(show);
            if (show) hoverLabelText.text = label;
        }

        private void RefreshDhliDrawer()
        {
            if (dhliDetailText == null || PersonalizationManager.Instance == null) return;
            var pm = PersonalizationManager.Instance;

            if (dhliSubtitleText != null)
            {
                dhliSubtitleText.text = pm.onboardingSummary;
            }

            if (dhliSubtitleText != null) dhliSubtitleText.text = pm.GetTierDescription();
            UpdateSkillBar(relBarFill, relBarLabel, "RELIABILITY", pm.reliabilityScore);
            UpdateSkillBar(privBarFill, privBarLabel, "PRIVACY", pm.privacyScore);
            UpdateSkillBar(navBarFill, navBarLabel, "NAVIGATION", pm.navigationScore);
            SetDhliExplain(relExplainText, DhliDomain.Reliability);
            SetDhliExplain(privExplainText, DhliDomain.Privacy);
            SetDhliExplain(navExplainText, DhliDomain.Navigation);

            string recent = pm.RecentChanges.Count > 0 ? string.Join("   ·   ", pm.RecentChanges) : "<i>No changes yet today.</i>";
            dhliDetailText.text =
                $"<b>Recent:</b>  {recent}\n" +
                $"<b>Work on next:</b>  <color=#631F2C><b>{pm.GetWeakestDomain()}</b></color>";
            RefreshDhliButton();
        }

        private static void UpdateSkillBar(Image fillImg, Text label, string domainTitle, int score)
        {
            if (fillImg == null || label == null) return;
            float norm = Mathf.Clamp01(score / 100f);
            RectTransform rt = fillImg.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(Mathf.Max(0.03f, norm), 1f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Color barColor = GetDhliColor(score);
            fillImg.color = barColor;
            string level = PersonalizationManager.GetLevelLabel(score);
            string hex = ColorUtility.ToHtmlStringRGB(barColor);
            label.text = $"<b>{domainTitle}</b>   {score}   <color=#{hex}><b>{level}</b></color>";
        }

        private static Color GetDhliColor(int score)
        {
            if (score < 45) return new Color(0.68f, 0.22f, 0.22f, 1f);
            if (score < 70) return new Color(0.68f, 0.48f, 0.14f, 1f);
            return new Color(0.18f, 0.48f, 0.34f, 1f);
        }

        private void RefreshInventoryUI()
        {
            if (inventoryListParent == null || EvidenceManager.Instance == null) return;
            IReadOnlyList<EvidenceItem> items = EvidenceManager.Instance.CollectedEvidence;
            if (evidenceCountBtnText != null) evidenceCountBtnText.text = $"◆ Clues ({items.Count})";

            foreach (Transform child in inventoryListParent) Destroy(child.gameObject);

            if (items.Count == 0)
            {
                CreateText(inventoryListParent, "Empty", "No evidence collected yet.", 13, InkMuted, TextAnchor.UpperLeft, false);
                return;
            }

            foreach (EvidenceItem item in items)
            {
                EvidenceItem captured = item;
                Button btn = CreateButton(
                    inventoryListParent,
                    $"Inv_{item.id}",
                    $"•  {item.title}",
                    PaperBtn,
                    34f,
                    () =>
                    {
                        SoundManager.Instance?.Play("ui_click", 0.5f);
                        evidenceDetailText.text = $"<b>{captured.title}</b> ({captured.id})\nDomain: {captured.dhliDomain}\nSource: {captured.source}\n\n{captured.summary}";
                    },
                    InkPrimary
                );
                btn.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;
            }
        }

        private void HandlePhoneCallRequested(string speaker, string portraitKey, string body, bool allowObjection)
        {
            CloseAllModals();
            phonePanel.SetActive(true);
            AnimateModalPopIn(phonePanel);
            SyncModalLock();

            phoneSpeakerText.text = speaker;
            phoneFeedbackText.text = "";
            interrogationActive = false;
            if (phonePatienceBarObj != null) phonePatienceBarObj.SetActive(false);

            if (!string.IsNullOrEmpty(portraitKey) && portraits.TryGetValue(portraitKey, out Texture2D tex))
            {
                phonePortraitFrame.SetActive(true);
                phonePortraitImage.texture = tex;
            }
            else
            {
                phonePortraitFrame.SetActive(false);
            }

            foreach (Transform child in objectionButtonContainer) Destroy(child.gameObject);

            bool hasObj = allowObjection && EvidenceManager.Instance != null;
            if (objectionButtonContainer != null) objectionButtonContainer.gameObject.SetActive(hasObj);
            if (phoneFeedbackText != null) phoneFeedbackText.gameObject.SetActive(hasObj);
            if (phoneModalRect != null)
            {
                if (hasObj)
                {
                    // Stay below top HUD / Rumor Meter / toast band (max y = 0.86)
                    phoneModalRect.anchorMin = new Vector2(0.14f, 0.02f);
                    phoneModalRect.anchorMax = new Vector2(0.86f, 0.80f);
                }
                else
                {
                    // the same compact dialogue box as Days 2-4, at the bottom of the screen.
                    phoneModalRect.anchorMin = new Vector2(0.195f, 0.03f);
                    phoneModalRect.anchorMax = new Vector2(0.805f, 0.40f);
                }
            }
            bool big = GameSettings.LargeText;
            float rowH = hasObj ? (big ? 130f : 140f) : (big ? 130f : 120f);
            if (phoneRowRect != null) phoneRowRect.sizeDelta = new Vector2(0f, rowH);
            if (phoneBodyBoxRect != null) phoneBodyBoxRect.sizeDelta = new Vector2(0f, rowH - 4f);
            if (objectionButtonContainer != null) ((RectTransform)objectionButtonContainer).sizeDelta = new Vector2(0f, big ? 164f : 186f);

            if (hasObj)
            {
                StartInterrogationRound(1);
            }
            else
            {
                StopActiveSpeech();
                typewriterRoutine = StartCoroutine(TypeTextWithVoiceRoutine(phoneBodyText, body, portraitKey));
            }
        }

        private void StartInterrogationRound(int round)
        {
            interrogationActive = true;
            interrogationRound = round;
            interrogationTimer = InterrogationRoundSeconds;
            if (phonePatienceBarObj != null) phonePatienceBarObj.SetActive(true);
            foreach (Transform child in objectionButtonContainer) Destroy(child.gameObject);

            if (round == 1)
            {
                string q1 = "\"Whoever wrote that blog is brave. They're taking on a huge company. Why shouldn't I believe them?\"";
                StopActiveSpeech();
                typewriterRoutine = StartCoroutine(TypeTextWithVoiceRoutine(phoneBodyText, q1, "alex"));

                CreateText(objectionButtonContainer, "R1Hdr", $"<b>ROUND 1 OF {InterrogationTotalRounds}</b>  ·  Who wrote it?", 12, AccentOchre, TextAnchor.MiddleLeft, false)
                    .GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 18f);

                AddInterrogationChoice("Nobody knows who wrote it, and the site is two days old.", true,
                    "\"Two days old? No name at all? ...Okay, that is weird.\"", 2,
                    "");
                AddInterrogationChoice("You should just stop reading health blogs.", false,
                    "\"Don't lecture me. Show me facts.\"", 1,
                    "Don't brush him off. Show him where the blog comes from.");
                AddInterrogationChoice("It has thousands of shares, so there must be something to it.", false,
                    "\"Exactly! Even you agree!\"", 1,
                    "Shares aren't proof. Ask who wrote it.");
                ShuffleInterrogationChoices();
            }
            else if (round == 2)
            {
                string q2 = "\"Fine, the author is hidden. But I have a screenshot of their 2022 policy. It says they sell ALL our records!\"";
                StopActiveSpeech();
                typewriterRoutine = StartCoroutine(TypeTextWithVoiceRoutine(phoneBodyText, q2, "alex"));

                CreateText(objectionButtonContainer, "R2Hdr", $"<b>ROUND 2 OF {InterrogationTotalRounds}</b>  ·  Is it up to date?", 12, AccentOchre, TextAnchor.MiddleLeft, false)
                    .GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 18f);

                AddInterrogationChoice("That policy is old. Today's version only says some data may be shared with partners.", true,
                    "\"So my screenshot is out of date? And sharing isn't selling... huh.\"", 3,
                    "");
                AddInterrogationChoice("VitaPulse doesn't even have a privacy policy.", false,
                    "\"That's not true, I read it myself!\"", 2,
                    "The policy exists. Compare the old version with today's.");
                AddInterrogationChoice("The EU already banned VitaPulse anyway.", false,
                    "\"Wait, they banned it? Then I was right!\"", 2,
                    "The EU registry lists VitaPulse as active, not banned.");
                ShuffleInterrogationChoices();
            }
            else if (round == 3)
            {
                string q3 = "\"Section 4.2 still sounds shady to me. Prove that blog isn't real evidence.\"";
                StopActiveSpeech();
                typewriterRoutine = StartCoroutine(TypeTextWithVoiceRoutine(phoneBodyText, q3, "alex"));
                AddEvidenceButtons($"<b>ROUND 3 OF {InterrogationTotalRounds}</b>  ·  Show your evidence");
            }
            else
            {
                string q4 = "\"But why would anyone make this up? Nobody gets paid for a warning.\"";
                StopActiveSpeech();
                typewriterRoutine = StartCoroutine(TypeTextWithVoiceRoutine(phoneBodyText, q4, "alex"));
                AddEvidenceButtons("<b>ROUND 4 OF 4</b>  ·  Who makes money from the panic?");
            }
        }

        /// <summary>4 rounds when the NovaSleep ad was collected (the ad answers Alex's last question), otherwise 3.</summary>
        private static int InterrogationTotalRounds =>
            EvidenceManager.Instance != null && EvidenceManager.Instance.HasEvidence("affiliate_link") ? 4 : 3;

        private void AddEvidenceButtons(string header)
        {
            foreach (Transform child in objectionButtonContainer) Destroy(child.gameObject);
            Text objHdr = CreateText(objectionButtonContainer, "ObjHdr", header, 12, AccentBurgundy, TextAnchor.MiddleLeft, false);
            objHdr.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 18f);
            foreach (EvidenceItem item in EvidenceManager.Instance.CollectedEvidence)
            {
                EvidenceItem captured = item;
                CreateButton(objectionButtonContainer, $"Present_{item.id}", $"Show:  {item.title}", AccentBurgundy, 32f,
                    () => OnPresentEvidenceClicked(captured.id), PaperWhite);
            }
        }

        /// <summary>Puts the answer buttons of the current round in random order (header stays on top).</summary>
        private void ShuffleInterrogationChoices()
        {
            var choices = new List<Transform>();
            foreach (Transform child in objectionButtonContainer)
                if (child.name == "ChoiceBtn") choices.Add(child);
            for (int i = choices.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (choices[i], choices[j]) = (choices[j], choices[i]);
            }
            for (int i = 0; i < choices.Count; i++) choices[i].SetSiblingIndex(objectionButtonContainer.childCount - 1);
        }

        private void AddInterrogationChoice(string label, bool isCorrect, string alexReply, int nextRound, string hintText)
        {
            CreateButton(objectionButtonContainer, "ChoiceBtn", label, PaperBtn, 32f, () =>
            {
                if (isCorrect)
                {
                    Case01AudioSynth.Instance?.PlayDiscrepancyMatch();
                    PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Reliability, 6);
                    phoneFeedbackText.color = AccentSage;
                    phoneFeedbackText.text = $"<b>Good point.</b>  {alexReply}";
                    StartInterrogationRound(nextRound);
                }
                else
                {
                    SoundManager.Instance?.Play("wrong_buzz", 0.7f);
                    PersonalizationManager.Instance?.RecordMistake(DhliDomain.Reliability, 5);
                    interrogationTimer = Mathf.Max(2f, interrogationTimer - 5f);
                    phoneFeedbackText.color = AccentBurgundy;
                    phoneFeedbackText.text = $"{alexReply}  <color=#8C6D5A>(patience -5s)</color>\n<i>{hintText}</i>";
                }
            }, InkPrimary);
        }

        private void HandleInterrogationTimeout()
        {
            interrogationActive = false;
            SoundManager.Instance?.Play("wrong_buzz", 0.8f);
            foreach (Transform child in objectionButtonContainer) Destroy(child.gameObject);
            StopActiveSpeech();
            phoneBodyText.text = "\"Look, I don't have all day. People need to see this.\"";
            phoneFeedbackText.color = AccentBurgundy;
            phoneFeedbackText.text = "<b>Alex hung up.</b> Call him back to try again.";

            CreateButton(objectionButtonContainer, "RedialBtn", $"Call Alex back  (round {interrogationRound} of {InterrogationTotalRounds})", AccentBurgundy, 38f, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.6f);
                StartInterrogationRound(interrogationRound);
            }, PaperWhite);
        }

        /// <summary>
        /// Comfortable reading speed with gentle character voice blips + click-to-skip support.
        /// </summary>
        private IEnumerator TypeTextWithVoiceRoutine(Text target, string fullText, string voiceKey)
        {
            currentFullDialogue = fullText;
            isTypingDialogue = (target == phoneBodyText);
            if (isTypingDialogue && phoneSkipHintText != null) phoneSkipHintText.gameObject.SetActive(true);

            target.text = "";
            int spokenCounter = 0;
            for (int i = 0; i < fullText.Length; i++)
            {
                char ch = fullText[i];
                target.text += ch;
                if (!char.IsWhiteSpace(ch) && ch != '.' && ch != ',' && ch != '"' && ch != '!' && ch != '?')
                {
                    spokenCounter++;
                    if (spokenCounter % 3 == 1)
                    {
                        SoundManager.Instance?.PlayVoiceBlip(voiceKey, 0.34f);
                    }
                }

                float wait = (ch == '.' || ch == '!' || ch == '?') ? 0.15f
                           : (ch == ',' || ch == ';') ? 0.08f
                           : 0.036f;
                yield return new WaitForSeconds(wait);
            }

            isTypingDialogue = false;
            if (phoneSkipHintText != null) phoneSkipHintText.gameObject.SetActive(false);
        }

        private void CompleteTypewriterImmediately()
        {
            if (!isTypingDialogue) return;
            StopActiveSpeech();
            if (phoneBodyText != null) phoneBodyText.text = currentFullDialogue;
            SoundManager.Instance?.Play("ui_click", 0.35f);
        }

        private void OnPresentEvidenceClicked(string evidenceId)
        {
            if (MissionManager.Instance == null) return;
            bool success = MissionManager.Instance.TrySubmitObjection(evidenceId, out string response, out string hint);
            if (success)
            {
                interrogationActive = false;
                if (phonePatienceBarObj != null) phonePatienceBarObj.SetActive(false);
                StopActiveSpeech();
                typewriterRoutine = StartCoroutine(TypeTextWithVoiceRoutine(phoneBodyText, response, "alex"));
                phoneFeedbackText.color = AccentSage;
                phoneFeedbackText.text = "<b>That did it.</b> Alex has to admit the blog isn't proof.";
                foreach (Transform child in objectionButtonContainer) Destroy(child.gameObject);
                objectionButtonContainer.gameObject.SetActive(false);
                if (phoneModalRect != null) LayoutRebuilder.ForceRebuildLayoutImmediate(phoneModalRect);
            }
            else if (MissionManager.Instance.LastObjectionAdvancedRound)
            {
                interrogationRound = 4;
                interrogationTimer = InterrogationRoundSeconds;
                AddEvidenceButtons("<b>ROUND 4 OF 4</b>  ·  Who makes money from the panic?");
                StopActiveSpeech();
                typewriterRoutine = StartCoroutine(TypeTextWithVoiceRoutine(phoneBodyText, response, "alex"));
                phoneFeedbackText.color = AccentSage;
                phoneFeedbackText.text = "<b>He's listening.</b> One more question.";
            }
            else
            {
                interrogationTimer = Mathf.Max(2f, interrogationTimer - 5f);
                phoneFeedbackText.color = AccentBurgundy;
                phoneFeedbackText.text = $"{response}  <color=#8C6D5A>(patience -5s)</color>\n<i>{hint}</i>";
            }
        }

        private void HandleCampaignRumorChanged(float _, float __, string ___)
        {
            RefreshRumorMeterPill();
        }

        private void HandleCampaignActiveDayChanged(int _)
        {
            RefreshRumorMeterPill();
            RefreshObjectiveDisplay();
        }

        private void RefreshRumorMeterPill()
        {
            if (rumorMeterPillObj == null) return;
            bool wsOpen = Case01DesktopOS.Instance != null && Case01DesktopOS.Instance.IsOpen;
            var cs = CampaignStateManager.Instance;
            bool show = !wsOpen && cs != null && cs.IsRumorMeterEnabled;
            if (rumorMeterPillObj.activeSelf != show) rumorMeterPillObj.SetActive(show);
            if (!show) return;

            float rm = Mathf.Clamp(cs.RumorMeter, 0f, 100f);
            int rmInt = Mathf.RoundToInt(rm);
            Color barCol = rm >= 65f
                ? new Color(0.86f, 0.28f, 0.28f, 1f)
                : (rm >= 35f ? new Color(0.92f, 0.72f, 0.24f, 1f) : new Color(0.28f, 0.74f, 0.50f, 1f));

            if (rumorMeterFillImg != null)
            {
                rumorMeterFillImg.rectTransform.anchorMax = new Vector2(Mathf.Max(0.03f, rm / 100f), 1f);
                rumorMeterFillImg.color = barCol;
            }
            if (rumorMeterValueText != null)
            {
                rumorMeterValueText.text = $"{rmInt}%";
                rumorMeterValueText.color = barCol;
            }
            if (rumorMeterBorder != null)
            {
                rumorMeterBorder.effectColor = new Color(barCol.r, barCol.g, barCol.b, 0.55f);
            }
        }

        private void OpenCase01CompleteModal()
        {
            CloseAllModals();
            if (caseCompletePanel == null) return;

            if (caseCompletePortrait != null && portraits.TryGetValue("alex", out Texture2D alexTex))
            {
                caseCompletePortrait.texture = alexTex;
            }

            if (caseCompleteSummaryText != null && PersonalizationManager.Instance != null)
            {
                var pm = PersonalizationManager.Instance;
                var sm = Case01ShiftManager.Instance;
                string relHex = ColorUtility.ToHtmlStringRGB(GetDhliColor(pm.reliabilityScore));
                string privHex = ColorUtility.ToHtmlStringRGB(GetDhliColor(pm.privacyScore));
                string navHex = ColorUtility.ToHtmlStringRGB(GetDhliColor(pm.navigationScore));
                string rank = pm.GetInvestigatorRank(EvidenceManager.Instance != null ? EvidenceManager.Instance.CollectedEvidence.Count : 4);
                string grade = sm != null ? sm.ComputeGrade() : "A";
                string shiftReceipt = sm != null
                    ? $"<b>SHIFT PERFORMANCE RECEIPT — GRADE:  <color=#1F6B4E>{grade}</color></b>\n" +
                      $"Files Audited: <b>{sm.FilesAuditedCount}/9</b>  •  Citations: <b>{sm.TotalCitationsIssued}</b>  •  Pop-ups Blocked: <b>{sm.MalwareBlockedCount}</b>  •  Purged: <b>{sm.MalwarePurgedCount}</b>\n\n"
                    : "";

                caseCompleteSummaryText.text =
                    shiftReceipt +
                    "<b>Alex Moretti's Takeaway:</b> <i>\"Okay... maybe a blog agreeing with my suspicions isn't proof on its own. " +
                    "Glad you pinned Section 4.2 — we need to know who those third-party partners really are!\"</i>\n\n" +
                    $"<b>INVESTIGATOR RANK:  <color=#7D2629>{rank.ToUpper()}</color></b>   •   Mode: <b>{pm.GetAssignedModeLabel()}</b>\n" +
                    $"•  Reliability: <b><color=#{relHex}>{pm.reliabilityScore}/100 [{PersonalizationManager.GetLevelLabel(pm.reliabilityScore)}]</color></b>   " +
                    $"•  Privacy: <b><color=#{privHex}>{pm.privacyScore}/100</color></b>   " +
                    $"•  Navigation: <b><color=#{navHex}>{pm.navigationScore}/100</color></b>\n" +
                    "<color=#2B5E4D><i>Tomorrow: Sofia Romano needs your help.</i></color>";
            }

            if (modalBackdrop != null) modalBackdrop.SetActive(true);
            caseCompletePanel.SetActive(true);
            AnimateModalPopIn(caseCompletePanel);
            SyncModalLock();
        }

        public void TriggerObjectionSplash(string bannerText)
        {
            if (objectionSplashPanel == null) return;
            // One OBJECTION! for the whole week: same stamp, same sound, same volume (Days 1-4).
            SoundManager.Instance?.Play("objection_sting", 0.9f);
            if (objectionSplashRoutine != null) StopCoroutine(objectionSplashRoutine);
            objectionSplashRoutine = StartCoroutine(ObjectionSplashRoutine(string.IsNullOrEmpty(bannerText) ? "OBJECTION!" : bannerText));
        }

        private IEnumerator ObjectionSplashRoutine(string bannerText)
        {
            objectionSplashText.text = bannerText;
            objectionSplashPanel.SetActive(true);
            objectionSplashRect.localRotation = Quaternion.Euler(0f, 0f, -3f);
            if (objectionSplashGroup != null) objectionSplashGroup.alpha = 1f;

            float elapsed = 0f;
            const float total = 1.15f;
            while (elapsed < total)
            {
                elapsed += Time.unscaledDeltaTime;
                float slamT = Mathf.Clamp01(elapsed / 0.14f);
                float ease = 1f - Mathf.Pow(1f - slamT, 3f);
                float scale = Mathf.Lerp(1.85f, 1.0f, ease);
                objectionSplashRect.localScale = new Vector3(scale, scale, 1f);

                objectionSplashRect.anchoredPosition = (elapsed >= 0.12f && elapsed < 0.28f)
                    ? new Vector2(UnityEngine.Random.Range(-6f, 6f), UnityEngine.Random.Range(-4f, 4f))
                    : Vector2.zero;

                if (objectionSplashGroup != null && elapsed > 0.85f)
                {
                    objectionSplashGroup.alpha = Mathf.Clamp01(1f - (elapsed - 0.85f) / 0.30f);
                }
                yield return null;
            }

            objectionSplashPanel.SetActive(false);
            objectionSplashRoutine = null;
        }

        // === INTERACTIVE TWO-PAGE OPEN BOOK READER ===
        private void OpenBookReader(string bookKey)
        {
            OpenBookReader(bookKey, 0, null, null);
        }

        public void OpenBookReader(string bookKey, int startSpread = 0, Action onClosed = null, string closeButtonLabel = null)
        {
            onBookClosedCallback = null;
            CloseAllModals();
            onBookClosedCallback = onClosed;

            if (bookCloseBtnText != null)
            {
                bookCloseBtnText.text = string.IsNullOrEmpty(closeButtonLabel) ? "Close Book" : closeButtonLabel;
            }

            switch (bookKey)
            {
                case "manual":
                    bookTitleBanner.text = "INVESTIGATION MANUAL";
                    bookCoverBorder.color = new Color(0.11f, 0.16f, 0.25f, 0.99f);
                    activeBookSpreads = new[]
                    {
                        new BookSpread {
                            leftPage = "<b>Rule 1: Who Wrote It?</b>\n\nBefore you trust a health claim, ask three things: who said it, what's the proof, and is it up to date?\n\nTrust named doctors and official health offices. If the author is anonymous, or the website is less than a month old, it's <b>UNVERIFIED</b>.",
                            rightPage = "<b>Rule 2: Is It Up to Date?</b>\n\nHealth advice and app policies change over time, so always check the date.\n\nAn old screenshot can't tell you what an app does today. Only the current version counts.",
                            stickyNote = "Ferretti:\n\"The other books on this shelf are worth a look too.\""
                        },
                        new BookSpread {
                            leftPage = "<b>Rule 3: Is Someone Selling Something?</b>\n\nSome posts look like honest advice but are really ads.\n\nWatch for secret discount codes, hidden shop links and miracle cures. If an ad isn't clearly labeled, it's a <b>MISLEADING AD</b>. Ads that say they're paid are fine.",
                            rightPage = "<b>The Three Stamps</b>\n\n<b><color=#156B3D>VERIFIED</color></b>\nA real expert, up to date, nothing hidden.\n\n<b><color=#8A560B>UNVERIFIED</color></b>\nUnknown author, brand-new site, or old information.\n\n<b><color=#8C1D24>MISLEADING AD</color></b>\nA hidden ad or a miracle cure.",
                            stickyNote = ""
                        },
                        new BookSpread {
                            leftPage = "<b>Health Literacy</b>\n\nBeing good with phones isn't the same as judging health information.\n\nSomeone can search the web all day and still fall for a fake blog, or give an app far too many permissions.",
                            rightPage = "<b>Be Fair</b>\n\nProving a blog wrong doesn't prove the company is perfect.\n\nIn your reports, keep what you know apart from what you still don't know.",
                            stickyNote = ""
                        }
                    };
                    // Pages added during the week: the manual grows with the rules you learn.
                    int manualDay = CampaignStateManager.Instance != null ? CampaignStateManager.Instance.ActiveDay : 0;
                    int minDayForSpread = startSpread >= 5 ? 3 : (startSpread >= 4 ? 2 : (startSpread >= 3 ? 1 : 0));
                    if (manualDay < minDayForSpread) manualDay = minDayForSpread;
                    var manualSpreads = new System.Collections.Generic.List<BookSpread>(activeBookSpreads);
                    if (manualDay >= 1)
                        manualSpreads.Add(new BookSpread {
                            leftPage = "<b>Rule 4: Is It the Real Address?</b>\n\nCheck the padlock and the certificate, and read the address letter by letter.\n\nLook-alike sites swap a letter (vitalpulse, v1tapulse) or use a cheap ending like .biz.\n\n<b>Rule 5: Where Is the Trial?</b>\nA real clinical study has a registry ID you can look up.",
                            rightPage = "<b>Rule 6: Sharing Is Not Selling</b>\n\n\"We may share data with partners\" is a vague promise and a fair question to ask.\n\nIt is not proof that an app sells everyone's medical records. Keep what you know apart from what you suspect.",
                            stickyNote = ""
                        });
                    if (manualDay >= 2)
                        manualSpreads.Add(new BookSpread {
                            leftPage = "<b>Rule 7: Popularity Is Not Proof</b>\n\nViews, likes and shares measure attention, not medical evidence. Engagement can be bought: check for new accounts, missing profile photos and copy-paste comments.\n<size=11><i>EU consumer-protection rules; Vosoughi et al., Science, 2018</i></size>\n\n<b>Rule 10: Ads in Search Results</b>\nThe top results can be paid ads. Look for \"Sponsored\".",
                            rightPage = "<b>Rule 8: Only the Permissions a Feature Needs</b>\n\nAn app may only ask for the data its stated feature really needs.\n\nA personal health diary needs the health records you choose to add — not your contacts, location all day, or microphone.\n<size=11><i>GDPR Article 5 (data minimisation) & Article 13</i></size>",
                            stickyNote = "Reminder · Rule #3:\nA paid post that isn't disclosed is a hidden advertisement."
                        });
                    if (manualDay >= 3)
                        manualSpreads.Add(new BookSpread {
                            leftPage = "<b>Rule 9: The Official Directory & Medical Claims</b>\n\nReach an official portal through the MDHA Official Directory, not through a link someone sent you.\n\nAn app claiming to detect disease is a medical device and needs a conformity assessment and CE mark.\n<size=11><i>EU MDR 2017/745; Wineburg & McGrew, 2019</i></size>",
                            rightPage = "<b>Rule 11: Check Before You Forward</b>\n\nBefore passing a message on, look at who sent it first.\n\nFollow \"Forwarded from\" back to the start. If nobody can be found at the start, don't send it on.",
                            stickyNote = "Reminder · Rule #4:\nRead the address letter by letter and click the padlock."
                        });
                    activeBookSpreads = manualSpreads.ToArray();
                    break;

                case "myths":
                    bookTitleBanner.text = "101 VIRAL HEALTH MYTHS — FIELD GUIDE";
                    bookCoverBorder.color = new Color(0.20f, 0.12f, 0.13f, 0.99f);
                    activeBookSpreads = new[]
                    {
                        new BookSpread {
                            leftPage = "<b>Myth: Millions of views means it's true</b>\n\nSocial media rewards shocking headlines and emotional stories, not accuracy.\n\nLots of views only means lots of <b>attention</b>. It says nothing about whether something works.",
                            rightPage = "<b>Spotting sponsored content</b>\n\nInfluencers often share glowing stories while being paid to promote something.\n\nCheck for shop links, discount codes and ad labels before you trust a review.",
                            stickyNote = "Tip added to your computer:\n\"Watch for discount codes. They often mean a hidden ad.\""
                        },
                        new BookSpread {
                            leftPage = "<b>Myth: Doctors don't want you to know this</b>\n\nHeadlines like this play on distrust. They tell readers what they already suspect, so it feels true.",
                            rightPage = "<b>WHAT TO DO INSTEAD</b>\n\nAsk: 'What transparent evidence supports this claim?'\n\nSkeptical researchers respond best to verifiable facts, never blind appeals to authority.",
                            stickyNote = "Coffee-stained Sticky Note:\n'No, drinking warm lemon water at 3 AM still does not cure everything. — Dr. Rossi'"
                        }
                    };
                    break;

                case "privacy":
                    bookTitleBanner.text = "DIGITAL PRIVACY 101 — HEALTH APPS";
                    bookCoverBorder.color = new Color(0.10f, 0.19f, 0.16f, 0.99f);
                    activeBookSpreads = new[]
                    {
                        new BookSpread {
                            leftPage = "<b>THE PRINCIPLE OF DATA MINIMIZATION</b>\n\nBefore tapping 'Allow All' on a health app, ask one simple question:\n\n<i>Does this app's stated feature genuinely require this permission to work?</i>",
                            rightPage = "<b>Example: a health diary app</b>\n\nIt needs: the notes you type in.\nIt doesn't need: your contacts, your exact location all day, or your microphone.\n\nOnly allow what the app really needs.",
                            stickyNote = "Tip added to your computer:\n\"Vague data sharing is a red flag, but it isn't proof that data is being sold.\""
                        },
                        new BookSpread {
                            leftPage = "<b>READING PRIVACY POLICIES</b>\n\nWatch for vague phrases like:\n<i>'Some information may be shared with third-party partners.'</i>\n\nVague wording is a real privacy red flag—even if it doesn't automatically prove illegal data sales.",
                            rightPage = "<b>OFFICIAL HEALTH PORTALS</b>\n\nAlways verify hospital or public-health URLs against a trusted directory before logging in or trusting 'Official Approval' screenshots.",
                            stickyNote = ""
                        }
                    };
                    break;

                default:
                    bookTitleBanner.text = "DETECTIVE'S ESPRESSO & SURVIVAL GUIDE";
                    bookCoverBorder.color = new Color(0.20f, 0.15f, 0.11f, 0.99f);
                    activeBookSpreads = new[]
                    {
                        new BookSpread {
                            leftPage = "<b>Office survival, rule 1</b>\n\nNever read a 40-page privacy policy before your second espresso.\n\nSide effects include tapping 'Allow All' on everything.",
                            rightPage = "<b>Office survival, rule 2</b>\n\nWhen someone calls shouting that a blog 'proves everything', stay calm, make a coffee, and check:\n\n<b>Who said it, what's the proof, and is it current?</b>",
                            stickyNote = "Hidden Sticky Note:\n'PS: Someone hid the good espresso beans in Drawer B-03... never mind, it's just blank forms again.'"
                        },
                        new BookSpread {
                            leftPage = "<b>WHY HEALTH LITERACY MATTERS</b>\n\nIn a world full of viral health apps, empowering people to evaluate sources, protect privacy, and navigate official portals saves real lives.",
                            rightPage = "<b>POLIMI eHEALTH OFFICE MOTTO</b>\n\n<i>'The truth isn't always hidden. Sometimes, we just need to know how to look for it.'</i>",
                            stickyNote = ""
                        }
                    };
                    break;
            }

            activeSpreadIndex = activeBookSpreads != null && activeBookSpreads.Length > 0
                ? Mathf.Clamp(startSpread, 0, activeBookSpreads.Length - 1)
                : 0;
            bookModalPanel.SetActive(true);
            AnimateModalPopIn(bookModalPanel);
            SyncModalLock();
            RefreshBookSpread();

            // Bookcase Research Bonus: reading optional reference books awards +5 DHLI & unlocks a PC Audit sticky note!
            if ((bookKey == "myths" || bookKey == "privacy") && bonusBooksRead.Add(bookKey))
            {
                DhliDomain dom = bookKey == "myths" ? DhliDomain.Reliability : DhliDomain.Privacy;
                PersonalizationManager.Instance?.RecordCorrectAction(dom, 5);
                WorldSpaceMonitorOS.Instance?.UnlockBookcaseBonusNote(bookKey);
                ShowToast(bookKey == "myths"
                    ? "★ Bookcase Research Bonus (+5 Reliability)! Detective Sticky Note added to your PC Audit desk."
                    : "★ Bookcase Research Bonus (+5 Privacy)! Policy 4.2 Sticky Note added to your PC Audit desk.");
            }
        }

        private static void EnhanceAlexEnvelopeClickability()
        {
            // 3D office now provides sculpted upright filing folders + dedicated VP_Drawer2 camera;
            // keep sculpted envelope transform untouched so 3D office art stays 100% aligned.
        }

        /// <summary>
        /// Case 01 Runtime Polish for the 3D office's MainMenuOverlay (zero edits to the 3D office's Scripts/Office/):
        /// 1. Fixes the overflowing VolSlider Fill RectTransform bug cleanly (sleek rounded burgundy bar + knob).
        /// 2. Adds cinematic warm vignette backdrop, soft drop shadows & rounded corners to all menu cards/buttons.
        /// </summary>
        private void PolishMainMenuOverlay()
        {
            GameObject menuCanvas = GameObject.Find("MainMenu_Overlay_Canvas");
            if (menuCanvas == null) return;

            Transform blocker = menuCanvas.transform.Find("TransparentBlocker");
            if (blocker != null)
            {
                // Replace flat gray tint with a rich cinematic left-to-right warm vignette gradient!
                Image bImg = blocker.GetComponent<Image>();
                if (bImg != null) bImg.color = new Color(0.06f, 0.05f, 0.04f, 0.01f);

                GameObject vigGo = new GameObject("CinematicVignette");
                vigGo.transform.SetParent(blocker, false);
                vigGo.transform.SetAsFirstSibling();
                SetFill(vigGo.AddComponent<RectTransform>(), 0f, 0f);
                RawImage vigRaw = vigGo.AddComponent<RawImage>();
                vigRaw.texture = CreateMenuVignetteTexture();
                vigRaw.raycastTarget = false;
            }

            // Round & add soft drop shadows to all 3 Main Menu cards
            foreach (string cardName in new[] { "MainMenuDossierCard", "SettingsDossierCard", "ControlsDossierCard" })
            {
                Transform cardTf = blocker != null ? blocker.Find(cardName) : null;
                if (cardTf == null) continue;

                Image cardImg = cardTf.GetComponent<Image>();
                if (cardImg != null && roundedSprite != null)
                {
                    cardImg.sprite = roundedSprite;
                    cardImg.type = Image.Type.Sliced;
                    cardImg.pixelsPerUnitMultiplier = 2f;
                    cardImg.color = new Color(0.93f, 0.90f, 0.84f, 0.96f); // Warm, airy editorial parchment
                }

                Shadow sh = cardTf.gameObject.GetComponent<Shadow>() ?? cardTf.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0.05f, 0.03f, 0.02f, 0.38f);
                sh.effectDistance = new Vector2(8f, -10f);

                // Round all buttons inside each card cleanly
                foreach (Button btn in cardTf.GetComponentsInChildren<Button>(true))
                {
                    Image bImg = btn.GetComponent<Image>();
                    if (bImg != null && pillSprite != null)
                    {
                        bImg.sprite = pillSprite;
                        bImg.type = Image.Type.Sliced;
                        bImg.pixelsPerUnitMultiplier = 2f;
                    }
                }
            }

            // Hide unnecessary filler tip/footer text lines on Main Menu, Settings & Controls cards
            foreach (string fillerPath in new[]
            {
                "ControlsDossierCard/ControlsCol/CTip",
                "SettingsDossierCard/SettingsCol/SNote",
                "MainMenuDossierCard/MenuCol/Footer"
            })
            {
                Transform fillerTf = blocker != null ? blocker.Find(fillerPath) : null;
                if (fillerTf != null) fillerTf.gameObject.SetActive(false);
            }

            // Fix the overflowing green VolSlider Fill bar cleanly!
            Transform volSliderTf = blocker != null ? blocker.Find("SettingsDossierCard/SettingsCol/VolSlider") : null;
            if (volSliderTf != null)
            {
                Slider sl = volSliderTf.GetComponent<Slider>();
                Transform bgTf = volSliderTf.Find("Bg");
                if (bgTf != null)
                {
                    Image bgImg = bgTf.GetComponent<Image>();
                    if (bgImg != null)
                    {
                        bgImg.color = new Color(0.78f, 0.73f, 0.65f, 1f);
                        if (pillSprite != null) { bgImg.sprite = pillSprite; bgImg.type = Image.Type.Sliced; bgImg.pixelsPerUnitMultiplier = 2f; }
                    }
                }

                Transform fillTf = volSliderTf.Find("FillArea/Fill");
                if (fillTf != null)
                {
                    RectTransform fRt = fillTf.GetComponent<RectTransform>();
                    fRt.anchorMin = Vector2.zero;
                    fRt.anchorMax = Vector2.one;
                    fRt.offsetMin = Vector2.zero;
                    fRt.offsetMax = Vector2.zero;
                    fRt.sizeDelta = Vector2.zero;

                    Image fImg = fillTf.GetComponent<Image>();
                    if (fImg != null)
                    {
                        fImg.color = AccentBurgundy; // Refined burgundy ink instead of overflowing green!
                        if (pillSprite != null) { fImg.sprite = pillSprite; fImg.type = Image.Type.Sliced; fImg.pixelsPerUnitMultiplier = 2f; }
                    }
                }

                Transform handleTf = volSliderTf.Find("HandleArea/Handle");
                if (handleTf != null)
                {
                    RectTransform hRt = handleTf.GetComponent<RectTransform>();
                    hRt.sizeDelta = new Vector2(18f, 18f);
                    Image hImg = handleTf.GetComponent<Image>();
                    if (hImg != null)
                    {
                        hImg.color = InkPrimary;
                        if (roundedSprite != null) { hImg.sprite = roundedSprite; hImg.type = Image.Type.Sliced; hImg.pixelsPerUnitMultiplier = 2.5f; }
                    }
                }

                // Ensure Master Volume % label is crisp & synced with SoundManager too
                Transform volLblTf = blocker.Find("SettingsDossierCard/SettingsCol/VolLbl");
                Text volLbl = volLblTf != null ? volLblTf.GetComponent<Text>() : null;
                if (volLbl != null)
                {
                    volLbl.fontSize = 15;
                    volLbl.color = InkPrimary;
                    volLbl.text = $"Master Volume:  <b>{Mathf.RoundToInt(AudioListener.volume * 100f)}%</b>";
                }

                // Force Slider to recompute fill & handle geometry immediately
                if (sl != null)
                {
                    sl.onValueChanged.AddListener(v =>
                    {
                        SoundManager.Instance?.SetMasterVolume(v);
                        if (volLbl != null) volLbl.text = $"Master Volume:  <b>{Mathf.RoundToInt(v * 100f)}%</b>";
                    });
                    float cur = sl.value;
                    sl.SetValueWithoutNotify(cur > 0.5f ? cur - 0.001f : cur + 0.001f);
                    sl.SetValueWithoutNotify(cur);
                }
            }
        }

        private static Texture2D CreateMenuVignetteTexture()
        {
            const int w = 256, h = 144;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            for (int y = 0; y < h; y++)
            {
                float ny = (y / (float)(h - 1)) * 2f - 1f;
                for (int x = 0; x < w; x++)
                {
                    float fx = x / (float)(w - 1);
                    float nx = fx * 2f - 1f;
                    // Smooth warm left-side cinema scrim + gentle edge vignette so 3D office glows cleanly on the right
                    float leftScrim = Mathf.SmoothStep(0.58f, 0.06f, fx * 1.35f);
                    float edgeVig = Mathf.Clamp01((nx * nx * 0.45f + ny * ny * 0.65f) - 0.30f) * 0.42f;
                    float alpha = Mathf.Clamp01(leftScrim + edgeVig);
                    tex.SetPixel(x, y, new Color(0.08f, 0.065f, 0.055f, alpha));
                }
            }
            tex.Apply();
            return tex;
        }

        private void RefreshBookSpread()
        {
            if (activeBookSpreads == null || activeBookSpreads.Length == 0) return;
            BookSpread sp = activeBookSpreads[activeSpreadIndex];
            bookLeftPageText.text = sp.leftPage;
            bookRightPageText.text = sp.rightPage;
            int leftNum = activeSpreadIndex * 2 + 1;
            int rightNum = activeSpreadIndex * 2 + 2;
            if (bookLeftPageNumText != null) bookLeftPageNumText.text = $"—  {leftNum}  —";
            if (bookRightPageNumText != null) bookRightPageNumText.text = $"—  {rightNum}  —";
            bookPageCounterText.text = $"Pages {leftNum}–{rightNum}  /  {activeBookSpreads.Length * 2}";
            bookPrevBtn.interactable = activeSpreadIndex > 0;
            bookNextBtn.interactable = activeSpreadIndex < activeBookSpreads.Length - 1;

            bool hasSticky = !string.IsNullOrEmpty(sp.stickyNote);
            stickyNoteObj.SetActive(hasSticky);
            if (hasSticky) stickyNoteText.text = sp.stickyNote;

            // The sticky note sits on the lower part of the right page: keep the page text above it, and let
            // both page texts shrink a little when needed (large text setting / long pages) instead of overlapping.
            if (bookRightPageText != null)
            {
                RectTransform rp = bookRightPageText.rectTransform;
                rp.offsetMin = new Vector2(rp.offsetMin.x, hasSticky ? 176f : 40f);
                bookRightPageText.resizeTextForBestFit = true;
                bookRightPageText.resizeTextMaxSize = 17;
                bookRightPageText.resizeTextMinSize = 11;
                bookRightPageText.verticalOverflow = VerticalWrapMode.Truncate;
            }
            if (bookLeftPageText != null)
            {
                bookLeftPageText.resizeTextForBestFit = true;
                bookLeftPageText.resizeTextMaxSize = bookLeftPageText.fontSize;
                bookLeftPageText.resizeTextMinSize = 11;
                bookLeftPageText.verticalOverflow = VerticalWrapMode.Truncate;
            }
            if (stickyNoteText != null)
            {
                stickyNoteText.resizeTextForBestFit = true;
                stickyNoteText.resizeTextMaxSize = 13;
                stickyNoteText.resizeTextMinSize = 9;
            }
        }

        /// <summary>
        /// Runtime-only aesthetic polish for the 3D Bookshelf & Books (zero edits to 3D office scripts or scene assets!):
        /// - Rounded-shading cloth/leather texture on book spines & covers
        /// - Stacked-paper edge texture on page blocks
        /// - Real metallic antique-gold sheen on spine bands
        /// - Warm walnut wood grain on bookcase shelves
        /// </summary>
        private static void PolishBookshelfVisuals()
        {
            Texture2D clothTex = CreateBookClothTexture();
            Texture2D pagesTex = CreateBookPagesTexture();
            Texture2D woodTex = CreateWalnutWoodTexture();

            Renderer[] allRenderers = FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            foreach (Renderer r in allRenderers)
            {
                if (r == null || r.sharedMaterial == null) continue;
                if (r is SpriteRenderer) continue;

                string n = r.gameObject.name;
                // Never touch text/label/canvas renderers!
                if (n.IndexOf("Text", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Label", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("TMP", StringComparison.OrdinalIgnoreCase) >= 0)
                    continue;

                bool isBand = n.IndexOf("Band", StringComparison.OrdinalIgnoreCase) >= 0;
                bool isPages = n.IndexOf("Page", StringComparison.OrdinalIgnoreCase) >= 0;
                bool isBook = n.IndexOf("Book", StringComparison.OrdinalIgnoreCase) >= 0 ||
                              n.IndexOf("Binder", StringComparison.OrdinalIgnoreCase) >= 0 ||
                              n.IndexOf("Vol", StringComparison.OrdinalIgnoreCase) >= 0;
                bool isBookcaseWood = (n.IndexOf("Bookcase", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                       n.IndexOf("Bookshelf", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                       n.IndexOf("Shelf", StringComparison.OrdinalIgnoreCase) >= 0) && !isBook;

                if (isBook && isBand)
                {
                    Material inst = r.material;
                    if (inst.HasProperty("_Metallic")) inst.SetFloat("_Metallic", 0.78f);
                    if (inst.HasProperty("_Smoothness")) inst.SetFloat("_Smoothness", 0.64f);
                }
                else if (isBook && isPages)
                {
                    Material inst = r.material;
                    ApplyRuntimeTexture(inst, pagesTex, new Vector2(1f, 2f));
                    if (inst.HasProperty("_Smoothness")) inst.SetFloat("_Smoothness", 0.08f);
                }
                else if (isBook)
                {
                    Material inst = r.material;
                    ApplyRuntimeTexture(inst, clothTex, new Vector2(1f, 1f));
                    if (inst.HasProperty("_Smoothness")) inst.SetFloat("_Smoothness", 0.22f);
                    if (inst.HasProperty("_Metallic")) inst.SetFloat("_Metallic", 0.04f);
                }
                else if (isBookcaseWood)
                {
                    Material inst = r.material;
                    ApplyRuntimeTexture(inst, woodTex, new Vector2(2f, 2f));
                    if (inst.HasProperty("_Smoothness")) inst.SetFloat("_Smoothness", 0.30f);
                }
            }
        }

        private static void ApplyRuntimeTexture(Material mat, Texture2D tex, Vector2 tiling)
        {
            if (mat == null || tex == null) return;
            mat.mainTexture = tex;
            mat.mainTextureScale = tiling;
            if (mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", tex);
                mat.SetTextureScale("_BaseMap", tiling);
            }
        }

        private static Texture2D CreateBookClothTexture()
        {
            const int s = 128;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < s; y++)
            {
                float ny = (float)y / (s - 1);
                float endWear = (ny < 0.06f || ny > 0.94f) ? -0.06f : 0f;
                for (int x = 0; x < s; x++)
                {
                    float nx = (float)x / (s - 1);
                    // Subtle cylindrical spine shading (darker left/right edges, soft center highlight!)
                    float distCenter = Mathf.Abs(nx - 0.5f) * 2f;
                    float curveShade = 0.08f - distCenter * distCenter * 0.22f;
                    // Tactile woven leather/buckram grain
                    float weave = ((x % 2 == 0) ? 0.025f : -0.020f) + ((y % 3 == 0) ? 0.022f : -0.016f);
                    float grain = (Mathf.PerlinNoise(x * 0.28f, y * 0.28f) - 0.5f) * 0.10f;
                    float v = Mathf.Clamp(0.92f + curveShade + weave + grain + endWear, 0.58f, 1.0f);
                    tex.SetPixel(x, y, new Color(v, v * 0.99f, v * 0.97f, 1f));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateBookPagesTexture()
        {
            const int s = 64;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    // Fine stacked paper sheet lines
                    float sheet = (x % 3 == 0) ? -0.09f : ((x % 3 == 1) ? 0.02f : -0.02f);
                    float warm = 0.94f + sheet + (Mathf.PerlinNoise(x * 0.4f, y * 0.15f) - 0.5f) * 0.05f;
                    tex.SetPixel(x, y, new Color(Mathf.Clamp01(warm), Mathf.Clamp01(warm * 0.97f), Mathf.Clamp01(warm * 0.91f), 1f));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateWalnutWoodTexture()
        {
            const int s = 128;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.04f, y * 0.22f);
                    float ring = Mathf.Sin((y * 0.18f + n * 6.5f)) * 0.07f;
                    float v = Mathf.Clamp(0.88f + ring + (n - 0.5f) * 0.14f, 0.65f, 1.0f);
                    tex.SetPixel(x, y, new Color(v, v * 0.96f, v * 0.92f, 1f));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateOpenBookPageTexture(bool isLeftPage)
        {
            const int w = 256, h = 320;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color paperBase = new Color(0.962f, 0.938f, 0.882f, 1f);
            Color gutterDark = new Color(0.68f, 0.62f, 0.52f, 1f);
            Color edgeStack = new Color(0.84f, 0.79f, 0.70f, 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float fx = x / (float)(w - 1);
                    float grain = (((x * 29 + y * 13) % 17) - 8) * 0.0014f;
                    Color c = new Color(paperBase.r + grain, paperBase.g + grain, paperBase.b + grain, 1f);

                    // Curved center-spine gutter shadow (right side of left page, left side of right page!)
                    float distFromSpine = isLeftPage ? (1f - fx) : fx;
                    if (distFromSpine < 0.14f)
                    {
                        float t = 1f - (distFromSpine / 0.14f);
                        c = Color.Lerp(c, gutterDark, t * t * 0.58f);
                    }

                    // Layered physical page-stack stripes along outer fore-edge!
                    int distFromOuter = isLeftPage ? x : (w - 1 - x);
                    if (distFromOuter < 10)
                    {
                        c = (distFromOuter % 2 == 0) ? edgeStack : Color.Lerp(paperBase, edgeStack, 0.45f);
                    }

                    // Subtle top & bottom page edge shadow
                    if (y < 4 || y > h - 5) c = Color.Lerp(c, gutterDark, 0.18f);

                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private void SyncDeskClipboardVisualToLegalPad()
        {
            if (ClipboardPickupAnimator.Instance == null) return;
            deskClipboard3D = ClipboardPickupAnimator.Instance.gameObject;
            Transform root = deskClipboard3D.transform;

            Transform paperMesh = root.Find("LogPaper");
            if (paperMesh != null)
            {
                Renderer rend = paperMesh.GetComponent<Renderer>();
                if (rend != null)
                {
                    // Warm cream parchment matching DailyBriefClipboard
                    rend.material.color = new Color(0.965f, 0.940f, 0.880f, 1f);
                }
            }

            Transform worldCanvasTf = root.Find("ClipboardPaperTextCanvas");
            if (worldCanvasTf == null) return;

            for (int i = worldCanvasTf.childCount - 1; i >= 0; i--)
            {
                Destroy(worldCanvasTf.GetChild(i).gameObject);
            }

            // Clean parchment Daily Brief sheet on the 3D desk clipboard (matches DailyBriefClipboard modal)
            GameObject padBg = new GameObject("DeskDailyBriefBg");
            padBg.transform.SetParent(worldCanvasTf, false);
            SetFill(padBg.AddComponent<RectTransform>(), 0f, 0f);
            Image bgImg = padBg.AddComponent<Image>();
            bgImg.color = new Color(0.965f, 0.940f, 0.880f, 1f);
            bgImg.raycastTarget = false;

            Text hdr = CreateText(padBg.transform, "DeskBriefHdr", "DAILY BRIEF", 46, new Color(0.14f, 0.10f, 0.10f), TextAnchor.MiddleLeft, false);
            if (headingFont != null) hdr.font = headingFont;
            hdr.fontStyle = FontStyle.Bold;
            RectTransform hRt = hdr.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f); hRt.anchorMax = new Vector2(1f, 1f); hRt.pivot = new Vector2(0.5f, 1f);
            hRt.offsetMin = new Vector2(56f, -118f); hRt.offsetMax = new Vector2(-48f, -44f);

            RectTransform ruleTop = CreatePanel(padBg.transform, "RuleTop", new Color(0.72f, 0.62f, 0.48f, 1f), false, false);
            ruleTop.anchorMin = new Vector2(0f, 1f); ruleTop.anchorMax = new Vector2(1f, 1f); ruleTop.pivot = new Vector2(0.5f, 1f);
            ruleTop.offsetMin = new Vector2(56f, -130f); ruleTop.offsetMax = new Vector2(-48f, -124f);

            Text body = CreateText(padBg.transform, "DeskBriefBody",
                "<color=#631F2C><b>FROM THE DIRECTOR</b></color>\n" +
                "<i>\"Check the claims, verify the source, and keep facts separate from rumors.\"</i>\n" +
                "<color=#631F2C>— E. Ferretti</color>\n\n" +
                "<color=#631F2C><b>TODAY</b></color>\n" +
                "☐  Review today's case files\n" +
                "☐  Verify claims & evidence\n" +
                "☐  Advise citizens with proof\n" +
                "☐  Update the case board",
                31, new Color(0.16f, 0.12f, 0.11f), TextAnchor.UpperLeft, false);
            if (uiFont != null) body.font = uiFont;
            body.lineSpacing = 1.24f;
            RectTransform bRt = body.GetComponent<RectTransform>();
            bRt.anchorMin = Vector2.zero; bRt.anchorMax = Vector2.one;
            bRt.offsetMin = new Vector2(56f, 126f); bRt.offsetMax = new Vector2(-48f, -148f);

            RectTransform sticky = CreatePanel(padBg.transform, "DeskBriefSticky", new Color(0.99f, 0.90f, 0.52f, 1f), false, false);
            sticky.anchorMin = new Vector2(0f, 0f); sticky.anchorMax = new Vector2(1f, 0f); sticky.pivot = new Vector2(0.5f, 0f);
            sticky.offsetMin = new Vector2(56f, 36f); sticky.offsetMax = new Vector2(-48f, 108f);
            Text stTxt = CreateText(sticky, "StickyLbl", "<b>NEW TODAY</b>  ·  Click clipboard to read", 24, new Color(0.28f, 0.20f, 0.06f), TextAnchor.MiddleLeft, false);
            SetFill(stTxt.GetComponent<RectTransform>(), 18f, 6f);
        }

        private void OpenMailLogModal()
        {
            if (OfficeAtmosphereController.Instance != null && !OfficeAtmosphereController.Instance.IsOfficeCeilingLightOn)
            {
                MissionManager.Instance?.NotifyStatus("It's too dark. Switch on the lights first.");
                return;
            }
            if (DailyBriefClipboard.HasBrief)
            {
                CloseAllModals();
                DailyBriefClipboard.Instance.Open();
                return;
            }
            CloseAllModals();
            if (deskClipboard3D != null) deskClipboard3D.SetActive(false);
            clipboardModalPanel.SetActive(true);
            StartCoroutine(LiftClipboardFromBottomRoutine(clipboardModalPanel.GetComponent<RectTransform>()));
            SyncModalLock();
        }

        private static IEnumerator LiftClipboardFromBottomRoutine(RectTransform rt)
        {
            if (rt == null) yield break;
            const float duration = 0.24f;
            float elapsed = 0f;
            Vector2 startPos = new Vector2(0f, -520f);
            Vector2 endPos = Vector2.zero;
            Quaternion startRot = Quaternion.Euler(0f, 0f, -7f);
            Quaternion endRot = Quaternion.Euler(0f, 0f, -1.2f);
            rt.anchoredPosition = startPos;
            rt.localRotation = startRot;
            rt.localScale = Vector3.one;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                rt.anchoredPosition = Vector2.Lerp(startPos, endPos, eased);
                rt.localRotation = Quaternion.Slerp(startRot, endRot, eased);
                yield return null;
            }
            rt.anchoredPosition = endPos;
            rt.localRotation = endRot;
        }

        private static Texture2D CreateLinedLegalPadTexture()
        {
            const int w = 512, h = 640;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color baseYellow = new Color(0.965f, 0.915f, 0.675f, 1f); // Classic pale yellow legal pad
            Color ruleBlue = new Color(0.56f, 0.72f, 0.84f, 0.65f);   // Soft blue horizontal lines
            Color marginRed = new Color(0.84f, 0.36f, 0.36f, 0.58f);  // Classic red vertical margin rule
            Color topBand = new Color(0.92f, 0.86f, 0.58f, 1f);       // Slightly warmer top header area

            Color[] px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                bool isTopHeader = y > h - 76;
                bool isBlueLine = !isTopHeader && (y % 30 == 0) && y > 18;
                bool isDoubleHeaderLine = (y == h - 76 || y == h - 80);

                for (int x = 0; x < w; x++)
                {
                    // Subtle warm paper fiber grain
                    float grain = (((x * 37 + y * 17) % 19) - 9) * 0.0014f;
                    Color c = isTopHeader ? topBand : baseYellow;
                    c = new Color(c.r + grain, c.g + grain, c.b + grain, 1f);

                    if (isBlueLine || isDoubleHeaderLine)
                    {
                        c = Color.Lerp(c, ruleBlue, ruleBlue.a);
                    }
                    if (x == 62 || x == 66)
                    {
                        c = Color.Lerp(c, marginRed, marginRed.a);
                    }
                    px[y * w + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private Text letterPostmarkText, letterStampText, letterBodyText, letterPsText, letterKeepLabel;

        private void OpenAlexLetterModal()
        {
            OpenLetterModal(
                "<b>FROM:</b>  Alex Moretti  (Milan)\n<b>TO:</b>  Medora Health Authority  ·  Room 504",
                "<b>URGENT</b>\n<size=9>CASE 01</size>",
                "Dear investigator,\n\n" +
                "Nobody listens when I warn them, so I'm writing to you directly.\n\n" +
                "<color=#8B1A1E><b>\"VitaPulse is secretly selling everyone's medical records!\"</b></color>\n\n" +
                "I stayed up all night reading about it. Everyone repeats what the company says, " +
                "but I found an independent blog that finally tells the truth.\n\n" +
                "Please read it before more people get hurt.\n\n" +
                "<b>— Alex Moretti</b>",
                "<b>P.S. The blog:</b>\n<color=#7D2629>truth-health-watch.blog/vitapulse-exposed</color>",
                "✓  Keep Letter as Evidence");
        }

        private void OpenExtraCitizenLetterModal(string letterId)
        {
            if (letterId == "cabinet_letter_citizen_funny")
            {
                OpenLetterModal(
                    "<b>FROM:</b>  Giuseppe Bianchi  (Milan)\n<b>TO:</b>  Medora Health Authority  ·  Room 504",
                    "<b>INQUIRY</b>\n<size=9>NO. 114</size>",
                    "Dear officials,\n\n" +
                    "My nephew sent me a video. It says heating minestrone in the microwave " +
                    "<b>\"steals your Wi-Fi password and turns carrots into 5G antennas.\"</b>\n\n" +
                    "I unplugged my router while eating soup last night, and my knee still hurts when it rains. " +
                    "Could your office please check whether minestrone needs a VPN?\n\n" +
                    "Respectfully,\n" +
                    "<b>— Giuseppe B.</b>",
                    "<b>Mailroom note:</b> Not urgent. Microwaves don't read Wi-Fi passwords. Carrots are safe.",
                    "Put It Back");
            }
            else if (letterId == "cabinet_letter_citizen_detox")
            {
                OpenLetterModal(
                    "<b>FROM:</b>  Chiara Bellini  (Bergamo)\n<b>TO:</b>  Medora Health Authority  ·  Room 504",
                    "<b>TIP</b>\n<size=9>NO. 119</size>",
                    "Hello,\n\n" +
                    "A wellness coach online is selling €79 bottles of <b>\"Magnetized Quantum Lemon Water\"</b>. " +
                    "She says it detoxes your liver in 20 minutes if you hold your phone near the glass.\n\n" +
                    "When I asked for a study, she blocked me and sent me a discount code instead. " +
                    "I thought your team should know.\n\n" +
                    "Best regards,\n" +
                    "<b>— Chiara Bellini</b>",
                    "<b>Mailroom note:</b> A miracle cure plus a discount code. Sounds like a misleading ad.",
                    "Put It Back");
            }
        }

        /// <summary>Public entry point to open any letter in the exact same open-envelope modal as Alex's letter.</summary>
        public void OpenEnvelopeLetter(string postmark, string stamp, string body, string ps, string keepLabel, Action onKeep = null, Color? envelopeTint = null, Color? buttonColor = null)
        {
            onLetterKeepCallback = onKeep;
            OpenLetterModal(postmark, stamp, body, ps, keepLabel, preserveKeepCallback: true, envelopeTint: envelopeTint, buttonColor: buttonColor);
        }

        /// <summary>One letter format for every envelope in Drawer B-02 / B-03 (Alex's, citizens', and archive letters).</summary>
        private void OpenLetterModal(string postmark, string stamp, string body, string ps, string keepLabel, bool preserveKeepCallback = false, Color? envelopeTint = null, Color? buttonColor = null)
        {
            Action savedCb = preserveKeepCallback ? onLetterKeepCallback : null;
            onLetterKeepCallback = null;
            CloseAllModals();
            onLetterKeepCallback = savedCb;
            if (alexLetterModalPanel == null) return;
            if (letterKeepBtnImg != null)
            {
                letterKeepBtnImg.color = buttonColor ?? new Color(0.290f, 0.188f, 0.125f, 1f);
            }
            if (letterEnvelopeBackImg != null)
            {
                if (envelopeTint.HasValue)
                {
                    if (tintedEnvelopeTex == null || lastTintedEnvelopeColor != envelopeTint.Value)
                    {
                        lastTintedEnvelopeColor = envelopeTint.Value;
                        tintedEnvelopeTex = CreateOpenEnvelopeTexture(envelopeTint.Value);
                    }
                    letterEnvelopeBackImg.texture = tintedEnvelopeTex;
                    letterEnvelopeBackImg.color = Color.white;
                }
                else
                {
                    letterEnvelopeBackImg.texture = kraftEnvelopeTex;
                    letterEnvelopeBackImg.color = Color.white;
                }
            }
            if (letterEnvelopePocketImg != null)
            {
                Color baseKraft = new Color(0.79f, 0.67f, 0.46f, 1f);
                if (envelopeTint.HasValue)
                {
                    Color c = envelopeTint.Value;
                    letterEnvelopePocketImg.color = new Color(
                        Mathf.Clamp01(c.r + 0.05f),
                        Mathf.Clamp01(c.g + 0.05f),
                        Mathf.Clamp01(c.b + 0.05f), 1f);
                }
                else
                {
                    letterEnvelopePocketImg.color = baseKraft;
                }
            }
            if (letterPostmarkText != null) letterPostmarkText.text = postmark;
            if (letterStampText != null) letterStampText.text = stamp;
            if (letterBodyText != null) letterBodyText.text = body;
            if (letterPsText != null) letterPsText.text = ps;
            if (letterKeepLabel != null) letterKeepLabel.text = keepLabel;
            SoundManager.Instance?.Play("paper_rustle", 0.7f);
            alexLetterModalPanel.SetActive(true);
            StartCoroutine(LiftClipboardFromBottomRoutine(alexLetterModalPanel.GetComponent<RectTransform>()));
            SyncModalLock();
        }

        private void OpenDocModal(string title, string body)
        {
            CloseAllModals();
            docModalTitle.text = title;
            docModalBody.text = body;
            docModalPanel.SetActive(true);
            if (docModalScrollRect != null)
            {
                Canvas.ForceUpdateCanvases();
                if (docModalScrollRect.content != null)
                    LayoutRebuilder.ForceRebuildLayoutImmediate(docModalScrollRect.content);
                docModalScrollRect.verticalNormalizedPosition = 1f;
            }
            AnimateModalPopIn(docModalPanel);
            SyncModalLock();
        }

        private void BuildCanvasUI()
        {
            GameObject canvasGo = new GameObject("CaseZero_HUD_Canvas");
            hudCanvasObj = canvasGo;
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // 1. Compact Top-Left Mission Pill
            RectTransform objPill = CreatePanel(canvasGo.transform, "ObjectivePill", HudCard, raycast: false);
            objectivePillObj = objPill.gameObject;
            AddSubtleBorder(objPill.gameObject, HudGold);
            AddHudAccent(objPill);
            objPill.anchorMin = new Vector2(0f, 1f); objPill.anchorMax = new Vector2(0f, 1f); objPill.pivot = new Vector2(0f, 1f);
            objPill.sizeDelta = new Vector2(540f, 44f); objPill.anchoredPosition = new Vector2(14f, -10f);
            objectiveText = CreateText(objPill, "ObjText", "Loading...", 14, new Color(0.98f, 0.96f, 0.90f), TextAnchor.MiddleLeft, false);
            objectiveText.fontStyle = FontStyle.Normal;
            objectiveText.lineSpacing = 0.95f;
            RectTransform otRt = objectiveText.GetComponent<RectTransform>();
            otRt.anchorMin = new Vector2(0f, 1f); otRt.anchorMax = new Vector2(1f, 1f); otRt.pivot = new Vector2(0.5f, 1f);
            otRt.offsetMin = new Vector2(18f, -44f); otRt.offsetMax = new Vector2(-3f, 0f);

            // 1b. Independent Shared Rumor Meter Pill (Days 1-4 only; hidden during Day 0 & while Workstation is open)
            RectTransform rumorPill = CreatePanel(canvasGo.transform, "RumorMeterPill", HudCard, raycast: false);
            rumorMeterPillObj = rumorPill.gameObject;
            rumorMeterBorder = rumorPill.gameObject.AddComponent<Outline>();
            rumorMeterBorder.effectColor = new Color(0.28f, 0.74f, 0.50f, 0.55f);
            rumorMeterBorder.effectDistance = new Vector2(1.5f, -1.5f);
            rumorPill.anchorMin = new Vector2(0f, 1f); rumorPill.anchorMax = new Vector2(0f, 1f); rumorPill.pivot = new Vector2(0f, 1f);
            rumorPill.sizeDelta = new Vector2(224f, 44f); rumorPill.anchoredPosition = new Vector2(564f, -10f);

            Text rumorLbl = CreateText(rumorPill, "RumorLbl", "RUMOR", 11, new Color(0.88f, 0.84f, 0.74f, 0.95f), TextAnchor.MiddleLeft, false);
            rumorLbl.fontStyle = FontStyle.Bold;
            RectTransform rlRt = rumorLbl.GetComponent<RectTransform>();
            rlRt.anchorMin = new Vector2(0f, 0f); rlRt.anchorMax = new Vector2(0f, 1f); rlRt.pivot = new Vector2(0f, 0.5f);
            rlRt.sizeDelta = new Vector2(54f, 0f); rlRt.anchoredPosition = new Vector2(11f, 0f);

            RectTransform rmTrack = CreatePanel(rumorPill, "RumorTrack", new Color(0.26f, 0.19f, 0.18f, 1f), raycast: false, rounded: false);
            rmTrack.anchorMin = new Vector2(0f, 0.5f); rmTrack.anchorMax = new Vector2(0f, 0.5f); rmTrack.pivot = new Vector2(0f, 0.5f);
            rmTrack.sizeDelta = new Vector2(102f, 10f); rmTrack.anchoredPosition = new Vector2(66f, 0f);
            RectTransform rmFill = CreatePanel(rmTrack, "RumorFill", new Color(0.28f, 0.74f, 0.50f, 1f), raycast: false, rounded: false);
            rmFill.anchorMin = Vector2.zero; rmFill.anchorMax = new Vector2(0.12f, 1f);
            rmFill.offsetMin = Vector2.zero; rmFill.offsetMax = Vector2.zero;
            rumorMeterFillImg = rmFill.GetComponent<Image>();

            rumorMeterValueText = CreateText(rumorPill, "RumorVal", "12%", 13, new Color(0.28f, 0.74f, 0.50f, 1f), TextAnchor.MiddleRight, false);
            rumorMeterValueText.fontStyle = FontStyle.Bold;
            RectTransform rvRt = rumorMeterValueText.GetComponent<RectTransform>();
            rvRt.anchorMin = new Vector2(1f, 0f); rvRt.anchorMax = new Vector2(1f, 1f); rvRt.pivot = new Vector2(1f, 0.5f);
            rvRt.sizeDelta = new Vector2(46f, 0f); rvRt.anchoredPosition = new Vector2(-10f, 0f);
            rumorMeterPillObj.SetActive(false);

            RectTransform buffPill = CreatePanel(canvasGo.transform, "ActiveBuffsPill", HudCard, raycast: false);
            AddSubtleBorder(buffPill.gameObject, new Color(0.42f, 0.85f, 0.96f, 0.40f));
            buffPill.anchorMin = new Vector2(0f, 1f); buffPill.anchorMax = new Vector2(0f, 1f); buffPill.pivot = new Vector2(0f, 1f);
            buffPill.sizeDelta = new Vector2(460f, 26f); buffPill.anchoredPosition = new Vector2(14f, -58f);
            activeBuffsText = CreateText(buffPill, "BuffTxt", "", 12, new Color(0.65f, 0.95f, 0.98f), TextAnchor.MiddleLeft, false);
            activeBuffsText.fontStyle = FontStyle.Bold;
            SetFill(activeBuffsText.GetComponent<RectTransform>(), 12, 2);
            activeBuffsPillObj = buffPill.gameObject;
            activeBuffsPillObj.SetActive(false);

            // 2. Top-Right Compact Bar (Evidence + DHLI Profile + SFX Mute + Menu)
            RectTransform topRight = CreatePanel(canvasGo.transform, "TopRightBtns", HudCard, raycast: false);
            AddSubtleBorder(topRight.gameObject, HudGold);
            topRightBarObj = topRight.gameObject;
            topRight.anchorMin = new Vector2(1f, 1f); topRight.anchorMax = new Vector2(1f, 1f); topRight.pivot = new Vector2(1f, 1f);
            topRight.sizeDelta = new Vector2(420f, 44f); topRight.anchoredPosition = new Vector2(-14f, -10f);
            HorizontalLayoutGroup trLay = topRight.gameObject.AddComponent<HorizontalLayoutGroup>();
            trLay.padding = new RectOffset(4, 4, 4, 4);
            trLay.spacing = 4; trLay.childControlWidth = true; trLay.childForceExpandWidth = true;
            trLay.childControlHeight = true; trLay.childForceExpandHeight = true;

            Button invBtn = CreateButton(topRight, "ToggleInvBtn", "◆ Clues (0)", HudSeg, 36f, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.5f);
                bool next = !inventoryDrawer.activeSelf;
                dhliDrawer.SetActive(false);
                inventoryDrawer.SetActive(next);
            }, PaperWhite);
            invBtn.GetComponent<LayoutElement>().flexibleWidth = 1.3f;
            evidenceCountBtnText = invBtn.GetComponentInChildren<Text>();

            Button dhliBtn = CreateButton(topRight, "ToggleDhliBtn", "★ DHLI", HudSeg, 36f, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.5f);
                bool next = !dhliDrawer.activeSelf;
                inventoryDrawer.SetActive(false);
                dhliDrawer.SetActive(next);
                RefreshDhliDrawer();
            }, PaperWhite);
            dhliBtn.GetComponent<LayoutElement>().flexibleWidth = 1.25f;
            dhliBtnText = dhliBtn.GetComponentInChildren<Text>();
            dhliBtnText.supportRichText = true;

            Button muteBtn = CreateButton(topRight, "ToggleMuteBtn", "♪ On", HudSeg, 36f, () =>
            {
                SoundManager.Instance?.ToggleMute();
                if (SoundManager.Instance != null && !SoundManager.Instance.IsMuted)
                    SoundManager.Instance.Play("ui_click", 0.5f);
            }, PaperWhite);
            muteBtn.GetComponent<LayoutElement>().flexibleWidth = 0.95f;
            muteBtnText = muteBtn.GetComponentInChildren<Text>();

            Button menuBtn = CreateButton(topRight, "PauseMenuBtn", "☰ Menu", AccentBurgundy, 36f, () =>
            {
                if (pausePanel != null && pausePanel.activeSelf) ClosePauseMenu();
                else OpenPauseMenu();
            }, PaperWhite);
            menuBtn.GetComponent<LayoutElement>().flexibleWidth = 0.85f;

            // 3. Effortless Left & Right Screen Turn Arrows (◄ / ►) + Back to Desk
            leftTurnBtnObj = BuildTurnArrow(canvasGo.transform, true, out leftTurnLabel);
            rightTurnBtnObj = BuildTurnArrow(canvasGo.transform, false, out rightTurnLabel);

            Button backBtn = CreateButton(canvasGo.transform, "BackToDeskBtn", "↓ Back to Desk (Esc)", new Color(0.388f, 0.122f, 0.173f, 0.92f), 34f, () =>
            {
                if (SlidingDrawer.IsAnyDrawerOpen)
                {
                    SoundManager.Instance?.Play("drawer_slide", 0.34f);
                    SlidingDrawer.CloseAllOpenDrawers();
                    return;
                }
                SoundManager.Instance?.Play("ui_click", 0.45f);
                CameraViewpointController.Instance?.MoveToViewpoint("Desk");
            }, PaperWhite);
            RectTransform bdRect = backBtn.GetComponent<RectTransform>();
            bdRect.anchorMin = new Vector2(0.5f, 0f); bdRect.anchorMax = new Vector2(0.5f, 0f); bdRect.pivot = new Vector2(0.5f, 0f);
            bdRect.sizeDelta = new Vector2(195f, 34f); bdRect.anchoredPosition = new Vector2(0f, 14f);
            backToDeskBtnObj = backBtn.gameObject;

            // 4. Toast & Hover Pill
            // short notes are a third line INSIDE the objective pill (the pill grows for a moment).
            // There is no second bar any more.
            GameObject toastGo = new GameObject("ToastBanner", typeof(RectTransform));
            toastGo.transform.SetParent(objPill, false);
            RectTransform toast = toastGo.GetComponent<RectTransform>();
            toast.anchorMin = new Vector2(0f, 0f); toast.anchorMax = new Vector2(1f, 0f); toast.pivot = new Vector2(0.5f, 0f);
            toast.offsetMin = new Vector2(18f, 4f); toast.offsetMax = new Vector2(-8f, 26f);
            RectTransform noteRule = CreatePanel(toast, "Rule", new Color(HudGold.r, HudGold.g, HudGold.b, 0.35f), raycast: false, rounded: false);
            noteRule.anchorMin = new Vector2(0f, 1f); noteRule.anchorMax = new Vector2(1f, 1f); noteRule.pivot = new Vector2(0.5f, 1f);
            noteRule.sizeDelta = new Vector2(0f, 1f); noteRule.anchoredPosition = Vector2.zero;
            toastText = CreateText(toast, "ToastText", "", 12, new Color(0.96f, 0.86f, 0.62f, 1f), TextAnchor.MiddleLeft, false);
            toastText.resizeTextForBestFit = true;
            toastText.resizeTextMinSize = 10;
            toastText.resizeTextMaxSize = 12;
            SetFill(toastText.GetComponent<RectTransform>(), 0, 1);
            toastBanner = toast.gameObject; toastBanner.SetActive(false);

            RectTransform hover = CreatePanel(canvasGo.transform, "HoverPill", new Color(0.07f, 0.09f, 0.12f, 0.86f), raycast: false);
            hover.anchorMin = new Vector2(0.32f, 0f); hover.anchorMax = new Vector2(0.68f, 0f); hover.pivot = new Vector2(0.5f, 0f);
            hover.sizeDelta = new Vector2(0f, 32f); hover.anchoredPosition = new Vector2(0f, 56f);
            hoverLabelText = CreateText(hover, "HoverText", "", 14, new Color(1f, 0.94f, 0.56f), TextAnchor.MiddleCenter, false);
            hoverLabelText.fontStyle = FontStyle.Bold;
            SetFill(hoverLabelText.GetComponent<RectTransform>(), 10, 2);
            hoverPill = hover.gameObject; hoverPill.SetActive(false);

            // 5. Drawers
            BuildEvidenceDrawer(canvasGo.transform);
            BuildDhliDrawer(canvasGo.transform);

            // 6. Warm Espresso Backdrop Dimmer
            RectTransform backdropRt = CreatePanel(canvasGo.transform, "ModalBackdrop", new Color(0.07f, 0.06f, 0.05f, 0.72f), raycast: true, rounded: false);
            SetFill(backdropRt, 0f, 0f);
            modalBackdrop = backdropRt.gameObject;
            modalBackdrop.SetActive(false);

            // 7. Modals (unified)
            BuildWelcomeModal(canvasGo.transform);
            BuildOnboardingModal(canvasGo.transform);
            BuildCaseCompleteModal(canvasGo.transform);
            BuildPhoneModal(canvasGo.transform);
            BuildOpenBookModal(canvasGo.transform);
            BuildPrinterJamModal(canvasGo.transform);
            BuildClipboardModal(canvasGo.transform);
            BuildAlexLetterModal(canvasGo.transform);
            BuildDocModal(canvasGo.transform);
            BuildPauseModal(canvasGo.transform);
            BuildObjectionSplash(canvasGo.transform);
        }

        private void BuildOpenBookModal(Transform parent)
        {
            // Refined Hardcover Book Modal — positioned cleanly below the top toast bar (zero overlap!)
            RectTransform cover = CreatePanel(parent, "OpenBookModal", new Color(0.11f, 0.17f, 0.29f, 0.99f), raycast: true);
            cover.anchorMin = new Vector2(0.11f, 0.08f); cover.anchorMax = new Vector2(0.89f, 0.85f);
            cover.offsetMin = Vector2.zero; cover.offsetMax = Vector2.zero;
            bookCoverBorder = cover.GetComponent<Image>();

            Shadow covShadow = cover.gameObject.AddComponent<Shadow>();
            covShadow.effectColor = new Color(0f, 0f, 0f, 0.62f);
            covShadow.effectDistance = new Vector2(8f, -10f);
            Outline goldFoil = cover.gameObject.AddComponent<Outline>();
            goldFoil.effectColor = new Color(0.80f, 0.66f, 0.36f, 0.80f);
            goldFoil.effectDistance = new Vector2(2f, -2f);

            bookTitleBanner = CreateText(cover, "BookTitle", "BOOK", 16, new Color(0.96f, 0.87f, 0.58f), TextAnchor.MiddleCenter, false);
            if (headingFont != null) bookTitleBanner.font = headingFont;
            bookTitleBanner.fontStyle = FontStyle.Bold;
            RectTransform btRect = bookTitleBanner.GetComponent<RectTransform>();
            btRect.anchorMin = new Vector2(0f, 1f); btRect.anchorMax = new Vector2(1f, 1f); btRect.pivot = new Vector2(0.5f, 1f);
            btRect.sizeDelta = new Vector2(0f, 34f); btRect.anchoredPosition = new Vector2(0f, -4f);

            // Two-Page Open Spread joined seamlessly at the center spine crease
            GameObject pagesRow = new GameObject("PagesRow");
            pagesRow.transform.SetParent(cover, false);
            RectTransform prRect = pagesRow.AddComponent<RectTransform>();
            prRect.anchorMin = Vector2.zero; prRect.anchorMax = Vector2.one;
            prRect.offsetMin = new Vector2(18f, 56f); prRect.offsetMax = new Vector2(-18f, -40f);
            HorizontalLayoutGroup pLay = pagesRow.AddComponent<HorizontalLayoutGroup>();
            pLay.spacing = 0; pLay.childControlWidth = true; pLay.childForceExpandWidth = true;

            Color sepiaInk = new Color(0.11f, 0.09f, 0.07f, 1f);
            Color runningHdrCol = new Color(0.46f, 0.38f, 0.28f, 0.85f);
            Color ruleCol = new Color(0.76f, 0.68f, 0.56f, 0.55f);

            // LEFT BOOK PAGE
            GameObject leftGo = new GameObject("LeftPage");
            leftGo.transform.SetParent(pagesRow.transform, false);
            RectTransform leftPage = leftGo.AddComponent<RectTransform>();
            RawImage leftRaw = leftGo.AddComponent<RawImage>();
            leftRaw.texture = CreateOpenBookPageTexture(isLeftPage: true);
            leftRaw.raycastTarget = false;

            Text leftRunHdr = CreateText(leftPage, "LeftRunHdr", "DHIO FIELD REFERENCE", 10, runningHdrCol, TextAnchor.MiddleLeft, false);
            leftRunHdr.fontStyle = FontStyle.Bold;
            RectTransform lrhRt = leftRunHdr.GetComponent<RectTransform>();
            lrhRt.anchorMin = new Vector2(0f, 1f); lrhRt.anchorMax = new Vector2(1f, 1f); lrhRt.pivot = new Vector2(0.5f, 1f);
            lrhRt.offsetMin = new Vector2(40f, -34f); lrhRt.offsetMax = new Vector2(-36f, -16f);

            RectTransform lRule = CreatePanel(leftPage, "LeftRule", ruleCol, raycast: false, rounded: false);
            lRule.anchorMin = new Vector2(0f, 1f); lRule.anchorMax = new Vector2(1f, 1f); lRule.pivot = new Vector2(0.5f, 1f);
            lRule.offsetMin = new Vector2(40f, -38f); lRule.offsetMax = new Vector2(-36f, -37f);

            bookLeftPageText = CreateText(leftPage, "LeftTxt", "", 17, sepiaInk, TextAnchor.UpperLeft, false);
            if (headingFont != null) bookLeftPageText.font = headingFont;
            bookLeftPageText.lineSpacing = 1.36f;
            RectTransform ltRt = bookLeftPageText.GetComponent<RectTransform>();
            ltRt.anchorMin = Vector2.zero; ltRt.anchorMax = Vector2.one;
            ltRt.offsetMin = new Vector2(40f, 40f); ltRt.offsetMax = new Vector2(-36f, -48f);

            bookLeftPageNumText = CreateText(leftPage, "LeftNum", "—  1  —", 12, runningHdrCol, TextAnchor.LowerCenter, false);
            if (headingFont != null) bookLeftPageNumText.font = headingFont;
            RectTransform lnRt = bookLeftPageNumText.GetComponent<RectTransform>();
            lnRt.anchorMin = new Vector2(0f, 0f); lnRt.anchorMax = new Vector2(1f, 0f); lnRt.pivot = new Vector2(0.5f, 0f);
            lnRt.sizeDelta = new Vector2(0f, 24f); lnRt.anchoredPosition = new Vector2(0f, 10f);

            // RIGHT BOOK PAGE
            GameObject rightGo = new GameObject("RightPage");
            rightGo.transform.SetParent(pagesRow.transform, false);
            RectTransform rightPage = rightGo.AddComponent<RectTransform>();
            RawImage rightRaw = rightGo.AddComponent<RawImage>();
            rightRaw.texture = CreateOpenBookPageTexture(isLeftPage: false);
            rightRaw.raycastTarget = false;

            Text rightRunHdr = CreateText(rightPage, "RightRunHdr", "DIGITAL HEALTH LITERACY", 10, runningHdrCol, TextAnchor.MiddleRight, false);
            rightRunHdr.fontStyle = FontStyle.Bold;
            RectTransform rrhRt = rightRunHdr.GetComponent<RectTransform>();
            rrhRt.anchorMin = new Vector2(0f, 1f); rrhRt.anchorMax = new Vector2(1f, 1f); rrhRt.pivot = new Vector2(0.5f, 1f);
            rrhRt.offsetMin = new Vector2(36f, -34f); rrhRt.offsetMax = new Vector2(-40f, -16f);

            RectTransform rRule = CreatePanel(rightPage, "RightRule", ruleCol, raycast: false, rounded: false);
            rRule.anchorMin = new Vector2(0f, 1f); rRule.anchorMax = new Vector2(1f, 1f); rRule.pivot = new Vector2(0.5f, 1f);
            rRule.offsetMin = new Vector2(36f, -38f); rRule.offsetMax = new Vector2(-40f, -37f);

            bookRightPageText = CreateText(rightPage, "RightTxt", "", 17, sepiaInk, TextAnchor.UpperLeft, false);
            if (headingFont != null) bookRightPageText.font = headingFont;
            bookRightPageText.lineSpacing = 1.36f;
            RectTransform rtRt = bookRightPageText.GetComponent<RectTransform>();
            rtRt.anchorMin = Vector2.zero; rtRt.anchorMax = Vector2.one;
            rtRt.offsetMin = new Vector2(36f, 40f); rtRt.offsetMax = new Vector2(-40f, -48f);

            bookRightPageNumText = CreateText(rightPage, "RightNum", "—  2  —", 12, runningHdrCol, TextAnchor.LowerCenter, false);
            if (headingFont != null) bookRightPageNumText.font = headingFont;
            RectTransform rnRt = bookRightPageNumText.GetComponent<RectTransform>();
            rnRt.anchorMin = new Vector2(0f, 0f); rnRt.anchorMax = new Vector2(1f, 0f); rnRt.pivot = new Vector2(0.5f, 0f);
            rnRt.sizeDelta = new Vector2(0f, 24f); rnRt.anchoredPosition = new Vector2(0f, 10f);

            // Clean, subtle center spine binding crease (no clunky crooked red bar!)
            RectTransform spineCrease = CreatePanel(cover, "SpineCrease", new Color(0.16f, 0.12f, 0.08f, 0.52f), raycast: false, rounded: false);
            spineCrease.anchorMin = new Vector2(0.5f, 0f); spineCrease.anchorMax = new Vector2(0.5f, 1f); spineCrease.pivot = new Vector2(0.5f, 0.5f);
            spineCrease.offsetMin = new Vector2(-1.5f, 56f); spineCrease.offsetMax = new Vector2(1.5f, -40f);

            // Crisp, readable Post-It Sticky Note with subtle top tape strip (cleared above page number!)
            RectTransform sticky = CreatePanel(rightPage, "StickyNote", new Color(0.99f, 0.91f, 0.52f, 1f), raycast: false, rounded: false);
            Shadow stShadow = sticky.gameObject.AddComponent<Shadow>();
            stShadow.effectColor = new Color(0f, 0f, 0f, 0.24f);
            stShadow.effectDistance = new Vector2(3f, -4f);
            sticky.anchorMin = new Vector2(1f, 0f); sticky.anchorMax = new Vector2(1f, 0f); sticky.pivot = new Vector2(1f, 0f);
            sticky.sizeDelta = new Vector2(310f, 122f);
            sticky.anchoredPosition = new Vector2(-28f, 44f);
            sticky.localRotation = Quaternion.Euler(0f, 0f, -1.6f);

            RectTransform tape = CreatePanel(sticky, "TapeStrip", new Color(1f, 1f, 1f, 0.48f), raycast: false, rounded: false);
            tape.anchorMin = new Vector2(0.5f, 1f); tape.anchorMax = new Vector2(0.5f, 1f); tape.pivot = new Vector2(0.5f, 0.5f);
            tape.sizeDelta = new Vector2(64f, 14f); tape.anchoredPosition = new Vector2(0f, 0f);

            stickyNoteText = CreateText(sticky, "StickyTxt", "", 13, new Color(0.17f, 0.12f, 0.04f, 1f), TextAnchor.UpperLeft, false);
            stickyNoteText.fontStyle = FontStyle.Italic;
            stickyNoteText.lineSpacing = 1.18f;
            SetFill(stickyNoteText.GetComponent<RectTransform>(), 14f, 12f);
            stickyNoteObj = sticky.gameObject;

            GameObject navRow = new GameObject("BookNav");
            navRow.transform.SetParent(cover, false);
            RectTransform nrRect = navRow.AddComponent<RectTransform>();
            nrRect.anchorMin = new Vector2(0f, 0f); nrRect.anchorMax = new Vector2(1f, 0f); nrRect.pivot = new Vector2(0.5f, 0f);
            nrRect.sizeDelta = new Vector2(0f, 46f); nrRect.anchoredPosition = new Vector2(0f, 6f);
            HorizontalLayoutGroup nLay = navRow.AddComponent<HorizontalLayoutGroup>();
            nLay.padding = new RectOffset(22, 22, 5, 5); nLay.spacing = 14;
            nLay.childControlWidth = true; nLay.childForceExpandWidth = true;

            Color leatherBtn = new Color(0.22f, 0.18f, 0.16f, 0.96f);
            Color leatherBtnTxt = new Color(0.96f, 0.91f, 0.80f, 1f);
            bookPrevBtn = CreateButton(navRow.transform, "PrevPage", "‹  Previous Page", leatherBtn, 34f, () =>
            {
                if (activeSpreadIndex > 0)
                {
                    activeSpreadIndex--;
                    SoundManager.Instance?.Play("paper_rustle", 0.75f);
                    RefreshBookSpread();
                }
            }, leatherBtnTxt);
            bookPrevBtn.GetComponent<LayoutElement>().flexibleWidth = 1f;

            bookPageCounterText = CreateText(navRow.transform, "PageCounter", "Pages 1–2 / 6", 13, new Color(0.96f, 0.88f, 0.64f), TextAnchor.MiddleCenter, false);
            bookPageCounterText.fontStyle = FontStyle.Bold;
            bookPageCounterText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0.85f;

            bookNextBtn = CreateButton(navRow.transform, "NextPage", "Next Page  ›", leatherBtn, 34f, () =>
            {
                if (activeBookSpreads != null && activeSpreadIndex < activeBookSpreads.Length - 1)
                {
                    activeSpreadIndex++;
                    SoundManager.Instance?.Play("paper_rustle", 0.75f);
                    RefreshBookSpread();
                }
            }, leatherBtnTxt);
            bookNextBtn.GetComponent<LayoutElement>().flexibleWidth = 1f;

            Button closeBookBtn = CreateButton(navRow.transform, "CloseBook", "Close Book", AccentBurgundy, 34f, () =>
            {
                SoundManager.Instance?.Play("paper_rustle", 0.6f);
                bookModalPanel.SetActive(false);
                SyncModalLock();
                InvokeAndResetBookCloseCallback();
            }, PaperWhite);
            closeBookBtn.GetComponent<LayoutElement>().flexibleWidth = 1.45f;
            bookCloseBtnText = closeBookBtn.GetComponentInChildren<Text>();
            bookCloseBtnText.fontStyle = FontStyle.Bold;

            bookModalPanel = cover.gameObject;
            bookModalPanel.SetActive(false);
        }

        // === INTERACTIVE PRINTER PAPER-JAM MINI-GAME ===
        private void OpenPrinterJamModal()
        {
            bool stillJammed = PrinterJamEffect.Instance != null && PrinterJamEffect.Instance.IsJammed;
            if (!stillJammed)
            {
                SoundManager.Instance?.Play("ui_click", 0.55f);
                ShowToast("Office Printer is online and ready (paper jam cleared — your rescued photocopy is pinned on the Cork Board!).");
                return;
            }

            CloseAllModals();
            printerJamModal.SetActive(true);
            AnimateModalPopIn(printerJamModal);
            SyncModalLock();

            printerPullCount = 0;
            printerJamPhaseObj.SetActive(true);
            printerPhotocopyPhaseObj.SetActive(false);
            jammedPaperRect.anchoredPosition = new Vector2(0f, -24f);
            jammedPaperRect.localRotation = Quaternion.Euler(0f, 0f, -7f);
            printerJamStatusText.text = "ERROR E-09: PAPER JAM IN OUTPUT TRAY!\nGrab & tug the stuck A4 sheet out of the rollers!";
            printerPullBtnText.text = "PULL JAMMED PAPER!  (0 / 3)";
        }

        private void OnPullJammedPaperClicked()
        {
            printerPullCount++;
            SoundManager.Instance?.Play("paper_rustle", 0.9f);

            if (printerPullCount == 1)
            {
                jammedPaperRect.anchoredPosition = new Vector2(-12f, -58f);
                jammedPaperRect.localRotation = Quaternion.Euler(0f, 0f, 5f);
                printerJamStatusText.text = "It's budging! One side is still caught in the toner roller — PULL AGAIN!";
                printerPullBtnText.text = "PULL HARDER!  (1 / 3)";
            }
            else if (printerPullCount == 2)
            {
                jammedPaperRect.anchoredPosition = new Vector2(10f, -94f);
                jammedPaperRect.localRotation = Quaternion.Euler(0f, 0f, -4f);
                printerJamStatusText.text = "Almost free! One last tug to yank the crumpled A4 sheet out!";
                printerPullBtnText.text = "YANK IT FREE!  (2 / 3)";
            }
            else
            {
                SoundManager.Instance?.Play("evidence_unlock", 0.8f);
                PrinterJamEffect.Instance?.ClearJam();
                printerJamPhaseObj.SetActive(false);
                printerPhotocopyPhaseObj.SetActive(true);
                StopActiveSpeech();
                typewriterRoutine = StartCoroutine(TypeTextWithVoiceRoutine(
                    detectiveCommentText,
                    "Investigator: \"Wait a second... who on earth photocopies their own face on an office printer?! No wonder Tray B jammed!\"",
                    "supervisor"
                ));
            }
        }

        private void BuildPrinterJamModal(Transform parent)
        {
            RectTransform modal = CreatePanel(parent, "PrinterJamModal", new Color(0.11f, 0.12f, 0.14f, 0.98f), raycast: true);
            AddSubtleBorder(modal.gameObject, PaperBorder);
            modal.anchorMin = new Vector2(0.22f, 0.08f); modal.anchorMax = new Vector2(0.78f, 0.92f);
            modal.offsetMin = Vector2.zero; modal.offsetMax = Vector2.zero;

            RectTransform jamPhase = CreatePanel(modal, "JamPhase", new Color(0, 0, 0, 0), raycast: false, rounded: false);
            SetFill(jamPhase, 24f, 20f);

            RectTransform lcd = CreatePanel(jamPhase, "PrinterLCD", AccentBurgundy, raycast: false);
            lcd.anchorMin = new Vector2(0f, 1f); lcd.anchorMax = new Vector2(1f, 1f); lcd.pivot = new Vector2(0.5f, 1f);
            lcd.sizeDelta = new Vector2(0f, 76f); lcd.anchoredPosition = Vector2.zero;
            printerJamStatusText = CreateText(lcd, "LCDTxt", "ERROR E-09: PAPER JAM!", 15, PaperWhite, TextAnchor.MiddleCenter, false);
            printerJamStatusText.fontStyle = FontStyle.Bold;
            SetFill(printerJamStatusText.GetComponent<RectTransform>(), 14f, 8f);

            RectTransform slotBg = CreatePanel(jamPhase, "RollerSlotBg", new Color(0.16f, 0.18f, 0.21f, 1f), raycast: false);
            slotBg.anchorMin = new Vector2(0.10f, 0.24f); slotBg.anchorMax = new Vector2(0.90f, 0.80f);
            slotBg.offsetMin = Vector2.zero; slotBg.offsetMax = Vector2.zero;

            RectTransform slotOpening = CreatePanel(slotBg, "SlotOpening", new Color(0.04f, 0.04f, 0.05f, 1f), raycast: false);
            slotOpening.anchorMin = new Vector2(0.08f, 0.72f); slotOpening.anchorMax = new Vector2(0.92f, 0.84f);
            slotOpening.offsetMin = Vector2.zero; slotOpening.offsetMax = Vector2.zero;

            RectTransform stuckPaper = CreatePanel(slotBg, "StuckPaperSheet", PaperBase, raycast: false);
            stuckPaper.anchorMin = new Vector2(0.5f, 0.76f); stuckPaper.anchorMax = new Vector2(0.5f, 0.76f); stuckPaper.pivot = new Vector2(0.5f, 1f);
            stuckPaper.sizeDelta = new Vector2(220f, 145f);
            stuckPaper.anchoredPosition = new Vector2(0f, -24f);
            stuckPaper.localRotation = Quaternion.Euler(0f, 0f, -7f);
            Text spTxt = CreateText(stuckPaper, "StuckTxt", "=== JAMMED A4 SHEET ===\n[CRUMPLED PHOTOCOPY]\n\n...stuck in rollers...", 13, InkPrimary, TextAnchor.MiddleCenter, false);
            SetFill(spTxt.GetComponent<RectTransform>(), 10f, 10f);
            jammedPaperRect = stuckPaper;

            Button pullBtn = CreateButton(jamPhase, "PullJamBtn", "PULL JAMMED PAPER! (0 / 3)", AccentBurgundy, 46f, OnPullJammedPaperClicked, PaperWhite);
            RectTransform pbRect = pullBtn.GetComponent<RectTransform>();
            pbRect.anchorMin = new Vector2(0.12f, 0f); pbRect.anchorMax = new Vector2(0.88f, 0f); pbRect.pivot = new Vector2(0.5f, 0f);
            pbRect.sizeDelta = new Vector2(0f, 46f); pbRect.anchoredPosition = new Vector2(0f, 52f);
            printerPullBtnText = pullBtn.GetComponentInChildren<Text>();
            printerPullBtnText.fontStyle = FontStyle.Bold;

            Button cancelJamBtn = CreateButton(jamPhase, "CloseJamBtn", "Step Away", PaperBtn, 36f, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.5f);
                printerJamModal.SetActive(false);
                SyncModalLock();
            }, InkPrimary);
            RectTransform cjRect = cancelJamBtn.GetComponent<RectTransform>();
            cjRect.anchorMin = new Vector2(0.32f, 0f); cjRect.anchorMax = new Vector2(0.68f, 0f); cjRect.pivot = new Vector2(0.5f, 0f);
            cjRect.sizeDelta = new Vector2(0f, 36f); cjRect.anchoredPosition = new Vector2(0f, 6f);
            printerJamPhaseObj = jamPhase.gameObject;

            RectTransform photoPhase = CreatePanel(modal, "PhotocopyPhase", new Color(0, 0, 0, 0), raycast: false, rounded: false);
            SetFill(photoPhase, 20f, 14f);

            Text photoHdr = CreateText(photoPhase, "PhotoHdr", "RECOVERED CRUMPLED A4 PHOTOCOPY", 15, new Color(0.95f, 0.85f, 0.52f), TextAnchor.MiddleCenter, false);
            photoHdr.fontStyle = FontStyle.Bold;
            RectTransform phRect = photoHdr.GetComponent<RectTransform>();
            phRect.anchorMin = new Vector2(0f, 1f); phRect.anchorMax = new Vector2(1f, 1f); phRect.pivot = new Vector2(0.5f, 1f);
            phRect.sizeDelta = new Vector2(0f, 28f); phRect.anchoredPosition = Vector2.zero;

            RectTransform a4Frame = CreatePanel(photoPhase, "A4PaperInHand", PaperBase, raycast: false);
            a4Frame.anchorMin = new Vector2(0.5f, 0.59f); a4Frame.anchorMax = new Vector2(0.5f, 0.59f); a4Frame.pivot = new Vector2(0.5f, 0.5f);
            a4Frame.sizeDelta = new Vector2(278f, 390f);
            a4Frame.localRotation = Quaternion.Euler(0f, 0f, -2.8f);

            GameObject rawObj = new GameObject("PhotocopyRaw");
            rawObj.transform.SetParent(a4Frame, false);
            SetFill(rawObj.AddComponent<RectTransform>(), 4f, 4f);
            photocopyRawImage = rawObj.AddComponent<RawImage>();
            if (photocopyTexture != null) photocopyRawImage.texture = photocopyTexture;

            RectTransform commentBox = CreatePanel(photoPhase, "DetectiveCommentBox", PaperCard, raycast: false);
            commentBox.anchorMin = new Vector2(0.06f, 0f); commentBox.anchorMax = new Vector2(0.94f, 0f); commentBox.pivot = new Vector2(0.5f, 0f);
            commentBox.sizeDelta = new Vector2(0f, 64f); commentBox.anchoredPosition = new Vector2(0f, 48f);
            detectiveCommentText = CreateText(commentBox, "DetTxt",
                "Investigator: \"Wait a second... who on earth photocopies their own face on an office printer?!\"",
                14, InkPrimary, TextAnchor.MiddleLeft, false);
            detectiveCommentText.fontStyle = FontStyle.Italic;
            SetFill(detectiveCommentText.GetComponent<RectTransform>(), 14f, 6f);

            GameObject photoBtns = new GameObject("PhotoBtns");
            photoBtns.transform.SetParent(photoPhase, false);
            RectTransform pbsRect = photoBtns.AddComponent<RectTransform>();
            pbsRect.anchorMin = new Vector2(0.14f, 0f); pbsRect.anchorMax = new Vector2(0.86f, 0f); pbsRect.pivot = new Vector2(0.5f, 0f);
            pbsRect.sizeDelta = new Vector2(0f, 38f); pbsRect.anchoredPosition = new Vector2(0f, 2f);
            HorizontalLayoutGroup pbLay = photoBtns.AddComponent<HorizontalLayoutGroup>();
            pbLay.spacing = 12; pbLay.childControlWidth = true; pbLay.childForceExpandWidth = true;

            CreateButton(photoBtns.transform, "ClosePhotoBtn", "Put Down", AccentSage, 36f, () =>
            {
                StopActiveSpeech();
                SoundManager.Instance?.Play("paper_rustle", 0.65f);
                printerJamModal.SetActive(false);
                SyncModalLock();
            }, PaperWhite);

            printerPhotocopyPhaseObj = photoPhase.gameObject;
            printerJamModal = modal.gameObject;
            printerJamModal.SetActive(false);
        }

        // === REALISTIC HAND-HELD YELLOW LINED LEGAL PAD ON WOODEN CLIPBOARD ===
        private void BuildClipboardModal(Transform parent)
        {
            // Warm walnut wooden clipboard backing with soft drop shadow
            RectTransform board = CreatePanel(parent, "ClipboardModal", new Color(0.32f, 0.20f, 0.11f, 0.99f), raycast: true);
            board.anchorMin = new Vector2(0.30f, 0.10f); board.anchorMax = new Vector2(0.70f, 0.90f);
            board.offsetMin = Vector2.zero; board.offsetMax = Vector2.zero;
            Shadow boardShadow = board.gameObject.AddComponent<Shadow>();
            boardShadow.effectColor = new Color(0f, 0f, 0f, 0.55f);
            boardShadow.effectDistance = new Vector2(8f, -10f);

            // Brushed metallic spring clip at top center
            RectTransform metalClip = CreatePanel(board, "MetalClip", new Color(0.62f, 0.65f, 0.70f, 1f), raycast: false);
            metalClip.anchorMin = new Vector2(0.5f, 1f); metalClip.anchorMax = new Vector2(0.5f, 1f); metalClip.pivot = new Vector2(0.5f, 1f);
            metalClip.sizeDelta = new Vector2(164f, 36f); metalClip.anchoredPosition = new Vector2(0f, -6f);
            RectTransform clipClamp = CreatePanel(metalClip, "ClipClamp", new Color(0.46f, 0.49f, 0.54f, 1f), raycast: false);
            clipClamp.anchorMin = new Vector2(0.18f, 0.18f); clipClamp.anchorMax = new Vector2(0.82f, 0.68f);
            clipClamp.offsetMin = Vector2.zero; clipClamp.offsetMax = Vector2.zero;

            // Real pale-yellow blue-ruled red-margin legal pad sheet!
            GameObject padGo = new GameObject("YellowLegalPad");
            padGo.transform.SetParent(board, false);
            RectTransform paper = padGo.AddComponent<RectTransform>();
            paper.anchorMin = Vector2.zero; paper.anchorMax = Vector2.one;
            paper.offsetMin = new Vector2(20f, 58f); paper.offsetMax = new Vector2(-20f, -34f);
            RawImage padImg = padGo.AddComponent<RawImage>();
            padImg.texture = CreateLinedLegalPadTexture();
            padImg.raycastTarget = false;

            // Handwritten header on top margin
            Text hdrTxt = CreateText(paper, "PadHeader", "Daily Mailroom Register  —  Room 504", 19, new Color(0.14f, 0.20f, 0.36f), TextAnchor.MiddleLeft, false);
            if (handwritingFont != null) hdrTxt.font = handwritingFont;
            hdrTxt.fontStyle = FontStyle.Bold;
            RectTransform hRt = hdrTxt.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f); hRt.anchorMax = new Vector2(1f, 1f); hRt.pivot = new Vector2(0.5f, 1f);
            hRt.sizeDelta = new Vector2(0f, 52f); hRt.anchoredPosition = new Vector2(0f, -6f);
            hRt.offsetMin = new Vector2(68f, -58f); hRt.offsetMax = new Vector2(-18f, -6f);

            // Handwritten ballpoint ink notes aligned to the left red margin!
            Text bodyTxt = CreateText(paper, "PadNotes",
                "Filing Cabinet (left wall):\n\n" +
                "•  Drawer B-01 (Top) — IT & Archive\n" +
                "    2023–25 audit binders & spares\n\n" +
                "<color=#961C1C>★  Drawer B-02 (Middle) — Citizen Mail (3)</color>\n" +
                "    1. G. Bianchi (Milan) — Public Inquiry\n" +
                "<color=#961C1C>    2. A. Moretti — App Privacy Tip ★</color>\n" +
                "    3. C. Bellini (Bergamo) — Wellness Tip\n\n" +
                "•  Drawer B-03 (Bottom) — Desk Supplies\n" +
                "    stationery, archive notes & snacks\n\n" +
                "<i>Note to self: turn left (◄), open B-02\n" +
                "to review incoming citizen letters!</i>",
                16, new Color(0.13f, 0.19f, 0.34f), TextAnchor.UpperLeft, false);
            if (handwritingFont != null) bodyTxt.font = handwritingFont;
            bodyTxt.lineSpacing = 1.12f;
            RectTransform bRt = bodyTxt.GetComponent<RectTransform>();
            bRt.anchorMin = Vector2.zero; bRt.anchorMax = Vector2.one;
            bRt.offsetMin = new Vector2(68f, 16f); bRt.offsetMax = new Vector2(-18f, -66f);

            Button putDownBtn = CreateButton(board, "PutDownClipboard", "Put Notepad Down", PaperBtn, 38f, () =>
            {
                SoundManager.Instance?.Play("paper_rustle", 0.65f);
                clipboardModalPanel.SetActive(false);
                if (deskClipboard3D != null) deskClipboard3D.SetActive(true);
                SyncModalLock();
            }, InkPrimary);
            RectTransform pdRect = putDownBtn.GetComponent<RectTransform>();
            pdRect.anchorMin = new Vector2(0.18f, 0f); pdRect.anchorMax = new Vector2(0.82f, 0f); pdRect.pivot = new Vector2(0.5f, 0f);
            pdRect.sizeDelta = new Vector2(0f, 38f); pdRect.anchoredPosition = new Vector2(0f, 12f);

            clipboardModalPanel = board.gameObject;
            clipboardModalPanel.SetActive(false);
        }

        // === CLEAN SYMMETRICAL IVORY LETTER RISING FROM AN OPEN KRAFT ENVELOPE ===
        private void BuildAlexLetterModal(Transform parent)
        {
            RectTransform stage = CreatePanel(parent, "AlexLetterModal", new Color(0f, 0f, 0f, 0f), raycast: true, rounded: false);
            stage.anchorMin = new Vector2(0.20f, 0.06f); stage.anchorMax = new Vector2(0.80f, 0.87f);
            stage.offsetMin = Vector2.zero; stage.offsetMax = Vector2.zero;

            // 1. BACK OF OPEN KRAFT ENVELOPE (symmetrical, straight 0° — open V-flap peeks cleanly behind top!)
            GameObject envBackGo = new GameObject("EnvelopeBack");
            envBackGo.transform.SetParent(stage, false);
            RectTransform envBackRt = envBackGo.AddComponent<RectTransform>();
            envBackRt.anchorMin = new Vector2(0.02f, 0.00f); envBackRt.anchorMax = new Vector2(0.98f, 0.99f);
            envBackRt.offsetMin = Vector2.zero; envBackRt.offsetMax = Vector2.zero;
            RawImage envBackImg = envBackGo.AddComponent<RawImage>();
            kraftEnvelopeTex = CreateOpenEnvelopeTexture(new Color(0.78f, 0.65f, 0.43f, 1f));
            envBackImg.texture = kraftEnvelopeTex;
            envBackImg.raycastTarget = false;
            letterEnvelopeBackImg = envBackImg;
            Shadow envShadow = envBackGo.AddComponent<Shadow>();
            envShadow.effectColor = new Color(0f, 0f, 0f, 0.48f);
            envShadow.effectDistance = new Vector2(0f, -8f);

            // 2. CRISP TEXTURED IVORY STATIONERY LETTER RISING OUT OF THE ENVELOPE (straight & centered!)
            GameObject letterGo = new GameObject("LetterPaperSheet");
            letterGo.transform.SetParent(stage, false);
            RectTransform letter = letterGo.AddComponent<RectTransform>();
            letter.anchorMin = new Vector2(0.06f, 0.14f); letter.anchorMax = new Vector2(0.94f, 0.90f);
            letter.offsetMin = Vector2.zero; letter.offsetMax = Vector2.zero;
            RawImage letterRaw = letterGo.AddComponent<RawImage>();
            letterRaw.texture = CreateLetterStationeryTexture();
            letterRaw.raycastTarget = true;
            Outline letterBorder = letterGo.AddComponent<Outline>();
            letterBorder.effectColor = new Color(0.72f, 0.65f, 0.54f, 0.95f);
            letterBorder.effectDistance = new Vector2(1.2f, -1.2f);
            Shadow letterShadow = letterGo.AddComponent<Shadow>();
            letterShadow.effectColor = new Color(0f, 0f, 0f, 0.26f);
            letterShadow.effectDistance = new Vector2(0f, -5f);

            // Classic airmail / stationery dual top trim
            RectTransform topTrimA = CreatePanel(letter, "TopTrimA", AccentBurgundy, raycast: false, rounded: false);
            topTrimA.anchorMin = new Vector2(0f, 1f); topTrimA.anchorMax = new Vector2(1f, 1f); topTrimA.pivot = new Vector2(0.5f, 1f);
            topTrimA.sizeDelta = new Vector2(0f, 5f); topTrimA.anchoredPosition = Vector2.zero;

            RectTransform topTrimB = CreatePanel(letter, "TopTrimB", new Color(0.16f, 0.28f, 0.44f, 0.9f), raycast: false, rounded: false);
            topTrimB.anchorMin = new Vector2(0f, 1f); topTrimB.anchorMax = new Vector2(1f, 1f); topTrimB.pivot = new Vector2(0.5f, 1f);
            topTrimB.sizeDelta = new Vector2(0f, 2f); topTrimB.anchoredPosition = new Vector2(0f, -7f);

            // Letterhead & Postage Stamp Row
            Text postmark = CreateText(letter, "Postmark",
                "<b>FROM:</b>  Alex Moretti  (Milan, Italy)\n<b>TO:</b>  Digital Health Investigation Office  •  Drawer B-02",
                12, new Color(0.32f, 0.28f, 0.22f, 1f), TextAnchor.UpperLeft, false);
            if (monoFont != null) postmark.font = monoFont;
            postmark.lineSpacing = 1.25f;
            letterPostmarkText = postmark;
            RectTransform pmRt = postmark.GetComponent<RectTransform>();
            pmRt.anchorMin = new Vector2(0f, 1f); pmRt.anchorMax = new Vector2(0.72f, 1f); pmRt.pivot = new Vector2(0f, 1f);
            pmRt.offsetMin = new Vector2(32f, -60f); pmRt.offsetMax = new Vector2(0f, -18f);

            // Crisp Postage / Priority Stamp in top-right corner
            RectTransform stamp = CreatePanel(letter, "UrgentStamp", new Color(0.95f, 0.91f, 0.84f, 1f), raycast: false, rounded: false);
            Outline stOl = stamp.gameObject.AddComponent<Outline>();
            stOl.effectColor = AccentBurgundy; stOl.effectDistance = new Vector2(1.5f, -1.5f);
            stamp.anchorMin = new Vector2(1f, 1f); stamp.anchorMax = new Vector2(1f, 1f); stamp.pivot = new Vector2(1f, 1f);
            stamp.sizeDelta = new Vector2(142f, 42f); stamp.anchoredPosition = new Vector2(-30f, -18f);
            Text stTxt = CreateText(stamp, "StTxt", "<b>URGENT TIP</b>\n<size=9>EVIDENCE #letter_alex</size>", 11, AccentBurgundy, TextAnchor.MiddleCenter, false);
            SetFill(stTxt.GetComponent<RectTransform>(), 4f, 3f);
            letterStampText = stTxt;

            // Thin stationery rule under letterhead
            RectTransform hRule = CreatePanel(letter, "LetterRule", new Color(0.76f, 0.70f, 0.60f, 0.7f), raycast: false, rounded: false);
            hRule.anchorMin = new Vector2(0f, 1f); hRule.anchorMax = new Vector2(1f, 1f); hRule.pivot = new Vector2(0.5f, 1f);
            hRule.offsetMin = new Vector2(32f, -68f); hRule.offsetMax = new Vector2(-32f, -67f);

            // Crisp Fountain-Pen Serif Letter Body
            Text letterBody = CreateText(letter, "LetterBody",
                "Dear Digital Health Investigator,\n\n" +
                "Nobody listens when I warn them, so I'm sending this directly to your desk.\n\n" +
                "<color=#8B1A1E><b>\"VitaPulse is secretly selling everyone's private medical information!\"</b></color>\n\n" +
                "I stayed up all night researching it. Everyone keeps repeating corporate PR, " +
                "but I found an independent blog that finally exposes what's really going on.\n\n" +
                "Please check the link on your computer — don't let them sweep this under the rug.\n\n" +
                "<b>— Alex Moretti</b>",
                15, new Color(0.11f, 0.14f, 0.22f, 1f), TextAnchor.UpperLeft, false);
            if (headingFont != null) letterBody.font = headingFont;
            letterBody.fontStyle = FontStyle.Italic;
            letterBody.lineSpacing = 1.24f;
            letterBodyText = letterBody;
            RectTransform lbRt = letterBody.GetComponent<RectTransform>();
            lbRt.anchorMin = Vector2.zero; lbRt.anchorMax = Vector2.one;
            lbRt.offsetMin = new Vector2(34f, 76f); lbRt.offsetMax = new Vector2(-34f, -80f);

            // Clean P.S. URL Reference Note at bottom of the letter
            RectTransform urlSlip = CreatePanel(letter, "UrlSlip", new Color(0.94f, 0.90f, 0.80f, 1f), raycast: false, rounded: true);
            AddSubtleBorder(urlSlip.gameObject, new Color(0.72f, 0.64f, 0.48f, 0.9f));
            urlSlip.anchorMin = new Vector2(0f, 0f); urlSlip.anchorMax = new Vector2(1f, 0f); urlSlip.pivot = new Vector2(0.5f, 0f);
            urlSlip.offsetMin = new Vector2(32f, 18f); urlSlip.offsetMax = new Vector2(-32f, 68f);
            Text urlTxt = CreateText(urlSlip, "UrlTxt",
                "<b>P.S. — Blog URL logged for your Office PC:</b>\n<color=#7D2629>http://truth-health-watch.blog/vitapulse-exposed</color>",
                12, InkPrimary, TextAnchor.MiddleCenter, false);
            if (monoFont != null) urlTxt.font = monoFont;
            urlTxt.lineSpacing = 1.20f;
            SetFill(urlTxt.GetComponent<RectTransform>(), 12f, 4f);
            letterPsText = urlTxt;

            // 3. FRONT KRAFT ENVELOPE POCKET LIP CRADLING THE BOTTOM OF THE LETTER!
            RectTransform pocket = CreatePanel(stage, "EnvelopeFrontPocket", new Color(0.79f, 0.67f, 0.46f, 1f), raycast: true, rounded: false);
            letterEnvelopePocketImg = pocket.GetComponent<Image>();
            pocket.anchorMin = new Vector2(0.02f, 0.00f); pocket.anchorMax = new Vector2(0.98f, 0.16f);
            pocket.offsetMin = Vector2.zero; pocket.offsetMax = Vector2.zero;
            Outline pocketBorder = pocket.gameObject.AddComponent<Outline>();
            pocketBorder.effectColor = new Color(0.56f, 0.45f, 0.28f, 0.9f);
            pocketBorder.effectDistance = new Vector2(1.2f, -1.2f);

            // Crisp top crease shadow on the envelope pocket lip
            RectTransform pocketLip = CreatePanel(pocket, "PocketLipShadow", new Color(0.52f, 0.41f, 0.25f, 0.55f), raycast: false, rounded: false);
            pocketLip.anchorMin = new Vector2(0f, 1f); pocketLip.anchorMax = new Vector2(1f, 1f); pocketLip.pivot = new Vector2(0.5f, 1f);
            pocketLip.sizeDelta = new Vector2(0f, 3f); pocketLip.anchoredPosition = Vector2.zero;

            Button keepBtn = CreateButton(pocket, "KeepAlexLetterBtn", "✓  Keep Letter as Evidence", new Color(0.290f, 0.188f, 0.125f, 1f), 40f, () =>
            {
                SoundManager.Instance?.Play("paper_rustle", 0.65f);
                alexLetterModalPanel.SetActive(false);
                SyncModalLock();
                Action cb = onLetterKeepCallback;
                onLetterKeepCallback = null;
                cb?.Invoke();
            }, PaperWhite);
            Outline kbOl = keepBtn.gameObject.AddComponent<Outline>();
            kbOl.effectColor = new Color(0.76f, 0.60f, 0.28f, 0.65f); kbOl.effectDistance = new Vector2(1.2f, -1.2f);
            letterKeepBtnImg = keepBtn.GetComponent<Image>();
            keepBtn.GetComponentInChildren<Text>().fontStyle = FontStyle.Bold;
            letterKeepLabel = keepBtn.GetComponentInChildren<Text>();
            RectTransform kbRt = keepBtn.GetComponent<RectTransform>();
            kbRt.anchorMin = new Vector2(0.24f, 0.5f); kbRt.anchorMax = new Vector2(0.76f, 0.5f); kbRt.pivot = new Vector2(0.5f, 0.5f);
            kbRt.sizeDelta = new Vector2(0f, 40f); kbRt.anchoredPosition = Vector2.zero;

            alexLetterModalPanel = stage.gameObject;
            alexLetterModalPanel.SetActive(false);
        }

        private static Texture2D CreateOpenEnvelopeTexture(Color baseColor)
        {
            const int w = 256, h = 220;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / (h - 1);
                for (int x = 0; x < w; x++)
                {
                    float nx = (float)x / (w - 1);
                    // Top 22% is a realistic open triangular envelope flap!
                    float flapLine = 0.78f + (1f - Mathf.Abs(nx - 0.5f) * 2f) * 0.21f;
                    if (ny > flapLine)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }
                    float grain = (Mathf.PerlinNoise(x * 0.18f, y * 0.18f) - 0.5f) * 0.055f;
                    float flapDark = ny > 0.78f ? -0.055f : 0f;
                    float edgeDark = (nx < 0.03f || nx > 0.97f || ny < 0.03f) ? -0.06f : 0f;
                    float seamShadow = Mathf.Abs(ny - 0.78f) < 0.014f ? -0.08f : 0f;
                    float delta = grain + flapDark + edgeDark + seamShadow;
                    tex.SetPixel(x, y, new Color(
                        Mathf.Clamp01(baseColor.r + delta),
                        Mathf.Clamp01(baseColor.g + delta),
                        Mathf.Clamp01(baseColor.b + delta), 1f));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateLetterStationeryTexture()
        {
            const int w = 256, h = 320;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / (h - 1);
                for (int x = 0; x < w; x++)
                {
                    float nx = (float)x / (w - 1);
                    float edgeVig = Mathf.Pow(Mathf.Max(Mathf.Abs(nx - 0.5f), Mathf.Abs(ny - 0.5f)) * 2f, 3f) * 0.035f;
                    float fiber = (Mathf.PerlinNoise(x * 0.25f, y * 0.25f) - 0.5f) * 0.022f;
                    float r = Mathf.Clamp01(0.985f + fiber - edgeVig);
                    float g = Mathf.Clamp01(0.968f + fiber - edgeVig * 1.1f);
                    float b = Mathf.Clamp01(0.925f + fiber - edgeVig * 1.3f);
                    tex.SetPixel(x, y, new Color(r, g, b, 1f));
                }
            }
            tex.Apply();
            return tex;
        }

        private void BuildEvidenceDrawer(Transform parent)
        {
            RectTransform panel = CreatePanel(parent, "EvidenceDrawer", PaperBase, raycast: true);
            AddSubtleBorder(panel.gameObject, PaperBorder);
            panel.anchorMin = new Vector2(1f, 1f); panel.anchorMax = new Vector2(1f, 1f); panel.pivot = new Vector2(1f, 1f);
            panel.sizeDelta = new Vector2(320f, 440f); panel.anchoredPosition = new Vector2(-14f, -58f);

            VerticalLayoutGroup lay = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            lay.padding = new RectOffset(14, 14, 12, 12); lay.spacing = 6;
            lay.childControlHeight = false; lay.childForceExpandHeight = false;

            Text hdr = CreateText(panel, "Hdr", "COLLECTED EVIDENCE", 14, AccentBurgundy, TextAnchor.MiddleLeft, false);
            hdr.fontStyle = FontStyle.Bold; hdr.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 22f);

            CreateDividerLine(panel, PaperBorder);

            GameObject listObj = new GameObject("List");
            listObj.transform.SetParent(panel, false);
            listObj.AddComponent<RectTransform>().sizeDelta = new Vector2(292f, 200f);
            VerticalLayoutGroup lLay = listObj.AddComponent<VerticalLayoutGroup>();
            lLay.spacing = 5; lLay.childControlHeight = false; lLay.childForceExpandHeight = false;
            inventoryListParent = listObj.transform;

            RectTransform detailBox = CreatePanel(panel, "DetailBox", PaperCard, raycast: false);
            AddSubtleBorder(detailBox.gameObject, PaperBorder);
            detailBox.sizeDelta = new Vector2(292f, 136f);
            evidenceDetailText = CreateText(detailBox, "Detail", "Select a card above to inspect.", 12, InkPrimary, TextAnchor.UpperLeft, false);
            SetFill(evidenceDetailText.GetComponent<RectTransform>(), 10f, 8f);

            CreateButton(panel, "CloseInv", "Close", PaperBtn, 32f, () => inventoryDrawer.SetActive(false), InkPrimary);

            inventoryDrawer = panel.gameObject;
            inventoryDrawer.SetActive(false);
        }

        private void BuildDhliDrawer(Transform parent)
        {
            RectTransform panel = CreatePanel(parent, "DhliDrawer", PaperBase, raycast: true);
            AddSubtleBorder(panel.gameObject, PaperBorder);
            panel.anchorMin = new Vector2(1f, 1f); panel.anchorMax = new Vector2(1f, 1f); panel.pivot = new Vector2(1f, 1f);
            panel.sizeDelta = new Vector2(380f, 500f); panel.anchoredPosition = new Vector2(-14f, -98f);

            VerticalLayoutGroup lay = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            lay.padding = new RectOffset(16, 16, 14, 14); lay.spacing = 8;
            lay.childControlHeight = false; lay.childForceExpandHeight = false;

            Text hdr = CreateText(panel, "DhliHdr", "YOUR DHLI PROFILE", 15, AccentBurgundy, TextAnchor.MiddleLeft, false);
            hdr.fontStyle = FontStyle.Bold; hdr.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 22f);

            dhliSubtitleText = CreateText(panel, "DhliSub", "Default Baseline (50/50/50)", 11, InkMuted, TextAnchor.MiddleLeft, false);
            dhliSubtitleText.fontStyle = FontStyle.Italic;
            dhliSubtitleText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 16f);

            CreateSkillBarRow(panel, "RelBar", out relBarLabel, out relBarFill);
            relExplainText = CreateDhliExplain(panel);
            CreateSkillBarRow(panel, "PrivBar", out privBarLabel, out privBarFill);
            privExplainText = CreateDhliExplain(panel);
            CreateSkillBarRow(panel, "NavBar", out navBarLabel, out navBarFill);
            navExplainText = CreateDhliExplain(panel);

            dhliDetailText = CreateText(panel, "DhliText", "", 12, InkPrimary, TextAnchor.UpperLeft, false);
            dhliDetailText.GetComponent<RectTransform>().sizeDelta = new Vector2(348f, 74f);

            GameObject dhliBtnRow = new GameObject("DhliBtnRow");
            dhliBtnRow.transform.SetParent(panel, false);
            dhliBtnRow.AddComponent<RectTransform>().sizeDelta = new Vector2(328f, 34f);
            HorizontalLayoutGroup dBtnLay = dhliBtnRow.AddComponent<HorizontalLayoutGroup>();
            dBtnLay.spacing = 8; dBtnLay.childControlWidth = true; dBtnLay.childForceExpandWidth = true;
            dBtnLay.childControlHeight = true; dBtnLay.childForceExpandHeight = true;


            Button closeDhliBtn = CreateButton(dhliBtnRow.transform, "CloseDhli", "Close", PaperBtn, 32f, () => dhliDrawer.SetActive(false), InkPrimary);
            closeDhliBtn.GetComponent<LayoutElement>().flexibleWidth = 1f;

            dhliDrawer = panel.gameObject;
            dhliDrawer.SetActive(false);
        }

        private Text relExplainText, privExplainText, navExplainText;

        private Text CreateDhliExplain(Transform parent)
        {
            Text t = CreateText(parent, "Explain", "", 11, InkMuted, TextAnchor.UpperLeft, false);
            t.GetComponent<RectTransform>().sizeDelta = new Vector2(348f, 48f);
            t.lineSpacing = 1.05f;
            return t;
        }

        private static void SetDhliExplain(Text t, DhliDomain d)
        {
            if (t == null) return;
            t.text = $"{PersonalizationManager.GetDomainQuestion(d)}\n<color=#1F5E48>↑ {PersonalizationManager.GetDomainTip(d)}</color>";
        }

        /// <summary>DHLI button in the top bar: three coloured dots (R / P / N).</summary>
        private void RefreshDhliButton()
        {
            var pm = PersonalizationManager.Instance;
            if (dhliBtnText == null || pm == null) return;
            string Dot(int v) => $"<color=#{ColorUtility.ToHtmlStringRGB(GetDhliColorBright(v))}>●</color>";
            dhliBtnText.text = $"★ DHLI  {Dot(pm.reliabilityScore)}{Dot(pm.privacyScore)}{Dot(pm.navigationScore)}";
        }

        private static Color GetDhliColorBright(int score)
        {
            if (score < 45) return new Color(0.95f, 0.42f, 0.42f);
            if (score < 70) return new Color(0.98f, 0.78f, 0.32f);
            return new Color(0.45f, 0.90f, 0.62f);
        }

        private void CreateSkillBarRow(Transform parent, string name, out Text labelText, out Image fillImage)
        {
            GameObject row = new GameObject(name);
            row.transform.SetParent(parent, false);
            row.AddComponent<RectTransform>().sizeDelta = new Vector2(328f, 38f);
            VerticalLayoutGroup rLay = row.AddComponent<VerticalLayoutGroup>();
            rLay.spacing = 4; rLay.childControlHeight = false; rLay.childForceExpandHeight = false;

            labelText = CreateText(row.transform, "Lbl", "", 12, InkPrimary, TextAnchor.MiddleLeft, false);
            labelText.GetComponent<RectTransform>().sizeDelta = new Vector2(328f, 18f);

            RectTransform track = CreatePanel(row.transform, "Track", PaperBtn, raycast: false, rounded: false);
            track.sizeDelta = new Vector2(328f, 12f);
            Image trackImg = track.GetComponent<Image>();
            if (pillSprite != null) { trackImg.sprite = pillSprite; trackImg.type = Image.Type.Sliced; trackImg.pixelsPerUnitMultiplier = 2f; }

            RectTransform fillRt = CreatePanel(track, "Fill", AccentOchre, raycast: false, rounded: false);
            fillRt.anchorMin = Vector2.zero; fillRt.anchorMax = new Vector2(0.5f, 1f);
            fillRt.offsetMin = Vector2.zero; fillRt.offsetMax = Vector2.zero;
            fillImage = fillRt.GetComponent<Image>();
            if (pillSprite != null) { fillImage.sprite = pillSprite; fillImage.type = Image.Type.Sliced; fillImage.pixelsPerUnitMultiplier = 2f; }
        }

        private void BuildWelcomeModal(Transform parent)
        {
            RectTransform modal = CreatePanel(parent, "WelcomeModal", PaperBase, raycast: true);
            AddSubtleBorder(modal.gameObject, PaperBorder);
            modal.anchorMin = new Vector2(0.21f, 0.19f); modal.anchorMax = new Vector2(0.79f, 0.81f);
            modal.offsetMin = Vector2.zero; modal.offsetMax = Vector2.zero;

            VerticalLayoutGroup lay = modal.gameObject.AddComponent<VerticalLayoutGroup>();
            lay.padding = new RectOffset(32, 32, 24, 24); lay.spacing = 11;
            lay.childControlHeight = false; lay.childForceExpandHeight = false;

            RectTransform badgePill = CreatePanel(modal, "OfficeTag", PaperCard, raycast: false);
            badgePill.sizeDelta = new Vector2(0f, 24f);
            Text tagTxt = CreateText(badgePill, "Tag", "DIGITAL HEALTH INVESTIGATION OFFICE  •  CASE FILE #00", 11, AccentBurgundy, TextAnchor.MiddleCenter, false);
            tagTxt.fontStyle = FontStyle.Bold;
            SetFill(tagTxt.GetComponent<RectTransform>(), 8f, 2f);

            Text title = CreateText(modal, "T", "THE HEALTH FILES: CASE ZERO", 24, InkPrimary, TextAnchor.MiddleCenter, false);
            title.fontStyle = FontStyle.Bold; title.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 34f);

            CreateDividerLine(modal, PaperBorder);

            Text body = CreateText(modal, "B",
                "Investigate the viral health app <b>VitaPulse</b> and uncover the truth behind the claims.\n\n" +
                "•  <b>◄ / ► Arrows (or Q / E):</b> Turn around your 3D office\n" +
                "•  <b>Left-Click:</b> Phone, Live 3D Monitor OS, Books, Printer & Board\n" +
                "•  <b>Esc:</b> Back / Pause Menu",
                14, InkPrimary, TextAnchor.UpperLeft, false);
            body.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 134f);

            Button onbBtn = CreateButton(modal, "OnboardingBtn", "Personalize Profile", AccentBurgundy, 44f, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.6f);
                welcomePanel.SetActive(false);
                OpenOnboardingModal(fromPause: false);
            }, PaperWhite);
            onbBtn.GetComponentInChildren<Text>().fontStyle = FontStyle.Bold;

            CreateButton(modal, "StartBtn", "Play Now", PaperBtn, 40f, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.6f);
                welcomePanel.SetActive(false);
                if (modalBackdrop != null) modalBackdrop.SetActive(false);
                SyncModalLock();
            }, InkPrimary);

            welcomePanel = modal.gameObject;
            welcomePanel.SetActive(false);
        }

        private Action onDay0OnboardingCompleted;

        public void OpenOnboardingModalForDay0(Action onCompleted)
        {
            onDay0OnboardingCompleted = onCompleted;
            OpenOnboardingModal(fromPause: false);
        }

        private void OpenOnboardingModal(bool fromPause)
        {
            returnToPauseAfterOnboarding = fromPause;
            onboardingStep = 0;
            if (PersonalizationManager.Instance == null || !PersonalizationManager.Instance.onboardingCompleted)
            {
                onboardingAnswers[0] = 0;
                onboardingAnswers[1] = 0;
                onboardingAnswers[2] = 0;
            }
            RefreshOnboardingButtons();
            if (modalBackdrop != null) modalBackdrop.SetActive(true);
            bool showThemedBg = !fromPause && (Day1IntroController.Instance == null || !Day1IntroController.Instance.HasStartedIntro);
            if (onboardingBackdropObj != null) onboardingBackdropObj.SetActive(showThemedBg);
            onboardingPanel.SetActive(true);
            AnimateModalPopIn(onboardingPanel);
            SyncModalLock();
        }

        private void BuildOnboardingModal(Transform parent)
        {
            BuildOnboardingThemedBackdrop(parent);

            RectTransform modal = CreatePanel(parent, "OnboardingModal", PaperBase, raycast: true);
            AddSubtleBorder(modal.gameObject, PaperBorder);
            modal.anchorMin = new Vector2(0.18f, 0.12f); modal.anchorMax = new Vector2(0.82f, 0.88f);
            modal.offsetMin = Vector2.zero; modal.offsetMax = Vector2.zero;

            VerticalLayoutGroup lay = modal.gameObject.AddComponent<VerticalLayoutGroup>();
            lay.padding = new RectOffset(28, 28, 20, 20); lay.spacing = 10;
            lay.childControlWidth = true; lay.childForceExpandWidth = true;
            lay.childControlHeight = false; lay.childForceExpandHeight = false;

            // Top intake header + step counter
            GameObject headerRow = new GameObject("OnbHeaderRow");
            headerRow.transform.SetParent(modal, false);
            headerRow.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 24f);
            HorizontalLayoutGroup hLay = headerRow.AddComponent<HorizontalLayoutGroup>();
            hLay.spacing = 10; hLay.childControlWidth = true; hLay.childForceExpandWidth = false;
            hLay.childControlHeight = true; hLay.childForceExpandHeight = true;

            Text topTagTxt = CreateText(headerRow.transform, "Tag", "DAY 1 INTAKE  •  DHIO INVESTIGATOR CALIBRATION", 11, AccentBurgundy, TextAnchor.MiddleLeft, false);
            topTagTxt.fontStyle = FontStyle.Bold;
            topTagTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            onboardingStepBadgeText = CreateText(headerRow.transform, "StepBadge", "STEP 1 OF 3", 11, InkMuted, TextAnchor.MiddleRight, false);
            onboardingStepBadgeText.fontStyle = FontStyle.Bold;
            LayoutElement stepLe = onboardingStepBadgeText.gameObject.AddComponent<LayoutElement>();
            stepLe.minWidth = 110f; stepLe.flexibleWidth = 0f;

            // 4-segment progress bar (Q1, Q2, Q3, Badge)
            GameObject progRow = new GameObject("OnbProgressBar");
            progRow.transform.SetParent(modal, false);
            progRow.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 6f);
            HorizontalLayoutGroup pLay = progRow.AddComponent<HorizontalLayoutGroup>();
            pLay.spacing = 6; pLay.childControlWidth = true; pLay.childForceExpandWidth = true;
            pLay.childControlHeight = true; pLay.childForceExpandHeight = true;

            for (int i = 0; i < 4; i++)
            {
                RectTransform seg = CreatePanel(progRow.transform, $"ProgSeg_{i}", PaperBtn, raycast: false, rounded: false);
                Image segImg = seg.GetComponent<Image>();
                if (pillSprite != null) { segImg.sprite = pillSprite; segImg.type = Image.Type.Sliced; segImg.pixelsPerUnitMultiplier = 2f; }
                onboardingProgressSegments[i] = segImg;
            }

            CreateDividerLine(modal, PaperBorder);

            // ── VIEW A: SINGLE-QUESTION INTERACTIVE CARD (Steps 0..2) ──
            GameObject qView = new GameObject("OnboardingQuestionView");
            qView.transform.SetParent(modal, false);
            qView.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 368f);
            VerticalLayoutGroup qvLay = qView.AddComponent<VerticalLayoutGroup>();
            qvLay.spacing = 8;
            qvLay.childControlWidth = true; qvLay.childForceExpandWidth = true;
            qvLay.childControlHeight = false; qvLay.childForceExpandHeight = false;

            // Director Ferretti mini-briefing card
            RectTransform promptCard = CreatePanel(qView.transform, "PromptCard", PaperCard, raycast: false);
            AddSubtleBorder(promptCard.gameObject, PaperBorder);
            promptCard.sizeDelta = new Vector2(0f, 92f);
            HorizontalLayoutGroup pcLay = promptCard.gameObject.AddComponent<HorizontalLayoutGroup>();
            pcLay.padding = new RectOffset(14, 16, 12, 12); pcLay.spacing = 14;
            pcLay.childControlWidth = true; pcLay.childForceExpandWidth = false;
            pcLay.childControlHeight = true; pcLay.childForceExpandHeight = true;

            if (portraits.TryGetValue("supervisor", out Texture2D supTex) && supTex != null)
            {
                RectTransform portFrame = CreatePanel(promptCard, "SupervisorFrame", PaperBase, raycast: false);
                AddSubtleBorder(portFrame.gameObject, PaperBorder);
                LayoutElement pfLe = portFrame.gameObject.AddComponent<LayoutElement>();
                pfLe.minWidth = 68f; pfLe.preferredWidth = 68f; pfLe.flexibleWidth = 0f;

                GameObject rawGo = new GameObject("PortraitImg");
                rawGo.transform.SetParent(portFrame, false);
                RawImage rawImg = rawGo.AddComponent<RawImage>();
                rawImg.texture = supTex;
                rawImg.raycastTarget = false;
                SetFill(rawGo.GetComponent<RectTransform>(), 3f, 3f);
            }

            GameObject promptTextCol = new GameObject("PromptTextCol");
            promptTextCol.transform.SetParent(promptCard, false);
            promptTextCol.AddComponent<RectTransform>();
            LayoutElement ptLe = promptTextCol.AddComponent<LayoutElement>();
            ptLe.minWidth = 220f; ptLe.flexibleWidth = 1f;
            VerticalLayoutGroup ptLay = promptTextCol.AddComponent<VerticalLayoutGroup>();
            ptLay.spacing = 4;
            ptLay.childControlWidth = true; ptLay.childForceExpandWidth = true;
            ptLay.childControlHeight = false; ptLay.childForceExpandHeight = false;

            onboardingDomainTagText = CreateText(promptTextCol.transform, "DomainTag", onboardingDomains[0], 12, AccentBurgundy, TextAnchor.MiddleLeft, false);
            onboardingDomainTagText.fontStyle = FontStyle.Bold;
            onboardingDomainTagText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 18f);

            onboardingQuestionText = CreateText(promptTextCol.transform, "QuestionPrompt", onboardingPrompts[0], 16, InkPrimary, TextAnchor.UpperLeft, false);
            onboardingQuestionText.fontStyle = FontStyle.Bold;
            onboardingQuestionText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 48f);

            // 3 stacked tactile option cards (high-contrast cream paper + A/B/C badge)
            for (int opt = 0; opt < 3; opt++)
            {
                int levelVal = opt + 1;
                Button optBtn = CreateButton(qView.transform, $"ChoiceCard_{opt}", "", PaperCard, 72f, () =>
                {
                    OnOnboardingOptionSelected(levelVal);
                }, InkPrimary);

                Image btnImg = optBtn.GetComponent<Image>();
                AddSubtleBorder(optBtn.gameObject, PaperBorder);
                Text btnTxt = optBtn.GetComponentInChildren<Text>();
                btnTxt.alignment = TextAnchor.MiddleLeft;
                btnTxt.supportRichText = true;
                btnTxt.lineSpacing = 1.22f;
                SetFill(btnTxt.GetComponent<RectTransform>(), 20f, 8f);

                onboardingChoiceImages[opt] = btnImg;
                onboardingChoiceTexts[opt] = btnTxt;
            }

            Text microHint = CreateText(qView.transform, "MicroHint",
                "Choose the response closest to yours, then press Next → to continue.",
                12, new Color(0.24f, 0.20f, 0.16f, 1f), TextAnchor.MiddleCenter, false);
            microHint.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 20f);

            onboardingQuestionView = qView;

            // ── VIEW B: INVESTIGATOR BADGE SUMMARY (Step 3) ──
            GameObject bView = new GameObject("OnboardingBadgeView");
            bView.transform.SetParent(modal, false);
            bView.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 360f);
            VerticalLayoutGroup bvLay = bView.AddComponent<VerticalLayoutGroup>();
            bvLay.spacing = 10;
            bvLay.childControlWidth = true; bvLay.childForceExpandWidth = true;
            bvLay.childControlHeight = false; bvLay.childForceExpandHeight = false;

            RectTransform badgeCard = CreatePanel(bView.transform, "BadgeCard", PaperCard, raycast: false);
            onboardingBadgeOutline = badgeCard.gameObject.AddComponent<Outline>();
            onboardingBadgeOutline.effectColor = AccentSage;
            onboardingBadgeOutline.effectDistance = new Vector2(2f, -2f);
            badgeCard.sizeDelta = new Vector2(0f, 336f);

            VerticalLayoutGroup bcLay = badgeCard.gameObject.AddComponent<VerticalLayoutGroup>();
            bcLay.padding = new RectOffset(24, 24, 18, 18); bcLay.spacing = 10;
            bcLay.childControlWidth = true; bcLay.childForceExpandWidth = true;
            bcLay.childControlHeight = false; bcLay.childForceExpandHeight = false;

            Text badgeHeader = CreateText(badgeCard, "BadgeHeader", "OFFICIAL DHIO CREDENTIAL  •  INVESTIGATOR BADGE READY", 11, AccentBurgundy, TextAnchor.MiddleCenter, false);
            badgeHeader.fontStyle = FontStyle.Bold;
            badgeHeader.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 18f);

            onboardingBadgeModeText = CreateText(badgeCard, "BadgeMode", "BALANCED INVESTIGATOR", 22, InkPrimary, TextAnchor.MiddleCenter, false);
            onboardingBadgeModeText.fontStyle = FontStyle.Bold;
            onboardingBadgeModeText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 30f);

            onboardingBadgeDescText = CreateText(badgeCard, "BadgeDesc", "", 13, InkMuted, TextAnchor.MiddleCenter, false);
            onboardingBadgeDescText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 38f);

            CreateDividerLine(badgeCard, PaperBorder);

            string[] barNames = { "Reliability", "Privacy", "Navigation" };
            for (int i = 0; i < 3; i++)
            {
                GameObject row = new GameObject($"BadgeBar_{barNames[i]}");
                row.transform.SetParent(badgeCard, false);
                row.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 40f);
                VerticalLayoutGroup rLay = row.AddComponent<VerticalLayoutGroup>();
                rLay.spacing = 4;
                rLay.childControlWidth = true; rLay.childForceExpandWidth = true;
                rLay.childControlHeight = false; rLay.childForceExpandHeight = false;

                onboardingBadgeBarLabels[i] = CreateText(row.transform, "Lbl", barNames[i], 12, InkPrimary, TextAnchor.MiddleLeft, false);
                onboardingBadgeBarLabels[i].GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 18f);

                RectTransform track = CreatePanel(row.transform, "Track", PaperBtn, raycast: false, rounded: false);
                track.sizeDelta = new Vector2(0f, 12f);
                Image trackImg = track.GetComponent<Image>();
                if (pillSprite != null) { trackImg.sprite = pillSprite; trackImg.type = Image.Type.Sliced; trackImg.pixelsPerUnitMultiplier = 2f; }

                RectTransform fillRt = CreatePanel(track, "Fill", AccentOchre, raycast: false, rounded: false);
                fillRt.anchorMin = Vector2.zero; fillRt.anchorMax = new Vector2(0.55f, 1f);
                fillRt.offsetMin = Vector2.zero; fillRt.offsetMax = Vector2.zero;
                onboardingBadgeBarFills[i] = fillRt.GetComponent<Image>();
                if (pillSprite != null) { onboardingBadgeBarFills[i].sprite = pillSprite; onboardingBadgeBarFills[i].type = Image.Type.Sliced; onboardingBadgeBarFills[i].pixelsPerUnitMultiplier = 2f; }
            }

            onboardingBadgeView = bView;
            onboardingBadgeView.SetActive(false);

            // ── FOOTER ACTIONS ──
            GameObject actionRow = new GameObject("OnbActions");
            actionRow.transform.SetParent(modal, false);
            actionRow.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 46f);
            HorizontalLayoutGroup aLay = actionRow.AddComponent<HorizontalLayoutGroup>();
            aLay.spacing = 10; aLay.childControlWidth = true; aLay.childForceExpandWidth = true;
            aLay.childControlHeight = true; aLay.childForceExpandHeight = true;

            Button backBtn = CreateButton(actionRow.transform, "SkipOnbBtn", "Skip", PaperBtn, 44f, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.5f);
                if (onboardingStep > 0)
                {
                    onboardingStep--;
                    RefreshOnboardingButtons();
                }
                else if (returnToPauseAfterOnboarding)
                {
                    OpenPauseMenu();
                }
                else
                {
                    onboardingPanel.SetActive(false);
                    if (modalBackdrop != null) modalBackdrop.SetActive(false);
                    if (Day1IntroController.Instance != null && !Day1IntroController.Instance.HasStartedIntro)
                    {
                        Day1IntroController.Instance.PlayMorningArrivalIntro(() =>
                        {
                            if (onboardingBackdropObj != null) onboardingBackdropObj.SetActive(false);
                        });
                    }
                    else
                    {
                        if (onboardingBackdropObj != null) onboardingBackdropObj.SetActive(false);
                        SyncModalLock();
                    }
                }
            }, InkPrimary);
            onboardingBackBtnText = backBtn.GetComponentInChildren<Text>();
            backBtn.GetComponent<LayoutElement>().flexibleWidth = 1.2f;

            Button saveBtn = CreateButton(actionRow.transform, "SaveOnbBtn", "Next  →", AccentBurgundy, 44f, () =>
            {
                if (onboardingStep < 3)
                {
                    if (onboardingAnswers[onboardingStep] <= 0) return;
                    SoundManager.Instance?.Play("ui_click", 0.5f);
                    onboardingStep++;
                    if (onboardingStep == 3) SoundManager.Instance?.Play("evidence_unlock", 0.45f);
                    RefreshOnboardingButtons();
                    return;
                }

                SoundManager.Instance?.Play("evidence_unlock", 0.7f);
                int r = onboardingAnswers[0] > 0 ? onboardingAnswers[0] : 2;
                int p = onboardingAnswers[1] > 0 ? onboardingAnswers[1] : 2;
                int n = onboardingAnswers[2] > 0 ? onboardingAnswers[2] : 2;
                PersonalizationManager.Instance?.ApplyOnboardingSelfCheck(r, p, n);
                RefreshDhliDrawer();
                string mode = PersonalizationManager.Instance != null ? PersonalizationManager.Instance.GetAssignedModeLabel() : "Investigator";
                ShowToast($"Badge issued: {mode}! Focus: {PersonalizationManager.Instance?.GetWeakestDomain()}.");

                if (returnToPauseAfterOnboarding)
                {
                    OpenPauseMenu();
                }
                else if (onDay0OnboardingCompleted != null)
                {
                    onboardingPanel.SetActive(false);
                    if (modalBackdrop != null) modalBackdrop.SetActive(false);
                    if (onboardingBackdropObj != null) onboardingBackdropObj.SetActive(false);
                    SyncModalLock();
                    Action cb = onDay0OnboardingCompleted;
                    onDay0OnboardingCompleted = null;
                    cb.Invoke();
                }
                else
                {
                    onboardingPanel.SetActive(false);
                    if (modalBackdrop != null) modalBackdrop.SetActive(false);
                    if (Day1IntroController.Instance != null && !Day1IntroController.Instance.HasStartedIntro)
                    {
                        Day1IntroController.Instance.PlayMorningArrivalIntro(() =>
                        {
                            if (onboardingBackdropObj != null) onboardingBackdropObj.SetActive(false);
                        });
                    }
                    else
                    {
                        if (onboardingBackdropObj != null) onboardingBackdropObj.SetActive(false);
                        SyncModalLock();
                    }
                }
            }, PaperWhite);
            onboardingSaveBtn = saveBtn;
            onboardingSaveBtnBg = saveBtn.GetComponent<Image>();
            onboardingSaveBtnText = saveBtn.GetComponentInChildren<Text>();
            onboardingSaveBtnText.fontStyle = FontStyle.Bold;
            saveBtn.GetComponent<LayoutElement>().flexibleWidth = 2.4f;

            onboardingPanel = modal.gameObject;
            onboardingPanel.SetActive(false);
        }

        private void OnOnboardingOptionSelected(int levelVal)
        {
            if (onboardingStep < 0 || onboardingStep > 2) return;
            SoundManager.Instance?.Play("ui_click", 0.55f);
            onboardingAnswers[onboardingStep] = levelVal;
            RefreshOnboardingButtons();
        }

        private void RefreshOnboardingButtons()
        {
            bool isSummary = onboardingStep >= 3;

            if (onboardingStepBadgeText != null)
            {
                onboardingStepBadgeText.text = isSummary ? "BADGE READY" : $"STEP {onboardingStep + 1} OF 3";
                onboardingStepBadgeText.color = isSummary ? AccentSage : InkMuted;
            }

            for (int i = 0; i < 4; i++)
            {
                if (onboardingProgressSegments[i] == null) continue;
                if (i < onboardingStep) onboardingProgressSegments[i].color = AccentSage;
                else if (i == onboardingStep) onboardingProgressSegments[i].color = AccentBurgundy;
                else onboardingProgressSegments[i].color = PaperBtn;
            }

            if (onboardingQuestionView != null) onboardingQuestionView.SetActive(!isSummary);
            if (onboardingBadgeView != null) onboardingBadgeView.SetActive(isSummary);

            if (!isSummary)
            {
                int q = Mathf.Clamp(onboardingStep, 0, 2);
                if (onboardingDomainTagText != null) onboardingDomainTagText.text = onboardingDomains[q];
                if (onboardingQuestionText != null) onboardingQuestionText.text = onboardingPrompts[q];

                string[] letterBadges = { "A", "B", "C" };
                for (int opt = 0; opt < 3; opt++)
                {
                    bool isSelected = onboardingAnswers[q] == opt + 1;
                    if (onboardingChoiceImages[opt] != null)
                        onboardingChoiceImages[opt].color = isSelected ? AccentSage : PaperCard;

                    if (onboardingChoiceTexts[opt] != null)
                    {
                        string badge = isSelected ? "[✓]" : $"[{letterBadges[opt]}]";
                        string badgeColor = isSelected ? "#FFFFFF" : "#7D2629";
                        string descColor = isSelected ? "#F5FBF7" : "#2D261F";
                        onboardingChoiceTexts[opt].color = isSelected ? PaperWhite : InkPrimary;
                        onboardingChoiceTexts[opt].text =
                            $"<size=15><b><color={badgeColor}>{badge}</color>   {onboardingChoiceTitles[q, opt]}</b></size>\n" +
                            $"<size=13><color={descColor}>{onboardingChoiceDescs[q, opt]}</color></size>";
                    }
                }
            }
            else
            {
                bool anyLow = onboardingAnswers[0] == 1 || onboardingAnswers[1] == 1 || onboardingAnswers[2] == 1;
                bool allHigh = onboardingAnswers[0] == 3 && onboardingAnswers[1] == 3 && onboardingAnswers[2] == 3;

                if (anyLow)
                {
                    string focus = onboardingAnswers[0] == 1 ? "Reliability"
                        : (onboardingAnswers[1] == 1 ? "Privacy" : "Navigation");
                    if (onboardingBadgeModeText != null) { onboardingBadgeModeText.text = "GUIDED INVESTIGATOR"; onboardingBadgeModeText.color = AccentBurgundy; }
                    if (onboardingBadgeDescText != null) onboardingBadgeDescText.text = $"Extra adaptive hints enabled early.\nPrimary training focus: <b>{focus}</b>.";
                    if (onboardingBadgeOutline != null) onboardingBadgeOutline.effectColor = AccentBurgundy;
                }
                else if (allHigh)
                {
                    if (onboardingBadgeModeText != null) { onboardingBadgeModeText.text = "INDEPENDENT ANALYST"; onboardingBadgeModeText.color = AccentSage; }
                    if (onboardingBadgeDescText != null) onboardingBadgeDescText.text = "Minimal scaffolding — solve clues on your own.\nAdaptive tips activate only if you get stuck.";
                    if (onboardingBadgeOutline != null) onboardingBadgeOutline.effectColor = AccentSage;
                }
                else
                {
                    if (onboardingBadgeModeText != null) { onboardingBadgeModeText.text = "BALANCED INVESTIGATOR"; onboardingBadgeModeText.color = AccentOchre; }
                    if (onboardingBadgeDescText != null) onboardingBadgeDescText.text = "Standard investigator hints enabled.\nYour profile adapts live as you audit cases.";
                    if (onboardingBadgeOutline != null) onboardingBadgeOutline.effectColor = AccentOchre;
                }

                string[] domainLabels = { "Source Reliability (Case 01 · Alex)", "App Privacy (Case 02 · Sofia)", "Portal Navigation (Case 03 · Daniel)" };
                for (int i = 0; i < 3; i++)
                {
                    int ans = onboardingAnswers[i];
                    float pct = ans == 1 ? 0.38f : (ans == 3 ? 0.72f : 0.55f);
                    string lvl = ans == 1 ? "Low  •  Guided" : (ans == 3 ? "High  •  Independent" : "Balanced");
                    Color col = ans == 1 ? AccentBurgundy : (ans == 3 ? AccentSage : AccentOchre);

                    if (onboardingBadgeBarLabels[i] != null)
                        onboardingBadgeBarLabels[i].text = $"<b>{domainLabels[i]}</b>  —  {lvl}";
                    if (onboardingBadgeBarFills[i] != null)
                    {
                        onboardingBadgeBarFills[i].color = col;
                        RectTransform rt = onboardingBadgeBarFills[i].rectTransform;
                        rt.anchorMax = new Vector2(pct, 1f);
                    }
                }
            }

            if (onboardingBackBtnText != null)
            {
                if (onboardingStep == 0)
                    onboardingBackBtnText.text = returnToPauseAfterOnboarding ? "←  Back" : "Skip";
                else if (isSummary)
                    onboardingBackBtnText.text = "←  Edit Answers";
                else
                    onboardingBackBtnText.text = "←  Previous";
            }

            bool canAdvance = isSummary || (onboardingStep >= 0 && onboardingStep <= 2 && onboardingAnswers[onboardingStep] > 0);

            if (onboardingSaveBtn != null)
                onboardingSaveBtn.interactable = canAdvance;

            if (onboardingSaveBtnText != null)
            {
                if (!isSummary)
                {
                    if (!canAdvance) onboardingSaveBtnText.text = "Select an option";
                    else onboardingSaveBtnText.text = onboardingStep == 2 ? "View Badge  →" : "Next  →";
                }
                else
                {
                    onboardingSaveBtnText.text = returnToPauseAfterOnboarding ? "Save Badge & Back" : "STAMP BADGE & START";
                }
                onboardingSaveBtnText.color = canAdvance ? PaperWhite : InkMuted;
            }

            if (onboardingSaveBtnBg != null)
            {
                if (!canAdvance) onboardingSaveBtnBg.color = PaperBtn;
                else onboardingSaveBtnBg.color = isSummary ? AccentSage : AccentBurgundy;
            }
        }

        private void BuildCaseCompleteModal(Transform parent)
        {
            RectTransform modal = CreatePanel(parent, "CaseCompleteModal", PaperBase, raycast: true);
            AddSubtleBorder(modal.gameObject, PaperBorder);
            modal.anchorMin = new Vector2(0.16f, 0.14f); modal.anchorMax = new Vector2(0.84f, 0.86f);
            modal.offsetMin = Vector2.zero; modal.offsetMax = Vector2.zero;

            VerticalLayoutGroup lay = modal.gameObject.AddComponent<VerticalLayoutGroup>();
            lay.padding = new RectOffset(30, 30, 22, 22); lay.spacing = 10;
            lay.childControlHeight = false; lay.childForceExpandHeight = false;

            RectTransform topTag = CreatePanel(modal, "CCTag", PaperCard, raycast: false);
            topTag.sizeDelta = new Vector2(0f, 24f);
            Text tagTxt = CreateText(topTag, "Tag", "CASE 01 CLOSED  •  EVIDENCE PINNED TO BOARD", 11, AccentSage, TextAnchor.MiddleCenter, false);
            tagTxt.fontStyle = FontStyle.Bold;
            SetFill(tagTxt.GetComponent<RectTransform>(), 8f, 2f);

            Text title = CreateText(modal, "CCTitle", "CASE 01 COMPLETE: ALEX MORETTI", 22, InkPrimary, TextAnchor.MiddleCenter, false);
            title.fontStyle = FontStyle.Bold; title.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 30f);

            CreateDividerLine(modal, PaperBorder);

            GameObject bodyRow = new GameObject("CCRow");
            bodyRow.transform.SetParent(modal, false);
            bodyRow.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 255f);
            HorizontalLayoutGroup rLay = bodyRow.AddComponent<HorizontalLayoutGroup>();
            rLay.spacing = 18; rLay.childControlWidth = true; rLay.childForceExpandWidth = false;
            rLay.childControlHeight = false; rLay.childForceExpandHeight = false;

            RectTransform pFrame = CreatePanel(bodyRow.transform, "CCPortraitFrame", PaperCard, raycast: false);
            AddSubtleBorder(pFrame.gameObject, PaperBorder);
            pFrame.sizeDelta = new Vector2(144f, 144f);
            LayoutElement pLe = pFrame.gameObject.AddComponent<LayoutElement>();
            pLe.minWidth = 144f; pLe.preferredWidth = 144f; pLe.flexibleWidth = 0f;

            GameObject raw = new GameObject("Raw");
            raw.transform.SetParent(pFrame, false);
            SetFill(raw.AddComponent<RectTransform>(), 5f, 5f);
            caseCompletePortrait = raw.AddComponent<RawImage>();

            caseCompleteSummaryText = CreateText(bodyRow.transform, "CCSummary", "", 13, InkPrimary, TextAnchor.UpperLeft, false);
            caseCompleteSummaryText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 250f);
            LayoutElement sLe = caseCompleteSummaryText.gameObject.AddComponent<LayoutElement>();
            sLe.minWidth = 240f; sLe.flexibleWidth = 1f;

            GameObject ccBtns = new GameObject("CCButtonsRow");
            ccBtns.transform.SetParent(modal, false);
            ccBtns.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 44f);
            HorizontalLayoutGroup ccLay = ccBtns.AddComponent<HorizontalLayoutGroup>();
            ccLay.spacing = 12; ccLay.childControlWidth = true; ccLay.childForceExpandWidth = true;
            ccLay.childControlHeight = true; ccLay.childForceExpandHeight = true;

            Button replayBtn = CreateButton(ccBtns.transform, "ReplayCase01Btn", "↺ Replay Case 01 Shift", PaperBtn, 44f, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.6f);
                caseCompletePanel.SetActive(false);
                if (modalBackdrop != null) modalBackdrop.SetActive(false);
                SyncModalLock();
                MissionManager.Instance?.ResetForCase01Replay();
            }, InkPrimary);
            replayBtn.GetComponentInChildren<Text>().fontStyle = FontStyle.Bold;
            // Hidden: a replay kept the week's Rumor and DHLI changes and only made them worse.
            replayBtn.gameObject.SetActive(false);

            Button contBtn = CreateButton(ccBtns.transform, "ContinueCase02Btn", "Continue to Case 02 (Sofia) →", AccentSage, 44f, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.6f);
                caseCompletePanel.SetActive(false);
                if (modalBackdrop != null) modalBackdrop.SetActive(false);
                SyncModalLock();
            }, PaperWhite);
            contBtn.GetComponentInChildren<Text>().fontStyle = FontStyle.Bold;

            caseCompletePanel = modal.gameObject;
            caseCompletePanel.SetActive(false);
        }

        private void BuildPhoneModal(Transform parent)
        {
            RectTransform modal = CreatePanel(parent, "PhoneModal", PaperBase, raycast: true);
            AddSubtleBorder(modal.gameObject, PaperBorder);
            modal.anchorMin = new Vector2(0.15f, 0.25f); modal.anchorMax = new Vector2(0.85f, 0.75f);
            modal.offsetMin = Vector2.zero; modal.offsetMax = Vector2.zero;
            phoneModalRect = modal;

            VerticalLayoutGroup lay = modal.gameObject.AddComponent<VerticalLayoutGroup>();
            lay.padding = new RectOffset(24, 24, 16, 16); lay.spacing = 10;
            lay.childControlWidth = true; lay.childForceExpandWidth = true;
            lay.childControlHeight = false; lay.childForceExpandHeight = false;

            // Top Telephone Call Header (Speaker Name + Live Call Badge)
            GameObject hdrRow = new GameObject("PhoneHdrRow");
            hdrRow.transform.SetParent(modal, false);
            hdrRow.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 30f);
            HorizontalLayoutGroup hdrLay = hdrRow.AddComponent<HorizontalLayoutGroup>();
            hdrLay.spacing = 12; hdrLay.childControlWidth = true; hdrLay.childForceExpandWidth = false;
            hdrLay.childControlHeight = true; hdrLay.childForceExpandHeight = true;

            phoneSpeakerText = CreateText(hdrRow.transform, "Speaker", "TELEPHONE", 19, AccentBurgundy, TextAnchor.MiddleLeft, false);
            phoneSpeakerText.fontStyle = FontStyle.Bold;
            phoneSpeakerText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            RectTransform livePill = CreatePanel(hdrRow.transform, "LiveCallPill", AccentSage, raycast: false);
            LayoutElement lpLe = livePill.gameObject.AddComponent<LayoutElement>();
            lpLe.minWidth = 166f; lpLe.preferredWidth = 166f; lpLe.flexibleWidth = 0f;
            Text liveTxt = CreateText(livePill, "LiveTxt", "●  LIVE CALL  ·  LINE 1", 11, PaperWhite, TextAnchor.MiddleCenter, false);
            liveTxt.fontStyle = FontStyle.Bold;
            SetFill(liveTxt.GetComponent<RectTransform>(), 8f, 2f);

            // Timed Interrogation Patience Bar (hidden on normal calls)
            RectTransform patBar = CreatePanel(modal, "PatienceBar", PaperCard, raycast: false);
            AddSubtleBorder(patBar.gameObject, PaperBorder);
            patBar.sizeDelta = new Vector2(0f, 22f);
            RectTransform patFillRt = CreatePanel(patBar, "PatienceFill", AccentSage, raycast: false);
            patFillRt.anchorMin = Vector2.zero; patFillRt.anchorMax = Vector2.one;
            patFillRt.offsetMin = new Vector2(2f, 2f); patFillRt.offsetMax = new Vector2(-2f, -2f);
            phonePatienceFill = patFillRt.GetComponent<Image>();
            phonePatienceLabel = CreateText(patBar, "PatienceLbl", "ALEX PATIENCE: 30s", 11, PaperWhite, TextAnchor.MiddleCenter, false);
            phonePatienceLabel.fontStyle = FontStyle.Bold;
            SetFill(phonePatienceLabel.GetComponent<RectTransform>(), 6f, 1f);
            phonePatienceBarObj = patBar.gameObject;
            phonePatienceBarObj.SetActive(false);

            CreateDividerLine(modal, PaperBorder);

            GameObject row = new GameObject("Row");
            row.transform.SetParent(modal, false);
            phoneRowRect = row.AddComponent<RectTransform>();
            phoneRowRect.sizeDelta = new Vector2(0f, 210f);
            HorizontalLayoutGroup rLay = row.AddComponent<HorizontalLayoutGroup>();
            rLay.spacing = 18; rLay.childControlWidth = true; rLay.childForceExpandWidth = false;
            rLay.childControlHeight = false; rLay.childForceExpandHeight = false;

            RectTransform frame = CreatePanel(row.transform, "PortraitFrame", PaperWhite, raycast: false);
            AddSubtleBorder(frame.gameObject, PaperBorder);
            frame.sizeDelta = new Vector2(112f, 112f);
            // cream frame that matches the paper card behind it
            LayoutElement fLe = frame.gameObject.AddComponent<LayoutElement>();
            fLe.minWidth = 112f; fLe.preferredWidth = 112f; fLe.flexibleWidth = 0f;
            GameObject photoMask = new GameObject("PhotoMask");
            photoMask.transform.SetParent(frame, false);
            SetFill(photoMask.AddComponent<RectTransform>(), 5, 5);
            photoMask.AddComponent<RectMask2D>();
            GameObject raw = new GameObject("Raw");
            raw.transform.SetParent(photoMask.transform, false);
            SetFill(raw.AddComponent<RectTransform>(), 0, 0);
            phonePortraitImage = raw.AddComponent<RawImage>();
            raw.AddComponent<HealthFiles.Day2.UvCoverFit>().focusY = 0.62f;
            phonePortraitFrame = frame.gameObject;

            RectTransform bodyBox = CreatePanel(row.transform, "DialogueClickBox", PaperWhite, raycast: true);
            AddSubtleBorder(bodyBox.gameObject, PaperBorder);
            bodyBox.sizeDelta = new Vector2(0f, 206f);
            phoneBodyBoxRect = bodyBox;
            LayoutElement bLe = bodyBox.gameObject.AddComponent<LayoutElement>();
            bLe.minWidth = 240f; bLe.flexibleWidth = 1f;
            Button skipClickBtn = bodyBox.gameObject.AddComponent<Button>();
            skipClickBtn.targetGraphic = bodyBox.GetComponent<Image>();
            skipClickBtn.onClick.AddListener(CompleteTypewriterImmediately);

            phoneBodyText = CreateText(bodyBox, "Body", "", 15, InkPrimary, TextAnchor.UpperLeft, false);
            phoneBodyText.lineSpacing = 1.2f;
            SetFill(phoneBodyText.GetComponent<RectTransform>(), 14f, 12f);
            phoneBodyText.resizeTextForBestFit = true;
            phoneBodyText.resizeTextMinSize = 11;
            phoneBodyText.resizeTextMaxSize = 15;

            phoneSkipHintText = CreateText(bodyBox, "SkipHint", "Click to reveal »", 11, InkMuted, TextAnchor.LowerRight, false);
            phoneSkipHintText.fontStyle = FontStyle.Italic;
            SetFill(phoneSkipHintText.GetComponent<RectTransform>(), 12f, 8f);
            phoneSkipHintText.gameObject.SetActive(false);

            phoneFeedbackText = CreateText(modal, "Feedback", "", 13, AccentSage, TextAnchor.UpperLeft, false);
            phoneFeedbackText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 46f);

            GameObject box = new GameObject("ObjBtns");
            box.transform.SetParent(modal, false);
            box.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 196f);
            VerticalLayoutGroup bLay = box.AddComponent<VerticalLayoutGroup>();
            bLay.spacing = 4; bLay.childControlHeight = false; bLay.childForceExpandHeight = false;
            objectionButtonContainer = box.transform;

            // Footer row: subtle hint on left + crisp red End Call button on right
            GameObject footRow = new GameObject("PhoneFootRow");
            footRow.transform.SetParent(modal, false);
            footRow.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 40f);
            HorizontalLayoutGroup fLay = footRow.AddComponent<HorizontalLayoutGroup>();
            fLay.spacing = 12; fLay.childControlWidth = true; fLay.childForceExpandWidth = false;
            fLay.childControlHeight = true; fLay.childForceExpandHeight = true;

            Text callHint = CreateText(footRow.transform, "CallHint", "", 12, InkMuted, TextAnchor.MiddleLeft, false);
            callHint.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            Button hangUpBtn = CreateButton(footRow.transform, "HangUpBtn", "✕  End Call", AccentBurgundy, 38f, () =>
            {
                interrogationActive = false;
                StopActiveSpeech();
                SoundManager.Instance?.Play("ui_click", 0.5f);
                phonePanel.SetActive(false);
                SyncModalLock();
            }, PaperWhite);
            hangUpBtn.GetComponentInChildren<Text>().fontStyle = FontStyle.Bold;
            LayoutElement huLe = hangUpBtn.GetComponent<LayoutElement>();
            huLe.minWidth = 176f; huLe.preferredWidth = 176f; huLe.flexibleWidth = 0f;

            phonePanel = modal.gameObject;
            phonePanel.SetActive(false);
        }

        private void BuildDocModal(Transform parent)
        {
            RectTransform modal = CreatePanel(parent, "DocModal", PaperBase, raycast: true);
            AddSubtleBorder(modal.gameObject, PaperBorder);
            modal.anchorMin = new Vector2(0.20f, 0.14f); modal.anchorMax = new Vector2(0.80f, 0.86f);
            modal.offsetMin = Vector2.zero; modal.offsetMax = Vector2.zero;

            VerticalLayoutGroup lay = modal.gameObject.AddComponent<VerticalLayoutGroup>();
            lay.padding = new RectOffset(28, 28, 22, 20); lay.spacing = 12;
            lay.childControlWidth = true; lay.childForceExpandWidth = true;
            lay.childControlHeight = true; lay.childForceExpandHeight = false;

            docModalTitle = CreateText(modal, "T", "DOCUMENT", 19, AccentBurgundy, TextAnchor.MiddleLeft, false);
            docModalTitle.fontStyle = FontStyle.Bold;
            LayoutElement titleLe = docModalTitle.gameObject.AddComponent<LayoutElement>();
            titleLe.minHeight = 32f; titleLe.preferredHeight = 32f; titleLe.flexibleHeight = 0f;

            RectTransform divider = CreatePanel(modal, "Divider", PaperBorder, raycast: false, rounded: false);
            LayoutElement divLe = divider.gameObject.AddComponent<LayoutElement>();
            divLe.minHeight = 2f; divLe.preferredHeight = 2f; divLe.flexibleHeight = 0f;

            // Scrollable Parchment Sheet Container (never overflows over Close button!)
            RectTransform scrollBox = CreatePanel(modal, "DocScrollBox", PaperWhite, raycast: true);
            AddSubtleBorder(scrollBox.gameObject, new Color(0.76f, 0.69f, 0.59f, 0.85f));
            LayoutElement sbLe = scrollBox.gameObject.AddComponent<LayoutElement>();
            sbLe.minHeight = 180f; sbLe.flexibleHeight = 1f;

            ScrollRect sr = scrollBox.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 32f;
            sr.inertia = true;

            GameObject viewportGo = new GameObject("Viewport");
            viewportGo.transform.SetParent(scrollBox, false);
            RectTransform vpRt = viewportGo.AddComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero; vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = new Vector2(2f, 2f); vpRt.offsetMax = new Vector2(-14f, -2f);
            viewportGo.AddComponent<RectMask2D>();
            Image vpHit = viewportGo.AddComponent<Image>();
            vpHit.color = new Color(0f, 0f, 0f, 0f);
            vpHit.raycastTarget = true;

            GameObject contentGo = new GameObject("Content");
            contentGo.transform.SetParent(viewportGo.transform, false);
            RectTransform ctRt = contentGo.AddComponent<RectTransform>();
            ctRt.anchorMin = new Vector2(0f, 1f); ctRt.anchorMax = new Vector2(1f, 1f);
            ctRt.pivot = new Vector2(0.5f, 1f);
            ctRt.offsetMin = Vector2.zero; ctRt.offsetMax = Vector2.zero;

            VerticalLayoutGroup ctLay = contentGo.AddComponent<VerticalLayoutGroup>();
            ctLay.padding = new RectOffset(18, 16, 14, 16);
            ctLay.childControlWidth = true; ctLay.childForceExpandWidth = true;
            ctLay.childControlHeight = true; ctLay.childForceExpandHeight = false;

            ContentSizeFitter ctFitter = contentGo.AddComponent<ContentSizeFitter>();
            ctFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            ctFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            docModalBody = CreateText(contentGo.transform, "B", "", 15, InkPrimary, TextAnchor.UpperLeft, false);
            docModalBody.lineSpacing = 1.28f;

            // Visible Vertical Scrollbar on right edge of the paper sheet
            GameObject sbTrackGo = new GameObject("VerticalScrollbar");
            sbTrackGo.transform.SetParent(scrollBox, false);
            RectTransform sbTrackRt = sbTrackGo.AddComponent<RectTransform>();
            sbTrackRt.anchorMin = new Vector2(1f, 0f); sbTrackRt.anchorMax = new Vector2(1f, 1f);
            sbTrackRt.pivot = new Vector2(1f, 0.5f);
            sbTrackRt.offsetMin = new Vector2(-12f, 6f); sbTrackRt.offsetMax = new Vector2(-4f, -6f);
            Image sbTrackImg = sbTrackGo.AddComponent<Image>();
            sbTrackImg.color = new Color(0.86f, 0.80f, 0.70f, 0.75f);

            GameObject sbSlideGo = new GameObject("SlidingArea");
            sbSlideGo.transform.SetParent(sbTrackGo.transform, false);
            RectTransform sbSlideRt = sbSlideGo.AddComponent<RectTransform>();
            sbSlideRt.anchorMin = Vector2.zero; sbSlideRt.anchorMax = Vector2.one;
            sbSlideRt.offsetMin = Vector2.zero; sbSlideRt.offsetMax = Vector2.zero;

            GameObject sbHandleGo = new GameObject("Handle");
            sbHandleGo.transform.SetParent(sbSlideGo.transform, false);
            RectTransform sbHandleRt = sbHandleGo.AddComponent<RectTransform>();
            sbHandleRt.anchorMin = Vector2.zero; sbHandleRt.anchorMax = Vector2.one;
            sbHandleRt.offsetMin = Vector2.zero; sbHandleRt.offsetMax = Vector2.zero;
            Image sbHandleImg = sbHandleGo.AddComponent<Image>();
            sbHandleImg.color = new Color(0.50f, 0.17f, 0.23f, 0.80f);

            Scrollbar vBar = sbTrackGo.AddComponent<Scrollbar>();
            vBar.direction = Scrollbar.Direction.BottomToTop;
            vBar.handleRect = sbHandleRt;
            vBar.targetGraphic = sbHandleImg;

            sr.viewport = vpRt;
            sr.content = ctRt;
            sr.verticalScrollbar = vBar;
            sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            docModalScrollRect = sr;

            Button closeBtn = CreateButton(modal, "CloseDoc", "Close", new Color(0.502f, 0.169f, 0.231f, 1f), 40f, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.5f);
                docModalPanel.SetActive(false);
                SyncModalLock();
            }, PaperWhite);
            closeBtn.GetComponentInChildren<Text>().fontStyle = FontStyle.Bold;
            LayoutElement closeLe = closeBtn.GetComponent<LayoutElement>();
            if (closeLe != null) closeLe.flexibleHeight = 0f;

            docModalPanel = modal.gameObject;
            docModalPanel.SetActive(false);
        }

        private void BuildPauseModal(Transform parent)
        {
            RectTransform modal = CreatePanel(parent, "PauseModal", PaperBase, raycast: true);
            AddSubtleBorder(modal.gameObject, PaperBorder);
            modal.anchorMin = new Vector2(0.12f, 0.12f); modal.anchorMax = new Vector2(0.88f, 0.88f);
            modal.offsetMin = Vector2.zero; modal.offsetMax = Vector2.zero;

            VerticalLayoutGroup rootLay = modal.gameObject.AddComponent<VerticalLayoutGroup>();
            rootLay.padding = new RectOffset(28, 28, 20, 20); rootLay.spacing = 10;
            rootLay.childControlHeight = false; rootLay.childForceExpandHeight = false;

            RectTransform topTag = CreatePanel(modal, "PauseTag", PaperCard, raycast: false);
            topTag.sizeDelta = new Vector2(0f, 22f);
            Text tagTxt = CreateText(topTag, "Tag", "CASE ZERO  •  PAUSED", 11, AccentBurgundy, TextAnchor.MiddleCenter, false);
            tagTxt.fontStyle = FontStyle.Bold;
            SetFill(tagTxt.GetComponent<RectTransform>(), 8f, 2f);

            Text title = CreateText(modal, "PauseTitle", "MENU", 22, InkPrimary, TextAnchor.MiddleCenter, false);
            title.fontStyle = FontStyle.Bold; title.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 28f);

            CreateDividerLine(modal, PaperBorder);

            GameObject bodyCols = new GameObject("PauseCols");
            bodyCols.transform.SetParent(modal, false);
            bodyCols.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 395f);
            HorizontalLayoutGroup colsLay = bodyCols.AddComponent<HorizontalLayoutGroup>();
            colsLay.spacing = 18;
            colsLay.childControlWidth = true; colsLay.childForceExpandWidth = false;
            colsLay.childControlHeight = true; colsLay.childForceExpandHeight = true;

            GameObject leftCol = new GameObject("LeftCol");
            leftCol.transform.SetParent(bodyCols.transform, false);
            leftCol.AddComponent<RectTransform>();
            LayoutElement leftLe = leftCol.AddComponent<LayoutElement>();
            leftLe.minWidth = 260f; leftLe.flexibleWidth = 1f;

            // VIEW 1: Main Pause Actions
            GameObject mainView = new GameObject("PauseMainView");
            mainView.transform.SetParent(leftCol.transform, false);
            SetFill(mainView.AddComponent<RectTransform>(), 0f, 0f);
            VerticalLayoutGroup mLay = mainView.AddComponent<VerticalLayoutGroup>();
            mLay.padding = new RectOffset(0, 0, 6, 0); mLay.spacing = 11;
            mLay.childControlWidth = true; mLay.childForceExpandWidth = true;
            mLay.childControlHeight = false; mLay.childForceExpandHeight = false;

            Button resumeBtn = CreateButton(mainView.transform, "ResumeBtn", "▶  Continue", AccentBurgundy, 46f, ClosePauseMenu, PaperWhite);
            resumeBtn.GetComponentInChildren<Text>().fontStyle = FontStyle.Bold;

            CreateButton(mainView.transform, "OptionsBtn", "⚙  Settings", PaperBtn, 44f, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.5f);
                pauseMainView.SetActive(false);
                pauseOptionsView.SetActive(true);
                RefreshAudioUI();
            }, InkPrimary);

            CreateButton(mainView.transform, "PauseRecalBtn", "★  DHLI Profile", PaperBtn, 44f, () =>
            {
                // Shows the live profile. It no longer re-runs the Day 0 self-check: that reset every score
                // earned during the week back to the questionnaire values.
                ClosePauseMenu();
                if (inventoryDrawer != null) inventoryDrawer.SetActive(false);
                if (dhliDrawer != null) dhliDrawer.SetActive(true);
                RefreshDhliDrawer();
            }, InkPrimary);

            CreateButton(mainView.transform, "MainMenuBtn", "⌂  Main Menu", PaperBtn, 44f, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.5f);
                if (pausePanel != null) pausePanel.SetActive(false);
                if (modalBackdrop != null) modalBackdrop.SetActive(false);
                SyncModalLock();
                MainMenuOverlay.Instance?.ShowFromGame();
            }, InkPrimary);

            CreateButton(mainView.transform, "QuitBtn", "✕  Quit to Desktop", PaperCard, 44f, QuitGame, AccentBurgundy);

            Text pauseFoot = CreateText(mainView.transform, "PauseFoot", "<i>Esc: back to the game</i>", 12, InkMuted, TextAnchor.MiddleCenter, false);
            pauseFoot.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 24f);
            pauseMainView = mainView;

            // VIEW 2: Options, Audio & Controls
            GameObject optView = new GameObject("PauseOptionsView");
            optView.transform.SetParent(leftCol.transform, false);
            SetFill(optView.AddComponent<RectTransform>(), 0f, 0f);
            VerticalLayoutGroup oLay = optView.AddComponent<VerticalLayoutGroup>();
            oLay.padding = new RectOffset(0, 0, 6, 0); oLay.spacing = 10;
            oLay.childControlWidth = true; oLay.childForceExpandWidth = true;
            oLay.childControlHeight = false; oLay.childForceExpandHeight = false;

            CreatePauseSliderRow(optView.transform, "Master", () => GameSettings.Master, GameSettings.SetMaster);
            CreatePauseSliderRow(optView.transform, "Music", () => GameSettings.Music, GameSettings.SetMusic);
            CreatePauseSliderRow(optView.transform, "Effects", () => GameSettings.Sfx, GameSettings.SetSfx);

            Button optMuteBtn = CreateButton(optView.transform, "OptMuteBtn", "Sound: ON", PaperBtn, 32f, () =>
            {
                GameSettings.SetMuted(!GameSettings.Muted);
                if (!GameSettings.Muted) SoundManager.Instance?.Play("ui_click", 0.5f);
                RefreshAudioUI();
            }, InkPrimary);
            optionsMuteBtnText = optMuteBtn.GetComponentInChildren<Text>();

            Button fsBtn = CreateButton(optView.transform, "OptFullscreenBtn", "Display: Fullscreen", PaperBtn, 32f, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.5f);
                pauseWantFullscreen = !pauseWantFullscreen;
                GameSettings.SetFullscreen(pauseWantFullscreen);
                RefreshAudioUI();
            }, InkPrimary);
            optionsFullscreenBtnText = fsBtn.GetComponentInChildren<Text>();

            Button gfxBtn = CreateButton(optView.transform, "OptGraphicsBtn", "Graphics: High", PaperBtn, 32f, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.5f);
                GameSettings.SetGraphics((GameSettings.GraphicsTier + 1) % 3);
                RefreshAudioUI();
            }, InkPrimary);
            optionsGraphicsBtnText = gfxBtn.GetComponentInChildren<Text>();

            Button txtBtn = CreateButton(optView.transform, "OptTextBtn", "Text size: Normal", PaperBtn, 32f, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.5f);
                GameSettings.SetLargeText(!GameSettings.LargeText);
                RefreshAudioUI();
            }, InkPrimary);
            optionsTextSizeBtnText = txtBtn.GetComponentInChildren<Text>();

            Text ctrlTxt = CreateText(optView.transform, "CtrlTxt", "<b>Controls:</b>  Click to interact  ·  Q / E or ◄ ► to turn  ·  Esc to go back", 11, InkMuted, TextAnchor.MiddleCenter, false);
            ctrlTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 22f);

            Button backMenuBtn = CreateButton(optView.transform, "BackToPauseBtn", "←  Back", AccentBurgundy, 40f, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.5f);
                pauseOptionsView.SetActive(false);
                pauseMainView.SetActive(true);
            }, PaperWhite);
            backMenuBtn.GetComponentInChildren<Text>().fontStyle = FontStyle.Bold;

            pauseOptionsView = optView;
            pauseOptionsView.SetActive(false);

            // RIGHT COLUMN: Live Case Dossier
            RectTransform rightCol = CreatePanel(bodyCols.transform, "DossierCol", PaperCard, raycast: false);
            AddSubtleBorder(rightCol.gameObject, PaperBorder);
            LayoutElement rightLe = rightCol.gameObject.AddComponent<LayoutElement>();
            rightLe.minWidth = 300f; rightLe.flexibleWidth = 1.15f;

            VerticalLayoutGroup rLay = rightCol.gameObject.AddComponent<VerticalLayoutGroup>();
            rLay.padding = new RectOffset(16, 16, 14, 14); rLay.spacing = 12;
            rLay.childControlWidth = true; rLay.childForceExpandWidth = true;
            rLay.childControlHeight = false; rLay.childForceExpandHeight = false;

            CreateDossierCard(rightCol, "RankCard", AccentBurgundy, 44f, out Transform rankContent);
            pauseRankText = CreateText(rankContent, "RankTxt", "<b>RANK: ROOKIE INVESTIGATOR</b>", 13, InkPrimary, TextAnchor.MiddleLeft, false);
            pauseRankText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 26f);

            CreateDossierCard(rightCol, "ProgCard", AccentOchre, 118f, out Transform progContent);
            pauseProgressLabel = CreateText(progContent, "ProgLbl", "<b>CASE 01: ALEX</b>", 13, InkPrimary, TextAnchor.MiddleLeft, false);
            pauseProgressLabel.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 22f);

            RectTransform pTrack = CreatePanel(progContent, "ProgTrack", PaperBtn, raycast: false, rounded: false);
            pTrack.sizeDelta = new Vector2(0f, 12f);
            if (pillSprite != null) { pTrack.GetComponent<Image>().sprite = pillSprite; pTrack.GetComponent<Image>().type = Image.Type.Sliced; pTrack.GetComponent<Image>().pixelsPerUnitMultiplier = 2f; }

            RectTransform pFill = CreatePanel(pTrack, "ProgFill", AccentBurgundy, raycast: false, rounded: false);
            pFill.anchorMin = Vector2.zero; pFill.anchorMax = new Vector2(0.3f, 1f);
            pFill.offsetMin = Vector2.zero; pFill.offsetMax = Vector2.zero;
            pauseProgressFill = pFill.GetComponent<Image>();
            if (pillSprite != null) { pauseProgressFill.sprite = pillSprite; pauseProgressFill.type = Image.Type.Sliced; pauseProgressFill.pixelsPerUnitMultiplier = 2f; }

            pauseNextObjectiveText = CreateText(progContent, "NextObj", "", 12, InkPrimary, TextAnchor.UpperLeft, false);
            pauseNextObjectiveText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 48f);

            CreateDossierCard(rightCol, "ClueCard", AccentSage, 150f, out Transform clueContent);
            pauseCluesAndDhliText = CreateText(clueContent, "ClueDhli", "", 12, InkPrimary, TextAnchor.UpperLeft, false);
            pauseCluesAndDhliText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 126f);

            pausePanel = modal.gameObject;
            pausePanel.SetActive(false);
        }

        private RectTransform CreateDossierCard(Transform parent, string name, Color accentColor, float height, out Transform contentParent)
        {
            RectTransform card = CreatePanel(parent, name, PaperBase, raycast: false);
            AddSubtleBorder(card.gameObject, PaperBorder);
            card.sizeDelta = new Vector2(0f, height);

            HorizontalLayoutGroup row = card.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(0, 12, 0, 0); row.spacing = 10;
            row.childControlWidth = true; row.childForceExpandWidth = false;
            row.childControlHeight = true; row.childForceExpandHeight = true;

            RectTransform stripe = CreatePanel(card, "Stripe", accentColor, raycast: false, rounded: false);
            LayoutElement sLe = stripe.gameObject.AddComponent<LayoutElement>();
            sLe.minWidth = 4f; sLe.preferredWidth = 4f; sLe.flexibleWidth = 0f;

            GameObject content = new GameObject("Content");
            content.transform.SetParent(card, false);
            content.AddComponent<RectTransform>();
            LayoutElement cLe = content.AddComponent<LayoutElement>();
            cLe.minWidth = 180f; cLe.flexibleWidth = 1f;

            VerticalLayoutGroup cLay = content.AddComponent<VerticalLayoutGroup>();
            cLay.padding = new RectOffset(2, 2, 10, 10); cLay.spacing = 6;
            cLay.childControlWidth = true; cLay.childForceExpandWidth = true;
            cLay.childControlHeight = false; cLay.childForceExpandHeight = false;

            contentParent = content.transform;
            return card;
        }

        private void BuildObjectionSplash(Transform parent)
        {
            // Dedicated top-most canvas (sortingOrder 95) so the unified stamp renders cleanly above Day 1-4 modals
            GameObject cGo = new GameObject("ObjectionSplashCanvas");
            cGo.transform.SetParent(transform, false);
            Canvas c = cGo.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.pixelPerfect = true;
            c.sortingOrder = 95;
            CanvasScaler cs = cGo.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920f, 1080f);
            cs.matchWidthOrHeight = 0.5f;

            Color wineBg = new Color(0.388f, 0.122f, 0.173f, 0.96f);
            Color goldCol = new Color(0.761f, 0.600f, 0.278f, 1f);

            RectTransform stamp = CreatePanel(cGo.transform, "ObjectionStampCard", wineBg, raycast: false);
            stamp.anchorMin = stamp.anchorMax = new Vector2(0.5f, 0.5f);
            stamp.pivot = new Vector2(0.5f, 0.5f);
            stamp.sizeDelta = new Vector2(960f, 236f);
            stamp.anchoredPosition = Vector2.zero;
            stamp.localRotation = Quaternion.Euler(0f, 0f, -3.5f);

            Outline outerGold = stamp.gameObject.AddComponent<Outline>();
            outerGold.effectColor = goldCol;
            outerGold.effectDistance = new Vector2(3.5f, -3.5f);
            Shadow drop = stamp.gameObject.AddComponent<Shadow>();
            drop.effectColor = new Color(0f, 0f, 0f, 0.72f);
            drop.effectDistance = new Vector2(0f, -14f);

            // Subtle inner gold stamp border (solid darker wine fill so UI Outline renders crisply)
            RectTransform inner = CreatePanel(stamp, "InnerStampFrame", new Color(0.325f, 0.095f, 0.140f, 0.96f), raycast: false);
            inner.anchorMin = Vector2.zero; inner.anchorMax = Vector2.one;
            inner.offsetMin = new Vector2(16f, 16f); inner.offsetMax = new Vector2(-16f, -16f);
            Outline innerGold = inner.gameObject.AddComponent<Outline>();
            innerGold.effectColor = new Color(goldCol.r, goldCol.g, goldCol.b, 0.65f);
            innerGold.effectDistance = new Vector2(1.8f, -1.8f);

            // Large, commanding white bold-italic OBJECTION! only (no subtitle)
            objectionSplashText = CreateText(inner, "Splash", "OBJECTION!", 106, Color.white, TextAnchor.MiddleCenter, false);
            if (headingFont != null) objectionSplashText.font = headingFont;
            objectionSplashText.fontStyle = FontStyle.BoldAndItalic;
            Shadow txtShadow = objectionSplashText.gameObject.AddComponent<Shadow>();
            txtShadow.effectColor = new Color(0.12f, 0.03f, 0.05f, 0.92f);
            txtShadow.effectDistance = new Vector2(3f, -5f);
            SetFill(objectionSplashText.GetComponent<RectTransform>(), 12f, 6f);

            objectionSplashGroup = stamp.gameObject.AddComponent<CanvasGroup>();
            objectionSplashRect = stamp;
            objectionSplashPanel = stamp.gameObject;
            objectionSplashPanel.SetActive(false);
        }

        private static Sprite CreateRoundedSprite(int size, int radius)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] pixels = new Color[size * size];
            float r = radius;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = 0f;
                    float dy = 0f;
                    if (x < r) dx = r - x - 0.5f;
                    else if (x >= size - r) dx = x - (size - r) + 0.5f;

                    if (y < r) dy = r - y - 0.5f;
                    else if (y >= size - r) dy = y - (size - r) + 0.5f;

                    float alpha = 1f;
                    if (dx > 0f && dy > 0f)
                    {
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        alpha = Mathf.Clamp01(r - dist + 0.5f);
                    }
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();

            return Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius)
            );
        }

        private void CreateDividerLine(Transform parent, Color color)
        {
            RectTransform line = CreatePanel(parent, "Divider", color, raycast: false, rounded: false);
            line.sizeDelta = new Vector2(0f, 1.5f);
        }

        private static void AddSubtleBorder(GameObject go, Color borderColor)
        {
            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = borderColor;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
        }

        private static void SetFill(RectTransform rt, float padX, float padY)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY); rt.offsetMax = new Vector2(-padX, -padY);
        }

        private RectTransform CreatePanel(Transform parent, string name, Color bgColor, bool raycast, bool rounded = true)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = bgColor;
            img.raycastTarget = raycast;
            if (rounded && roundedSprite != null && bgColor.a > 0.01f)
            {
                img.sprite = roundedSprite;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 2f;
            }
            return go.GetComponent<RectTransform>();
        }

        private Text CreateText(Transform parent, string name, string content, int fontSize, Color color, TextAnchor align, bool raycast)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Text txt = go.AddComponent<Text>();
            txt.font = (fontSize >= 18 && headingFont != null) ? headingFont : uiFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = align;
            txt.supportRichText = true;
            txt.raycastTarget = raycast;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        private Button CreateButton(Transform parent, string name, string label, Color bgColor, float height, UnityEngine.Events.UnityAction onClick, Color? textColor = null)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, height);

            LayoutElement le = go.AddComponent<LayoutElement>();
            le.minHeight = height; le.preferredHeight = height;

            Image img = go.AddComponent<Image>();
            img.color = bgColor;
            if (roundedSprite != null)
            {
                img.sprite = roundedSprite;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 2f;
            }

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.94f, 0.92f, 0.89f, 1f);
            cb.pressedColor = new Color(0.84f, 0.81f, 0.77f, 1f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            btn.onClick.AddListener(onClick);

            GameObject txtGo = new GameObject("Label");
            txtGo.transform.SetParent(go.transform, false);
            SetFill(txtGo.AddComponent<RectTransform>(), 10f, 2f);

            Text txt = txtGo.AddComponent<Text>();
            txt.font = uiFont;
            txt.text = label;
            txt.fontSize = 13;
            txt.color = textColor ?? PaperWhite;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = 10;
            txt.resizeTextMaxSize = 13;
            txt.raycastTarget = false;

            return btn;
        }

        private void BuildOnboardingThemedBackdrop(Transform parent)
        {
            GameObject bgObj = new GameObject("OnboardingThemedBackdrop");
            bgObj.transform.SetParent(parent, false);
            RectTransform bgRt = bgObj.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;

            RawImage raw = bgObj.AddComponent<RawImage>();
            raw.texture = CreateOnboardingWallpaperTexture();
            raw.color = Color.white;
            raw.raycastTarget = true;

            RectTransform topRule = CreatePanel(bgObj.transform, "TopGoldRule", new Color(0.78f, 0.72f, 0.61f, 0.30f), raycast: false, rounded: false);
            topRule.anchorMin = new Vector2(0.06f, 0.935f); topRule.anchorMax = new Vector2(0.94f, 0.935f);
            topRule.sizeDelta = new Vector2(0f, 1.5f);

            Text hdr = CreateText(bgObj.transform, "IntakeTopHdr",
                "DIGITAL HEALTH INVESTIGATION OFFICE  •  PERSONNEL INTAKE & CLEARANCE",
                12, new Color(0.784f, 0.725f, 0.608f, 0.92f), TextAnchor.MiddleCenter, false);
            hdr.fontStyle = FontStyle.Bold;
            RectTransform hRt = hdr.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0.08f, 0.94f); hRt.anchorMax = new Vector2(0.92f, 0.985f);
            hRt.offsetMin = Vector2.zero; hRt.offsetMax = Vector2.zero;

            RectTransform botRule = CreatePanel(bgObj.transform, "BotGoldRule", new Color(0.49f, 0.56f, 0.64f, 0.25f), raycast: false, rounded: false);
            botRule.anchorMin = new Vector2(0.06f, 0.065f); botRule.anchorMax = new Vector2(0.94f, 0.065f);
            botRule.sizeDelta = new Vector2(0f, 1.5f);

            Text ftr = CreateText(bgObj.transform, "IntakeBotFtr",
                "MILAN HQ  •  FLOOR 5  •  ROOM 504 ASSIGNMENT",
                11, new Color(0.486f, 0.557f, 0.639f, 0.90f), TextAnchor.MiddleCenter, false);
            RectTransform fRt = ftr.GetComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0.08f, 0.015f); fRt.anchorMax = new Vector2(0.92f, 0.06f);
            fRt.offsetMin = Vector2.zero; fRt.offsetMax = Vector2.zero;

            onboardingBackdropObj = bgObj;
            onboardingBackdropObj.SetActive(false);
        }

        private static Texture2D CreateOnboardingWallpaperTexture()
        {
            const int w = 512;
            const int h = 288;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            Color cornerCol = new Color(0.035f, 0.075f, 0.118f, 1f); // #09131E
            Color centerCol = new Color(0.075f, 0.149f, 0.220f, 1f); // #132638
            Color gridCol   = new Color(0.220f, 0.741f, 0.973f, 0.045f);
            Color[] pixels = new Color[w * h];

            for (int y = 0; y < h; y++)
            {
                float ny = (y / (float)(h - 1)) * 2f - 1f;
                bool isGridY = (y % 32) == 0;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x / (float)(w - 1)) * 2f - 1f;
                    float radial = Mathf.Clamp01(1f - Mathf.Sqrt(nx * nx * 0.72f + ny * ny * 0.95f));
                    Color c = Color.Lerp(cornerCol, centerCol, radial * radial);
                    if (isGridY || (x % 32) == 0)
                    {
                        c = Color.Lerp(c, new Color(gridCol.r, gridCol.g, gridCol.b, 1f), gridCol.a);
                    }
                    pixels[y * w + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }
    }
}
