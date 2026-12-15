using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using HealthFiles.WP4;

namespace HealthFiles.WP5
{
    /// <summary>
    /// WP5, Day 3 (Thursday): Daniel Conti and the false portal (Case Zero Screenplay, scenes 3.1 - 3.11).
    ///
    /// PART 1: 3.1 Ferretti's briefing + Rule #4 / Rule #9, 3.2 Sofia's and Luca's morning messages,
    /// 3.3 Daniel's call, 3.4 the printer jam that prints Daniel's two links.
    /// PART 2: 3.5 which portal is real, 3.6 inside the portal (DanielPortalPanel).
    /// PART 3: 3.7 spot the difference (DanielScreenshotPanel), 3.8 Vito's two rounds, 3.9 Daniel's teach-back.
    /// PART 4: 3.10 Marta at Caffè Aurora (3D café with Marta + MartaCafePanel), 3.11 the board, the 17:00 report,
    /// the hallway TV and the hand-over to Day 4 (MissionState.FinalBoard_Ready).
    /// RUMOR CRISIS: if the shared Rumor Meter reaches 100%, #VitaPulse trends nationwide: Ferretti calls, the meter
    /// falls back to 85% once, and Daniel's day can no longer end well (his Day 4 callback is the bad one).
    ///
    /// How it plugs in (same pattern as WP4's SofiaCaseController and Day 4's FinalDayController):
    /// - Creates itself in any scene with a MissionManager and starts at MissionState.Daniel_Ready
    ///   (Sofia's case ends with SetState(Daniel_Ready)).
    /// - MissionManager.HandleInteractableClicked asks TryHandleInteractable first (desk phone, manual, computer).
    /// - RingingPhoneEffect rings the 3D phone while IsPhoneRinging is true.
    /// - The shift clock, Caffeine Focus and the shared Rumor Meter reuse WP4's SofiaShift.
    /// - Daniel's lines come from Resources/Data/daniel_lines.json through DialogueManager (guided / independent).
    /// </summary>
    public class DanielCaseController : MonoBehaviour
    {
        public enum Step
        {
            NotStarted,
            Briefing,     // 3.1 day card + Ferretti in the meeting room
            Rules,        // 3.1 manual: Rule #4 and Rule #9
            SofiaCall,    // 3.2 Sofia's morning call, then Luca's text
            DanielCall,   // 3.3 Daniel calls about the screenshot
            Printer,      // 3.4 clear the paper jam: Daniel's link list prints
            Portal,       // 3.5 which portal is real? (PC browser)
            PortalInside, // 3.6 find the hospital's guidance before the session expires
            Difference,   // 3.7 spot the difference (DanielScreenshotPanel)
            Vito,         // 3.8 Vito's sponsored banner: two objection rounds
            TeachBack,    // 3.9 Daniel calls: put the three checks in order
            Marta,        // 3.10 15:00 at Caffè Aurora with Marta
            Board,        // 3.11 pin the day's evidence, then the 17:00 report and the TV
            Complete
        }

        public static DanielCaseController Instance { get; private set; }
        public const string AutoDanielSessionKey = "WP5_AutoStartDanielInOffice";
        private const string Npc = "daniel";
        private const string DanielName = "Daniel Conti";

        public Step CurrentStep { get; private set; } = Step.NotStarted;
        public bool IsPhoneRinging => incomingCall;
        public SofiaShift Shift { get; private set; }

        private bool hasOffice;
        private bool subscribed;
        private bool incomingCall;
        private bool printerHooked;

        private Canvas canvas;
        private SofiaCallPanel call;
        private DanielPortalPanel portal;
        private DanielScreenshotPanel screenshot;
        private MartaCafePanel martaPanel;
        private GameObject boardPanel;
        private RectTransform boardListStack;
        private bool rumorCrisis;
        private bool crisisCallPending;
        private int vitoRound;
        private int teachIndex;
        private GameObject rulesPanel;
        private GameObject printoutPanel;
        private GameObject shiftStrip;
        private Text shiftText;
        private Text toastText;
        private float toastHideTime;
        private Text hudObjectiveText;
        private string lastHudObjective;

        /// <summary>Day 3 goals for the HUD list and the 17:00 report (expected vs done).</summary>
        private static readonly (string id, string label)[] Day3Goals =
        {
            ("d3_printer",    "Clear the printer: Daniel's two links"),
            ("d3_portal",     "Find the real San Rocco portal"),
            ("d3_guidance",   "Find the hospital's guidance on health apps"),
            ("d3_difference", "Spot the three changes in Daniel's screenshot"),
            ("d3_vito",       "Answer Vito with evidence"),
            ("d3_teach",      "Teach Daniel the three checks"),
            ("d3_marta",      "15:00 at Caffè Aurora: trace Marta's forward")
        };

        /// <summary>Balanced and Independent players get the goals as questions, not steps.</summary>
        private static readonly (string id, string label)[] Day3GoalsOpen =
        {
            ("d3_printer",    "Get Daniel's two links"),
            ("d3_portal",     "Which hospital portal is the real one?"),
            ("d3_guidance",   "What does the hospital itself say about health apps?"),
            ("d3_difference", "Is Daniel's screenshot the original?"),
            ("d3_vito",       "Answer Vito, with evidence"),
            ("d3_teach",      "Can Daniel check the next one on his own?"),
            ("d3_marta",      "15:00 at Caffè Aurora: where did Marta's message come from?")
        };

        private static (string id, string label)[] Day3GoalsForPlayer =>
            PersonalizationManager.Instance != null && PersonalizationManager.Instance.Tier != PersonalizationManager.DifficultyTier.Guided
                ? Day3GoalsOpen : Day3Goals;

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
            new GameObject("WP5_DanielCase").AddComponent<DanielCaseController>();
            Debug.Log("[WP5] DanielCaseController added to the scene. It starts at MissionState.Daniel_Ready.");
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            Shift = gameObject.AddComponent<SofiaShift>();
            Shift.CaseLabel = "Daniel's case";
            Shift.OnMistake += HandleMistake;

            canvas = WP4UI.CreateCanvas("WP5_Daniel_Canvas", 21);
            canvas.transform.SetParent(transform, false);
            call = SofiaCallPanel.Create(canvas.transform);
            BuildShiftStrip();
            BuildRulesPanel();
            BuildPrintoutPanel();
            BuildToast();
            portal = DanielPortalPanel.Create(canvas.transform, Shift, Toast, OnPortalVerified, OnGuidanceFound);
            screenshot = DanielScreenshotPanel.Create(canvas.transform, Shift, Toast, OnScreenshotSolved);
            martaPanel = MartaCafePanel.Create(canvas.transform, Shift, Toast, OnLeaveCafe);
            // The PC apps open as windows on the HealthOS desktop, like Day 1's browser.
            Transform portalRoot = portal.transform.Find("DanielBrowser");
            if (portalRoot != null) PcScreenHost.Attach(portalRoot.gameObject, "HealthWire Browser  —  San Rocco Hospital", "browser");
            Transform shotRoot = screenshot.transform.Find("DanielScreenshot");
            if (shotRoot != null) PcScreenHost.Attach(shotRoot.gameObject, "DHIO Mail  —  from Daniel Conti: screenshot.png", "mail");
            BuildBoardPanel();

            Shift.IsClockHeld = () => call.IsOpen || rulesPanel.activeSelf || printoutPanel.activeSelf ||
                                      (CaseZeroHUD.Instance != null && CaseZeroHUD.Instance.HasAnyModalOpen) ||
                                      (screenshot != null && screenshot.IsOpen) ||
                                      (martaPanel != null && martaPanel.IsOpen) ||
                                      (boardPanel != null && boardPanel.activeSelf);
        }

        private void Start()
        {
            hasOffice = FindFirstObjectByType<InteractableObject>() != null;
            TrySubscribe();
            InteractableObject.OnAnyObjectClicked += HandleOfficeObjectClicked;
#if UNITY_EDITOR
            if (UnityEditor.SessionState.GetBool(AutoDanielSessionKey, false))
            {
                UnityEditor.SessionState.SetBool(AutoDanielSessionKey, false);
                StartCoroutine(AutoStartInOfficeRoutine());
            }
#endif
        }

        private void OnDestroy()
        {
            InteractableObject.OnAnyObjectClicked -= HandleOfficeObjectClicked;
            if (subscribed && MissionManager.Instance != null)
                MissionManager.Instance.OnMissionChanged -= HandleMissionChanged;
            if (printerHooked && PrinterJamEffect.Instance != null)
                PrinterJamEffect.Instance.OnJamCleared -= OnPrinterCleared;
            if (Instance == this) Instance = null;
        }

        private void TrySubscribe()
        {
            if (subscribed || MissionManager.Instance == null) return;
            MissionManager.Instance.OnMissionChanged += HandleMissionChanged;
            subscribed = true;
            if (MissionManager.Instance.CurrentState == MissionState.Daniel_Ready) Begin();
        }

        private void HandleMissionChanged(MissionState state, string objective)
        {
            if (state == MissionState.Daniel_Ready) Begin();
        }

        // ------------------------------------------------------------------ editor shortcut (HealthFiles > Play Day 3)

        private IEnumerator AutoStartInOfficeRoutine()
        {
            yield return new WaitForSeconds(0.8f);
            if (MainMenuOverlay.Instance != null) MainMenuOverlay.Instance.StartGame();
            yield return null;
            SkipToDay3Morning();
        }

        /// <summary>
        /// Test shortcut: Alex's and Sofia's evidence, good Day 1 / Day 2 outcomes, Day 2 Rumor Meter, Daniel_Ready.
        /// Nothing is saved.
        /// </summary>
        public static void SkipToDay3Morning()
        {
            EvidenceManager em = EvidenceManager.Instance;
            if (em != null)
            {
                foreach (string id in new[] { "letter_alex", "blog_unverified", "policy_42", "affiliate_link",
                                              "promo_agreement", "fake_engagement", "archive_warning_2024",
                                              "search_ads", "permissions_corrected", "hospital_claim" })
                    em.AddEvidence(id);
            }

            CampaignStateManager campaign = CampaignStateManager.Instance;
            if (campaign != null)
            {
                campaign.SetActiveDay(2);
                campaign.SetNpcOutcome("alex", true);
                campaign.SetNpcOutcome("sofia", true);
                campaign.SetNpcOutcome("luca", true);
                campaign.SetRumor(24f);
            }

            MissionManager mm = MissionManager.Instance;
            if (mm == null)
            {
                if (Instance != null) Instance.Begin();
                return;
            }
            if (!mm.HasCompletedDay1Commute) mm.CompleteDay1CommuteToDay2();
            GameObject skip = GameObject.Find("SkipOnbBtn"); // WP3's Day 1 intake: close it with its own button
            if (skip != null && skip.GetComponent<Button>() != null) skip.GetComponent<Button>().onClick.Invoke();
            mm.SetState(MissionState.Daniel_Ready);
        }

        // ------------------------------------------------------------------ 3.1 briefing and manual

        /// <summary>Starts Case 03. Safe to call more than once.</summary>
        public void Begin()
        {
            if (CurrentStep != Step.NotStarted) return;
            Shift.MakeCurrent(); // from now on Daniel's shift drives SoftTimer and Caffeine Focus
            OfficeAtmosphereController.Instance?.SetMorningDaylightImmediate();

            CampaignStateManager campaign = CampaignStateManager.Instance;
            if (campaign != null)
            {
                campaign.SetActiveDay(3);
                // Forty thousand shares overnight: Day 3 starts at 48% or more (Screenplay 3.1).
                // The screenshot spread overnight; capped at 60% so Day 3 never starts in a crisis.
                campaign.SetRumor(Mathf.Min(Mathf.Max(campaign.RumorMeter, 22f) + 14f, 60f));
            }

            SetStep(Step.Briefing);
            DayBriefingAndTvOverlay overlay = DayBriefingAndTvOverlay.Instance;
            if (hasOffice && overlay != null)
            {
                overlay.ShowDayTitleCard(3, "Thursday · Daniel: The False Portal", "\"An approval nobody gave.\"", () =>
                {
                    overlay.ShowMorningBriefing(
                        3,
                        "\"SAN ROCCO APPROVES VITAPULSE?\"",
                        "A screenshot says San Rocco Hospital APPROVED VitaPulse. Forty thousand shares overnight. If it's real, it's news. If it's fake, someone faked a hospital. Find out which.",
                        Day3GoalsForPlayer,
                        OnBriefingDone,
                        "BACK TO ROOM 504  →",
                        "Two new pages in your Manual: look-alike addresses and the official directory.");
                });
            }
            else
            {
                campaign?.SetDayObjectives(3, Day3GoalsForPlayer);
                OnBriefingDone();
            }
        }

        private void OnBriefingDone()
        {
            SetStep(Step.Rules);
            if (hasOffice) Toast("Turn right to the bookshelf and open the Investigation Manual: Rule #4 and a new Rule #9.");
            else ShowRules();
        }

        private void ShowRules()
        {
            if (CaseZeroHUD.Instance != null)
            {
                WP4Audio.Play("paper_rustle", 0.7f);
                CaseZeroHUD.Instance.OpenBookReader("manual", 5, CloseRules, CurrentStep == Step.Rules ? "Got it" : "Close Book");
                return;
            }
            rulesPanel.SetActive(true);
            rulesPanel.transform.SetAsLastSibling();
            WP4Audio.Play("paper_rustle", 0.6f);
        }

        private void CloseRules()
        {
            rulesPanel.SetActive(false);
            if (CurrentStep != Step.Rules) return;
            SetStep(Step.SofiaCall);
            StartCoroutine(AfterDelay(1.5f, () => RingPhone("Your desk phone is ringing: Sofia Romano.")));
        }

        // ------------------------------------------------------------------ 3.2 old friends, 3.3 Daniel calls

        private void HandlePhone()
        {
            if (!incomingCall)
            {
                Toast("No one is on the line.");
                return;
            }
            incomingCall = false;
            WP4Audio.StopRinging();

            if (CurrentStep == Step.SofiaCall) SofiaMorningCall();
            else if (CurrentStep == Step.DanielCall) DanielCalls();
            else if (CurrentStep == Step.TeachBack) DanielTeachBack();
        }

        /// <summary>Screenplay 3.2: Sofia's callback (good or bad Day 2), then Luca's text message.</summary>
        private void SofiaMorningCall()
        {
            CampaignStateManager campaign = CampaignStateManager.Instance;
            bool good = campaign == null || campaign.GetNpcOutcome("sofia", true);
            string sofia = Line("sofia", good ? "callback_good" : "callback_bad",
                good ? "I turned off the microphone and contacts! And I muted Giulia."
                     : "I shared the hospital screenshot too. Sorry! It looked so official!");
            if (good) sofia += " Daniel's been on the phone with the hospital since seven, by the way.";

            call.SetHeader(SofiaCallPanel.PhoneHeader);
            call.Show("Sofia Romano", "sofia", sofia);
            call.AddChoice("Thanks, Sofia", () =>
            {
                call.Hide();
                bool lucaGood = campaign == null || campaign.GetNpcOutcome("luca", true);
                Toast(lucaGood
                    ? "Text from an unknown number · LUCA: \"Booked my GP for Monday. Deleted the Premium trial. Thanks.\""
                    : "Text from an unknown number · LUCA: \"Still scared about that 82. Paid for Premium, just in case.\"");
                SetStep(Step.DanielCall);
                StartCoroutine(AfterDelay(4.5f, () => RingPhone("Your desk phone is ringing again: Daniel Conti.")));
            });
        }

        /// <summary>Screenplay 3.3: Daniel's call. The screenshot arrives by mail, the link list is stuck in the printer.</summary>
        private void DanielCalls()
        {
            call.SetHeader(SofiaCallPanel.PhoneHeader);
            call.Show(DanielName, Npc,
                Line(Npc, "intro", "I'm looking into VitaPulse's medical claims on an official health portal, but I keep " +
                                   "getting mixed results from different links. It seems confusing.") +
                "\n\nI sent you the screenshot, and the two links I found. I printed them too. I always print.");
            call.SetFeedback("The screenshot is in your mail. The link list is not: it went to the printer.", WP4UI.AccentOchre);
            call.AddChoice("I'll get your list from the printer", () =>
            {
                call.Hide();
                StartShift();
                SetStep(Step.Printer);
                ArmPrinter();
            });
        }

        private void StartShift()
        {
            Shift.Begin(); // 09:00 to 17:00 (Screenplay 3.3: "Clock starts")
            shiftStrip.SetActive(!hasOffice);
        }

        // ------------------------------------------------------------------ 3.4 the printer

        /// <summary>Jams the 3D printer (WP2 PrinterJamEffect); clearing it prints Daniel's two links.</summary>
        private void ArmPrinter()
        {
            PrinterJamEffect printer = PrinterJamEffect.Instance;
            if (printer == null)
            {
                ShowPrintout(); // test scene: no 3D printer
                return;
            }
            if (!printerHooked)
            {
                printer.OnJamCleared += OnPrinterCleared;
                printerHooked = true;
            }
            printer.TriggerJamAgain();
            WP4Audio.Play("wrong_buzz", 0.5f);
            Toast("The printer is blinking red: PRINT JOB INTERRUPTED - CHECK TRAY. Turn left to the printer.");
        }

        private void OnPrinterCleared()
        {
            if (CurrentStep != Step.Printer) return;
            StartCoroutine(AfterDelay(0.8f, ShowPrintout));
        }

        private void ShowPrintout()
        {
            // Close any underlying HUD modal (like the Day 1 crumpled photocopy) so two printer modals never overlap!
            CaseZeroHUD.Instance?.CloseAllModals();
            printoutPanel.SetActive(true);
            printoutPanel.transform.SetAsLastSibling();
            WP4Audio.Play("paper_rustle", 0.7f);
        }

        private void ClosePrintout()
        {
            printoutPanel.SetActive(false);
            if (CurrentStep != Step.Printer) return;
            CampaignStateManager.Instance?.CompleteObjective("d3_printer");
            SetStep(Step.Portal);
            if (hasOffice) Toast("Two addresses for the same hospital. Only one can be real. Go to your PC.");
            else portal.Open(); // test scene: no 3D PC
        }

        // ------------------------------------------------------------------ 3.5 / 3.6 the portal (DanielPortalPanel)

        private void OnPortalVerified()
        {
            SetStep(Step.PortalInside);
        }

        private void OnGuidanceFound()
        {
            SetStep(Step.Difference);
            Toast("Now compare Daniel's screenshot with the official page: click the computer again.");
            if (!hasOffice) screenshot.Open();
        }

        // ------------------------------------------------------------------ 3.7 spot the difference, 3.8 Vito

        private void OnScreenshotSolved()
        {
            SetStep(Step.Vito);
            vitoRound = 0;
            StartCoroutine(AfterDelay(1.2f, VitoBanner));
        }

        /// <summary>Screenplay 3.8: a sponsored banner slides in, Vito waves from it. Two rounds of evidence cards.</summary>
        private void VitoBanner()
        {
            call.SetHeader("SPONSORED BANNER  ·  VitaPulse");
            call.Show("Vito  ·  VitaPulse assistant", "Avatars/vito", vitoRound == 0
                ? "(A sponsored banner slides into the corner of your screen. A cartoon pulse waves at you.)\n\n" +
                  "Hi again! San Rocco LOVES VitaPulse! It's approved! You saw the picture!"
                : "Okay, but doctors totally recommend us! Clinically! Probably!");
            call.SetFeedback("OBJECTION: present the evidence that answers Vito.", WP4UI.AccentOchre);
            call.AddEvidenceChoices(PresentToVito, Day3EvidenceIds);
        }

        private static readonly System.Collections.Generic.HashSet<string> Day3EvidenceIds =
            new System.Collections.Generic.HashSet<string>
            {
                "portal_verified", "clinical_guidance", "screenshot_altered", "marta_chain"
            };

        private void PresentToVito(string evidenceId)
        {
            string needed = vitoRound == 0 ? "screenshot_altered" : "clinical_guidance";
            if (evidenceId != needed)
            {
                Shift.RegisterMistake("that card does not answer Vito's claim", 4f);
                PersonalizationManager.Instance?.RecordMistake(DhliDomain.Reliability, 5);
                call.SetFeedback(vitoRound == 0
                    ? "Vito: \"Nope! The PICTURE says approved!\" (Hint: what did you find when you compared the picture?)"
                    : "Vito: \"Doctors love us, I said!\" (Hint: what does the hospital's own guidance say?)",
                    new Color(0.72f, 0.13f, 0.16f, 1f));
                return;
            }

            Shift.AddRumor(-6f);
            PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Reliability, 6);
            if (vitoRound == 0)
            {
                CaseZeroHUD.Instance?.TriggerObjectionSplash("OBJECTION!");
                call.Say("OBJECTION! That picture was edited. The date is gone and the approval was added.", null);
                call.ClearChoices();
                call.AddChoice("Next", () => { vitoRound = 1; VitoBanner(); });
                return;
            }

            CaseZeroHUD.Instance?.TriggerObjectionSplash("OBJECTION!");
            call.Say("OBJECTION! The hospital's own guidance: no approval, no proven clinical performance.\n\n" +
                     "VITO: ...That's not in my script. Bye!", null);
            call.ClearChoices();
            call.AddChoice("Close the banner", () =>
            {
                call.Hide();
                call.SetHeader(SofiaCallPanel.PhoneHeader);
                CampaignStateManager.Instance?.CompleteObjective("d3_vito");
                SetStep(Step.TeachBack);
                StartCoroutine(AfterDelay(2f, () => RingPhone("Your desk phone is ringing: Daniel Conti.")));
            });
        }

        // ------------------------------------------------------------------ 3.9 Daniel learns the checks

        private static readonly string[] TeachCards =
        {
            "Start from the official directory",
            "Check the exact address and the padlock",
            "Check the date and the exact wording"
        };

        private void DanielTeachBack()
        {
            teachIndex = 0;
            call.SetHeader(SofiaCallPanel.PhoneHeader);
            call.Show(DanielName, Npc,
                Line(Npc, "correct_answer", "The approval wording isn't in the official text, and I didn't check the date " +
                                            "or context of that screenshot.") +
                "\n\nWhat should I check next time?");
            call.SetFeedback("Put the three checks in order: tap them 1, 2, 3.", WP4UI.AccentOchre);
            ShowTeachCards();
        }

        private void ShowTeachCards()
        {
            call.ClearChoices();
            // Shown in a fixed shuffled order so the right order is not the reading order.
            foreach (int i in new[] { 2, 0, 1 })
            {
                int card = i;
                bool done = card < teachIndex;
                call.AddChoice(done ? $"{card + 1}.  {TeachCards[card]}  ✓" : TeachCards[card], () => PickTeachCard(card),
                               done ? (Color?)WP4UI.AccentSage : null, done ? (Color?)Color.white : null);
            }
        }

        private void PickTeachCard(int card)
        {
            if (card < teachIndex) return;
            if (card != teachIndex)
            {
                Shift.RegisterMistake("wrong order for the three checks", 2f);
                PersonalizationManager.Instance?.RecordMistake(DhliDomain.Navigation, 3);
                teachIndex = 0;
                call.SetFeedback("Not in that order. Where did you start this morning? With the directory. Try again.",
                                 new Color(0.72f, 0.13f, 0.16f, 1f));
                ShowTeachCards();
                return;
            }
            teachIndex++;
            WP4Audio.Play("ui_click", 0.6f);
            if (teachIndex < 3)
            {
                call.SetFeedback($"Step {teachIndex} of 3.", WP4UI.AccentSage);
                ShowTeachCards();
                return;
            }

            Shift.AddRumor(-5f);
            PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Navigation, 8);
            CampaignStateManager.Instance?.CompleteObjective("d3_teach");
            call.Say(Line(Npc, "teachback", "Directory, then exact address and padlock, then date and wording.", "portal_verified") +
                     "\n\nDirectory, address, date. I'll print that and put it on the fridge.", Npc);
            call.SetFeedback("Teach-back done.", WP4UI.AccentSage);
            call.ClearChoices();
            call.AddChoice("Bye, Daniel", () =>
            {
                call.Hide();
                SetStep(Step.Marta);
                Toast("Daniel knows the three checks. Coffee break: click the glass office door → Caffè Aurora.");
                if (!hasOffice) HandleCafe();
            });
        }

        // ------------------------------------------------------------------ 3.10 Marta at Caffè Aurora

        private void HandleCafe()
        {
            Shift.JumpClockTo(15 * 60); // Screenplay 3.10: 15:00
            DayTransitionController dt = DayTransitionController.Instance;
            if (hasOffice && dt != null)
            {
                dt.PlayWalkOutThen(() =>
                {
                    CafeAuroraScene.Enter(() => martaPanel.Open(), "marta");
                    dt.ReleaseBlack(0f, returnToDesk: false, delay: 0.65f);
                });
                return;
            }
            if (hasOffice) CafeAuroraScene.Enter(() => martaPanel.Open(), "marta");
            else martaPanel.Open();
        }

        private bool walkedBackFromCafe;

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
            SetStep(Step.Board);
            if (hasOffice) Toast("Back in Room 504. Review today's connections on the Evidence Board to close Day 3.");
            else ShowBoard();
        }

        // ------------------------------------------------------------------ 3.11 the board, the report, the TV

        private void ShowBoard()
        {
            WP4UI.Clear(boardListStack);
            EvidenceManager em = EvidenceManager.Instance;

            AddBoardEvidenceCard("01", "Official Clinical Evidence Guidance",
                "San Rocco Hospital confirmed zero approval or endorsement for VitaPulse.",
                em == null || em.HasEvidence("clinical_guidance"));
            AddBoardEvidenceCard("02", "Altered Approval Screenshot",
                "Date removed, fake \"APPROVED\" banner added, wellness disclaimer cropped off.",
                em == null || em.HasEvidence("screenshot_altered"));
            AddBoardEvidenceCard("03", "Marta's Forwarded Message: Chain Traced",
                "Traced back through Famiglia & Medora Mums to VP Ambassador #114 (Clickora Media).",
                em == null || em.HasEvidence("forward_chain"));

            // Red-String Synthesis Box connecting Days 1-3 to Clickora Media
            RectTransform redBox = WP4UI.MakePanel(boardListStack, "RedStringBox", new Color(0.980f, 0.945f, 0.949f, 1f), false);
            WP4UI.SetLayout(redBox.gameObject, 88f);
            RectTransform redStripe = WP4UI.MakePanel(redBox, "Stripe", new Color(0.620f, 0.145f, 0.188f, 1f), false);
            redStripe.anchorMin = new Vector2(0f, 0f); redStripe.anchorMax = new Vector2(0f, 1f);
            redStripe.pivot = new Vector2(0f, 0.5f); redStripe.sizeDelta = new Vector2(4f, 0f);

            Text redTxt = WP4UI.MakeText(redBox,
                "<size=11><color=#631F2C><b>THE RED STRING  ·  CROSS-CASE LINK</b></color></size>\n" +
                "<size=13>The screenshot claims <b>APPROVED</b>, while San Rocco says <b>NO</b>. Tracing Marta's forward chain leads straight to a <b>Clickora Media</b> ambassador — the same network behind Giulia's contract, the NovaSleep banner, and Luca's search ads.</size>",
                13, new Color(0.20f, 0.14f, 0.14f, 1f), TextAnchor.MiddleLeft);
            redTxt.lineSpacing = 1.22f;
            redTxt.rectTransform.anchorMin = Vector2.zero; redTxt.rectTransform.anchorMax = Vector2.one;
            redTxt.rectTransform.offsetMin = new Vector2(16f, 8f); redTxt.rectTransform.offsetMax = new Vector2(-14f, -8f);

            boardPanel.SetActive(true);
            boardPanel.transform.SetAsLastSibling();
            WP4Audio.Play("paper_rustle", 0.7f);
        }

        private void AddBoardEvidenceCard(string num, string title, string detail, bool collected)
        {
            RectTransform outer = WP4UI.MakePanel(boardListStack, "BoardCard_" + num, new Color(0.831f, 0.780f, 0.698f, 1f), false);
            WP4UI.SetLayout(outer.gameObject, 64f);

            RectTransform inner = WP4UI.MakePanel(outer, "Bg", Color.white, false);
            WP4UI.Fill(inner, 1.2f);

            Color badgeBg = collected ? new Color(0.122f, 0.353f, 0.271f, 1f) : new Color(0.545f, 0.137f, 0.137f, 1f);
            RectTransform badge = WP4UI.MakePanel(inner, "Badge", badgeBg, false);
            badge.anchorMin = new Vector2(0f, 0.5f); badge.anchorMax = new Vector2(0f, 0.5f);
            badge.pivot = new Vector2(0f, 0.5f); badge.anchoredPosition = new Vector2(14f, 0f);
            badge.sizeDelta = new Vector2(36f, 36f);
            Text bTxt = WP4UI.MakeText(badge, collected ? "<b>✓</b>" : "<b>!</b>", 18, Color.white, TextAnchor.MiddleCenter);
            WP4UI.Fill(bTxt.rectTransform);

            Text info = WP4UI.MakeText(inner,
                $"<size=14><b>{title}</b></size>\n<size=12><color=#5A5248>{detail}</color></size>",
                14, WP4UI.InkPrimary, TextAnchor.MiddleLeft);
            info.lineSpacing = 1.2f;
            info.rectTransform.anchorMin = Vector2.zero; info.rectTransform.anchorMax = Vector2.one;
            info.rectTransform.offsetMin = new Vector2(64f, 6f); info.rectTransform.offsetMax = new Vector2(-14f, -6f);
        }

        private void CloseBoard()
        {
            boardPanel.SetActive(false);
            if (CurrentStep != Step.Board) return;
            Shift.AddRumor(-4f);
            ShowEvening();
        }

        private void ShowEvening()
        {
            string grade = Shift.ComputeGrade();
            bool good = grade != "C" && !rumorCrisis;
            CampaignStateManager campaign = CampaignStateManager.Instance;
            campaign?.SetNpcOutcome("daniel", good); // Daniel's Day 4 callback
            Shift.SetRunning(false);
            shiftStrip.SetActive(false);

            DayBriefingAndTvOverlay overlay = DayBriefingAndTvOverlay.Instance;
            if (!hasOffice || overlay == null)
            {
                Toast($"Day 3 closed. Grade {grade}. Mistakes {Shift.Mistakes}. Rumor {Mathf.RoundToInt(Shift.Rumor)}%.");
                FinishCase();
                return;
            }

            string report = campaign != null
                ? campaign.BuildEveningReportRichText(3, Shift.ClockText, Shift.InOvertime)
                : "<b>DAY 3 EVENING REPORT</b>";
            report += $"\nShift Grade: <b>{grade}</b>  •  Mistakes: {Shift.Mistakes}  •  Marta: " +
                      (martaPanel.Outcome == 'B' ? "replied kindly to her family" :
                       martaPanel.Outcome == 'A' ? "deleted it quietly" :
                       martaPanel.Outcome == 'C' ? "left upset" : "not met") +
                      (rumorCrisis ? "  •  <color=#8C1D24>#VitaPulse trended nationwide</color>" : "");
            PersonalizationManager pm = PersonalizationManager.Instance;
            if (pm != null)
                report += $"\nDHLI ({pm.GetAssignedModeLabel()}): Rel <b>{pm.reliabilityScore}</b> · Priv <b>{pm.privacyScore}</b> · Nav <b>{pm.navigationScore}</b>";

            overlay.ShowHallwayTvTeaser(
                3,
                report,
                "MEDORA LIVE",
                "\"MDHA to publish its VitaPulse report tomorrow at noon.\"",
                "The health authority will publish its findings on the VitaPulse app tomorrow at 12:00.\n\n" +
                "Tomorrow (Day 4 · Friday): the Case Zero report.",
                "CONTINUE TO DAY 4 (FINAL DAY)  →",
                FinishCase);
        }

        private void FinishCase()
        {
            SetStep(Step.Complete);
            MissionManager mm = MissionManager.Instance;
            if (mm != null) mm.SetState(MissionState.FinalBoard_Ready);
        }

        // ------------------------------------------------------------------ rumor crisis (100%)

        private void CheckRumorCrisis()
        {
            // Ferretti's call waits until the current conversation is over.
            if (crisisCallPending && !call.IsOpen)
            {
                crisisCallPending = false;
                ShowRumorCrisisCall();
                return;
            }
            if (rumorCrisis) return;
            CampaignStateManager campaign = CampaignStateManager.Instance;
            float rumor = Mathf.Max(Shift.Rumor, campaign != null && campaign.IsRumorMeterEnabled ? campaign.RumorMeter : 0f);
            if (rumor < 99.5f) return;
            rumorCrisis = true;
            crisisCallPending = true;
            Shift.AddRumor(-15f); // back to about 85%, once
            WP4Audio.Play("wrong_buzz", 1f);
            RumorCrisisBanner.Show(canvas.transform,
                "#VitaPulse is trending NATIONWIDE",
                "The fake \"hospital approval\" screenshot passes 400,000 shares  ·  Rome papers call the MDHA");
            Toast("Rumor Meter 100%: the story went national. Daniel's day can no longer end well.");
        }

        private void ShowRumorCrisisCall()
        {
            call.SetHeader("URGENT CALL  ·  Director's line");
            call.Show("Director Ferretti", "supervisor",
                "#VitaPulse is trending NATIONWIDE. The Rome papers are calling me. Forty thousand shares became four hundred thousand.\n\n" +
                "I bought you some time with the press, once. Every mistake from now on lands on the front page. Fix it today.");
            call.SetFeedback("Rumor Meter 100%: the story went national. Daniel's day can no longer end well.",
                             new Color(0.72f, 0.13f, 0.16f, 1f));
            call.AddChoice("Understood", () =>
            {
                call.Hide();
                call.SetHeader(SofiaCallPanel.PhoneHeader);
            });
        }

        // ------------------------------------------------------------------ office clicks

        /// <summary>
        /// For MissionManager.HandleInteractableClicked: true when Daniel's case handled the click.
        /// desk_phone, bookshelf_manual and (from 3.5) desk_computer belong to Daniel's case while it runs. The printer is left to WP2's
        /// paper-jam mini-game (we listen to PrinterJamEffect.OnJamCleared).
        /// </summary>
        public bool TryHandleInteractable(string interactableId)
        {
            if (CurrentStep == Step.NotStarted || CurrentStep == Step.Complete) return false;
            switch (interactableId)
            {
                case "desk_phone":
                    HandlePhone();
                    return true;
                case "bookshelf_manual":
                    if (CurrentStep == Step.Briefing) return false;
                    ShowRules();
                    return true;
                case "office_door":
                    if (CurrentStep != Step.Marta) return false;
                    HandleCafe();
                    return true;
                case "evidence_board":
                    if (CurrentStep != Step.Board) return false;
                    ShowBoard();
                    return true;
                case "desk_computer":
                    if (CurrentStep == Step.Portal || CurrentStep == Step.PortalInside)
                    {
                        portal.Open();
                        return true;
                    }
                    if (CurrentStep == Step.Difference)
                    {
                        screenshot.Open();
                        return true;
                    }
                    return false;
                default:
                    return false;
            }
        }

        private void HandleOfficeObjectClicked(InteractableObject obj)
        {
            if (obj == null || CurrentStep == Step.NotStarted || CurrentStep == Step.Complete) return;
            if (obj.interactableId != "desk_coffee") return;
            var (_, message) = Shift.ActivateCoffeeFocus();
            Toast(message);
        }

        // ------------------------------------------------------------------ update

        private void Update()
        {
            if (toastText != null && toastText.gameObject.activeSelf && Time.time > toastHideTime)
                toastText.gameObject.SetActive(false);
            if (shiftStrip != null && shiftStrip.activeSelf)
                shiftText.text = $"<b>DAY 3  ·  CASE 03  ·  DANIEL</b>     <b>{Shift.ClockText}</b> <size=12>(shift ends 17:00)</size>" +
                                 $"     Rumor <b>{Mathf.RoundToInt(Shift.Rumor)}%</b>" +
                                 (Shift.IsFocusActive ? $"   <color=#7DD3FC>Focus {Mathf.CeilToInt(Shift.FocusTimeRemaining)}s</color>" : "") +
                                 (Shift.IsWaterActive ? $"   <color=#93C5FD>Water {Mathf.CeilToInt(Shift.WaterTimeRemaining)}s</color>" : "") +
                                 (Shift.IsEyeBreakActive ? $"   <color=#A7F3D0>Eye break {Mathf.CeilToInt(Shift.EyeBreakTimeRemaining)}s</color>" : "");
            UpdateHudObjective();
            if (CurrentStep != Step.NotStarted && CurrentStep != Step.Complete) CheckRumorCrisis();
        }

        private void UpdateHudObjective()
        {
            if (!hasOffice || CurrentStep == Step.NotStarted) return;
            MissionManager mm = MissionManager.Instance;
            if (mm == null || mm.CurrentState != MissionState.Daniel_Ready) return;
            string text = PillObjective();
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
            if (DailyBriefClipboard.IsPending)
                return CaseZeroHUD.FormatObjective("DAY 3", DailyBriefClipboard.PendingObjectiveTitle + "||" + DailyBriefClipboard.PendingObjectiveHint);
            const string tag = "<color=#69F0AE>[CASE 03 · {0}/9]</color>  ";
            if (portal != null && portal.Breach == DanielPortalPanel.BreachPhase.Unplug)
                return $"<color=#FF6B6B>[TROJAN · {Mathf.CeilToInt(portal.BreachSecondsLeft)}s]</color>  PC Tower (right) → pull the network cable NOW";
            if (portal != null && portal.Breach == DanielPortalPanel.BreachPhase.Replug)
                return "<color=#FFD166>[AIR GAP]</color>  PC Tower → plug the network cable back in";
            switch (CurrentStep)
            {
                case Step.Briefing:   return string.Format(tag, 1) + "Morning briefing with Director Ferretti";
                case Step.Rules:      return string.Format(tag, 1) + "Bookshelf → read Rule #4 and Rule #9 in the Manual";
                case Step.SofiaCall:  return string.Format(tag, 2) + "Desk Phone → Sofia is calling";
                case Step.DanielCall: return string.Format(tag, 2) + "Desk Phone → Daniel Conti is calling";
                case Step.Printer:    return string.Format(tag, 3) + "Printer → clear the paper jam to print Daniel's links";
                case Step.Portal:     return string.Format(tag, 4) + "Computer → which San Rocco portal is real?";
                case Step.PortalInside: return string.Format(tag, 5) + "Computer → find the hospital's guidance on health apps";
                case Step.Difference: return string.Format(tag, 6) + "Computer → spot the three changes in Daniel's screenshot";
                case Step.Vito:       return string.Format(tag, 7) + "Vito's banner → answer with evidence";
                case Step.TeachBack:  return string.Format(tag, 8) + "Desk Phone → teach Daniel the three checks";
                case Step.Marta:      return string.Format(tag, 9) + "Office door → 15:00 coffee break at Caffè Aurora";
                case Step.Board:      return string.Format(tag, 9) + "Evidence Board → review Case 03 connections";
                default:              return "";
            }
        }

        private void SetStep(Step step)
        {
            CurrentStep = step;
            lastHudObjective = null;
        }

        private void RingPhone(string message)
        {
            incomingCall = true;
            if (RingingPhoneEffect.Instance != null) RingingPhoneEffect.Instance.TriggerImmediateRing();
            else WP4Audio.StartRinging();
            Toast(message);
            if (!hasOffice) HandlePhone(); // test scene: answer at once
        }

        private void HandleMistake(string reason, float rumor)
        {
            WP4Audio.Play("wrong_buzz", 0.7f);
            Toast($"Mistake: {reason}  (#VitaPulse trending +{Mathf.RoundToInt(rumor)}%)");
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
            toastHideTime = Time.time + 5f;
        }

        private static string Line(string npc, string lineType, string fallback, string evidenceId = null)
        {
            DialogueManager dm = DialogueManager.Instance;
            return dm != null ? dm.GetLineOrFallback(npc, lineType, fallback, true, evidenceId) : fallback;
        }

        private static IEnumerator AfterDelay(float seconds, Action action)
        {
            yield return new WaitForSeconds(seconds);
            action?.Invoke();
        }

        // ------------------------------------------------------------------ UI

        private void BuildShiftStrip()
        {
            RectTransform strip = WP4UI.MakePanel(canvas.transform, "DanielShiftStrip", new Color(0.10f, 0.12f, 0.16f, 0.88f), false);
            strip.anchorMin = strip.anchorMax = new Vector2(0.5f, 1f);
            strip.pivot = new Vector2(0.5f, 1f);
            strip.sizeDelta = new Vector2(760f, 34f);
            strip.anchoredPosition = new Vector2(0f, -66f);
            shiftText = WP4UI.MakeText(strip, "", 15, WP4UI.PaperWhite, TextAnchor.MiddleCenter);
            WP4UI.Fill(shiftText.rectTransform, 6f);
            shiftStrip = strip.gameObject;
            shiftStrip.SetActive(false);
        }

        private void BuildRulesPanel()
        {
            RectTransform dim = WP4UI.MakePanel(canvas.transform, "DanielRulesPanel", new Color(0f, 0f, 0f, 0.6f));
            WP4UI.Fill(dim);
            rulesPanel = dim.gameObject;

            RectTransform window = WP4UI.MakePanel(dim, "Window", WP4UI.PaperBase);
            WP4UI.Center(window, new Vector2(800f, 560f));
            RectTransform header = WP4UI.MakePanel(window, "Header", new Color(0.30f, 0.27f, 0.45f, 1f), false);
            WP4UI.TopBand(header, 44f);
            Text h = WP4UI.MakeText(header, "<b>INVESTIGATION MANUAL</b>  ·  Day 3 pages", 15, WP4UI.PaperWhite, TextAnchor.MiddleLeft);
            WP4UI.Fill(h.rectTransform, 14f);

            Text body = WP4UI.MakeText(window,
                "<b>RULE #4  ·  CERTIFICATES AND LOOK-ALIKE ADDRESSES</b>\n" +
                "Before you trust a page, read its address letter by letter and click the padlock. A real portal has a valid " +
                "certificate issued to the organisation. Look-alikes add a word, swap a letter or use another ending " +
                "(sanrocco-portal-login.com is not portal.sanrocco-hospital.it).\n\n" +
                "<b>RULE #9  ·  THE OFFICIAL DIRECTORY AND MEDICAL CLAIMS</b>  <color=#7A2E2E>(new)</color>\n" +
                "Reach an official portal through the MDHA Official Directory, not through a link someone sent you. " +
                "An app that claims to detect disease is a medical device: it needs a conformity assessment and a CE mark " +
                "before it can make that claim.\n" +
                "<size=12><i>Sources: Wineburg and McGrew, 2019 (lateral reading); EU MDR 2017/745 and MDCG 2019-11 " +
                "(software as a medical device).</i></size>",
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
            rulesPanel.SetActive(false);
        }

        private void BuildPrintoutPanel()
        {
            Sprite rounded = Case01IconLibrary.CrispCardSprite;
            Font monoFont = null;
            try { monoFont = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Courier New", "Segoe UI" }, 14); } catch { }
            if (monoFont == null) monoFont = WP4UI.UIFont;

            RectTransform dim = WP4UI.MakePanel(canvas.transform, "DanielPrintout", new Color(0.03f, 0.02f, 0.03f, 0.65f));
            WP4UI.Fill(dim);
            printoutPanel = dim.gameObject;

            // Option C: Straight, crisp Printed Email Sheet (zero tilt, auto-fitted height, no dead void)
            RectTransform paper = WP4UI.MakePanel(dim, "A4Sheet", Color.white);
            WP4UI.Center(paper, new Vector2(540f, 430f));
            paper.anchoredPosition = new Vector2(0f, 26f);
            Outline pBorder = paper.gameObject.AddComponent<Outline>();
            pBorder.effectColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            pBorder.effectDistance = new Vector2(1.5f, -1.5f);
            Shadow pShadow = paper.gameObject.AddComponent<Shadow>();
            pShadow.effectColor = new Color(0f, 0f, 0f, 0.50f);
            pShadow.effectDistance = new Vector2(4f, -10f);

            VerticalLayoutGroup v = paper.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(34, 34, 26, 26);
            v.spacing = 12;
            v.childControlWidth = true; v.childForceExpandWidth = true;
            v.childControlHeight = true; v.childForceExpandHeight = false;

            ContentSizeFitter fitter = paper.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // 1. Printer Spool Top Line (Medora Mail Printout)
            RectTransform topRow = WP4UI.MakeEmpty(paper, "TopMeta");
            WP4UI.SetLayout(topRow.gameObject, 20f);
            Text leftMeta = WP4UI.MakeText(topRow, "Printout — Medora Mail  ·  LaserJet 4200N (Room 504)", 11, new Color(0.50f, 0.51f, 0.54f, 1f), TextAnchor.MiddleLeft);
            leftMeta.font = monoFont;
            WP4UI.Fill(leftMeta.rectTransform);
            Text rightMeta = WP4UI.MakeText(topRow, "14 Dec 2026 · 08:47", 11, new Color(0.50f, 0.51f, 0.54f, 1f), TextAnchor.MiddleRight);
            rightMeta.font = monoFont;
            WP4UI.Fill(rightMeta.rectTransform);

            AddPaperRule(paper, new Color(0.88f, 0.88f, 0.88f, 1f));

            // 2. Email Headers (From / To / Subject)
            Text mailHdr = WP4UI.MakeText(paper,
                "<color=#666666><b>From:</b></color>  Daniel Conti  <color=#555555>(d.conti@medora.it)</color>\n" +
                "<color=#666666><b>To:</b></color>  DHIO Desk — Room 504\n" +
                "<color=#666666><b>Subject:</b></color>  <b>San Rocco Hospital — Links to Check</b>",
                13, new Color(0.12f, 0.12f, 0.14f, 1f), TextAnchor.UpperLeft);
            mailHdr.lineSpacing = 1.35f;
            WP4UI.SetLayout(mailHdr.gameObject, 64f);

            AddPaperRule(paper, new Color(0.88f, 0.88f, 0.88f, 1f));

            // 3. Intro Sentence
            Text intro = WP4UI.MakeText(paper,
                "Copied these two links from a group chat & a web search:",
                14, new Color(0.15f, 0.16f, 0.18f, 1f), TextAnchor.UpperLeft);
            WP4UI.SetLayout(intro.gameObject, 22f);

            // 4. Clean Left-Bordered Monospace Link Block
            RectTransform urlBox = WP4UI.MakePanel(paper, "UrlBlock", new Color(0.965f, 0.973f, 0.984f, 1f), false);
            WP4UI.SetLayout(urlBox.gameObject, 68f);
            RectTransform urlAccent = WP4UI.MakePanel(urlBox, "Accent", new Color(0.110f, 0.333f, 0.533f, 1f), false);
            urlAccent.anchorMin = new Vector2(0f, 0f); urlAccent.anchorMax = new Vector2(0f, 1f);
            urlAccent.pivot = new Vector2(0f, 0.5f); urlAccent.sizeDelta = new Vector2(3.5f, 0f);

            Text urls = WP4UI.MakeText(urlBox,
                "•  <b>portal.sanrocco-hospital.it</b>\n•  <b>sanrocco-portal-login.com</b>",
                15, new Color(0.078f, 0.153f, 0.231f, 1f), TextAnchor.MiddleLeft);
            urls.font = monoFont;
            urls.lineSpacing = 1.45f;
            urls.rectTransform.anchorMin = Vector2.zero; urls.rectTransform.anchorMax = Vector2.one;
            urls.rectTransform.offsetMin = new Vector2(18f, 8f); urls.rectTransform.offsetMax = new Vector2(-14f, -8f);

            // 5. Daniel's Message Body (plain printed text — no oversized blue bubble!)
            Text msg = WP4UI.MakeText(paper,
                "Which one is the real hospital?? They both have the exact same logo.\n<color=#555555>— Daniel</color>",
                14, new Color(0.14f, 0.15f, 0.17f, 1f), TextAnchor.UpperLeft);
            msg.lineSpacing = 1.35f;
            WP4UI.SetLayout(msg.gameObject, 46f);

            AddPaperRule(paper, new Color(0.88f, 0.88f, 0.88f, 1f));

            // 6. Clean Footer: Rules #4 & #9 + Verify on PC stamp
            RectTransform foot = WP4UI.MakeEmpty(paper, "Footer");
            WP4UI.SetLayout(foot.gameObject, 28f);
            Text footRule = WP4UI.MakeText(foot,
                "<b>RULES #4 & #9:</b> Directory + URL + Padlock",
                12, new Color(0.388f, 0.122f, 0.173f, 1f), TextAnchor.MiddleLeft);
            WP4UI.Fill(footRule.rectTransform);

            RectTransform stampOuter = WP4UI.MakePanel(foot, "Stamp", new Color(0.388f, 0.122f, 0.173f, 1f), false);
            stampOuter.anchorMin = new Vector2(1f, 0.5f); stampOuter.anchorMax = new Vector2(1f, 0.5f);
            stampOuter.pivot = new Vector2(1f, 0.5f); stampOuter.anchoredPosition = Vector2.zero;
            stampOuter.sizeDelta = new Vector2(114f, 24f);
            RectTransform stampInner = WP4UI.MakePanel(stampOuter, "Bg", Color.white, false);
            WP4UI.Fill(stampInner, 1.5f);
            Text stampTxt = WP4UI.MakeText(stampInner, "<b>VERIFY ON PC</b>", 10, new Color(0.388f, 0.122f, 0.173f, 1f), TextAnchor.MiddleCenter);
            WP4UI.Fill(stampTxt.rectTransform);

            // Clean CTA Button below the printout
            Button ok = WP4UI.MakeButton(dim, "Take the printout to the PC   →", WP4UI.AccentSage, Color.white, ClosePrintout, 44f, 15);
            if (rounded != null) { Image oi = ok.GetComponent<Image>(); oi.sprite = rounded; oi.type = Image.Type.Sliced; }
            ok.GetComponentInChildren<Text>().fontStyle = FontStyle.Bold;
            ok.gameObject.AddComponent<UIHoverFX>().Configure(1.03f);
            RectTransform okr = ok.GetComponent<RectTransform>();
            okr.anchorMin = okr.anchorMax = new Vector2(0.5f, 0f);
            okr.pivot = new Vector2(0.5f, 0f);
            okr.sizeDelta = new Vector2(330f, 44f);
            okr.anchoredPosition = new Vector2(0f, 36f);
            printoutPanel.SetActive(false);
        }

        private static void AddPaperRule(RectTransform parent, Color color)
        {
            RectTransform sep = WP4UI.MakePanel(parent, "Rule", color, false);
            WP4UI.SetLayout(sep.gameObject, 1.5f);
        }

        private void BuildBoardPanel()
        {
            Sprite rounded = Case01IconLibrary.CrispCardSprite;

            RectTransform dim = WP4UI.MakePanel(canvas.transform, "DanielBoard", new Color(0.03f, 0.02f, 0.03f, 0.62f));
            WP4UI.Fill(dim);
            boardPanel = dim.gameObject;

            // Unified Wine/Gold/Parchment Evidence Synthesis Dossier (compact, zero dead void)
            RectTransform card = WP4UI.MakePanel(dim, "BoardDossier", new Color(0.961f, 0.941f, 0.902f, 1f));
            WP4UI.Center(card, new Vector2(780f, 476f));
            if (rounded != null) { Image ci = card.GetComponent<Image>(); ci.sprite = rounded; ci.type = Image.Type.Sliced; }
            Outline co = card.gameObject.AddComponent<Outline>();
            co.effectColor = new Color(0.68f, 0.62f, 0.52f, 1f);
            co.effectDistance = new Vector2(1.5f, -1.5f);
            Shadow cs = card.gameObject.AddComponent<Shadow>();
            cs.effectColor = new Color(0f, 0f, 0f, 0.50f);
            cs.effectDistance = new Vector2(0f, -10f);

            // Wine/Burgundy Header + Gold Hairline
            RectTransform hdr = WP4UI.MakePanel(card, "Header", new Color(0.388f, 0.122f, 0.173f, 1f), false);
            WP4UI.TopBand(hdr, 58f);
            RectTransform gold = WP4UI.MakePanel(hdr, "GoldLine", new Color(0.761f, 0.600f, 0.278f, 1f), false);
            gold.anchorMin = new Vector2(0f, 0f); gold.anchorMax = new Vector2(1f, 0f);
            gold.pivot = new Vector2(0.5f, 0f); gold.sizeDelta = new Vector2(0f, 2f);

            Text hTxt = WP4UI.MakeText(hdr,
                "<b>CASE 03  ·  EVIDENCE SYNTHESIS BOARD</b>\n<size=12><color=#E6D4B8>Day 3 Summary  ·  Daniel Conti & Marta Bianchi</color></size>",
                16, WP4UI.PaperWhite, TextAnchor.MiddleLeft);
            hTxt.rectTransform.anchorMin = Vector2.zero; hTxt.rectTransform.anchorMax = Vector2.one;
            hTxt.rectTransform.offsetMin = new Vector2(20f, 4f); hTxt.rectTransform.offsetMax = new Vector2(-20f, -4f);

            // Evidence Cards + Red String Stack
            boardListStack = WP4UI.MakeEmpty(card, "EvidenceList");
            boardListStack.anchorMin = Vector2.zero; boardListStack.anchorMax = Vector2.one;
            boardListStack.offsetMin = new Vector2(22f, 78f); boardListStack.offsetMax = new Vector2(-22f, -72f);
            VerticalLayoutGroup v = WP4UI.AddVertical(boardListStack.gameObject, 10, 0);
            v.childAlignment = TextAnchor.UpperLeft;
            v.childControlWidth = true; v.childForceExpandWidth = true;
            v.childControlHeight = true; v.childForceExpandHeight = false;

            // Clean CTA Button at bottom
            Button ok = WP4UI.MakeButton(card, "File Case 03 & Go to 17:00 Report  →", new Color(0.122f, 0.353f, 0.271f, 1f), Color.white, CloseBoard, 44f, 15);
            if (rounded != null) { Image oi = ok.GetComponent<Image>(); oi.sprite = rounded; oi.type = Image.Type.Sliced; }
            ok.GetComponentInChildren<Text>().fontStyle = FontStyle.Bold;
            ok.gameObject.AddComponent<UIHoverFX>().Configure(1.02f);
            RectTransform okr = ok.GetComponent<RectTransform>();
            okr.anchorMin = okr.anchorMax = new Vector2(0.5f, 0f);
            okr.pivot = new Vector2(0.5f, 0f);
            okr.sizeDelta = new Vector2(360f, 44f);
            okr.anchoredPosition = new Vector2(0f, 18f);
            boardPanel.SetActive(false);
        }

        private void BuildToast()
        {
            toastText = WP4UI.MakeText(canvas.transform, "", 15, new Color(1f, 0.92f, 0.7f, 1f), TextAnchor.MiddleCenter);
            Outline outline = toastText.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            RectTransform tr = toastText.rectTransform;
            tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0f);
            tr.pivot = new Vector2(0.5f, 0f);
            tr.sizeDelta = new Vector2(1100f, 40f);
            tr.anchoredPosition = new Vector2(0f, 120f);
            toastText.gameObject.SetActive(false);
        }
    }
}
