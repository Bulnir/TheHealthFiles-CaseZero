using System;
using UnityEngine;
using UnityEngine.UI;
using HealthFiles.WP4;

namespace HealthFiles.WP5
{
    /// <summary>
    /// WP5, Day 3 (Screenplay 3.5 + 3.6): the PC browser for Daniel's two links.
    ///
    /// Page 1 · WHICH PORTAL IS REAL? Two addresses side by side, each with a padlock (certificate details) and an
    /// "Open" button, plus the MDHA Official Directory. Opening the look-alike is a mistake; opening the real one
    /// gives portal_verified (Rule #4, Rule #9).
    ///
    /// Page 2 · INSIDE THE PORTAL. "SESSION EXPIRES IN 3:00" (Caffeine Focus slows it; if it runs out, logging in
    /// again costs 15 in-game minutes). Menus: Appointments, Messages, Health Resources, Notices. The guidance
    /// "Digital health apps: our guidance" under Health Resources gives clinical_guidance. A pop-up offers a
    /// "FREE VitaPulse heart scanner" at vitalpulse-check.biz: clicking it is a mistake.
    ///
    /// BREACH (like Alex's Day 1 C2 lock): logging in on the look-alike or clicking the FREE offer lets a trojan in.
    /// It starts sending data out through the network, so the browser locks and the player must go to the PC tower
    /// (right of the monitor) and pull the RJ-45 network cable (WP2's Case01HardwarePanel, ETH0) within 35 s
    /// (slower with Caffeine Focus), then plug it back in. Too slow: one more mistake and 15 in-game minutes lost.
    /// </summary>
    public class DanielPortalPanel : MonoBehaviour
    {
        public const string RealAddress = "portal.sanrocco-hospital.it";
        public const string FakeAddress = "sanrocco-portal-login.com";

        public bool IsOpen => root != null && root.activeSelf;
        public bool PortalVerified { get; private set; }
        public bool GuidanceFound { get; private set; }

        private const float SessionSeconds = 90f;      // real seconds, shown as 3:00 (2 in-game seconds each)
        private const float PopupAfterSeconds = 9f;
        private const float GuidanceHintAfterSeconds = 28f;

        private SofiaShift shift;
        private Action<string> toast;
        private Action onPortalVerified;
        private Action onGuidanceFound;

        private GameObject root;
        private GameObject pickPage;
        private GameObject insidePage;
        private Text pickInfo;
        private bool sawDirectory;
        private bool sawRealPadlock;
        private int wrongPicks;

        private Text addressBar;
        private Text sessionText;
        private Text contentText;
        private RectTransform contentButtons;
        private GameObject popup;
        private float sessionLeft;
        private float insideTime;
        private bool sessionExpired;
        private bool popupDone;
        private bool guidanceHintGiven;
        private int wrongMenuClicks;

        public enum BreachPhase { None, Unplug, Replug }

        /// <summary>Unplug: the trojan is live, pull the network cable. Replug: plug it back in.</summary>
        public BreachPhase Breach { get; private set; } = BreachPhase.None;
        public float BreachSecondsLeft => breachTimer;

        private GameObject breach;
        private Text breachText;
        private float breachTimer;
        private const float BreachSeconds = 35f;

        // ------------------------------------------------------------------ public

        public static DanielPortalPanel Create(Transform canvasRoot, SofiaShift shift, Action<string> toast,
                                               Action onPortalVerified, Action onGuidanceFound)
        {
            GameObject go = new GameObject("DanielPortalPanel");
            go.transform.SetParent(canvasRoot, false);
            DanielPortalPanel p = go.AddComponent<DanielPortalPanel>();
            p.shift = shift;
            p.toast = toast;
            p.onPortalVerified = onPortalVerified;
            p.onGuidanceFound = onGuidanceFound;
            p.Build(canvasRoot);
            return p;
        }

        /// <summary>Opens the browser on the right page (the portal pick, or the portal itself once verified).</summary>
        public void Open()
        {
            if (Breach != BreachPhase.None)
            {
                toast(Breach == BreachPhase.Unplug
                    ? "The PC is infected. Unplug the network cable at the PC tower (right of the monitor) first!"
                    : "Plug the network cable back in at the PC tower first.");
                return;
            }
            root.SetActive(true);
            root.transform.SetAsLastSibling();
            pickPage.SetActive(!PortalVerified);
            insidePage.SetActive(PortalVerified);
            if (PortalVerified && !GuidanceFound && sessionLeft <= 0f && !sessionExpired) StartSession();
            WP4Audio.Play("ui_click", 0.5f);
        }

        public void Close()
        {
            root.SetActive(false);
        }

        // ------------------------------------------------------------------ page 1: which portal is real?

        private void ShowPadlock(bool real)
        {
            if (real)
            {
                sawRealPadlock = true;
                pickInfo.text =
                    "<b>" + RealAddress + "</b>   <color=#2B5E4C><b>Connection secure · certificate valid</b></color>\n" +
                    "Issued to: <b>Ospedale San Rocco, Medora</b>  ·  Issuer: Medora Health Trust CA\n" +
                    "Valid: 01 Oct 2026 → 30 Sep 2027";
            }
            else
            {
                pickInfo.text =
                    "<b>(!) " + FakeAddress + "</b>   <color=#7A2E2E><b>Certificate EXPIRED</b></color>\n" +
                    "Issued to: <b>" + FakeAddress + "</b> (no organisation name)  ·  Issuer: FreeCert Auto\n" +
                    "Domain registered <b>4 days ago</b>. Rule #4: a look-alike adds words like \"portal-login\".";
            }
            WP4Audio.Play("ui_click", 0.6f);
        }

        private void ShowDirectory()
        {
            sawDirectory = true;
            pickInfo.text =
                "<b>MDHA OFFICIAL DIRECTORY</b>  ·  directory.mdha.medora.gov.it  ·  Health providers, Medora\n" +
                "<b>San Rocco Hospital</b> (Ospedale San Rocco)  →  patient portal: <b>" + RealAddress + "</b>\n" +
                "<size=12><i>Rule #9: reach an official portal through the directory, not through a link someone sent you.</i></size>";
            WP4Audio.Play("paper_rustle", 0.5f);
        }

        private void PickPortal(bool real)
        {
            if (PortalVerified) return;
            if (!real)
            {
                wrongPicks++;
                shift.RegisterMistake("look-alike portal: " + FakeAddress + " is not in the official directory", 6f);
                PersonalizationManager.Instance?.RecordMistake(DhliDomain.Navigation, 8);
                pickInfo.text = "<color=#7A2E2E><b>This is not San Rocco.</b></color> The page copies the logo, but the " +
                                "address is not the one in the MDHA directory and its certificate is expired. Try the other one.";
                StartBreach("You typed a login on a look-alike page. A trojan came in with it.");
                if (wrongPicks == 1) GiveHint("portal_verified",
                    "I looked at both URLs just by their appearance. There isn't enough proof that either is officially recognized.");
                return;
            }

            PortalVerified = true;
            PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Navigation, wrongPicks == 0 ? 12 : 6);
            EvidenceManager.Instance?.AddEvidence("portal_verified");
            CampaignStateManager.Instance?.CompleteObjective("d3_portal");
            shift.AddRumor(sawDirectory || sawRealPadlock ? -6f : -3f);
            WP4Audio.Play("objection_sting", 0.6f);
            toast(sawDirectory && sawRealPadlock
                ? "Evidence: Official Portal Verified. Directory, exact address, valid padlock: the three checks."
                : "Evidence: Official Portal Verified. (Next time: check the directory AND the padlock first.)");
            onPortalVerified?.Invoke();

            pickPage.SetActive(false);
            insidePage.SetActive(true);
            StartSession();
        }

        // ------------------------------------------------------------------ page 2: inside the portal

        private void StartSession()
        {
            sessionLeft = SessionSeconds;
            sessionExpired = false;
            insideTime = 0f;
            ShowMenu("home");
        }

        private void Update()
        {
            UpdateBreach();
            if (Breach != BreachPhase.None) return; // the portal session waits while you fight the trojan
            if (!IsOpen || !insidePage.activeSelf || GuidanceFound || sessionExpired) return;

            float dt = Time.deltaTime * SofiaShift.CurrentTimeScale; // Caffeine Focus slows the session timer too
            sessionLeft -= dt;
            insideTime += Time.deltaTime;
            int shown = Mathf.Max(0, Mathf.CeilToInt(sessionLeft * 2f));
            sessionText.text = $"SESSION EXPIRES IN <b>{shown / 60}:{shown % 60:00}</b>";
            sessionText.color = sessionLeft < 20f ? new Color(1f, 0.55f, 0.5f) : WP4UI.PaperWhite;

            if (!popupDone && !popup.activeSelf && insideTime > PopupAfterSeconds)
            {
                popup.SetActive(true);
                popup.transform.SetAsLastSibling();
                WP4Audio.Play("evidence_unlock", 0.4f);
            }
            if (!guidanceHintGiven && insideTime > GuidanceHintAfterSeconds) GiveGuidanceHint();

            if (sessionLeft <= 0f) ExpireSession();
        }

        private void ExpireSession()
        {
            sessionExpired = true;
            popup.SetActive(false);
            sessionText.text = "SESSION EXPIRED";
            contentText.text = "<b>Your session has expired.</b>\nFor your security you were logged out.";
            WP4UI.Clear(contentButtons);
            AddContentButton("Log in again  (−15 in-game minutes)", () =>
            {
                shift.JumpClockTo(Mathf.RoundToInt(shift.ClockMinutes) + 15);
                toast("Logged in again. That cost you 15 minutes of the shift.");
                StartSession();
            }, WP4UI.AccentOchre);
            WP4Audio.Play("wrong_buzz", 0.5f);
        }

        private void ShowMenu(string id)
        {
            if (sessionExpired) return;
            WP4UI.Clear(contentButtons);
            switch (id)
            {
                case "home":
                    addressBar.text = "https://" + RealAddress + "/home";
                    contentText.text = "<b>Welcome to the San Rocco Hospital patient portal.</b>\n" +
                                       "Use the menu on the left. Your session expires after 3 minutes without activity.";
                    break;
                case "appointments":
                    wrongMenuClicks++;
                    addressBar.text = "https://" + RealAddress + "/appointments";
                    contentText.text = "<b>Appointments</b>\nNo upcoming appointments. Book a visit with your GP or a specialist.";
                    break;
                case "messages":
                    wrongMenuClicks++;
                    addressBar.text = "https://" + RealAddress + "/messages";
                    contentText.text = "<b>Messages</b>\nYou have no new messages from your care team.";
                    break;
                case "notices":
                    wrongMenuClicks++;
                    addressBar.text = "https://" + RealAddress + "/notices";
                    contentText.text = "<b>Notices</b>\n· Car park B closed for works until 20 December.\n" +
                                       "· The hospital never asks for passwords by e-mail or phone.";
                    break;
                case "resources":
                    addressBar.text = "https://" + RealAddress + "/health-resources";
                    contentText.text = "<b>Health Resources</b>\nPublic guidance from San Rocco Hospital:";
                    AddContentButton("Visiting hours and parking", () => ShowMenu("visiting"), WP4UI.PaperBtn);
                    AddContentButton("Flu season 2026: vaccination", () => ShowMenu("flu"), WP4UI.PaperBtn);
                    AddContentButton("Digital health apps: our guidance", () => ShowMenu("guidance"), WP4UI.PaperBtn);
                    break;
                case "visiting":
                    contentText.text = "<b>Visiting hours</b>\nEvery day 15:00-19:00. One visitor per patient in intensive care.";
                    AddContentButton("← Health Resources", () => ShowMenu("resources"), WP4UI.PaperBtn);
                    break;
                case "flu":
                    contentText.text = "<b>Flu season 2026</b>\nVaccination is free for people over 65 and for health workers. Ask your GP.";
                    AddContentButton("← Health Resources", () => ShowMenu("resources"), WP4UI.PaperBtn);
                    break;
                case "guidance":
                    addressBar.text = "https://" + RealAddress + "/health-resources/digital-health-apps";
                    contentText.text =
                        "<b>Digital health apps: our guidance</b>  <size=12>(updated 14 Nov 2026)</size>\n" +
                        "Apps that claim to detect or diagnose disease are medical devices and need suitable scientific " +
                        "evidence and a CE mark before they can make that claim. San Rocco Hospital has <b>not approved or " +
                        "endorsed any sleep or wellness app</b>, including VitaPulse. A sleep score is not a diagnosis: " +
                        "if you are worried, talk to your GP.";
                    AddContentButton("Collect evidence: Official Clinical Evidence Guidance", CollectGuidance, WP4UI.AccentSage);
                    AddContentButton("← Health Resources", () => ShowMenu("resources"), WP4UI.PaperBtn);
                    break;
            }
            if (!guidanceHintGiven && wrongMenuClicks >= 2) GiveGuidanceHint();
            WP4Audio.Play("ui_click", 0.4f);
        }

        private void CollectGuidance()
        {
            if (GuidanceFound) return;
            GuidanceFound = true;
            popup.SetActive(false);
            EvidenceManager.Instance?.AddEvidence("clinical_guidance");
            PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Navigation, 10);
            CampaignStateManager.Instance?.CompleteObjective("d3_guidance");
            shift.AddRumor(-8f);
            WP4Audio.Play("objection_sting", 0.6f);
            sessionText.text = "SIGNED OUT";
            toast("Evidence: Official Clinical Evidence Guidance. San Rocco never approved VitaPulse.");
            WP4UI.Clear(contentButtons);
            AddContentButton("Close the browser", () => { Close(); onGuidanceFound?.Invoke(); }, WP4UI.AccentSage);
        }

        private void ClickPopup(bool getIt)
        {
            popupDone = true;
            popup.SetActive(false);
            if (getIt)
            {
                shift.RegisterMistake("clicked a 'FREE' look-alike offer (vitalpulse-check.biz)", 8f);
                PersonalizationManager.Instance?.RecordMistake(DhliDomain.Privacy, 8);
                StartBreach("The FREE scanner was malware: \"vitalpulse\" with an extra L.");
            }
            else
            {
                shift.AddRumor(-2f);
                PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Privacy, 4);
                toast("Pop-up closed. vitalpulse-check.biz: an extra L, a look-alike. Good catch.");
            }
        }

        // ------------------------------------------------------------------ breach (wrong site)

        private void StartBreach(string cause)
        {
            if (Breach != BreachPhase.None) return;
            Breach = BreachPhase.Unplug;
            breachTimer = BreachSeconds;
            popup.SetActive(false);
            breachText.text =
                "<size=28><b>HEX BREACH DETECTED</b></size>\n\n" + cause + "\n\n" +
                "The trojan is sending data out through the network. <b>Cut the connection:</b>\n" +
                "go to the <b>PC tower</b> (right of the monitor) and <b>pull the network cable (ETH0)</b>.";
            breach.SetActive(true);
            breach.transform.SetAsLastSibling();
            WP4Audio.Play("wrong_buzz", 0.9f);
        }

        /// <summary>Runs every frame, also while the browser is closed (the player is at the PC tower).</summary>
        private void UpdateBreach()
        {
            if (Breach == BreachPhase.None) return;
            Case01ShiftManager sm = Case01ShiftManager.Instance;
            if (sm == null)
            {
                // No 3D office (test scene): nothing to unplug.
                Breach = BreachPhase.None;
                breach.SetActive(false);
                return;
            }

            if (Breach == BreachPhase.Unplug)
            {
                if (!sm.IsLanConnected)
                {
                    Breach = BreachPhase.Replug;
                    shift.AddRumor(-2f);
                    PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Privacy, 6);
                    toast("MARCO (chat): \"Air gap! The trojan can't phone home now. Plug the cable back in and I'll clean the browser.\"");
                    return;
                }
                breachTimer -= Time.deltaTime * SofiaShift.CurrentTimeScale;
                if (breachTimer <= 0f)
                {
                    Breach = BreachPhase.None;
                    breach.SetActive(false);
                    shift.RegisterMistake("the trojan sent data out before the cable was pulled", 6f);
                    PersonalizationManager.Instance?.RecordMistake(DhliDomain.Privacy, 6);
                    shift.JumpClockTo(Mathf.RoundToInt(shift.ClockMinutes) + 15);
                    toast("MARCO (chat): \"Too late, it phoned home. I wiped the browser remotely: 15 minutes gone. Don't click free things.\"");
                }
                return;
            }

            if (Breach == BreachPhase.Replug && sm.IsLanConnected)
            {
                Breach = BreachPhase.None;
                breach.SetActive(false);
                toast("MARCO (chat): \"Network back, browser clean. Classic look-alike. Back to the computer.\"");
            }
        }

        private void GiveGuidanceHint()
        {
            guidanceHintGiven = true;
            GiveHint("clinical_guidance", "I only went to Appointments and Messages. I didn't look into Health Resources there.");
        }

        private void GiveHint(string evidenceId, string fallback)
        {
            DialogueManager dm = DialogueManager.Instance;
            string line = dm != null ? dm.GetLineOrFallback("daniel", "hint", fallback, true, evidenceId) : fallback;
            toast("DANIEL (phone): \"" + line + "\"");
        }

        // ------------------------------------------------------------------ UI

        private void Build(Transform canvasRoot)
        {
            RectTransform dim = WP4UI.MakePanel(transform, "DanielBrowser", new Color(0f, 0f, 0f, 0.55f));
            WP4UI.Fill(dim);
            root = dim.gameObject;

            RectTransform window = WP4UI.MakePanel(dim, "Window", new Color(0.96f, 0.95f, 0.93f, 1f));
            WP4UI.Center(window, new Vector2(1060f, 620f));

            RectTransform bar = WP4UI.MakePanel(window, "BrowserBar", new Color(0.20f, 0.22f, 0.27f, 1f), false);
            WP4UI.TopBand(bar, 46f);
            addressBar = WP4UI.MakeText(bar, "Daniel's printout  ·  two links for San Rocco Hospital", 15, WP4UI.PaperWhite, TextAnchor.MiddleLeft);
            WP4UI.Fill(addressBar.rectTransform, 14f);
            Button close = WP4UI.MakeButton(bar, "✕", new Color(0.49f, 0.15f, 0.16f, 1f), Color.white, Close, 34f);
            Place(close.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(-28f, 0f), new Vector2(40f, 34f));

            BuildPickPage(window);
            BuildInsidePage(window);
            BuildBreach(window);
            root.SetActive(false);
        }

        private void BuildPickPage(RectTransform window)
        {
            RectTransform page = WP4UI.MakeEmpty(window, "PickPage");
            page.anchorMin = Vector2.zero; page.anchorMax = Vector2.one;
            page.offsetMin = new Vector2(24f, 20f); page.offsetMax = new Vector2(-24f, -60f);
            pickPage = page.gameObject;

            Text title = WP4UI.MakeText(page, "<b>Which San Rocco portal is real?</b>   Same logo, two addresses. Check before you log in.",
                                        18, WP4UI.InkPrimary, TextAnchor.MiddleLeft);
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(500f, -18f), new Vector2(1000f, 32f));

            AddressCard(page, 0, "portal.sanrocco-hospital.it", "San Rocco Hospital · Patient Portal", true);
            AddressCard(page, 1, "sanrocco-portal-login.com", "San Rocco Hospital · Secure Login", false);

            Button dir = WP4UI.MakeButton(page, "Open the MDHA Official Directory", WP4UI.AccentBurgundy, Color.white, ShowDirectory, 44f);
            Place(dir.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(250f, -290f), new Vector2(480f, 44f));
            Button hint = WP4UI.MakeButton(page, "Call Daniel back (hint)", WP4UI.PaperBtn, WP4UI.InkPrimary,
                () => GiveHint("portal_verified", "I looked at both URLs just by their appearance. There isn't enough proof that either is officially recognized."), 44f);
            Place(hint.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(760f, -290f), new Vector2(480f, 44f));

            RectTransform infoBox = WP4UI.MakePanel(page, "Info", new Color(0.90f, 0.87f, 0.80f, 1f), false);
            Place(infoBox, new Vector2(0f, 1f), new Vector2(506f, -410f), new Vector2(1012f, 150f));
            pickInfo = WP4UI.MakeText(infoBox, "Click a padlock to read the certificate, or open the official directory.",
                                      15, WP4UI.InkPrimary, TextAnchor.UpperLeft);
            WP4UI.Fill(pickInfo.rectTransform, 14f);
        }

        private void AddressCard(RectTransform page, int index, string address, string pageTitle, bool real)
        {
            RectTransform card = WP4UI.MakePanel(page, "Address" + index, Color.white, false);
            Place(card, new Vector2(0f, 1f), new Vector2(250f + index * 510f, -150f), new Vector2(490f, 190f));

            RectTransform logo = WP4UI.MakePanel(card, "Logo", new Color(0.12f, 0.36f, 0.55f, 1f), false);
            Place(logo, new Vector2(0f, 1f), new Vector2(46f, -46f), new Vector2(56f, 56f));
            Text logoText = WP4UI.MakeText(logo, "<b>SR</b>", 22, Color.white, TextAnchor.MiddleCenter);
            WP4UI.Fill(logoText.rectTransform);

            Text t = WP4UI.MakeText(card, "<b>" + pageTitle + "</b>\n<size=18><b>" + address + "</b></size>", 15,
                                    WP4UI.InkPrimary, TextAnchor.UpperLeft);
            Place(t.rectTransform, new Vector2(0f, 1f), new Vector2(290f, -50f), new Vector2(380f, 70f));

            Button pad = WP4UI.MakeButton(card, "Padlock (certificate)", WP4UI.PaperBtn, WP4UI.InkPrimary, () => ShowPadlock(real), 40f);
            Place(pad.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(126f, 34f), new Vector2(220f, 40f));
            Button open = WP4UI.MakeButton(card, "Log in here", WP4UI.AccentSage, Color.white, () => PickPortal(real), 40f);
            Place(open.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(364f, 34f), new Vector2(220f, 40f));
        }

        private void BuildInsidePage(RectTransform window)
        {
            RectTransform page = WP4UI.MakeEmpty(window, "InsidePage");
            page.anchorMin = Vector2.zero; page.anchorMax = Vector2.one;
            page.offsetMin = Vector2.zero; page.offsetMax = new Vector2(0f, -46f);
            insidePage = page.gameObject;

            RectTransform banner = WP4UI.MakePanel(page, "Banner", new Color(0.12f, 0.36f, 0.55f, 1f), false);
            WP4UI.TopBand(banner, 52f);
            Text name = WP4UI.MakeText(banner, "<b>SAN ROCCO HOSPITAL</b>  ·  Patient Portal", 18, Color.white, TextAnchor.MiddleLeft);
            WP4UI.Fill(name.rectTransform, 16f);
            sessionText = WP4UI.MakeText(banner, "", 15, WP4UI.PaperWhite, TextAnchor.MiddleRight);
            WP4UI.Fill(sessionText.rectTransform, 16f);

            string[] ids = { "appointments", "messages", "resources", "notices" };
            string[] labels = { "Appointments", "Messages", "Health Resources", "Notices" };
            for (int i = 0; i < ids.Length; i++)
            {
                string id = ids[i];
                Button b = WP4UI.MakeButton(page, labels[i], new Color(0.86f, 0.89f, 0.93f, 1f), WP4UI.InkPrimary, () => ShowMenu(id), 44f);
                Place(b.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(124f, -90f - i * 54f), new Vector2(208f, 44f));
            }

            RectTransform content = WP4UI.MakePanel(page, "Content", Color.white, false);
            content.anchorMin = Vector2.zero; content.anchorMax = Vector2.one;
            content.offsetMin = new Vector2(250f, 20f); content.offsetMax = new Vector2(-20f, -68f);
            contentText = WP4UI.MakeText(content, "", 16, WP4UI.InkPrimary, TextAnchor.UpperLeft);
            RectTransform ct = contentText.rectTransform;
            ct.anchorMin = new Vector2(0f, 1f); ct.anchorMax = new Vector2(1f, 1f); ct.pivot = new Vector2(0.5f, 1f);
            ct.offsetMin = new Vector2(20f, -200f); ct.offsetMax = new Vector2(-20f, -16f);

            contentButtons = WP4UI.MakeEmpty(content, "Links");
            contentButtons.anchorMin = new Vector2(0f, 0f); contentButtons.anchorMax = new Vector2(1f, 0f);
            contentButtons.pivot = new Vector2(0.5f, 0f);
            contentButtons.offsetMin = new Vector2(20f, 16f); contentButtons.offsetMax = new Vector2(-20f, 236f);
            VerticalLayoutGroup v = WP4UI.AddVertical(contentButtons.gameObject, 8, 0);
            v.childAlignment = TextAnchor.LowerLeft;
            v.childControlHeight = true; v.childForceExpandHeight = false;

            BuildPopup(page);
            insidePage.SetActive(false);
        }

        private void BuildPopup(RectTransform page)
        {
            RectTransform card = WP4UI.MakePanel(page, "FreeScannerPopup", new Color(1f, 0.96f, 0.72f, 1f));
            Place(card, new Vector2(1f, 1f), new Vector2(-200f, -150f), new Vector2(360f, 170f));
            Text t = WP4UI.MakeText(card,
                "<b>FREE VitaPulse heart scanner!</b>\nOnly today. Know your heart risk in 30 seconds.\n" +
                "<size=12><color=#666666>vitalpulse-check.biz</color></size>", 15, WP4UI.InkPrimary, TextAnchor.UpperLeft);
            Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(330f, 80f));
            Button get = WP4UI.MakeButton(card, "Get it free", WP4UI.SocialCoral, Color.white, () => ClickPopup(true), 38f);
            Place(get.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(100f, 30f), new Vector2(170f, 38f));
            Button x = WP4UI.MakeButton(card, "✕ Close", WP4UI.PaperBtn, WP4UI.InkPrimary, () => ClickPopup(false), 38f);
            Place(x.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(268f, 30f), new Vector2(150f, 38f));
            popup = card.gameObject;
            popup.SetActive(false);
        }

        private void BuildBreach(RectTransform window)
        {
            RectTransform cover = WP4UI.MakePanel(window, "Breach", new Color(0.18f, 0.02f, 0.03f, 0.95f));
            cover.anchorMin = Vector2.zero; cover.anchorMax = Vector2.one;
            cover.offsetMin = Vector2.zero; cover.offsetMax = new Vector2(0f, -46f);
            breachText = WP4UI.MakeText(cover, "", 18, new Color(1f, 0.78f, 0.75f, 1f), TextAnchor.MiddleCenter);
            RectTransform bt = breachText.rectTransform;
            bt.anchorMin = Vector2.zero; bt.anchorMax = Vector2.one;
            bt.offsetMin = new Vector2(40f, 110f); bt.offsetMax = new Vector2(-40f, -30f);
            Button go = WP4UI.MakeButton(cover, "Go to the PC tower now", new Color(0.78f, 0.10f, 0.12f, 1f), Color.white,
                                         Close, 56f, 18);
            Place(go.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(380f, 56f));
            breach = cover.gameObject;
            breach.SetActive(false);
        }

        private void AddContentButton(string label, Action onClick, Color color)
        {
            Color text = color == WP4UI.PaperBtn ? WP4UI.InkPrimary : Color.white;
            Button b = WP4UI.MakeButton(contentButtons, label, color, text, () => onClick(), 42f);
            WP4UI.SetLayout(b.gameObject, 42f);
        }

        /// <summary>Anchors rt at one point of its parent and places its centre at offset.</summary>
        private static void Place(RectTransform rt, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = offset;
        }
    }
}
