using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using HealthFiles.Day2;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles.Day4
{
    /// <summary>
    /// Day 4 - Friday - "The Case Zero report" (the final day). Follows the screenplay, scenes 4.1 to 4.7,
    /// and the Gameplay Spec "Day 4 flow - 6 steps, 3 endings":
    ///
    ///   Briefing   4.1  Day card + Ferretti's briefing in the meeting room. Clock 09:00 -> 12:00 (1 hour = 90 s).
    ///   Calls      4.2  The phone rings three times: Luca, Daniel, Marta (LLM callback_good / callback_bad).
    ///                   If Marta was scolded on Day 3 (reply C) she does not call: her empty line is the consequence.
    ///   Board      4.3  Red string between evidence cards: connections A (privacy), B (sponsorship),
    ///                   C (clinical claim), D (who profits). When D clicks into place: "Clickora".
    ///   Report     4.4  8 statements sorted into Verified fact / Unsupported claim / Still open.
    ///   VitoPitch  4.5  Vito's last pitch: 3 claims, each answered with an evidence card (OBJECTION!).
    ///   Publish    4.6  PUBLISH before noon. Board + sort + Vito + Rumor Meter pick ending A, B or C.
    ///   Epilogue   4.7  Alex and Sofia call (LLM epilogue_good / epilogue_bad), Ferretti closes the file,
    ///                   the hallway TV shows the weather. MissionState.CaseClosed.
    ///
    /// Rules from the screenplay: the clock pauses during calls and cutscenes, Guided players get a 20% slower clock,
    /// desk coffee = Focus (0.4x for 20 s, 45 s cooldown), the cafe takeaway cup is one extra Focus. Running past noon
    /// never ends the game: overtime, Rumor Meter +10 and the day grade drops one letter.
    ///
    /// Integration (same pattern as Day 2's SofiaCaseController):
    ///   - Creates itself in any scene with a MissionManager, starts at MissionState.FinalBoard_Ready.
    ///     Day 3 (Daniel) ends with: MissionManager.Instance.SetState(MissionState.FinalBoard_Ready);
    ///   - First line of MissionManager.HandleInteractableClicked forwards desk_phone, evidence_board and
    ///     desk_computer to TryHandleInteractable while Day 4 runs.
    ///   - RingingPhoneEffect rings the 3D phone while IsPhoneRinging is true.
    ///   - Editor: menu HealthFiles > Day 4 (Final Day) to jump straight into the final day.
    /// </summary>
    public class FinalDayController : MonoBehaviour
    {
        public enum Step
        {
            NotStarted,
            Briefing,
            Calls,
            Board,
            Report,
            VitoPitch,
            Publish,
            Ending,
            Epilogue,
            Leaving,   // evening: Ferretti said goodbye, the player walks out through the office door
            Complete
        }

        public static FinalDayController Instance { get; private set; }

        public Step CurrentStep { get; private set; } = Step.NotStarted;
        public bool IsPhoneRinging => pendingCall != null;
        public bool IsRunning => CurrentStep != Step.NotStarted && CurrentStep != Step.Complete;
        public char Ending { get; private set; } = '-';

        public event Action<Step> OnStepChanged;
        public event Action<char> OnReportPublished;
        public event Action OnCaseZeroClosed;

        [Tooltip("Start automatically when MissionManager reaches FinalBoard_Ready.")]
        [SerializeField] private bool autoStartOnFinalBoardReady = true;

        [Tooltip("Show the Day 4 button bar (only in scenes without the 3D office).")]
        [SerializeField] private bool showActionBar = true;

        [Tooltip("Real seconds per in-game hour. Screenplay: 1 hour = 90 s, so 09:00-12:00 takes about 4.5 minutes.")]
        [SerializeField] private float secondsPerHour = 90f;

        /// <summary>Test override: total real seconds from 09:00 to 12:00 (0 = use secondsPerHour).</summary>
        public float OverrideShiftSeconds;

        public const int StartMinutes = 9 * 60;
        public const int DeadlineMinutes = 12 * 60;
        public const float FocusDuration = 20f;
        public const float FocusCooldown = 45f;
        public const float FocusMultiplier = 0.4f;
        public const float GuidedClockFactor = 1.2f; // Guided players: clock 20% slower

#if UNITY_EDITOR
        public const string AutoStartSessionKey = "Day4_AutoStartFinalDayInOffice";
#endif

        // ---- UI
        private Canvas canvas;
        private SofiaCallPanel call;
        private FinalBoardPanel board;
        private ReportSortPanel report;
        private GameObject actionBar;
        private Text actionObjective;
        private GameObject strip;
        private Text stripText;
        private Button takeawayButton;
        private Text takeawayLabel;
        private Text toastText;
        private float toastHideTime;
        private GameObject splash;
        private Text splashText;
        private GameObject publishPanel;
        private Text publishProvedText;
        private Text publishUnsupportedText;
        private Text publishOpenText;
        private GameObject publishClickoraBox;
        private Text publishClockText;
        private Text publishClockSubText;
        private Text publishBoardVal;
        private Text publishReportVal;
        private Text publishVitoVal;
        private Text publishRumorVal;
        private Text publishButtonLabel;

        private GameObject endingPanel;
        private Image endingTagBg;
        private Text endingTag;
        private Image endingAccentStripe;
        private Text endingHeadline;
        private Text endingBody;
        private Text endingRumorText;
        private RectTransform endingRumorBarFill;
        private Image endingRumorBarImg;
        private Text endingTrendText;
        private Text endingTotalText;
        private Text endingGradeText;
        private Text endingBoardVal;
        private RectTransform endingBoardFill;
        private Text endingReportVal;
        private RectTransform endingReportFill;
        private Text endingVitoVal;
        private RectTransform endingVitoFill;
        private Text endingPublishedText;
        private RectTransform tickerRect;
        private Text tickerText;

        private GameObject closedPanel;
        private Text closedEndBadgeText;
        private Text closedGradeBigText;
        private Text closedRankText;
        private Text closedScoreText;
        private Text closedSummarySubText;
        private Text closedModeText;
        private Text dhliRelVal;
        private RectTransform dhliRelFill;
        private Text dhliPrivVal;
        private RectTransform dhliPrivFill;
        private Text dhliNavVal;
        private RectTransform dhliNavFill;
        private Text closedTipText;
        private readonly List<CitizenCardRefs> closedCitizenCards = new List<CitizenCardRefs>();

        private sealed class CitizenCardRefs
        {
            public Image TopStripe;
            public RawImage Portrait;
            public Image BadgeBg;
            public Text BadgeText;
            public Text NameText;
            public Text BodyText;
        }

        private Text hudObjectiveText;
        private string lastHudObjective;

        // ---- state
        private bool subscribed;
        private bool hasOffice;
        private bool guided;
        private Action pendingCall;
        private float ringTimer;

        private bool clockRunning;
        private float clockMinutes = StartMinutes;
        private bool inOvertime;
        private float publishedAtMinutes;
        private float focusLeft;
        private float focusCooldownLeft;

        // ---- Office break buffs (water cooler + window), once per day each ----
        private float waterLeft;
        private float eyeBreakLeft;
        private bool usedWater;
        private bool usedWindow;
        private const float BreakSeconds = 60f;

        /// <summary>Water cooler: for the next minute wrong answers do not push the rumor.</summary>
        public (bool activated, string message) ActivateWater()
        {
            if (!IsRunning || !clockRunning) return (false, "Fresh water. Save it for when the clock is running.");
            if (usedWater) return (false, "You already had a water break today.");
            usedWater = true;
            waterLeft = BreakSeconds;
            return (true, "Water break: for the next hour, a wrong answer won't spread the rumor.");
        }

        /// <summary>Window: for the next minute the clock runs at 0.85x.</summary>
        public (bool activated, string message) ActivateWindow()
        {
            if (!IsRunning || !clockRunning) return (false, "Nice view. Save the break for when the clock is running.");
            if (usedWindow) return (false, "You already took an eye break today.");
            usedWindow = true;
            eyeBreakLeft = BreakSeconds;
            return (true, "Eye break: the clock runs a bit slower for the next hour.");
        }

        private void AddMistakeRumor(float delta, string reason)
        {
            if (waterLeft > 0f) return;
            CampaignStateManager.Instance?.AddRumor(delta, reason);
        }

        private int vitoRound;
        private bool vitoMissedThisRound;
        private int vitoWrongThisRound;
        private int vitoFirstTry;
        private int vitoMistakes;
        private bool vitoDone;

        private int boardScore;
        private int sortScore;
        private int vitoScore;
        private int totalScore;
        private string dayGrade = "-";
        private bool alexGood;
        private bool sofiaGood;

        // ------------------------------------------------------------------ setup

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreateInOfficeScene()
        {
            // RuntimeInitializeOnLoadMethod runs once per app start. Restart (ESC menu) reloads the scene,
            // so the controller is also created again on every scene load, or the week stopped after Day 1.
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnAnySceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnAnySceneLoaded;
            CreateIfOfficeScene();
        }

        private static void OnAnySceneLoaded(UnityEngine.SceneManagement.Scene scene,
                                             UnityEngine.SceneManagement.LoadSceneMode mode) => CreateIfOfficeScene();

        private static void CreateIfOfficeScene()
        {
            if (Instance != null) return;
            if (FindFirstObjectByType<MissionManager>() == null) return;
            new GameObject("Day4_FinalDay").AddComponent<FinalDayController>();
            Debug.Log("[Day4] FinalDayController added to the scene. It starts at MissionState.FinalBoard_Ready.");
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            canvas = CaseUI.CreateCanvas("Day4_FinalDay_Canvas", 22);
            canvas.transform.SetParent(transform, false);

            BuildStrip();
            BuildActionBar();
            board = FinalBoardPanel.Create(canvas.transform);
            report = ReportSortPanel.Create(canvas.transform);
            BuildPublishPanel();
            BuildEndingPanel();
            BuildClosedPanel();
            call = SofiaCallPanel.Create(canvas.transform);
            BuildSplash();
            BuildToast();

            CameraViewpointController.UiLocks.Add(() => this != null && (board.IsOpen || publishPanel.activeSelf ||
                endingPanel.activeSelf || closedPanel.activeSelf || call.IsOpen || (report.IsOpen && !HealthOS)));
            board.OnConnectionCompleted += HandleConnectionCompleted;
            board.OnWrongLink += HandleWrongLink;
            board.OnFinished += HandleBoardFinished;
            report.OnSubmitted += HandleReportSubmitted;
            report.OnContinue += StartVitoPitch;

            strip.SetActive(false);
            actionBar.SetActive(false);
        }

        private void Start()
        {
            hasOffice = FindFirstObjectByType<InteractableObject>() != null;
            if (hasOffice) OfficeTV.EnsureExists(); // the Room 504 TV hangs there all week, off until Friday
            RegisterDocsApp();
            TrySubscribe();
            InteractableObject.OnAnyObjectClicked += HandleOfficeObjectClicked;
#if UNITY_EDITOR
            if (UnityEditor.SessionState.GetBool(AutoStartSessionKey, false))
            {
                UnityEditor.SessionState.SetBool(AutoStartSessionKey, false);
                StartCoroutine(AutoStartInOfficeRoutine());
            }
#endif
        }

        private void OnDestroy()
        {
            InteractableObject.OnAnyObjectClicked -= HandleOfficeObjectClicked;
            if (subscribed && MissionManager.Instance != null)
                MissionManager.Instance.OnMissionChanged -= HandleMissionChanged;
            if (vitoHooked && HealthFiles.PC.VitoCompanion.Instance != null)
                HealthFiles.PC.VitoCompanion.Instance.OnDefenderOpenedWhileInstalled -= OfferCompanionRemoval;
            if (Instance == this) Instance = null;
        }

        // ------------------------------------------------------------------ DHIO Docs, Vito's takeover

        private static bool HealthOS => HealthFiles.PC.PcSiteRegistry.HasHealthOS;
        private bool vitoHooked;

        private void RegisterDocsApp()
        {
            if (!HealthOS) return;
            Case01DesktopOS os = Case01DesktopOS.Instance;
            os.RegisterHostedApp("docs", "DHIO Docs  —  Case_Zero_Report.docx", "notes", new Color(0.28f, 0.52f, 0.86f, 1f),
                report.gameObject, OpenReportInDocs, "Case_Zero\nReport.docx", "DHIO DOCS  ·  CASE ZERO REPORT");
            os.SetHostedAppVisible("docs", false);
        }

        private void OpenReportInDocs()
        {
            switch (CurrentStep)
            {
                case Step.Report:
                case Step.VitoPitch:
                    report.Show(guided);
                    break;
                case Step.Publish:
                    report.Show(guided);
                    ShowPublishPanel();
                    break;
                default:
                    if (CurrentStep < Step.Report)
                    {
                        Case01DesktopOS.Instance?.MinimizeToDesktop(false);
                        Toast("The draft is empty. Connect the evidence on the board first.");
                    }
                    else report.Show(guided);
                    break;
            }
        }

        /// <summary>Day 4 morning on the PC: today's mail, the report on the desktop, Vito still installed.</summary>
        private void PreparePcForDay4()
        {
            if (!HealthOS) return;
            Case01DesktopApps.Instance?.SeedDay(4);
            Case01DesktopOS.Instance.SetHostedAppVisible("docs", true);
            Case01DesktopOS.Instance.SetHostedAppVisible("photos", false);
            HealthFiles.PC.VitoCompanion vito = HealthFiles.PC.VitoCompanion.EnsureExists();
            if (vito == null) return;
            if (!vito.IsInstalled) vito.Install();
            vito.ClearChat();
            vito.VitoSays("Big day, friend! Let's keep the report POSITIVE, okay? :)");
            vito.SetAmbientLines(
                "Reports are so negative. Have you considered a nice slogan instead?",
                "Noon is so early! Why not publish next week? :)",
                "I've prepared some talking points for you! They're all about how great VitaPulse is!",
                "Clickora? Never heard of them. Who? :)");
            if (!vitoHooked)
            {
                vito.OnDefenderOpenedWhileInstalled += OfferCompanionRemoval;
                vitoHooked = true;
            }
        }

        private void OfferCompanionRemoval()
        {
            if (!vitoDone) return;
            HealthFiles.PC.VitoCompanion.Instance?.ShowRemovalOffer(() =>
            {
                CampaignStateManager.Instance?.AddBonus(4, 1, "VitaPulse Companion removed");
                PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Privacy, 4);
                Case01DesktopOS.Instance?.ShowOSToast("+1 BONUS  ·  COMPANION REMOVED", "VitaPulse Companion is gone. The PC is quiet again.", false, null);
            });
        }

        /// <summary>Vito takes over the HealthOS screen and pitches three claims; the player attaches evidence.</summary>
        private void RunVitoTakeover()
        {
            HealthFiles.PC.VitoCompanion vito = HealthFiles.PC.VitoCompanion.EnsureExists();
            if (vito == null) { StartCoroutine(VitoEntrance()); return; }
            vito.SetTakeover(true);
            var rounds = new HealthFiles.PC.VitoCompanion.ObjectionRound[FinalDayData.VitoRounds.Length];
            for (int i = 0; i < rounds.Length; i++)
            {
                FinalDayData.VitoRound r = FinalDayData.VitoRounds[i];
                rounds[i] = new HealthFiles.PC.VitoCompanion.ObjectionRound
                {
                    Claim = r.Claim,
                    CorrectId = r.Correct,
                    Objection = r.Objection,
                    Reaction = r.Reaction,
                    NearMissId = r.NearMissId,
                    NearMissReply = r.NearMissReply,
                    WrongReply = "See? You've got nothing! (That card doesn't answer this claim. Read what Vito is saying.)",
                    Filter = i < VitoRoundFilters.Length ? VitoRoundFilters[i] : null
                };
            }
            vito.RunObjection(rounds, guided,
                (firstTry, mistakes) =>
                {
                    vitoFirstTry = firstTry;
                    vitoMistakes = mistakes;
                    vitoDone = true;
                    CampaignStateManager.Instance?.CompleteObjective("d4_vito");
                    vito.VitoSays(FinalDayData.VitoOutro);
                    StartCoroutine(AfterDelay(2.2f, () =>
                    {
                        vito.SetStatus("Vito has stopped responding.", new Color(0.55f, 0.15f, 0.16f, 1f));
                        vito.SetTakeover(false);
                        vito.CloseChat();
                        SetStep(Step.Publish);
                        Case01DesktopApps.Instance?.UnlockMail("it_companion_remove");
                        Toast("Vito is quiet. Your report is ready.");
                        // no hunting on the desktop. The final dispatch opens by itself.
                        StartCoroutine(AfterDelay(1.5f, ShowPublishPanel));
                    }));
                },
                r =>
                {
                    PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Reliability, 6);
                    CampaignStateManager.Instance?.AddRumor(-3f, "Vito answered");
                },
                (r, id) =>
                {
                    AddMistakeRumor(3f, "Wrong answer to Vito");
                    PersonalizationManager.Instance?.RecordMistake(DhliDomain.Reliability, 4);
                },
                FinalDayData.VitoIntro);
        }

        private void TrySubscribe()
        {
            if (subscribed || MissionManager.Instance == null) return;
            MissionManager.Instance.OnMissionChanged += HandleMissionChanged;
            subscribed = true;
            if (autoStartOnFinalBoardReady && MissionManager.Instance.CurrentState == MissionState.FinalBoard_Ready)
                Begin();
        }

        private void HandleMissionChanged(MissionState state, string objective)
        {
            if (autoStartOnFinalBoardReady && state == MissionState.FinalBoard_Ready)
                Begin();
        }

        private IEnumerator AutoStartInOfficeRoutine()
        {
            yield return new WaitForSeconds(0.8f);
            HoldDay0ForFinalDay();
            if (MainMenuOverlay.Instance != null) MainMenuOverlay.Instance.StartGame();
            yield return null;
            SkipToFinalDay();
        }

        /// <summary>
        /// Test shortcut: gives the player the evidence of Days 1-3, closes the earlier days' overlays and starts Day 4
        /// (MissionState.FinalBoard_Ready). Nothing is saved.
        /// </summary>
        public static void SkipToFinalDay()
        {
            GrantWeekEvidence();
            CampaignStateManager cs = CampaignStateManager.Instance;
            if (cs != null)
            {
                cs.SetActiveDay(4);
                if (cs.RumorMeter < 20f) cs.SetRumor(30f); // screenplay: Day 3 done well ends at 30%
            }

            MissionManager mm = MissionManager.Instance;
            if (mm == null)
            {
                if (Instance != null) Instance.Begin();
                return;
            }
            // Closes the case system's Day 0 / Day 1 overlays exactly like Day 2's "Skip to Sofia" shortcut does.
            if (!mm.HasCompletedDay1Commute) mm.CompleteDay1CommuteToDay2();
            CloseDay1IntakeIfOpen();
            OfficeAtmosphereController.Instance?.SetMorningDaylightImmediate();
            if (mm.CurrentState != MissionState.FinalBoard_Ready) mm.SetState(MissionState.FinalBoard_Ready);
            else if (Instance != null) Instance.Begin();
        }

        /// <summary>
        /// Call BEFORE the main menu's Start when jumping to Day 4. MainMenuOverlay.StartGame begins Day 0 while the
        /// state is before Sofia_Ready, and Day 0's title card restarts the tutorial 2.8 s later even after a skip.
        /// Parking the state at Daniel_Ready (nothing listens to it yet) keeps Day 0 from starting at all.
        /// </summary>
        public static void HoldDay0ForFinalDay()
        {
            MissionManager mm = MissionManager.Instance;
            if (mm != null && mm.CurrentState < MissionState.Sofia_Ready) mm.SetState(MissionState.Daniel_Ready);
        }

        /// <summary>All evidence the week can give before Friday (Days 1-3).</summary>
        public static void GrantWeekEvidence()
        {
            EvidenceManager em = EvidenceManager.Instance;
            if (em == null) return;
            string[] week =
            {
                "letter_alex", "blog_unverified", "affiliate_link", "policy_42",
                "promo_agreement", "fake_engagement", "archive_warning_2024", "search_ads",
                "permissions_corrected", "hospital_claim",
                "portal_verified", "clinical_guidance", "screenshot_altered", "forward_chain"
            };
            foreach (string id in week) em.AddEvidence(id);
        }

        private static void CloseDay1IntakeIfOpen()
        {
            GameObject skip = GameObject.Find("SkipOnbBtn");
            if (skip == null) return;
            Button button = skip.GetComponent<Button>();
            if (button != null) button.onClick.Invoke();
        }

        // ------------------------------------------------------------------ public API

        /// <summary>Starts Day 4. Safe to call more than once.</summary>
        public void Begin()
        {
            if (CurrentStep != Step.NotStarted) return;
            EvidenceBoardVisual.Instance?.PinDeferredNow();

            PersonalizationManager pm = PersonalizationManager.Instance;
            guided = pm != null && pm.GetAssignedModeLabel().StartsWith("Guided");
            CampaignStateManager.Instance?.SetActiveDay(4);
            FillMissingOutcomes();

            actionBar.SetActive(showActionBar && !hasOffice);
            board.Populate(guided);
            SetStep(Step.Briefing);
            PreparePcForDay4();

            var goals = new (string id, string label)[]
            {
                ("d4_calls",   "Take the morning calls: Luca, Daniel, Marta"),
                ("d4_board",   "Connect the week's evidence on the board: links A, B, C and D"),
                ("d4_report",  "Sort the 8 statements of the Case Zero report"),
                ("d4_vito",    "Answer Vito's last pitch with evidence"),
                ("d4_publish", "Publish the report before noon (Medora Live, 12:00)")
            };

            DayBriefingAndTvOverlay overlay = DayBriefingAndTvOverlay.Instance;
            if (overlay != null)
            {
                overlay.ShowDayTitleCard(4, "Friday · The Case Zero Report", "Noon. Medora is waiting.", () =>
                {
                    overlay.ShowMorningBriefing(4, "\"WHAT WE CAN PROVE, WHAT WE CAN'T, WHAT'S STILL OPEN\"",
                        "Medora Live goes on air at noon and wants our statement. Four days of work are on that board. Link the evidence, sort the report, publish before noon.",
                        goals, StartMorning, "TO ROOM 504  →",
                        "No new case today. The clock runs from 09:00 to 12:00.");
                });
            }
            else
            {
                CampaignStateManager.Instance?.SetDayObjectives(4, goals);
                call.Show("Director Elena Ferretti  ·  Meeting room, 08:55", "supervisor",
                    "DAY 4  ·  FRIDAY  ·  THE CASE ZERO REPORT\n\"Noon. Medora is waiting.\"\n\n" + FinalDayData.BriefingQuote);
                call.AddChoice("Start the day  (clock: 09:00 → 12:00)", () => { call.Hide(); StartMorning(); },
                    CaseUI.AccentSage, Color.white);
            }
        }

        /// <summary>For MissionManager.HandleInteractableClicked: true when Day 4 handled the click.</summary>
        public bool TryHandleInteractable(string interactableId)
        {
            if (CurrentStep == Step.Complete && interactableId == "office_door")
            {
                // Case Zero is over: the door shows the closing file again instead of the case system's Day 1/2 door messages.
                closedPanel.SetActive(true);
                closedPanel.transform.SetAsLastSibling();
                return true;
            }
            if (!IsRunning) return false;
            if (CurrentStep == Step.Leaving)
            {
                if (interactableId == "office_door")
                {
                    WalkOutAndShowFinalReport();
                    return true;
                }
                if (interactableId == "desk_phone" || interactableId == "evidence_board" || interactableId == "desk_computer")
                {
                    Toast("Friday is over. Time to go home.");
                    return true;
                }
                return false;
            }
            switch (interactableId)
            {
                case "desk_phone": HandlePhone(); return true;
                case "evidence_board": HandleBoard(); return true;
                case "desk_computer": HandleComputer(); return true;
                case "office_door":
                    Toast(CurrentStep == Step.Epilogue
                        ? "Not yet: the phone is about to ring."
                        : "\"You go home through that. Not before your work's done.\" Medora is waiting for the report.");
                    return true;
                default: return false;
            }
        }

        public void HandlePhone()
        {
            if (BlockingPanelOpen()) return;
            if (pendingCall != null)
            {
                Action answer = pendingCall;
                pendingCall = null;
                CaseAudio.StopRinging();
                answer();
                return;
            }
            Toast(CurrentStep == Step.Calls ? "The line is quiet... for now." : "No one is on the line.");
        }

        public void HandleBoard()
        {
            if (BlockingPanelOpen()) return;
            switch (CurrentStep)
            {
                case Step.Briefing:
                case Step.Calls:
                    Toast(pendingCall != null ? "Answer the ringing desk phone first." : "Finish the morning calls first.");
                    break;
                case Step.Board:
                    board.Open();
                    break;
                default:
                    Toast("The board is done. Four days of work, one story: Clickora on both sides.");
                    break;
            }
        }

        /// <summary>The office computer is the report terminal today (the meeting-room screen in the screenplay).</summary>
        public void HandleComputer()
        {
            if (BlockingPanelOpen()) return;
            if (HealthOS)
            {
                // the report is a document on the desktop (DHIO Docs).
                Case01DesktopOS.Instance.OpenForDay();
                return;
            }
            switch (CurrentStep)
            {
                case Step.Report:
                    report.Show(guided);
                    break;
                case Step.VitoPitch:
                    StartVitoPitch();
                    break;
                case Step.Publish:
                    ShowPublishPanel();
                    break;
                case Step.Board:
                    Toast("Nothing new to investigate today. The Evidence Board is waiting.");
                    break;
                default:
                    Toast("No new files today. Medora is waiting for the report.");
                    break;
            }
        }

        public void DrinkCoffee(bool takeawayCup = false)
        {
            if (!clockRunning)
            {
                Toast("Save the coffee: the clock is not running right now.");
                return;
            }
            if (focusLeft > 0.01f)
            {
                Toast($"Focus already active ({Mathf.CeilToInt(focusLeft)} s left).");
                return;
            }
            if (takeawayCup)
            {
                CampaignStateManager cs = CampaignStateManager.Instance;
                if (cs == null || !cs.ConsumeCafeTakeawayCup())
                {
                    Toast("No takeaway cup left.");
                    return;
                }
            }
            else if (focusCooldownLeft > 0.5f)
            {
                Toast($"Espresso machine reheating. Focus ready in {Mathf.CeilToInt(focusCooldownLeft)} s.");
                return;
            }

            focusLeft = FocusDuration;
            if (!takeawayCup) focusCooldownLeft = FocusCooldown;
            SoundManager.Instance?.Play(takeawayCup ? "coffee_sip" : "evidence_unlock", 0.6f);
            Toast((takeawayCup ? "Caffè Aurora takeaway cup! " : "") + "FOCUS (20 s): the clock runs at 0.4x.");
        }

        // ------------------------------------------------------------------ 4.1 -> 4.2  morning calls

        private void StartMorning()
        {
            SetStep(Step.Calls);
            clockMinutes = StartMinutes;
            inOvertime = false;
            clockRunning = true;
            strip.SetActive(!hasOffice);
            CameraViewpointController.Instance?.MoveToViewpoint("Desk");
            RingPhone(AnswerLuca, "09:05. The desk phone is ringing.");
        }

        private void AnswerLuca()
        {
            bool good = Outcome("luca");
            string line = Line("luca", good ? "callback_good" : "callback_bad",
                good ? "I saw my GP. I cancelled Premium." : "I'm still scared. I keep checking my sleep score.");
            string body = good
                ? "(Coffee cups, a laptop fan)\n\n" + line + "\n\nMy sleep is just... exam sleep. I owe you a coffee."
                : "(Late-night voice, very tired)\n\n" + line + "\n\nIt says 79 now. Is 79 good? Sorry. Sorry.";
            call.Show("Luca Ferri  ·  Engineering student", "luca", body);
            call.SetFeedback(good
                ? "Luca followed the official advice instead of the sponsored results."
                : "Luca still trusts the score more than his GP. The sponsored results won on Wednesday.", CaseUI.AccentOchre);
            call.AddChoice("Hang up", () => { call.Hide(); RingAfter(1.6f, AnswerDaniel, "The phone rings again."); });
        }

        private void AnswerDaniel()
        {
            bool good = Outcome("daniel");
            string line = Line("daniel", good ? "callback_good" : "callback_bad",
                good ? "The three checks for official portals worked for me." : "I still feel lost on official portals.");
            string body = good
                ? "(A printer whirring)\n\n" + line + "\n\nI put the three checks on my fridge: directory, address, date. My neighbour Sofia asked for a copy."
                : "(A printer whirring)\n\n" + line;
            call.Show("Daniel Conti  ·  Math teacher", "daniel", body);
            call.AddChoice("Hang up", () =>
            {
                call.Hide();
                string marta = CampaignStateManager.Instance != null ? CampaignStateManager.Instance.MartaReplyChoice : "";
                if (marta == "C")
                {
                    StartCoroutine(MartaSilence());
                }
                else
                {
                    RingAfter(1.6f, AnswerMarta, "One more call.");
                }
            });
        }

        private IEnumerator MartaSilence()
        {
            yield return new WaitForSeconds(2.5f);
            Toast("The phone stays silent. Marta Bianchi does not call today.", 5.5f);
            yield return new WaitForSeconds(5.5f);
            FinishCalls();
        }

        private void AnswerMarta()
        {
            string choice = CampaignStateManager.Instance != null ? CampaignStateManager.Instance.MartaReplyChoice : "";
            string body;
            if (choice == "A")
            {
                body = "(A kitchen radio)\n\nHello, dear. I deleted that message, like you said. But my sister still sends it around, " +
                       "and the family still believes it. I didn't know what to tell them.";
            }
            else
            {
                string line = Line("marta", "callback_good", "A relative asked me how to check a message before sharing it.");
                body = "(A kitchen radio, something in the oven)\n\n" + line + "\n\nMy nephew asked me how to check a message. Me! Imagine.";
            }
            call.Show("Marta Bianchi  ·  Retired teacher", "marta", body);
            call.AddChoice("Hang up", () => { call.Hide(); FinishCalls(); });
        }

        private void FinishCalls()
        {
            CampaignStateManager.Instance?.CompleteObjective("d4_calls");
            SetStep(Step.Board);
            CameraViewpointController.Instance?.MoveToViewpoint("EvidenceBoard");
            Toast(hasOffice
                ? "Now the Evidence Board. Four days of evidence, one story."
                : "Now the Evidence Board. Connect four days of evidence.", 5.5f);
        }

        // ------------------------------------------------------------------ 4.3  the board

        private void HandleConnectionCompleted(string key)
        {
            FinalDayData.Connection c = Array.Find(FinalDayData.Connections, x => x.Key == key);
            CampaignStateManager.Instance?.AddRumor(-3f, "Board connection " + key);
            if (c != null) PersonalizationManager.Instance?.RecordCorrectAction(c.Domain, 8);
            if (key == "D")
            {
                StartCoroutine(AfterDelay(3.8f, () =>
                    Toast("FERRETTI (from the doorway): \"The same agency on both sides of the story. That's why it never calmed down.\"", 7f)));
            }
        }

        private void HandleWrongLink(string reason)
        {
            AddMistakeRumor(2f, "Wrong board link");
            PersonalizationManager.Instance?.RecordMistake(DhliDomain.Reliability, 3);
        }

        private void HandleBoardFinished()
        {
            bool all = board.CompletedCount == FinalDayData.Connections.Length;
            if (all) CampaignStateManager.Instance?.CompleteObjective("d4_board");
            SetStep(Step.Report);

            string text = board.IsComplete("D")
                ? FinalDayData.FerrettiClickora
                : "(From the doorway)\n\nNot every thread is tied. It will have to do: the clock is running.\n\n" +
                  "Eight statements, three piles. What we can prove, what we can't, what's still open.";
            int clueCount = CampaignStateManager.Instance != null ? CampaignStateManager.Instance.ClueCount : 0;
            if (clueCount >= CampaignStateManager.ClickoraClueTotal)
                text += "\n\nAnd those five little Clickora notes you pinned all week? That's the file the Ministry will want first. Nicely done.";
            else if (clueCount >= 3)
                text += $"\n\n{clueCount} Clickora notes on the board. You kept your eyes open all week.";
            call.Show("Director Elena Ferretti", "supervisor", text);
            call.AddChoice("Write the report  →", () =>
            {
                call.Hide();
                if (HealthOS)
                {
                    Case01DesktopOS os = Case01DesktopOS.Instance;
                    os.OpenForDay(() => os.OpenApp("docs"));
                    return;
                }
                CameraViewpointController.Instance?.MoveToViewpoint("Computer");
                report.Show(guided);
            }, CaseUI.AccentSage, Color.white);
        }

        // ------------------------------------------------------------------ 4.4  the report

        private void HandleReportSubmitted()
        {
            CampaignStateManager.Instance?.CompleteObjective("d4_report");
            int correct = report.CorrectCount;
            int wrong = FinalDayData.Statements.Length - correct;
            float delta = wrong * 2.5f - correct * 1.5f;
            if (report.PanicTone) delta += 6f;
            if (report.AdvertTone) delta += 6f;
            CampaignStateManager.Instance?.AddRumor(delta, "Report draft");
            PersonalizationManager pm = PersonalizationManager.Instance;
            if (pm != null)
            {
                if (correct > 0) pm.RecordCorrectAction(DhliDomain.Reliability, correct * 2);
                if (wrong > 0) pm.RecordMistake(DhliDomain.Reliability, wrong * 2);
            }
            SetStep(Step.VitoPitch);
        }

        // ------------------------------------------------------------------ 4.5  Vito's last pitch

        private void StartVitoPitch()
        {
            if (vitoDone)
            {
                ShowPublishPanel();
                return;
            }
            if (CurrentStep != Step.VitoPitch) return;
            vitoRound = 0;
            vitoFirstTry = 0;
            vitoMistakes = 0;
            if (HealthOS && HealthFiles.PC.VitoCompanion.EnsureExists() != null)
            {
                if (HealthFiles.PC.VitoCompanion.Instance.IsRoundActive) return;
                Case01DesktopOS.Instance.OpenForDay(RunVitoTakeover);
                return;
            }
            StartCoroutine(VitoEntrance());
        }

        private IEnumerator VitoEntrance()
        {
            // Vito takes over the PC: the monitor opens (HealthOS), then the screen flickers as he hijacks it.
            call.Show("Vito  ·  VitaPulse assistant  (wearing a tiny tie)", "Avatars/vito",
                FinalDayData.VitoIntro + "\n\n<b>Claim 1 of 3:</b> " + FinalDayData.VitoRounds[0].Claim);
            yield return new WaitForSecondsRealtime(0.45f);
            SoundManager.Instance?.Play("wrong_buzz", 0.38f);
            yield return StartCoroutine(PlayScreenFlicker());
            BeginVitoRound();
        }

        private IEnumerator PlayScreenFlicker()
        {
            RectTransform fx = CaseUI.MakePanel(canvas.transform, "VitoFlickerFX", new Color(0.03f, 0.04f, 0.08f, 0f), false);
            CaseUI.Fill(fx);
            fx.SetAsLastSibling();
            Image img = fx.GetComponent<Image>();

            float[] alphas = { 0.88f, 0.0f, 0.92f, 0.18f, 0.95f, 0.0f };
            float[] waits  = { 0.09f, 0.07f, 0.11f, 0.06f, 0.14f, 0.10f };
            Color[] cols   =
            {
                new Color(0.02f, 0.02f, 0.04f, 1f),
                Color.clear,
                new Color(0.05f, 0.12f, 0.18f, 1f),
                new Color(0.02f, 0.02f, 0.04f, 1f),
                new Color(0.01f, 0.01f, 0.02f, 1f),
                Color.clear
            };

            for (int i = 0; i < alphas.Length; i++)
            {
                Color c = cols[i];
                c.a = alphas[i];
                img.color = c;
                yield return new WaitForSecondsRealtime(waits[i]);
            }
            Destroy(fx.gameObject);
        }

        private IEnumerator PlayVitoPowerOffThenPublish()
        {
            call.Hide();
            RectTransform fx = CaseUI.MakePanel(canvas.transform, "VitoDarkFX", new Color(0f, 0f, 0f, 0f), false);
            CaseUI.Fill(fx);
            fx.SetAsLastSibling();
            Image img = fx.GetComponent<Image>();

            // Quick dark fade-out (screen actually goes dark)
            float t = 0f;
            while (t < 0.35f)
            {
                t += Time.unscaledDeltaTime;
                img.color = new Color(0f, 0f, 0f, Mathf.Clamp01(t / 0.35f) * 0.96f);
                yield return null;
            }
            yield return new WaitForSecondsRealtime(0.28f);

            SetStep(Step.Publish);
            ShowPublishPanel();
            fx.SetAsLastSibling();

            t = 0f;
            while (t < 0.30f)
            {
                t += Time.unscaledDeltaTime;
                img.color = new Color(0f, 0f, 0f, (1f - Mathf.Clamp01(t / 0.30f)) * 0.96f);
                yield return null;
            }
            Destroy(fx.gameObject);
        }

        private static readonly string[][] VitoRoundFilters =
        {
            // Claim 1 ("Loved by millions!"): Correct + NearMiss + 2 plausible distractors
            new[] { "fake_engagement", "promo_agreement", "hospital_claim", "search_ads" },
            // Claim 2 ("Approved by experts!"): Correct + NearMiss + 2 plausible distractors
            new[] { "clinical_guidance", "screenshot_altered", "portal_verified", "hospital_claim" },
            // Claim 3 ("Totally private!"): Correct + NearMiss + 2 plausible distractors
            new[] { "policy_42", "permissions_corrected", "blog_unverified", "affiliate_link" }
        };

        private void BeginVitoRound()
        {
            vitoMissedThisRound = false;
            vitoWrongThisRound = 0;
            call.ClearChoices();
            call.SetFeedback("Pick the evidence that answers this claim.", CaseUI.AccentOchre);
            string[] filter = vitoRound >= 0 && vitoRound < VitoRoundFilters.Length
                ? VitoRoundFilters[vitoRound]
                : null;
            call.AddEvidenceChoices(PresentToVito, filter);
        }

        private void PresentToVito(string evidenceId)
        {
            FinalDayData.VitoRound r = FinalDayData.VitoRounds[vitoRound];

            if (evidenceId == r.Correct)
            {
                if (!vitoMissedThisRound) vitoFirstTry++;
                PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Reliability, 6);
                CampaignStateManager.Instance?.AddRumor(-3f, "Vito answered");
                if (CaseZeroHUD.Instance != null) CaseZeroHUD.Instance.TriggerObjectionSplash("OBJECTION!"); // stamp + sting
                else
                {
                    ShowSplash("OBJECTION!", new Color(0.49f, 0.15f, 0.16f, 0.88f), 1.1f);
                    SoundManager.Instance?.Play("objection_sting", 0.9f);
                }
                call.Say("<b>YOU:</b> " + r.Objection + "\n\n<b>VITO:</b> " + r.Reaction, "vito");
                call.SetFeedback("", CaseUI.AccentSage);
                call.ClearChoices();
                bool last = vitoRound >= FinalDayData.VitoRounds.Length - 1;
                call.AddChoice(last ? "Continue" : "Next claim  →", () =>
                {
                    if (last)
                    {
                        FinishVito();
                        return;
                    }
                    vitoRound++;
                    call.Say($"<b>Claim {vitoRound + 1} of 3:</b> " + FinalDayData.VitoRounds[vitoRound].Claim, "vito");
                    BeginVitoRound();
                }, CaseUI.AccentSage, Color.white);
                return;
            }

            vitoMissedThisRound = true;
            vitoWrongThisRound++;
            vitoMistakes++;
            AddMistakeRumor(3f, "Wrong answer to Vito");
            PersonalizationManager.Instance?.RecordMistake(DhliDomain.Reliability, 4);
            SoundManager.Instance?.Play("wrong_buzz", 0.6f);

            string reply = evidenceId == r.NearMissId
                ? r.NearMissReply
                : "See? You've got nothing! (That card doesn't answer this claim. Read what Vito is actually saying.)";
            string hint = "";
            if (guided || vitoWrongThisRound >= 2)
            {
                EvidenceItem def = EvidenceManager.Instance != null ? EvidenceManager.Instance.GetDefinition(r.Correct) : null;
                if (def != null && vitoWrongThisRound >= (guided ? 1 : 2)) hint = $"\nHint: look for \"{def.title}\".";
            }
            call.SetFeedback("VITO: " + reply + hint, new Color(0.55f, 0.15f, 0.16f, 1f));
        }

        private void FinishVito()
        {
            vitoDone = true;
            CampaignStateManager.Instance?.CompleteObjective("d4_vito");
            call.Say("<b>VITO:</b> " + FinalDayData.VitoOutro, "vito");
            call.ClearChoices();
            call.SetFeedback($"Vito answered: {vitoFirstTry} of 3 claims at the first try.", CaseUI.AccentSage);
            call.AddChoice("Back to the report: PUBLISH  →", () =>
            {
                StartCoroutine(PlayVitoPowerOffThenPublish());
            }, CaseUI.AccentBurgundy, CaseUI.PaperWhite);
        }

        // ------------------------------------------------------------------ 4.6  publish and endings

        private void ShowPublishPanel()
        {
            if (CurrentStep != Step.Publish) return;
            PopulatePublishStatement();
            RefreshPublishStats();
            publishPanel.SetActive(true);
            publishPanel.transform.SetAsLastSibling();
            SoundManager.Instance?.Play("paper_rustle", 0.6f);
        }

        private void PopulatePublishStatement()
        {
            var facts = new StringBuilder();
            var unsupported = new StringBuilder();
            var open = new StringBuilder();
            FinalDayData.Pile[] choices = report.Choices;
            for (int i = 0; i < FinalDayData.Statements.Length; i++)
            {
                string line = "·  " + FinalDayData.Statements[i].Text + "\n";
                switch (choices[i])
                {
                    case FinalDayData.Pile.VerifiedFact: facts.Append(line); break;
                    case FinalDayData.Pile.UnsupportedClaim: unsupported.Append(line); break;
                    case FinalDayData.Pile.StillOpen: open.Append(line); break;
                }
            }

            if (publishProvedText != null)
                publishProvedText.text = facts.Length > 0 ? facts.ToString().TrimEnd() : "<i>(No statements filed here)</i>";
            if (publishUnsupportedText != null)
                publishUnsupportedText.text = unsupported.Length > 0 ? unsupported.ToString().TrimEnd() : "<i>(No statements filed here)</i>";
            if (publishOpenText != null)
                publishOpenText.text = open.Length > 0 ? open.ToString().TrimEnd() : "<i>(No statements filed here)</i>";
            if (publishClickoraBox != null)
                publishClickoraBox.SetActive(board.IsComplete("D"));
        }

        private void RefreshPublishStats()
        {
            if (publishClockText == null) return;
            float rumor = CampaignStateManager.Instance != null ? CampaignStateManager.Instance.RumorMeter : 0f;
            int rumorPct = Mathf.RoundToInt(rumor);

            publishClockText.text = ClockText;
            publishClockText.color = inOvertime ? new Color(1f, 0.48f, 0.48f, 1f) : new Color(0.985f, 0.949f, 0.894f, 1f);
            publishClockSubText.text = inOvertime
                ? "<color=#FF8A80>OVERTIME · Medora Live is already on air!</color>"
                : "<color=#9BE3C4>✓ On schedule · Medora Live airs at 12:00</color>";

            publishBoardVal.text  = $"<b>{board.CompletedCount} / 4</b>  <size=11><color=#9BE3C4>linked</color></size>";
            publishReportVal.text = $"<b>{report.CorrectCount} / 8</b>  <size=11><color=#9BE3C4>verified</color></size>";
            publishVitoVal.text   = $"<b>{vitoFirstTry} / 3</b>  <size=11><color=#9BE3C4>refuted</color></size>";
            string rCol = rumorPct >= 65 ? "#FF8A80" : (rumorPct >= 40 ? "#F5D993" : "#9BE3C4");
            publishRumorVal.text  = $"<color={rCol}><b>{rumorPct}%</b></color>  <size=11><color=#D8C5A0>citywide</color></size>";
        }

        private bool publishing;

        private void Publish()
        {
            if (CurrentStep != Step.Publish || publishing) return;
            StartCoroutine(PublishRoutine());
        }

        /// <summary>"SENDING...", the PC closes, the camera turns to the office TV and Medora Live airs it.</summary>
        private IEnumerator PublishRoutine()
        {
            publishing = true;
            if (publishButtonLabel != null) publishButtonLabel.text = "SENDING TO MEDORA LIVE...";
            SoundManager.Instance?.Play("paper_rustle", 0.6f);
            yield return new WaitForSecondsRealtime(1.3f);
            publishPanel.SetActive(false);
            clockRunning = false;
            publishedAtMinutes = clockMinutes;
            if (!inOvertime)
            {
                CampaignStateManager.Instance?.CompleteObjective("d4_publish");
                CampaignStateManager.Instance?.AddRumor(-5f, "Report published before noon");
            }

            ComputeEnding();
            SetStep(Step.Ending);
            OnReportPublished?.Invoke(Ending);

            Case01DesktopOS os = Case01DesktopOS.Instance;
            if (os != null && (os.IsOpen || os.IsTransitioning))
            {
                os.CloseToOffice(returnToDesk: true);
                yield return new WaitForSecondsRealtime(1.2f);
            }

            OfficeTV tv = hasOffice ? OfficeTV.EnsureExists() : null;
            if (tv != null)
            {
                // no summary window. The ending is a Medora Live bulletin on the office TV: the camera zooms
                // in, the anchor reads it (voice-over + subtitles), and the score closes the bulletin.
                bool aired = false;
                tv.PlayBulletin(BuildBulletin(), BulletinTicker(), () => aired = true);
                while (!aired) yield return null;
                publishing = false;
                StartEpilogue();
                yield break;
            }

            SoundManager.Instance?.Play("objection_sting", 0.5f);
            ShowEnding(); // test scenes without Room 504
            publishing = false;
        }

        private static OfficeTV.Segment Seg(string img, string head, string sub, string voice, string line, float min = 0f)
        {
            return new OfficeTV.Segment { Image = img, Head = head, Sub = sub, Voice = voice, Subtitle = line, MinSeconds = min };
        }

        private OfficeTV.Segment[] BuildBulletin()
        {
            string score = $"MDHA report score  {totalScore}/100   ·   Grade {dayGrade}   ·   Published {FormatClock(publishedAtMinutes)}" +
                           (inOvertime ? "  (after noon)" : "");
            switch (Ending)
            {
                case 'A':
                    return new[]
                    {
                        Seg("news_studio", "MDHA publishes its VitaPulse report", "Medora Live  ·  Evening news", "News/vo_a1",
                            "Good evening, this is Medora Live. The Health Authority has just published its report on the VitaPulse app."),
                        Seg("news_mdha", "What we can prove, what we can't, what's still open", "\"A sleep score is not a diagnosis\"", "News/vo_a2",
                            "It separates what can be proven, what cannot, and what is still open. A sleep score, it says, is not a diagnosis."),
                        Seg("news_phone", "VitaPulse asked to name its data partners", "Clickora Media under review", "News/vo_a3",
                            "VitaPulse has been asked to name its data partners, and the agency Clickora Media is now under review."),
                        Seg("news_city_calm", "#VitaPulse no longer trending", "Medora calms down", "News/vo_a4",
                            "Tonight, VitaPulse is no longer trending. Medora, it seems, is calming down."),
                        Seg("news_studio", "ENDING A  ·  MEDORA CALMS DOWN", score, null, "", 3.6f)
                    };
                case 'B':
                    return new[]
                    {
                        Seg("news_studio", "MDHA publishes its VitaPulse report", "Medora Live  ·  Evening news", "News/vo_b1",
                            "Good evening, this is Medora Live. The Health Authority has published its report on VitaPulse."),
                        Seg("news_mdha", "\"Some claims unsupported\"", "More questions than answers", "News/vo_b2",
                            "Some claims, it says, are not supported by the evidence. But in our studio, the report leaves more questions than answers."),
                        Seg("news_crowd", "So is VitaPulse dangerous or not?", "#VitaPulse still trending", "News/vo_b3",
                            "So, is the app dangerous or not? Tonight, half of Medora hears the facts, and half hears what it already believed."),
                        Seg("news_studio", "ENDING B  ·  MEDORA HALF-LISTENS", score, null, "", 3.6f)
                    };
                default:
                    return new[]
                    {
                        Seg("news_studio", "BREAKING  ·  VitaPulse report out", "Medora Live  ·  Special edition", "News/vo_c1",
                            "Breaking news on Medora Live. The Health Authority's VitaPulse report is out, and the city is more confused than ever."),
                        Seg("news_crowd", "Two stories, one city, no answer", "A warning? An advert?", "News/vo_c2",
                            "Some read it as a warning. Others read it as an advert. Two opposite headlines are now spreading at the same time."),
                        Seg("news_phone", "The rumour goes on", "#VitaPulse viral", "News/vo_c3",
                            "Tonight, the rumour about VitaPulse goes on."),
                        Seg("news_studio", "ENDING C  ·  THE RUMOUR GOES ON", score, null, "", 3.6f)
                    };
            }
        }

        private string BulletinTicker()
        {
            switch (Ending)
            {
                case 'A': return "#VITAPULSE NO LONGER TRENDING   ·   A SLEEP SCORE IS NOT A DIAGNOSIS, SAYS MDHA   ·   SAN ROCCO: WE NEVER APPROVED THE APP";
                case 'B': return "MDHA: SOME CLAIMS UNSUPPORTED   ·   #VITAPULSE STILL TRENDING   ·   SAN ROCCO DENIES APPROVAL";
                default: return "BREAKING: VITAPULSE SELLS YOUR RECORDS?   ·   BREAKING: HOSPITAL APPROVES VITAPULSE?   ·   #VITAPULSE VIRAL";
            }
        }

        private void ComputeEnding()
        {
            boardScore = Mathf.Max(0, board.CompletedCount * 10 - board.WrongLinks * 2);
            sortScore = report.CorrectCount * 5;
            vitoScore = Mathf.RoundToInt(vitoFirstTry * 20f / 3f);
            // each Clickora clue found this week adds 2 points (max 10). The ending rules below stay the same,
            // so clues never rescue a report with the wrong tone or a city in panic.
            int clues = CampaignStateManager.Instance != null ? CampaignStateManager.Instance.ClueCount : 0;
            totalScore = Mathf.Min(100, boardScore + sortScore + vitoScore + Mathf.Min(10, clues * 2));

            float rumor = CampaignStateManager.Instance != null ? CampaignStateManager.Instance.RumorMeter : 30f;
            bool tone = report.PanicTone || report.AdvertTone;

            // Thresholds are a first proposal; the spec leaves the exact values to play-testing.
            if (tone || rumor >= 65f || totalScore < 50) Ending = 'C';
            else if (totalScore >= 80 && rumor < 40f && board.CompletedCount == 4) Ending = 'A';
            else Ending = 'B';

            int g = totalScore >= 90 ? 0 : totalScore >= 75 ? 1 : totalScore >= 55 ? 2 : 3;
            if (inOvertime) g = Mathf.Min(3, g + 1); // overtime: the day grade drops one letter
            dayGrade = new[] { "S", "A", "B", "C" }[g];

            alexGood = !tone && Ending != 'C';
            sofiaGood = Ending != 'C';
        }

        private void ShowEnding()
        {
            string toneLine = report.PanicTone && report.AdvertTone ? "The report reads like panic and like an advert at the same time."
                            : report.PanicTone ? "The report reads like panic: it files a scary rumour as a fact."
                            : report.AdvertTone ? "The report reads like an advert: it files VitaPulse's own marketing as a fact."
                            : "Too much is missing or misplaced to calm anyone down.";

            Color accent;
            string trendLabel;
            switch (Ending)
            {
                case 'A':
                    accent = new Color(0.110f, 0.369f, 0.290f, 1f); // Forest Emerald
                    trendLabel = "#VITAPULSE: DECLINING FAST";
                    endingTag.text = "ENDING A  ·  MEDORA CALMS DOWN";
                    endingHeadline.text = "MDHA: \"What we can prove, what we can't, and what's still open.\"";
                    endingBody.text = "Medora Live reads the report word for word. #VitaPulse stops trending.\n\n" +
                                      "The MDHA formally asks VitaPulse S.r.l. to name its third-party partners, and opens a file on Clickora Media.";
                    tickerText.text = "MDHA ASKS VITAPULSE TO NAME ITS PARTNERS   ·   #VITAPULSE NO LONGER TRENDING   ·   CLICKORA MEDIA UNDER REVIEW   ·   SLEEP SCORE IS NOT A DIAGNOSIS, SAYS MDHA   ·   ";
                    break;
                case 'B':
                    accent = new Color(0.604f, 0.396f, 0.094f, 1f); // Amber Ochre
                    trendLabel = "#VITAPULSE: MIXED REACTION";
                    endingTag.text = "ENDING B  ·  MEDORA HALF-LISTENS";
                    endingHeadline.text = "MDHA publishes its VitaPulse report";
                    endingBody.text = "The report airs, but the host keeps asking: \"So is it dangerous or not?\"\n\n" +
                                      "Half of Medora hears the facts. The other half hears what it already believed.";
                    tickerText.text = "SO IS VITAPULSE DANGEROUS OR NOT?   ·   MDHA: 'SOME CLAIMS UNSUPPORTED'   ·   #VITAPULSE STILL TRENDING   ·   ";
                    break;
                default:
                    accent = new Color(0.784f, 0.114f, 0.133f, 1f); // Breaking Crimson
                    trendLabel = "#VITAPULSE: VIRAL PANIC";
                    endingTag.text = "ENDING C  ·  THE RUMOUR GOES ON";
                    endingHeadline.text = "Two stories, one city, no answer";
                    endingBody.text = toneLine + "\n\nThe ticker keeps running two opposite headlines at once.";
                    tickerText.text = "BREAKING: VITAPULSE SELLS YOUR RECORDS!   ·   BREAKING: HOSPITAL APPROVES VITAPULSE!   ·   BREAKING: VITAPULSE SELLS YOUR RECORDS!   ·   BREAKING: HOSPITAL APPROVES VITAPULSE!   ·   ";
                    break;
            }

            if (endingTagBg != null) endingTagBg.color = accent;
            if (endingAccentStripe != null) endingAccentStripe.color = accent;

            float rumor = CampaignStateManager.Instance != null ? CampaignStateManager.Instance.RumorMeter : 0f;
            int rumorPct = Mathf.Clamp(Mathf.RoundToInt(rumor), 0, 100);
            if (endingRumorText != null) endingRumorText.text = $"CITY RUMOR METER: <b>{rumorPct}%</b>";
            if (endingRumorBarFill != null) endingRumorBarFill.anchorMax = new Vector2(Mathf.Clamp01(rumorPct / 100f), 1f);
            if (endingRumorBarImg != null)
                endingRumorBarImg.color = rumorPct >= 65 ? new Color(0.90f, 0.24f, 0.24f, 1f)
                                        : rumorPct >= 40 ? new Color(0.84f, 0.62f, 0.18f, 1f)
                                                         : new Color(0.22f, 0.63f, 0.41f, 1f);
            if (endingTrendText != null) endingTrendText.text = $"<b>{trendLabel}</b>";

            if (endingTotalText != null) endingTotalText.text = $"<b>{totalScore}</b><size=14><color=#94A3B8> / 100</color></size>";
            if (endingGradeText != null) endingGradeText.text = $"<b>{dayGrade}</b>";

            if (endingBoardVal != null) endingBoardVal.text = $"{boardScore} / 40";
            if (endingBoardFill != null) endingBoardFill.anchorMax = new Vector2(Mathf.Clamp01(boardScore / 40f), 1f);
            if (endingReportVal != null) endingReportVal.text = $"{sortScore} / 40";
            if (endingReportFill != null) endingReportFill.anchorMax = new Vector2(Mathf.Clamp01(sortScore / 40f), 1f);
            if (endingVitoVal != null) endingVitoVal.text = $"{vitoScore} / 20";
            if (endingVitoFill != null) endingVitoFill.anchorMax = new Vector2(Mathf.Clamp01(vitoScore / 20f), 1f);

            if (endingPublishedText != null)
            {
                endingPublishedText.text = inOvertime
                    ? $"Published {FormatClock(publishedAtMinutes)}   <color=#FF8A80><b>After Noon ✕</b></color>"
                    : $"Published {FormatClock(publishedAtMinutes)}   <color=#8BE8C2><b>Before Noon ✓</b></color>";
            }

            tickerRect.anchoredPosition = new Vector2(0f, 0f);
            endingPanel.SetActive(true);
            endingPanel.transform.SetAsLastSibling();
        }

        // ------------------------------------------------------------------ 4.7  epilogue

        private void StartEpilogue()
        {
            endingPanel.SetActive(false);
            OfficeTV.Instance?.TurnOff();
            SetStep(Step.Epilogue);
            strip.SetActive(false);
            OfficeAtmosphereController.Instance?.SetOfficeCeilingLights(true, true);
            CameraViewpointController.Instance?.MoveToViewpoint("Desk");
            RingAfter(1.5f, AnswerAlexEpilogue, "Evening. The office empties. The phone rings.");
        }

        private void AnswerAlexEpilogue()
        {
            string body = alexGood
                ? "Saw your report. You didn't say they sell records. You also didn't say they're innocent.\n\n...Fine. That's fair.\n\n" +
                  Line("alex", "epilogue_good", "Now name those partners.", "policy_42")
                : "Saw your report.\n\n" + Line("alex", "epilogue_bad", "I'm not buying it. I still want to know where my data goes.");
            call.Show("Alex Moretti", "alex", body);
            call.AddChoice("Hang up", () => { call.Hide(); RingAfter(1.8f, AnswerSofiaEpilogue, "The phone rings once more."); });
        }

        private void AnswerSofiaEpilogue()
        {
            string body = sofiaGood
                ? "(Gym music in the background)\n\nI posted your report! It got twelve likes. Twelve!\n\n" +
                  Line("sofia", "epilogue_good", "But they were real people.")
                : "(Gym music in the background)\n\n" + Line("sofia", "epilogue_bad", "I shared it first. I'll read it later, promise!");
            call.Show("Sofia Romano", "sofia", body);
            call.AddChoice("Hang up", () => { call.Hide(); StartCoroutine(AfterDelay(1f, FerrettiClosing)); });
        }

        private void FerrettiClosing()
        {
            string opener = Ending == 'A'
                ? "Medora Live read it word for word. This morning we were a rumour mill; tonight they're asking VitaPulse for names."
                : Ending == 'B'
                    ? "Half of Medora listened. That's more than on Monday."
                    : "The rumour's still running. We'll be back at it on Monday. That's the job.";
            call.Show("Director Elena Ferretti  ·  Room 504, evening", "supervisor", opener + "\n\n" + FinalDayData.FerrettiClosing);
            call.AddChoice("Pack up and go home  →", () => { call.Hide(); BeginLeaving(); }, CaseUI.AccentSage, Color.white);
        }

        // ------------------------------------------------------------------ 4.8  walk out, final report, closing film

        /// <summary>Ferretti said goodbye: the player gets up and leaves through the office door, like every evening.</summary>
        private void BeginLeaving()
        {
            SetStep(Step.Leaving);
            strip.SetActive(false);
            if (CameraViewpointController.Instance != null) CameraViewpointController.Instance.IsCameraLockedByModal = false;
            OfficeWorldEnricher.Instance?.SetDoorBeaconActive(true);
            Toast("Case Zero is done.", 6f);
        }

        private bool leavingStarted;

        /// <summary>Door click: walk out into the corridor, then the closing film. The film ends on the final report.</summary>
        private void WalkOutAndShowFinalReport()
        {
            if (leavingStarted) return;
            leavingStarted = true;
            OfficeWorldEnricher.Instance?.SetDoorBeaconActive(false);
            SoundManager.Instance?.Play("ui_click", 0.6f);
            DayTransitionController dt = DayTransitionController.Instance;
            if (dt != null) dt.PlayWalkOutThen(PlayClosingFilm);
            else PlayClosingFilm();
        }

        /// <summary>Case Zero is over: same bookkeeping as the old Case Closed panel, without showing the office.</summary>
        private void MarkCaseClosed()
        {
            SetStep(Step.Complete);
            MissionManager mm = MissionManager.Instance;
            if (mm != null) mm.SetState(MissionState.CaseClosed);
            OnCaseZeroClosed?.Invoke();
        }

        /// <summary>The week's final report, shown as the last screen of the closing film.</summary>
        private FinalOutroSequence.Report BuildFinalReport()
        {
            CampaignStateManager cs = CampaignStateManager.Instance;
            PersonalizationManager pm = PersonalizationManager.Instance;
            int evCount = EvidenceManager.Instance != null ? EvidenceManager.Instance.CollectedEvidence.Count : 0;
            var r = new FinalOutroSequence.Report
            {
                endingTitle = Ending == 'A' ? "Medora Calms Down" : (Ending == 'B' ? "Medora Half-Listens" : "The Rumour Goes On"),
                grade = dayGrade,
                totalScore = totalScore,
                rank = pm != null ? pm.GetInvestigatorRank(evCount) : "Digital Health Investigator",
                evidence = evCount,
                rumorPct = cs != null ? Mathf.Clamp(Mathf.RoundToInt(cs.RumorMeter), 0, 100) : 0,
                published = inOvertime
                    ? $"Published at {FormatClock(publishedAtMinutes)}  <color=#B3262B><b>after noon</b></color>"
                    : $"Published at {FormatClock(publishedAtMinutes)}  <color=#1C7A52><b>before noon</b></color>",
                boardScore = boardScore,
                sortScore = sortScore,
                vitoScore = vitoScore,
                headline = endingHeadline != null ? endingHeadline.text.Trim('"', ' ') : "",
                ferretti = Ending == 'A'
                    ? "This morning we were a rumour mill. Tonight they're asking VitaPulse for names."
                    : Ending == 'B' ? "Half of Medora listened. That's more than on Monday."
                                    : "The rumour's still running. We'll be back at it on Monday. That's the job."
            };
            if (pm != null)
            {
                r.modeLabel = pm.GetAssignedModeLabel();
                r.reliability = pm.reliabilityScore;
                r.privacy = pm.privacyScore;
                r.navigation = pm.navigationScore;
                r.tip = $"Practise next: <b>{pm.GetWeakestDomain()}</b>  ·  {pm.GetAdaptiveHint(pm.GetWeakestDomain())}";
            }
            else
            {
                r.modeLabel = "Balanced Investigator";
                r.tip = "Always check the source, the evidence and the context before you share.";
            }
            return r;
        }

        /// <summary>The closing film (the mirror of the opening). It ends on the final report with MAIN MENU and QUIT.</summary>
        private void PlayClosingFilm()
        {
            MarkCaseClosed();
            string marta = CampaignStateManager.Instance != null ? CampaignStateManager.Instance.MartaReplyChoice : "";
            bool martaOk = marta != "C" && marta != "A";
            var messages = new List<FinalOutroSequence.Message>
            {
                new FinalOutroSequence.Message { sender = "Alex Moretti", good = alexGood,
                    text = alexGood ? "Read your report. Fair. Now I want the names of those partners." : "Read your report. Still not buying it." },
                new FinalOutroSequence.Message { sender = "Sofia Romano", good = sofiaGood,
                    text = sofiaGood ? "Posted your report. 12 likes, all real people!" : "Shared your report! Will read it later, promise :)" },
                new FinalOutroSequence.Message { sender = "Daniel Conti", good = Outcome("daniel"),
                    text = Outcome("daniel") ? "Directory, address, padlock. I check all three now." : "Those portals still confuse me. Can you help again?" },
                new FinalOutroSequence.Message { sender = "Luca Ferri", good = Outcome("luca"),
                    text = Outcome("luca") ? "Booked my GP. Deleted the Premium plan." : "My sleep score went up again... should I pay for Premium?" },
                new FinalOutroSequence.Message { sender = "Marta Bianchi", good = martaOk,
                    text = martaOk ? "I told the family: check before you forward!" : (marta == "C" ? "(No message. Marta stopped writing on Thursday.)" : "The family chat still believes it.") }
            };
            FinalOutroSequence.Play(Ending, messages, "Go home, Investigator. And don't believe anything yet. Case One, Monday 9:00.",
                BuildFinalReport(), MainMenuOverlay.ReturnToTitle, QuitGame);
        }

        private void ShowClosed()
        {
            SetStep(Step.Complete);
            PersonalizationManager pm = PersonalizationManager.Instance;
            int evCount = EvidenceManager.Instance != null ? EvidenceManager.Instance.CollectedEvidence.Count : 0;
            string rank = pm != null ? pm.GetInvestigatorRank(evCount) : "Digital Health Investigator";
            string endSummary = Ending == 'A' ? "Medora Calms Down" : (Ending == 'B' ? "Medora Half-Listens" : "The Rumour Goes On");

            if (closedEndBadgeText != null) closedEndBadgeText.text = $"<b>END {Ending}</b>";
            if (closedGradeBigText != null) closedGradeBigText.text = $"<b>{dayGrade}</b>";
            if (closedRankText != null) closedRankText.text = $"<b>{rank.ToUpperInvariant()}</b>";
            if (closedScoreText != null) closedScoreText.text = $"<b>Report Score: {totalScore} / 100</b>";
            CampaignStateManager trailCs = CampaignStateManager.Instance;
            int trail = trailCs != null ? trailCs.ClueCount : 0;
            string trailTag = trail >= CampaignStateManager.ClickoraClueTotal
                ? "  ·  <color=#C29947><b>CLICKORA TRAIL 5/5</b></color>"
                : (trail > 0 ? $"  ·  Clickora trail {trail}/{CampaignStateManager.ClickoraClueTotal}" : "");
            if (closedSummarySubText != null) closedSummarySubText.text = $"Evidence Collected: <b>{evCount} / 14</b>  ·  {endSummary}{trailTag}";

            if (pm != null)
            {
                if (closedModeText != null) closedModeText.text = $"<b>{pm.GetAssignedModeLabel()}</b>";
                SetBar(dhliRelFill, dhliRelVal, pm.reliabilityScore);
                SetBar(dhliPrivFill, dhliPrivVal, pm.privacyScore);
                SetBar(dhliNavFill, dhliNavVal, pm.navigationScore);
                if (closedTipText != null)
                    closedTipText.text = $"<i>Practise next: <b>{pm.GetWeakestDomain()}</b> — {pm.GetAdaptiveHint(pm.GetWeakestDomain())}</i>";
            }
            else
            {
                if (closedModeText != null) closedModeText.text = "<b>Balanced Investigator</b>";
                SetBar(dhliRelFill, dhliRelVal, 60);
                SetBar(dhliPrivFill, dhliPrivVal, 60);
                SetBar(dhliNavFill, dhliNavVal, 60);
                if (closedTipText != null)
                    closedTipText.text = "<i>Always verify Source, Evidence, and Context before sharing.</i>";
            }

            // Populate the 5 Citizen Portrait Epilogue Cards
            string marta = CampaignStateManager.Instance != null ? CampaignStateManager.Instance.MartaReplyChoice : "";
            bool martaOk = marta != "C" && marta != "A";
            string martaLine = marta == "C"
                ? "Stopped listening after Thursday. She did not call."
                : (martaOk ? "Teaches her family to check before they forward." : "Deleted the message, but the family still believes it.");

            var citizenData = new (string name, string portraitPath, bool ok, string line)[]
            {
                ("Alex Moretti",  "Portraits/alex",   alexGood,          alexGood          ? "Asks the right question now: who are the partners?" : "Still thinks every report is a pitch."),
                ("Sofia Romano",  "Portraits/sofia",  sofiaGood,         sofiaGood         ? "Checks who is behind the views before she shares." : "Still shares first and reads later."),
                ("Daniel Conti",  "Portraits/daniel", Outcome("daniel"), Outcome("daniel") ? "Knows the three official checks by heart." : "Still feels lost on official portals."),
                ("Luca Ferri",    "Portraits/luca",   Outcome("luca"),   Outcome("luca")   ? "Booked his GP instead of the Premium plan." : "Still checks his sleep score every hour."),
                ("Marta Bianchi", "Portraits/marta",  martaOk,           martaLine)
            };

            Color safeCol = new Color(0.110f, 0.369f, 0.290f, 1f);
            Color riskCol = new Color(0.549f, 0.114f, 0.141f, 1f);

            for (int i = 0; i < closedCitizenCards.Count && i < citizenData.Length; i++)
            {
                CitizenCardRefs card = closedCitizenCards[i];
                var cd = citizenData[i];
                Color stCol = cd.ok ? safeCol : riskCol;

                card.TopStripe.color = stCol;
                card.BadgeBg.color = stCol;
                card.BadgeText.text = cd.ok ? "<b>✓ SAFE</b>" : "<b>✕ RISK</b>";
                card.NameText.text = $"<b>{cd.name}</b>";
                card.BodyText.text = cd.line;

                Texture2D pTex = Resources.Load<Texture2D>(cd.portraitPath);
                if (pTex != null)
                {
                    card.Portrait.texture = pTex;
                    card.Portrait.color = Color.white;
                }
            }

            closedPanel.SetActive(true);
            closedPanel.transform.SetAsLastSibling();
            SoundManager.Instance?.Play("evidence_unlock", 0.7f);

            MissionManager mm = MissionManager.Instance;
            if (mm != null)
            {
                mm.SetState(MissionState.CaseClosed);
                mm.NotifyStatus("CASE ZERO CLOSED. Case One arrives Monday.");
            }
            OnCaseZeroClosed?.Invoke();
        }

        private static void SetBar(RectTransform fill, Text label, int score)
        {
            int clamped = Mathf.Clamp(score, 0, 100);
            if (fill != null) fill.anchorMax = new Vector2(clamped / 100f, 1f);
            if (label != null) label.text = $"<b>{clamped}%</b>";
        }

        private static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private static string CitizenLine(string name, bool good, string goodText, string badText)
        {
            return good
                ? $"  <color=#1F5E48>✓</color>  <b>{name}</b> {goodText}"
                : $"  <color=#8C1D24>✕</color>  <b>{name}</b> {badText}";
        }

        // ------------------------------------------------------------------ update loop

        private void Update()
        {
            if (toastText != null && toastText.gameObject.activeSelf && Time.unscaledTime > toastHideTime)
                toastText.gameObject.SetActive(false);

            UpdateFocus();
            UpdateClock();
            UpdateRinging();
            UpdateStrip();
            UpdateTicker();
            UpdateHudObjective();
            if (publishPanel.activeSelf) RefreshPublishStats();
        }

        private void UpdateFocus()
        {
            float dt = Time.deltaTime;
            if (focusLeft > 0f)
            {
                focusLeft -= dt;
                if (focusLeft <= 0f)
                {
                    focusLeft = 0f;
                    Toast("Focus wore off.");
                }
            }
            if (focusCooldownLeft > 0f) focusCooldownLeft = Mathf.Max(0f, focusCooldownLeft - dt);
            if (waterLeft > 0f) waterLeft = Mathf.Max(0f, waterLeft - dt);
            if (eyeBreakLeft > 0f) eyeBreakLeft = Mathf.Max(0f, eyeBreakLeft - dt);
        }

        private bool ClockPaused()
        {
            if (call.IsOpen || splash.activeSelf || endingPanel.activeSelf || closedPanel.activeSelf) return true;
            if (HealthFiles.PC.VitoCompanion.Instance != null && HealthFiles.PC.VitoCompanion.Instance.IsRoundActive) return true;
            if (DayBriefingAndTvOverlay.Instance != null && DayBriefingAndTvOverlay.Instance.IsOpen) return true;
            if (MainMenuOverlay.IsActive) return true;
            CampaignStateManager cs = CampaignStateManager.Instance;
            return cs != null && cs.IsClockPaused;
        }

        private void UpdateClock()
        {
            if (!clockRunning || ClockPaused()) return;

            float totalSeconds = OverrideShiftSeconds > 0f ? OverrideShiftSeconds : secondsPerHour * 3f;
            if (guided) totalSeconds *= GuidedClockFactor;
            float minutesPerSecond = (DeadlineMinutes - StartMinutes) / Mathf.Max(1f, totalSeconds);
            float scale = focusLeft > 0f ? FocusMultiplier : (eyeBreakLeft > 0f ? 0.85f : 1f);
            clockMinutes += Time.deltaTime * minutesPerSecond * scale;

            if (!inOvertime && clockMinutes >= DeadlineMinutes)
            {
                inOvertime = true;
                CampaignStateManager.Instance?.AddRumor(10f, "Missed the noon deadline");
                SoundManager.Instance?.Play("wrong_buzz", 0.7f);
                Toast("12:00. Medora Live is on air without our statement. Overtime: publish as soon as you can!", 6f);
            }
        }

        private void UpdateRinging()
        {
            // The 3D desk phone rings through RingingPhoneEffect (it reads IsPhoneRinging). Without the office,
            // Day 2's ring sound is the fallback.
            if (pendingCall == null || hasOffice) return;
            if (CaseAudio.Instance != null)
            {
                CaseAudio.StartRinging();
                return;
            }
            ringTimer -= Time.unscaledDeltaTime;
            if (ringTimer <= 0f)
            {
                ringTimer = 2.4f;
                SoundManager.Instance?.Play("phone_ring", 0.6f);
            }
        }

        private void UpdateStrip()
        {
            if (!strip.activeSelf) return;
            string focus = focusLeft > 0f
                ? $"<color=#7DD3FC>FOCUS {Mathf.CeilToInt(focusLeft)} s</color>"
                : (focusCooldownLeft > 0.5f ? $"Coffee in {Mathf.CeilToInt(focusCooldownLeft)} s" : "Coffee ready");
            if (waterLeft > 0f) focus += $"   <color=#93C5FD>Water {Mathf.CeilToInt(waterLeft)} s</color>";
            if (eyeBreakLeft > 0f) focus += $"   <color=#A7F3D0>Eye break {Mathf.CeilToInt(eyeBreakLeft)} s</color>";
            bool late = inOvertime || DeadlineMinutes - clockMinutes < 30f;
            string clock = late ? $"<color=#FF6B6B><b>{ClockText}</b></color>" : $"<b>{ClockText}</b>";
            string paused = clockRunning && ClockPaused() ? "  <size=12>(paused)</size>" : "";
            string rumor = "";
            if (!hasOffice && CampaignStateManager.Instance != null)
                rumor = $"     Rumor {Mathf.RoundToInt(CampaignStateManager.Instance.RumorMeter)}%";
            stripText.text = $"DAY 4  ·  FRIDAY  ·  CASE ZERO REPORT     {clock}{paused} <size=12>(Medora Live at 12:00)</size>     {focus}{rumor}";

            int cups = CampaignStateManager.Instance != null ? CampaignStateManager.Instance.CafeTakeawayCharges : 0;
            takeawayButton.gameObject.SetActive(cups > 0);
            if (cups > 0) takeawayLabel.text = $"Takeaway cup x{cups}";
        }

        private void UpdateTicker()
        {
            if (!endingPanel.activeSelf || tickerRect == null) return;
            float w = Mathf.Max(800f, tickerText.preferredWidth);
            tickerRect.sizeDelta = new Vector2(w, tickerRect.sizeDelta.y);
            Vector2 p = tickerRect.anchoredPosition;
            p.x -= 90f * Time.unscaledDeltaTime;
            if (p.x < -w * 0.5f) p.x += w * 0.5f;
            tickerRect.anchoredPosition = p;
        }

        /// <summary>Writes the Day 4 step into the office HUD's objective pill (same approach as Day 2).</summary>
        private void UpdateHudObjective()
        {
            if (!hasOffice || !IsRunning) return;
            MissionManager mm = MissionManager.Instance;
            if (mm == null || mm.CurrentState != MissionState.FinalBoard_Ready) return;
            string text = PillObjective();
            if (actionObjective != null) actionObjective.text = text;
            if (string.IsNullOrEmpty(text)) return;

            if (hudObjectiveText == null)
            {
                GameObject pill = GameObject.Find("ObjectivePill");
                if (pill == null) return;
                Transform t = pill.transform.Find("ObjText");
                hudObjectiveText = t != null ? t.GetComponent<Text>() : null;
                if (hudObjectiveText == null) return;
                lastHudObjective = null;
            }
            if (text == lastHudObjective && hudObjectiveText.text == text) return;
            hudObjectiveText.text = text;
            lastHudObjective = text;
        }

        private string PillObjective()
        {
            if (CaseZeroHUD.TryGetGuide(out string guide)) return CaseZeroHUD.FormatObjective("DAY 4", guide);
            if (DailyBriefClipboard.IsPending)
                return CaseZeroHUD.FormatObjective("DAY 4", DailyBriefClipboard.PendingObjectiveTitle + "||" + DailyBriefClipboard.PendingObjectiveHint);
            string t;
            switch (CurrentStep)
            {
                case Step.Briefing:  t = "Morning briefing||Director Ferretti is waiting"; break;
                case Step.Calls:     t = pendingCall != null ? "Answer the phone||Someone from this week is calling" : "Wait for the next call||The phone will ring again"; break;
                case Step.Board:     t = "Connect the week's evidence||The cork board behind your desk"; break;
                case Step.Report:    t = HealthOS ? "Write the report||Case Zero Report is on your desktop" : "Write the report||Sort the 8 statements"; break;
                case Step.VitoPitch: t = "Vito took over your PC||Answer him with evidence"; break;
                case Step.Publish:   t = HealthOS ? "Publish before noon||Send the report from DHIO Docs" : "Publish before noon||Medora Live goes on air at 12:00"; break;
                case Step.Ending:    t = "Medora Live is on air||Your report is being read"; break;
                case Step.Epilogue:  t = pendingCall != null ? "Answer the phone||An old friend is calling" : "Evening in Room 504||The phone may ring"; break;
                case Step.Leaving:   t = "Head home||Click the office door"; break;
                default: return null;
            }
            return CaseZeroHUD.FormatObjective("DAY 4", t);
        }

        // ------------------------------------------------------------------ helpers

        public string ClockText => FormatClock(clockMinutes);

        private static string FormatClock(float minutes)
        {
            int m = Mathf.FloorToInt(minutes);
            return $"{m / 60:00}:{m % 60:00}";
        }

        private bool Outcome(string npc)
        {
            CampaignStateManager cs = CampaignStateManager.Instance;
            return cs == null || cs.GetNpcOutcome(npc, defaultGood: true);
        }

        /// <summary>
        /// Sofia's case keeps its result in its own shift grade. If nobody wrote her outcome into the campaign
        /// state yet, read it from there, so her Day 4 lines match how Wednesday went.
        /// </summary>
        private static void FillMissingOutcomes()
        {
            CampaignStateManager cs = CampaignStateManager.Instance;
            if (cs == null) return;
            if (!cs.HasNpcOutcome("sofia") && SofiaCaseController.Instance != null &&
                SofiaCaseController.Instance.CurrentStep == SofiaCaseController.Step.Complete)
            {
                string grade = SofiaCaseController.Instance.Shift.ComputeGrade();
                cs.SetNpcOutcome("sofia", grade == "S" || grade == "A" || grade == "B");
            }
        }

        private static string Line(string npc, string lineType, string fallback, string evidenceId = null)
        {
            DialogueManager dm = DialogueManager.Instance;
            return dm != null ? dm.GetLineOrFallback(npc, lineType, fallback, true, evidenceId) : fallback;
        }

        private void RingPhone(Action onAnswer, string message)
        {
            pendingCall = onAnswer;
            ringTimer = 0f;
            RingingPhoneEffect.Instance?.TriggerImmediateRing();
            Toast(message);
        }

        private void RingAfter(float seconds, Action onAnswer, string message)
        {
            StartCoroutine(AfterDelay(seconds, () => RingPhone(onAnswer, message)));
        }

        private bool BlockingPanelOpen()
        {
            return call.IsOpen || board.IsOpen || (report.IsOpen && !HealthOS) || publishPanel.activeSelf || endingPanel.activeSelf ||
                   closedPanel.activeSelf || (DayBriefingAndTvOverlay.Instance != null && DayBriefingAndTvOverlay.Instance.IsOpen);
        }

        private void HandleOfficeObjectClicked(InteractableObject obj)
        {
            if (obj == null || !IsRunning) return;
            if (obj.interactableId == "desk_coffee") DrinkCoffee();
        }

        private void SetStep(Step step)
        {
            CurrentStep = step;
            lastHudObjective = null;
            if (actionObjective != null) actionObjective.text = PillObjective() ?? "";
            OnStepChanged?.Invoke(step);
        }

        private IEnumerator AfterDelay(float seconds, Action action)
        {
            yield return new WaitForSeconds(seconds);
            action?.Invoke();
        }

        private void Toast(string message, float seconds = 4.5f)
        {
            if (CaseZeroHUD.Instance != null)
            {
                CaseZeroHUD.Instance.ShowToast(message);
                return;
            }
            toastText.text = message;
            toastText.gameObject.SetActive(true);
            toastText.transform.SetAsLastSibling();
            toastHideTime = Time.unscaledTime + seconds;
        }

        private void ShowSplash(string text, Color color, float seconds)
        {
            splashText.text = text;
            splash.GetComponent<Image>().color = color;
            splash.SetActive(true);
            splash.transform.SetAsLastSibling();
            StartCoroutine(AfterDelay(seconds, () => splash.SetActive(false)));
        }

        // ------------------------------------------------------------------ UI building

        private void BuildStrip()
        {
            RectTransform s = CaseUI.MakePanel(canvas.transform, "Day4Strip", new Color(0.06f, 0.08f, 0.11f, 0.92f), false);
            s.anchorMin = s.anchorMax = new Vector2(0.5f, 1f);
            s.pivot = new Vector2(0.5f, 1f);
            s.sizeDelta = new Vector2(900f, 44f);
            s.anchoredPosition = new Vector2(0f, -64f);
            strip = s.gameObject;

            stripText = CaseUI.MakeText(s, "", 15, CaseUI.PaperWhite, TextAnchor.MiddleLeft);
            RectTransform st = stripText.rectTransform;
            st.anchorMin = Vector2.zero;
            st.anchorMax = new Vector2(0.80f, 1f);
            st.offsetMin = new Vector2(14f, 0f);
            st.offsetMax = Vector2.zero;

            takeawayButton = CaseUI.MakeButton(s, "Takeaway cup", CaseUI.AccentOchre, CaseUI.PaperWhite, () => DrinkCoffee(true), 32f, 13);
            RectTransform tb = takeawayButton.GetComponent<RectTransform>();
            tb.anchorMin = new Vector2(0.81f, 0.12f);
            tb.anchorMax = new Vector2(0.99f, 0.88f);
            tb.offsetMin = tb.offsetMax = Vector2.zero;
            takeawayLabel = takeawayButton.GetComponentInChildren<Text>();
            takeawayButton.gameObject.SetActive(false);
        }

        private void BuildActionBar()
        {
            RectTransform bar = CaseUI.MakePanel(canvas.transform, "Day4Bar", new Color(0.08f, 0.10f, 0.14f, 0.9f));
            bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.sizeDelta = new Vector2(980f, 96f);
            bar.anchoredPosition = new Vector2(0f, 14f);
            actionBar = bar.gameObject;

            actionObjective = CaseUI.MakeText(bar, "", 15, CaseUI.PaperWhite, TextAnchor.MiddleLeft);
            RectTransform ot = actionObjective.rectTransform;
            ot.anchorMin = new Vector2(0f, 0.5f);
            ot.anchorMax = new Vector2(1f, 1f);
            ot.offsetMin = new Vector2(16f, 0f);
            ot.offsetMax = new Vector2(-16f, -4f);

            RectTransform buttons = CaseUI.MakeEmpty(bar, "Buttons");
            buttons.anchorMin = new Vector2(0f, 0f);
            buttons.anchorMax = new Vector2(1f, 0.5f);
            buttons.offsetMin = new Vector2(16f, 10f);
            buttons.offsetMax = new Vector2(-16f, -2f);
            CaseUI.AddHorizontal(buttons.gameObject, 10);
            CaseUI.MakeButton(buttons, "Desk phone", CaseUI.AccentBurgundy, CaseUI.PaperWhite, HandlePhone, 34f);
            CaseUI.MakeButton(buttons, "Evidence board", new Color(0.45f, 0.30f, 0.18f, 1f), CaseUI.PaperWhite, HandleBoard, 34f);
            CaseUI.MakeButton(buttons, "Computer (report)", CaseUI.AccentSage, CaseUI.PaperWhite, HandleComputer, 34f);
            CaseUI.MakeButton(buttons, "Coffee (Focus)", CaseUI.AccentOchre, CaseUI.PaperWhite, () => DrinkCoffee(), 34f);
        }

        private void BuildToast()
        {
            toastText = CaseUI.MakeText(canvas.transform, "", 15, new Color(1f, 0.92f, 0.7f, 1f), TextAnchor.MiddleCenter);
            toastText.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.85f);
            RectTransform tr = toastText.rectTransform;
            tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0f);
            tr.pivot = new Vector2(0.5f, 0f);
            tr.sizeDelta = new Vector2(1100f, 44f);
            tr.anchoredPosition = new Vector2(0f, 120f);
            toastText.gameObject.SetActive(false);
        }

        private void BuildSplash()
        {
            RectTransform s = CaseUI.MakePanel(canvas.transform, "Day4Splash", new Color(0.49f, 0.15f, 0.16f, 0.88f), false);
            CaseUI.Center(s, new Vector2(1400f, 200f));
            s.localRotation = Quaternion.Euler(0f, 0f, -6f);
            splashText = CaseUI.MakeText(s, "OBJECTION!", 84, Color.white, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            CaseUI.Fill(splashText.rectTransform);
            splashText.gameObject.AddComponent<Outline>().effectColor = Color.black;
            splash = s.gameObject;
            splash.SetActive(false);
        }

        private void BuildPublishPanel()
        {
            Color burgundy   = new Color(0.388f, 0.122f, 0.173f, 1f); // #631F2C
            Color goldBrass  = new Color(0.761f, 0.600f, 0.278f, 1f); // #C29947
            Color goldGlow   = new Color(0.949f, 0.788f, 0.420f, 1f); // #F2C96B
            Color parchment  = new Color(0.976f, 0.953f, 0.910f, 1f); // #F9F3E8
            Color cardPaper  = new Color(0.996f, 0.984f, 0.957f, 1f); // #FEFBF4
            Color consoleBg  = new Color(0.118f, 0.067f, 0.082f, 1f); // #1E1115
            Color inkDark    = new Color(0.118f, 0.075f, 0.082f, 1f);
            Color inkSubtle  = new Color(0.320f, 0.265f, 0.235f, 1f);

            RectTransform dim = CaseUI.MakePanel(canvas.transform, "Day4_PublishPanel", new Color(0.03f, 0.02f, 0.025f, 0.84f));
            CaseUI.Fill(dim);
            publishPanel = dim.gameObject;

            RectTransform window = CaseUI.MakePanel(dim, "Window", consoleBg);
            CaseUI.Center(window, new Vector2(1100f, 650f));
            Outline winOl = window.gameObject.AddComponent<Outline>();
            winOl.effectColor = goldBrass;
            winOl.effectDistance = new Vector2(2.5f, -2.5f);

            // Top Burgundy & Brass Dispatch Header (46px)
            RectTransform header = CaseUI.MakePanel(window, "Header", burgundy, false);
            CaseUI.TopBand(header, 46f);
            RectTransform hTrim = CaseUI.MakePanel(header, "HeaderTrim", goldBrass, false);
            CaseUI.BottomBand(hTrim, 2.5f);

            RectTransform badge = CaseUI.MakePanel(header, "Badge", goldBrass, false);
            badge.anchorMin = badge.anchorMax = new Vector2(0f, 0.5f);
            badge.pivot = new Vector2(0f, 0.5f);
            badge.sizeDelta = new Vector2(116f, 22f);
            badge.anchoredPosition = new Vector2(16f, 1f);
            Text bTxt = CaseUI.MakeText(badge, "<b>FINAL DISPATCH</b>", 10, new Color(0.14f, 0.08f, 0.04f, 1f), TextAnchor.MiddleCenter);
            CaseUI.Fill(bTxt.rectTransform);

            Text hTitle = CaseUI.MakeText(header, "<b>MDHA OFFICIAL PRESS STATEMENT</b>", 16, new Color(0.985f, 0.949f, 0.894f, 1f), TextAnchor.MiddleLeft);
            RectTransform ht = hTitle.rectTransform;
            ht.anchorMin = Vector2.zero; ht.anchorMax = Vector2.one;
            ht.offsetMin = new Vector2(144f, 2f); ht.offsetMax = new Vector2(-280f, 0f);

            Text hRight = CaseUI.MakeText(header, "<color=#FF6B6B>●</color>  <b>MEDORA LIVE  ·  12:00 DEADLINE</b>", 12, goldGlow, TextAnchor.MiddleRight);
            RectTransform hr = hRight.rectTransform;
            hr.anchorMin = new Vector2(0.55f, 0f); hr.anchorMax = Vector2.one;
            hr.offsetMin = Vector2.zero; hr.offsetMax = new Vector2(-18f, 0f);

            // Body container below header
            RectTransform body = CaseUI.MakeEmpty(window, "Body");
            body.anchorMin = Vector2.zero; body.anchorMax = Vector2.one;
            body.offsetMin = Vector2.zero; body.offsetMax = new Vector2(0f, -46f);

            // ---- LEFT 62%: Official Letterhead Press Release ----
            RectTransform left = CaseUI.MakePanel(body, "PressSheet", parchment, false);
            left.anchorMin = new Vector2(0f, 0f);
            left.anchorMax = new Vector2(0.62f, 1f);
            left.offsetMin = Vector2.zero;
            left.offsetMax = Vector2.zero;

            RectTransform splitTrim = CaseUI.MakePanel(left, "SplitTrim", goldBrass, false);
            splitTrim.anchorMin = new Vector2(1f, 0f); splitTrim.anchorMax = new Vector2(1f, 1f);
            splitTrim.pivot = new Vector2(1f, 0.5f); splitTrim.sizeDelta = new Vector2(2.5f, 0f);

            // Letterhead
            Text lhEye = CaseUI.MakeText(left, "<b>MEDORA DIGITAL HEALTH AUTHORITY  ·  ROOM 504</b>", 10, burgundy, TextAnchor.UpperLeft);
            RectTransform lhe = lhEye.rectTransform;
            lhe.anchorMin = new Vector2(0f, 1f); lhe.anchorMax = new Vector2(0.75f, 1f); lhe.pivot = new Vector2(0f, 1f);
            lhe.sizeDelta = new Vector2(0f, 16f); lhe.anchoredPosition = new Vector2(24f, -16f);

            Text lhMain = CaseUI.MakeText(left, "<b>STATEMENT ON VITAPULSE — CASE ZERO</b>", 19, inkDark, TextAnchor.UpperLeft);
            RectTransform lhm = lhMain.rectTransform;
            lhm.anchorMin = new Vector2(0f, 1f); lhm.anchorMax = new Vector2(0.76f, 1f); lhm.pivot = new Vector2(0f, 1f);
            lhm.sizeDelta = new Vector2(0f, 26f); lhm.anchoredPosition = new Vector2(24f, -32f);

            Text lhRef = CaseUI.MakeText(left, "REF: MDHA-CZ-04\nFRIDAY · FINAL", 10, inkSubtle, TextAnchor.UpperRight);
            RectTransform lhr = lhRef.rectTransform;
            lhr.anchorMin = new Vector2(0.72f, 1f); lhr.anchorMax = new Vector2(1f, 1f); lhr.pivot = new Vector2(1f, 1f);
            lhr.sizeDelta = new Vector2(0f, 34f); lhr.anchoredPosition = new Vector2(-24f, -18f);

            RectTransform lhRule = CaseUI.MakePanel(left, "LetterheadRule", new Color(burgundy.r, burgundy.g, burgundy.b, 0.78f), false);
            lhRule.anchorMin = new Vector2(0f, 1f); lhRule.anchorMax = new Vector2(1f, 1f); lhRule.pivot = new Vector2(0.5f, 1f);
            lhRule.sizeDelta = new Vector2(-48f, 2f); lhRule.anchoredPosition = new Vector2(0f, -64f);

            // 3 Structured Finding Cards
            RectTransform findings = CaseUI.MakeEmpty(left, "Findings");
            findings.anchorMin = new Vector2(0f, 0f);
            findings.anchorMax = new Vector2(1f, 1f);
            findings.offsetMin = new Vector2(24f, 82f);
            findings.offsetMax = new Vector2(-24f, -76f);
            VerticalLayoutGroup fv = CaseUI.AddVertical(findings.gameObject, 10, 0);
            fv.childControlHeight = true;
            fv.childForceExpandHeight = true;

            publishProvedText      = CreateFindingBox(findings, "✓ WHAT WE CAN PROVE",      new Color(0.110f, 0.369f, 0.290f, 1f), cardPaper, inkDark);
            publishUnsupportedText = CreateFindingBox(findings, "✕ WHAT IS NOT SUPPORTED",  new Color(0.490f, 0.118f, 0.169f, 1f), cardPaper, inkDark);
            publishOpenText        = CreateFindingBox(findings, "? WHAT IS STILL OPEN",     new Color(0.604f, 0.396f, 0.094f, 1f), cardPaper, inkDark);

            // Bottom Clickora Disclosure Strip
            RectTransform clickBox = CaseUI.MakePanel(left, "ClickoraBox", new Color(burgundy.r, burgundy.g, burgundy.b, 0.11f), false);
            clickBox.anchorMin = new Vector2(0f, 0f); clickBox.anchorMax = new Vector2(1f, 0f); clickBox.pivot = new Vector2(0.5f, 0f);
            clickBox.sizeDelta = new Vector2(-48f, 54f); clickBox.anchoredPosition = new Vector2(0f, 16f);
            Outline cOl = clickBox.gameObject.AddComponent<Outline>();
            cOl.effectColor = new Color(burgundy.r, burgundy.g, burgundy.b, 0.50f);
            cOl.effectDistance = new Vector2(1.5f, -1.5f);

            RectTransform cTag = CaseUI.MakePanel(clickBox, "Tag", burgundy, false);
            cTag.anchorMin = cTag.anchorMax = new Vector2(0f, 0.5f); cTag.pivot = new Vector2(0f, 0.5f);
            cTag.sizeDelta = new Vector2(96f, 24f); cTag.anchoredPosition = new Vector2(10f, 0f);
            Text ctTxt = CaseUI.MakeText(cTag, "<b>WHO PROFITS</b>", 10, goldGlow, TextAnchor.MiddleCenter);
            CaseUI.Fill(ctTxt.rectTransform);

            Text cBody = CaseUI.MakeText(clickBox,
                "<b>Clickora Media</b> ran the paid hype for VitaPulse and earns from the panic via NovaSleep's SAFE20 affiliate programme.",
                12, inkDark, TextAnchor.MiddleLeft);
            RectTransform cbRt = cBody.rectTransform;
            cbRt.anchorMin = Vector2.zero; cbRt.anchorMax = Vector2.one;
            cbRt.offsetMin = new Vector2(116f, 4f); cbRt.offsetMax = new Vector2(-12f, -4f);
            publishClickoraBox = clickBox.gameObject;

            // ---- RIGHT 38%: Dark Burgundy/Gold Broadcast Dispatch Console ----
            RectTransform right = CaseUI.MakeEmpty(body, "DispatchConsole");
            right.anchorMin = new Vector2(0.62f, 0f);
            right.anchorMax = new Vector2(1f, 1f);
            right.offsetMin = new Vector2(22f, 22f);
            right.offsetMax = new Vector2(-22f, -22f);

            // Live Broadcast Countdown Card
            RectTransform clockCard = CaseUI.MakePanel(right, "ClockCard", new Color(0f, 0f, 0f, 0.36f), false);
            clockCard.anchorMin = new Vector2(0f, 1f); clockCard.anchorMax = new Vector2(1f, 1f); clockCard.pivot = new Vector2(0.5f, 1f);
            clockCard.sizeDelta = new Vector2(0f, 118f); clockCard.anchoredPosition = Vector2.zero;
            Outline ccOl = clockCard.gameObject.AddComponent<Outline>();
            ccOl.effectColor = new Color(goldBrass.r, goldBrass.g, goldBrass.b, 0.60f);
            ccOl.effectDistance = new Vector2(1.5f, -1.5f);

            Text ccEye = CaseUI.MakeText(clockCard, "<b>BROADCAST COUNTDOWN</b>", 10, goldBrass, TextAnchor.UpperCenter);
            RectTransform cce = ccEye.rectTransform;
            cce.anchorMin = new Vector2(0f, 1f); cce.anchorMax = new Vector2(1f, 1f); cce.pivot = new Vector2(0.5f, 1f);
            cce.sizeDelta = new Vector2(0f, 18f); cce.anchoredPosition = new Vector2(0f, -12f);

            publishClockText = CaseUI.MakeText(clockCard, "09:35", 42, new Color(0.985f, 0.949f, 0.894f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold);
            RectTransform cct = publishClockText.rectTransform;
            cct.anchorMin = new Vector2(0f, 0.28f); cct.anchorMax = new Vector2(1f, 0.82f);
            cct.offsetMin = cct.offsetMax = Vector2.zero;

            publishClockSubText = CaseUI.MakeText(clockCard, "", 12, new Color(0.61f, 0.89f, 0.77f, 1f), TextAnchor.LowerCenter);
            RectTransform ccs = publishClockSubText.rectTransform;
            ccs.anchorMin = new Vector2(0f, 0f); ccs.anchorMax = new Vector2(1f, 0.30f);
            ccs.offsetMin = new Vector2(8f, 10f); ccs.offsetMax = new Vector2(-8f, 0f);

            // 2x2 Investigation Scorecard
            Text scHdr = CaseUI.MakeText(right, "<b>CASE ZERO SUMMARY</b>", 11, new Color(0.85f, 0.77f, 0.63f, 1f), TextAnchor.MiddleLeft);
            RectTransform sch = scHdr.rectTransform;
            sch.anchorMin = new Vector2(0f, 1f); sch.anchorMax = new Vector2(1f, 1f); sch.pivot = new Vector2(0.5f, 1f);
            sch.sizeDelta = new Vector2(0f, 22f); sch.anchoredPosition = new Vector2(0f, -142f);

            RectTransform grid = CaseUI.MakeEmpty(right, "ScoreGrid");
            grid.anchorMin = new Vector2(0f, 1f); grid.anchorMax = new Vector2(1f, 1f); grid.pivot = new Vector2(0.5f, 1f);
            grid.sizeDelta = new Vector2(0f, 196f); grid.anchoredPosition = new Vector2(0f, -170f);
            GridLayoutGroup glg = grid.gameObject.AddComponent<GridLayoutGroup>();
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 2;
            glg.cellSize = new Vector2(180f, 90f);
            glg.spacing = new Vector2(12f, 12f);

            publishBoardVal  = CreateMetricTile(grid, "EVIDENCE BOARD", goldGlow);
            publishReportVal = CreateMetricTile(grid, "REPORT DRAFT",   goldGlow);
            publishVitoVal   = CreateMetricTile(grid, "VITO PITCH",     goldGlow);
            publishRumorVal  = CreateMetricTile(grid, "RUMOR METER",    goldGlow);

            // Climactic Gold-Framed Burgundy Stamp & Publish Button
            Button publish = CaseUI.MakeButton(right, "PUBLISH TO MEDORA LIVE  →",new Color(0.490f, 0.118f, 0.169f, 1f), new Color(0.985f, 0.949f, 0.894f, 1f), Publish, 62f, 20);
            RectTransform pr = publish.GetComponent<RectTransform>();
            pr.anchorMin = new Vector2(0f, 0f); pr.anchorMax = new Vector2(1f, 0f); pr.pivot = new Vector2(0.5f, 0f);
            pr.sizeDelta = new Vector2(0f, 64f); pr.anchoredPosition = new Vector2(0f, 28f);
            Outline pOl = publish.gameObject.AddComponent<Outline>();
            pOl.effectColor = goldGlow;
            pOl.effectDistance = new Vector2(2f, -2f);
            publishButtonLabel = publish.GetComponentInChildren<Text>();
            publishButtonLabel.fontStyle = FontStyle.Bold;

            Text authNote = CaseUI.MakeText(right, "Authorized by Digital Health Investigator · Room 504", 11, new Color(0.73f, 0.65f, 0.56f, 1f), TextAnchor.MiddleCenter);
            RectTransform an = authNote.rectTransform;
            an.anchorMin = new Vector2(0f, 0f); an.anchorMax = new Vector2(1f, 0f); an.pivot = new Vector2(0.5f, 0f);
            an.sizeDelta = new Vector2(0f, 22f); an.anchoredPosition = Vector2.zero;

            publishPanel.SetActive(false);
        }

        private static Text CreateFindingBox(RectTransform parent, string heading, Color accent, Color bg, Color ink)
        {
            RectTransform card = CaseUI.MakePanel(parent, "Finding_" + heading, bg, false);
            LayoutElement le = CaseUI.SetLayout(card.gameObject, 110f);
            le.flexibleHeight = 1f;
            Outline ol = card.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0.847f, 0.796f, 0.714f, 1f);
            ol.effectDistance = new Vector2(1f, -1f);

            RectTransform stripe = CaseUI.MakePanel(card, "Stripe", accent, false);
            stripe.anchorMin = new Vector2(0f, 0f); stripe.anchorMax = new Vector2(0f, 1f);
            stripe.pivot = new Vector2(0f, 0.5f); stripe.sizeDelta = new Vector2(4.5f, 0f);

            Text hdr = CaseUI.MakeText(card, $"<b>{heading}</b>", 11, accent, TextAnchor.UpperLeft);
            RectTransform hrt = hdr.rectTransform;
            hrt.anchorMin = new Vector2(0f, 1f); hrt.anchorMax = new Vector2(1f, 1f); hrt.pivot = new Vector2(0.5f, 1f);
            hrt.sizeDelta = new Vector2(-24f, 20f); hrt.anchoredPosition = new Vector2(4f, -8f);

            Text body = CaseUI.MakeText(card, "", 13, ink, TextAnchor.UpperLeft);
            RectTransform brt = body.rectTransform;
            brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one;
            brt.offsetMin = new Vector2(16f, 8f); brt.offsetMax = new Vector2(-12f, -28f);
            body.resizeTextForBestFit = true;
            body.resizeTextMinSize = 10;
            body.resizeTextMaxSize = 13;
            return body;
        }

        private static Text CreateMetricTile(RectTransform parent, string label, Color valueColor)
        {
            RectTransform tile = CaseUI.MakePanel(parent, "Tile_" + label, new Color(1f, 1f, 1f, 0.06f), false);
            Outline ol = tile.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(1f, 1f, 1f, 0.12f);
            ol.effectDistance = new Vector2(1f, -1f);

            Text lbl = CaseUI.MakeText(tile, label, 10, new Color(0.79f, 0.72f, 0.61f, 1f), TextAnchor.UpperLeft, FontStyle.Bold);
            RectTransform lrt = lbl.rectTransform;
            lrt.anchorMin = new Vector2(0f, 1f); lrt.anchorMax = new Vector2(1f, 1f); lrt.pivot = new Vector2(0.5f, 1f);
            lrt.sizeDelta = new Vector2(-20f, 18f); lrt.anchoredPosition = new Vector2(0f, -12f);

            Text val = CaseUI.MakeText(tile, "—", 22, valueColor, TextAnchor.LowerLeft);
            RectTransform vrt = val.rectTransform;
            vrt.anchorMin = Vector2.zero; vrt.anchorMax = Vector2.one;
            vrt.offsetMin = new Vector2(10f, 12f); vrt.offsetMax = new Vector2(-10f, -32f);
            return val;
        }

        private void BuildEndingPanel()
        {
            Color burgundy  = new Color(0.388f, 0.122f, 0.173f, 1f);
            Color goldBrass = new Color(0.761f, 0.600f, 0.278f, 1f);
            Color goldGlow  = new Color(0.949f, 0.788f, 0.420f, 1f);
            Color studioBg  = new Color(0.055f, 0.086f, 0.153f, 1f); // #0E1627

            RectTransform dim = CaseUI.MakePanel(canvas.transform, "Day4_EndingPanel", new Color(0.015f, 0.018f, 0.025f, 0.72f));
            CaseUI.Fill(dim);
            endingPanel = dim.gameObject;

            // Metallic Broadcast TV Bezel
            RectTransform tv = CaseUI.MakePanel(dim, "TVBezel", new Color(0.11f, 0.12f, 0.14f, 1f));
            CaseUI.Center(tv, new Vector2(1100f, 600f), new Vector2(0f, 24f));
            Outline tvOl = tv.gameObject.AddComponent<Outline>();
            tvOl.effectColor = new Color(0.24f, 0.26f, 0.30f, 1f);
            tvOl.effectDistance = new Vector2(2f, -2f);

            // Tiny green power LED on bottom-right bezel
            RectTransform led = CaseUI.MakePanel(tv, "PowerLED", new Color(0.25f, 0.90f, 0.55f, 1f), false);
            led.anchorMin = led.anchorMax = new Vector2(1f, 0f); led.pivot = new Vector2(1f, 0f);
            led.sizeDelta = new Vector2(10f, 4f); led.anchoredPosition = new Vector2(-22f, 5f);

            // Inner Broadcast Studio Screen
            RectTransform screen = CaseUI.MakePanel(tv, "StudioScreen", studioBg);
            CaseUI.Fill(screen, 14f);
            screen.gameObject.AddComponent<RectMask2D>();

            // 1) Top Broadcast Bug Bar (56px)
            RectTransform topBar = CaseUI.MakePanel(screen, "BroadcastTopBar", new Color(0f, 0f, 0f, 0.38f), false);
            CaseUI.TopBand(topBar, 56f);
            RectTransform topRule = CaseUI.MakePanel(topBar, "TopRule", new Color(1f, 1f, 1f, 0.12f), false);
            CaseUI.BottomBand(topRule, 1f);

            RectTransform logo = CaseUI.MakePanel(topBar, "Logo", new Color(0.78f, 0.10f, 0.12f, 1f), false);
            logo.anchorMin = logo.anchorMax = new Vector2(0f, 0.5f); logo.pivot = new Vector2(0f, 0.5f);
            logo.sizeDelta = new Vector2(174f, 32f); logo.anchoredPosition = new Vector2(22f, 0f);
            Text lt = CaseUI.MakeText(logo, "●  <b>MEDORA LIVE</b>", 15, Color.white, TextAnchor.MiddleCenter);
            CaseUI.Fill(lt.rectTransform);

            Text editionTxt = CaseUI.MakeText(topBar, "12:00 NOON EDITION  ·  CH 04", 13, new Color(0.78f, 0.83f, 0.90f, 1f), TextAnchor.MiddleLeft);
            RectTransform edRt = editionTxt.rectTransform;
            edRt.anchorMin = new Vector2(0f, 0f); edRt.anchorMax = new Vector2(0.55f, 1f);
            edRt.offsetMin = new Vector2(210f, 0f); edRt.offsetMax = Vector2.zero;

            RectTransform tagBox = CaseUI.MakePanel(topBar, "EndingTagBadge", burgundy, false);
            tagBox.anchorMin = tagBox.anchorMax = new Vector2(1f, 0.5f); tagBox.pivot = new Vector2(1f, 0.5f);
            tagBox.sizeDelta = new Vector2(316f, 32f); tagBox.anchoredPosition = new Vector2(-22f, 0f);
            Outline tbOl = tagBox.gameObject.AddComponent<Outline>();
            tbOl.effectColor = goldBrass;
            tbOl.effectDistance = new Vector2(1.5f, -1.5f);
            endingTagBg = tagBox.GetComponent<Image>();
            endingTag = CaseUI.MakeText(tagBox, "", 13, new Color(0.985f, 0.949f, 0.894f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold);
            CaseUI.Fill(endingTag.rectTransform, 4f);

            // 2) Center Split Broadcast Graphics (above 44px ticker)
            RectTransform stage = CaseUI.MakeEmpty(screen, "BroadcastStage");
            stage.anchorMin = Vector2.zero; stage.anchorMax = Vector2.one;
            stage.offsetMin = new Vector2(22f, 62f); stage.offsetMax = new Vector2(-22f, -72f);

            // Left 62%: Main Lower-Third News Desk + Live City Rumor Bar
            RectTransform leftCol = CaseUI.MakeEmpty(stage, "NewsDeskCol");
            leftCol.anchorMin = new Vector2(0f, 0f); leftCol.anchorMax = new Vector2(0.62f, 1f);
            leftCol.offsetMin = Vector2.zero; leftCol.offsetMax = new Vector2(-14f, 0f);

            RectTransform storyCard = CaseUI.MakePanel(leftCol, "StoryCard", new Color(1f, 1f, 1f, 0.06f), false);
            storyCard.anchorMin = new Vector2(0f, 0f); storyCard.anchorMax = new Vector2(1f, 1f);
            storyCard.offsetMin = new Vector2(0f, 58f); storyCard.offsetMax = Vector2.zero;
            Outline scOl = storyCard.gameObject.AddComponent<Outline>();
            scOl.effectColor = new Color(1f, 1f, 1f, 0.12f);
            scOl.effectDistance = new Vector2(1f, -1f);

            RectTransform accentBar = CaseUI.MakePanel(storyCard, "AccentStripe", burgundy, false);
            accentBar.anchorMin = new Vector2(0f, 0f); accentBar.anchorMax = new Vector2(0f, 1f);
            accentBar.pivot = new Vector2(0f, 0.5f); accentBar.sizeDelta = new Vector2(6f, 0f);
            endingAccentStripe = accentBar.GetComponent<Image>();

            Text specEye = CaseUI.MakeText(storyCard, "<b>SPECIAL REPORT  ·  PUBLIC HEALTH DESK</b>", 11, goldGlow, TextAnchor.UpperLeft);
            RectTransform seRt = specEye.rectTransform;
            seRt.anchorMin = new Vector2(0f, 1f); seRt.anchorMax = new Vector2(1f, 1f); seRt.pivot = new Vector2(0.5f, 1f);
            seRt.sizeDelta = new Vector2(-44f, 20f); seRt.anchoredPosition = new Vector2(6f, -22f);

            endingHeadline = CaseUI.MakeText(storyCard, "", 28, Color.white, TextAnchor.UpperLeft, FontStyle.Bold);
            RectTransform eh = endingHeadline.rectTransform;
            eh.anchorMin = new Vector2(0f, 1f); eh.anchorMax = new Vector2(1f, 1f); eh.pivot = new Vector2(0.5f, 1f);
            eh.sizeDelta = new Vector2(-44f, 92f); eh.anchoredPosition = new Vector2(6f, -48f);
            endingHeadline.resizeTextForBestFit = true;
            endingHeadline.resizeTextMinSize = 20;
            endingHeadline.resizeTextMaxSize = 28;

            endingBody = CaseUI.MakeText(storyCard, "", 16, new Color(0.86f, 0.90f, 0.95f, 1f), TextAnchor.UpperLeft);
            RectTransform eb = endingBody.rectTransform;
            eb.anchorMin = Vector2.zero; eb.anchorMax = Vector2.one;
            eb.offsetMin = new Vector2(28f, 20f); eb.offsetMax = new Vector2(-20f, -150f);

            // Live City Rumor Strip
            RectTransform rumorStrip = CaseUI.MakePanel(leftCol, "RumorStrip", new Color(0f, 0f, 0f, 0.36f), false);
            CaseUI.BottomBand(rumorStrip, 44f);
            Outline rsOl = rumorStrip.gameObject.AddComponent<Outline>();
            rsOl.effectColor = new Color(1f, 1f, 1f, 0.12f);
            rsOl.effectDistance = new Vector2(1f, -1f);

            endingRumorText = CaseUI.MakeText(rumorStrip, "CITY RUMOR METER: <b>0%</b>", 12, new Color(0.82f, 0.87f, 0.94f, 1f), TextAnchor.MiddleLeft);
            RectTransform ert = endingRumorText.rectTransform;
            ert.anchorMin = new Vector2(0f, 0f); ert.anchorMax = new Vector2(0.36f, 1f);
            ert.offsetMin = new Vector2(14f, 0f); ert.offsetMax = Vector2.zero;

            RectTransform rTrack = CaseUI.MakePanel(rumorStrip, "RumorTrack", new Color(1f, 1f, 1f, 0.12f), false);
            rTrack.anchorMin = new Vector2(0.37f, 0.5f); rTrack.anchorMax = new Vector2(0.66f, 0.5f);
            rTrack.sizeDelta = new Vector2(0f, 10f);
            endingRumorBarFill = CaseUI.MakePanel(rTrack, "Fill", new Color(0.22f, 0.63f, 0.41f, 1f), false);
            endingRumorBarFill.anchorMin = Vector2.zero; endingRumorBarFill.anchorMax = new Vector2(0.5f, 1f);
            endingRumorBarFill.offsetMin = endingRumorBarFill.offsetMax = Vector2.zero;
            endingRumorBarImg = endingRumorBarFill.GetComponent<Image>();

            endingTrendText = CaseUI.MakeText(rumorStrip, "", 12, goldGlow, TextAnchor.MiddleRight);
            RectTransform ett = endingTrendText.rectTransform;
            ett.anchorMin = new Vector2(0.67f, 0f); ett.anchorMax = new Vector2(1f, 1f);
            ett.offsetMin = Vector2.zero; ett.offsetMax = new Vector2(-14f, 0f);

            // Right 38%: Broadcast Metrics Overlay
            RectTransform rightCol = CaseUI.MakePanel(stage, "MetricsOverlay", new Color(0f, 0f, 0f, 0.42f), false);
            rightCol.anchorMin = new Vector2(0.62f, 0f); rightCol.anchorMax = new Vector2(1f, 1f);
            rightCol.offsetMin = new Vector2(6f, 0f); rightCol.offsetMax = Vector2.zero;
            Outline rcOl = rightCol.gameObject.AddComponent<Outline>();
            rcOl.effectColor = new Color(goldBrass.r, goldBrass.g, goldBrass.b, 0.55f);
            rcOl.effectDistance = new Vector2(1.5f, -1.5f);

            // Score + Big Gold Grade Medallion
            Text scEye = CaseUI.MakeText(rightCol, "<b>DAY 4 SCORE</b>", 11, goldBrass, TextAnchor.UpperLeft);
            RectTransform sce = scEye.rectTransform;
            sce.anchorMin = new Vector2(0f, 1f); sce.anchorMax = new Vector2(0.7f, 1f); sce.pivot = new Vector2(0f, 1f);
            sce.sizeDelta = new Vector2(0f, 18f); sce.anchoredPosition = new Vector2(20f, -20f);

            endingTotalText = CaseUI.MakeText(rightCol, "<b>0</b> / 100", 36, Color.white, TextAnchor.MiddleLeft);
            RectTransform etot = endingTotalText.rectTransform;
            etot.anchorMin = new Vector2(0f, 1f); etot.anchorMax = new Vector2(0.72f, 1f); etot.pivot = new Vector2(0f, 1f);
            etot.sizeDelta = new Vector2(0f, 48f); etot.anchoredPosition = new Vector2(20f, -38f);

            RectTransform gradeMed = CaseUI.MakePanel(rightCol, "GradeMedallion", burgundy, false);
            gradeMed.anchorMin = gradeMed.anchorMax = new Vector2(1f, 1f); gradeMed.pivot = new Vector2(1f, 1f);
            gradeMed.sizeDelta = new Vector2(66f, 66f); gradeMed.anchoredPosition = new Vector2(-20f, -20f);
            Outline gmOl = gradeMed.gameObject.AddComponent<Outline>();
            gmOl.effectColor = goldGlow;
            gmOl.effectDistance = new Vector2(2f, -2f);
            Text gmLbl = CaseUI.MakeText(gradeMed, "<b>GRADE</b>", 9, goldGlow, TextAnchor.UpperCenter);
            RectTransform gmlRt = gmLbl.rectTransform;
            gmlRt.anchorMin = new Vector2(0f, 0.72f); gmlRt.anchorMax = new Vector2(1f, 0.96f); gmlRt.offsetMin = gmlRt.offsetMax = Vector2.zero;
            endingGradeText = CaseUI.MakeText(gradeMed, "<b>A</b>", 30, Color.white, TextAnchor.MiddleCenter);
            RectTransform gmtRt = endingGradeText.rectTransform;
            gmtRt.anchorMin = new Vector2(0f, 0.04f); gmtRt.anchorMax = new Vector2(1f, 0.78f); gmtRt.offsetMin = gmtRt.offsetMax = Vector2.zero;

            RectTransform mRule = CaseUI.MakePanel(rightCol, "MetricRule", new Color(1f, 1f, 1f, 0.12f), false);
            mRule.anchorMin = new Vector2(0f, 1f); mRule.anchorMax = new Vector2(1f, 1f); mRule.pivot = new Vector2(0.5f, 1f);
            mRule.sizeDelta = new Vector2(-40f, 1f); mRule.anchoredPosition = new Vector2(0f, -104f);

            // 3 Score Progress Bars
            CreateEndingBar(rightCol, "EVIDENCE BOARD", -132f, goldBrass,                           out endingBoardVal,  out endingBoardFill);
            CreateEndingBar(rightCol, "REPORT DRAFT",   -204f, new Color(0.22f, 0.63f, 0.41f, 1f), out endingReportVal, out endingReportFill);
            CreateEndingBar(rightCol, "VITO REBUTTAL",  -276f, new Color(0.38f, 0.65f, 0.98f, 1f), out endingVitoVal,   out endingVitoFill);

            RectTransform mBotRule = CaseUI.MakePanel(rightCol, "MetricBotRule", new Color(1f, 1f, 1f, 0.12f), false);
            mBotRule.anchorMin = new Vector2(0f, 0f); mBotRule.anchorMax = new Vector2(1f, 0f); mBotRule.pivot = new Vector2(0.5f, 0f);
            mBotRule.sizeDelta = new Vector2(-40f, 1f); mBotRule.anchoredPosition = new Vector2(0f, 50f);

            endingPublishedText = CaseUI.MakeText(rightCol, "", 13, new Color(0.76f, 0.82f, 0.90f, 1f), TextAnchor.MiddleCenter);
            RectTransform epRt = endingPublishedText.rectTransform;
            epRt.anchorMin = new Vector2(0f, 0f); epRt.anchorMax = new Vector2(1f, 0f); epRt.pivot = new Vector2(0.5f, 0f);
            epRt.sizeDelta = new Vector2(-24f, 44f); epRt.anchoredPosition = new Vector2(0f, 4f);

            // 3) Dual-Layer Breaking News Ticker at Bottom of TV Screen
            RectTransform band = CaseUI.MakePanel(screen, "TickerBand", new Color(0.58f, 0.07f, 0.11f, 1f), false);
            CaseUI.BottomBand(band, 42f, 0f);
            RectTransform bandTrim = CaseUI.MakePanel(band, "TickerTrim", new Color(goldGlow.r, goldGlow.g, goldGlow.b, 0.60f), false);
            CaseUI.TopBand(bandTrim, 2f);

            RectTransform brkTag = CaseUI.MakePanel(band, "BreakingTag", new Color(0.80f, 0.10f, 0.13f, 1f), false);
            brkTag.anchorMin = new Vector2(0f, 0f); brkTag.anchorMax = new Vector2(0f, 1f); brkTag.pivot = new Vector2(0f, 0.5f);
            brkTag.sizeDelta = new Vector2(126f, 0f);
            Text brkTxt = CaseUI.MakeText(brkTag, "<b>BREAKING</b>", 14, Color.white, TextAnchor.MiddleCenter);
            CaseUI.Fill(brkTxt.rectTransform);

            RectTransform tickMask = CaseUI.MakeEmpty(band, "TickerMask");
            tickMask.anchorMin = Vector2.zero; tickMask.anchorMax = Vector2.one;
            tickMask.offsetMin = new Vector2(132f, 0f); tickMask.offsetMax = new Vector2(-8f, 0f);
            tickMask.gameObject.AddComponent<RectMask2D>();

            tickerRect = CaseUI.MakeEmpty(tickMask, "Ticker");
            tickerRect.anchorMin = tickerRect.anchorMax = new Vector2(0f, 0.5f);
            tickerRect.pivot = new Vector2(0f, 0.5f);
            tickerRect.sizeDelta = new Vector2(2600f, 40f);
            tickerText = CaseUI.MakeText(tickerRect, "", 16, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            CaseUI.Fill(tickerText.rectTransform);
            tickerText.horizontalOverflow = HorizontalWrapMode.Overflow;

            // Evening in Room 504 button below TV bezel
            Button next = CaseUI.MakeButton(dim, "Evening in Room 504  →", new Color(0.110f, 0.369f, 0.290f, 1f), new Color(0.985f, 0.949f, 0.894f, 1f), StartEpilogue, 46f, 16);
            RectTransform nr = next.GetComponent<RectTransform>();
            nr.anchorMin = nr.anchorMax = new Vector2(0.5f, 0f); nr.pivot = new Vector2(0.5f, 0f);
            nr.sizeDelta = new Vector2(320f, 46f); nr.anchoredPosition = new Vector2(0f, 14f);
            Outline nOl = next.gameObject.AddComponent<Outline>();
            nOl.effectColor = goldBrass;
            nOl.effectDistance = new Vector2(1.5f, -1.5f);

            endingPanel.SetActive(false);
        }

        private static void CreateEndingBar(RectTransform parent, string label, float topY, Color barCol, out Text valTxt, out RectTransform fillRt)
        {
            Text lbl = CaseUI.MakeText(parent, $"<b>{label}</b>", 11, new Color(0.80f, 0.85f, 0.92f, 1f), TextAnchor.MiddleLeft);
            RectTransform lrt = lbl.rectTransform;
            lrt.anchorMin = new Vector2(0f, 1f); lrt.anchorMax = new Vector2(0.7f, 1f); lrt.pivot = new Vector2(0f, 1f);
            lrt.sizeDelta = new Vector2(0f, 20f); lrt.anchoredPosition = new Vector2(20f, topY);

            valTxt = CaseUI.MakeText(parent, "0 / 40", 12, Color.white, TextAnchor.MiddleRight, FontStyle.Bold);
            RectTransform vrt = valTxt.rectTransform;
            vrt.anchorMin = new Vector2(0.5f, 1f); vrt.anchorMax = new Vector2(1f, 1f); vrt.pivot = new Vector2(1f, 1f);
            vrt.sizeDelta = new Vector2(0f, 20f); vrt.anchoredPosition = new Vector2(-20f, topY);

            RectTransform track = CaseUI.MakePanel(parent, "Track_" + label, new Color(1f, 1f, 1f, 0.12f), false);
            track.anchorMin = new Vector2(0f, 1f); track.anchorMax = new Vector2(1f, 1f); track.pivot = new Vector2(0.5f, 1f);
            track.sizeDelta = new Vector2(-40f, 10f); track.anchoredPosition = new Vector2(0f, topY - 26f);

            fillRt = CaseUI.MakePanel(track, "Fill", barCol, false);
            fillRt.anchorMin = Vector2.zero; fillRt.anchorMax = new Vector2(0.5f, 1f);
            fillRt.offsetMin = fillRt.offsetMax = Vector2.zero;
        }

        private void BuildClosedPanel()
        {
            Color burgundy   = new Color(0.388f, 0.122f, 0.173f, 1f); // #631F2C
            Color goldBrass  = new Color(0.761f, 0.600f, 0.278f, 1f); // #C29947
            Color goldGlow   = new Color(0.949f, 0.788f, 0.420f, 1f); // #F2C96B
            Color sheetBg    = new Color(0.969f, 0.945f, 0.902f, 1f); // #F7F1E6
            Color cardBg     = new Color(0.996f, 0.984f, 0.961f, 1f); // #FEFBF5
            Color inkDark    = new Color(0.118f, 0.075f, 0.082f, 1f);
            Color inkSubtle  = new Color(0.320f, 0.265f, 0.235f, 1f);

            RectTransform dim = CaseUI.MakePanel(canvas.transform, "Day4_CaseClosed", new Color(0.02f, 0.02f, 0.03f, 0.95f));
            CaseUI.Fill(dim);
            closedPanel = dim.gameObject;

            RectTransform window = CaseUI.MakePanel(dim, "Window", sheetBg);
            CaseUI.Center(window, new Vector2(1100f, 650f));
            Outline wOl = window.gameObject.AddComponent<Outline>();
            wOl.effectColor = goldBrass;
            wOl.effectDistance = new Vector2(2.5f, -2.5f);

            // 1) Ceremonial Burgundy & Gold Header (74px) + Angled CASE CLOSED Seal
            RectTransform header = CaseUI.MakePanel(window, "Header", burgundy, false);
            CaseUI.TopBand(header, 74f);
            RectTransform hTrim = CaseUI.MakePanel(header, "HeaderTrim", goldBrass, false);
            CaseUI.BottomBand(hTrim, 2.5f);

            Text hTitle = CaseUI.MakeText(header, "<b>THE HEALTH FILES: CASE ZERO</b>", 24, new Color(0.985f, 0.949f, 0.894f, 1f), TextAnchor.UpperLeft);
            RectTransform ht = hTitle.rectTransform;
            ht.anchorMin = new Vector2(0f, 1f); ht.anchorMax = new Vector2(0.78f, 1f); ht.pivot = new Vector2(0f, 1f);
            ht.sizeDelta = new Vector2(0f, 32f); ht.anchoredPosition = new Vector2(26f, -12f);

            Text hSub = CaseUI.MakeText(header,
                "HALLWAY TV, FOR THE FIRST TIME ALL WEEK:  <b>MEDORA WEATHER</b>  ·  Rain clearing tonight. Sunny on Saturday.",
                13, new Color(0.92f, 0.85f, 0.74f, 1f), TextAnchor.LowerLeft);
            RectTransform hs = hSub.rectTransform;
            hs.anchorMin = new Vector2(0f, 0f); hs.anchorMax = new Vector2(0.78f, 0.42f);
            hs.offsetMin = new Vector2(26f, 10f); hs.offsetMax = Vector2.zero;

            RectTransform seal = CaseUI.MakePanel(header, "CaseClosedSeal", new Color(0.29f, 0.08f, 0.12f, 1f), false);
            seal.anchorMin = seal.anchorMax = new Vector2(1f, 0.5f); seal.pivot = new Vector2(1f, 0.5f);
            seal.sizeDelta = new Vector2(174f, 38f); seal.anchoredPosition = new Vector2(-24f, 1f);
            seal.localRotation = Quaternion.Euler(0f, 0f, -2.6f);
            Outline sOl = seal.gameObject.AddComponent<Outline>();
            sOl.effectColor = goldGlow;
            sOl.effectDistance = new Vector2(2f, -2f);
            Text sTxt = CaseUI.MakeText(seal, "<b>CASE CLOSED</b>", 16, goldGlow, TextAnchor.MiddleCenter);
            CaseUI.Fill(sTxt.rectTransform);

            // 2) Top Row: Executive Rank Seal (Left 42%) + DHLI Literacy Profile (Right 58%)
            RectTransform topRow = CaseUI.MakeEmpty(window, "TopSummary");
            topRow.anchorMin = new Vector2(0f, 1f); topRow.anchorMax = new Vector2(1f, 1f); topRow.pivot = new Vector2(0.5f, 1f);
            topRow.sizeDelta = new Vector2(-52f, 134f); topRow.anchoredPosition = new Vector2(0f, -92f);

            // Left Card: Investigator Seal
            RectTransform rankCard = CaseUI.MakePanel(topRow, "RankCard", cardBg, false);
            rankCard.anchorMin = new Vector2(0f, 0f); rankCard.anchorMax = new Vector2(0.42f, 1f);
            rankCard.offsetMin = Vector2.zero; rankCard.offsetMax = new Vector2(-8f, 0f);
            Outline rkOl = rankCard.gameObject.AddComponent<Outline>();
            rkOl.effectColor = new Color(0.847f, 0.796f, 0.714f, 1f);
            rkOl.effectDistance = new Vector2(1f, -1f);
            RectTransform rkStripe = CaseUI.MakePanel(rankCard, "Stripe", burgundy, false);
            rkStripe.anchorMin = new Vector2(0f, 0f); rkStripe.anchorMax = new Vector2(0f, 1f);
            rkStripe.pivot = new Vector2(0f, 0.5f); rkStripe.sizeDelta = new Vector2(5f, 0f);

            RectTransform med = CaseUI.MakePanel(rankCard, "EndingMedallion", burgundy, false);
            med.anchorMin = med.anchorMax = new Vector2(0f, 0.5f); med.pivot = new Vector2(0f, 0.5f);
            med.sizeDelta = new Vector2(82f, 82f); med.anchoredPosition = new Vector2(20f, 0f);
            Outline mOl = med.gameObject.AddComponent<Outline>();
            mOl.effectColor = goldBrass;
            mOl.effectDistance = new Vector2(2f, -2f);
            closedEndBadgeText = CaseUI.MakeText(med, "<b>END A</b>", 11, goldGlow, TextAnchor.UpperCenter);
            RectTransform ceb = closedEndBadgeText.rectTransform;
            ceb.anchorMin = new Vector2(0f, 0.72f); ceb.anchorMax = new Vector2(1f, 0.96f); ceb.offsetMin = ceb.offsetMax = Vector2.zero;
            closedGradeBigText = CaseUI.MakeText(med, "<b>S</b>", 38, Color.white, TextAnchor.MiddleCenter);
            RectTransform cgb = closedGradeBigText.rectTransform;
            cgb.anchorMin = new Vector2(0f, 0.04f); cgb.anchorMax = new Vector2(1f, 0.78f); cgb.offsetMin = cgb.offsetMax = Vector2.zero;

            closedRankText = CaseUI.MakeText(rankCard, "<b>LEAD EVIDENCE ANALYST</b>", 12, burgundy, TextAnchor.UpperLeft);
            RectTransform crt = closedRankText.rectTransform;
            crt.anchorMin = new Vector2(0f, 0.68f); crt.anchorMax = new Vector2(1f, 0.90f);
            crt.offsetMin = new Vector2(118f, 0f); crt.offsetMax = new Vector2(-12f, 0f);

            closedScoreText = CaseUI.MakeText(rankCard, "<b>Report Score: 90 / 100</b>", 18, inkDark, TextAnchor.MiddleLeft);
            RectTransform cst = closedScoreText.rectTransform;
            cst.anchorMin = new Vector2(0f, 0.36f); cst.anchorMax = new Vector2(1f, 0.68f);
            cst.offsetMin = new Vector2(118f, 0f); cst.offsetMax = new Vector2(-12f, 0f);

            closedSummarySubText = CaseUI.MakeText(rankCard, "", 12, inkSubtle, TextAnchor.LowerLeft);
            RectTransform css = closedSummarySubText.rectTransform;
            css.anchorMin = new Vector2(0f, 0.12f); css.anchorMax = new Vector2(1f, 0.38f);
            css.offsetMin = new Vector2(118f, 0f); css.offsetMax = new Vector2(-12f, 0f);

            // Right Card: DHLI Profile Bars
            RectTransform dhliCard = CaseUI.MakePanel(topRow, "DhliCard", cardBg, false);
            dhliCard.anchorMin = new Vector2(0.42f, 0f); dhliCard.anchorMax = new Vector2(1f, 1f);
            dhliCard.offsetMin = new Vector2(8f, 0f); dhliCard.offsetMax = Vector2.zero;
            Outline dOl = dhliCard.gameObject.AddComponent<Outline>();
            dOl.effectColor = new Color(0.847f, 0.796f, 0.714f, 1f);
            dOl.effectDistance = new Vector2(1f, -1f);

            Text dhliHdr = CaseUI.MakeText(dhliCard, "<b>DHLI DIGITAL HEALTH LITERACY PROFILE</b>", 11, burgundy, TextAnchor.UpperLeft);
            RectTransform dhlH = dhliHdr.rectTransform;
            dhlH.anchorMin = new Vector2(0f, 1f); dhlH.anchorMax = new Vector2(0.68f, 1f); dhlH.pivot = new Vector2(0f, 1f);
            dhlH.sizeDelta = new Vector2(0f, 20f); dhlH.anchoredPosition = new Vector2(16f, -12f);

            closedModeText = CaseUI.MakeText(dhliCard, "<b>Balanced Investigator</b>", 11, new Color(0.110f, 0.369f, 0.290f, 1f), TextAnchor.UpperRight);
            RectTransform cmt = closedModeText.rectTransform;
            cmt.anchorMin = new Vector2(0.62f, 1f); cmt.anchorMax = new Vector2(1f, 1f); cmt.pivot = new Vector2(1f, 1f);
            cmt.sizeDelta = new Vector2(0f, 20f); cmt.anchoredPosition = new Vector2(-16f, -12f);

            RectTransform barRow = CaseUI.MakeEmpty(dhliCard, "DhliBars");
            barRow.anchorMin = new Vector2(0f, 0.34f); barRow.anchorMax = new Vector2(1f, 0.74f);
            barRow.offsetMin = new Vector2(16f, 0f); barRow.offsetMax = new Vector2(-16f, 0f);
            HorizontalLayoutGroup bHlg = CaseUI.AddHorizontal(barRow.gameObject, 16);
            bHlg.childControlHeight = true; bHlg.childForceExpandHeight = true;

            CreateDhliBar(barRow, "Reliability", burgundy,                           out dhliRelVal,  out dhliRelFill);
            CreateDhliBar(barRow, "Privacy",     new Color(0.102f, 0.271f, 0.400f, 1f), out dhliPrivVal, out dhliPrivFill);
            CreateDhliBar(barRow, "Navigation",  new Color(0.110f, 0.369f, 0.290f, 1f), out dhliNavVal,  out dhliNavFill);

            closedTipText = CaseUI.MakeText(dhliCard, "", 12, inkSubtle, TextAnchor.LowerLeft);
            RectTransform ctRt = closedTipText.rectTransform;
            ctRt.anchorMin = new Vector2(0f, 0f); ctRt.anchorMax = new Vector2(1f, 0.34f);
            ctRt.offsetMin = new Vector2(16f, 10f); ctRt.offsetMax = new Vector2(-16f, 0f);

            // 3) Middle Row: THE CITIZENS OF MEDORA — 5 Framed Portrait Epilogue Cards
            Text citHdr = CaseUI.MakeText(window, "<b>THE CITIZENS OF MEDORA  —  EPILOGUE</b>", 12, burgundy, TextAnchor.MiddleLeft);
            RectTransform chRt = citHdr.rectTransform;
            chRt.anchorMin = new Vector2(0f, 1f); chRt.anchorMax = new Vector2(1f, 1f); chRt.pivot = new Vector2(0.5f, 1f);
            chRt.sizeDelta = new Vector2(-52f, 22f); chRt.anchoredPosition = new Vector2(0f, -246f);

            RectTransform citRow = CaseUI.MakeEmpty(window, "CitizenCards");
            citRow.anchorMin = new Vector2(0f, 0f); citRow.anchorMax = new Vector2(1f, 1f);
            citRow.offsetMin = new Vector2(26f, 102f); citRow.offsetMax = new Vector2(-26f, -274f);
            HorizontalLayoutGroup cHlg = CaseUI.AddHorizontal(citRow.gameObject, 12);
            cHlg.childControlHeight = true; cHlg.childForceExpandHeight = true;

            closedCitizenCards.Clear();
            for (int i = 0; i < 5; i++)
            {
                closedCitizenCards.Add(CreateCitizenCard(citRow, cardBg, goldBrass, inkDark, inkSubtle));
            }

            // 4) Footer: Editorial Credits + Actions
            RectTransform footRule = CaseUI.MakePanel(window, "FooterRule", new Color(0.847f, 0.796f, 0.714f, 1f), false);
            footRule.anchorMin = new Vector2(0f, 0f); footRule.anchorMax = new Vector2(1f, 0f); footRule.pivot = new Vector2(0.5f, 0f);
            footRule.sizeDelta = new Vector2(-52f, 1.5f); footRule.anchoredPosition = new Vector2(0f, 84f);

            Text credits = CaseUI.MakeText(window,
                "<b>PoliMi eHealth Methods &amp; Applications 2026/27  ·  Group 12</b>\n" +
                "Persona lines generated offline with an LLM and reviewed by the team.  ·  All people, apps &amp; websites are fictional.  ·  <i>\"Don't believe anything yet.\"</i>",
                11, inkSubtle, TextAnchor.MiddleLeft);
            RectTransform credRt = credits.rectTransform;
            credRt.anchorMin = new Vector2(0f, 0f); credRt.anchorMax = new Vector2(0.66f, 0f); credRt.pivot = new Vector2(0f, 0f);
            credRt.sizeDelta = new Vector2(0f, 56f); credRt.anchoredPosition = new Vector2(26f, 16f);

            // Back to the title screen (new game or Choose a Day). "Stay in the office" left the player stuck with nothing to do.
            Button stayBtn = CaseUI.MakeButton(window, "Main menu", new Color(0.937f, 0.906f, 0.847f, 1f), inkDark, MainMenuOverlay.ReturnToTitle, 42f, 14);
            RectTransform stBtnRt = stayBtn.GetComponent<RectTransform>();
            stBtnRt.anchorMin = stBtnRt.anchorMax = new Vector2(1f, 0f); stBtnRt.pivot = new Vector2(1f, 0f);
            stBtnRt.sizeDelta = new Vector2(174f, 42f); stBtnRt.anchoredPosition = new Vector2(-206f, 22f);
            Outline sbOl = stayBtn.gameObject.AddComponent<Outline>();
            sbOl.effectColor = goldBrass;
            sbOl.effectDistance = new Vector2(1.5f, -1.5f);

            Button quitBtn = CaseUI.MakeButton(window, "Quit the game", new Color(0.110f, 0.369f, 0.290f, 1f), Color.white, QuitGame, 42f, 14);
            RectTransform qBtnRt = quitBtn.GetComponent<RectTransform>();
            qBtnRt.anchorMin = qBtnRt.anchorMax = new Vector2(1f, 0f); qBtnRt.pivot = new Vector2(1f, 0f);
            qBtnRt.sizeDelta = new Vector2(168f, 42f); qBtnRt.anchoredPosition = new Vector2(-26f, 22f);

            closedPanel.SetActive(false);
        }

        private static void CreateDhliBar(RectTransform parent, string domain, Color col, out Text valTxt, out RectTransform fillRt)
        {
            RectTransform box = CaseUI.MakeEmpty(parent, "Dhli_" + domain);
            CaseUI.SetLayout(box.gameObject, 44f, flexibleWidth: 1f);

            Text lbl = CaseUI.MakeText(box, $"<b>{domain}</b>", 12, new Color(0.16f, 0.12f, 0.13f, 1f), TextAnchor.UpperLeft);
            RectTransform lrt = lbl.rectTransform;
            lrt.anchorMin = new Vector2(0f, 0.45f); lrt.anchorMax = new Vector2(0.68f, 1f); lrt.offsetMin = lrt.offsetMax = Vector2.zero;

            valTxt = CaseUI.MakeText(box, "<b>0%</b>", 12, col, TextAnchor.UpperRight);
            RectTransform vrt = valTxt.rectTransform;
            vrt.anchorMin = new Vector2(0.60f, 0.45f); vrt.anchorMax = new Vector2(1f, 1f); vrt.offsetMin = vrt.offsetMax = Vector2.zero;

            RectTransform track = CaseUI.MakePanel(box, "Track", new Color(0.89f, 0.85f, 0.78f, 1f), false);
            track.anchorMin = new Vector2(0f, 0.14f); track.anchorMax = new Vector2(1f, 0.38f);
            track.offsetMin = track.offsetMax = Vector2.zero;

            fillRt = CaseUI.MakePanel(track, "Fill", col, false);
            fillRt.anchorMin = Vector2.zero; fillRt.anchorMax = new Vector2(0.5f, 1f);
            fillRt.offsetMin = fillRt.offsetMax = Vector2.zero;
        }

        private static CitizenCardRefs CreateCitizenCard(RectTransform parent, Color bg, Color goldBrass, Color inkDark, Color inkSubtle)
        {
            RectTransform card = CaseUI.MakePanel(parent, "CitizenCard", bg, false);
            CaseUI.SetLayout(card.gameObject, 240f, flexibleWidth: 1f);
            Outline ol = card.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0.847f, 0.796f, 0.714f, 1f);
            ol.effectDistance = new Vector2(1f, -1f);

            RectTransform topStripe = CaseUI.MakePanel(card, "TopStripe", new Color(0.110f, 0.369f, 0.290f, 1f), false);
            CaseUI.TopBand(topStripe, 4.5f);

            // Framed square portrait (top-left, never stretched)
            RectTransform pFrame = CaseUI.MakePanel(card, "PortraitFrame", goldBrass, false);
            pFrame.anchorMin = pFrame.anchorMax = new Vector2(0f, 1f); pFrame.pivot = new Vector2(0f, 1f);
            pFrame.sizeDelta = new Vector2(64f, 64f); pFrame.anchoredPosition = new Vector2(14f, -18f);

            GameObject pGo = new GameObject("Portrait", typeof(RectTransform));
            pGo.transform.SetParent(pFrame, false);
            RectTransform prt = pGo.GetComponent<RectTransform>();
            CaseUI.Fill(prt, 2f);
            RawImage pImg = pGo.AddComponent<RawImage>();
            pImg.color = new Color(0.92f, 0.88f, 0.82f, 1f);
            pImg.raycastTarget = false;

            // Status Pill (top-right: ✓ SAFE / ✕ RISK)
            RectTransform badge = CaseUI.MakePanel(card, "StatusBadge", new Color(0.110f, 0.369f, 0.290f, 1f), false);
            badge.anchorMin = badge.anchorMax = new Vector2(1f, 1f); badge.pivot = new Vector2(1f, 1f);
            badge.sizeDelta = new Vector2(68f, 22f); badge.anchoredPosition = new Vector2(-12f, -20f);
            Text bTxt = CaseUI.MakeText(badge, "<b>✓ SAFE</b>", 10, Color.white, TextAnchor.MiddleCenter);
            CaseUI.Fill(bTxt.rectTransform);

            // Citizen Name
            Text nameTxt = CaseUI.MakeText(card, "<b>Citizen</b>", 15, inkDark, TextAnchor.UpperLeft);
            RectTransform nrt = nameTxt.rectTransform;
            nrt.anchorMin = new Vector2(0f, 1f); nrt.anchorMax = new Vector2(1f, 1f); nrt.pivot = new Vector2(0.5f, 1f);
            nrt.sizeDelta = new Vector2(-28f, 24f); nrt.anchoredPosition = new Vector2(0f, -94f);

            // Epilogue Outcome Sentence
            Text bodyTxt = CaseUI.MakeText(card, "", 13, inkSubtle, TextAnchor.UpperLeft);
            RectTransform brt = bodyTxt.rectTransform;
            brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one;
            brt.offsetMin = new Vector2(14f, 14f); brt.offsetMax = new Vector2(-14f, -120f);

            return new CitizenCardRefs
            {
                TopStripe = topStripe.GetComponent<Image>(),
                Portrait = pImg,
                BadgeBg = badge.GetComponent<Image>(),
                BadgeText = bTxt,
                NameText = nameTxt,
                BodyText = bodyTxt
            };
        }
    }
}
