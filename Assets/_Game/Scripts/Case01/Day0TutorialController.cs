using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles
{
    public enum Day0Step
    {
        NotStarted,
        NarratedOpening,
        MeetFerrettiDoor,
        DhliSelfCheck,
        OfficeTour,
        ManualReading,
        ManualQuiz,
        File1Audit,
        FerrettiFinalCall,
        HallwayTvTeaser,
        Completed
    }

    /// <summary>
    /// Day 0 · Monday · First Morning (Gameplay Spec — Cinematic Meeting Room 505 + 9-step tutorial, zero scene edits):
    /// 1. Narrated Opening (VitaPulse viral Gazette, Vito pop-up, Ferretti SMS)
    /// 2. Walk-In Cinematic into Meeting Room 505 across the hall -> face-to-face with 3D Director Elena Ferretti
    /// 3. Face-to-Face 3-question DHLI interview in Meeting Room 505 (lower-third editorial bar so 3D Ferretti stays clearly visible!)
    ///    -> Ferretti approves your investigator mode & sends you across the hall via Walk-Across Cinematic to Room 504 Desk!
    /// 4. Office Tour — Visit all 7 stations (phone, PC, cabinet, shelf, printer, board, mug), 1 tooltip each
    /// 5. Bookshelf — Opens the real two-page hardcover MDHA Manual (and all 3 reference books!)
    /// 6. Phone — Ferretti's 3-question pop quiz (wrong answer opens real hardcover Manual on the right spread, retry)
    /// 7. Top Drawer (B-01) — Manila folder Practice File 1, audit & angled green VERIFIED rubber stamp -> practice_verified
    /// 8. Phone — Ferretti warns: Alex Moretti will call tomorrow
    /// 9. Hallway TV — "VitaPulse passes a million downloads" -> Day 0 ends -> Day 1 begins!
    /// </summary>
    public class Day0TutorialController : MonoBehaviour
    {
        public static Day0TutorialController Instance { get; private set; }

        public Day0Step CurrentStep { get; private set; } = Day0Step.NotStarted;
        public bool IsActive => CurrentStep != Day0Step.NotStarted && CurrentStep != Day0Step.Completed;
        public bool IsCinematicPlaying { get; private set; }
        public bool IsModalOpen =>
            (modalRoot != null && modalRoot.activeSelf) ||
            (meetingBarRoot != null && meetingBarRoot.activeSelf) ||
            IsCinematicPlaying;
        public bool IsPhoneRinging =>
            (CurrentStep == Day0Step.ManualQuiz || CurrentStep == Day0Step.FerrettiFinalCall) &&
            !IsModalOpen &&
            (CaseZeroHUD.Instance == null || !CaseZeroHUD.Instance.HasAnyModalOpen);

        // Editorial Aged-Parchment Palette (1:1 with CaseZeroHUD)
        private static readonly Color PaperBase      = new Color(0.875f, 0.835f, 0.765f, 0.99f);
        private static readonly Color PaperCard      = new Color(0.824f, 0.773f, 0.686f, 1f);
        private static readonly Color PaperBtn       = new Color(0.765f, 0.706f, 0.612f, 1f);
        private static readonly Color PaperWhite     = new Color(0.950f, 0.920f, 0.860f, 1f);
        private static readonly Color PaperBorder    = new Color(0.56f, 0.49f, 0.39f, 0.95f);
        private static readonly Color InkPrimary     = new Color(0.11f, 0.12f, 0.14f, 1f);
        private static readonly Color InkMuted       = new Color(0.30f, 0.29f, 0.27f, 1f);
        private static readonly Color AccentBurgundy = new Color(0.49f, 0.15f, 0.16f, 1f);
        private static readonly Color AccentSage     = new Color(0.62f, 0.43f, 0.16f, 1f); // Burnished Antique Gold-Bronze (#9E6D28) — harmonizes with burgundy & gold trim!
        private static readonly Color AccentOchre    = new Color(0.58f, 0.39f, 0.12f, 1f);
        private static readonly Color GoldTrim       = new Color(0.76f, 0.60f, 0.28f, 1f);
        private static readonly Color StickyYellow   = new Color(0.969f, 0.929f, 0.741f, 0.98f); // #F7EDBD

        private readonly HashSet<string> visitedStations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly (string key, string label, string tooltip)[] TourStations =
        {
            ("phone",   "Desk Phone",     "Incoming citizen calls, Director Ferretti briefings, and live OBJECTION! rounds."),
            ("pc",      "Office PC",      "HealthOS 26.2 workstation: inspect websites, run audits, and read DHIO Mail/Chat."),
            ("cabinet", "Filing Cabinet", "Slide open archive drawers B-01 to B-03 for letters, practice files, and supplies."),
            ("shelf",   "Bookshelf",      "Your MDHA Investigation Manual lives here — consult rules whenever you're unsure."),
            ("printer", "Office Printer", "Incoming faxes and citizen printouts arrive here (fair warning: it jams easily)."),
            ("board",   "Evidence Board", "Every verified clue gets pinned here with red yarn so you can link patterns."),
            ("mug",     "Coffee Mug",     "One sip activates Caffeine Focus: slows the shift clock to 0.4x for 20 seconds.")
        };

        // Face-to-Face DHLI Interview Questions in Meeting Room 505 (feeds directly into PersonalizationManager)
        private static readonly string[] DhliDomainBadges =
        {
            "QUESTION 1 OF 3  ·  SOURCE RELIABILITY",
            "QUESTION 2 OF 3  ·  APP PRIVACY",
            "QUESTION 3 OF 3  ·  PORTAL NAVIGATION"
        };

        private static readonly string[] DhliFerrettiPrompts =
        {
            "\"First question — <b>Source Reliability</b>. A viral post claims a new supplement cures fatigue overnight. What's your first instinct?\"",
            "\"Good to know. Second — <b>App Privacy</b>. A free symptom-diary app asks for Contacts, GPS Location & Microphone access. What do you do?\"",
            "\"Last one — <b>Portal Navigation</b>. You need official clinical guidance on an unfamiliar hospital portal. How does it usually feel?\""
        };

        private static readonly string[,] DhliChoiceTitles =
        {
            { "Take it at face value", "Skim & double-check later", "Verify source & evidence first" },
            { "Tap \"Allow All\" quickly", "Check a few permissions", "Allow only what's essential" },
            { "Confusing & overwhelming", "Manageable with a bit of time", "Clear & straightforward" }
        };

        private static readonly string[,] DhliChoiceDescs =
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

        private struct QuizQuestion
        {
            public string Prompt;
            public string[] Options;
            public int CorrectIndex;
            public int ManualSpreadIndex; // 0 = Pages 1-2 (Rule #1 & #2 Author/Date), 1 = Pages 3-4 (Rule #3 Paid Ads & 3 Stamps)
        }

        private static readonly QuizQuestion[] QuizQuestions =
        {
            new QuizQuestion
            {
                Prompt = "Question 1/3: A viral health post has NO named author and the domain was registered 3 days ago. What is the first rule you apply?",
                Options = new[]
                {
                    "Rule #1: Source & Author — anonymous or <30-day domains are Unverified.",
                    "Rule #3: If it has 100K likes, trust it immediately.",
                    "Ignore the author as long as the headline sounds urgent."
                },
                CorrectIndex = 0,
                ManualSpreadIndex = 0
            },
            new QuizQuestion
            {
                Prompt = "Question 2/3: A blog recommends a sleep pill with discount code SAFE20, without clearly disclosing a sponsorship. Which rule catches this?",
                Options = new[]
                {
                    "Rule #2: Date Check — only look at the publication year.",
                    "Rule #3: Paid Ads & Disclosures — hidden promo codes or miracle cures are Misleading Ads.",
                    "No rule applies — discount codes prove clinical approval."
                },
                CorrectIndex = 1,
                ManualSpreadIndex = 1
            },
            new QuizQuestion
            {
                Prompt = "Question 3/3: A regional health bulletin names a licensed MD, has a current Oct 2026 date, cites MDHA guidance, and has zero ads. Which stamp fits?",
                Options = new[]
                {
                    "MISLEADING AD",
                    "UNVERIFIED / NEEDS REVIEW",
                    "VERIFIED"
                },
                CorrectIndex = 2,
                ManualSpreadIndex = 1
            }
        };

        private int quizIndex;
        private bool file1Stamped;
        private int meetingStage; // 0=Welcome, 1=Q1, 2=Q2, 3=Q3, 4=Approved
        private readonly int[] dhliAnswers = { 2, 2, 2 };

        // Typography
        private Font uiFont;
        private Font headingFont;
        private Font monoFont;

        // UI Elements
        private Canvas tutorialCanvas;
        private GameObject modalRoot;

        // Lower-Third Face-to-Face Meeting Room 505 Bar (leaves upper ~65% open for 3D Director Ferretti!)
        private GameObject meetingBarRoot;
        private Text meetingBadgeText;
        private Text meetingSpeechText;
        private Text meetingSkipHint;
        private GameObject meetingChoicesRow;
        private LayoutElement meetingSpeechRowLe;
        private readonly Button[] meetingChoiceBtns = new Button[3];
        private readonly Text[] meetingChoiceTitleTexts = new Text[3];
        private readonly Text[] meetingChoiceDescTexts = new Text[3];
        private Button meetingContinueBtn;
        private Text meetingContinueBtnLabel;
        private Text meetingFooterInfoText;
        private GameObject meetingStatsStripObj;
        private readonly Text[] meetingStatTexts = new Text[3];
        private readonly Image[] meetingStatFills = new Image[3];
        private Action meetingContinueAction;

        // Ferretti Final Call Card (Step 8 Desk Phone)
        private GameObject ferrettiDoorCard;
        private Text ferrettiRibbonText;
        private Text ferrettiHeaderText;
        private Text ferrettiDoorBody;
        private Text ferrettiSkipHint;
        private RawImage ferrettiDoorPortrait;
        private Text ferrettiDoorBtnLabel;
        private Action ferrettiDoorAction;

        // Ferretti 3-Question Pop Quiz Card
        private GameObject quizCard;
        private RawImage quizPortrait;
        private Text quizPromptText;
        private Text quizSkipHint;
        private Text quizStatusText;
        private readonly Button[] quizOptionBtns = new Button[3];
        private readonly Text[] quizOptionLabels = new Text[3];

        // Practice File 1 Audit Card (Manila Folder + Bulletin + Animated Rubber Stamp)
        private GameObject file1Card;
        private Text file1FeedbackText;
        private GameObject file1StampBadge;
        private RectTransform file1StampRect;
        private Button file1DoneBtn;

        // Floating Tour Checklist (Yellow Legal Pad) & Warm Parchment Tooltip
        private GameObject tourChecklistHud;
        private Text tourChecklistText;
        private GameObject tourTooltipBanner;
        private Text tourTooltipText;
        private float tourTooltipTimer;

        // Typewriter & Animation Coroutines
        private Coroutine typewriterRoutine;
        private Text activeTypewriterTarget;
        private string activeTypewriterFullText;
        private Text activeTypewriterSkipHint;
        private Coroutine popAnimRoutine;
        private Coroutine stampAnimRoutine;
        private Coroutine walkCinematicRoutine;
        private Vector3 meetingSeatPos;
        private Quaternion meetingSeatRot;
        private bool meetingCameraBreathing;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            Font fallback = Case01Palette.LoadCrispFont();
            uiFont = LoadBestFont(new[] { "Segoe UI", "Calibri", "Helvetica Neue", "Arial" }, 16, fallback);
            headingFont = LoadBestFont(new[] { "Georgia", "Palatino Linotype", "Cambria", "Times New Roman" }, 22, uiFont);
            monoFont = LoadBestFont(new[] { "Consolas", "Courier New", "Menlo" }, 14, uiFont);

            BuildUI();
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
                // Fall back safely on platforms without OS fonts
            }
            return fallback;
        }

        private void OnEnable()
        {
            InteractableObject.OnAnyObjectClicked += HandleAny3DObjectClicked;
        }

        private void OnDisable()
        {
            InteractableObject.OnAnyObjectClicked -= HandleAny3DObjectClicked;
        }

        private void Update()
        {
            if (meetingCameraBreathing && meetingBarRoot != null && meetingBarRoot.activeSelf && !IsCinematicPlaying)
            {
                var camCtrl = CameraViewpointController.Instance;
                if (camCtrl != null)
                {
                    float t = Time.unscaledTime;
                    Vector3 breathe = new Vector3(Mathf.Sin(t * 0.55f) * 0.008f, Mathf.Sin(t * 1.05f) * 0.005f, 0f);
                    camCtrl.SetTemporaryOverridePose(meetingSeatPos + breathe, meetingSeatRot);
                }
            }

            if (tourTooltipBanner != null && tourTooltipBanner.activeSelf)
            {
                tourTooltipTimer -= Time.unscaledDeltaTime;
                if (tourTooltipTimer <= 0f)
                {
                    tourTooltipBanner.SetActive(false);
                }
            }
        }

        /// <summary>Starts the complete Day 0 Monday tutorial flow right after the Main Menu.</summary>
        public void BeginDay0()
        {
            if (CurrentStep != Day0Step.NotStarted) return;

            CampaignStateManager.Instance?.SetActiveDay(0);
            CampaignStateManager.Instance?.SetDayObjectives(0,
                ("d0_selfcheck", "Meet Director Ferretti in Meeting Room 505 (3-question check)"),
                ("d0_tour",      "Tour all 7 Room 504 stations"),
                ("d0_manual",    "Read MDHA Manual (rules & 3 stamps)"),
                ("d0_quiz",      "Pass Director Ferretti's 3-question quiz"),
                ("d0_file1",     "Audit & stamp Practice File 1 (Drawer B-01)"));

            // Ensure ALL office, corridor & Meeting Room 505 lights are ON and warm from frame 1!
            OfficeAtmosphereController.Instance?.SetOfficeCeilingLights(true, silent: true);
            OfficePropInteractions.Instance?.SetDeskLampOn(true, playSound: false);
            DirectorFerretti3D.Instance?.EnsureBuilt();

            // Day 0 starts with PC already online (confirmed design choice)
            Case01ShiftManager.Instance?.ForcePcOnline();
            WorldSpaceMonitorOS.Instance?.SetPowerBootVisual(MonitorPowerVisual.Online, 1f, "", "", 0f);
            Day1IntroController.Instance?.ForceCompleteForReplayOrDay2();

            // Pre-position camera in the bright corridor immediately so we NEVER flash sitting in Room 504 before walking in!
            Vector3 corrStartPos = new Vector3(-3.65f, 1.62f, 5.02f);
            Vector3 corrLookTarget = DirectorFerretti3D.Instance != null
                ? DirectorFerretti3D.Instance.GetFerrettiLookTarget()
                : new Vector3(0.55f, 1.24f, 8.92f);
            Quaternion corrStartRot = Quaternion.LookRotation((corrLookTarget - corrStartPos).normalized, Vector3.up);
            if (CameraViewpointController.Instance != null)
            {
                CameraViewpointController.Instance.IsCameraLockedByModal = true;
                CameraViewpointController.Instance.SetTemporaryOverridePose(corrStartPos, corrStartRot);
            }
            if (Camera.main != null)
            {
                Camera.main.transform.SetPositionAndRotation(corrStartPos, corrStartRot);
            }

            CurrentStep = Day0Step.MeetFerrettiDoor;
            CaseZeroHUD.Instance?.RefreshObjectiveDisplay();

            // Walk directly into Meeting Room 505 right after the brief Day 0 title card (no static desk/SMS screen!)
            if (DayBriefingAndTvOverlay.Instance != null)
            {
                DayBriefingAndTvOverlay.Instance.ShowDayTitleCard(
                    0,
                    "Monday · First Morning",
                    "DAY 0: ORIENTATION",
                    StartWalkIntoMeetingRoom);
            }
            else
            {
                StartWalkIntoMeetingRoom();
            }
        }

        /// <summary>Used by WP4's "Play Sofia in Office" or Case 01 Replay to bypass Day 0 cleanly.</summary>
        public void ForceSkipDay0()
        {
            if (walkCinematicRoutine != null)
            {
                StopCoroutine(walkCinematicRoutine);
                walkCinematicRoutine = null;
            }
            IsCinematicPlaying = false;
            CurrentStep = Day0Step.Completed;
            CloseDay0Modal();
            CloseMeetingBar();
            DirectorFerretti3D.Instance?.HideImmediately();
            DirectorFerretti3D.Instance?.SetMeetingDoorAngle(0f);
            if (tourChecklistHud != null) tourChecklistHud.SetActive(false);
            if (tourTooltipBanner != null) tourTooltipBanner.SetActive(false);
            CampaignStateManager.Instance?.MarkDay0Completed();
            CaseZeroHUD.Instance?.RefreshObjectiveDisplay();
        }

        public string GetActiveObjectiveText()
        {
            switch (CurrentStep)
            {
                case Day0Step.NarratedOpening:
                    return "DAY 0 · MONDAY: Opening briefing...";
                case Day0Step.MeetFerrettiDoor:
                    return "DAY 0 · MEETING ROOM 505: Walk across the hall to meet Director Elena Ferretti.";
                case Day0Step.DhliSelfCheck:
                    return "DAY 0 · MEETING ROOM 505: Answer Director Ferretti's 3 investigator questions face-to-face.";
                case Day0Step.OfficeTour:
                    return $"DAY 0 · OFFICE TOUR ({visitedStations.Count}/7): Click each station in Room 504 (Phone, PC, Cabinet, Bookshelf, Printer, Board, Coffee Mug).";
                case Day0Step.ManualReading:
                    return "DAY 0 · MANUAL: Click the Bookshelf (key 4) to read the MDHA Manual rules & 3 stamps.";
                case Day0Step.ManualQuiz:
                    return "DAY 0 · POP QUIZ: Answer your ringing Desk Phone (key 1) for Director Ferretti's 3-question quiz!";
                case Day0Step.File1Audit:
                    return "DAY 0 · PRACTICE AUDIT: Slide open Top Drawer B-01 (key 3) to inspect & stamp Practice File 1.";
                case Day0Step.FerrettiFinalCall:
                    return "DAY 0 · FINAL CALL: Answer your ringing Desk Phone (key 1) — Director Ferretti has tomorrow's case.";
                case Day0Step.HallwayTvTeaser:
                    return "DAY 0 COMPLETE: Click the Glass Office Door to watch the hallway TV and start Day 1 (Alex)!";
                default:
                    return null;
            }
        }

        /// <summary>Intercepts 3D office clicks during Day 0 so Day 1 logic never triggers prematurely.</summary>
        public bool TryHandleInteractable(string interactableId)
        {
            if (!IsActive) return false;

            if (CurrentStep == Day0Step.OfficeTour)
            {
                string stationKey = MapInteractableToTourStation(interactableId);
                if (!string.IsNullOrEmpty(stationKey))
                {
                    RecordTourStation(stationKey);
                    return true;
                }
                MissionManager.Instance?.NotifyStatus("Office Tour: click Phone, PC, Cabinet, Bookshelf, Printer, Board, or Coffee Mug!");
                return true;
            }

            if (CurrentStep == Day0Step.ManualReading)
            {
                if (interactableId == "bookshelf_manual")
                {
                    SoundManager.Instance?.Play("paper_rustle", 0.8f);
                    OpenRealBook("manual", 0, OnDay0ManualClosed, "Close Manual & Start Quiz  →");
                    return true;
                }
                if (TryOpenReferenceBook(interactableId))
                {
                    return true;
                }
                MissionManager.Instance?.NotifyStatus("Day 0: Click the Bookshelf on the right wall (key 4) to read the Investigation Manual.");
                return true;
            }

            if (CurrentStep == Day0Step.ManualQuiz)
            {
                if (interactableId == "desk_phone")
                {
                    SoundManager.Instance?.Play("ui_click", 0.6f);
                    OpenQuizModal();
                    return true;
                }
                if (interactableId == "bookshelf_manual")
                {
                    SoundManager.Instance?.Play("paper_rustle", 0.7f);
                    OpenRealBook("manual", 0, null, "Close Book");
                    return true;
                }
                if (TryOpenReferenceBook(interactableId))
                {
                    return true;
                }
                MissionManager.Instance?.NotifyStatus("Your desk phone is ringing! Click the Desk Phone (key 1) for Director Ferretti's quiz.");
                return true;
            }

            if (CurrentStep == Day0Step.File1Audit)
            {
                if (interactableId == "cabinet_drawer_1" || interactableId == "cabinet_drawer_2" ||
                    interactableId == "cabinet_drawer_3" || interactableId == "cabinet_alex_letter")
                {
                    SoundManager.Instance?.Play("paper_rustle", 0.8f);
                    OpenFile1AuditModal();
                    return true;
                }
                if (interactableId == "bookshelf_manual")
                {
                    SoundManager.Instance?.Play("paper_rustle", 0.7f);
                    OpenRealBook("manual", 0, null, "Close Book");
                    return true;
                }
                if (TryOpenReferenceBook(interactableId))
                {
                    return true;
                }
                MissionManager.Instance?.NotifyStatus("Day 0: Open the Top Archive Drawer (key 3 -> Drawer B-01) to audit Practice File 1!");
                return true;
            }

            if (CurrentStep == Day0Step.FerrettiFinalCall)
            {
                if (interactableId == "desk_phone")
                {
                    SoundManager.Instance?.Play("ui_click", 0.6f);
                    ShowFerrettiDialog(
                        "● EXT. 5001 CONNECTED  ·  INCOMING OFFICE CALL",
                        "DIRECTOR ELENA FERRETTI — CERTIFICATION COMPLETE",
                        "\"Clean stamp on File 1! You're officially certified for live cases.\n\n" +
                        "Tomorrow morning at 09:00 we meet in the briefing room first. Expect an urgent call right after from a citizen named <b>Alex Moretti</b> — he's convinced VitaPulse is secretly selling everyone's medical records.\n\n" +
                        "Head out through the <b>Glass Office Door</b> to wrap up Monday.\"",
                        "HEAD TO GLASS DOOR  →",
                        () =>
                        {
                            CloseDay0Modal();
                            CurrentStep = Day0Step.HallwayTvTeaser;
                            OfficeWorldEnricher.Instance?.SetDoorBeaconActive(true);
                            CaseZeroHUD.Instance?.RefreshObjectiveDisplay();
                            MissionManager.Instance?.NotifyStatus("Day 0 orientation complete! Click the Glass Office Door to head into the hallway.");
                        });
                    return true;
                }
                MissionManager.Instance?.NotifyStatus("Answer your ringing Desk Phone (key 1) for Director Ferretti's final note.");
                return true;
            }

            if (CurrentStep == Day0Step.HallwayTvTeaser)
            {
                if (interactableId == "office_door")
                {
                    SoundManager.Instance?.Play("drawer_slide", 0.5f);
                    OfficeWorldEnricher.Instance?.SetDoorBeaconActive(false);
                    ShowDay0EveningTv();
                    return true;
                }
                MissionManager.Instance?.NotifyStatus("Click the Glass Office Door (glowing exit) to watch the evening hallway TV and begin Day 1!");
                return true;
            }

            return true;
        }

        private bool TryOpenReferenceBook(string interactableId)
        {
            string bookKey = interactableId switch
            {
                "book_easter_myths"   => "myths",
                "book_easter_privacy" => "privacy",
                "book_easter_coffee"  => "coffee",
                _ => null
            };
            if (string.IsNullOrEmpty(bookKey)) return false;
            SoundManager.Instance?.Play("paper_rustle", 0.75f);
            OpenRealBook(bookKey, 0, null, "Close Book");
            return true;
        }

        private void OpenRealBook(string bookKey, int startSpread, Action onClosed, string closeLabel)
        {
            if (CaseZeroHUD.Instance != null)
            {
                CaseZeroHUD.Instance.OpenBookReader(bookKey, startSpread, onClosed, closeLabel);
            }
            else
            {
                onClosed?.Invoke();
            }
        }

        private void HandleAny3DObjectClicked(InteractableObject obj)
        {
            if (obj == null) return;
            string interactableId = obj.interactableId;
            if (CurrentStep == Day0Step.OfficeTour)
            {
                string stationKey = MapInteractableToTourStation(interactableId);
                if (!string.IsNullOrEmpty(stationKey))
                {
                    RecordTourStation(stationKey);
                }
            }
            else if (CurrentStep == Day0Step.File1Audit && interactableId == "cabinet_drawer_1")
            {
                if (!IsModalOpen)
                {
                    OpenFile1AuditModal();
                }
            }
        }

        private static string MapInteractableToTourStation(string id)
        {
            switch (id)
            {
                case "desk_phone": return "phone";
                case "desk_computer":
                case "desk_pc_tower": return "pc";
                case "cabinet_drawer_1":
                case "cabinet_drawer_2":
                case "cabinet_drawer_3":
                case "cabinet_alex_letter": return "cabinet";
                case "bookshelf_manual":
                case "book_easter_myths":
                case "book_easter_privacy":
                case "book_easter_coffee": return "shelf";
                case "printer_daniel": return "printer";
                case "evidence_board": return "board";
                case "desk_coffee": return "mug";
                default: return null;
            }
        }

        // =========================================================================
        // CINEMATIC 1: WALK DOWN CORRIDOR -> ENTER MEETING ROOM 505 -> SIT FACE-TO-FACE
        // =========================================================================

        private void StartWalkIntoMeetingRoom()
        {
            CurrentStep = Day0Step.MeetFerrettiDoor;
            CaseZeroHUD.Instance?.RefreshObjectiveDisplay();
            if (walkCinematicRoutine != null) StopCoroutine(walkCinematicRoutine);
            walkCinematicRoutine = StartCoroutine(WalkIntoMeetingRoomRoutine());
        }

        private IEnumerator WalkIntoMeetingRoomRoutine()
        {
            IsCinematicPlaying = true;
            CampaignStateManager.Instance?.PushClockPause("day0_meeting");

            var dir = DirectorFerretti3D.Instance;
            dir?.EnsureBuilt();
            dir?.SetPlayerInMeeting(true);
            dir?.SetTalking(false);

            var camCtrl = CameraViewpointController.Instance;
            if (camCtrl != null) camCtrl.IsCameraLockedByModal = true;

            Vector3 seatPos = (dir != null ? dir.GetPlayerSeatCameraPos() : new Vector3(0.55f, 1.33f, 7.36f)) + new Vector3(0f, -0.02f, 0.52f);
            Vector3 approachPos = dir != null ? dir.GetPlayerApproachPos() : new Vector3(0.40f, 1.58f, 7.24f);
            Vector3 lookTarget = (dir != null ? dir.GetFerrettiLookTarget() : new Vector3(0.55f, 1.24f, 8.92f)) + new Vector3(0f, 0.04f, 0f);

            // Smooth hallway walk straight through Meeting Room 505's swinging glass door to the chair across from Ferretti
            Vector3 p0 = new Vector3(-3.65f, 1.62f, 5.02f); // Bright corridor looking toward Meeting Room 505
            Vector3 p1 = new Vector3(-1.68f, 1.62f, 5.42f); // Outside Meeting Room 505 glass door
            Vector3 p2 = new Vector3(-1.58f, 1.60f, 7.12f); // Inside Meeting Room 505 past threshold
            Vector3 p3 = approachPos;                       // Standing across conference table from Ferretti

            Quaternion startRot = ComputeLookAheadRotation(p0, p1, p2, p3, 0f, lookTarget, 0.20f);
            camCtrl?.SetTemporaryOverridePose(p0, startRot);
            if (Camera.main != null) Camera.main.transform.SetPositionAndRotation(p0, startRot);

            yield return new WaitForSecondsRealtime(0.25f);

            const float walkDuration = 3.65f;
            float elapsed = 0f;
            int lastStepIdx = -1;
            bool doorSoundPlayed = false;

            while (elapsed < walkDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / walkDuration);
                float walkU = Mathf.SmoothStep(0f, 1f, u);

                // Swing Meeting Room 505 glass door open inward (-72 deg) as player approaches, then gently close behind!
                if (dir != null)
                {
                    if (u >= 0.14f && u < 0.42f)
                    {
                        if (!doorSoundPlayed)
                        {
                            doorSoundPlayed = true;
                            SoundManager.Instance?.Play("drawer_slide", 0.34f);
                        }
                        float openU = Mathf.Clamp01((u - 0.14f) / 0.24f);
                        dir.SetMeetingDoorAngle(Mathf.SmoothStep(0f, -72f, openU));
                    }
                    else if (u >= 0.64f)
                    {
                        float closeU = Mathf.Clamp01((u - 0.64f) / 0.28f);
                        dir.SetMeetingDoorAngle(Mathf.SmoothStep(-72f, 0f, closeU));
                    }
                }

                Vector3 basePos = EvaluateWalkSpline4(p0, p1, p2, p3, walkU);
                float stepWeight = 1f - Mathf.SmoothStep(0.80f, 1.0f, u);
                float stepPhase = u * 5.2f;
                int stepIdx = Mathf.FloorToInt(stepPhase);
                if (stepIdx > lastStepIdx && u < 0.92f)
                {
                    lastStepIdx = stepIdx;
                    Case01AudioSynth.Instance?.PlayFootstep(stepIdx % 2 == 1);
                }

                float bobY = Mathf.Abs(Mathf.Sin(stepPhase * Mathf.PI)) * 0.024f * stepWeight;
                float swayX = Mathf.Sin(stepPhase * Mathf.PI) * 0.010f * stepWeight;
                // Gradually blend gaze toward Director Ferretti as we enter the conference room!
                float ferrettiBias = Mathf.SmoothStep(0.35f, 0.95f, u);
                Quaternion camRot = ComputeLookAheadRotation(p0, p1, p2, p3, walkU, lookTarget, ferrettiBias);

                camCtrl?.SetTemporaryOverridePose(basePos + new Vector3(swayX, bobY, 0f), camRot);
                yield return null;
            }

            dir?.SetMeetingDoorAngle(0f);

            // Smoothly sit down across the conference table and make direct eye contact with Director Ferretti
            Quaternion sitStartRot = ComputeLookAheadRotation(p0, p1, p2, p3, 1f, lookTarget, 0.95f);
            Quaternion sitEndRot = Quaternion.LookRotation((lookTarget - seatPos).normalized, Vector3.up);
            const float sitDur = 0.78f;
            elapsed = 0f;
            while (elapsed < sitDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float s = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / sitDur));
                float dip = -0.018f * Mathf.Sin(s * Mathf.PI);
                Vector3 pos = Vector3.Lerp(p3, seatPos, s) + new Vector3(0f, dip, 0f);
                Quaternion rot = Quaternion.Slerp(sitStartRot, sitEndRot, s);
                camCtrl?.SetTemporaryOverridePose(pos, rot);
                yield return null;
            }

            camCtrl?.SetTemporaryOverridePose(seatPos, sitEndRot);
            meetingSeatPos = seatPos;
            meetingSeatRot = sitEndRot;
            meetingCameraBreathing = true;
            IsCinematicPlaying = false;
            walkCinematicRoutine = null;

            // Begin Face-to-Face Welcome + 3-Question DHLI Interview right here in Meeting Room 505!
            OpenMeetingRoomInterview();
        }

        private void OpenMeetingRoomInterview()
        {
            meetingStage = 0;
            dhliAnswers[0] = 2;
            dhliAnswers[1] = 2;
            dhliAnswers[2] = 2;

            meetingBarRoot.SetActive(true);
            if (popAnimRoutine != null) StopCoroutine(popAnimRoutine);
            popAnimRoutine = StartCoroutine(PopInCardRoutine(meetingBarRoot.GetComponent<RectTransform>()));
            RefreshMeetingStage();
        }

        private void RefreshMeetingStage()
        {
            var dir = DirectorFerretti3D.Instance;

            if (meetingStage == 0)
            {
                // Stage 0: Face-to-face Welcome in Meeting Room 505
                CurrentStep = Day0Step.MeetFerrettiDoor;
                CaseZeroHUD.Instance?.RefreshObjectiveDisplay();
                meetingBadgeText.text = "MEETING ROOM 505  ·  FIRST MORNING WELCOME";
                if (meetingSpeechRowLe != null) meetingSpeechRowLe.preferredHeight = 138f;
                if (meetingFooterInfoText != null)
                {
                    meetingFooterInfoText.gameObject.SetActive(true);
                    meetingFooterInfoText.text = "<color=#631F2C>●</color>  <b><color=#24161A>DAY 0 ORIENTATION</color></b>   <color=#5E494B>·   3 quick questions · No shift clock today</color>";
                }
                if (meetingStatsStripObj != null) meetingStatsStripObj.SetActive(false);
                meetingChoicesRow.SetActive(false);
                if (meetingContinueBtn != null && meetingContinueBtn.transform.parent != null) meetingContinueBtn.transform.parent.gameObject.SetActive(true);
                meetingContinueBtn.gameObject.SetActive(true);
                meetingContinueBtnLabel.text = "I'M READY — ASK THE 3 QUESTIONS  →";
                meetingContinueAction = () =>
                {
                    SoundManager.Instance?.Play("ui_click", 0.55f);
                    meetingStage = 1;
                    RefreshMeetingStage();
                };

                dir?.TriggerApprovalNod();
                StartTypewriter(
                    meetingSpeechText,
                    "\"Good morning, and welcome to the Medora Digital Health Authority. I'm <b>Director Elena Ferretti</b>.\n\n" +
                    "You've probably seen the viral buzz around <b>VitaPulse</b> — before real cases hit tomorrow, let's run through three quick questions face-to-face so I can calibrate your workspace in <b>Room 504</b> across the hall. " +
                    "(And heads up: <b>Caffè Aurora</b> downstairs is closed for renovation until Wednesday, so desk espresso will keep you sharp.)\"",
                    meetingSkipHint,
                    animateDirector: true);
            }
            else if (meetingStage >= 1 && meetingStage <= 3)
            {
                // Stages 1..3: The 3 DHLI Self-Check Questions asked directly by Director Ferretti
                CurrentStep = Day0Step.DhliSelfCheck;
                CaseZeroHUD.Instance?.RefreshObjectiveDisplay();

                int qIdx = meetingStage - 1;
                string dots = qIdx == 0
                    ? "<color=#F3CA7A>●</color> <color=#A86B76>○ ○</color>"
                    : (qIdx == 1
                        ? "<color=#F3CA7A>● ●</color> <color=#A86B76>○</color>"
                        : "<color=#F3CA7A>● ● ●</color>");
                meetingBadgeText.text = $"{dots}   DHLI CALIBRATION  ·  {DhliDomainBadges[qIdx]}";
                if (meetingSpeechRowLe != null) meetingSpeechRowLe.preferredHeight = 62f;
                meetingChoicesRow.SetActive(true);
                if (meetingContinueBtn != null && meetingContinueBtn.transform.parent != null) meetingContinueBtn.transform.parent.gameObject.SetActive(false);
                meetingContinueBtn.gameObject.SetActive(false);

                for (int i = 0; i < 3; i++)
                {
                    meetingChoiceTitleTexts[i].text = DhliChoiceTitles[qIdx, i];
                    meetingChoiceDescTexts[i].text = DhliChoiceDescs[qIdx, i];
                }

                StartTypewriter(meetingSpeechText, DhliFerrettiPrompts[qIdx], meetingSkipHint, animateDirector: true);
            }
            else
            {
                // Stage 4: Ferretti Approves Clearance & Sends Player Across the Hall to Room 504
                PersonalizationManager.Instance?.ApplyOnboardingSelfCheck(dhliAnswers[0], dhliAnswers[1], dhliAnswers[2]);
                CampaignStateManager.Instance?.CompleteObjective("d0_selfcheck");

                var pm = PersonalizationManager.Instance;
                string mode = pm != null ? pm.GetAssignedModeLabel() : "Balanced Investigator";
                int rel = pm != null ? pm.reliabilityScore : 55;
                int priv = pm != null ? pm.privacyScore : 55;
                int nav = pm != null ? pm.navigationScore : 55;

                SoundManager.Instance?.Play("evidence_unlock", 0.72f);
                dir?.TriggerApprovalNod();

                meetingBadgeText.text = $"CLEARANCE APPROVED  ·  {mode.ToUpperInvariant()}";
                if (meetingSpeechRowLe != null) meetingSpeechRowLe.preferredHeight = 132f;
                if (meetingFooterInfoText != null) meetingFooterInfoText.gameObject.SetActive(false);
                if (meetingStatsStripObj != null)
                {
                    meetingStatsStripObj.SetActive(true);
                    string[] labels = { "RELIABILITY", "PRIVACY", "NAVIGATION" };
                    int[] vals = { rel, priv, nav };
                    for (int s = 0; s < 3; s++)
                    {
                        if (meetingStatTexts[s] != null) meetingStatTexts[s].text = $"{labels[s]}  <b><color=#1C1418>{vals[s]}</color></b>";
                        if (meetingStatFills[s] != null) meetingStatFills[s].rectTransform.anchorMax = new Vector2(Mathf.Clamp01(vals[s] / 100f), 1f);
                    }
                }
                meetingChoicesRow.SetActive(false);
                if (meetingContinueBtn != null && meetingContinueBtn.transform.parent != null) meetingContinueBtn.transform.parent.gameObject.SetActive(true);
                meetingContinueBtn.gameObject.SetActive(true);
                meetingContinueBtnLabel.text = "WALK ACROSS TO ROOM 504  →";
                meetingContinueAction = () =>
                {
                    SoundManager.Instance?.Play("ui_click", 0.6f);
                    CloseMeetingBar();
                    if (walkCinematicRoutine != null) StopCoroutine(walkCinematicRoutine);
                    walkCinematicRoutine = StartCoroutine(WalkFromMeetingRoomToOfficeRoutine());
                };

                StartTypewriter(
                    meetingSpeechText,
                    $"\"Perfect — I've calibrated your profile as <b>{mode}</b> " +
                    $"(Reliability <b>{rel}</b> · Privacy <b>{priv}</b> · Navigation <b>{nav}</b>) and approved your Day 0 clearance!\n\n" +
                    "Your office is right across the corridor — <b>Room 504</b>. Head over, settle in at your desk, and check all seven stations. No shift clock and no Rumor Meter today.\"",
                    meetingSkipHint,
                    animateDirector: true);
            }
        }

        private void OnMeetingChoiceClicked(int choiceIdx)
        {
            if (meetingStage < 1 || meetingStage > 3) return;
            StopTypewriter(revealFull: true);
            Case01AudioSynth.Instance?.PlayVerifyTick();
            DirectorFerretti3D.Instance?.TriggerApprovalNod();

            // Confidence scale: 1 = Low (38), 2 = Medium (55), 3 = High (72)
            dhliAnswers[meetingStage - 1] = choiceIdx + 1;
            meetingStage++;
            RefreshMeetingStage();
        }

        private void CloseMeetingBar()
        {
            meetingCameraBreathing = false;
            StopTypewriter(revealFull: false);
            if (meetingBarRoot != null) meetingBarRoot.SetActive(false);
            DirectorFerretti3D.Instance?.SetTalking(false);
        }

        // =========================================================================
        // CINEMATIC 2: STAND UP -> EXIT MEETING ROOM 505 -> CROSS CORRIDOR -> ROOM 504 DESK
        // =========================================================================

        private IEnumerator WalkFromMeetingRoomToOfficeRoutine()
        {
            IsCinematicPlaying = true;

            var dir = DirectorFerretti3D.Instance;
            dir?.SetTalking(false);
            dir?.SetPlayerInMeeting(false);

            var camCtrl = CameraViewpointController.Instance;
            if (camCtrl != null) camCtrl.IsCameraLockedByModal = true;

            // Resolve live VP_Desk pose so we land seamlessly at the desk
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

            Vector3 seatPos = dir != null ? dir.GetPlayerSeatCameraPos() : new Vector3(0.55f, 1.33f, 7.36f);
            Vector3 standPos = new Vector3(0.32f, 1.60f, 7.20f);
            Vector3 lookFerretti = dir != null ? dir.GetFerrettiLookTarget() : new Vector3(0.55f, 1.24f, 8.92f);

            // Multi-point corridor crossing path: Meeting Room 505 -> Door 505 -> Corridor -> Door 504 -> Desk Chair
            Vector3[] path =
            {
                standPos,
                new Vector3(-1.60f, 1.61f, 7.05f),                              // Approach Meeting Room 505 door
                new Vector3(-1.70f, 1.62f, 5.10f),                              // Cross bright corridor
                new Vector3(-1.72f, 1.61f, 3.05f),                              // Step through Room 504 glass door
                new Vector3(-1.52f, 1.59f, 0.85f),                              // Walk past desk in Room 504
                new Vector3(deskPos.x - 0.52f, deskPos.y + 0.14f, deskPos.z)    // Beside desk chair
            };

            // Phase 1: Stand up & turn smoothly from Ferretti toward Meeting Room 505 exit door
            Quaternion standStartRot = Quaternion.LookRotation((lookFerretti - seatPos).normalized, Vector3.up);
            Quaternion standEndRot = ComputePolylineLookRotation(path, 0f);
            const float standDur = 0.72f;
            float elapsed = 0f;
            SoundManager.Instance?.Play("drawer_slide", 0.32f);
            while (elapsed < standDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / standDur));
                Vector3 pos = Vector3.Lerp(seatPos, standPos, u);
                Quaternion rot = Quaternion.Slerp(standStartRot, standEndRot, u);
                dir?.SetMeetingDoorAngle(Mathf.SmoothStep(0f, -72f, u));
                camCtrl?.SetTemporaryOverridePose(pos, rot);
                yield return null;
            }

            // Phase 2: Walk cleanly out of Meeting Room 505, across the hallway, into Room 504!
            Transform officeDoorPivot = OfficeWorldEnricher.Instance != null ? OfficeWorldEnricher.Instance.DoorSwingPivot : null;
            const float walkDur = 4.65f;
            elapsed = 0f;
            int lastStepIdx = -1;
            bool officeDoorSoundPlayed = false;

            while (elapsed < walkDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / walkDur);
                float walkU = Mathf.SmoothStep(0f, 1f, u);

                // Close Meeting Room 505 door behind us once in the corridor
                if (dir != null && u >= 0.28f && u <= 0.52f)
                {
                    float close505 = Mathf.Clamp01((u - 0.28f) / 0.22f);
                    dir.SetMeetingDoorAngle(Mathf.SmoothStep(-72f, 0f, close505));
                }

                // Swing Room 504 glass door open as we cross the corridor, then close gently behind us!
                if (officeDoorPivot != null)
                {
                    if (u >= 0.36f && u < 0.68f)
                    {
                        if (!officeDoorSoundPlayed)
                        {
                            officeDoorSoundPlayed = true;
                            SoundManager.Instance?.Play("drawer_slide", 0.35f);
                        }
                        float open504 = Mathf.Clamp01((u - 0.36f) / 0.20f);
                        officeDoorPivot.localRotation = Quaternion.Euler(0f, Mathf.SmoothStep(0f, 62f, open504), 0f);
                    }
                    else if (u >= 0.72f)
                    {
                        float close504 = Mathf.Clamp01((u - 0.72f) / 0.22f);
                        officeDoorPivot.localRotation = Quaternion.Euler(0f, Mathf.SmoothStep(62f, 0f, close504), 0f);
                    }
                }

                Vector3 basePos = EvaluateCatmullRomChain(path, walkU);
                float stepWeight = 1f - Mathf.SmoothStep(0.84f, 1.0f, u);
                float stepPhase = u * 7.2f;
                int stepIdx = Mathf.FloorToInt(stepPhase);
                if (stepIdx > lastStepIdx && u < 0.94f)
                {
                    lastStepIdx = stepIdx;
                    Case01AudioSynth.Instance?.PlayFootstep(stepIdx % 2 == 1);
                }

                float bobY = Mathf.Abs(Mathf.Sin(stepPhase * Mathf.PI)) * 0.025f * stepWeight;
                float swayX = Mathf.Sin(stepPhase * Mathf.PI) * 0.011f * stepWeight;
                Quaternion camRot = ComputePolylineLookRotation(path, walkU);

                camCtrl?.SetTemporaryOverridePose(basePos + new Vector3(swayX, bobY, 0f), camRot);
                yield return null;
            }

            dir?.SetMeetingDoorAngle(0f);
            if (officeDoorPivot != null) officeDoorPivot.localRotation = Quaternion.identity;

            // Phase 3: Sit down into Room 504 desk chair & face your workstation (VP_Desk)
            Vector3 arrivePos = path[path.Length - 1];
            Quaternion arriveRot = ComputePolylineLookRotation(path, 1f);
            const float sitDur = 0.88f;
            elapsed = 0f;
            while (elapsed < sitDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float sitT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / sitDur));
                float dip = -0.020f * Mathf.Sin(sitT * Mathf.PI);
                Vector3 pos = Vector3.Lerp(arrivePos, deskPos, sitT) + new Vector3(0f, dip, 0f);
                Quaternion rot = Quaternion.Slerp(arriveRot, deskRot, sitT);
                camCtrl?.SetTemporaryOverridePose(pos, rot);
                yield return null;
            }

            CampaignStateManager.Instance?.PopClockPause("day0_meeting");
            if (camCtrl != null)
            {
                camCtrl.ClearTemporaryOverridePose();
                camCtrl.JumpToViewpointImmediate("Desk");
                camCtrl.IsCameraLockedByModal = false;
            }

            IsCinematicPlaying = false;
            walkCinematicRoutine = null;

            // Director Ferretti stands up, exits Meeting Room 505, and walks down the corridor to her own office!
            DirectorFerretti3D.Instance?.WalkOutToOwnOffice(initialDelay: 1.0f);

            StartOfficeTourStep();
        }

        private void StartOfficeTourStep()
        {
            CurrentStep = Day0Step.OfficeTour;
            visitedStations.Clear();
            if (tourChecklistHud != null) tourChecklistHud.SetActive(true);
            RefreshTourChecklistUi();
            CaseZeroHUD.Instance?.RefreshObjectiveDisplay();
            MissionManager.Instance?.NotifyStatus("Welcome to Room 504! Click all 7 stations on your yellow checklist (use left/right arrows or keys 1–6).");
        }

        // =========================================================================
        // SPLINE HELPERS FOR SMOOTH FIRST-PERSON CINEMATIC WALKING
        // =========================================================================

        private static Vector3 EvaluateWalkSpline4(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            Vector3 g0 = p0 + (p0 - p1) * 0.5f;
            Vector3 g3 = p3 + (p3 - p2) * 0.5f;
            t = Mathf.Clamp01(t);
            if (t < 1f / 3f) return EvaluateCatmullRom(g0, p0, p1, p2, t * 3f);
            if (t < 2f / 3f) return EvaluateCatmullRom(p0, p1, p2, p3, (t - 1f / 3f) * 3f);
            return EvaluateCatmullRom(p1, p2, p3, g3, (t - 2f / 3f) * 3f);
        }

        private static Vector3 EvaluateCatmullRomChain(Vector3[] pts, float t)
        {
            int segCount = pts.Length - 1;
            float scaled = Mathf.Clamp01(t) * segCount;
            int idx = Mathf.Min(Mathf.FloorToInt(scaled), segCount - 1);
            float localT = scaled - idx;

            Vector3 p1 = pts[idx];
            Vector3 p2 = pts[idx + 1];
            Vector3 p0 = idx > 0 ? pts[idx - 1] : p1 + (p1 - p2) * 0.5f;
            Vector3 p3 = idx + 2 < pts.Length ? pts[idx + 2] : p2 + (p2 - p1) * 0.5f;
            return EvaluateCatmullRom(p0, p1, p2, p3, localT);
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

        private static Quaternion ComputeLookAheadRotation(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float walkU, Vector3 focusPoint, float focusWeight)
        {
            Vector3 curr = EvaluateWalkSpline4(p0, p1, p2, p3, walkU);
            Vector3 ahead = EvaluateWalkSpline4(p0, p1, p2, p3, Mathf.Min(1f, walkU + 0.04f));
            Vector3 behind = EvaluateWalkSpline4(p0, p1, p2, p3, Mathf.Max(0f, walkU - 0.01f));
            Vector3 moveDir = ahead - behind;
            moveDir.y = 0f;
            if (moveDir.sqrMagnitude < 0.0001f) moveDir = Vector3.forward;
            moveDir.Normalize();

            Vector3 walkLookDir = (moveDir + Vector3.down * 0.08f).normalized;
            Quaternion walkRot = Quaternion.LookRotation(walkLookDir, Vector3.up);
            if (focusWeight <= 0.001f) return walkRot;

            Vector3 toFocus = (focusPoint - curr);
            if (toFocus.sqrMagnitude < 0.0001f) return walkRot;
            Quaternion focusRot = Quaternion.LookRotation(toFocus.normalized, Vector3.up);
            return Quaternion.Slerp(walkRot, focusRot, Mathf.Clamp01(focusWeight));
        }

        private static Quaternion ComputePolylineLookRotation(Vector3[] pts, float walkU)
        {
            Vector3 ahead = EvaluateCatmullRomChain(pts, Mathf.Min(1f, walkU + 0.03f));
            Vector3 behind = EvaluateCatmullRomChain(pts, Mathf.Max(0f, walkU - 0.01f));
            Vector3 moveDir = ahead - behind;
            moveDir.y = 0f;
            if (moveDir.sqrMagnitude < 0.0001f) moveDir = Vector3.back;
            moveDir.Normalize();
            Vector3 lookDir = (moveDir + Vector3.down * 0.10f).normalized;
            return Quaternion.LookRotation(lookDir, Vector3.up);
        }

        // =========================================================================
        // STEPS 4..9: OFFICE TOUR -> REAL MANUAL -> POP QUIZ -> FILE 1 -> FINAL CALL -> TV
        // =========================================================================

        private void RecordTourStation(string stationKey)
        {
            string label = stationKey;
            string tip = "";
            for (int i = 0; i < TourStations.Length; i++)
            {
                if (TourStations[i].key == stationKey)
                {
                    label = TourStations[i].label;
                    tip = TourStations[i].tooltip;
                    break;
                }
            }

            bool added = visitedStations.Add(stationKey);
            if (added)
            {
                Case01AudioSynth.Instance?.PlayVerifyTick();
            }
            else
            {
                SoundManager.Instance?.Play("ui_click", 0.45f);
            }

            if (tourTooltipBanner != null && tourTooltipText != null)
            {
                tourTooltipBanner.SetActive(true);
                tourTooltipText.text = $"<b><color=#7D2629>{label.ToUpperInvariant()}</color></b>   —   {tip}";
                tourTooltipTimer = 4.6f;
            }

            RefreshTourChecklistUi();
            CaseZeroHUD.Instance?.RefreshObjectiveDisplay();

            if (visitedStations.Count >= TourStations.Length)
            {
                CampaignStateManager.Instance?.CompleteObjective("d0_tour");
                if (tourChecklistHud != null) tourChecklistHud.SetActive(false);
                CurrentStep = Day0Step.ManualReading;
                SoundManager.Instance?.Play("evidence_unlock", 0.7f);
                CaseZeroHUD.Instance?.RefreshObjectiveDisplay();
                MissionManager.Instance?.NotifyStatus("Office Tour Complete (7/7)! Turn to the Bookshelf (key 4) and open the hardcover Investigation Manual.");
            }
        }

        private void RefreshTourChecklistUi()
        {
            if (tourChecklistText == null) return;
            var sb = new StringBuilder();
            sb.AppendLine($"<b><color=#7D2629>ROOM 504 OFFICE TOUR  ({visitedStations.Count}/7)</color></b>");
            for (int i = 0; i < TourStations.Length; i++)
            {
                bool done = visitedStations.Contains(TourStations[i].key);
                sb.AppendLine(done
                    ? $"  <color=#1F5E48><b>✓</b> {TourStations[i].label}</color>"
                    : $"  <color=#4D4A45>○ {TourStations[i].label}</color>");
            }
            tourChecklistText.text = sb.ToString().TrimEnd();
        }

        private void OnDay0ManualClosed()
        {
            if (CurrentStep != Day0Step.ManualReading) return;

            EvidenceManager.Instance?.AddEvidence("manual_guide");
            CampaignStateManager.Instance?.CompleteObjective("d0_manual");
            PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Navigation, 5);
            CurrentStep = Day0Step.ManualQuiz;
            quizIndex = 0;
            RingingPhoneEffect.Instance?.TriggerImmediateRing();
            CaseZeroHUD.Instance?.RefreshObjectiveDisplay();
            MissionManager.Instance?.NotifyStatus("Manual read! Director Ferretti is calling on your Desk Phone (key 1) for a quick 3-question pop quiz.");
        }

        private void ReturnToQuizAfterManual()
        {
            if (CurrentStep != Day0Step.ManualQuiz) return;
            SoundManager.Instance?.Play("ui_click", 0.55f);
            OpenQuizModal();
        }

        private void OpenQuizModal()
        {
            ShowModalCard(quizCard);
            Texture2D supTex = Resources.Load<Texture2D>("Portraits/supervisor");
            if (supTex != null && quizPortrait != null) quizPortrait.texture = supTex;
            RefreshQuizQuestion();
        }

        private void RefreshQuizQuestion()
        {
            var q = QuizQuestions[Mathf.Clamp(quizIndex, 0, QuizQuestions.Length - 1)];
            StartTypewriter(quizPromptText, q.Prompt, quizSkipHint, animateDirector: false);
            quizStatusText.text = "<color=#5E4045>Pick the rule from the MDHA Manual. If you miss, the hardcover Manual opens straight to that spread.</color>";
            string[] prefixes = { "A", "B", "C" };
            for (int i = 0; i < 3; i++)
            {
                quizOptionLabels[i].text = $"<b><color=#631F2C>[{prefixes[i]}]</color></b>   {q.Options[i]}";
            }
        }

        private void OnQuizOptionClicked(int optionIdx)
        {
            var q = QuizQuestions[quizIndex];
            if (optionIdx == q.CorrectIndex)
            {
                Case01AudioSynth.Instance?.PlayVerifyTick();
                quizIndex++;
                if (quizIndex >= QuizQuestions.Length)
                {
                    CampaignStateManager.Instance?.CompleteObjective("d0_quiz");
                    PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Reliability, 5);
                    CloseDay0Modal();
                    CurrentStep = Day0Step.File1Audit;
                    SoundManager.Instance?.Play("evidence_unlock", 0.75f);
                    CaseZeroHUD.Instance?.RefreshObjectiveDisplay();
                    MissionManager.Instance?.NotifyStatus("Pop Quiz Passed (3/3)! Now open Top Archive Drawer B-01 (key 3) to audit Practice File 1.");
                }
                else
                {
                    RefreshQuizQuestion();
                }
            }
            else
            {
                SoundManager.Instance?.Play("wrong_buzz", 0.65f);
                if (CaseZeroHUD.Instance != null)
                {
                    CloseDay0Modal();
                    CaseZeroHUD.Instance.OpenBookReader(
                        "manual",
                        q.ManualSpreadIndex,
                        ReturnToQuizAfterManual,
                        "↩ Return to Ferretti's Quiz");
                    MissionManager.Instance?.NotifyStatus("Not quite — Director Ferretti opened the exact Manual spread for you. Review it and retry!");
                }
                else
                {
                    quizStatusText.text = "<color=#991B1B><b>Not quite!</b></color> <color=#2D333D>Review the MDHA rules and try again.</color>";
                }
            }
        }

        private void OpenFile1AuditModal()
        {
            file1Stamped = false;
            ShowModalCard(file1Card);
            file1FeedbackText.text = "<b>TRAINING TASK:</b> Inspect Author, Date, Funding & Directory above, then choose the matching MDHA stamp (no clock, no Rumor Meter).";
            file1StampBadge.SetActive(false);
            file1DoneBtn.gameObject.SetActive(false);
        }

        private void OnFile1StampClicked(AuditVerdict verdict)
        {
            if (file1Stamped) return;
            if (verdict == AuditVerdict.Verified)
            {
                file1Stamped = true;
                Case01AudioSynth.Instance?.PlayStampSuccess();
                EvidenceManager.Instance?.AddEvidence("practice_verified");
                CampaignStateManager.Instance?.CompleteObjective("d0_file1");
                PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Reliability, 6);

                file1StampBadge.SetActive(true);
                if (stampAnimRoutine != null) StopCoroutine(stampAnimRoutine);
                stampAnimRoutine = StartCoroutine(AnimateRubberStampRoutine(file1StampRect));

                file1FeedbackText.text =
                    "<color=#156045><b>✓ STAMP ACCEPTED — VERIFIED!</b></color>  " +
                    "Credible named doctor, Oct 2026 edition, MDHA directory match, zero hidden ads. Collected: <b>practice_verified</b>.";
                file1DoneBtn.gameObject.SetActive(true);
            }
            else
            {
                SoundManager.Instance?.Play("wrong_buzz", 0.6f);
                file1FeedbackText.text =
                    "<color=#9A5B13><b>TRY AGAIN:</b></color> Dr. Chiara Conti is named & verified in the MDHA Directory, dated Oct 2026, with zero sponsors or ads. Which stamp matches all four green checks?";
            }
        }

        private IEnumerator AnimateRubberStampRoutine(RectTransform stampRt)
        {
            if (stampRt == null) yield break;
            float elapsed = 0f;
            const float dur = 0.24f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Case01Palette.OutCubic(elapsed / dur);
                float scale = Mathf.Lerp(2.15f, 1.0f, t);
                float angle = Mathf.Lerp(-16f, -7.5f, t);
                stampRt.localScale = new Vector3(scale, scale, 1f);
                stampRt.localRotation = Quaternion.Euler(0f, 0f, angle);
                yield return null;
            }
            stampRt.localScale = Vector3.one;
            stampRt.localRotation = Quaternion.Euler(0f, 0f, -7.5f);
        }

        private void OnFile1DoneClicked()
        {
            CloseDay0Modal();
            CurrentStep = Day0Step.FerrettiFinalCall;
            RingingPhoneEffect.Instance?.TriggerImmediateRing();
            CaseZeroHUD.Instance?.RefreshObjectiveDisplay();
            MissionManager.Instance?.NotifyStatus("File 1 stamped VERIFIED! Answer your ringing Desk Phone (key 1) — Director Ferretti is calling.");
        }

        private void ShowDay0EveningTv()
        {
            string report = CampaignStateManager.Instance != null
                ? CampaignStateManager.Instance.BuildEveningReportRichText(0, "16:45", false)
                : "<b>DAY 0 COMPLETE</b>";

            if (DayBriefingAndTvOverlay.Instance != null)
            {
                DayBriefingAndTvOverlay.Instance.ShowHallwayTvTeaser(
                    0,
                    report + "\n\n<color=#4D4A45><i>Tutorial complete. Tomorrow: live citizen cases, 09:00–17:00 shift clock, and the Shared Rumor Meter!</i></color>",
                    "MEDORA EVENING NEWS",
                    "\"VitaPulse passes a million downloads\"",
                    "Viral wellness app crosses 1M installs overnight as neighborhood forums argue over privacy and miracle sleep claims...",
                    "START DAY 1 · TUESDAY (ALEX)  →",
                    FinishDay0AndStartDay1);
            }
            else
            {
                FinishDay0AndStartDay1();
            }
        }

        private void FinishDay0AndStartDay1()
        {
            CurrentStep = Day0Step.Completed;
            if (tourChecklistHud != null) tourChecklistHud.SetActive(false);
            if (tourTooltipBanner != null) tourTooltipBanner.SetActive(false);
            CampaignStateManager.Instance?.MarkDay0Completed();
            MissionManager.Instance?.BeginDay1FromDay0();
        }

        private void ShowFerrettiDialog(string ribbonLabel, string headerTitle, string bodyText, string buttonLabel, Action onContinue)
        {
            if (ferrettiRibbonText != null) ferrettiRibbonText.text = ribbonLabel;
            if (ferrettiHeaderText != null) ferrettiHeaderText.text = headerTitle;
            ferrettiDoorBtnLabel.text = buttonLabel;
            ferrettiDoorAction = onContinue;
            Texture2D supTex = Resources.Load<Texture2D>("Portraits/supervisor");
            if (supTex != null && ferrettiDoorPortrait != null) ferrettiDoorPortrait.texture = supTex;
            ShowModalCard(ferrettiDoorCard);
            StartTypewriter(ferrettiDoorBody, bodyText, ferrettiSkipHint, animateDirector: false);
        }

        private void StartTypewriter(Text target, string fullRichText, Text skipHint, bool animateDirector)
        {
            StopTypewriter(revealFull: false);
            activeTypewriterTarget = target;
            activeTypewriterFullText = fullRichText ?? "";
            activeTypewriterSkipHint = skipHint;
            if (skipHint != null) skipHint.gameObject.SetActive(true);
            if (animateDirector) DirectorFerretti3D.Instance?.SetTalking(true);
            typewriterRoutine = StartCoroutine(TypewriterRoutine(target, activeTypewriterFullText, skipHint, animateDirector));
        }

        private void StopTypewriter(bool revealFull)
        {
            if (typewriterRoutine != null)
            {
                StopCoroutine(typewriterRoutine);
                typewriterRoutine = null;
            }
            if (revealFull && activeTypewriterTarget != null && activeTypewriterFullText != null)
            {
                activeTypewriterTarget.text = activeTypewriterFullText;
            }
            if (activeTypewriterSkipHint != null)
            {
                activeTypewriterSkipHint.gameObject.SetActive(false);
            }
            DirectorFerretti3D.Instance?.SetTalking(false);
            activeTypewriterTarget = null;
            activeTypewriterFullText = null;
            activeTypewriterSkipHint = null;
        }

        private IEnumerator TypewriterRoutine(Text target, string fullText, Text skipHint, bool animateDirector)
        {
            if (target == null) yield break;
            target.text = "";

            int i = 0;
            int visibleChars = 0;
            var openTags = new Stack<string>();
            var visibleBuf = new StringBuilder(fullText.Length + 32);

            while (i < fullText.Length)
            {
                if (fullText[i] == '<')
                {
                    int close = fullText.IndexOf('>', i);
                    if (close > i)
                    {
                        string tag = fullText.Substring(i, close - i + 1);
                        visibleBuf.Append(tag);
                        if (tag.StartsWith("</"))
                        {
                            if (openTags.Count > 0) openTags.Pop();
                        }
                        else if (!tag.EndsWith("/>"))
                        {
                            int eqOrEnd = tag.IndexOf('=');
                            string tagName = eqOrEnd > 1
                                ? tag.Substring(1, eqOrEnd - 1)
                                : tag.Substring(1, tag.Length - 2);
                            openTags.Push(tagName);
                        }
                        i = close + 1;
                        continue;
                    }
                }

                char ch = fullText[i++];
                visibleBuf.Append(ch);
                visibleChars++;

                if (openTags.Count == 0)
                {
                    target.text = visibleBuf.ToString();
                }
                else
                {
                    var frameText = new StringBuilder(visibleBuf.ToString());
                    foreach (string tagName in openTags)
                    {
                        frameText.Append("</").Append(tagName).Append('>');
                    }
                    target.text = frameText.ToString();
                }

                if (!char.IsWhiteSpace(ch) && visibleChars % 3 == 0)
                {
                    SoundManager.Instance?.PlayVoiceBlip("supervisor", 0.30f);
                }

                float delay = (ch == '.' || ch == '!' || ch == '?' || ch == '\n') ? 0.042f : 0.014f;
                yield return new WaitForSecondsRealtime(delay);
            }

            target.text = fullText;
            if (skipHint != null) skipHint.gameObject.SetActive(false);
            if (animateDirector) DirectorFerretti3D.Instance?.SetTalking(false);
            typewriterRoutine = null;
            activeTypewriterTarget = null;
            activeTypewriterFullText = null;
            activeTypewriterSkipHint = null;
        }

        private void ShowModalCard(GameObject card)
        {
            StopTypewriter(revealFull: false);
            modalRoot.SetActive(true);
            ferrettiDoorCard.SetActive(card == ferrettiDoorCard);
            quizCard.SetActive(card == quizCard);
            file1Card.SetActive(card == file1Card);

            if (card != null)
            {
                if (popAnimRoutine != null) StopCoroutine(popAnimRoutine);
                popAnimRoutine = StartCoroutine(PopInCardRoutine(card.GetComponent<RectTransform>()));
            }

            CampaignStateManager.Instance?.PushClockPause("day0_modal");
            if (CameraViewpointController.Instance != null)
            {
                CameraViewpointController.Instance.IsCameraLockedByModal = true;
            }
        }

        private IEnumerator PopInCardRoutine(RectTransform rt)
        {
            if (rt == null) yield break;
            float elapsed = 0f;
            const float dur = 0.16f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float s = Mathf.Lerp(0.95f, 1f, Case01Palette.OutCubic(elapsed / dur));
                rt.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            rt.localScale = Vector3.one;
        }

        private void CloseDay0Modal()
        {
            StopTypewriter(revealFull: false);
            if (modalRoot != null) modalRoot.SetActive(false);
            CampaignStateManager.Instance?.PopClockPause("day0_modal");
            if (CameraViewpointController.Instance != null &&
                !IsCinematicPlaying &&
                (meetingBarRoot == null || !meetingBarRoot.activeSelf) &&
                (DayBriefingAndTvOverlay.Instance == null || !DayBriefingAndTvOverlay.Instance.IsOpen) &&
                (CaseZeroHUD.Instance == null || !CaseZeroHUD.Instance.HasAnyModalOpen))
            {
                CameraViewpointController.Instance.IsCameraLockedByModal = false;
            }
        }

        // =========================================================================
        // UI CONSTRUCTION (LOWER-THIRD MEETING BAR + EDITORIAL PARCHMENT MODALS)
        // =========================================================================

        private void BuildUI()
        {
            GameObject cGo = new GameObject("Day0TutorialCanvas");
            cGo.transform.SetParent(transform, false);
            tutorialCanvas = cGo.AddComponent<Canvas>();
            tutorialCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            tutorialCanvas.sortingOrder = 36;

            CanvasScaler scaler = cGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            cGo.AddComponent<GraphicRaycaster>();

            Sprite rounded = Case01IconLibrary.CrispCardSprite;

            // 1. Floating Tour Checklist — Yellow Legal Pad / Sticky Note (#F7EDBD + dark ink + tape)
            tourChecklistHud = new GameObject("TourChecklistHud");
            tourChecklistHud.transform.SetParent(cGo.transform, false);
            RectTransform tcRt = tourChecklistHud.AddComponent<RectTransform>();
            tcRt.anchorMin = new Vector2(0f, 0f); tcRt.anchorMax = new Vector2(0f, 0f);
            tcRt.pivot = new Vector2(0f, 0f);
            tcRt.anchoredPosition = new Vector2(28f, 94f);
            tcRt.sizeDelta = new Vector2(318f, 246f);
            tcRt.localRotation = Quaternion.Euler(0f, 0f, -1.0f);

            Image tcBg = tourChecklistHud.AddComponent<Image>();
            tcBg.color = StickyYellow;
            tcBg.raycastTarget = false;
            Shadow tcSh = tourChecklistHud.AddComponent<Shadow>();
            tcSh.effectColor = new Color(0f, 0f, 0f, 0.30f); tcSh.effectDistance = new Vector2(4f, -5f);
            Outline tcOl = tourChecklistHud.AddComponent<Outline>();
            tcOl.effectColor = new Color(0.72f, 0.62f, 0.36f, 0.90f); tcOl.effectDistance = new Vector2(1.5f, -1.5f);

            GameObject tapeGo = new GameObject("TapeStrip");
            tapeGo.transform.SetParent(tourChecklistHud.transform, false);
            RectTransform tapeRt = tapeGo.AddComponent<RectTransform>();
            tapeRt.anchorMin = new Vector2(0.5f, 1f); tapeRt.anchorMax = new Vector2(0.5f, 1f);
            tapeRt.pivot = new Vector2(0.5f, 0.5f);
            tapeRt.sizeDelta = new Vector2(82f, 18f); tapeRt.anchoredPosition = new Vector2(0f, 1f);
            Image tapeImg = tapeGo.AddComponent<Image>();
            tapeImg.color = new Color(1f, 0.99f, 0.94f, 0.58f);
            tapeImg.raycastTarget = false;

            GameObject padRule = new GameObject("PadRule");
            padRule.transform.SetParent(tourChecklistHud.transform, false);
            RectTransform prRt = padRule.AddComponent<RectTransform>();
            prRt.anchorMin = new Vector2(0f, 1f); prRt.anchorMax = new Vector2(1f, 1f);
            prRt.pivot = new Vector2(0.5f, 1f);
            prRt.offsetMin = new Vector2(14f, -44f); prRt.offsetMax = new Vector2(-14f, -42f);
            Image prImg = padRule.AddComponent<Image>();
            prImg.color = new Color(0.72f, 0.28f, 0.28f, 0.38f);
            prImg.raycastTarget = false;

            tourChecklistText = MakeText(tourChecklistHud.transform, uiFont, 15, FontStyle.Normal, InkPrimary, TextAnchor.UpperLeft, 220f);
            tourChecklistText.lineSpacing = 1.24f;
            RectTransform tctRt = tourChecklistText.GetComponent<RectTransform>();
            tctRt.anchorMin = Vector2.zero; tctRt.anchorMax = Vector2.one;
            tctRt.offsetMin = new Vector2(18f, 12f); tctRt.offsetMax = new Vector2(-16f, -16f);
            tourChecklistText.raycastTarget = false;
            tourChecklistHud.SetActive(false);

            // 2. Floating Station Tooltip Banner (bottom-center, warm parchment single-line editorial hint)
            tourTooltipBanner = new GameObject("TourTooltipBanner");
            tourTooltipBanner.transform.SetParent(cGo.transform, false);
            RectTransform ttRt = tourTooltipBanner.AddComponent<RectTransform>();
            ttRt.anchorMin = new Vector2(0.5f, 0f); ttRt.anchorMax = new Vector2(0.5f, 0f);
            ttRt.pivot = new Vector2(0.5f, 0f);
            ttRt.anchoredPosition = new Vector2(0f, 94f);
            ttRt.sizeDelta = new Vector2(960f, 58f);
            Image ttBg = tourTooltipBanner.AddComponent<Image>();
            if (rounded != null) { ttBg.sprite = rounded; ttBg.type = Image.Type.Sliced; }
            ttBg.color = PaperBase;
            ttBg.raycastTarget = false;
            Shadow ttSh = tourTooltipBanner.AddComponent<Shadow>();
            ttSh.effectColor = new Color(0f, 0f, 0f, 0.32f); ttSh.effectDistance = new Vector2(4f, -5f);
            AddBorder(tourTooltipBanner, PaperBorder);

            GameObject ttAccent = new GameObject("LeftAccent");
            ttAccent.transform.SetParent(tourTooltipBanner.transform, false);
            RectTransform taRt = ttAccent.AddComponent<RectTransform>();
            taRt.anchorMin = new Vector2(0f, 0f); taRt.anchorMax = new Vector2(0f, 1f);
            taRt.offsetMin = new Vector2(0f, 0f); taRt.offsetMax = new Vector2(8f, 0f);
            Image taImg = ttAccent.AddComponent<Image>();
            taImg.color = AccentBurgundy; taImg.raycastTarget = false;

            tourTooltipText = MakeText(tourTooltipBanner.transform, uiFont, 16, FontStyle.Normal, InkPrimary, TextAnchor.MiddleCenter, 48f);
            RectTransform tttRt = tourTooltipText.GetComponent<RectTransform>();
            tttRt.anchorMin = Vector2.zero; tttRt.anchorMax = Vector2.one;
            tttRt.offsetMin = new Vector2(22f, 4f); tttRt.offsetMax = new Vector2(-18f, -4f);
            tourTooltipText.raycastTarget = false;
            tourTooltipBanner.SetActive(false);

            // 3. Lower-Third Face-to-Face Meeting Room 505 Dialogue & 3-Question Bar (NO dark fullscreen backdrop!)
            BuildMeetingRoomLowerBar(cGo.transform, rounded);

            // 4. Warm Dark Espresso Modal Backdrop Root (for Phone Quiz, File 1 Audit & Final Phone Call)
            modalRoot = new GameObject("Day0ModalRoot");
            modalRoot.transform.SetParent(cGo.transform, false);
            RectTransform mrRt = modalRoot.AddComponent<RectTransform>();
            mrRt.anchorMin = Vector2.zero; mrRt.anchorMax = Vector2.one;
            mrRt.offsetMin = Vector2.zero; mrRt.offsetMax = Vector2.zero;
            modalRoot.AddComponent<Image>().color = new Color(0.06f, 0.05f, 0.04f, 0.78f);

            BuildFerrettiDoorCard(modalRoot.transform, rounded);
            BuildQuizCard(modalRoot.transform, rounded);
            BuildFile1Card(modalRoot.transform, rounded);

            modalRoot.SetActive(false);
        }

        private static Texture2D CreateBottomScrimTexture()
        {
            const int H = 128;
            Texture2D tex = new Texture2D(2, H, TextureFormat.RGBA32, mipChain: false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[2 * H];
            for (int y = 0; y < H; y++)
            {
                // y=0 is bottom (deep warm charcoal cinema scrim), y=H-1 is top (100% transparent!)
                float t = (float)y / (H - 1);
                float a = Mathf.Pow(1f - t, 1.55f) * 0.90f;
                Color c = new Color(0.06f, 0.055f, 0.055f, a);
                px[y * 2] = c;
                px[y * 2 + 1] = c;
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private void BuildMeetingRoomLowerBar(Transform parent, Sprite rounded)
        {
            Color wineRibbon = new Color(0.388f, 0.122f, 0.173f, 1f); // #631F2C — Warm Merlot Wine
            Color wineBtn    = new Color(0.502f, 0.169f, 0.231f, 1f); // #802B3B — Warm Wine CTA Button
            Color warmInk    = new Color(0.11f,  0.08f,  0.09f,  1f);

            // Subtle soft bottom scrim (keeps Meeting Room 505 bright and welcoming)
            meetingBarRoot = new GameObject("MeetingRoom505LowerBar");
            meetingBarRoot.transform.SetParent(parent, false);
            RectTransform rt = meetingBarRoot.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, 430f);

            RawImage scrim = meetingBarRoot.AddComponent<RawImage>();
            scrim.texture = CreateBottomScrimTexture();
            scrim.color = new Color(1f, 1f, 1f, 0.32f);
            scrim.raycastTarget = false;

            // Concept #1: Floating Wine+Gold Nameplate Tab + Warm Ivory Editorial Dialogue Card (sleek 1340px width!)
            GameObject shell = new GameObject("MeetingContent");
            shell.transform.SetParent(meetingBarRoot.transform, false);
            RectTransform cRt = shell.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0f); cRt.anchorMax = new Vector2(0.5f, 0f);
            cRt.pivot = new Vector2(0.5f, 0f);
            cRt.anchoredPosition = new Vector2(0f, 18f);
            cRt.sizeDelta = new Vector2(1340f, 344f);

            VerticalLayoutGroup shellV = shell.AddComponent<VerticalLayoutGroup>();
            shellV.padding = new RectOffset(0, 0, 0, 0); shellV.spacing = 0f;
            shellV.childControlWidth = true; shellV.childForceExpandWidth = true;
            shellV.childControlHeight = true; shellV.childForceExpandHeight = false;

            // 1. Floating Top Row: Left Wine+Gold Speaker Nameplate Tab | Right Step/Room Badge
            GameObject topTabRow = new GameObject("MeetingNameplateRow");
            topTabRow.transform.SetParent(shell.transform, false);
            topTabRow.AddComponent<RectTransform>();
            LayoutElement trLe = topTabRow.AddComponent<LayoutElement>();
            trLe.minHeight = 40f; trLe.preferredHeight = 40f; trLe.flexibleHeight = 0f;
            HorizontalLayoutGroup rh = topTabRow.AddComponent<HorizontalLayoutGroup>();
            rh.padding = new RectOffset(18, 18, 0, 0); rh.spacing = 12;
            rh.childAlignment = TextAnchor.LowerLeft;
            rh.childControlWidth = true; rh.childControlHeight = true;
            rh.childForceExpandWidth = false; rh.childForceExpandHeight = true;

            // Left Protruding Wine+Gold Nameplate Tab
            GameObject nameTab = new GameObject("SpeakerNameplate");
            nameTab.transform.SetParent(topTabRow.transform, false);
            nameTab.AddComponent<RectTransform>();
            LayoutElement ntLe = nameTab.AddComponent<LayoutElement>();
            ntLe.minWidth = 480f; ntLe.preferredWidth = 500f; ntLe.flexibleWidth = 0f;
            Image ntBg = nameTab.AddComponent<Image>();
            if (rounded != null) { ntBg.sprite = rounded; ntBg.type = Image.Type.Sliced; }
            ntBg.color = wineRibbon;
            Outline ntOl = nameTab.AddComponent<Outline>();
            ntOl.effectColor = GoldTrim; ntOl.effectDistance = new Vector2(1.5f, -1.5f);

            Text spk = MakeText(nameTab.transform, headingFont, 16, FontStyle.Bold, new Color(0.98f, 0.95f, 0.90f, 1f), TextAnchor.MiddleLeft, 36f);
            spk.text = "DIRECTOR ELENA FERRETTI   <size=12><color=#E8CFD4>·  MDHA DIRECTOR</color></size>";
            RectTransform spkRt = spk.GetComponent<RectTransform>();
            spkRt.anchorMin = Vector2.zero; spkRt.anchorMax = Vector2.one;
            spkRt.offsetMin = new Vector2(20f, 2f); spkRt.offsetMax = new Vector2(-16f, -2f);

            // Flexible spacer between left nameplate and right badge
            GameObject tabSpacer = new GameObject("TabSpacer");
            tabSpacer.transform.SetParent(topTabRow.transform, false);
            tabSpacer.AddComponent<RectTransform>();
            tabSpacer.AddComponent<LayoutElement>().flexibleWidth = 1f;

            // Right Compact Wine-Espresso Progress/Room Pill
            GameObject stepPill = new GameObject("StepPill");
            stepPill.transform.SetParent(topTabRow.transform, false);
            stepPill.AddComponent<RectTransform>();
            LayoutElement spLe = stepPill.AddComponent<LayoutElement>();
            spLe.minWidth = 420f; spLe.preferredWidth = 480f; spLe.flexibleWidth = 0f;
            Image spBg = stepPill.AddComponent<Image>();
            if (rounded != null) { spBg.sprite = rounded; spBg.type = Image.Type.Sliced; }
            spBg.color = new Color(0.18f, 0.09f, 0.12f, 0.92f);
            Outline spOl = stepPill.AddComponent<Outline>();
            spOl.effectColor = new Color(0.76f, 0.60f, 0.28f, 0.65f); spOl.effectDistance = new Vector2(1.2f, -1.2f);

            meetingBadgeText = MakeText(stepPill.transform, monoFont, 13, FontStyle.Bold, new Color(0.96f, 0.88f, 0.72f, 0.98f), TextAnchor.MiddleCenter, 34f);
            RectTransform mbRt = meetingBadgeText.GetComponent<RectTransform>();
            mbRt.anchorMin = Vector2.zero; mbRt.anchorMax = Vector2.one;
            mbRt.offsetMin = new Vector2(14f, 2f); mbRt.offsetMax = new Vector2(-14f, -2f);

            // Main Warm Ivory Editorial Dialogue Card framed in Antique Gold
            GameObject card = new GameObject("MeetingBodyCard");
            card.transform.SetParent(shell.transform, false);
            card.AddComponent<RectTransform>();
            LayoutElement cardLe = card.AddComponent<LayoutElement>();
            cardLe.flexibleHeight = 1f; cardLe.preferredHeight = 304f;
            Image cardBg = card.AddComponent<Image>();
            if (rounded != null) { cardBg.sprite = rounded; cardBg.type = Image.Type.Sliced; }
            cardBg.color = new Color(0.969f, 0.945f, 0.894f, 0.985f); // Warm Editorial Ivory (#F7F1E4)
            Shadow cardSh = card.AddComponent<Shadow>();
            cardSh.effectColor = new Color(0f, 0f, 0f, 0.38f); cardSh.effectDistance = new Vector2(0f, -6f);
            Outline cardOl = card.AddComponent<Outline>();
            cardOl.effectColor = GoldTrim; cardOl.effectDistance = new Vector2(2f, -2f);

            VerticalLayoutGroup v = card.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(30, 30, 18, 18); v.spacing = 12;
            v.childControlWidth = true; v.childForceExpandWidth = true;
            v.childControlHeight = true; v.childForceExpandHeight = false;

            Transform content = card.transform;

            // 2. Crisp High-Contrast Dialogue Text with Editorial Wine Left Accent Bar
            GameObject speechBox = new GameObject("SpeechBox");
            speechBox.transform.SetParent(content, false);
            speechBox.AddComponent<RectTransform>();
            meetingSpeechRowLe = speechBox.AddComponent<LayoutElement>();
            meetingSpeechRowLe.preferredHeight = 138f;
            meetingSpeechRowLe.flexibleHeight = 1f;
            Image sbImg = speechBox.AddComponent<Image>();
            sbImg.color = new Color(0f, 0f, 0f, 0.01f); // invisible click-to-reveal hitbox
            Button skipBtn = speechBox.AddComponent<Button>();
            skipBtn.targetGraphic = sbImg;
            skipBtn.transition = Selectable.Transition.None;
            skipBtn.onClick.AddListener(() => StopTypewriter(revealFull: true));

            // 3.5px Wine Left Editorial Accent Bar alongside Ferretti's speech
            GameObject qAccent = new GameObject("SpeechLeftAccent");
            qAccent.transform.SetParent(speechBox.transform, false);
            RectTransform qaRt = qAccent.AddComponent<RectTransform>();
            qaRt.anchorMin = new Vector2(0f, 0.08f); qaRt.anchorMax = new Vector2(0f, 0.94f);
            qaRt.offsetMin = Vector2.zero; qaRt.offsetMax = new Vector2(3.5f, 0f);
            Image qaImg = qAccent.AddComponent<Image>();
            qaImg.color = wineRibbon; qaImg.raycastTarget = false;

            meetingSpeechText = MakeText(speechBox.transform, uiFont, 22, FontStyle.Normal, warmInk, TextAnchor.UpperLeft, 138f);
            meetingSpeechText.lineSpacing = 1.30f;
            RectTransform msRt = meetingSpeechText.GetComponent<RectTransform>();
            msRt.anchorMin = Vector2.zero; msRt.anchorMax = Vector2.one;
            msRt.offsetMin = new Vector2(18f, 16f); msRt.offsetMax = new Vector2(-4f, -2f);

            meetingSkipHint = MakeText(speechBox.transform, uiFont, 12, FontStyle.Italic, new Color(0.45f, 0.34f, 0.36f, 0.85f), TextAnchor.LowerRight, 18f);
            meetingSkipHint.text = "Click to reveal »";
            RectTransform mshRt = meetingSkipHint.GetComponent<RectTransform>();
            mshRt.anchorMin = Vector2.zero; mshRt.anchorMax = Vector2.one;
            mshRt.offsetMin = new Vector2(4f, 0f); mshRt.offsetMax = new Vector2(-4f, 0f);
            meetingSkipHint.gameObject.SetActive(false);

            // Subtle warm gold hairline above choices / footer
            MakeRule(content, new Color(0.76f, 0.60f, 0.28f, 0.45f), 1.5f);

            // 3. Bright Warm Ivory Choice Cards
            meetingChoicesRow = new GameObject("MeetingChoicesRow");
            meetingChoicesRow.transform.SetParent(content.transform, false);
            meetingChoicesRow.AddComponent<RectTransform>();
            meetingChoicesRow.AddComponent<LayoutElement>().preferredHeight = 138f;
            HorizontalLayoutGroup ch = meetingChoicesRow.AddComponent<HorizontalLayoutGroup>();
            ch.spacing = 16; ch.childControlWidth = true; ch.childControlHeight = true;
            ch.childForceExpandWidth = true; ch.childForceExpandHeight = true;

            string[] tierTags = { "GUIDED", "BALANCED", "INDEPENDENT" };
            Color[] tierCols =
            {
                new Color(0.62f, 0.41f, 0.10f, 1f), // Warm Antique Ochre
                new Color(0.502f, 0.169f, 0.231f, 1f), // Warm Merlot Wine
                new Color(0.11f, 0.42f, 0.32f, 1f)  // Refined Pine-Emerald
            };
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                GameObject cardGo = new GameObject($"DhliChoice_{i}");
                cardGo.transform.SetParent(meetingChoicesRow.transform, false);
                cardGo.AddComponent<RectTransform>();
                Image cImg = cardGo.AddComponent<Image>();
                if (rounded != null) { cImg.sprite = rounded; cImg.type = Image.Type.Sliced; }
                cImg.color = PaperWhite;
                AddBorder(cardGo, PaperBorder);
                Shadow cSh = cardGo.AddComponent<Shadow>();
                cSh.effectColor = new Color(0f, 0f, 0f, 0.10f); cSh.effectDistance = new Vector2(0f, -3f);

                Button btn = cardGo.AddComponent<Button>();
                btn.targetGraphic = cImg;
                ColorBlock cb = btn.colors;
                cb.normalColor = Color.white;
                cb.highlightedColor = new Color(1.00f, 0.96f, 0.95f, 1f);
                cb.pressedColor = new Color(0.93f, 0.85f, 0.86f, 1f);
                cb.fadeDuration = 0.08f;
                btn.colors = cb;
                btn.onClick.AddListener(() => OnMeetingChoiceClicked(idx));

                // Clean left accent bar
                GameObject leftBar = new GameObject("LeftAccent");
                leftBar.transform.SetParent(cardGo.transform, false);
                RectTransform lbRt = leftBar.AddComponent<RectTransform>();
                lbRt.anchorMin = new Vector2(0f, 0.12f); lbRt.anchorMax = new Vector2(0f, 0.88f);
                lbRt.offsetMin = new Vector2(0f, 0f); lbRt.offsetMax = new Vector2(4.5f, 0f);
                Image lbImg = leftBar.AddComponent<Image>();
                lbImg.color = tierCols[i];
                lbImg.raycastTarget = false;
                leftBar.AddComponent<LayoutElement>().ignoreLayout = true;

                VerticalLayoutGroup cv = cardGo.AddComponent<VerticalLayoutGroup>();
                cv.padding = new RectOffset(20, 16, 12, 12); cv.spacing = 6;
                cv.childControlWidth = true; cv.childForceExpandWidth = true;
                cv.childControlHeight = true; cv.childForceExpandHeight = false;

                GameObject tagRow = new GameObject("TagRow");
                tagRow.transform.SetParent(cardGo.transform, false);
                tagRow.AddComponent<RectTransform>();
                tagRow.AddComponent<LayoutElement>().preferredHeight = 22f;
                HorizontalLayoutGroup trH = tagRow.AddComponent<HorizontalLayoutGroup>();
                trH.childControlWidth = true; trH.childControlHeight = true;
                trH.childForceExpandWidth = false; trH.childForceExpandHeight = true;

                Text tag = MakeText(tagRow.transform, headingFont, 14, FontStyle.Bold, tierCols[i], TextAnchor.MiddleLeft, 22f);
                tag.text = $"●  {tierTags[i]}";
                tag.GetComponent<LayoutElement>().flexibleWidth = 1f;

                Text arrowCue = MakeText(tagRow.transform, uiFont, 15, FontStyle.Bold, new Color(0.50f, 0.25f, 0.30f, 0.65f), TextAnchor.MiddleRight, 22f);
                arrowCue.text = "→";
                arrowCue.GetComponent<LayoutElement>().preferredWidth = 24f;

                Text ttl = MakeText(cardGo.transform, headingFont, 20, FontStyle.Bold, warmInk, TextAnchor.MiddleLeft, 28f);
                Text dsc = MakeText(cardGo.transform, uiFont, 15, FontStyle.Normal, new Color(0.28f, 0.23f, 0.24f, 1f), TextAnchor.UpperLeft, 52f);
                dsc.lineSpacing = 1.20f;

                meetingChoiceBtns[i] = btn;
                meetingChoiceTitleTexts[i] = ttl;
                meetingChoiceDescTexts[i] = dsc;
            }
            meetingChoicesRow.SetActive(false);

            // 4. Balanced Footer Row: Left Context/DHLI Stat Strip | Right Sleek Action Button
            GameObject btnRow = new GameObject("ContinueRow");
            btnRow.transform.SetParent(content.transform, false);
            btnRow.AddComponent<RectTransform>();
            LayoutElement brLe = btnRow.AddComponent<LayoutElement>();
            brLe.minHeight = 46f; brLe.preferredHeight = 46f; brLe.flexibleHeight = 0f;
            HorizontalLayoutGroup bh = btnRow.AddComponent<HorizontalLayoutGroup>();
            bh.spacing = 20;
            bh.childAlignment = TextAnchor.MiddleLeft;
            bh.childControlWidth = true; bh.childForceExpandWidth = false;
            bh.childControlHeight = false; bh.childForceExpandHeight = false;

            GameObject leftFoot = new GameObject("FooterLeft");
            leftFoot.transform.SetParent(btnRow.transform, false);
            leftFoot.AddComponent<RectTransform>().sizeDelta = new Vector2(600f, 44f);
            LayoutElement lfLe = leftFoot.AddComponent<LayoutElement>();
            lfLe.flexibleWidth = 1f; lfLe.minWidth = 0f; lfLe.minHeight = 44f; lfLe.preferredHeight = 44f;

            meetingFooterInfoText = MakeText(leftFoot.transform, uiFont, 15, FontStyle.Normal, new Color(0.26f, 0.20f, 0.21f, 0.95f), TextAnchor.MiddleLeft, 48f);
            RectTransform fiRt = meetingFooterInfoText.GetComponent<RectTransform>();
            fiRt.anchorMin = Vector2.zero; fiRt.anchorMax = Vector2.one;
            fiRt.offsetMin = new Vector2(2f, 0f); fiRt.offsetMax = Vector2.zero;

            meetingStatsStripObj = new GameObject("DhliStatsStrip");
            meetingStatsStripObj.transform.SetParent(leftFoot.transform, false);
            RectTransform stRt = meetingStatsStripObj.AddComponent<RectTransform>();
            stRt.anchorMin = Vector2.zero; stRt.anchorMax = Vector2.one;
            stRt.offsetMin = Vector2.zero; stRt.offsetMax = new Vector2(-12f, 0f);
            HorizontalLayoutGroup stLay = meetingStatsStripObj.AddComponent<HorizontalLayoutGroup>();
            stLay.spacing = 12; stLay.childControlWidth = true; stLay.childControlHeight = true;
            stLay.childForceExpandWidth = true; stLay.childForceExpandHeight = true;

            Color[] statCols =
            {
                new Color(0.62f, 0.41f, 0.10f, 1f), // Reliability Ochre
                new Color(0.502f, 0.169f, 0.231f, 1f), // Privacy Merlot Wine
                new Color(0.11f, 0.42f, 0.32f, 1f)  // Navigation Pine-Emerald
            };
            for (int s = 0; s < 3; s++)
            {
                GameObject pill = new GameObject($"StatPill_{s}");
                pill.transform.SetParent(meetingStatsStripObj.transform, false);
                pill.AddComponent<RectTransform>();
                Image pImg = pill.AddComponent<Image>();
                if (rounded != null) { pImg.sprite = rounded; pImg.type = Image.Type.Sliced; }
                pImg.color = PaperWhite;
                pImg.raycastTarget = false;
                AddBorder(pill, PaperBorder);

                VerticalLayoutGroup pv = pill.AddComponent<VerticalLayoutGroup>();
                pv.padding = new RectOffset(14, 14, 7, 8); pv.spacing = 6;
                pv.childControlWidth = true; pv.childForceExpandWidth = true;
                pv.childControlHeight = true; pv.childForceExpandHeight = false;

                meetingStatTexts[s] = MakeText(pill.transform, monoFont, 14, FontStyle.Bold, statCols[s], TextAnchor.MiddleLeft, 22f);

                GameObject barTrack = new GameObject("Track");
                barTrack.transform.SetParent(pill.transform, false);
                barTrack.AddComponent<RectTransform>();
                barTrack.AddComponent<LayoutElement>().preferredHeight = 8f;
                Image trImg = barTrack.AddComponent<Image>();
                trImg.color = new Color(0.76f, 0.70f, 0.62f, 0.65f);
                trImg.raycastTarget = false;

                GameObject barFill = new GameObject("Fill");
                barFill.transform.SetParent(barTrack.transform, false);
                RectTransform bfRt = barFill.AddComponent<RectTransform>();
                bfRt.anchorMin = Vector2.zero; bfRt.anchorMax = new Vector2(0.55f, 1f);
                bfRt.offsetMin = Vector2.zero; bfRt.offsetMax = Vector2.zero;
                Image bfImg = barFill.AddComponent<Image>();
                bfImg.color = statCols[s];
                bfImg.raycastTarget = false;
                meetingStatFills[s] = bfImg;
            }
            meetingStatsStripObj.SetActive(false);

            meetingContinueBtn = MakeButton(btnRow.transform, uiFont, rounded, "CONTINUE  →", wineBtn, new Color(0.98f, 0.96f, 0.92f, 1f), 42f, () =>
            {
                if (typewriterRoutine != null)
                {
                    StopTypewriter(revealFull: true);
                    return;
                }
                meetingContinueAction?.Invoke();
            });
            meetingContinueBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(336f, 42f);
            LayoutElement mcLe = meetingContinueBtn.GetComponent<LayoutElement>();
            mcLe.minWidth = 320f; mcLe.preferredWidth = 336f; mcLe.flexibleWidth = 0f;
            mcLe.minHeight = 42f; mcLe.preferredHeight = 42f; mcLe.flexibleHeight = 0f;
            AddBorder(meetingContinueBtn.gameObject, new Color(0.76f, 0.60f, 0.28f, 0.72f));
            Shadow mcSh = meetingContinueBtn.gameObject.AddComponent<Shadow>();
            mcSh.effectColor = new Color(0f, 0f, 0f, 0.20f); mcSh.effectDistance = new Vector2(0f, -2.5f);
            meetingContinueBtnLabel = meetingContinueBtn.GetComponentInChildren<Text>();
            if (meetingContinueBtnLabel != null) meetingContinueBtnLabel.fontSize = 14;

            meetingBarRoot.SetActive(false);
        }

        private void BuildFerrettiDoorCard(Transform parent, Sprite rounded)
        {
            Color execNavy   = new Color(0.388f, 0.122f, 0.173f, 1f); // #631F2C — warm merlot wine / şarap bordo
            Color execBtn    = new Color(0.502f, 0.169f, 0.231f, 1f); // #802B3B — warm wine button

            ferrettiDoorCard = CreateParchmentModalShell(parent, "FerrettiDoorCard", 960f, 490f, rounded);
            VerticalLayoutGroup outerV = ferrettiDoorCard.AddComponent<VerticalLayoutGroup>();
            outerV.padding = new RectOffset(0, 0, 0, 0); outerV.spacing = 0;
            outerV.childControlWidth = true; outerV.childForceExpandWidth = true;
            outerV.childControlHeight = true; outerV.childForceExpandHeight = false;

            GameObject ribbon = new GameObject("CallRibbon");
            ribbon.transform.SetParent(ferrettiDoorCard.transform, false);
            ribbon.AddComponent<RectTransform>();
            ribbon.AddComponent<LayoutElement>().preferredHeight = 46f;
            ribbon.AddComponent<Image>().color = execNavy;
            ferrettiRibbonText = MakeText(ribbon.transform, monoFont, 14, FontStyle.Bold, new Color(0.95f, 0.96f, 0.98f, 1f), TextAnchor.MiddleLeft, 42f);
            ferrettiRibbonText.text = "<color=#6EE7B7>●</color>  LIVE CALL  ·  EXT. 5001  ·  DIRECTOR ELENA FERRETTI";
            RectTransform frRt = ferrettiRibbonText.GetComponent<RectTransform>();
            frRt.anchorMin = Vector2.zero; frRt.anchorMax = Vector2.one;
            frRt.offsetMin = new Vector2(28f, 4f); frRt.offsetMax = new Vector2(-28f, -4f);

            MakeRule(ferrettiDoorCard.transform, GoldTrim, 2.5f);

            GameObject content = new GameObject("Content");
            content.transform.SetParent(ferrettiDoorCard.transform, false);
            content.AddComponent<RectTransform>();
            content.AddComponent<LayoutElement>().flexibleHeight = 1f;
            VerticalLayoutGroup v = content.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(30, 30, 20, 22); v.spacing = 14;
            v.childControlWidth = true; v.childForceExpandWidth = true;
            v.childControlHeight = true; v.childForceExpandHeight = false;

            ferrettiHeaderText = MakeText(content.transform, headingFont, 21, FontStyle.Bold, execNavy, TextAnchor.MiddleLeft, 28f);
            ferrettiHeaderText.text = "DIRECTOR ELENA FERRETTI  ·  MDHA ROOM 504";
            MakeRule(content.transform, PaperBorder, 1.5f);

            GameObject row = new GameObject("Row");
            row.transform.SetParent(content.transform, false);
            row.AddComponent<RectTransform>();
            LayoutElement rLe = row.AddComponent<LayoutElement>();
            rLe.preferredHeight = 248f; rLe.flexibleHeight = 1f;
            HorizontalLayoutGroup h = row.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 22; h.childControlWidth = true; h.childControlHeight = true;
            h.childForceExpandWidth = false; h.childForceExpandHeight = true;
            h.childAlignment = TextAnchor.UpperLeft;

            // Clean 1:1 square portrait container (vertically centered inside column, ZERO top/bottom black bars!)
            GameObject pCol = new GameObject("PortraitCol");
            pCol.transform.SetParent(row.transform, false);
            pCol.AddComponent<RectTransform>();
            LayoutElement pcLe = pCol.AddComponent<LayoutElement>();
            pcLe.preferredWidth = 168f; pcLe.minWidth = 168f; pcLe.flexibleWidth = 0f;
            VerticalLayoutGroup pcV = pCol.AddComponent<VerticalLayoutGroup>();
            pcV.childAlignment = TextAnchor.UpperCenter;
            pcV.childControlWidth = true; pcV.childControlHeight = false;
            pcV.childForceExpandWidth = true; pcV.childForceExpandHeight = false;

            GameObject pWrap = new GameObject("PortraitWrap");
            pWrap.transform.SetParent(pCol.transform, false);
            pWrap.AddComponent<RectTransform>().sizeDelta = new Vector2(168f, 168f);
            pWrap.AddComponent<LayoutElement>().preferredHeight = 168f;
            Image pwImg = pWrap.AddComponent<Image>();
            if (rounded != null) { pwImg.sprite = rounded; pwImg.type = Image.Type.Sliced; }
            pwImg.color = PaperWhite;
            AddBorder(pWrap, PaperBorder);
            Shadow pSh = pWrap.AddComponent<Shadow>();
            pSh.effectColor = new Color(0f, 0f, 0f, 0.16f); pSh.effectDistance = new Vector2(2f, -3f);

            GameObject pr = new GameObject("Portrait");
            pr.transform.SetParent(pWrap.transform, false);
            RectTransform prRt = pr.AddComponent<RectTransform>();
            prRt.anchorMin = Vector2.zero; prRt.anchorMax = Vector2.one;
            prRt.offsetMin = new Vector2(5f, 5f); prRt.offsetMax = new Vector2(-5f, -5f);
            ferrettiDoorPortrait = pr.AddComponent<RawImage>();
            AspectRatioFitter arf = pr.AddComponent<AspectRatioFitter>();
            arf.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            arf.aspectRatio = 1f;

            // Spacious warm ivory speech card (generous padding so multi-paragraph text NEVER overflows!)
            GameObject speechBox = new GameObject("SpeechBox");
            speechBox.transform.SetParent(row.transform, false);
            speechBox.AddComponent<RectTransform>();
            LayoutElement sbLe = speechBox.AddComponent<LayoutElement>();
            sbLe.minWidth = 0f; sbLe.preferredWidth = 0f; sbLe.flexibleWidth = 1f;
            Image sbImg = speechBox.AddComponent<Image>();
            if (rounded != null) { sbImg.sprite = rounded; sbImg.type = Image.Type.Sliced; }
            sbImg.color = PaperWhite;
            AddBorder(speechBox, PaperBorder);
            Button skipBtn = speechBox.AddComponent<Button>();
            skipBtn.targetGraphic = sbImg;
            skipBtn.transition = Selectable.Transition.None;
            skipBtn.onClick.AddListener(() => StopTypewriter(revealFull: true));

            ferrettiDoorBody = MakeText(speechBox.transform, uiFont, 19, FontStyle.Normal, new Color(0.11f, 0.08f, 0.09f, 1f), TextAnchor.UpperLeft, 210f);
            ferrettiDoorBody.lineSpacing = 1.24f;
            RectTransform fdbRt = ferrettiDoorBody.GetComponent<RectTransform>();
            fdbRt.anchorMin = Vector2.zero; fdbRt.anchorMax = Vector2.one;
            fdbRt.offsetMin = new Vector2(22f, 28f); fdbRt.offsetMax = new Vector2(-22f, -18f);

            ferrettiSkipHint = MakeText(speechBox.transform, uiFont, 12, FontStyle.Italic, InkMuted, TextAnchor.LowerRight, 20f);
            ferrettiSkipHint.text = "Click to reveal »";
            RectTransform fshRt = ferrettiSkipHint.GetComponent<RectTransform>();
            fshRt.anchorMin = Vector2.zero; fshRt.anchorMax = Vector2.one;
            fshRt.offsetMin = new Vector2(14f, 8f); fshRt.offsetMax = new Vector2(-16f, -8f);
            ferrettiSkipHint.gameObject.SetActive(false);

            GameObject btnRow = new GameObject("DoorBtnRow");
            btnRow.transform.SetParent(content.transform, false);
            btnRow.AddComponent<RectTransform>();
            btnRow.AddComponent<LayoutElement>().preferredHeight = 52f;
            HorizontalLayoutGroup bH = btnRow.AddComponent<HorizontalLayoutGroup>();
            bH.childAlignment = TextAnchor.MiddleRight;
            bH.childControlWidth = true; bH.childForceExpandWidth = false;
            bH.childControlHeight = true; bH.childForceExpandHeight = true;

            Button btn = MakeButton(btnRow.transform, uiFont, rounded, "CONTINUE", execBtn, Color.white, 50f, () =>
            {
                if (typewriterRoutine != null)
                {
                    StopTypewriter(revealFull: true);
                    return;
                }
                SoundManager.Instance?.Play("ui_click", 0.6f);
                ferrettiDoorAction?.Invoke();
            });
            LayoutElement bLe = btn.GetComponent<LayoutElement>();
            bLe.minWidth = 340f; bLe.preferredWidth = 360f; bLe.flexibleWidth = 0f;
            AddBorder(btn.gameObject, new Color(0.76f, 0.60f, 0.28f, 0.55f));
            ferrettiDoorBtnLabel = btn.GetComponentInChildren<Text>();
        }

        private void BuildQuizCard(Transform parent, Sprite rounded)
        {
            Color execNavy = new Color(0.388f, 0.122f, 0.173f, 1f); // #631F2C — warm merlot wine unified across Day 0/1 modals

            quizCard = CreateParchmentModalShell(parent, "Day0QuizCard", 1040f, 570f, rounded);
            VerticalLayoutGroup outerV = quizCard.AddComponent<VerticalLayoutGroup>();
            outerV.padding = new RectOffset(0, 0, 0, 0); outerV.spacing = 0;
            outerV.childControlWidth = true; outerV.childForceExpandWidth = true;
            outerV.childControlHeight = true; outerV.childForceExpandHeight = false;

            GameObject ribbon = new GameObject("QuizRibbon");
            ribbon.transform.SetParent(quizCard.transform, false);
            ribbon.AddComponent<RectTransform>();
            ribbon.AddComponent<LayoutElement>().preferredHeight = 46f;
            ribbon.AddComponent<Image>().color = execNavy;
            Text rTxt = MakeText(ribbon.transform, monoFont, 14, FontStyle.Bold, new Color(0.95f, 0.96f, 0.98f, 1f), TextAnchor.MiddleLeft, 42f);
            rTxt.text = "<color=#6EE7B7>●</color>  LIVE CALL  ·  EXT. 5001  ·  DIRECTOR ELENA FERRETTI  (MANUAL CHECK)";
            RectTransform rrRt = rTxt.GetComponent<RectTransform>();
            rrRt.anchorMin = Vector2.zero; rrRt.anchorMax = Vector2.one;
            rrRt.offsetMin = new Vector2(28f, 4f); rrRt.offsetMax = new Vector2(-28f, -4f);

            MakeRule(quizCard.transform, GoldTrim, 2.5f);

            GameObject content = new GameObject("QuizContent");
            content.transform.SetParent(quizCard.transform, false);
            content.AddComponent<RectTransform>();
            content.AddComponent<LayoutElement>().flexibleHeight = 1f;
            VerticalLayoutGroup v = content.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(32, 32, 22, 22); v.spacing = 14;
            v.childControlWidth = true; v.childForceExpandWidth = true;
            v.childControlHeight = true; v.childForceExpandHeight = false;

            // Compact, balanced 132px Question Row with strict 1:1 square portrait
            GameObject qRow = new GameObject("QRow");
            qRow.transform.SetParent(content.transform, false);
            qRow.AddComponent<RectTransform>();
            qRow.AddComponent<LayoutElement>().preferredHeight = 132f;
            HorizontalLayoutGroup qh = qRow.AddComponent<HorizontalLayoutGroup>();
            qh.spacing = 20; qh.childControlWidth = true; qh.childControlHeight = true;
            qh.childForceExpandWidth = false; qh.childForceExpandHeight = true;

            GameObject pWrap = new GameObject("PortraitWrap");
            pWrap.transform.SetParent(qRow.transform, false);
            pWrap.AddComponent<RectTransform>();
            LayoutElement pwLe = pWrap.AddComponent<LayoutElement>();
            pwLe.preferredWidth = 132f; pwLe.minWidth = 132f; pwLe.flexibleWidth = 0f;
            Image pwImg = pWrap.AddComponent<Image>();
            if (rounded != null) { pwImg.sprite = rounded; pwImg.type = Image.Type.Sliced; }
            pwImg.color = PaperWhite;
            AddBorder(pWrap, PaperBorder);
            Shadow pSh = pWrap.AddComponent<Shadow>();
            pSh.effectColor = new Color(0f, 0f, 0f, 0.14f); pSh.effectDistance = new Vector2(2f, -3f);

            GameObject pr = new GameObject("Portrait");
            pr.transform.SetParent(pWrap.transform, false);
            RectTransform prRt = pr.AddComponent<RectTransform>();
            prRt.anchorMin = Vector2.zero; prRt.anchorMax = Vector2.one;
            prRt.offsetMin = new Vector2(4f, 4f); prRt.offsetMax = new Vector2(-4f, -4f);
            quizPortrait = pr.AddComponent<RawImage>();
            AspectRatioFitter qArf = pr.AddComponent<AspectRatioFitter>();
            qArf.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            qArf.aspectRatio = 1f;

            GameObject qBox = new GameObject("QuestionBox");
            qBox.transform.SetParent(qRow.transform, false);
            qBox.AddComponent<RectTransform>();
            LayoutElement qbLe = qBox.AddComponent<LayoutElement>();
            qbLe.minWidth = 0f; qbLe.preferredWidth = 0f; qbLe.flexibleWidth = 1f;
            Image qbImg = qBox.AddComponent<Image>();
            if (rounded != null) { qbImg.sprite = rounded; qbImg.type = Image.Type.Sliced; }
            qbImg.color = PaperWhite;
            AddBorder(qBox, PaperBorder);
            Button qSkipBtn = qBox.AddComponent<Button>();
            qSkipBtn.targetGraphic = qbImg;
            qSkipBtn.transition = Selectable.Transition.None;
            qSkipBtn.onClick.AddListener(() => StopTypewriter(revealFull: true));

            quizPromptText = MakeText(qBox.transform, headingFont, 21, FontStyle.Bold, InkPrimary, TextAnchor.MiddleLeft, 114f);
            quizPromptText.lineSpacing = 1.24f;
            RectTransform qpRt = quizPromptText.GetComponent<RectTransform>();
            qpRt.anchorMin = Vector2.zero; qpRt.anchorMax = Vector2.one;
            qpRt.offsetMin = new Vector2(22f, 18f); qpRt.offsetMax = new Vector2(-22f, -12f);

            quizSkipHint = MakeText(qBox.transform, uiFont, 12, FontStyle.Italic, InkMuted, TextAnchor.LowerRight, 18f);
            quizSkipHint.text = "Click to reveal »";
            RectTransform qsRt = quizSkipHint.GetComponent<RectTransform>();
            qsRt.anchorMin = Vector2.zero; qsRt.anchorMax = Vector2.one;
            qsRt.offsetMin = new Vector2(12f, 6f); qsRt.offsetMax = new Vector2(-14f, -6f);
            quizSkipHint.gameObject.SetActive(false);

            MakeRule(content.transform, PaperBorder, 1.5f);

            // 3 Crisp Elevated White Answer Cards with Executive Navy left pip & high-contrast dark ink
            for (int i = 0; i < 3; i++)
            {
                int optIdx = i;
                Button ob = MakeButton(content.transform, uiFont, rounded, "Option", PaperWhite, InkPrimary, 74f, () => OnQuizOptionClicked(optIdx));
                AddBorder(ob.gameObject, new Color(0.56f, 0.50f, 0.42f, 0.90f));
                Shadow oSh = ob.gameObject.AddComponent<Shadow>();
                oSh.effectColor = new Color(0f, 0f, 0f, 0.12f); oSh.effectDistance = new Vector2(0f, -3f);
                ColorBlock cb = ob.colors;
                cb.normalColor = Color.white;
                cb.highlightedColor = new Color(0.99f, 0.94f, 0.94f, 1f);
                cb.pressedColor = new Color(0.94f, 0.85f, 0.86f, 1f);
                ob.colors = cb;

                GameObject pip = new GameObject("LeftPip");
                pip.transform.SetParent(ob.transform, false);
                RectTransform pRt = pip.AddComponent<RectTransform>();
                pRt.anchorMin = new Vector2(0f, 0.14f); pRt.anchorMax = new Vector2(0f, 0.86f);
                pRt.offsetMin = new Vector2(0f, 0f); pRt.offsetMax = new Vector2(5f, 0f);
                Image pipImg = pip.AddComponent<Image>();
                pipImg.color = execNavy;
                pipImg.raycastTarget = false;

                Text lbl = ob.GetComponentInChildren<Text>();
                lbl.alignment = TextAnchor.MiddleLeft;
                lbl.fontSize = 19;
                lbl.fontStyle = FontStyle.Normal;
                lbl.color = new Color(0.11f, 0.08f, 0.09f, 1f);
                RectTransform lblRt = lbl.GetComponent<RectTransform>();
                lblRt.offsetMin = new Vector2(24f, 8f); lblRt.offsetMax = new Vector2(-22f, -8f);
                quizOptionBtns[i] = ob;
                quizOptionLabels[i] = lbl;
            }

            quizStatusText = MakeText(content.transform, uiFont, 15, FontStyle.Italic, InkMuted, TextAnchor.MiddleLeft, 30f);
        }

        private void BuildFile1Card(Transform parent, Sprite rounded)
        {
            // Clean cohesive Warm Merlot Wine (Şarap Bordo) + Archival Ivory Paper Audit Dossier
            Color execNavy   = new Color(0.388f, 0.122f, 0.173f, 1f); // #631F2C — warm merlot wine
            Color stampGreen = new Color(0.11f,  0.40f,  0.31f,  1f); // Refined Pine-Emerald VERIFIED
            Color stampAmber = new Color(0.62f,  0.43f,  0.16f,  1f); // Refined Antique Amber UNVERIFIED
            Color stampRed   = new Color(0.49f,  0.15f,  0.16f,  1f); // Refined Deep Burgundy MISLEADING AD

            file1Card = CreateParchmentModalShell(parent, "Day0File1Card", 1060f, 670f, rounded);
            VerticalLayoutGroup outerV = file1Card.AddComponent<VerticalLayoutGroup>();
            outerV.padding = new RectOffset(0, 0, 0, 0); outerV.spacing = 0;
            outerV.childControlWidth = true; outerV.childForceExpandWidth = true;
            outerV.childControlHeight = true; outerV.childForceExpandHeight = false;

            // Cohesive Executive Navy Header Bar
            GameObject tabStrip = new GameObject("ManilaTabBar");
            tabStrip.transform.SetParent(file1Card.transform, false);
            tabStrip.AddComponent<RectTransform>();
            tabStrip.AddComponent<LayoutElement>().preferredHeight = 46f;
            tabStrip.AddComponent<Image>().color = execNavy;

            Text tabTxt = MakeText(tabStrip.transform, monoFont, 15, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft, 40f);
            tabTxt.text = "FILE B-01  ·  PRACTICE AUDIT (TRAINING)";
            RectTransform ttRt = tabTxt.GetComponent<RectTransform>();
            ttRt.anchorMin = Vector2.zero; ttRt.anchorMax = new Vector2(0.55f, 1f);
            ttRt.offsetMin = new Vector2(28f, 2f); ttRt.offsetMax = new Vector2(0f, -2f);

            Text noClockTag = MakeText(tabStrip.transform, monoFont, 13, FontStyle.Bold, new Color(0.75f, 0.88f, 0.84f, 1f), TextAnchor.MiddleRight, 40f);
            noClockTag.text = "●  TRAINING MODE  ·  CLOCK OFF  ·  RUMOR METER OFF";
            RectTransform ncRt = noClockTag.GetComponent<RectTransform>();
            ncRt.anchorMin = new Vector2(0.45f, 0f); ncRt.anchorMax = new Vector2(1f, 1f);
            ncRt.offsetMin = new Vector2(0f, 2f); ncRt.offsetMax = new Vector2(-28f, -2f);

            MakeRule(file1Card.transform, GoldTrim, 2.5f);

            GameObject content = new GameObject("File1Content");
            content.transform.SetParent(file1Card.transform, false);
            content.AddComponent<RectTransform>();
            content.AddComponent<LayoutElement>().flexibleHeight = 1f;
            VerticalLayoutGroup v = content.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(28, 28, 18, 20); v.spacing = 14;
            v.childControlWidth = true; v.childForceExpandWidth = true;
            v.childControlHeight = true; v.childForceExpandHeight = false;

            // Crisp Pure-White Official Health Bulletin Sheet (maximum contrast!)
            GameObject docBox = new GameObject("OfficialBulletinSheet");
            docBox.transform.SetParent(content.transform, false);
            docBox.AddComponent<RectTransform>();
            LayoutElement dLe = docBox.AddComponent<LayoutElement>();
            dLe.preferredHeight = 382f; dLe.flexibleHeight = 1f;
            Image dBg = docBox.AddComponent<Image>();
            if (rounded != null) { dBg.sprite = rounded; dBg.type = Image.Type.Sliced; }
            dBg.color = new Color(0.992f, 0.988f, 0.978f, 1f);
            AddBorder(docBox, new Color(0.60f, 0.55f, 0.48f, 0.90f));
            Shadow dSh = docBox.AddComponent<Shadow>();
            dSh.effectColor = new Color(0f, 0f, 0f, 0.16f); dSh.effectDistance = new Vector2(2f, -4f);

            // Top thin agency accent stripe
            GameObject agencyStripe = new GameObject("AgencyStripe");
            agencyStripe.transform.SetParent(docBox.transform, false);
            RectTransform asRt = agencyStripe.AddComponent<RectTransform>();
            asRt.anchorMin = new Vector2(0f, 1f); asRt.anchorMax = new Vector2(1f, 1f);
            asRt.offsetMin = new Vector2(0f, -4f); asRt.offsetMax = Vector2.zero;
            Image asImg = agencyStripe.AddComponent<Image>();
            asImg.color = execNavy;
            asImg.raycastTarget = false;

            GameObject docInner = new GameObject("BulletinInner");
            docInner.transform.SetParent(docBox.transform, false);
            RectTransform diRt = docInner.AddComponent<RectTransform>();
            diRt.anchorMin = Vector2.zero; diRt.anchorMax = Vector2.one;
            diRt.offsetMin = new Vector2(28f, 16f); diRt.offsetMax = new Vector2(-28f, -16f);
            VerticalLayoutGroup dv = docInner.AddComponent<VerticalLayoutGroup>();
            dv.spacing = 8;
            dv.childControlWidth = true; dv.childForceExpandWidth = true;
            dv.childControlHeight = true; dv.childForceExpandHeight = false;

            Text letterhead = MakeText(docInner.transform, monoFont, 13, FontStyle.Bold, execNavy, TextAnchor.MiddleLeft, 20f);
            letterhead.text = "MEDORA DIGITAL HEALTH AUTHORITY  ·  PUBLIC HEALTH BULLETIN #2026-10";

            Text docTitle = MakeText(docInner.transform, headingFont, 24, FontStyle.Bold, new Color(0.08f, 0.09f, 0.11f, 1f), TextAnchor.MiddleLeft, 34f);
            docTitle.text = "MEDORA REGIONAL HEALTH BULLETIN — SLEEP HYGIENE GUIDE";
            MakeRule(docInner.transform, new Color(0.72f, 0.68f, 0.62f, 0.90f), 1.5f);

            // High-Contrast 4-Row Audit Table (large 17px dark-ink values + crisp mint-pill badges!)
            AddBulletinAuditRow(docInner.transform, "AUTHOR", "Dr. Chiara Conti, MD — Medora Public Health Directorate", "✓ VERIFIED", stampGreen, false, rounded);
            AddBulletinAuditRow(docInner.transform, "DATE", "October 2026 (Current Official Edition)", "✓ CURRENT", stampGreen, true, rounded);
            AddBulletinAuditRow(docInner.transform, "FUNDING / ADS", "Public Health Notice — No Sponsors or Affiliate Links", "✓ NO ADS", stampGreen, false, rounded);
            AddBulletinAuditRow(docInner.transform, "DIRECTORY", "Listed on mdha.medora.gov/bulletins", "✓ OFFICIAL", stampGreen, true, rounded);

            // Crisp High-Contrast Summary Callout
            GameObject sumBox = new GameObject("SummaryCallout");
            sumBox.transform.SetParent(docInner.transform, false);
            sumBox.AddComponent<RectTransform>();
            sumBox.AddComponent<LayoutElement>().preferredHeight = 68f;
            Image sumBg = sumBox.AddComponent<Image>();
            sumBg.color = new Color(0.945f, 0.935f, 0.910f, 1f);
            sumBg.raycastTarget = false;

            GameObject qBar = new GameObject("QuoteBar");
            qBar.transform.SetParent(sumBox.transform, false);
            RectTransform qbRt = qBar.AddComponent<RectTransform>();
            qbRt.anchorMin = new Vector2(0f, 0f); qbRt.anchorMax = new Vector2(0f, 1f);
            qbRt.offsetMin = Vector2.zero; qbRt.offsetMax = new Vector2(4f, 0f);
            Image qbImg = qBar.AddComponent<Image>();
            qbImg.color = execNavy;
            qbImg.raycastTarget = false;

            Text sumTxt = MakeText(sumBox.transform, uiFont, 16, FontStyle.Normal, new Color(0.12f, 0.13f, 0.16f, 1f), TextAnchor.MiddleLeft, 60f);
            sumTxt.lineSpacing = 1.22f;
            sumTxt.text = "<b>Summary:</b> Regular sleep schedules and limiting evening screen light improve rest. Wellness apps cannot diagnose sleep disorders; consult a GP for persistent symptoms.";
            RectTransform stRt = sumTxt.GetComponent<RectTransform>();
            stRt.anchorMin = Vector2.zero; stRt.anchorMax = Vector2.one;
            stRt.offsetMin = new Vector2(16f, 6f); stRt.offsetMax = new Vector2(-14f, -6f);

            file1StampBadge = new GameObject("VerifiedRubberStamp");
            file1StampBadge.transform.SetParent(docBox.transform, false);
            file1StampRect = file1StampBadge.AddComponent<RectTransform>();
            file1StampRect.anchorMin = new Vector2(1f, 0f); file1StampRect.anchorMax = new Vector2(1f, 0f);
            file1StampRect.pivot = new Vector2(0.5f, 0.5f);
            file1StampRect.sizeDelta = new Vector2(310f, 64f);
            file1StampRect.anchoredPosition = new Vector2(-180f, 58f);
            file1StampRect.localRotation = Quaternion.Euler(0f, 0f, -7.5f);

            Image stBg = file1StampBadge.AddComponent<Image>();
            stBg.color = new Color(0.11f, 0.48f, 0.28f, 0.14f);
            stBg.raycastTarget = false;
            Outline stOl = file1StampBadge.AddComponent<Outline>();
            stOl.effectColor = new Color(0.10f, 0.48f, 0.27f, 0.94f);
            stOl.effectDistance = new Vector2(3f, -3f);

            Text stampTxt = MakeText(file1StampBadge.transform, monoFont, 22, FontStyle.Bold, new Color(0.08f, 0.44f, 0.24f, 0.96f), TextAnchor.MiddleCenter, 58f);
            stampTxt.text = "✓  VERIFIED  ·  MDHA";
            stampTxt.raycastTarget = false;
            RectTransform sttRt = stampTxt.GetComponent<RectTransform>();
            sttRt.anchorMin = Vector2.zero; sttRt.anchorMax = Vector2.one;
            sttRt.offsetMin = Vector2.zero; sttRt.offsetMax = Vector2.zero;
            file1StampBadge.SetActive(false);

            // 3 Refined Editorial Rubber Stamp Buttons
            GameObject stampRow = new GameObject("StampRow");
            stampRow.transform.SetParent(content.transform, false);
            stampRow.AddComponent<RectTransform>();
            stampRow.AddComponent<LayoutElement>().preferredHeight = 56f;
            HorizontalLayoutGroup sh = stampRow.AddComponent<HorizontalLayoutGroup>();
            sh.spacing = 14; sh.childControlWidth = true; sh.childControlHeight = true;
            sh.childForceExpandWidth = true; sh.childForceExpandHeight = true;

            Button bVer = MakeButton(stampRow.transform, uiFont, rounded, "✓  STAMP: VERIFIED", stampGreen, Color.white, 54f, () => OnFile1StampClicked(AuditVerdict.Verified));
            AddBorder(bVer.gameObject, new Color(0.45f, 0.78f, 0.65f, 0.45f));
            Button bUnv = MakeButton(stampRow.transform, uiFont, rounded, "?  STAMP: UNVERIFIED", stampAmber, Color.white, 54f, () => OnFile1StampClicked(AuditVerdict.Unverified));
            AddBorder(bUnv.gameObject, new Color(0.92f, 0.78f, 0.45f, 0.45f));
            Button bAd  = MakeButton(stampRow.transform, uiFont, rounded, "✕  STAMP: MISLEADING AD", stampRed, Color.white, 54f, () => OnFile1StampClicked(AuditVerdict.MisleadingAd));
            AddBorder(bAd.gameObject, new Color(0.88f, 0.52f, 0.52f, 0.45f));

            // Clean High-Contrast Warm Ivory-Stone Hint Bar (no clashing black slab!)
            GameObject fbBox = new GameObject("FeedbackBox");
            fbBox.transform.SetParent(content.transform, false);
            fbBox.AddComponent<RectTransform>();
            fbBox.AddComponent<LayoutElement>().preferredHeight = 50f;
            Image fbBg = fbBox.AddComponent<Image>();
            if (rounded != null) { fbBg.sprite = rounded; fbBg.type = Image.Type.Sliced; }
            fbBg.color = PaperWhite;
            AddBorder(fbBox, PaperBorder);
            VerticalLayoutGroup fbv = fbBox.AddComponent<VerticalLayoutGroup>();
            fbv.padding = new RectOffset(18, 18, 6, 6);
            fbv.childControlWidth = true; fbv.childControlHeight = true;
            file1FeedbackText = MakeText(fbBox.transform, uiFont, 16, FontStyle.Normal, new Color(0.12f, 0.13f, 0.16f, 1f), TextAnchor.MiddleLeft, 38f);

            file1DoneBtn = MakeButton(content.transform, uiFont, rounded, "FILE STAMPED — FINISH AUDIT  →", execNavy, Color.white, 52f, OnFile1DoneClicked);
            AddBorder(file1DoneBtn.gameObject, new Color(0.76f, 0.60f, 0.28f, 0.60f));
            file1DoneBtn.gameObject.SetActive(false);
        }

        private void AddBulletinAuditRow(Transform parent, string label, string value, string badge, Color badgeCol, bool shaded, Sprite rounded)
        {
            GameObject row = new GameObject("Row_" + label);
            row.transform.SetParent(parent, false);
            row.AddComponent<RectTransform>();
            row.AddComponent<LayoutElement>().preferredHeight = 40f;
            Image bg = row.AddComponent<Image>();
            bg.color = shaded ? new Color(0.955f, 0.948f, 0.930f, 1f) : new Color(0f, 0f, 0f, 0f);
            bg.raycastTarget = false;

            HorizontalLayoutGroup h = row.AddComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(12, 10, 5, 5); h.spacing = 12;
            h.childControlWidth = true; h.childControlHeight = true;
            h.childForceExpandWidth = false; h.childForceExpandHeight = true;

            Text lbl = MakeText(row.transform, monoFont, 13, FontStyle.Bold, new Color(0.18f, 0.22f, 0.28f, 1f), TextAnchor.MiddleLeft, 30f);
            lbl.text = label;
            LayoutElement lLe = lbl.GetComponent<LayoutElement>();
            lLe.minWidth = 132f; lLe.preferredWidth = 132f;

            Text val = MakeText(row.transform, uiFont, 17, FontStyle.Bold, new Color(0.09f, 0.10f, 0.12f, 1f), TextAnchor.MiddleLeft, 30f);
            val.text = value;
            val.GetComponent<LayoutElement>().flexibleWidth = 1f;

            // Crisp soft-mint pill badge on the right
            GameObject pill = new GameObject("BadgePill");
            pill.transform.SetParent(row.transform, false);
            pill.AddComponent<RectTransform>();
            LayoutElement bLe = pill.AddComponent<LayoutElement>();
            bLe.minWidth = 132f; bLe.preferredWidth = 132f;
            Image pImg = pill.AddComponent<Image>();
            if (rounded != null) { pImg.sprite = rounded; pImg.type = Image.Type.Sliced; }
            pImg.color = new Color(0.86f, 0.95f, 0.91f, 1f);
            pImg.raycastTarget = false;

            Text bdg = MakeText(pill.transform, monoFont, 13, FontStyle.Bold, badgeCol, TextAnchor.MiddleCenter, 28f);
            bdg.text = badge;
            RectTransform bRt = bdg.GetComponent<RectTransform>();
            bRt.anchorMin = Vector2.zero; bRt.anchorMax = Vector2.one;
            bRt.offsetMin = Vector2.zero; bRt.offsetMax = Vector2.zero;
        }

        private static GameObject CreateParchmentModalShell(Transform parent, string name, float w, float h, Sprite rounded)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            Image bg = go.AddComponent<Image>();
            if (rounded != null) { bg.sprite = rounded; bg.type = Image.Type.Sliced; }
            bg.color = PaperBase;

            Shadow sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.46f);
            sh.effectDistance = new Vector2(6f, -8f);

            Outline ol = go.AddComponent<Outline>();
            ol.effectColor = PaperBorder;
            ol.effectDistance = new Vector2(2f, -2f);
            return go;
        }

        private static void MakeRule(Transform parent, Color col, float height)
        {
            GameObject go = new GameObject("Rule");
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            LayoutElement le = go.AddComponent<LayoutElement>();
            le.preferredHeight = height; le.minHeight = height;
            Image img = go.AddComponent<Image>();
            img.color = col;
            img.raycastTarget = false;
        }

        private static void AddBorder(GameObject go, Color borderColor)
        {
            Outline ol = go.AddComponent<Outline>();
            ol.effectColor = borderColor;
            ol.effectDistance = new Vector2(1.5f, -1.5f);
        }

        private static Text MakeText(Transform parent, Font font, int size, FontStyle style, Color color, TextAnchor align, float prefH)
        {
            GameObject go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            LayoutElement le = go.AddComponent<LayoutElement>();
            le.preferredHeight = prefH; le.minHeight = Mathf.Min(prefH, 16f);
            Text t = go.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.fontStyle = style;
            t.color = color; t.alignment = align; t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        private static Button MakeButton(Transform parent, Font font, Sprite rounded, string label, Color bgCol, Color txtCol, float height, Action onClick)
        {
            GameObject go = new GameObject("Btn_" + label);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            LayoutElement le = go.AddComponent<LayoutElement>();
            le.preferredHeight = height; le.minHeight = height;
            Image img = go.AddComponent<Image>();
            if (rounded != null) { img.sprite = rounded; img.type = Image.Type.Sliced; }
            img.color = bgCol;
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.94f, 0.92f, 0.89f, 1f);
            cb.pressedColor = new Color(0.84f, 0.81f, 0.77f, 1f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            btn.onClick.AddListener(() => onClick?.Invoke());

            GameObject tGo = new GameObject("Label");
            tGo.transform.SetParent(go.transform, false);
            RectTransform trt = tGo.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(14f, 4f); trt.offsetMax = new Vector2(-14f, -4f);
            Text txt = tGo.AddComponent<Text>();
            txt.font = font; txt.fontSize = 18; txt.fontStyle = FontStyle.Bold;
            txt.color = txtCol; txt.alignment = TextAnchor.MiddleCenter;
            txt.supportRichText = true;
            txt.text = label;
            return btn;
        }
    }
}
