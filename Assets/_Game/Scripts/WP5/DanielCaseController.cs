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
    /// PART 1 (this version): 3.1 Ferretti's briefing + Rule #4 / Rule #9, 3.2 Sofia's and Luca's morning messages,
    /// 3.3 Daniel's call, 3.4 the printer jam that prints Daniel's two links.
    /// Later parts add: 3.5 which portal is real, 3.6 inside the portal, 3.7 spot the difference, 3.8 Vito,
    /// 3.9 the teach-back, 3.10 Marta at Caffè Aurora, 3.11 the board and the evening TV.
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
            Portal,       // 3.5 which portal is real? (Part 2)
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

        // ------------------------------------------------------------------ setup

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreateInOfficeScene()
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

            Shift.IsClockHeld = () => call.IsOpen || rulesPanel.activeSelf || printoutPanel.activeSelf;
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
                campaign.SetRumor(Mathf.Max(campaign.RumorMeter, 22f) + 26f);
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
                        "\"Forty thousand shares overnight. A screenshot with the San Rocco Hospital logo and the words " +
                        "'APPROVED for early disease detection'.\n\n" +
                        "If this is real, it's news. If it's fake, someone faked a hospital. Either way, find out today.\n\n" +
                        "Two pages for your manual: certificates and look-alike addresses, and the official directory.\"",
                        Day3Goals,
                        OnBriefingDone,
                        "BACK TO ROOM 504  →");
                });
            }
            else
            {
                campaign?.SetDayObjectives(3, Day3Goals);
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
            shiftStrip.SetActive(true);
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
            Toast("Two addresses for the same hospital. Only one can be real. (Part 2: the portal check comes next.)");
        }

        // ------------------------------------------------------------------ office clicks

        /// <summary>
        /// For MissionManager.HandleInteractableClicked: true when Daniel's case handled the click.
        /// desk_phone and bookshelf_manual belong to Daniel's case while it runs. The printer is left to WP2's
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
                                 $"     Rumor <b>{Mathf.RoundToInt(Shift.Rumor)}%</b>";
            UpdateHudObjective();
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
            const string tag = "<color=#69F0AE>[CASE 03 · {0}/9]</color>  ";
            switch (CurrentStep)
            {
                case Step.Briefing:   return string.Format(tag, 1) + "Morning briefing with Director Ferretti";
                case Step.Rules:      return string.Format(tag, 1) + "Bookshelf → read Rule #4 and Rule #9 in the Manual";
                case Step.SofiaCall:  return string.Format(tag, 2) + "Desk Phone → Sofia is calling";
                case Step.DanielCall: return string.Format(tag, 2) + "Desk Phone → Daniel Conti is calling";
                case Step.Printer:    return string.Format(tag, 3) + "Printer → clear the paper jam to print Daniel's links";
                case Step.Portal:     return string.Format(tag, 4) + "Which portal is real? (coming in Part 2)";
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
            toastText.text = message;
            toastText.gameObject.SetActive(true);
            toastText.transform.SetAsLastSibling();
            toastHideTime = Time.time + 5f;
        }

        private static string Line(string npc, string lineType, string fallback)
        {
            DialogueManager dm = DialogueManager.Instance;
            return dm != null ? dm.GetLineOrFallback(npc, lineType, fallback) : fallback;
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
            RectTransform dim = WP4UI.MakePanel(canvas.transform, "DanielPrintout", new Color(0f, 0f, 0f, 0.55f));
            WP4UI.Fill(dim);
            printoutPanel = dim.gameObject;

            RectTransform paper = WP4UI.MakePanel(dim, "Paper", new Color(0.98f, 0.97f, 0.94f, 1f));
            WP4UI.Center(paper, new Vector2(560f, 480f));
            Text text = WP4UI.MakeText(paper,
                "<size=12><color=#666666>PRINT JOB 0412  ·  D. CONTI  ·  printed 08:47</color></size>\n\n" +
                "<b>San Rocco links (from a group chat and a search)</b>\n\n" +
                "1.  <b>portal.sanrocco-hospital.it</b>\n" +
                "2.  <b>sanrocco-portal-login.com</b>\n\n" +
                "<i>Which one is the real hospital?? They both have the logo.\n- Daniel</i>\n\n" +
                "<size=13><color=#7A2E2E>Two addresses for one hospital. Rule #9: start from the official directory. " +
                "Rule #4: read the address, click the padlock.</color></size>",
                16, WP4UI.InkPrimary);
            RectTransform tr = text.rectTransform;
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = new Vector2(30f, 80f);
            tr.offsetMax = new Vector2(-30f, -24f);

            Button ok = WP4UI.MakeButton(paper, "Take the printout to the PC", WP4UI.AccentSage, Color.white, ClosePrintout, 42f);
            RectTransform okr = ok.GetComponent<RectTransform>();
            okr.anchorMin = okr.anchorMax = new Vector2(0.5f, 0f);
            okr.pivot = new Vector2(0.5f, 0f);
            okr.sizeDelta = new Vector2(320f, 42f);
            okr.anchoredPosition = new Vector2(0f, 22f);
            printoutPanel.SetActive(false);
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
