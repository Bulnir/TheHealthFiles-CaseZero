using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles.WP4
{
    /// <summary>
    /// WP4: runs Case 02 (Sofia Romano: The Viral Trap), following the agreed game flow
    /// ("Case 02 · Sofia Romano: The Viral Trap · Game flow proposal", 29 Nov 2026).
    ///
    /// Updated to the Case Zero Gameplay Spec, Day 2 (9 Dec 2026): morning briefing, Alex's callback, Sofia in person,
    /// archive drawer B-03, Caffè Aurora with Luca, Vito as a real objection round, evening TV. Shared week systems come from
    /// CampaignStateManager (Rumor Meter, callbacks, objectives, clock pause, café cup) and DayBriefingAndTvOverlay.
    ///
    ///   Rules            Day 2 title card + Ferretti's morning briefing (Day 2 goals), then the Manual on the bookshelf:
    ///                    two new MDHA pages (Rule #7 popularity, Rule #8 permissions). Test scene: the pages open at once.
    ///   AlexCallback     Alex calls: callback_good / callback_bad from how Day 1 went.
    ///   FirstCall        Sofia rushes into Room 504 (in person, 10 minutes before spin class), shares the reel, leaves.
    ///   InvestigateVideo Act 1: HealthGram reel, profile, older posts, hidden #ad -> "promo_agreement".
    ///                    Timed: the video keeps spreading.
    ///   AuditComments    Act 2: label 10 comments Real or Bot (timed) -> "fake_engagement".
    ///   ArchiveDrawer    Ferretti remembers Giulia's name: drawer B-03, 2024 MDHA warning letter -> "archive_warning_2024".
    ///   Cafe             Lunch at Caffè Aurora (office door): mark the 2 ads in Luca's search -> "search_ads" + takeaway cup.
    ///   Interrogation    Act 3, Sofia back at the desk: patience bar, 3 rounds. 1 Sofia "Millions watched it!" ->
    ///                    fake_engagement. 2 Vito "Giulia never did paid posts" -> archive_warning_2024.
    ///                    3 Sofia "It's not even an ad!" -> promo_agreement.
    ///   FixPermissions   Act 4: phone settings puzzle with Vito's pleas and a live data leak -> "permissions_corrected".
    ///   LinkToAlex       Act 5a: connect "Allow All" to Alex's Section 4.2 ("policy_42").
    ///   SecondLook       Act 5b: Sofia calls again; the hospital logo is visible only in two frames of the reel
    ///                    -> "hospital_claim".
    ///   Complete         Office: evening report (expected vs done) + hallway TV teaser. Test scene: shift slip.
    ///                    Then MissionManager Daniel_Ready.
    ///
    /// Pressure (SofiaShift): Day 2 shift clock 09:00 -> 17:00, Rumor Meter, Caffeine Focus.
    /// Mistakes raise the Rumor Meter and lower the grade; the case never fails.
    ///
    /// Shared systems: EvidenceManager, PersonalizationManager, MissionManager, WP1 lines (SofiaLines).
    /// Integration: creates itself in any scene with a MissionManager. It starts at MissionState.Sofia_Ready once the
    /// player has gone home through the office door and Day 2 has begun (MissionManager.HasCompletedDay1Commute).
    /// The 3D office objects drive the case through this hook, the first line of MissionManager.HandleInteractableClicked:
    ///   if (HealthFiles.WP4.SofiaCaseController.Instance != null &&
    ///       HealthFiles.WP4.SofiaCaseController.Instance.TryHandleInteractable(interactableId)) return;
    /// desk_phone = calls, desk_computer = HealthGram / comment audit, bookshelf_manual = MDHA pages,
    /// desk_coffee = Caffeine Focus. The objective appears in the office HUD's objective pill.
    /// The Case 02 button bar is only shown in scenes without the 3D office (the WP4 test scene).
    /// </summary>
    public class SofiaCaseController : MonoBehaviour
    {
        public enum Step
        {
            NotStarted,
            Rules,
            AlexCallback,
            FirstCall,
            InvestigateVideo,
            AuditComments,
            ArchiveDrawer,
            Cafe,
            Interrogation,
            FixPermissions,
            LinkToAlex,
            SecondLook,
            Complete
        }

        public static SofiaCaseController Instance { get; private set; }

        public Step CurrentStep { get; private set; } = Step.NotStarted;
        public SofiaShift Shift { get; private set; }

        public event Action<Step> OnStepChanged;
        public event Action OnSofiaCaseCompleted;

        [Tooltip("Start automatically when MissionManager reaches Sofia_Ready.")]
        [SerializeField] private bool autoStartOnSofiaReady = true;

        [Tooltip("Show the Case 02 bar with Phone / Computer / Coffee / Manual / Sound buttons. " +
                 "Only used in scenes without the 3D office; in the office the real objects are clicked instead.")]
        [SerializeField] private bool showActionBar = true;

        [Tooltip("Seconds before the viral video goes fully viral (x1.5 for Guided players).")]
        [SerializeField] private float spreadSeconds = 150f;

        [Tooltip("Seconds for the comment audit (x1.5 for Guided players).")]
        [SerializeField] private float commentAuditSeconds = 75f;

        [Tooltip("Seconds before a slow permissions fix counts as a mistake (x1.5 for Guided players).")]
        [SerializeField] private float permissionsSeconds = 60f;

        private const string Npc = "sofia";
        private const string SofiaName = "Sofia Romano";
        private const string VitoName = "Vito  ·  VitaPulse assistant";
#if UNITY_EDITOR
        public const string AutoSofiaSessionKey = "WP4_AutoStartSofiaInOffice";
#endif

        private Canvas canvas;
        private SofiaCallPanel call;
        private SofiaSocialApp social;
        private SofiaCommentSorter sorter;
        private SofiaPermissionsPanel permissions;
        private SoftTimer spreadTimer;
        private LucaCafePanel cafe;
        private GameObject archivePanel;

        private GameObject actionBar;
        private Text objectiveText;
        private Text muteLabel;
        private GameObject shiftStrip;
        private Text shiftText;
        private RectTransform rumorFill;
        private Image rumorFillImage;
        private Text rumorLabel;
        private Text toastText;
        private float toastHideTime;
        private GameObject splash;
        private GameObject mistakeSlip;
        private Text mistakeText;
        private float mistakeHideTime;
        private GameObject rulesPanel;
        private Text rulesButtonLabel;
        private GameObject linkPanel;
        private RectTransform linkWindow;
        private RectTransform linkButtons;
        private GameObject linkFeedbackObj;
        private Text linkFeedback;
        private Image linkRightNodeImg;
        private Text linkRightNodeText;
        private GameObject summaryPanel;
        private Text summaryText;

        private bool subscribed;
        private bool incomingCall;      // phone is ringing and waiting to be answered
        private bool hasOffice;         // the 3D office is in the scene (clickable InteractableObjects)
        private bool ferrettiCallDone;  // Day 2 morning briefing / call from the Director is done
        private bool archiveCallDone;   // Ferretti's "check drawer B-03" call has been answered
        private Text hudObjectiveText;  // the office HUD's objective pill (CaseZeroHUD "ObjectivePill/ObjText")
        private string lastHudObjective;

        /// <summary>True while a call is waiting on the desk phone (the 3D phone rings only then during Case 02).</summary>
        public bool IsPhoneRinging => incomingCall;

        // Interrogation state
        private int round;              // 0 = popularity (Sofia), 1 = "never paid" (Vito), 2 = "not an ad" (Sofia)
        private float patience = 1f;
        private float roundGrace;       // seconds before patience starts to drain in a round
        private bool awaitingAnswer;
        private bool pressedRound0;
        private bool sofiaWalkedOut;    // she lost patience and left: the player calls her back on the phone
        private const float ReadingGrace = 6f;   // seconds to read after Sofia stops typing

        // Permissions state
        private float permissionsTime;
        private bool permissionsSlowCounted;
        private int leakedDataPoints;
                private bool rumorCrisis;       // the Rumor Meter hit 100% once: #VitaPulse went national
        private bool crisisCallPending; // Ferretti's crisis call waits for the open conversation to end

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
            new GameObject("WP4_SofiaCase").AddComponent<SofiaCaseController>();
            Debug.Log("[WP4] SofiaCaseController added to the scene. It starts at MissionState.Sofia_Ready.");
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            gameObject.AddComponent<WP4Audio>();
            Shift = gameObject.AddComponent<SofiaShift>();
            Shift.OnMistake += HandleMistake;
            Shift.OnOvertimeStarted += HandleOvertime;
            Shift.OnFocusChanged += HandleFocusChanged;
            spreadTimer = SoftTimer.Attach(gameObject);

            canvas = WP4UI.CreateCanvas("WP4_Sofia_Canvas", 20);
            canvas.transform.SetParent(transform, false);

            BuildShiftStrip();
            BuildActionBar();
            BuildToast();
            social = SofiaSocialApp.Create(canvas.transform);
            social.ConfigurePopups(false, 0f, null, null); // no trap pop-ups in the agreed flow
            sorter = SofiaCommentSorter.Create(canvas.transform);
            permissions = SofiaPermissionsPanel.Create(canvas.transform);
            cafe = LucaCafePanel.Create(canvas.transform);
            call = SofiaCallPanel.Create(canvas.transform);
            // The PC apps open as windows on the HealthOS desktop, like Day 1's browser.
            PcScreenHost.Attach(social.gameObject, "HealthWire Browser  —  healthgram.app/@giulia.glows", "browser");
            PcScreenHost.Attach(sorter.gameObject, "HealthWire Browser  —  healthgram.app  ·  comment review", "browser");
            // Vito's permission pleas are on VitaPulse's web account page, on your PC (not on Sofia's phone).
            PcScreenHost.Attach(permissions.gameObject, "HealthWire Browser  —  vitapulse.app  ·  Sofia's account", "browser", false);
            BuildArchivePanel();
            BuildRulesPanel();
            BuildLinkPanel();
            BuildMistakeSlip();
            BuildSummaryPanel();
            BuildSplash();

            // The shift clock waits while someone is talking or a document is open (Gameplay Spec).
            Shift.IsClockHeld = () => call.IsOpen || cafe.IsOpen || archivePanel.activeSelf || rulesPanel.activeSelf ||
                                      (CaseZeroHUD.Instance != null && CaseZeroHUD.Instance.HasAnyModalOpen);

            actionBar.SetActive(false);
            shiftStrip.SetActive(false);
        }

        private void Start()
        {
            hasOffice = FindFirstObjectByType<InteractableObject>() != null;
            TrySubscribe();
            InteractableObject.OnAnyObjectClicked += HandleOfficeObjectClicked;
#if UNITY_EDITOR
            if (UnityEditor.SessionState.GetBool(AutoSofiaSessionKey, false))
            {
                UnityEditor.SessionState.SetBool(AutoSofiaSessionKey, false);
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
            if (autoStartOnSofiaReady && MissionManager.Instance.CurrentState == MissionState.Sofia_Ready && IsDay2Started())
                Begin();
        }

        private void HandleMissionChanged(MissionState state, string objective)
        {
            // Alex's case ends at Sofia_Ready on Day 1. Sofia calls on Day 2, after the office door and the commute home
            // (MissionManager.CompleteDay1CommuteToDay2 raises OnMissionChanged again).
            if (autoStartOnSofiaReady && state == MissionState.Sofia_Ready && IsDay2Started())
                Begin();
        }

        /// <summary>True on Day 2 (after the Day 1 commute), or in scenes without a MissionManager (WP4 test scene).</summary>
        private static bool IsDay2Started()
        {
            MissionManager mm = MissionManager.Instance;
            return mm == null || mm.HasCompletedDay1Commute;
        }

        /// <summary>
        /// Editor shortcut "Play Sofia in Office": skips the menu, the Day 1 intake and Alex's case, then starts
        /// Day 2 morning in the real office, as if the player had just come back from the Day 1 commute.
        /// </summary>
        private IEnumerator AutoStartInOfficeRoutine()
        {
            yield return new WaitForSeconds(0.8f);
            if (MainMenuOverlay.Instance != null) MainMenuOverlay.Instance.StartGame();
            yield return null;
            SkipToDay2Morning();
        }

        /// <summary>Test shortcut: Alex's evidence, Sofia_Ready, Day 2 morning, Day 1 intake closed. Nothing is saved.</summary>
        public static void SkipToDay2Morning()
        {
            if (EvidenceManager.Instance != null)
            {
                EvidenceManager.Instance.AddEvidence("letter_alex");
                EvidenceManager.Instance.AddEvidence("blog_unverified");
                EvidenceManager.Instance.AddEvidence("policy_42");
                EvidenceManager.Instance.AddEvidence("affiliate_link");
            }

            MissionManager mm = MissionManager.Instance;
            if (mm == null)
            {
                if (Instance != null) Instance.Begin();
                return;
            }

            if (mm.CurrentState != MissionState.Sofia_Ready) mm.SetState(MissionState.Sofia_Ready);
            // Day 2: also finishes WP3's Day 1 arrival intro (PC boot, morning news) so it does not block the phone.
            if (!mm.HasCompletedDay1Commute) mm.CompleteDay1CommuteToDay2();
            OfficeAtmosphereController.Instance?.SetMorningDaylightImmediate();
            CloseDay1IntakeIfOpen();
        }

        /// <summary>
        /// The Day 1 intake (WP3's DHLI calibration) opens when the office loads. In the test shortcut we press its own
        /// "Skip" button, so WP3's code closes it cleanly (the player keeps the default DHLI profile).
        /// </summary>
        private static void CloseDay1IntakeIfOpen()
        {
            GameObject skip = GameObject.Find("SkipOnbBtn");
            if (skip == null) return;
            Button button = skip.GetComponent<Button>();
            if (button != null) button.onClick.Invoke();
        }

        /// <summary>Clicks on 3D office objects: the desk coffee gives Caffeine Focus while the case runs.</summary>
        private void HandleOfficeObjectClicked(InteractableObject obj)
        {
            if (obj == null || CurrentStep == Step.NotStarted || CurrentStep == Step.Complete) return;
            if (obj.interactableId == "desk_coffee") DrinkCoffee();
        }

        private void Update()
        {
            if (toastText != null && toastText.gameObject.activeSelf && Time.time > toastHideTime)
                toastText.gameObject.SetActive(false);
            if (mistakeSlip != null && mistakeSlip.activeSelf && Time.time > mistakeHideTime)
                mistakeSlip.SetActive(false);

            UpdateShiftStrip();
            UpdateInterrogation();
            UpdatePermissions();
            UpdateHudObjective();
        }

        // ------------------------------------------------------------------ public API

        /// <summary>
        /// Starts Case 02. In the 3D office (Day 2, 08:55) the desk phone rings first: Director Ferretti, then the
        /// Manual on the bookshelf. In the WP4 test scene the manual pages open at once. Safe to call more than once.
        /// </summary>
        public void Begin()
        {
            if (CurrentStep != Step.NotStarted) return;
            Shift.MakeCurrent(); // the office also holds Daniel's shift (WP5); this one drives the timers today
            CampaignStateManager.Instance?.SetActiveDay(2);
            // Overnight the reel passed 2 million views: Day 2 starts at 35% or more (Screenplay 2.1).
            CampaignStateManager campaign = CampaignStateManager.Instance;
            // The reel went viral overnight, so the rumor rises, but the day never starts above 55%:
            // a player who struggled on Day 1 can still turn the week around.
            if (campaign != null) campaign.SetRumor(Mathf.Min(Mathf.Max(campaign.RumorMeter, 15f) + 12f, 55f));
            actionBar.SetActive(showActionBar && !hasOffice);
            SetStep(Step.Rules);
            if (hasOffice && DayBriefingAndTvOverlay.Instance != null)
            {
                ShowDay2Briefing();
            }
            else if (hasOffice)
            {
                ferrettiCallDone = false;
                RingPhone("Day 2  ·  08:55. Your desk phone is ringing.");
            }
            else
            {
                CampaignStateManager.Instance?.SetDayObjectives(2, Day2GoalsForPlayer);
                ShowRules(true);
            }
        }

        /// <summary>Day 2 goals for the HUD list and the 17:00 report (expected vs done).</summary>
        private static readonly (string id, string label)[] Day2Goals =
        {
            ("d2_reel",        "Find out who is behind Giulia's viral reel"),
            ("d2_comments",    "Sort the comments: real people or bots"),
            ("d2_archive",     "Find the 2024 warning letter in Drawer B-03"),
            ("d2_cafe",        "Lunch at Caffè Aurora: spot the ads in Luca's search"),
            ("d2_objection",   "Answer Sofia and Vito with evidence"),
            ("d2_permissions", "Fix Sofia's app permissions"),
            ("d2_logo",        "Take a second look at the reel")
        };

        /// <summary>
        /// The same goals for Balanced and Independent players: questions to answer, not steps to follow.
        /// Guided players get the step-by-step list above.
        /// </summary>
        private static readonly (string id, string label)[] Day2GoalsOpen =
        {
            ("d2_reel",        "\"Not sponsored, just my story\": is that true?"),
            ("d2_comments",    "Are the people in the comments real?"),
            ("d2_archive",     "Has Giulia done this before?"),
            ("d2_cafe",        "Lunch: help the student at the next table"),
            ("d2_objection",   "Convince Sofia, with evidence"),
            ("d2_permissions", "What does the app know about Sofia?"),
            ("d2_logo",        "Is anything else in the video not what it seems?")
        };

        private static (string id, string label)[] Day2GoalsForPlayer =>
            PersonalizationManager.Instance != null && PersonalizationManager.Instance.Tier != PersonalizationManager.DifficultyTier.Guided
                ? Day2GoalsOpen : Day2Goals;

        /// <summary>Office: Day 2 title card, then Ferretti's briefing in the meeting room (DayBriefingAndTvOverlay).</summary>
        private void ShowDay2Briefing()
        {
            DayBriefingAndTvOverlay overlay = DayBriefingAndTvOverlay.Instance;
            overlay.ShowDayTitleCard(2, "Wednesday · Sofia: The Viral Trap", "DAY 2: SOFIA ROMANO", () =>
            {
                overlay.ShowMorningBriefing(
                    2,
                    "\"VITAPULSE SAVED MY LIFE?\"",
                    "Everyone is sharing Giulia Vale's reel: she says VitaPulse caught a disease her doctors missed. Two million views since midnight. Popular isn't proven.",
                    Day2GoalsForPlayer,
                    () =>
                    {
                        ferrettiCallDone = true;
                        SetStep(Step.Rules); // refresh the objective
                    },
                    "BACK TO ROOM 504  →",
                    "Two new pages in your Manual: popularity and app permissions. Read them first.");
            });
        }

        /// <summary>
        /// For MissionManager.HandleInteractableClicked: true when WP4 handled the click on a 3D office object.
        /// desk_phone, desk_computer and bookshelf_manual belong to Sofia's case while it runs.
        /// desk_coffee is not consumed here: it comes through InteractableObject.OnAnyObjectClicked (WP2 steam + WP4 focus).
        /// </summary>
        public bool TryHandleInteractable(string interactableId)
        {
            if (CurrentStep == Step.NotStarted)
            {
                // Day 1 is over (Sofia_Ready) but Day 2 has not started yet: nobody is calling.
                MissionManager mm = MissionManager.Instance;
                if (interactableId == "desk_phone" && mm != null && mm.CurrentState == MissionState.Sofia_Ready)
                {
                    mm.NotifyStatus("Nobody's calling. You're done for today, head home.");
                    return true;
                }
                return false;
            }
            if (CurrentStep == Step.Complete) return false;

            switch (interactableId)
            {
                case "desk_phone": HandlePhone(); return true;
                case "desk_computer": HandleComputer(); return true;
                case "bookshelf_manual": HandleManual(); return true;
                case "cabinet_drawer_3":                       // Drawer B-03: let 3D drawer slide open so player clicks the 2024 envelope inside!
                    if (CurrentStep != Step.ArchiveDrawer) return false;
                    if (!archiveCallDone)
                    {
                        Toast("The desk phone is ringing first.");
                        return true;
                    }
                    if (!hasOffice)
                    {
                        HandleDrawerC();
                        return true;
                    }
                    Toast("Click the 2024 Archive Envelope inside Drawer B-03 to open it.");
                    return false;
                case "cabinet_archive_letter_2024":            // 3D archive envelope tucked inside Drawer B-03
                    HandleDrawerC();
                    return true;
                case "office_door":                            // lunch at Caffè Aurora
                    if (CurrentStep != Step.Cafe) return false;
                    HandleCafe();
                    return true;
                default: return false;
            }
        }

        /// <summary>The Investigation Manual on the bookshelf: the two new MDHA pages.</summary>
        public void HandleManual()
        {
            if (summaryPanel.activeSelf) return;
            if (CurrentStep == Step.Rules && !ferrettiCallDone && hasOffice)
            {
                Toast("Answer the ringing desk phone first.");
                return;
            }
            ShowRules(CurrentStep == Step.Rules);
        }

        public void HandlePhone()
        {
            if (BlockingPanelOpen()) return;
            bool wasRinging = incomingCall;
            incomingCall = false;
            WP4Audio.StopRinging();

            switch (CurrentStep)
            {
                case Step.Rules:
                    if (!ferrettiCallDone)
                    {
                        // Day 2 morning: the Director calls first (same rhythm as the Day 1 prologue).
                        call.Show("Director Elena Ferretti  ·  EXT. 5001", "supervisor",
                            "Morning, Specialist. Good work on the Moretti file yesterday.\n\n" +
                            "Overnight the Medora Digital Health Authority added two new pages to your Investigation Manual: " +
                            "one on popularity, one on app permissions. Read them before the phones start. " +
                            "That VitaPulse video is all over HealthGram this morning, and the calls are coming.");
                        call.AddChoice("Hang up and open the Manual on the bookshelf", () =>
                        {
                            call.Hide();
                            ferrettiCallDone = true;
                            SetStep(Step.Rules); // refresh the objective
                            Toast("Turn right to the bookshelf and open the Investigation Manual: 2 new MDHA pages.");
                        });
                    }
                    else
                    {
                        Toast("No one is on the line. Read the 2 new MDHA pages in the Manual on the bookshelf.");
                    }
                    break;

                case Step.AlexCallback:
                    AlexCallbackCall();
                    break;

                case Step.FirstCall:
                    SofiaArrives();
                    break;

                case Step.InvestigateVideo:
                case Step.AuditComments:
                    call.Show(SofiaName, Npc, "(Clinking glasses)\n\nDid you watch it yet?! Sorry, brunch. Gotta go!");
                    call.AddChoice("Hang up", call.Hide);
                    break;

                case Step.ArchiveDrawer:
                    if (!archiveCallDone)
                    {
                        call.Show("Director Elena Ferretti  ·  EXT. 5001", "supervisor",
                            "Giulia Vale... I know that name. We wrote to her once, I'm sure of it. " +
                            "Check the archive: filing cabinet, drawer B-03, under 2024.");
                        call.AddChoice("Hang up and open drawer B-03", () =>
                        {
                            call.Hide();
                            archiveCallDone = true;
                            SetStep(Step.ArchiveDrawer); // refresh the objective
                            Toast(hasOffice ? "Open drawer B-03 of the filing cabinet (the bottom drawer)."
                                            : "Click \"Drawer B-03\" to open the archive.");
                        });
                    }
                    else
                    {
                        Toast("No one is on the line. Open drawer B-03 of the filing cabinet.");
                    }
                    break;

                case Step.Cafe:
                    Toast("It's lunch time. Caffè Aurora reopened today: click the office door.");
                    break;

                case Step.Interrogation:
                    StartInterrogationCall();
                    break;

                case Step.FixPermissions:
                    OpenPermissions();
                    break;

                case Step.LinkToAlex:
                    ShowLinkPanel();
                    break;

                case Step.SecondLook:
                    call.Show(SofiaName, Npc, (wasRinging ? "(Supermarket announcement)\n\n" : "") +
                        SofiaLines.Get("clue", "hospital_claim", "Did you see that hospital logo in the viral video? Was the hospital really involved?"));
                    call.SetFeedback("The logo was not there the first time you looked... or was it only there for a moment?", WP4UI.AccentOchre);
                    call.AddChoice("Hang up and watch the video again", () =>
                    {
                        call.Hide();
                        social.Open(SofiaSocialApp.AppMode.SecondLook, null, OnHospitalCollected, null);
                    });
                    break;

                default:
                    Toast("No one is on the line.");
                    break;
            }
        }

        public void HandleComputer()
        {
            if (BlockingPanelOpen()) return;
            switch (CurrentStep)
            {
                case Step.Rules:
                    Toast(ferrettiCallDone
                        ? "Read the 2 new MDHA pages in the Manual on the bookshelf first."
                        : "Answer the ringing desk phone first.");
                    break;
                case Step.FirstCall:
                    Toast("The phone is ringing. Answer Sofia's call first.");
                    break;
                case Step.InvestigateVideo:
                    social.Open(SofiaSocialApp.AppMode.Investigate, OnPromoCollected, null, null);
                    break;
                case Step.AuditComments:
                    OpenCommentAudit();
                    break;
                case Step.SecondLook:
                    social.Open(SofiaSocialApp.AppMode.SecondLook, null, OnHospitalCollected, null);
                    break;
                default:
                    social.Open(SofiaSocialApp.AppMode.ReadOnly, null, null, null);
                    break;
            }
        }

        public void DrinkCoffee()
        {
            var (activated, message) = Shift.ActivateCoffeeFocus();
            WP4Audio.Play(activated ? "evidence_unlock" : "ui_click", 0.6f);
            Toast(message);
        }

        // ------------------------------------------------------------------ bridge: the manual

        private void ShowRules(bool startOfCase)
        {
            if (CaseZeroHUD.Instance != null)
            {
                WP4Audio.Play("paper_rustle", 0.7f);
                CaseZeroHUD.Instance.OpenBookReader("manual", 4, CloseRules, startOfCase ? "Got it" : "Close Book");
                return;
            }
            rulesButtonLabel.text = startOfCase ? "Got it" : "Close";
            rulesPanel.SetActive(true);
            rulesPanel.transform.SetAsLastSibling();
            WP4Audio.Play("ui_click", 0.6f);
        }

        private void CloseRules()
        {
            rulesPanel.SetActive(false);
            if (CurrentStep == Step.Rules)
            {
                SetStep(Step.AlexCallback);
                RingPhone("The phone is ringing: Alex Moretti.");
            }
        }

        // ------------------------------------------------------------------ morning: Alex calls back, Sofia rushes in

        /// <summary>Alex's callback (WP1 callback_good / callback_bad from how his Day 1 objection went).</summary>
        private void AlexCallbackCall()
        {
            CampaignStateManager campaign = CampaignStateManager.Instance;
            bool good = campaign == null || campaign.GetNpcOutcome("alex", true);
            string line = DialogueManager.Instance != null
                ? DialogueManager.Instance.GetLineOrFallback("alex", good ? "callback_good" : "callback_bad",
                    good ? "Before I believe anything on the internet, I check who posted it first."
                         : "You can't trust those videos, they're all fake. I didn't even look at them.")
                : "";
            call.Show("Alex Moretti", "alex", "(About Giulia's reel)\n\n" + line);
            call.SetFeedback(good ? "Yesterday worked: Alex checks who posted a video before he believes it."
                                  : "Alex is as sure as ever, only the other way round. The rumor gets a push.",
                             good ? WP4UI.AccentSage : WP4UI.AccentBurgundy);
            if (!good) campaign?.AddRumor(4f, "Alex still believes the panic blog");
            call.AddChoice("Hang up", () =>
            {
                call.Hide();
                SetStep(Step.FirstCall);
                StartCoroutine(AfterDelay(2.2f, SofiaArrives));
            });
        }

        /// <summary>Sofia comes into Room 504 in person (Gameplay Spec, Day 2), shares the reel and leaves for spin class.</summary>
        private void SofiaArrives()
        {
            if (CurrentStep != Step.FirstCall || call.IsOpen || BlockingPanelOpen()) return;
            incomingCall = false;
            WP4Audio.StopRinging();
            call.SetHeader(SofiaCallPanel.DeskHeader);
            SofiaVisitor3D.Arrive(SofiaSharesTheReel);
        }

        private void SofiaSharesTheReel()
        {
            call.Show(SofiaName, Npc,
                "(The glass door swings open. Sofia rushes in, gym bag on her shoulder, phone in hand.)\n\n" +
                SofiaLines.Get("intro", null, "I shared the VitaPulse video because I thought it was important for people to know about it.") +
                "\n\nI've got ten minutes before spin class, I'll be back later. Tell me it's real, okay? Everyone loves it!");
            call.AddChoice("Open the reel she sent", () =>
            {
                call.Hide();
                SofiaVisitor3D.Leave();
                call.SetHeader(SofiaCallPanel.PhoneHeader);
                StartInvestigation();
            });
        }

        // ------------------------------------------------------------------ Act 1: the video

        private void StartInvestigation()
        {
            SetStep(Step.InvestigateVideo);
            Shift.Begin();
            shiftStrip.SetActive(!hasOffice);
            spreadTimer.Begin(spreadSeconds, DhliDomain.Reliability,
                remaining => social.SetTimerText("Spreading:  " + WP4UI.FormatTime(remaining)),
                OnSpreadExpired);
            social.Open(SofiaSocialApp.AppMode.Investigate, OnPromoCollected, null, null);
        }

        private void OnSpreadExpired()
        {
            social.BoostViews(800000, 6000f);
            social.SetTimerText("Trending in Medora!");
            PersonalizationManager.Instance?.RecordMistake(DhliDomain.Reliability, 5);
            Shift.RegisterMistake("The video went fully viral before you stopped it.", 10f);
        }

        private void OnPromoCollected()
        {
            if (EvidenceManager.Instance != null) EvidenceManager.Instance.AddEvidence("promo_agreement");
            CampaignStateManager.Instance?.CompleteObjective("d2_reel");
            WP4Audio.Play("evidence_unlock", 0.85f);
            PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Reliability, 15);
            Shift.AddRumor(-5f);
            SetStep(Step.AuditComments);
            Toast("Evidence: VitaPulse Promotional Agreement. Sofia will say \"millions can't be wrong\". Check the comments!");
            StartCoroutine(AfterDelay(2.2f, () =>
            {
                if (CurrentStep != Step.AuditComments) return;
                social.Close();
                OpenCommentAudit();
            }));
        }

        // ------------------------------------------------------------------ Act 2: popularity

        private void OpenCommentAudit()
        {
            sorter.Open(commentAuditSeconds, OnCommentsSolved,
                wrong =>
                {
                    PersonalizationManager.Instance?.RecordMistake(DhliDomain.Reliability, 4);
                    Shift.RegisterMistake($"{wrong} comment label(s) wrong in the audit.", 3f * wrong);
                },
                () => Shift.RegisterMistake("The comment audit ran out of time.", 8f));
        }

        private void OnCommentsSolved()
        {
            if (EvidenceManager.Instance != null) EvidenceManager.Instance.AddEvidence("fake_engagement");
            CampaignStateManager.Instance?.CompleteObjective("d2_comments");
            PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Reliability, 12);
            Shift.AddRumor(-8f);
            SetStep(Step.ArchiveDrawer);
            archiveCallDone = false;
            StartCoroutine(AfterDelay(2.6f, () =>
            {
                sorter.Close();
                RingPhone("Evidence: Fake Engagement Report. The desk phone is ringing: Director Ferretti.");
            }));
        }

        // ---------------------------------------------------drawer B-03--------------- drawer B-03 and Caffè Aurora

        /// <summary>Drawer B-03 archive envelope: opens the 2024 MDHA warning letter in the exact kraft-envelope modal as Alex's letter.</summary>
        public void HandleDrawerC()
        {
            if (BlockingPanelOpen()) return;
            if (CurrentStep != Step.ArchiveDrawer)
            {
                Toast("Old 2024 archive file. Nothing you need right now.");
                return;
            }
            if (!archiveCallDone)
            {
                Toast("The desk phone is ringing first.");
                return;
            }
            if (CaseZeroHUD.Instance != null)
            {
                CaseZeroHUD.Instance.OpenEnvelopeLetter(
                    "<b>FROM:</b>  MDHA Consumer Protection Office  (2024 Archive)\n<b>TO:</b>  Giulia Vale  (@giulia.glows)  ·  Drawer B-03",
                    "<b>ARCHIVE 2024</b>\n<size=9>WARNING LETTER</size>",
                    "Dear Ms. Vale,\n\n" +
                    "Our review found several of your posts promoting a detox tea that were paid for, " +
                    "but shown to your followers as personal stories, with no <b>#ad</b> label.\n\n" +
                    "The posts were arranged through your agency, <color=#8B1A1E><b>Clickora Media</b></color>.\n\n" +
                    "Paid posts must be clearly labelled as advertising. This letter is a formal warning.\n\n" +
                    "<b>— Consumer Protection Office, MDHA</b>",
                    "<b>Archive Ref #2024-GV:</b>  Prior undisclosed paid promotion via Clickora Media.",
                    "✓  Collect Letter as Evidence",
                    CollectArchiveLetter,
                    null,
                    new Color(0.231f, 0.122f, 0.341f, 1f));
                return;
            }
            archivePanel.SetActive(true);
            archivePanel.transform.SetAsLastSibling();
            WP4Audio.Play("paper_rustle", 0.8f);
        }

        private void CollectArchiveLetter()
        {
            archivePanel.SetActive(false);
            OfficeWorldEnricher.Instance?.MarkDrawerItemCollected("cabinet_archive_letter_2024");
            if (EvidenceManager.Instance != null) EvidenceManager.Instance.AddEvidence("archive_warning_2024");
            CampaignStateManager.Instance?.CompleteObjective("d2_archive");
            PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Reliability, 8);
            WP4Audio.Play("evidence_unlock", 0.85f);
            Shift.AddRumor(-4f);
            SetStep(Step.Cafe);
            Toast(hasOffice ? "Evidence: 2024 Warning Letter. Lunch time: Caffè Aurora reopened today. Click the office door."
                            : "Evidence: 2024 Warning Letter. Lunch time: click \"Caffè Aurora\".");
        }

        private bool walkedBackFromCafe;

        /// <summary>Lunch at Caffè Aurora (office door): Luca's search results.</summary>
        public void HandleCafe()
        {
            if (BlockingPanelOpen()) return;
            if (CurrentStep != Step.Cafe)
            {
                Toast(CurrentStep < Step.Cafe ? "Not yet: there is work on your desk." : "You already had lunch.");
                return;
            }
            Shift.JumpClockTo(12 * 60); // Screenplay 2.6: lunch at Caffè Aurora, 12:00
            DayTransitionController dt = DayTransitionController.Instance;
            if (dt != null && hasOffice)
            {
                dt.PlayWalkOutThen(() =>
                {
                    CafeAuroraScene.Enter(() => cafe.Open(OnLucaSolved, OnLucaWrongPick, OnLeaveCafe));
                    dt.ReleaseBlack(0f, returnToDesk: false, delay: 0.65f);
                });
                return;
            }
            CafeAuroraScene.Enter(() => cafe.Open(OnLucaSolved, OnLucaWrongPick, OnLeaveCafe)); 
        }

        private void OnLucaSolved()
        {
            if (EvidenceManager.Instance != null) EvidenceManager.Instance.AddEvidence("search_ads");
            CampaignStateManager campaign = CampaignStateManager.Instance;
            campaign?.CompleteObjective("d2_cafe");
            campaign?.SetNpcOutcome("luca", cafe.Mistakes <= 1);
            campaign?.GrantCafeTakeawayCup();
            PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Navigation, 10);
            Shift.AddRumor(-4f);
        }

        private void OnLucaWrongPick()
        {
            PersonalizationManager.Instance?.RecordMistake(DhliDomain.Navigation, 4);
            Shift.RegisterMistake("Marked a search result that is not an ad.", 3f);
        }

        private void OnLeaveCafe()
        {
            if (CafeAuroraScene.IsInside)
            {
                bool willWalkIn = hasOffice && DayTransitionController.Instance != null && !walkedBackFromCafe;
                CafeAuroraScene.Exit("The barista hands you a takeaway cup. Back to Room 504.", OnLeaveCafe, keepBlackForWalkIn: willWalkIn);
                return;
            }
            if (hasOffice && DayTransitionController.Instance != null && !walkedBackFromCafe)
            {
                walkedBackFromCafe = true;
                DayTransitionController.Instance.PlayWalkIn(OnLeaveCafe);
                return;
            }
            Shift.JumpClockTo(13 * 60); // back in Room 504 at 13:00
            SetStep(Step.Interrogation);
            round = 0;
            pressedRound0 = false;
            patience = 1f;
            sofiaWalkedOut = false;
            Toast(CampaignStateManager.Instance != null && CampaignStateManager.Instance.HasCafeTakeawayCup
                ? "Back in Room 504 with a takeaway cup (one extra Caffeine Focus). Sofia is back at your desk."
                : "Back in Room 504. Sofia is back at your desk.");
            StartCoroutine(AfterDelay(2.4f, () =>
            {
                Shift.JumpClockTo(15 * 60); // Screenplay 2.7: Sofia comes back at 15:00
                if (CurrentStep == Step.Interrogation && !call.IsOpen) SofiaVisitor3D.Arrive(StartInterrogationCall);
            }));       
        }

        // ------------------------------------------------------------------ Act 3: interrogation (Sofia, Vito, Sofia)

        private float PatienceDrainPerSecond()
        {
            int rel = PersonalizationManager.Instance != null ? PersonalizationManager.Instance.reliabilityScore : 55;
            float drain = rel < 45 ? 0.012f : (rel >= 70 ? 0.020f : 0.016f); // full bar: ~83 s / 62 s / 50 s
            // After the rumor went national Sofia's friends keep sharing the reel: she is far less patient.
            return rumorCrisis ? drain * 1.5f : drain;
        }

        private void StartInterrogationCall()
        {
            social.Close();
            if (patience < 0.6f) patience = 0.6f; // calling back after she hung up
            call.SetHeader(sofiaWalkedOut ? SofiaCallPanel.PhoneHeader : SofiaCallPanel.DeskHeader);
            call.Show(SofiaName, Npc, "");
            call.ShowPatience(true);
            call.SetPatience(patience);
            ShowRound();
        }

        private void ShowRound()
        {
            call.SetFeedback($"INTERROGATION  ·  ROUND {round + 1}/3", WP4UI.AccentBurgundy);
            roundGrace = ReadingGrace;
            awaitingAnswer = true;

            if (round == 0)
            {
                call.Say("(Sofia drops into the chair across your desk.)\n\nMillions of people watched it. There's no way so many people would believe something fake!", Npc);
                ShowRoundChoices();
            }
            else
            {
                call.Say("Okay, okay, that was 2024. But this video is just Giulia sharing a personal experience. It's not even an advertisement!", Npc);
                ShowRoundChoices();
            }
        }

        private void ShowRoundChoices()
        {
            call.ClearChoices();
            if (round == 0 && !pressedRound0)
            {
                // Ace Attorney-style "press": Sofia admits she never checked (WP1 LLM hint line)
                call.AddChoice("Ask: Did you check who is behind those views?", () =>
                {
                    pressedRound0 = true;
                    call.Say(SofiaLines.Get("hint", "promo_agreement", "No... I just saw it everywhere and shared it."), Npc);
                    roundGrace = ReadingGrace;
                    ShowRoundChoices();
                });
            }
            call.AddEvidenceChoices(PresentEvidence, Day2EvidenceIds);
        }

        private static readonly System.Collections.Generic.HashSet<string> Day2EvidenceIds =
            new System.Collections.Generic.HashSet<string>
            {
                "promo_agreement", "fake_engagement", "archive_warning_2024", "search_ads", "hospital_claim"
            };

        private void PresentEvidence(string evidenceId)
        {
            if (!awaitingAnswer) return;
            string needed = round == 0 ? "fake_engagement" : (round == 1 ? "archive_warning_2024" : "promo_agreement");
            if (evidenceId != needed)
            {
                if (round == 1)
                    WrongMove("Vito: \"Hehe, that has nothing to do with Giulia! She's 100% organic, always has been! :)\"", RoundHint());
                else
                    WrongMove(SofiaLines.Get("wrong_answer", null, "I don't see how that's related."), RoundHint());
                return;
            }

            ShowSplash("OBJECTION!"); // the shared HUD stamp plays the sting
            if (round == 0)
            {
                PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Reliability, 10);
                Shift.AddRumor(-8f);
                VitoInterrupts();
            }
            else if (round == 1)
            {
                // Vito is out of answers; Sofia reacts to the 2024 warning (WP1 reaction_correct), then round 3.
                PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Reliability, 10);
                Shift.AddRumor(-6f);
                awaitingAnswer = false;
                call.ClearChoices();
                call.Say("Vito: \"Uh... that letter is from... before my time! Bye!\"", "Avatars/vito");
                StartCoroutine(AfterDelay(2.4f, () =>
                {
                    if (!call.IsOpen || CurrentStep != Step.Interrogation) return;
                    round = 2;
                    patience = Mathf.Min(1f, patience + 0.15f);
                    call.Show(SofiaName, Npc, "");
                    call.ShowPatience(true);
                    call.SetPatience(patience);
                    call.Say(SofiaLines.Get("reaction_correct", "archive_warning_2024",
                        "I didn't realize she'd been warned about hidden paid posts before."), Npc);
                    StartCoroutine(AfterDelay(2.6f, () =>
                    {
                        if (!call.IsOpen || CurrentStep != Step.Interrogation || round != 2) return;
                        ShowRound();
                    }));
                }));
            }
            else
            {
                spreadTimer.Stop();
                social.StopViews();
                social.SetTimerText("Spread stopped");
                PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Reliability, 15);
                Shift.AddRumor(-12f);
                FinishInterrogation();
            }
        }

        /// <summary>Vito, VitaPulse's chatbot, cuts into the call to defend the video (v2 rival).</summary>
        private void VitoInterrupts()
        {
            awaitingAnswer = false;
            call.ClearChoices();
            call.Say("Sofia: \"Bots? Huh... but still!\"", Npc);
            StartCoroutine(AfterDelay(2.2f, () =>
            {
                if (!call.IsOpen || CurrentStep != Step.Interrogation) return;
                round = 1;
                call.Show(VitoName, "Avatars/vito",
                    "Hiii! Vito here, popping up on your computer! Some of those accounts are just shy! :)\n" +
                    "And Giulia? 100% organic. She has NEVER done a paid post in her life. She's just sharing her story!");
                call.ShowPatience(false); // Vito's round: Sofia's patience waits
                call.SetFeedback("INTERROGATION  ·  ROUND 2/3  ·  VitaPulse's chatbot has joined in. OBJECTION?", WP4UI.AccentOchre);
                roundGrace = ReadingGrace;
                awaitingAnswer = true;
                call.AddEvidenceChoices(PresentEvidence, Day2EvidenceIds);
            }));
        }

        private string RoundHint()
        {
            bool guided = PersonalizationManager.Instance != null &&
                          PersonalizationManager.Instance.IsGuidedMode(DhliDomain.Reliability);
            if (round == 0)
                return guided ? "Hint: which card shows that many of the people behind the numbers are not real? (Rule #7)"
                              : "Hint: which card answers \"so many people can't be wrong\"?";
            if (round == 1)
                return guided ? "Hint: what did you find in drawer B-03 about Giulia's past posts?"
                              : "Hint: which card answers \"she has never done a paid post\"?";
            return guided ? "Hint: which card shows a paid deal between Giulia and VitaPulse? (Rule #3)"
                          : "Hint: which card answers \"it's not even an advertisement\"?";
        }

        private void WrongMove(string sofiaLine, string hint)
        {
            WP4Audio.Play("wrong_buzz", 0.7f);
            PersonalizationManager.Instance?.RecordMistake(DhliDomain.Reliability, 6);
            Shift.RegisterMistake("Wrong evidence in Sofia's interrogation.", 6f);
            if (round == 1)
            {
                call.Say(sofiaLine, "Avatars/vito"); // Vito's round: Sofia waits, her patience does not drop
                call.SetFeedback(hint, WP4UI.AccentBurgundy);
                roundGrace = ReadingGrace;
                return;
            }
            patience = Mathf.Max(0f, patience - 0.3f);
            call.SetPatience(patience);
            call.Say(sofiaLine, Npc);
            call.SetFeedback(hint, WP4UI.AccentBurgundy);
            roundGrace = ReadingGrace;
            if (patience <= 0f) SofiaHangsUp();
        }

        private void FinishInterrogation()
        {
            CampaignStateManager.Instance?.CompleteObjective("d2_objection");
            awaitingAnswer = false;
            call.ShowPatience(false);
            call.ClearChoices();
            call.Say(SofiaLines.Get("correct_answer", "promo_agreement",
                "Oh... a promotional agreement? I didn't realize it was sponsored. I'll look closer next time."), Npc);
            call.SetFeedback("OBJECTION ACCEPTED! The views were partly bought, and the \"personal story\" was a paid ad.", WP4UI.AccentSage);

            // Bridge to the permissions puzzle (Scenario Case 02, Step 4)
            call.AddChoice("Ask: What did you allow when you installed VitaPulse?", () =>
            {
                call.ClearChoices();
                call.Say(SofiaLines.Get("hint", "permissions_corrected",
                    "The app asked for my contacts, location and health data. I just clicked Allow All."), Npc);
                call.SetFeedback("Sofia gave VitaPulse every permission it asked for, and her data is leaking right now. Fix it (Rule #8)!",
                                 WP4UI.AccentOchre);
                call.AddChoice("Open Sofia's VitaPulse account on your PC", () =>
                {
                    call.Hide();
                    SetStep(Step.FixPermissions);
                    OpenPermissions();
                }, WP4UI.AccentSage, Color.white);
            }, WP4UI.AccentSage, Color.white);
        }

        private void UpdateInterrogation()
        {
            if (CurrentStep != Step.Interrogation || !awaitingAnswer || !call.IsOpen || round == 1) return;
            // Patience only drains after Sofia has finished typing and the player had time to read
            if (call.IsTyping) return;
            float dt = Time.deltaTime * SofiaShift.CurrentTimeScale;
            if (roundGrace > 0f) { roundGrace -= dt; return; }

            patience = Mathf.Max(0f, patience - PatienceDrainPerSecond() * dt);
            call.SetPatience(patience);
            if (patience <= 0f) SofiaHangsUp();
        }

        private void SofiaHangsUp()
        {
            awaitingAnswer = false;
            call.Hide();
            sofiaWalkedOut = true;
            SofiaVisitor3D.Leave(); // she lost patience and walks out
            Toast("Sofia: \"Ugh, I'm late. Call me when you have something real!\" She walked out. Call her on the desk phone.");
            Shift.RegisterMistake("Sofia lost patience and hung up.", 8f);
        }

        // ------------------------------------------------------------------ Act 4: Allow All

        private void OpenPermissions()
        {
            permissions.Open(OnPermissionsSolved, OnPermissionMistake);
        }

        private void UpdatePermissions()
        {
            if (CurrentStep != Step.FixPermissions || permissionsSlowCounted) return;
            permissionsTime += Time.deltaTime * SofiaShift.CurrentTimeScale;
            if (permissionsTime > SoftTimer.ScaledDuration(permissionsSeconds, DhliDomain.Privacy))
            {
                permissionsSlowCounted = true;
                PersonalizationManager.Instance?.RecordMistake(DhliDomain.Privacy, 4);
                Shift.RegisterMistake("Too slow: Sofia's data kept leaking to \"partners\".", 10f);
            }
        }

        private void OnPermissionMistake()
        {
            PersonalizationManager.Instance?.RecordMistake(DhliDomain.Privacy, 6);
            Shift.RegisterMistake("Wrong permissions saved on Sofia's VitaPulse account.", 5f);
        }

        private void OnPermissionsSolved()
        {
            if (EvidenceManager.Instance != null) EvidenceManager.Instance.AddEvidence("permissions_corrected");
            CampaignStateManager.Instance?.CompleteObjective("d2_permissions");
            PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Privacy, 15);
            Shift.AddRumor(-10f);
            leakedDataPoints = permissions.LeakedDataPoints;
            SetStep(Step.LinkToAlex);
            StartCoroutine(AfterDelay(2.2f, () =>
            {
                permissions.Close();
                ShowLinkPanel();
            }));
        }

        // ------------------------------------------------------------------ Act 5: connection and second look

        private void ShowLinkPanel()
        {
            linkPanel.SetActive(true);
            linkPanel.transform.SetAsLastSibling();
            SetLinkFeedback("", WP4UI.AccentSage);
            ResetLinkRightNode();
            WP4UI.Clear(linkButtons);

            Sprite rounded = Case01IconLibrary.CrispCardSprite;
            int options = 0;
            if (EvidenceManager.Instance != null)
            {
                foreach (EvidenceItem item in EvidenceManager.Instance.CollectedEvidence)
                {
                    // Sofia's own cards are not an "earlier case" answer
                    if (item.caseOwner == "sofia") continue;
                    string id = item.id;
                    options++;
                    string label = $"<color=#631F2C><b>{options:00}</b></color>   ·   {item.title}";
                    Button b = WP4UI.MakeButton(linkButtons, label, WP4UI.PaperWhite, WP4UI.InkPrimary, () => ChooseLink(id), 38f, 14);
                    if (rounded != null) { Image bi = b.GetComponent<Image>(); bi.sprite = rounded; bi.type = Image.Type.Sliced; }
                    Outline bo = b.gameObject.AddComponent<Outline>();
                    bo.effectColor = new Color(0.75f, 0.69f, 0.59f, 1f); bo.effectDistance = new Vector2(1f, -1f);
                    Text bt = b.GetComponentInChildren<Text>();
                    bt.alignment = TextAnchor.MiddleLeft;
                    bt.rectTransform.offsetMin = new Vector2(16f, 0f);
                    bt.rectTransform.offsetMax = new Vector2(-12f, 0f);
                    b.gameObject.AddComponent<UIHoverFX>().Configure(1.015f);
                }
            }

            if (options == 0)
            {
                // Only happens when testing Sofia without Alex's evidence
                SetLinkFeedback("No evidence from Alex's case in the inventory (test mode).", WP4UI.InkMuted);
                AddLinkContinueButton();
            }
            RebuildLinkWindow();
        }

        private void ChooseLink(string evidenceId)
        {
            if (evidenceId == "policy_42")
            {
                WP4Audio.Play("evidence_unlock", 0.7f);
                PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Privacy, 8);
                Shift.AddRumor(-5f);
                if (linkRightNodeImg != null) linkRightNodeImg.color = new Color(0.92f, 0.96f, 0.93f, 1f);
                if (linkRightNodeText != null)
                    linkRightNodeText.text = "<size=11><color=#2B5E4C><b>✓  DAY 1 · LINKED</b></color></size>\n<b>Privacy Policy, Section 4.2</b>";
                SetLinkFeedback("<b>Connection confirmed:</b> Section 4.2 says some information may be shared with third-party partners. " +
                                "With \"Allow All\", that could have included contacts, location and audio. " +
                                "Fixing the permissions limits what can be collected in the first place.", WP4UI.AccentSage);
                WP4UI.Clear(linkButtons);
                AddLinkContinueButton();
                RebuildLinkWindow();
                return;
            }

            WP4Audio.Play("wrong_buzz", 0.6f);
            PersonalizationManager.Instance?.RecordMistake(DhliDomain.Privacy, 4);
            Shift.RegisterMistake("Wrong connection to Alex's case.", 4f);
            bool guided = PersonalizationManager.Instance != null &&
                          PersonalizationManager.Instance.IsGuidedMode(DhliDomain.Privacy);
            SetLinkFeedback(guided
                ? "Not quite. Which document from Alex's case talks about sharing data with other companies?"
                : "That card doesn't explain what could happen to the data Sofia allowed.", WP4UI.AccentBurgundy);
            RebuildLinkWindow();
        }

        private void AddLinkContinueButton()
        {
            Sprite rounded = Case01IconLibrary.CrispCardSprite;
            Button cont = WP4UI.MakeButton(linkButtons, "Continue   →", WP4UI.AccentSage, Color.white, FinishLink, 42f, 15);
            if (rounded != null) { Image ci = cont.GetComponent<Image>(); ci.sprite = rounded; ci.type = Image.Type.Sliced; }
            cont.GetComponentInChildren<Text>().fontStyle = FontStyle.Bold;
            cont.gameObject.AddComponent<UIHoverFX>().Configure(1.02f);
        }

        private void ResetLinkRightNode()
        {
            if (linkRightNodeImg != null) linkRightNodeImg.color = new Color(0.94f, 0.91f, 0.85f, 1f);
            if (linkRightNodeText != null)
                linkRightNodeText.text = "<size=11><color=#631F2C><b>DAY 1 · ALEX</b></color></size>\n<i><color=#665D54>Select matching evidence...</color></i>";
        }

        private void SetLinkFeedback(string msg, Color color)
        {
            bool has = !string.IsNullOrEmpty(msg);
            if (linkFeedbackObj != null) linkFeedbackObj.SetActive(has);
            if (has && linkFeedback != null)
            {
                linkFeedback.color = color;
                linkFeedback.text = msg;
            }
        }

        private void RebuildLinkWindow()
        {
            if (linkWindow != null && linkPanel != null && linkPanel.activeInHierarchy)
            {
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(linkWindow);
            }
        }

        private void FinishLink()
        {
            linkPanel.SetActive(false);
            SetStep(Step.SecondLook);
            RingPhone("Sofia is calling again!");
        }

        private void OnHospitalCollected()
        {
            if (EvidenceManager.Instance != null) EvidenceManager.Instance.AddEvidence("hospital_claim");
            CampaignStateManager.Instance?.CompleteObjective("d2_logo");
            WP4Audio.Play("evidence_unlock", 0.85f);
            PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Reliability, 10);
            Shift.AddRumor(-5f);
            spreadTimer.Stop();
            SetStep(Step.Complete);
            Shift.SetRunning(false);
            Toast("Evidence: Viral Video - Hospital Endorsement Claim. Was the hospital really involved?");
            StartCoroutine(AfterDelay(1.8f, () =>
            {
                social.Close();
                SofiaMentionsDaniel();
            }));
        }

        /// <summary>Screenplay 2.9: Sofia remembers her neighbour Daniel (bridge to Day 3), then leaves.</summary>
        private void SofiaMentionsDaniel()
        {
            call.SetHeader(SofiaCallPanel.DeskHeader);
            call.Show(SofiaName, Npc,
                "Wait. My neighbour Daniel was asking about San Rocco yesterday. He's printing screenshots again. " +
                "He does that when he's worried.\n\n" +
                "(She grabs her bag.) I'm unfollowing her. Okay, maybe muting. Bye!");
            call.AddChoice("Bye, Sofia", () =>
            {
                call.Hide();
                SofiaVisitor3D.Leave();
                call.SetHeader(SofiaCallPanel.PhoneHeader);
                ShowSummary();
            });
        }
        // ------------------------------------------------------------------ shift slip

                /// <summary>
        /// Rumor Meter at 100%: #VitaPulse trends nationwide. Ferretti calls, the meter drops to 85% once,
        /// and Sofia's day can no longer end well (her Day 3 callback is the bad one).
        /// </summary>
        private void CheckRumorCrisis()
        {
            if (CurrentStep == Step.NotStarted || CurrentStep == Step.Complete) return;

            // Ferretti's call waits until the current conversation is over (it never cuts a talk in half).
            if (crisisCallPending && !call.IsOpen)
            {
                crisisCallPending = false;
                ShowRumorCrisisCall();
                return;
            }
            if (rumorCrisis) return;

            // The shared week meter is the one on screen: mistakes in a call, the overtime and the HUD all move it.
            CampaignStateManager campaign = CampaignStateManager.Instance;
            float rumor = Mathf.Max(Shift.Rumor, campaign != null && campaign.IsRumorMeterEnabled ? campaign.RumorMeter : 0f);
            if (rumor < 99.5f) return;

            rumorCrisis = true;
            crisisCallPending = true;
            Shift.AddRumor(-15f); // back to about 85%, once
            WP4Audio.Play("wrong_buzz", 1f);
            // What changes from now on: the reel explodes, Sofia gets more nervous (patience drains faster)
            // and the day's grade cannot be better than C.
            social.BoostViews(3800000, 9000f);
            RumorCrisisBanner.Show(canvas.transform,
                "#VitaPulse is trending NATIONWIDE",
                "Giulia's reel passes 5 million views  ·  Rome papers call the MDHA  ·  Sofia's friends are sharing it too");
            Toast("Rumor Meter 100%: the story went national. Sofia is under pressure and the day can no longer end well.");
        }

        private void ShowRumorCrisisCall()
        {
            call.SetHeader("URGENT CALL  ·  Director's line");
            call.Show("Director Ferretti", "supervisor",
                "#VitaPulse is trending NATIONWIDE. Giulia's reel just passed five million views and the Rome papers are calling me.\n\n" +
                "I bought you some time with the press, once. Every mistake from now on lands on the front page. Fix it today.");
            call.SetFeedback("Rumor Meter 100%: the story went national. Sofia's day can no longer end well (grade C at best).",
                             new Color(0.72f, 0.13f, 0.16f, 1f));
            call.AddChoice("Understood", () =>
            {
                call.Hide();
                call.SetHeader(SofiaCallPanel.PhoneHeader);
            });
        }

        private void ShowSummary()
        {
            string grade = Shift.ComputeGrade();
            if (rumorCrisis) grade = "C"; // the story went national today
            CampaignStateManager campaign = CampaignStateManager.Instance;
            if (campaign != null)
            {
                campaign.SetNpcOutcome("sofia", grade != "C" && !rumorCrisis); // Sofia's Day 3 callback and Day 4 epilogue
                campaign.SetRumor(Shift.Rumor);              // hand the shared Rumor Meter on to Day 3
            }
            if (hasOffice && DayBriefingAndTvOverlay.Instance != null)
            {
                ShowEveningTv(grade);
                return;
            }
            string chief = grade == "S" ? "\"Spotless. Fast, sharp, and the rumor never took off. Take the rest of the coffee.\""
                         : grade == "A" ? "\"Popular isn't proven, and you showed it. Good work.\""
                         : grade == "B" ? "\"Solid. A bit messy, but solid.\""
                         : "\"We got there. Next time, check who's behind the numbers first.\"";

            PersonalizationManager pm = PersonalizationManager.Instance;
            int evCount = EvidenceManager.Instance != null ? EvidenceManager.Instance.CollectedEvidence.Count : 0;
            string rank = pm != null ? pm.GetInvestigatorRank(evCount) : "";
            string dhli = pm != null
                ? $"DHLI  ·  Reliability {pm.reliabilityScore}  ·  Privacy {pm.privacyScore}  ·  Navigation {pm.navigationScore}  ({pm.GetAssignedModeLabel()})\n"
                : "";
            string deadline = Shift.InOvertime ? $"<color=#8B1E1E>overtime: after {SofiaShift.DeadlineText}</color>" : $"before the end of the shift at {SofiaShift.DeadlineText}";

            summaryText.text =
                "<size=15>CASE 02  ·  SOFIA ROMANO  ·  SHIFT SLIP</size>\n" +
                $"<size=44><b>GRADE {grade}</b></size>\n\n" +
                $"<b>Chief Ferro:</b> {chief}\n\n" +
                "<b>Sofia:</b> \"From now on I'll check who's behind the views before I share, and I'll read permissions before I tap Allow All!\"\n\n" +
                $"Closed at {Shift.ClockText} ({deadline})   ·   Mistakes: {Shift.Mistakes}\n" +
                $"#VitaPulse trending: {Mathf.RoundToInt(Shift.Rumor)}%   ·   Video stopped at {social.CurrentViews:N0} views\n" +
                                $"Sofia's data shared before the fix: {leakedDataPoints} data points\n" +
                (rumorCrisis ? "<color=#8C1D24>#VitaPulse trended nationwide</color>\n" : "") +
                dhli +
                (string.IsNullOrEmpty(rank) ? "" : $"Investigator rank: {rank}");

            summaryPanel.SetActive(true);
            summaryPanel.transform.SetAsLastSibling();
            shiftStrip.SetActive(false);
            WP4Audio.Play("objection_sting", 0.6f);
        }

        /// <summary>Office: 17:00 report (expected vs done) + the hallway TV teaser for Day 3 (DayBriefingAndTvOverlay).</summary>
        private void ShowEveningTv(string grade)
        {
            shiftStrip.SetActive(false);
            CampaignStateManager campaign = CampaignStateManager.Instance;
            PersonalizationManager pm = PersonalizationManager.Instance;
            string report = campaign != null
                ? campaign.BuildEveningReportRichText(2, Shift.ClockText, Shift.InOvertime)
                : "<b>DAY 2 EVENING REPORT</b>";
            report += $"\nShift Grade: <b>{grade}</b>  •  Mistakes: {Shift.Mistakes}  •  Video stopped at {social.CurrentViews:N0} views" +
                                            $"  •  Sofia's data shared before the fix: {leakedDataPoints}" +
                      (rumorCrisis ? "  •  <color=#8C1D24>#VitaPulse trended nationwide</color>" : "");
            if (pm != null)
                report += $"\nDHLI ({pm.GetAssignedModeLabel()}): Rel <b>{pm.reliabilityScore}</b> · Priv <b>{pm.privacyScore}</b> · Nav <b>{pm.navigationScore}</b>";

            DayBriefingAndTvOverlay.Instance.ShowHallwayTvTeaser(
                2,
                report,
                "MEDORA LIVE",
                "\"Screenshot: San Rocco Hospital officially approves VitaPulse?\"",
                "A screenshot of the hospital's website is spreading across Medora tonight...\n\n" +
                "Tomorrow (Day 3 · Thursday): Daniel Conti & the hospital portal.",
                "CONTINUE TO DAY 3 (DANIEL)  →",
                FinishCase);
        }

        private void FinishCase()
        {
            summaryPanel.SetActive(false);
            actionBar.SetActive(false);
            OnSofiaCaseCompleted?.Invoke();
            if (MissionManager.Instance != null)
            {
                MissionManager.Instance.SetState(MissionState.Daniel_Ready);
                MissionManager.Instance.NotifyStatus("Case 02 closed! Daniel Conti needs help with the hospital portal.");
            }
        }

        // ------------------------------------------------------------------ shift events

        private void HandleMistake(string reason, float rumor)
        {
            WP4Audio.Play("wrong_buzz", 0.7f);
            mistakeText.text = $"<b>#VitaPulse trending  +{Mathf.RoundToInt(rumor)}%</b>\n{reason}";
            mistakeSlip.SetActive(true);
            mistakeSlip.transform.SetAsLastSibling();
            mistakeHideTime = Time.time + 3.5f;
        }

        private void HandleOvertime()
        {
            Toast($"{SofiaShift.DeadlineText}: the shift is over and Medora Live just aired the viral video. You're in overtime, but you can still close the case!");
        }

        private void HandleFocusChanged(bool active)
        {
            Toast(active ? "CAFFEINE FOCUS: the clock and every timer slow down for 20 seconds." : "Caffeine Focus wore off.");
        }

        // ------------------------------------------------------------------ helpers

        private bool BlockingPanelOpen()
        {
            return summaryPanel.activeSelf || rulesPanel.activeSelf || archivePanel.activeSelf || cafe.IsOpen ||
                   (DayBriefingAndTvOverlay.Instance != null && DayBriefingAndTvOverlay.Instance.IsOpen);
        }

        private void RingPhone(string message)
        {
            incomingCall = true;
            call.SetHeader(SofiaCallPanel.PhoneHeader); // a ringing phone is always a phone call
            // In the office the real 3D phone rings (WP2 RingingPhoneEffect checks IsPhoneRinging); WP4's own ring is
            // only the fallback for the test scene.
            if (RingingPhoneEffect.Instance != null) RingingPhoneEffect.Instance.TriggerImmediateRing();
            else WP4Audio.StartRinging();
            Toast(message);
        }

        private void SetStep(Step step)
        {
            CurrentStep = step;
            if (objectiveText != null) objectiveText.text = ObjectiveFor(step);
            lastHudObjective = null; // push the new objective to the office HUD on the next frame
            OnStepChanged?.Invoke(step);
        }

        /// <summary>Short objective for the office HUD's objective pill, in the same style as WP3's Case 01 steps.</summary>
        private string PillObjective()
        {
            const string tag = "<color=#69F0AE>[CASE 02 · {0}/11]</color>  ";
            switch (CurrentStep)
            {
                case Step.Rules:
                    return ferrettiCallDone
                        ? string.Format(tag, 1) + "Turn Right (►) → Open the MANUAL: 2 new MDHA pages"
                        : string.Format(tag, 1) + "Day 2 · Answer the ringing Desk Phone";
                case Step.AlexCallback:     return string.Format(tag, 2) + "Answer the Desk Phone: Alex Moretti";
                case Step.FirstCall:        return string.Format(tag, 3) + "Sofia Romano is at your desk";
                case Step.InvestigateVideo: return string.Format(tag, 4) + "Click the 3D Monitor → HealthGram: who is behind the video?";
                case Step.AuditComments:    return string.Format(tag, 5) + "Click the 3D Monitor → Audit the comments: real or bot?";
                case Step.ArchiveDrawer:    return archiveCallDone
                                                ? string.Format(tag, 6) + "Open Drawer B-03 of the filing cabinet (archive, 2024)"
                                                : string.Format(tag, 6) + "Answer the Desk Phone: Director Ferretti";
                case Step.Cafe:             return string.Format(tag, 7) + "Lunch: click the Office door → Caffè Aurora";
                case Step.Interrogation:    return string.Format(tag, 8) + "Sofia is back → OBJECTION! (call her if she left)";
                case Step.FixPermissions:   return string.Format(tag, 9) + "Desk Phone → Fix Sofia's permissions. Data is leaking!";
                case Step.LinkToAlex:       return string.Format(tag, 10) + "Desk Phone → Connect \"Allow All\" to Alex's case";
                case Step.SecondLook:       return string.Format(tag, 11) + "Answer Sofia → rewatch the video on the 3D Monitor";
                case Step.Complete:         return "<color=#69F0AE>[CASE 02 ✓]</color>  Sofia's case is closed";
                default:                    return null;
            }
        }

        /// <summary>
        /// Shows Sofia's objective in the office HUD's objective pill (built by WP3's CaseZeroHUD). The pill only knows the
        /// MissionState, and the state stays Sofia_Ready for the whole case, so WP4 writes the current step into it.
        /// </summary>
        private void UpdateHudObjective()
        {
            CheckRumorCrisis();
            if (!hasOffice) return;
            MissionManager mm = MissionManager.Instance;
            if (mm == null || mm.CurrentState != MissionState.Sofia_Ready) return;

            string text = DailyBriefClipboard.IsPending
                ? CaseZeroHUD.FormatObjective("DAY 2", DailyBriefClipboard.PendingObjectiveTitle + "||" + DailyBriefClipboard.PendingObjectiveHint)
                : (CurrentStep == Step.NotStarted
                    ? CaseZeroHUD.FormatObjective("DAY 1", "Head home||Click the office door")
                    : PillObjective());
            if (string.IsNullOrEmpty(text)) return;

            if (hudObjectiveText == null)
            {
                GameObject pill = GameObject.Find("ObjectivePill"); // only found while the pill is visible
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

        public static string ObjectiveFor(Step step)
        {
            switch (step)
            {
                case Step.Rules:            return "CASE 02 (SOFIA): Read the new pages of the manual.";
                case Step.AlexCallback:     return "CASE 02 (SOFIA): Alex Moretti is calling.";
                case Step.FirstCall:        return "CASE 02 (SOFIA): Sofia rushes into Room 504.";
                case Step.InvestigateVideo: return "CASE 02 (SOFIA): HealthGram on the computer. Who is behind the viral video?";
                case Step.AuditComments:    return "CASE 02 (SOFIA): Are the millions real? Audit the comments on the computer.";
                case Step.ArchiveDrawer:    return "CASE 02 (SOFIA): Ferretti remembers Giulia's name. Answer the phone, then open Drawer B-03.";
                case Step.Cafe:             return "CASE 02 (SOFIA): Lunch at Caffè Aurora. Help Luca with his search.";
                case Step.Interrogation:    return "CASE 02 (SOFIA): Sofia is back. 3 rounds (Sofia, Vito, Sofia) before her patience runs out!";
                case Step.FixPermissions:   return "CASE 02 (SOFIA): Fix the permissions on Sofia's VitaPulse account (on your PC). Her data is leaking!";
                case Step.LinkToAlex:       return "CASE 02 (SOFIA): Connect Sofia's \"Allow All\" to Alex's case.";
                case Step.SecondLook:       return "CASE 02 (SOFIA): Answer Sofia, then watch the viral video again. Look at every frame.";
                case Step.Complete:         return "CASE 02 CLOSED. Daniel Conti is next.";
                default:                    return "";
            }
        }

        private IEnumerator AfterDelay(float seconds, Action action)
        {
            yield return new WaitForSeconds(seconds);
            action?.Invoke();
        }

        private void Toast(string message)
        {
            if (CaseZeroHUD.Instance != null)
            {
                CaseZeroHUD.Instance.ShowToast(message);
                return;
            }
            toastText.text = message;
            toastText.gameObject.SetActive(true);
            toastText.transform.SetAsLastSibling();
            toastHideTime = Time.time + 4.5f;
        }

        private void ShowSplash(string text)
        {
            if (CaseZeroHUD.Instance != null)
            {
                CaseZeroHUD.Instance.TriggerObjectionSplash(text);
                return;
            }
            WP4Audio.Play("objection_sting", 0.9f);
            splash.GetComponentInChildren<Text>().text = text;
            splash.SetActive(true);
            splash.transform.SetAsLastSibling();
            StartCoroutine(AfterDelay(1.2f, () => splash.SetActive(false)));
        }

        private void UpdateShiftStrip()
        {
            if (shiftText == null || !shiftStrip.activeSelf) return;
            string focus = Shift.IsFocusActive
                ? $"<color=#7DD3FC>FOCUS {Mathf.CeilToInt(Shift.FocusTimeRemaining)}s</color>"
                : (Shift.FocusCooldownRemaining > 0.5f ? $"Coffee in {Mathf.CeilToInt(Shift.FocusCooldownRemaining)}s" : "Coffee ready");
            if (Shift.IsWaterActive) focus += $"   <color=#93C5FD>Water {Mathf.CeilToInt(Shift.WaterTimeRemaining)}s</color>";
            if (Shift.IsEyeBreakActive) focus += $"   <color=#A7F3D0>Eye break {Mathf.CeilToInt(Shift.EyeBreakTimeRemaining)}s</color>";
            bool late = Shift.InOvertime || Shift.MinutesLeft < 45f;
            string clock = late ? $"<color=#FF6B6B><b>{Shift.ClockText}</b></color>" : $"<b>{Shift.ClockText}</b>";
            shiftText.text = $"DAY 2  ·  CASE 02  ·  SOFIA     {clock} <size=12>(shift ends {SofiaShift.DeadlineText})</size>     {focus}";

            float r = Shift.Rumor / 100f;
            rumorFill.anchorMax = new Vector2(r, 1f);
            rumorFillImage.color = r < 0.35f ? WP4UI.AccentSage : (r < 0.65f ? WP4UI.AccentOchre : WP4UI.AccentBurgundy);
            rumorLabel.text = $"#VitaPulse trending  {Mathf.RoundToInt(Shift.Rumor)}%";
        }

        // ------------------------------------------------------------------ UI building

        private void BuildShiftStrip()
        {
            RectTransform strip = WP4UI.MakePanel(canvas.transform, "ShiftStrip", new Color(0.06f, 0.08f, 0.11f, 0.92f), false);
            strip.anchorMin = strip.anchorMax = new Vector2(0.5f, 1f);
            strip.pivot = new Vector2(0.5f, 1f);
            strip.sizeDelta = new Vector2(900f, 44f);
            strip.anchoredPosition = new Vector2(0f, -64f);
            shiftStrip = strip.gameObject;

            shiftText = WP4UI.MakeText(strip, "", 15, WP4UI.PaperWhite, TextAnchor.MiddleLeft);
            RectTransform st = shiftText.rectTransform;
            st.anchorMin = Vector2.zero;
            st.anchorMax = new Vector2(0.62f, 1f);
            st.offsetMin = new Vector2(14f, 0f);
            st.offsetMax = Vector2.zero;

            // Rumor Meter bar
            RectTransform track = WP4UI.MakePanel(strip, "RumorTrack", new Color(1f, 1f, 1f, 0.12f), false);
            track.anchorMin = new Vector2(0.63f, 0.18f);
            track.anchorMax = new Vector2(0.985f, 0.82f);
            track.offsetMin = track.offsetMax = Vector2.zero;
            rumorFill = WP4UI.MakePanel(track, "RumorFill", WP4UI.AccentSage, false);
            rumorFill.anchorMin = Vector2.zero;
            rumorFill.anchorMax = new Vector2(0.2f, 1f);
            rumorFill.offsetMin = rumorFill.offsetMax = Vector2.zero;
            rumorFillImage = rumorFill.GetComponent<Image>();
            rumorLabel = WP4UI.MakeText(track, "", 13, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            WP4UI.Fill(rumorLabel.rectTransform);
            rumorLabel.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.7f);
        }

        private void BuildActionBar()
        {
            RectTransform bar = WP4UI.MakePanel(canvas.transform, "Case02Bar", new Color(0.08f, 0.10f, 0.14f, 0.9f));
            bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.sizeDelta = new Vector2(1240f, 96f);
            bar.anchoredPosition = new Vector2(0f, 14f);
            actionBar = bar.gameObject;

            objectiveText = WP4UI.MakeText(bar, "", 15, WP4UI.PaperWhite, TextAnchor.MiddleLeft);
            RectTransform ot = objectiveText.rectTransform;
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
            WP4UI.MakeButton(buttons, "Computer (HealthGram)", WP4UI.AccentSage, WP4UI.PaperWhite, HandleComputer, 34f);
            WP4UI.MakeButton(buttons, "Coffee (Focus)", WP4UI.AccentOchre, WP4UI.PaperWhite, DrinkCoffee, 34f);
            WP4UI.MakeButton(buttons, "Manual (rules)", new Color(0.30f, 0.27f, 0.45f, 1f), WP4UI.PaperWhite, () => ShowRules(false), 34f);
            WP4UI.MakeButton(buttons, "Drawer B-03", new Color(0.36f, 0.30f, 0.22f, 1f), WP4UI.PaperWhite, HandleDrawerC, 34f);
            WP4UI.MakeButton(buttons, "Caffè Aurora", new Color(0.36f, 0.23f, 0.16f, 1f), WP4UI.PaperWhite, HandleCafe, 34f);
            Button mute = WP4UI.MakeButton(buttons, "Sound: ON", new Color(0.25f, 0.27f, 0.32f, 1f), WP4UI.PaperWhite, null, 34f);
            muteLabel = mute.GetComponentInChildren<Text>();
            mute.onClick.AddListener(() => muteLabel.text = WP4Audio.ToggleMute() ? "Sound: OFF" : "Sound: ON");
        }

        private void BuildToast()
        {
            toastText = WP4UI.MakeText(canvas.transform, "", 15, new Color(1f, 0.92f, 0.7f, 1f), TextAnchor.MiddleCenter);
            Outline outline = toastText.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            RectTransform tr = toastText.rectTransform;
            tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0f);
            tr.pivot = new Vector2(0.5f, 0f);
            tr.sizeDelta = new Vector2(1000f, 40f);
            tr.anchoredPosition = new Vector2(0f, 120f);
            toastText.gameObject.SetActive(false);
        }

        private void BuildMistakeSlip()
        {
            RectTransform slip = WP4UI.MakePanel(canvas.transform, "RumorSlip", new Color(0.72f, 0.13f, 0.16f, 0.97f), false);
            slip.anchorMin = slip.anchorMax = new Vector2(1f, 1f);
            slip.pivot = new Vector2(1f, 1f);
            slip.sizeDelta = new Vector2(380f, 100f);
            slip.anchoredPosition = new Vector2(-20f, -120f);
            slip.localRotation = Quaternion.Euler(0f, 0f, 3f);
            mistakeSlip = slip.gameObject;
            mistakeText = WP4UI.MakeText(slip, "", 15, Color.white);
            WP4UI.Fill(mistakeText.rectTransform, 14f);
            mistakeSlip.SetActive(false);
        }

        private void BuildSplash()
        {
            RectTransform s = WP4UI.MakePanel(canvas.transform, "ObjectionSplash", new Color(0.49f, 0.15f, 0.16f, 0.85f), false);
            WP4UI.Center(s, new Vector2(1400f, 200f));
            s.localRotation = Quaternion.Euler(0f, 0f, -6f);
            Text t = WP4UI.MakeText(s, "OBJECTION!", 90, Color.white, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            WP4UI.Fill(t.rectTransform);
            t.gameObject.AddComponent<Outline>().effectColor = Color.black;
            splash = s.gameObject;
            splash.SetActive(false);
        }

        /// <summary>Archive warning letter — styled identically to Alex's citizen letters (CaseZeroHUD.BuildDocModal).</summary>
        private void BuildArchivePanel()
        {
            Sprite rounded = Case01IconLibrary.CrispCardSprite;
            Color paperBorder = new Color(0.68f, 0.62f, 0.52f, 1f);

            RectTransform dim = WP4UI.MakePanel(canvas.transform, "ArchivePanel", new Color(0.03f, 0.02f, 0.03f, 0.62f));
            WP4UI.Fill(dim);
            archivePanel = dim.gameObject;

            RectTransform window = WP4UI.MakePanel(dim, "Letter", WP4UI.PaperBase);
            WP4UI.Center(window, new Vector2(740f, 520f));
            if (rounded != null) { Image wi = window.GetComponent<Image>(); wi.sprite = rounded; wi.type = Image.Type.Sliced; }
            Outline wOut = window.gameObject.AddComponent<Outline>();
            wOut.effectColor = paperBorder; wOut.effectDistance = new Vector2(1.5f, -1.5f);
            Shadow wSh = window.gameObject.AddComponent<Shadow>();
            wSh.effectColor = new Color(0f, 0f, 0f, 0.45f); wSh.effectDistance = new Vector2(0f, -8f);

            VerticalLayoutGroup lay = window.gameObject.AddComponent<VerticalLayoutGroup>();
            lay.padding = new RectOffset(28, 28, 22, 20);
            lay.spacing = 12;
            lay.childControlWidth = true; lay.childForceExpandWidth = true;
            lay.childControlHeight = true; lay.childForceExpandHeight = false;

            // Burgundy Document Title (matches CaseZeroHUD BuildDocModal)
            Text title = WP4UI.MakeText(window, "ARCHIVE LETTER  ·  DRAWER B-03 (2024)", 19, WP4UI.AccentBurgundy, TextAnchor.MiddleLeft, FontStyle.Bold);
            LayoutElement titleLe = title.gameObject.AddComponent<LayoutElement>();
            titleLe.minHeight = 32f; titleLe.preferredHeight = 32f;

            // Crisp Divider Line
            RectTransform divider = WP4UI.MakePanel(window, "Divider", paperBorder, false);
            LayoutElement divLe = divider.gameObject.AddComponent<LayoutElement>();
            divLe.minHeight = 2f; divLe.preferredHeight = 2f;

            // Inner Parchment Letter Sheet (matches CaseZeroHUD DocScrollBox)
            RectTransform sheet = WP4UI.MakePanel(window, "LetterSheet", WP4UI.PaperWhite, false);
            if (rounded != null) { Image si = sheet.GetComponent<Image>(); si.sprite = rounded; si.type = Image.Type.Sliced; }
            Outline sOut = sheet.gameObject.AddComponent<Outline>();
            sOut.effectColor = new Color(0.76f, 0.69f, 0.59f, 0.85f); sOut.effectDistance = new Vector2(1f, -1f);
            LayoutElement sheetLe = sheet.gameObject.AddComponent<LayoutElement>();
            sheetLe.minHeight = 260f; sheetLe.flexibleHeight = 1f;

            Text body = WP4UI.MakeText(sheet,
                "<color=#631F2C><b>MEDORA DIGITAL HEALTH AUTHORITY</b></color>\n<size=13><color=#5B5248>Consumer Protection Office  ·  Official Archive Copy</color></size>\n\n" +
                "<b>To:</b> Giulia Vale (@giulia.glows)\n" +
                "<b>Re:</b> Warning — undisclosed paid promotion (2024)\n\n" +
                "Our review found several of your posts promoting a detox tea that were paid for, but shown to your followers as " +
                "personal stories, with no #ad label. The posts were arranged through your agency, <b>Clickora Media</b>.\n\n" +
                "Paid posts must be clearly labelled as advertising. This letter is a formal warning.",
                15, WP4UI.InkPrimary);
            body.lineSpacing = 1.32f;
            RectTransform br = body.rectTransform;
            br.anchorMin = Vector2.zero;
            br.anchorMax = Vector2.one;
            br.offsetMin = new Vector2(24f, 20f);
            br.offsetMax = new Vector2(-24f, -20f);

            // Footer Action Button
            Button collect = WP4UI.MakeButton(window, "Collect the letter as evidence", WP4UI.AccentSage, Color.white, CollectArchiveLetter, 44f);
            if (rounded != null) { Image ci = collect.GetComponent<Image>(); ci.sprite = rounded; ci.type = Image.Type.Sliced; }
            collect.GetComponentInChildren<Text>().fontStyle = FontStyle.Bold;
            collect.gameObject.AddComponent<UIHoverFX>().Configure(1.02f);
            LayoutElement cLe = collect.GetComponent<LayoutElement>() ?? collect.gameObject.AddComponent<LayoutElement>();
            cLe.minHeight = 44f; cLe.preferredHeight = 44f;

            archivePanel.SetActive(false);
        }

        private void BuildRulesPanel()
        {
            RectTransform dim = WP4UI.MakePanel(canvas.transform, "RulesPanel", new Color(0f, 0f, 0f, 0.6f));
            WP4UI.Fill(dim);
            rulesPanel = dim.gameObject;

            RectTransform window = WP4UI.MakePanel(dim, "Window", WP4UI.PaperBase);
            WP4UI.Center(window, new Vector2(780f, 540f));

            RectTransform header = WP4UI.MakePanel(window, "Header", new Color(0.30f, 0.27f, 0.45f, 1f), false);
            WP4UI.TopBand(header, 44f);
            Text h = WP4UI.MakeText(header, "<b>INVESTIGATION MANUAL</b>  ·  New pages from the Medora Digital Health Authority (MDHA)",
                                    15, WP4UI.PaperWhite, TextAnchor.MiddleLeft);
            WP4UI.Fill(h.rectTransform, 14f);

            Text body = WP4UI.MakeText(window,
                "<b>RULE #7  ·  POPULARITY IS NOT PROOF</b>\n" +
                "Views, likes and shares measure attention, not medical evidence. Engagement can be bought: " +
                "check for new accounts, missing profile photos and copy-paste comments.\n" +
                "<size=12><i>Based on EU consumer-protection rules against fake reviews and fake endorsements.</i></size>\n\n" +
                "<b>RULE #8  ·  ONLY THE PERMISSIONS A FEATURE NEEDS</b>\n" +
                "An app may only ask for the data its stated feature really needs. A personal health diary needs the health " +
                "records you choose to add, not your contacts, your location all day or your microphone.\n" +
                "<size=12><i>Based on the GDPR principle of data minimisation (Article 5).</i></size>\n\n" +
                "<b>Reminder · Rule #3</b>: a post that is paid for but not disclosed is a hidden advertisement.",
                15, WP4UI.InkPrimary);
            RectTransform br = body.rectTransform;
            br.anchorMin = Vector2.zero;
            br.anchorMax = Vector2.one;
            br.offsetMin = new Vector2(28f, 80f);
            br.offsetMax = new Vector2(-28f, -60f);

            Button ok = WP4UI.MakeButton(window, "Got it", WP4UI.AccentSage, Color.white, CloseRules, 44f);
            RectTransform okr = ok.GetComponent<RectTransform>();
            okr.anchorMin = okr.anchorMax = new Vector2(0.5f, 0f);
            okr.pivot = new Vector2(0.5f, 0f);
            okr.sizeDelta = new Vector2(260f, 44f);
            okr.anchoredPosition = new Vector2(0f, 22f);
            rulesButtonLabel = ok.GetComponentInChildren<Text>();

            rulesPanel.SetActive(false);
        }

        private void BuildLinkPanel()
        {
            Sprite rounded = Case01IconLibrary.CrispCardSprite;
            Color wine = new Color(0.388f, 0.122f, 0.173f, 1f);
            Color gold = new Color(0.761f, 0.600f, 0.278f, 1f);
            Color paperBorder = new Color(0.68f, 0.62f, 0.52f, 1f);

            RectTransform dim = WP4UI.MakePanel(canvas.transform, "LinkPanel", new Color(0.03f, 0.02f, 0.03f, 0.60f));
            WP4UI.Fill(dim);
            linkPanel = dim.gameObject;

            RectTransform window = WP4UI.MakePanel(dim, "Window", new Color(0.961f, 0.941f, 0.902f, 1f));
            window.anchorMin = window.anchorMax = new Vector2(0.5f, 0.5f);
            window.pivot = new Vector2(0.5f, 0.5f);
            window.sizeDelta = new Vector2(760f, 440f);
            window.anchoredPosition = Vector2.zero;
            if (rounded != null) { Image wi = window.GetComponent<Image>(); wi.sprite = rounded; wi.type = Image.Type.Sliced; }
            Outline wOut = window.gameObject.AddComponent<Outline>();
            wOut.effectColor = paperBorder; wOut.effectDistance = new Vector2(1.5f, -1.5f);
            Shadow wSh = window.gameObject.AddComponent<Shadow>();
            wSh.effectColor = new Color(0f, 0f, 0f, 0.48f); wSh.effectDistance = new Vector2(0f, -10f);
            linkWindow = window;

            VerticalLayoutGroup winLay = window.gameObject.AddComponent<VerticalLayoutGroup>();
            winLay.padding = new RectOffset(0, 0, 0, 0);
            winLay.spacing = 0;
            winLay.childControlWidth = true; winLay.childForceExpandWidth = true;
            winLay.childControlHeight = true; winLay.childForceExpandHeight = false;

            ContentSizeFitter csf = window.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Wine/Gold Header Band
            RectTransform hdr = WP4UI.MakePanel(window, "Header", wine, false);
            WP4UI.SetLayout(hdr.gameObject, 50f);
            RectTransform goldRule = WP4UI.MakePanel(hdr, "GoldRule", gold, false);
            goldRule.anchorMin = new Vector2(0f, 0f); goldRule.anchorMax = new Vector2(1f, 0f); goldRule.pivot = new Vector2(0.5f, 0f);
            goldRule.sizeDelta = new Vector2(0f, 2f); goldRule.anchoredPosition = Vector2.zero;

            Text hdrL = WP4UI.MakeText(hdr, "<b>CONNECT THE EVIDENCE</b>", 16, Color.white, TextAnchor.MiddleLeft);
            RectTransform hlRt = hdrL.rectTransform;
            hlRt.anchorMin = Vector2.zero; hlRt.anchorMax = new Vector2(0.65f, 1f);
            hlRt.offsetMin = new Vector2(22f, 2f); hlRt.offsetMax = Vector2.zero;

            Text hdrR = WP4UI.MakeText(hdr, "CASE 02  →  CASE 01", 12, new Color(0.90f, 0.83f, 0.72f, 1f), TextAnchor.MiddleRight, FontStyle.Bold);
            RectTransform hrRt = hdrR.rectTransform;
            hrRt.anchorMin = new Vector2(0.65f, 0f); hrRt.anchorMax = Vector2.one;
            hrRt.offsetMin = Vector2.zero; hrRt.offsetMax = new Vector2(-22f, 2f);

            // Inner Body Container
            RectTransform body = WP4UI.MakeEmpty(window, "Body");
            VerticalLayoutGroup bLay = body.gameObject.AddComponent<VerticalLayoutGroup>();
            bLay.padding = new RectOffset(24, 24, 18, 20);
            bLay.spacing = 12;
            bLay.childControlWidth = true; bLay.childForceExpandWidth = true;
            bLay.childControlHeight = true; bLay.childForceExpandHeight = false;

            // Red-Thread Two-Node Connection Row (Day 2 Sofia —●— Day 1 Alex)
            RectTransform nodesRow = WP4UI.MakeEmpty(body, "NodesRow");
            HorizontalLayoutGroup nLay = WP4UI.AddHorizontal(nodesRow.gameObject, 8);
            nLay.childForceExpandWidth = false;
            nLay.childAlignment = TextAnchor.MiddleCenter;
            WP4UI.SetLayout(nodesRow.gameObject, 66f);

            RectTransform leftNode = WP4UI.MakePanel(nodesRow, "LeftNode", WP4UI.PaperWhite, false);
            if (rounded != null) { Image lni = leftNode.GetComponent<Image>(); lni.sprite = rounded; lni.type = Image.Type.Sliced; }
            Outline lnOut = leftNode.gameObject.AddComponent<Outline>();
            lnOut.effectColor = paperBorder; lnOut.effectDistance = new Vector2(1f, -1f);
            leftNode.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Text leftNodeTxt = WP4UI.MakeText(leftNode,
                "<size=11><color=#631F2C><b>DAY 2 · SOFIA</b></color></size>\nPressed <b>\"Allow All\"</b> on VitaPulse",
                13, WP4UI.InkPrimary, TextAnchor.MiddleLeft);
            leftNodeTxt.lineSpacing = 1.2f;
            WP4UI.Fill(leftNodeTxt.rectTransform, 12f);

            Text thread = WP4UI.MakeText(nodesRow, "<b>—●—</b>", 16, new Color(0.62f, 0.11f, 0.14f, 1f), TextAnchor.MiddleCenter);
            LayoutElement thLe = thread.gameObject.AddComponent<LayoutElement>();
            thLe.minWidth = 54f; thLe.preferredWidth = 54f; thLe.flexibleWidth = 0f;

            RectTransform rightNode = WP4UI.MakePanel(nodesRow, "RightNode", new Color(0.94f, 0.91f, 0.85f, 1f), false);
            if (rounded != null) { Image rni = rightNode.GetComponent<Image>(); rni.sprite = rounded; rni.type = Image.Type.Sliced; }
            Outline rnOut = rightNode.gameObject.AddComponent<Outline>();
            rnOut.effectColor = new Color(0.62f, 0.11f, 0.14f, 0.65f); rnOut.effectDistance = new Vector2(1.2f, -1.2f);
            rightNode.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            linkRightNodeImg = rightNode.GetComponent<Image>();
            linkRightNodeText = WP4UI.MakeText(rightNode, "", 13, WP4UI.InkPrimary, TextAnchor.MiddleLeft);
            linkRightNodeText.lineSpacing = 1.2f;
            WP4UI.Fill(linkRightNodeText.rectTransform, 12f);
            ResetLinkRightNode();

            // Prompt Line
            Text prompt = WP4UI.MakeText(body, "<b>WHICH EVIDENCE FROM ALEX'S CASE MAKES THAT CHOICE MORE WORRYING?</b>", 12, new Color(0.37f, 0.33f, 0.29f, 1f));
            WP4UI.SetLayout(prompt.gameObject, 18f);

            // Feedback Card (collapsed when empty so zero dead void!)
            RectTransform fbCard = WP4UI.MakeCard(body, new Color(0.93f, 0.96f, 0.94f, 1f), 4, 12);
            if (rounded != null) { Image fbi = fbCard.GetComponent<Image>(); fbi.sprite = rounded; fbi.type = Image.Type.Sliced; }
            Outline fbOut = fbCard.gameObject.AddComponent<Outline>();
            fbOut.effectColor = paperBorder; fbOut.effectDistance = new Vector2(1f, -1f);
            linkFeedback = WP4UI.MakeText(fbCard, "", 13, WP4UI.AccentSage);
            linkFeedback.lineSpacing = 1.25f;
            linkFeedbackObj = fbCard.gameObject;
            linkFeedbackObj.SetActive(false);

            // Options / Continue Container (auto-sizes cleanly!)
            linkButtons = WP4UI.MakeEmpty(body, "Options");
            VerticalLayoutGroup oLay = linkButtons.gameObject.AddComponent<VerticalLayoutGroup>();
            oLay.spacing = 7;
            oLay.childControlWidth = true; oLay.childForceExpandWidth = true;
            oLay.childControlHeight = true; oLay.childForceExpandHeight = false;

            linkPanel.SetActive(false);
        }

        private void BuildSummaryPanel()
        {
            RectTransform dim = WP4UI.MakePanel(canvas.transform, "SummaryPanel", new Color(0f, 0f, 0f, 0.6f));
            WP4UI.Fill(dim);
            summaryPanel = dim.gameObject;

            RectTransform window = WP4UI.MakePanel(dim, "Window", WP4UI.PaperBase);
            WP4UI.Center(window, new Vector2(820f, 580f));
            summaryText = WP4UI.MakeText(window, "", 16, WP4UI.InkPrimary, TextAnchor.UpperCenter);
            RectTransform st = summaryText.rectTransform;
            st.anchorMin = Vector2.zero;
            st.anchorMax = Vector2.one;
            st.offsetMin = new Vector2(30f, 80f);
            st.offsetMax = new Vector2(-30f, -30f);

            Button next = WP4UI.MakeButton(window, "Continue: Daniel's case", WP4UI.AccentSage, Color.white, FinishCase, 44f);
            RectTransform nr = next.GetComponent<RectTransform>();
            nr.anchorMin = nr.anchorMax = new Vector2(0.5f, 0f);
            nr.pivot = new Vector2(0.5f, 0f);
            nr.sizeDelta = new Vector2(320f, 44f);
            nr.anchoredPosition = new Vector2(0f, 24f);

            summaryPanel.SetActive(false);
        }
    }
}
