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
        MeetFerrettiDoor,
        DhliSelfCheck,
        OfficeTour,
        ManualReading,
        PowerUpPc,
        SitAtPc,
        PcTraining,
        GoHome,
        Completed
    }

    /// <summary>
    /// Day 0 · Monday · First Day:
    /// 1. Walk into Meeting Room 505 -> Director Ferretti welcome + 3 short profile questions
    /// 2. Walk across to Room 504 -> Look around (7 items, one line each; the monitor never auto-zooms)
    /// 3. Read the Manual on the bookshelf
    /// 4. Sit at the PC -> guided HealthOS tutorial (Day0PcTutorialCoach): Mail, Browser, 3 practice sites, pop-up, Defender update
    /// 5. Log off -> click the office door -> walk-out cinematic -> fade -> Day 0 summary -> Day 1
    /// </summary>
    public class Day0TutorialController : MonoBehaviour
    {
        public static Day0TutorialController Instance { get; private set; }

        public Day0Step CurrentStep { get; private set; } = Day0Step.NotStarted;
        public bool IsActive => CurrentStep != Day0Step.NotStarted && CurrentStep != Day0Step.Completed;
        public bool IsCinematicPlaying { get; private set; }
        public bool IsModalOpen =>
            (meetingBarRoot != null && meetingBarRoot.activeSelf) ||
            IsCinematicPlaying;
        public bool IsPhoneRinging => false;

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
            ("phone",   "Desk Phone",     "People who need help call you here. So do I."),
            ("pc",      "Computer",       "Where you check websites and read your mail."),
            ("cabinet", "Filing Cabinet", "Letters and papers people send us end up here."),
            ("shelf",   "Bookshelf",      "The Manual lives here. Our rules, if you ever get stuck."),
            ("printer", "Printer",        "Documents sometimes come in here."),
            ("board",   "Evidence Board", "Pin the important clues here."),
            ("mug",     "Coffee Mug",     "One sip slows the clock down for a while during a shift."),
            ("window",  "Window",         "Look outside for a minute. Your eyes rest and the clock feels slower."),
            ("water",   "Water Cooler",   "A glass of water means fewer pop-ups and a calmer head."),
            ("brief",   "Daily Brief",    "Your daily brief. Every morning, your goals for the day are on this clipboard. Check it first.")
        };

        // Meeting Room 505: 3 short profile questions (feed PersonalizationManager)
        private static readonly string[] DhliDomainBadges =
        {
            "QUESTION 1 OF 3",
            "QUESTION 2 OF 3",
            "QUESTION 3 OF 3"
        };

        private static readonly string[] DhliFerrettiPrompts =
        {
            "\"A post says a new supplement cures tiredness overnight. Thousands of people shared it. What do you do?\"",
            "\"A free sleep app asks for your contacts, location and microphone. What do you do?\"",
            "\"You need health info from an official site you've never used. How does that usually go?\""
        };

        private static readonly string[,] DhliChoiceTitles =
        {
            { "Believe it", "Stay doubtful", "Check the source" },
            { "Allow all", "Allow some", "Only what's needed" },
            { "Hard", "Okay", "Easy" }
        };

        private static readonly string[,] DhliChoiceDescs =
        {
            {
                "So many people can't be wrong.",
                "I'm careful, but I don't always check.",
                "Who wrote it? Is there real proof?"
            },
            {
                "I just want to use the app.",
                "I block the obvious ones.",
                "Why would a sleep app need my contacts?"
            },
            {
                "I usually get lost.",
                "I get there after some clicking.",
                "I find the right page quickly."
            }
        };

        private int meetingStage;// 0=Welcome, 1=Q1, 2=Q2, 3=Q3, 4=Approved
        private readonly int[] dhliAnswers = { 2, 2, 2 };

        // Typography
        private Font uiFont;
        private Font headingFont;
        private Font monoFont;

        // UI Elements
        private Canvas tutorialCanvas;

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

        // Day 0 PC step
        private Day0PcTutorialCoach pcCoach;
        private Day0Summary lastSummary;
        private Coroutine sitDownRoutine;

        // FloatingTour Checklist (Yellow Legal Pad) & Warm Parchment Tooltip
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
            OfficeRaycaster.OnHoverObjectChanged += HandleTourHover;
        }

        private void OnDisable()
        {
            InteractableObject.OnAnyObjectClicked -= HandleAny3DObjectClicked;
            OfficeRaycaster.OnHoverObjectChanged -= HandleTourHover;
        }

        /// <summary>During the Look Around step the HUD hover pill is replaced by the single tour info bar.</summary>
        public bool IsTourInfoBarActive => CurrentStep == Day0Step.OfficeTour;

        private string hoveredStationKey;

        private void HandleTourHover(InteractableObject io)
        {
            if (CurrentStep != Day0Step.OfficeTour)
            {
                hoveredStationKey = null;
                return;
            }
            string key = io != null ? MapInteractableToTourStation(io.interactableId) : null;
            hoveredStationKey = key;
            if (!string.IsNullOrEmpty(key))
            {
                ShowTourInfo(key, false);
            }
            else if (io != null)
            {
                ShowTourInfoRaw(InteractableLabels.Get(io), "Not on your list today.");
            }
        }

        private void ShowTourInfo(string stationKey, bool justClicked)
        {
            for (int i = 0; i < TourStations.Length; i++)
            {
                if (TourStations[i].key != stationKey) continue;
                bool done = visitedStations.Contains(stationKey);
                string tick = done ? "   <color=#1F5E48><b>✓</b></color>" : "";
                ShowTourInfoRaw(TourStations[i].label, TourStations[i].tooltip + tick);
                tourTooltipTimer = justClicked ? 4.0f : 2.5f;
                return;
            }
        }

        private void ShowTourInfoRaw(string label, string text)
        {
            if (tourTooltipBanner == null || tourTooltipText == null) return;
            tourTooltipBanner.SetActive(true);
            tourTooltipText.text = $"<b><color=#7D2629>{label.ToUpperInvariant()}</color></b>   —   {text}";
            tourTooltipTimer = 2.5f;
        }

        // ================= TOUR PROXIES: cabinet & bookshelf are clicked as one piece =================

        private readonly List<GameObject> tourProxies = new List<GameObject>();
        private readonly List<Collider> tourDisabledColliders = new List<Collider>();

        private void CreateTourProxies()
        {
            RemoveTourProxies();
            CreateTourProxy("ArchiveFilingCabinet", "tour_cabinet", "Filing Cabinet");
            CreateTourProxy("OfficeBookcase", "tour_bookshelf", "Bookshelf");
        }

        private void CreateTourProxy(string rootName, string id, string label)
        {
            GameObject root = GameObject.Find(rootName);
            if (root == null) return;

            // Disable every child interactable collider (drawers, books, drawer items) for the tour
            foreach (InteractableObject child in root.GetComponentsInChildren<InteractableObject>(true))
            {
                foreach (Collider c in child.GetComponents<Collider>())
                {
                    if (c.enabled) { c.enabled = false; tourDisabledColliders.Add(c); }
                }
            }

            // Local bounds of all renderers
            Renderer[] rs = root.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            bool has = false;
            Vector3 min = Vector3.zero, max = Vector3.zero;
            foreach (Renderer r in rs)
            {
                if (r is ParticleSystemRenderer || r.GetComponentInParent<Canvas>() != null) continue;
                Bounds b = r.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                    Vector3 l = root.transform.InverseTransformPoint(corner);
                    if (!has) { min = max = l; has = true; }
                    else { min = Vector3.Min(min, l); max = Vector3.Max(max, l); }
                }
            }
            if (!has) return;

            GameObject proxy = new GameObject("TourProxy_" + id);
            proxy.transform.SetParent(root.transform, false);
            BoxCollider box = proxy.AddComponent<BoxCollider>();
            box.center = (min + max) * 0.5f;
            box.size = max - min;
            InteractableObject io = proxy.AddComponent<InteractableObject>();
            io.interactableId = id;
            io.displayLabel = label;
            io.focusViewpointId = "";
            io.requiredViewpointId = "";
            tourProxies.Add(proxy);

            // Highlight the whole piece of furniture: cache the root's renderers on the proxy
            io.SetHighlightTargets(root.GetComponentsInChildren<Renderer>(true));
        }

        private void RemoveTourProxies()
        {
            foreach (GameObject p in tourProxies)
            {
                if (p == null) continue;
                InteractableObject io = p.GetComponent<InteractableObject>();
                if (io != null) io.SetHighlighted(false);
                Destroy(p);
            }
            tourProxies.Clear();
            foreach (Collider c in tourDisabledColliders)
            {
                if (c != null) c.enabled = true;
            }
            tourDisabledColliders.Clear();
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

            if (tourTooltipBanner != null && tourTooltipBanner.activeSelf &&
                !(CurrentStep == Day0Step.OfficeTour && !string.IsNullOrEmpty(hoveredStationKey)))
            {
                tourTooltipTimer -= Time.unscaledDeltaTime;
                if (tourTooltipTimer <= 0f)
                {
                    tourTooltipBanner.SetActive(false);
                }
            }

            PulseMonitorHint();
        }

        /// <summary>Starts the complete Day 0 Monday tutorial flow right after the Main Menu.</summary>
        public void BeginDay0()
        {
            if (CurrentStep != Day0Step.NotStarted) return;

            DailyBriefClipboard.Instance?.Clear();
            CampaignStateManager.Instance?.SetActiveDay(0);
            CampaignStateManager.Instance?.SetDayObjectives(0,
                ("d0_selfcheck", "Meet Director Ferretti"),
                ("d0_tour",      "Look around your office"),
                ("d0_manual",    "Read the Manual"),
                ("d0_pc",        "Learn your computer and solve 3 practice cases"));

            // Ensure ALL office, corridor & Meeting Room 505 lights are ON and warm from frame 1!
            OfficeAtmosphereController.Instance?.SetOfficeCeilingLights(true, silent: true);
            OfficePropInteractions.Instance?.SetDeskLampOn(true, playSound: false);
            DirectorFerretti3D.Instance?.EnsureBuilt();

            Day1IntroController.Instance?.ForceCompleteForReplayOrDay2();
            // First day: the computer is unplugged from the moment you arrive (black, no-power screen).
            // The player plugs it in later at the PC tower step. (Must come after ForceComplete, which turns the PC on.)
            Case01ShiftManager.Instance?.SetInitialPoweredOffState();
            WorldSpaceMonitorOS.Instance?.SetPowerBootVisual(MonitorPowerVisual.PoweredOff, 0f, "", "", 1f);
            Case01HardwarePanel.Instance?.RefreshAll();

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
                    "Monday · First Day",
                    "DAY 0: YOUR FIRST DAY",
                    StartWalkIntoMeetingRoom);
            }
            else
            {
                StartWalkIntoMeetingRoom();
            }
        }

        /// <summary>Used by Day 2's "Play Sofia in Office" or Case 01 Replay to bypass Day 0 cleanly.</summary>
        public void ForceSkipDay0()
        {
            if (walkCinematicRoutine != null)
            {
                StopCoroutine(walkCinematicRoutine);
                walkCinematicRoutine = null;
            }
            if (sitDownRoutine != null)
            {
                StopCoroutine(sitDownRoutine);
                sitDownRoutine = null;
            }
            IsCinematicPlaying = false;
            CurrentStep = Day0Step.Completed;
            BlocksPcExit = false;
            RemoveTourProxies();
            if (pcCoach != null) pcCoach.StopImmediately();
            Case01ShiftManager.Instance?.EndTrainingShift();
            if (PersonalizationManager.Instance != null) PersonalizationManager.Instance.IsScoringSuppressed = false;
            UnlockCameraIfFree();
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
                // Format: "Title||Hint" (CaseZeroHUD shows the hint as a smaller second line)
                case Day0Step.MeetFerrettiDoor:
                    return "Meet Director Ferretti||She's waiting in Meeting Room 505";
                case Day0Step.DhliSelfCheck:
                    return "Answer the Director's questions||There are no wrong answers";
                case Day0Step.OfficeTour:
                    return $"Look around your office ({visitedStations.Count}/{TourStations.Length})||Click each item on your list";
                case Day0Step.ManualReading:
                    return "Read the Investigation Manual||It's on the bookshelf (key 4)";
                case Day0Step.PowerUpPc:
                    return Case01HardwarePanel.Instance != null && Case01HardwarePanel.Instance.IsOpen
                        ? "Turn on your computer||Plug in the blinking power cable"
                        : "Turn on your computer||Check the back of the PC tower";
                case Day0Step.SitAtPc:
                    return "Sit down at your computer||Click the monitor";
                case Day0Step.PcTraining:
                    return "Finish the computer training||Follow Director Ferretti";
                case Day0Step.GoHome:
                    return "Head home||Click the office door";
                default:
                    return null;
            }
        }

        /// <summary>False while Day 0 is in the corridor / meeting room (turn arrows stay hidden then).</summary>
        public bool IsSeatedInOffice => !IsActive ||
            (CurrentStep != Day0Step.MeetFerrettiDoor && CurrentStep != Day0Step.DhliSelfCheck && CurrentStep != Day0Step.NotStarted);

        /// <summary>True while the PC tutorial runs: Esc / power button must not close the workstation.</summary>
        public bool BlocksPcExit { get; private set; }

        private void UnlockCameraIfFree()
        {
            if (CameraViewpointController.Instance == null) return;
            if (IsCinematicPlaying) return;
            if (meetingBarRoot != null && meetingBarRoot.activeSelf) return;
            if (DayBriefingAndTvOverlay.Instance != null && DayBriefingAndTvOverlay.Instance.IsOpen) return;
            if (CaseZeroHUD.Instance != null && CaseZeroHUD.Instance.HasAnyModalOpen) return;
            if (Case01DesktopOS.Instance != null && Case01DesktopOS.Instance.IsOpen) return;
            CameraViewpointController.Instance.IsCameraLockedByModal = false;
        }

        /// <summary>Day 0: clicking the monitor must never auto-zoom the camera (the PC step runs its own sit-down cinematic).</summary>
        public bool ShouldSuppressFocus(string interactableId)
        {
            return IsActive && interactableId == "desk_computer";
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
                MissionManager.Instance?.NotifyStatus("That's not on your list. Check the yellow note for what's left.");
                return true;
            }

            if (CurrentStep == Day0Step.ManualReading)
            {
                if (interactableId == "bookshelf_manual")
                {
                    SoundManager.Instance?.Play("paper_rustle", 0.8f);
                    OpenRealBook("manual", 0, OnDay0ManualClosed, "Close Manual");
                    return true;
                }
                if (TryOpenReferenceBook(interactableId))
                {
                    return true;
                }
                MissionManager.Instance?.NotifyStatus("Open the Manual on the bookshelf (key 4).");
                return true;
            }

            if (CurrentStep == Day0Step.PowerUpPc)
            {
                if (interactableId == "desk_pc_tower")
                {
                    Case01HardwarePanel.Instance?.OpenPanel();
                    CaseZeroHUD.Instance?.RefreshObjectiveDisplay();
                    MissionManager.Instance?.NotifyStatus("There it is: the power cable is unplugged. Click it to plug it in.");
                    return true;
                }
                if (interactableId == "pc_rear_psu")
                {
                    Case01HardwarePanel.Instance?.HandleRearInteractable(interactableId);
                    return true;
                }
                if (interactableId.StartsWith("pc_rear_"))
                {
                    MissionManager.Instance?.NotifyStatus("Leave that one. Plug in the power cable (it's blinking).");
                    return true;
                }
                if (interactableId == "desk_computer")
                {
                    MissionManager.Instance?.NotifyStatus("The screen is dead. Check the back of the PC tower.");
                    return true;
                }
                if (interactableId == "bookshelf_manual")
                {
                    SoundManager.Instance?.Play("paper_rustle", 0.7f);
                    OpenRealBook("manual", 0, null, "Close Book");
                    return true;
                }
                MissionManager.Instance?.NotifyStatus("Your computer is off. Click the PC tower next to the monitor.");
                return true;
            }

            if (CurrentStep == Day0Step.SitAtPc)
            {
                if (interactableId == "desk_computer")
                {
                    StartPcTraining();
                    return true;
                }
                if (interactableId == "bookshelf_manual")
                {
                    SoundManager.Instance?.Play("paper_rustle", 0.7f);
                    OpenRealBook("manual", 0, null, "Close Book");
                    return true;
                }
                if (TryOpenReferenceBook(interactableId)) return true;
                MissionManager.Instance?.NotifyStatus("Sit down at your computer. Click the monitor.");
                return true;
            }

            if (CurrentStep == Day0Step.PcTraining)
            {
                if (interactableId == "desk_computer" && Case01DesktopOS.Instance != null && !Case01DesktopOS.Instance.IsOpen && !IsCinematicPlaying)
                {
                    Case01DesktopOS.Instance.OpenFromMonitorClick();
                }
                return true;
            }

            if (CurrentStep == Day0Step.GoHome)
            {
                if (interactableId == "office_door")
                {
                    OfficeWorldEnricher.Instance?.SetDoorBeaconActive(false);
                    PlayGoHomeSequence();
                    return true;
                }
                if (interactableId == "bookshelf_manual")
                {
                    SoundManager.Instance?.Play("paper_rustle", 0.7f);
                    OpenRealBook("manual", 0, null, "Close Book");
                    return true;
                }
                if (TryOpenReferenceBook(interactableId)) return true;
                MissionManager.Instance?.NotifyStatus("Time to go home. Click the office door.");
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
            if (tourTooltipBanner != null) tourTooltipBanner.SetActive(false);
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
            // Day 0 clicks are routed once through MissionManager -> TryHandleInteractable.
        }

        private static string MapInteractableToTourStation(string id)
        {
            switch (id)
            {
                case "desk_phone": return "phone";
                case "desk_computer":
                case "desk_pc_tower": return "pc";
                case "tour_cabinet": return "cabinet";
                case "tour_bookshelf": return "shelf";
                case "office_window": return "window";
                case "office_water_cooler": return "water";
                case "desk_mail_log": return "brief";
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
                meetingBadgeText.text = "MEETING ROOM 505  ·  WELCOME";
                if (meetingSpeechRowLe != null) meetingSpeechRowLe.preferredHeight = 138f;
                if (meetingFooterInfoText != null)
                {
                    meetingFooterInfoText.gameObject.SetActive(true);
                    meetingFooterInfoText.text = "<b><color=#24161A>DAY 0</color></b>   <color=#5E494B>3 quick questions</color>";
                }
                if (meetingStatsStripObj != null) meetingStatsStripObj.SetActive(false);
                meetingChoicesRow.SetActive(false);
                if (meetingContinueBtn != null && meetingContinueBtn.transform.parent != null) meetingContinueBtn.transform.parent.gameObject.SetActive(true);
                meetingContinueBtn.gameObject.SetActive(true);
                meetingContinueBtnLabel.text = "SURE, GO AHEAD  →";
                meetingContinueAction = () =>
                {
                    SoundManager.Instance?.Play("ui_click", 0.55f);
                    meetingStage = 1;
                    RefreshMeetingStage();
                };

                dir?.TriggerApprovalNod();
                StartTypewriter(
                    meetingSpeechText,
                    "\"Good morning, and welcome to the team. I'm <b>Elena Ferretti</b>, I run this office.\n\n" +
                    "You've probably heard about <b>VitaPulse</b>, the app everyone's talking about. Starting tomorrow, you'll help us separate the facts from the rumors. " +
                    "But first, three quick questions so I know where you're starting from.\"",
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
                meetingBadgeText.text = $"{dots}   {DhliDomainBadges[qIdx]}";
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

                meetingBadgeText.text = $"PROFILE SET  ·  {(pm != null ? pm.GetTierDescription() : mode).ToUpperInvariant()}";
                if (meetingSpeechRowLe != null) meetingSpeechRowLe.preferredHeight = 160f;
                if (meetingFooterInfoText != null) meetingFooterInfoText.gameObject.SetActive(false);
                if (meetingStatsStripObj != null)
                {
                    meetingStatsStripObj.SetActive(true);
                    string[] labels = { "RELIABILITY", "PRIVACY", "NAVIGATION" };
                    string[] meaning = { "good sources vs bad", "protecting your data", "finding the right info" };
                    int[] vals = { rel, priv, nav };
                    for (int s = 0; s < 3; s++)
                    {
                        if (meetingStatTexts[s] != null) meetingStatTexts[s].text = $"{labels[s]}  <b><color=#1C1418>{vals[s]}</color></b>   <size=10><color=#7A6A5A>{meaning[s]}</color></size>";
                        if (meetingStatFills[s] != null) meetingStatFills[s].rectTransform.anchorMax = new Vector2(Mathf.Clamp01(vals[s] / 100f), 1f);
                    }
                }
                meetingChoicesRow.SetActive(false);
                if (meetingContinueBtn != null && meetingContinueBtn.transform.parent != null) meetingContinueBtn.transform.parent.gameObject.SetActive(true);
                meetingContinueBtn.gameObject.SetActive(true);
                meetingContinueBtnLabel.text = "GO TO ROOM 504  →";
                meetingContinueAction = () =>
                {
                    SoundManager.Instance?.Play("ui_click", 0.6f);
                    CloseMeetingBar();
                    if (walkCinematicRoutine != null) StopCoroutine(walkCinematicRoutine);
                    walkCinematicRoutine = StartCoroutine(WalkFromMeetingRoomToOfficeRoutine());
                };

                StartTypewriter(
                    meetingSpeechText,
                    "\"Thanks, that helps. These three scores are your <b>DHLI profile</b>: how well you judge sources, protect data, and find the right information. " +
                    "They change as you work, and you can check them anytime with the <b>★ DHLI</b> button, top right.\n\n" +
                    "Your office is right across the hall, <b>Room 504</b>.\"",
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
            CreateTourProxies();
            if (tourChecklistHud != null) tourChecklistHud.SetActive(true);
            RefreshTourChecklistUi();
            CaseZeroHUD.Instance?.RefreshObjectiveDisplay();
            MissionManager.Instance?.NotifyStatus("Look around: click each item on your list once. Use the arrow keys to turn.");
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

            ShowTourInfo(stationKey, true);

            RefreshTourChecklistUi();
            CaseZeroHUD.Instance?.RefreshObjectiveDisplay();

            if (visitedStations.Count >= TourStations.Length)
            {
                RemoveTourProxies();
                hoveredStationKey = null;
                tourTooltipTimer = Mathf.Min(tourTooltipTimer, 2.5f);
                CampaignStateManager.Instance?.CompleteObjective("d0_tour");
                if (tourChecklistHud != null) tourChecklistHud.SetActive(false);
                CurrentStep = Day0Step.ManualReading;
                SoundManager.Instance?.Play("evidence_unlock", 0.7f);
                CaseZeroHUD.Instance?.RefreshObjectiveDisplay();
                MissionManager.Instance?.NotifyStatus("Nice. Now open the Manual on the bookshelf (key 4).");
            }
        }

        private void RefreshTourChecklistUi()
        {
            if (tourChecklistText == null) return;
            var sb = new StringBuilder();
            sb.AppendLine($"<b><color=#7D2629>LOOK AROUND  ({visitedStations.Count}/{TourStations.Length})</color></b>");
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
            CurrentStep = Day0Step.PowerUpPc;
            // The PC starts unplugged on the first day: the player checks the back of the tower and plugs it in.
            Case01ShiftManager.Instance?.SetInitialPoweredOffState();
            WorldSpaceMonitorOS.Instance?.SetPowerBootVisual(MonitorPowerVisual.PoweredOff, 0f, "", "", 1f);
            Case01HardwarePanel.Instance?.RefreshAll();
            CaseZeroHUD.Instance?.RefreshObjectiveDisplay();
            SoundManager.Instance?.Play("evidence_unlock", 0.6f);
            MissionManager.Instance?.NotifyStatus("Looks like your computer is off. Check the back of the PC tower.");
            if (CameraViewpointController.Instance != null && CameraViewpointController.Instance.CurrentViewpointId != "Desk")
            {
                CameraViewpointController.Instance.MoveToViewpoint("Desk");
            }
        }

        /// <summary>Called by Case01HardwarePanel after the power cable is plugged in during Day 0.</summary>
        public void OnPcPoweredOn()
        {
            if (CurrentStep != Day0Step.PowerUpPc) return;
            if (towerPulseOn && cachedTower != null) { cachedTower.SetHighlighted(false); towerPulseOn = false; }
            MissionManager.Instance?.NotifyStatus("Power's on. Give it a few seconds to start up.");
            System.Action done = () =>
            {
                Case01ShiftManager.Instance?.ForcePcOnline();
                CurrentStep = Day0Step.SitAtPc;
                CaseZeroHUD.Instance?.RefreshObjectiveDisplay();
                SoundManager.Instance?.Play("evidence_unlock", 0.6f);
                MissionManager.Instance?.NotifyStatus("Now sit down at your computer. Click the monitor.");
            };
            if (Day1IntroController.Instance != null) Day1IntroController.Instance.PlayBootVisualsOnly(done);
            else done();
        }

        // =========================================================================
        // DAY 0 PC TRAINING (guided by Day0PcTutorialCoach)
        // =========================================================================

        private InteractableObject cachedMonitor;
        private float monitorPulseTimer;
        private bool monitorPulseOn;

        private InteractableObject cachedTower;
        private float towerPulseTimer;
        private bool towerPulseOn;

        private void PulseTowerHint()
        {
            bool want = CurrentStep == Day0Step.PowerUpPc && (Case01HardwarePanel.Instance == null || !Case01HardwarePanel.Instance.IsOpen);
            if (!want)
            {
                if (towerPulseOn && cachedTower != null) { cachedTower.SetHighlighted(false); towerPulseOn = false; }
                return;
            }
            if (cachedTower == null)
            {
                foreach (InteractableObject io in FindObjectsByType<InteractableObject>(FindObjectsSortMode.None))
                {
                    if (io.interactableId == "desk_pc_tower") { cachedTower = io; break; }
                }
                if (cachedTower == null) return;
            }
            towerPulseTimer -= Time.unscaledDeltaTime;
            if (towerPulseTimer <= 0f)
            {
                towerPulseTimer = 0.55f;
                towerPulseOn = !towerPulseOn;
                cachedTower.SetHighlighted(towerPulseOn);
            }
        }

        private void PulseMonitorHint()
        {
            PulseTowerHint();
            if (CurrentStep != Day0Step.SitAtPc)
            {
                if (monitorPulseOn && cachedMonitor != null) { cachedMonitor.SetHighlighted(false); monitorPulseOn = false; }
                return;
            }
            if (cachedMonitor == null)
            {
                foreach (InteractableObject io in FindObjectsByType<InteractableObject>(FindObjectsSortMode.None))
                {
                    if (io.interactableId == "desk_computer") { cachedMonitor = io; break; }
                }
                if (cachedMonitor == null) return;
            }
            monitorPulseTimer -= Time.unscaledDeltaTime;
            if (monitorPulseTimer <= 0f)
            {
                monitorPulseTimer = 0.55f;
                monitorPulseOn = !monitorPulseOn;
                cachedMonitor.SetHighlighted(monitorPulseOn);
            }
        }

        private void StartPcTraining()
        {
            if (CurrentStep != Day0Step.SitAtPc || sitDownRoutine != null) return;
            if (cachedMonitor != null) { cachedMonitor.SetHighlighted(false); monitorPulseOn = false; }
            CurrentStep = Day0Step.PcTraining;
            BlocksPcExit = true;
            CaseZeroHUD.Instance?.RefreshObjectiveDisplay();
            if (PersonalizationManager.Instance != null) PersonalizationManager.Instance.IsScoringSuppressed = true;
            Case01ShiftManager.Instance?.ForcePcOnline();
            Case01ShiftManager.Instance?.BeginTrainingShift();
            Case01DesktopOS.Instance?.MinimizeToDesktop(false);
            sitDownRoutine = StartCoroutine(SitDownAndOpenPcRoutine());
        }

        private IEnumerator SitDownAndOpenPcRoutine()
        {
            var camCtrl = CameraViewpointController.Instance;
            if (camCtrl != null && camCtrl.CurrentViewpointId != "Desk")
            {
                camCtrl.MoveToViewpoint("Desk");
                yield return new WaitForSecondsRealtime(0.7f);
            }
            SoundManager.Instance?.Play("drawer_slide", 0.25f);
            yield return new WaitForSecondsRealtime(0.25f);

            var os = Case01DesktopOS.Instance;
            if (os != null)
            {
                os.OpenFromMonitorClick();
                float t = 0f;
                while ((!os.IsOpen || os.IsTransitioning) && t < 4f)
                {
                    t += Time.unscaledDeltaTime;
                    yield return null;
                }
            }

            if (pcCoach == null) pcCoach = GetComponent<Day0PcTutorialCoach>();
            if (pcCoach == null) pcCoach = gameObject.AddComponent<Day0PcTutorialCoach>();
            pcCoach.Begin(OnPcTrainingFinished);
            sitDownRoutine = null;
        }

        private void OnPcTrainingFinished()
        {
            lastSummary = pcCoach != null ? pcCoach.Summary : new Day0Summary();
            if (Case01ShiftManager.Instance != null) lastSummary.fakeSitesReported = Case01ShiftManager.Instance.BonusFakeSitesReported;
            CampaignStateManager.Instance?.CompleteObjective("d0_pc");
            BlocksPcExit = false;
            sitDownRoutine = StartCoroutine(LogOffRoutine());
        }

        private IEnumerator LogOffRoutine()
        {
            var os = Case01DesktopOS.Instance;
            if (os != null && os.IsOpen)
            {
                os.CloseToOffice(returnToDesk: true);
                float t = 0f;
                while ((os.IsOpen || os.IsTransitioning) && t < 4f)
                {
                    t += Time.unscaledDeltaTime;
                    yield return null;
                }
            }

            Case01ShiftManager.Instance?.EndTrainingShift();
            if (PersonalizationManager.Instance != null) PersonalizationManager.Instance.IsScoringSuppressed = false;

            CurrentStep = Day0Step.GoHome;
            OfficeWorldEnricher.Instance?.SetDoorBeaconActive(true);
            CaseZeroHUD.Instance?.RefreshObjectiveDisplay();
            SoundManager.Instance?.Play("evidence_unlock", 0.65f);
            MissionManager.Instance?.NotifyStatus("Good work today. Head home: click the office door.");
            sitDownRoutine = null;
        }

        private void PlayGoHomeSequence()
        {
            if (DayTransitionController.Instance != null)
            {
                DayTransitionController.Instance.PlayEndOfDay0Sequence(lastSummary ?? new Day0Summary(), FinishDay0AndStartDay1);
            }
            else
            {
                FinishDay0AndStartDay1();
            }
        }

        private void FinishDay0AndStartDay1()
        {
            Day0PcTutorialCoach.MarkDay0CompletedForever();
            CurrentStep = Day0Step.Completed;
            if (tourChecklistHud != null) tourChecklistHud.SetActive(false);
            if (tourTooltipBanner != null) tourTooltipBanner.SetActive(false);
            CampaignStateManager.Instance?.MarkDay0Completed();
            MissionManager.Instance?.BeginDay1FromDay0();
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
            tcRt.sizeDelta = new Vector2(318f, 324f);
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
            ttRt.anchoredPosition = new Vector2(0f, 62f);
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

            // Neutral A / B / C labels in one colour: the cards must not tell the player which answer is the
            // "good" one (a GUIDED / INDEPENDENT label pushes people towards the confident answer).
            string[] tierTags = { "A", "B", "C" };
            Color neutralTag = new Color(0.502f, 0.169f, 0.231f, 1f); // Warm Merlot Wine
            Color[] tierCols = { neutralTag, neutralTag, neutralTag };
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
                tag.text = "●"; // no A / B / C letters, just the colour dot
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
