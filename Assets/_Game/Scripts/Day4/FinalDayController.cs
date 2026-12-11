using System;
using System.Collections;
using System.Text;
using HealthFiles.WP4;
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
    /// Integration (same pattern as WP4's SofiaCaseController):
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
        private SofiaCallPanel call;          // phone calls (4.2, 4.7)
        private FinalDayDialogBar bar;        // people in the room (Ferretti 4.1 / 4.3 / 4.7, Vito 4.5)
        private FinalDayStage3D stage;        // everything 3D (meeting room, doorway, screens, evening, walk out)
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
        private Text publishBody;
        private Text publishStats;
        private Text publishButtonLabel;
        private GameObject endingPanel;
        private Text endingTag;
        private Text endingHeadline;
        private Text endingBody;
        private Text endingScore;
        private RectTransform tickerRect;
        private Text tickerText;
        private GameObject closedPanel;
        private Text closedBody;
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

        private int vitoRound;
        private bool vitoMissedThisRound;
        private int vitoWrongThisRound;
        private int vitoFirstTry;
        private int vitoMistakes;
        private bool vitoDone;
        private bool vitoStarted;

        private bool doorwaySceneDone;   // 4.3: Ferretti has spoken from the doorway
        private bool doorwayPending;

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

            canvas = WP4UI.CreateCanvas("Day4_FinalDay_Canvas", 22);
            canvas.transform.SetParent(transform, false);

            BuildStrip();
            BuildActionBar();
            board = FinalBoardPanel.Create(canvas.transform);
            report = ReportSortPanel.Create(canvas.transform);
            BuildPublishPanel();
            BuildEndingPanel();
            BuildClosedPanel();
            call = SofiaCallPanel.Create(canvas.transform);
            bar = FinalDayDialogBar.Create(canvas.transform);
            stage = FinalDayStage3D.Ensure();
            stage.transform.SetParent(transform, false);
            BuildSplash();
            BuildToast();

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
            if (Instance == this) Instance = null;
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
            // Closes WP3's Day 0 / Day 1 overlays exactly like WP4's "Skip to Sofia" shortcut does.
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

            PersonalizationManager pm = PersonalizationManager.Instance;
            guided = pm != null && pm.GetAssignedModeLabel().StartsWith("Guided");
            CampaignStateManager.Instance?.SetActiveDay(4);
            FillMissingOutcomes();

            actionBar.SetActive(showActionBar && !hasOffice);
            board.Populate(guided);
            SetStep(Step.Briefing);

            var goals = new (string id, string label)[]
            {
                ("d4_calls",   "Take the morning calls: Luca, Daniel, Marta"),
                ("d4_board",   "Connect the week's evidence on the board: links A, B, C and D"),
                ("d4_report",  "Sort the 8 statements of the Case Zero report"),
                ("d4_vito",    "Answer Vito's last pitch with evidence"),
                ("d4_publish", "Publish the report before noon (Medora Live, 12:00)")
            };

            CampaignStateManager.Instance?.SetDayObjectives(4, goals);

            // Scene 4.1 starts at 08:55, before the clock runs.
            clockMinutes = StartMinutes - 5f;
            clockRunning = false;
            strip.SetActive(true);
            stage.PrepareDay();
            stage.PlaceInCorridor();

            // DAY CARD: DAY 4 · FRIDAY · THE CASE ZERO REPORT. "Noon. Medora is waiting."
            DayBriefingAndTvOverlay overlay = DayBriefingAndTvOverlay.Instance;
            if (overlay != null)
                overlay.ShowDayTitleCard(4, "Friday · The Case Zero Report", "Noon. Medora is waiting.", StartBriefing);
            else
                StartBriefing();
        }

        // ------------------------------------------------------------------ 4.1  morning briefing (Meeting Room 505)

        private void StartBriefing()
        {
            stage.PlayBriefingArrival(() =>
            {
                float rumor = CampaignStateManager.Instance != null ? CampaignStateManager.Instance.RumorMeter : 0f;
                stage.SetFerrettiTalking(true);
                bar.Show("Director Elena Ferretti  ·  Meeting Room 505  ·  08:55", "supervisor",
                    "<i>(Coffee in hand, for once standing still.)</i>\n" + FinalDayData.BriefingLine1);
                bar.SetFeedback($"Rumor Meter: {Mathf.RoundToInt(rumor)}%, what the week has earned so far.", new Color(1f, 0.75f, 0.45f, 1f));
                bar.AddChoice("Continue  →", () =>
                {
                    bar.Say(FinalDayData.BriefingLine2);
                    bar.ClearChoices();
                    bar.SetFeedback("Clock: 09:00 to 12:00. Medora Live goes on air at noon.", new Color(1f, 0.75f, 0.45f, 1f));
                    bar.AddChoice("To Room 504  →", () =>
                    {
                        bar.Hide();
                        clockMinutes = StartMinutes;
                        stage.ShowSubtitle("Clock: 09:00 → 12:00", 3.5f);
                        stage.PlayBriefingExit(StartMorning);
                    });
                });
            });
        }

        /// <summary>For MissionManager.HandleInteractableClicked: true when Day 4 handled the click.</summary>
        public bool TryHandleInteractable(string interactableId)
        {
            if (CurrentStep == Step.Complete && interactableId == "office_door")
            {
                // Case Zero is over: the door shows the closing file again instead of WP3's Day 1/2 door messages.
                closedPanel.SetActive(true);
                closedPanel.transform.SetAsLastSibling();
                return true;
            }
            if (!IsRunning) return false;
            // During a 3D scene, or while seated in Meeting Room 505, Room 504's objects are out of reach.
            if (stage.IsBusy || stage.InMeetingRoom || bar.IsOpen) return true;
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
                WP4Audio.StopRinging();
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

        /// <summary>
        /// The report, Vito and PUBLISH happen on the meeting-room screen (Room 505). In the office the computer only
        /// sends the player there; in the test scene without the office it opens them directly.
        /// </summary>
        public void HandleComputer()
        {
            if (BlockingPanelOpen()) return;
            switch (CurrentStep)
            {
                case Step.Report:
                case Step.VitoPitch:
                case Step.Publish:
                    if (stage.HasOffice && !stage.InMeetingRoom)
                    {
                        Toast("The report is written on the meeting-room screen. Over to Room 505.");
                        stage.PlayWalkToMeetingRoom(OpenMeetingRoomStep);
                    }
                    else
                    {
                        OpenMeetingRoomStep();
                    }
                    break;
                case Step.Board:
                    Toast("Nothing new to investigate today. The Evidence Board is waiting (key 6).");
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
            strip.SetActive(true);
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
                : "Luca still trusts the score more than his GP. The sponsored results won on Wednesday.", WP4UI.AccentOchre);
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
                ? "Now the Evidence Board (key 6). Click it and connect four days of evidence."
                : "Now the Evidence Board. Connect four days of evidence.", 5.5f);
        }

        // ------------------------------------------------------------------ 4.3  the board

        private void HandleConnectionCompleted(string key)
        {
            FinalDayData.Connection c = Array.Find(FinalDayData.Connections, x => x.Key == key);
            CampaignStateManager.Instance?.AddRumor(-3f, "Board connection " + key);
            if (c != null) PersonalizationManager.Instance?.RecordCorrectAction(c.Domain, 8);
            if (key == "D" && !doorwaySceneDone)
            {
                // "When D clicks into place, the camera pushes in on one word repeated on three cards: Clickora."
                // Then: FERRETTI (from the doorway). The board's Clickora reveal takes about 4.2 s.
                doorwayPending = true;
                StartCoroutine(AfterDelay(4.4f, () => FerrettiDoorwayScene(true)));
            }
        }

        private void HandleWrongLink(string reason)
        {
            CampaignStateManager.Instance?.AddRumor(2f, "Wrong board link");
            PersonalizationManager.Instance?.RecordMistake(DhliDomain.Reliability, 3);
        }

        /// <summary>
        /// Scene 4.3: Ferretti walks up the corridor and speaks from the Room 504 doorway.
        /// afterD = true right after connection D (the screenplay's line); false when the player stops the board without D.
        /// </summary>
        private void FerrettiDoorwayScene(bool afterD)
        {
            doorwayPending = false;
            doorwaySceneDone = true;
            if (board.IsOpen) board.Close();
            stage.PlayFerrettiAtDoorway(() =>
            {
                stage.SetFerrettiTalking(true);
                bool allDone = board.CompletedCount == FinalDayData.Connections.Length;
                string line = afterD
                    ? FinalDayData.FerrettiDoorway
                    : "Not every thread is tied. It will have to do: the clock is running.";
                string next = allDone || !afterD
                    ? "Now write it down. The meeting room screen is yours: eight statements, three piles."
                    : "Finish the board. Then the meeting room screen is yours.";
                bar.Show("Director Elena Ferretti  ·  from the doorway", "supervisor",
                         "<i>(Coffee in hand.)</i>\n" + line + "\n" + next);
                if (allDone || !afterD)
                {
                    bar.AddChoice("To the meeting room  →", () =>
                    {
                        bar.Hide();
                        stage.FerrettiLeavesDoorway(false);
                        GoToReport();
                    });
                }
                else
                {
                    bar.AddChoice("Back to the board  →", () =>
                    {
                        bar.Hide();
                        stage.FerrettiLeavesDoorway(true);
                        CameraViewpointController.Instance?.MoveToViewpoint("EvidenceBoard");
                        board.Open();
                    });
                }
            });
        }

        private void HandleBoardFinished()
        {
            if (doorwayPending) return; // the doorway scene is about to start and leads on to the report
            if (!doorwaySceneDone)
            {
                // The player moved on without connection D: Ferretti still comes to the doorway.
                FerrettiDoorwayScene(false);
                return;
            }
            GoToReport();
        }

        // ------------------------------------------------------------------ 4.4  the report (INT. MEETING ROOM)

        private void GoToReport()
        {
            if (CurrentStep != Step.Board) return;
            if (board.CompletedCount == FinalDayData.Connections.Length) CampaignStateManager.Instance?.CompleteObjective("d4_board");
            SetStep(Step.Report);
            stage.PlayWalkToMeetingRoom(OpenMeetingRoomStep);
        }

        /// <summary>Seated in Meeting Room 505: opens what the current step needs on the meeting-room screen.</summary>
        private void OpenMeetingRoomStep()
        {
            switch (CurrentStep)
            {
                case Step.Report:
                    stage.ScreenReportDraft();
                    report.Show(guided);
                    break;
                case Step.VitoPitch:
                    StartVitoPitch();
                    break;
                case Step.Publish:
                    ShowPublishPanel();
                    break;
            }
        }

        /// <summary>If the player closes a meeting-room panel, a small bar offers to open it again (no desk to click here).</summary>
        private void UpdateMeetingRoomPrompt()
        {
            if (!stage.InMeetingRoom || stage.IsBusy || bar.IsOpen || BlockingPanelOpen()) return;
            if (CurrentStep == Step.Report && !report.Submitted)
            {
                bar.Show("Meeting Room 505  ·  the screen", "", "The draft is on the screen: eight statements, three piles.");
                bar.AddChoice("Open the report  →", () => { bar.Hide(); report.Show(guided); });
            }
            else if (CurrentStep == Step.Publish)
            {
                bar.Show("Meeting Room 505  ·  the screen", "", "The statement is ready. Medora Live goes on air at 12:00.");
                bar.AddChoice("Read it and PUBLISH  →", () => { bar.Hide(); ShowPublishPanel(); }, WP4UI.AccentBurgundy, WP4UI.PaperWhite);
            }
        }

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
            stage.ScreenReportDraft($"Draft checked: {correct} / {FinalDayData.Statements.Length} in the right pile.");
            SetStep(Step.VitoPitch);
        }

        // ------------------------------------------------------------------ 4.5  Vito's last pitch (the meeting-room screen)

        private void StartVitoPitch()
        {
            if (vitoDone)
            {
                ShowPublishPanel();
                return;
            }
            if (CurrentStep != Step.VitoPitch || vitoStarted) return;
            vitoStarted = true;
            vitoRound = 0;
            vitoFirstTry = 0;
            vitoMistakes = 0;
            // "The meeting-room screen flickers. Vito fills it, wearing a tiny tie."
            stage.PlayVitoFlickerOn(ClaimHeadline(0), () =>
            {
                if (!stage.HasOffice) ShowSplash("* the screen flickers *", new Color(0.12f, 0.10f, 0.30f, 0.9f), 1.1f);
                bar.Show("Vito  ·  on the meeting-room screen, wearing a tiny tie", "Avatars/vito",
                         FinalDayData.VitoIntro + "\n<b>Claim 1 of 3:</b> " + FinalDayData.VitoRounds[0].Claim);
                BeginVitoRound();
            });
        }

        /// <summary>The short claim shown big on the screen: "Loved by millions!", "Approved by experts!", "Totally private!".</summary>
        private static string ClaimHeadline(int round)
        {
            string claim = FinalDayData.VitoRounds[round].Claim;
            int end = claim.IndexOf('!');
            return end > 0 ? claim.Substring(0, end + 1) : claim;
        }

        private void BeginVitoRound()
        {
            vitoMissedThisRound = false;
            vitoWrongThisRound = 0;
            stage.ScreenVitoClaim(ClaimHeadline(vitoRound));
            bar.ClearChoices();
            bar.SetFeedback("Pick the card that answers this claim. Scroll the cards with the mouse wheel.", new Color(1f, 0.75f, 0.45f, 1f));
            bar.AddEvidenceChoices(PresentToVito);
        }

        private void PresentToVito(string evidenceId)
        {
            FinalDayData.VitoRound r = FinalDayData.VitoRounds[vitoRound];

            if (evidenceId == r.Correct)
            {
                if (!vitoMissedThisRound) vitoFirstTry++;
                PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Reliability, 6);
                CampaignStateManager.Instance?.AddRumor(-3f, "Vito answered");
                ShowSplash("OBJECTION!", new Color(0.49f, 0.15f, 0.16f, 0.88f), 1.1f);
                stage.ScreenObjection();
                SoundManager.Instance?.Play("objection_sting", 0.7f);
                bar.Say("<b>YOU:</b> " + r.Objection + "\n<b>VITO:</b> " + r.Reaction);
                bar.ClearChoices();
                bar.SetFeedback("", Color.white);
                bool last = vitoRound >= FinalDayData.VitoRounds.Length - 1;
                bar.AddChoice(last ? "Continue  →" : "Next claim  →", () =>
                {
                    if (last)
                    {
                        FinishVito();
                        return;
                    }
                    vitoRound++;
                    bar.Say($"<b>Claim {vitoRound + 1} of 3:</b> " + FinalDayData.VitoRounds[vitoRound].Claim);
                    BeginVitoRound();
                });
                return;
            }

            vitoMissedThisRound = true;
            vitoWrongThisRound++;
            vitoMistakes++;
            CampaignStateManager.Instance?.AddRumor(3f, "Wrong answer to Vito");
            PersonalizationManager.Instance?.RecordMistake(DhliDomain.Reliability, 4);
            SoundManager.Instance?.Play("wrong_buzz", 0.6f);

            string reply = evidenceId == r.NearMissId
                ? r.NearMissReply
                : "See? You've got nothing! (That card doesn't answer this claim. Read what Vito is actually saying.)";
            string hint = "";
            if (guided || vitoWrongThisRound >= 2)
            {
                EvidenceItem def = EvidenceManager.Instance != null ? EvidenceManager.Instance.GetDefinition(r.Correct) : null;
                if (def != null && vitoWrongThisRound >= (guided ? 1 : 2)) hint = $"  Hint: look for \"{def.title}\".";
            }
            EvidenceItem picked = EvidenceManager.Instance != null ? EvidenceManager.Instance.GetDefinition(evidenceId) : null;
            string pickedLine = picked != null ? $"You presented \"{picked.title}\" (wrong try {vitoWrongThisRound}).  " : "";
            bar.SetFeedback(pickedLine + "VITO: " + reply + hint, new Color(1f, 0.55f, 0.50f, 1f));
        }

        private void FinishVito()
        {
            vitoDone = true;
            CampaignStateManager.Instance?.CompleteObjective("d4_vito");
            bar.Say("<b>VITO:</b> " + FinalDayData.VitoOutro);
            bar.ClearChoices();
            bar.SetFeedback($"Vito answered: {vitoFirstTry} of 3 claims at the first try.", new Color(0.55f, 0.90f, 0.70f, 1f));
            bar.AddChoice("…", () =>
            {
                bar.Hide();
                // "The screen goes dark."
                stage.PlayScreenGoesDark(() =>
                {
                    SetStep(Step.Publish);
                    stage.ScreenStatement(ScreenStatementText());
                    ShowPublishPanel();
                });
            }, new Color(0.25f, 0.22f, 0.30f, 1f), Color.white);
        }

        // ------------------------------------------------------------------ 4.6  publish and endings

        private void ShowPublishPanel()
        {
            if (CurrentStep != Step.Publish) return;
            publishBody.text = BuildStatementText();
            RefreshPublishStats();
            publishPanel.SetActive(true);
            publishPanel.transform.SetAsLastSibling();
            SoundManager.Instance?.Play("paper_rustle", 0.6f);
        }

        private string BuildStatementText()
        {
            var facts = new StringBuilder();
            var unsupported = new StringBuilder();
            var open = new StringBuilder();
            FinalDayData.Pile[] choices = report.Choices;
            for (int i = 0; i < FinalDayData.Statements.Length; i++)
            {
                string line = "  ·  " + FinalDayData.Statements[i].Text + "\n";
                switch (choices[i])
                {
                    case FinalDayData.Pile.VerifiedFact: facts.Append(line); break;
                    case FinalDayData.Pile.UnsupportedClaim: unsupported.Append(line); break;
                    case FinalDayData.Pile.StillOpen: open.Append(line); break;
                }
            }

            var sb = new StringBuilder();
            sb.AppendLine("<b>MDHA STATEMENT ON VITAPULSE  ·  ROOM 504  ·  FRIDAY</b>\n");
            sb.AppendLine("<b><color=#1F5E48>WHAT WE CAN PROVE</color></b>");
            sb.Append(facts.Length > 0 ? facts.ToString() : "  ·  (nothing)\n");
            sb.AppendLine("<b><color=#8C1D24>WHAT IS NOT SUPPORTED</color></b>");
            sb.Append(unsupported.Length > 0 ? unsupported.ToString() : "  ·  (nothing)\n");
            sb.AppendLine("<b><color=#94631F>WHAT IS STILL OPEN</color></b>");
            sb.Append(open.Length > 0 ? open.ToString() : "  ·  (nothing)\n");
            if (board.IsComplete("D"))
                sb.AppendLine("\n<b>WHO PROFITS</b>\n  ·  One agency, Clickora Media, ran the paid hype for VitaPulse and earns from the fear through NovaSleep's SAFE20 programme.");
            return sb.ToString().TrimEnd();
        }

        private void RefreshPublishStats()
        {
            if (publishStats == null) return;
            float rumor = CampaignStateManager.Instance != null ? CampaignStateManager.Instance.RumorMeter : 0f;
            string clock = inOvertime ? $"<color=#8C1D24><b>{ClockText} (on air without us!)</b></color>" : $"<b>{ClockText}</b> (on air at 12:00)";
            publishStats.text =
                $"Board: <b>{board.CompletedCount} / 4</b> connections  ·  Report: <b>{report.CorrectCount} / 8</b>  ·  " +
                $"Vito: <b>{vitoFirstTry} / 3</b>  ·  Rumor Meter: <b>{Mathf.RoundToInt(rumor)}%</b>  ·  Clock: {clock}";
        }

        private void Publish()
        {
            if (CurrentStep != Step.Publish) return;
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
            SoundManager.Instance?.Play("objection_sting", 0.5f);
            FillEndingTexts();
            // Medora Live first plays on the meeting-room screen, then the full broadcast and the score.
            stage.PlayMedoraLive(endingTag.text, endingHeadline.text, tickerText.text, ShowEndingPanel);
            OnReportPublished?.Invoke(Ending);
        }

        private void ComputeEnding()
        {
            boardScore = Mathf.Max(0, board.CompletedCount * 10 - board.WrongLinks * 2);
            sortScore = report.CorrectCount * 5;
            vitoScore = Mathf.RoundToInt(vitoFirstTry * 20f / 3f);
            totalScore = boardScore + sortScore + vitoScore;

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

        /// <summary>The statement for the meeting-room screen (dark background: lighter pile colours).</summary>
        private string ScreenStatementText()
        {
            return BuildStatementText().Replace("#1F5E48", "#7EE2B8").Replace("#8C1D24", "#FF8A80").Replace("#94631F", "#FFD180")
                                       .Replace("<b>MDHA STATEMENT ON VITAPULSE  ·  ROOM 504  ·  FRIDAY</b>\n", "");
        }

        private void FillEndingTexts()
        {
            string toneLine = report.PanicTone && report.AdvertTone ? "The report reads like panic and like an advert at the same time."
                            : report.PanicTone ? "The report reads like panic: it files a scary rumour as a fact."
                            : report.AdvertTone ? "The report reads like an advert: it files VitaPulse's own marketing as a fact."
                            : "Too much is missing or misplaced to calm anyone down.";
            switch (Ending)
            {
                case 'A':
                    endingTag.text = "ENDING A  ·  MEDORA CALMS DOWN";
                    endingHeadline.text = "MDHA: \"What we can prove, what we can't, and what's still open.\"";
                    endingBody.text = "Medora Live reads the report word for word. #VitaPulse stops trending.\n\n" +
                                      "The MDHA formally asks VitaPulse S.r.l. to name its third-party partners, and opens a file on Clickora Media.";
                    tickerText.text = "MDHA ASKS VITAPULSE TO NAME ITS PARTNERS   ·   #VITAPULSE NO LONGER TRENDING   ·   CLICKORA MEDIA UNDER REVIEW   ·   SLEEP SCORE IS NOT A DIAGNOSIS, SAYS MDHA   ·   ";
                    break;
                case 'B':
                    endingTag.text = "ENDING B  ·  MEDORA HALF-LISTENS";
                    endingHeadline.text = "MDHA publishes its VitaPulse report";
                    endingBody.text = "The report airs, but the host keeps asking: \"So is it dangerous or not?\"\n\n" +
                                      "Half of Medora hears the facts. The other half hears what it already believed.";
                    tickerText.text = "SO IS VITAPULSE DANGEROUS OR NOT?   ·   MDHA: 'SOME CLAIMS UNSUPPORTED'   ·   #VITAPULSE STILL TRENDING   ·   ";
                    break;
                default:
                    endingTag.text = "ENDING C  ·  THE RUMOUR GOES ON";
                    endingHeadline.text = "Two stories, one city, no answer";
                    endingBody.text = toneLine + "\n\nThe ticker keeps running two opposite headlines at once.";
                    tickerText.text = "BREAKING: VITAPULSE SELLS YOUR RECORDS!   ·   BREAKING: HOSPITAL APPROVES VITAPULSE!   ·   BREAKING: VITAPULSE SELLS YOUR RECORDS!   ·   BREAKING: HOSPITAL APPROVES VITAPULSE!   ·   ";
                    break;
            }

            float rumor = CampaignStateManager.Instance != null ? CampaignStateManager.Instance.RumorMeter : 0f;
            string published = inOvertime
                ? $"<color=#FF8A80>published {FormatClock(publishedAtMinutes)}, after the noon deadline</color>"
                : $"published {FormatClock(publishedAtMinutes)}, before noon";
            endingScore.text =
                $"Board {boardScore}/40  ·  Report {sortScore}/40  ·  Vito {vitoScore}/20  ·  <b>Total {totalScore}/100</b>  ·  " +
                $"Rumor Meter {Mathf.RoundToInt(rumor)}%  ·  {published}  ·  <b>Day grade {dayGrade}</b>";
        }

        private void ShowEndingPanel()
        {
            tickerRect.anchoredPosition = new Vector2(0f, 0f);
            endingPanel.SetActive(true);
            endingPanel.transform.SetAsLastSibling();
        }

        // ------------------------------------------------------------------ 4.7  epilogue

        /// <summary>INT. ROOM 504 - EVENING. The office empties (3D), then the phone rings twice more.</summary>
        private void StartEpilogue()
        {
            endingPanel.SetActive(false);
            SetStep(Step.Epilogue);
            strip.SetActive(false);
            if (stage.HasOffice)
            {
                stage.PlayEvening(() => RingAfter(1.2f, AnswerAlexEpilogue, "The phone rings."));
            }
            else
            {
                OfficeAtmosphereController.Instance?.SetOfficeCeilingLights(true, true);
                RingAfter(1.5f, AnswerAlexEpilogue, "Evening. The office empties. The phone rings.");
            }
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
            // Ferretti comes to the doorway one last time.
            stage.PlayFerrettiAtDoorway(() =>
            {
                stage.SetFerrettiTalking(true);
                bar.Show("Director Elena Ferretti  ·  Room 504, evening", "supervisor", opener + "\n" + FinalDayData.FerrettiClosing.Replace("\n\n", " "));
                bar.AddChoice("Walk out through the door  →", WalkOut);
            });
        }

        /// <summary>"The player walks out. The hallway TV, for the first time all week, shows the weather. FADE OUT. CREDITS."</summary>
        private void WalkOut()
        {
            bar.Hide();
            stage.FerrettiStepAside();
            StartCoroutine(AfterDelay(1.2f, () =>
                stage.PlayWalkOut(
                    () => stage.ShowSubtitle("The hallway TV, for the first time all week, shows the weather.", 5f),
                    () => stage.PlayCredits(FinalDayData.Credits, ShowClosed))));
        }

        private void ShowClosed()
        {
            SetStep(Step.Complete);
            PersonalizationManager pm = PersonalizationManager.Instance;
            int evCount = EvidenceManager.Instance != null ? EvidenceManager.Instance.CollectedEvidence.Count : 0;
            string rank = pm != null ? pm.GetInvestigatorRank(evCount) : "";
            var sb = new StringBuilder();
            sb.AppendLine("<size=13>HALLWAY TV, FOR THE FIRST TIME ALL WEEK:  <b>MEDORA WEATHER  ·  Rain clearing tonight. Sunny on Saturday.</b></size>\n");
            sb.AppendLine($"<b>Ending {Ending}</b>   ·   Day 4 grade <b>{dayGrade}</b>   ·   Report score <b>{totalScore}/100</b>   ·   Evidence collected: <b>{evCount}</b>");
            if (pm != null)
            {
                sb.AppendLine($"DHLI  ·  Reliability {pm.reliabilityScore}  ·  Privacy {pm.privacyScore}  ·  Navigation {pm.navigationScore}  ({pm.GetAssignedModeLabel()})");
                if (!string.IsNullOrEmpty(rank)) sb.AppendLine($"Investigator rank: <b>{rank}</b>");
                sb.AppendLine($"<i>Practise next: {pm.GetWeakestDomain()}. {pm.GetAdaptiveHint(pm.GetWeakestDomain())}</i>");
            }
            sb.AppendLine();
            sb.AppendLine("<b>THE CITIZENS OF MEDORA</b>");
            sb.AppendLine(CitizenLine("Alex Moretti", alexGood, "asks the right question now: who are the partners?", "still thinks every report is a pitch."));
            sb.AppendLine(CitizenLine("Sofia Romano", sofiaGood, "checks who is behind the views before she shares.", "still shares first and reads later."));
            sb.AppendLine(CitizenLine("Daniel Conti", Outcome("daniel"), "knows the three checks by heart.", "still feels lost on official portals."));
            sb.AppendLine(CitizenLine("Luca Ferri", Outcome("luca"), "booked his GP instead of the Premium plan.", "still checks his sleep score every hour."));
            string marta = CampaignStateManager.Instance != null ? CampaignStateManager.Instance.MartaReplyChoice : "";
            sb.AppendLine(marta == "C"
                ? "  <color=#8C1D24>✕</color>  <b>Marta Bianchi</b> stopped listening after Thursday. She did not call."
                : CitizenLine("Marta Bianchi", marta != "A", "teaches her family to check before they forward.", "deleted the message, but the family still believes it."));
            sb.AppendLine();
            sb.Append("<size=12>THE HEALTH FILES: CASE ZERO  ·  PoliMi eHealth Methods & Applications 2026/27  ·  Group 12\n" +
                      "Persona lines generated offline with an LLM (WP1) and reviewed by the team.  ·  \"Don't believe anything yet.\"</size>");
            closedBody.text = sb.ToString();

            closedPanel.SetActive(true);
            closedPanel.transform.SetAsLastSibling();
            SoundManager.Instance?.Play("evidence_unlock", 0.7f);

            MissionManager mm = MissionManager.Instance;
            if (mm != null)
            {
                mm.SetState(MissionState.CaseClosed);
                mm.NotifyStatus("CASE ZERO CLOSED. Case One arrives Monday.");
            }
            stage.KeepEvening(); // the state change above resets the office light to morning
            OfficeNpcActivityCoordinator.MeetingRoomReserved = false;
            OnCaseZeroClosed?.Invoke();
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
            UpdateMeetingRoomPrompt();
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
        }

        private bool ClockPaused()
        {
            if (call.IsOpen || bar.IsOpen || stage.IsBusy || splash.activeSelf || endingPanel.activeSelf || closedPanel.activeSelf) return true;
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
            float scale = focusLeft > 0f ? FocusMultiplier : 1f;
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
            // WP4's ring sound is the fallback.
            if (pendingCall == null || hasOffice) return;
            if (WP4Audio.Instance != null)
            {
                WP4Audio.StartRinging();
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

        /// <summary>Writes the Day 4 step into the office HUD's objective pill (same approach as WP4).</summary>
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
            const string tag = "<color=#FFD54F>[DAY 4 · {0}/6]</color>  ";
            switch (CurrentStep)
            {
                case Step.Briefing: return string.Format(tag, 1) + "Meeting Room 505: morning briefing with Director Ferretti";
                case Step.Calls: return string.Format(tag, 1) + (pendingCall != null ? "Answer the ringing Desk Phone" : "Wait for the next call");
                case Step.Board: return string.Format(tag, 2) + "Click the Evidence Board (key 6) → connect A, B, C, D";
                case Step.Report: return string.Format(tag, 3) + "Meeting Room 505 screen → sort the 8 report statements";
                case Step.VitoPitch: return string.Format(tag, 4) + "Meeting Room 505 screen → answer Vito's last pitch";
                case Step.Publish: return string.Format(tag, 5) + "Meeting Room 505 screen → PUBLISH before noon";
                case Step.Ending: return string.Format(tag, 6) + "Medora Live is on air";
                case Step.Epilogue: return string.Format(tag, 6) + (pendingCall != null ? "Evening: answer the Desk Phone" : "Evening in Room 504");
                default: return null;
            }
        }

        // ------------------------------------------------------------------ helpers

        public string ClockText => FormatClock(clockMinutes);
        public bool IsClockRunning => clockRunning;
        public bool IsClockPausedNow => clockRunning && ClockPaused();
        public bool IsInOvertime => inOvertime;
        public bool IsFocusActive => focusLeft > 0f;

        /// <summary>
        /// For the 3D office monitor: true while Day 4 owns the computer (its clock replaces the Day 1 shift clock).
        /// </summary>
        public static bool TryGetMonitorState(out string clock, out string header, out string line, out Color accent)
        {
            FinalDayController d = Instance;
            clock = header = line = null;
            accent = Color.white;
            if (d == null || d.CurrentStep == Step.NotStarted) return false;

            clock = d.ClockText;
            string objective = d.PillObjective();
            if (d.inOvertime)
            {
                accent = new Color(0.88f, 0.22f, 0.24f, 1f);
                header = "MEDORA LIVE IS ON AIR: PUBLISH NOW";
            }
            else if (d.focusLeft > 0f)
            {
                accent = new Color(0.26f, 0.78f, 0.96f, 1f);
                header = $"FOCUS ({Mathf.CeilToInt(d.focusLeft)} s)  ·  deadline 12:00";
            }
            else
            {
                accent = new Color(0.32f, 0.68f, 0.90f, 0.92f);
                header = d.clockRunning ? "Case Zero report  ·  deadline 12:00" : "Day 4  ·  Friday";
            }
            if (d.clockRunning && d.ClockPaused()) header += "  (paused)";
            line = "<b>DAY 4  ·  CASE ZERO REPORT</b>\n" +
                   (string.IsNullOrEmpty(objective) ? "Room 504" : System.Text.RegularExpressions.Regex.Replace(objective, "<.*?>", ""));
            return true;
        }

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
        /// Sofia's case (WP4) keeps its result in its own shift grade. If nobody wrote her outcome into the campaign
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
            return call.IsOpen || bar.IsOpen || stage.IsBusy || board.IsOpen || report.IsOpen || publishPanel.activeSelf || endingPanel.activeSelf ||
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
            RectTransform s = WP4UI.MakePanel(canvas.transform, "Day4Strip", new Color(0.06f, 0.08f, 0.11f, 0.92f), false);
            s.anchorMin = s.anchorMax = new Vector2(0.5f, 1f);
            s.pivot = new Vector2(0.5f, 1f);
            s.sizeDelta = new Vector2(900f, 44f);
            s.anchoredPosition = new Vector2(0f, -64f);
            strip = s.gameObject;

            stripText = WP4UI.MakeText(s, "", 15, WP4UI.PaperWhite, TextAnchor.MiddleLeft);
            RectTransform st = stripText.rectTransform;
            st.anchorMin = Vector2.zero;
            st.anchorMax = new Vector2(0.80f, 1f);
            st.offsetMin = new Vector2(14f, 0f);
            st.offsetMax = Vector2.zero;

            takeawayButton = WP4UI.MakeButton(s, "Takeaway cup", WP4UI.AccentOchre, WP4UI.PaperWhite, () => DrinkCoffee(true), 32f, 13);
            RectTransform tb = takeawayButton.GetComponent<RectTransform>();
            tb.anchorMin = new Vector2(0.81f, 0.12f);
            tb.anchorMax = new Vector2(0.99f, 0.88f);
            tb.offsetMin = tb.offsetMax = Vector2.zero;
            takeawayLabel = takeawayButton.GetComponentInChildren<Text>();
            takeawayButton.gameObject.SetActive(false);
        }

        private void BuildActionBar()
        {
            RectTransform bar = WP4UI.MakePanel(canvas.transform, "Day4Bar", new Color(0.08f, 0.10f, 0.14f, 0.9f));
            bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.sizeDelta = new Vector2(980f, 96f);
            bar.anchoredPosition = new Vector2(0f, 14f);
            actionBar = bar.gameObject;

            actionObjective = WP4UI.MakeText(bar, "", 15, WP4UI.PaperWhite, TextAnchor.MiddleLeft);
            RectTransform ot = actionObjective.rectTransform;
            ot.anchorMin = new Vector2(0f, 0.5f);
            ot.anchorMax = new Vector2(1f, 1f);
            ot.offsetMin = new Vector2(16f, 0f);
            ot.offsetMax = new Vector2(-16f, -4f);

            RectTransform buttons = WP4UI.MakeEmpty(bar, "Buttons");
            buttons.anchorMin = new Vector2(0f, 0f);
            buttons.anchorMax = new Vector2(1f, 0.5f);
            buttons.offsetMin = new Vector2(16f, 10f);
            buttons.offsetMax = new Vector2(-16f, -2f);
            WP4UI.AddHorizontal(buttons.gameObject, 10);
            WP4UI.MakeButton(buttons, "Desk phone", WP4UI.AccentBurgundy, WP4UI.PaperWhite, HandlePhone, 34f);
            WP4UI.MakeButton(buttons, "Evidence board", new Color(0.45f, 0.30f, 0.18f, 1f), WP4UI.PaperWhite, HandleBoard, 34f);
            WP4UI.MakeButton(buttons, "Computer (report)", WP4UI.AccentSage, WP4UI.PaperWhite, HandleComputer, 34f);
            WP4UI.MakeButton(buttons, "Coffee (Focus)", WP4UI.AccentOchre, WP4UI.PaperWhite, () => DrinkCoffee(), 34f);
        }

        private void BuildToast()
        {
            toastText = WP4UI.MakeText(canvas.transform, "", 15, new Color(1f, 0.92f, 0.7f, 1f), TextAnchor.MiddleCenter);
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
            RectTransform s = WP4UI.MakePanel(canvas.transform, "Day4Splash", new Color(0.49f, 0.15f, 0.16f, 0.88f), false);
            WP4UI.Center(s, new Vector2(1400f, 200f));
            s.localRotation = Quaternion.Euler(0f, 0f, -6f);
            splashText = WP4UI.MakeText(s, "OBJECTION!", 84, Color.white, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            WP4UI.Fill(splashText.rectTransform);
            splashText.gameObject.AddComponent<Outline>().effectColor = Color.black;
            splash = s.gameObject;
            splash.SetActive(false);
        }

        private void BuildPublishPanel()
        {
            RectTransform dim = WP4UI.MakePanel(canvas.transform, "Day4_PublishPanel", new Color(0f, 0f, 0f, 0.7f));
            WP4UI.Fill(dim);
            publishPanel = dim.gameObject;

            RectTransform window = WP4UI.MakePanel(dim, "Window", WP4UI.PaperBase);
            WP4UI.Center(window, new Vector2(900f, 640f));

            RectTransform header = WP4UI.MakePanel(window, "Header", WP4UI.AccentBurgundy, false);
            WP4UI.TopBand(header, 42f);
            Text h = WP4UI.MakeText(header, "<b>MEDORA LIVE  ·  STATEMENT DUE AT 12:00</b>   ·   Read it once more, then publish.",
                15, WP4UI.PaperWhite, TextAnchor.MiddleLeft);
            WP4UI.Fill(h.rectTransform, 12f);

            publishBody = WP4UI.MakeText(window, "", 14, WP4UI.InkPrimary);
            RectTransform pb = publishBody.rectTransform;
            pb.anchorMin = Vector2.zero;
            pb.anchorMax = Vector2.one;
            pb.offsetMin = new Vector2(28f, 150f);
            pb.offsetMax = new Vector2(-28f, -56f);

            publishStats = WP4UI.MakeText(window, "", 13, WP4UI.InkMuted, TextAnchor.MiddleCenter);
            RectTransform ps = publishStats.rectTransform;
            ps.anchorMin = new Vector2(0f, 0f);
            ps.anchorMax = new Vector2(1f, 0f);
            ps.pivot = new Vector2(0.5f, 0f);
            ps.sizeDelta = new Vector2(-40f, 44f);
            ps.anchoredPosition = new Vector2(0f, 92f);

            Button publish = WP4UI.MakeButton(window, "PUBLISH", WP4UI.AccentBurgundy, WP4UI.PaperWhite, Publish, 60f, 28);
            RectTransform pr = publish.GetComponent<RectTransform>();
            pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0f);
            pr.pivot = new Vector2(0.5f, 0f);
            pr.sizeDelta = new Vector2(360f, 60f);
            pr.anchoredPosition = new Vector2(0f, 22f);
            publishButtonLabel = publish.GetComponentInChildren<Text>();
            publishButtonLabel.fontStyle = FontStyle.Bold;

            publishPanel.SetActive(false);
        }

        private void BuildEndingPanel()
        {
            RectTransform dim = WP4UI.MakePanel(canvas.transform, "Day4_EndingPanel", new Color(0f, 0f, 0f, 0.92f));
            WP4UI.Fill(dim);
            endingPanel = dim.gameObject;

            // TV set
            RectTransform tv = WP4UI.MakePanel(dim, "TV", new Color(0.05f, 0.05f, 0.06f, 1f));
            WP4UI.Center(tv, new Vector2(1060f, 600f), new Vector2(0f, 20f));
            RectTransform screen = WP4UI.MakePanel(tv, "Screen", new Color(0.09f, 0.12f, 0.20f, 1f));
            WP4UI.Fill(screen, 18f);
            screen.gameObject.AddComponent<RectMask2D>();

            RectTransform logo = WP4UI.MakePanel(screen, "Logo", new Color(0.78f, 0.10f, 0.12f, 1f), false);
            logo.anchorMin = logo.anchorMax = new Vector2(0f, 1f);
            logo.pivot = new Vector2(0f, 1f);
            logo.sizeDelta = new Vector2(300f, 40f);
            logo.anchoredPosition = new Vector2(24f, -22f);
            Text lt = WP4UI.MakeText(logo, "<b>MEDORA LIVE</b>  ·  12:00  ·  LIVE", 17, Color.white, TextAnchor.MiddleCenter);
            WP4UI.Fill(lt.rectTransform);

            endingTag = WP4UI.MakeText(screen, "", 15, new Color(1f, 0.82f, 0.36f, 1f), TextAnchor.UpperRight, FontStyle.Bold);
            RectTransform et = endingTag.rectTransform;
            et.anchorMin = new Vector2(0.4f, 1f);
            et.anchorMax = new Vector2(1f, 1f);
            et.pivot = new Vector2(1f, 1f);
            et.sizeDelta = new Vector2(0f, 30f);
            et.anchoredPosition = new Vector2(-24f, -30f);

            endingHeadline = WP4UI.MakeText(screen, "", 30, Color.white, TextAnchor.UpperLeft, FontStyle.Bold);
            RectTransform eh = endingHeadline.rectTransform;
            eh.anchorMin = new Vector2(0f, 1f);
            eh.anchorMax = new Vector2(1f, 1f);
            eh.pivot = new Vector2(0.5f, 1f);
            eh.offsetMin = new Vector2(28f, -190f);
            eh.offsetMax = new Vector2(-28f, -84f);

            endingBody = WP4UI.MakeText(screen, "", 18, new Color(0.88f, 0.90f, 0.95f, 1f));
            RectTransform eb = endingBody.rectTransform;
            eb.anchorMin = new Vector2(0f, 0f);
            eb.anchorMax = new Vector2(1f, 1f);
            eb.offsetMin = new Vector2(28f, 150f);
            eb.offsetMax = new Vector2(-28f, -200f);

            endingScore = WP4UI.MakeText(screen, "", 13, new Color(0.75f, 0.80f, 0.88f, 1f), TextAnchor.MiddleCenter);
            RectTransform es = endingScore.rectTransform;
            es.anchorMin = new Vector2(0f, 0f);
            es.anchorMax = new Vector2(1f, 0f);
            es.pivot = new Vector2(0.5f, 0f);
            es.sizeDelta = new Vector2(-40f, 44f);
            es.anchoredPosition = new Vector2(0f, 96f);

            // Ticker band
            RectTransform band = WP4UI.MakePanel(screen, "TickerBand", new Color(0.78f, 0.10f, 0.12f, 1f), false);
            WP4UI.BottomBand(band, 40f, 36f);
            band.gameObject.AddComponent<RectMask2D>();
            tickerRect = WP4UI.MakeEmpty(band, "Ticker");
            tickerRect.anchorMin = tickerRect.anchorMax = new Vector2(0f, 0.5f);
            tickerRect.pivot = new Vector2(0f, 0.5f);
            tickerRect.sizeDelta = new Vector2(2400f, 40f);
            tickerText = WP4UI.MakeText(tickerRect, "", 17, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            WP4UI.Fill(tickerText.rectTransform);
            tickerText.horizontalOverflow = HorizontalWrapMode.Overflow;

            Button next = WP4UI.MakeButton(dim, "Evening in Room 504  →", WP4UI.AccentSage, Color.white, StartEpilogue, 44f, 16);
            RectTransform nr = next.GetComponent<RectTransform>();
            nr.anchorMin = nr.anchorMax = new Vector2(0.5f, 0f);
            nr.pivot = new Vector2(0.5f, 0f);
            nr.sizeDelta = new Vector2(320f, 44f);
            nr.anchoredPosition = new Vector2(0f, 14f);

            endingPanel.SetActive(false);
        }

        private void BuildClosedPanel()
        {
            RectTransform dim = WP4UI.MakePanel(canvas.transform, "Day4_CaseClosed", new Color(0.02f, 0.02f, 0.03f, 0.96f));
            WP4UI.Fill(dim);
            closedPanel = dim.gameObject;

            RectTransform window = WP4UI.MakePanel(dim, "Window", WP4UI.PaperBase);
            WP4UI.Center(window, new Vector2(960f, 640f));

            RectTransform header = WP4UI.MakePanel(window, "Header", WP4UI.AccentBurgundy, false);
            WP4UI.TopBand(header, 64f);
            Text h = WP4UI.MakeText(header, "<b>THE HEALTH FILES: CASE ZERO  ·  CASE CLOSED</b>", 26, WP4UI.PaperWhite, TextAnchor.MiddleCenter);
            WP4UI.Fill(h.rectTransform, 8f);

            closedBody = WP4UI.MakeText(window, "", 15, WP4UI.InkPrimary);
            RectTransform cb = closedBody.rectTransform;
            cb.anchorMin = Vector2.zero;
            cb.anchorMax = Vector2.one;
            cb.offsetMin = new Vector2(32f, 84f);
            cb.offsetMax = new Vector2(-32f, -80f);

            RectTransform buttons = WP4UI.MakeEmpty(window, "Buttons");
            buttons.anchorMin = buttons.anchorMax = new Vector2(0.5f, 0f);
            buttons.pivot = new Vector2(0.5f, 0f);
            buttons.sizeDelta = new Vector2(560f, 46f);
            buttons.anchoredPosition = new Vector2(0f, 22f);
            WP4UI.AddHorizontal(buttons.gameObject, 16);
            WP4UI.MakeButton(buttons, "Quit the game", WP4UI.AccentSage, Color.white, QuitGame, 46f, 16);
            WP4UI.MakeButton(buttons, "Stay in the office", WP4UI.PaperBtn, WP4UI.InkPrimary, () => closedPanel.SetActive(false), 46f, 16);

            closedPanel.SetActive(false);
        }
    }
}
