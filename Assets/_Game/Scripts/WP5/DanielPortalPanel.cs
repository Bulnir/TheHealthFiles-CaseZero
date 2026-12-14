using System;
using System.Collections.Generic;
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
        private RectTransform pickOutputStack;
        private bool sawDirectory;
        private bool sawRealPadlock;
        private int wrongPicks;

        private Text addressBar;
        private Text sessionText;
        private RectTransform contentStack;
        private readonly Dictionary<string, Image> navBgs = new Dictionary<string, Image>();
        private readonly Dictionary<string, Text> navLabels = new Dictionary<string, Text>();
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
            GameObject go = new GameObject("DanielPortalPanel", typeof(RectTransform));
            go.transform.SetParent(canvasRoot, false);
            WP4UI.Fill(go.GetComponent<RectTransform>());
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
            WP4UI.Clear(pickOutputStack);
            if (real)
            {
                sawRealPadlock = true;
                AddAuditBanner("✓   CONNECTION SECURE · VALID TLS",
                               new Color(0.910f, 0.961f, 0.933f, 1f), new Color(0.122f, 0.353f, 0.271f, 1f));
                AddAuditField("DOMAIN", RealAddress, true);
                AddAuditField("ISSUED TO", "Ospedale San Rocco, Medora");
                AddAuditField("ISSUER", "Medora Health Trust CA");
                AddAuditField("VALIDITY", "01 Oct 2026  →  30 Sep 2027");
                AddAuditNote("Organisation identity and TLS certificate are verified by Medora Health Trust CA.");
            }
            else
            {
                AddAuditBanner("!   CERTIFICATE EXPIRED",
                               new Color(0.988f, 0.918f, 0.918f, 1f), new Color(0.545f, 0.137f, 0.137f, 1f));
                AddAuditField("DOMAIN", FakeAddress, true);
                AddAuditField("ISSUED TO", "No organisation verified");
                AddAuditField("ISSUER", "FreeCert Auto (unverified)");
                AddAuditField("DOMAIN AGE", "Registered 4 days ago");
                AddAuditNote("<b>Rule #4:</b> Look-alike domains often add extra words like \"portal-login\".");
            }
            WP4Audio.Play("ui_click", 0.6f);
        }

        private void ShowDirectory()
        {
            sawDirectory = true;
            WP4UI.Clear(pickOutputStack);
            AddAuditBanner("MDHA OFFICIAL DIRECTORY",
                           new Color(0.965f, 0.925f, 0.933f, 1f), new Color(0.388f, 0.122f, 0.173f, 1f));
            AddAuditField("REGISTRY", "directory.mdha.medora.gov.it");
            AddAuditField("PROVIDER", "Ospedale San Rocco (Medora)");
            AddAuditField("OFFICIAL PORTAL", RealAddress, true);
            AddAuditNote("<b>Rule #9:</b> Always reach an official portal via the directory, not a link someone sent you.");
            WP4Audio.Play("paper_rustle", 0.5f);
        }

        private void ShowDefaultAuditOutput()
        {
            WP4UI.Clear(pickOutputStack);
            AddAuditBanner("AWAITING VERIFICATION",
                           new Color(0.937f, 0.922f, 0.890f, 1f), new Color(0.35f, 0.30f, 0.24f, 1f));
            AddAuditField("STEP 1", "Click Inspect Padlock on either portal to check its TLS certificate.");
            AddAuditField("STEP 2", "Open the MDHA Official Directory below to confirm the official address.");
        }

        private void AddAuditBanner(string label, Color bg, Color fg)
        {
            RectTransform bar = WP4UI.MakePanel(pickOutputStack, "Banner", bg, false);
            WP4UI.SetLayout(bar.gameObject, 34f);
            RectTransform leftBar = WP4UI.MakePanel(bar, "Stripe", fg, false);
            leftBar.anchorMin = new Vector2(0f, 0f); leftBar.anchorMax = new Vector2(0f, 1f);
            leftBar.pivot = new Vector2(0f, 0.5f); leftBar.sizeDelta = new Vector2(3.5f, 0f);

            Text t = WP4UI.MakeText(bar, "<b>" + label + "</b>", 12, fg, TextAnchor.MiddleLeft);
            t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one;
            t.rectTransform.offsetMin = new Vector2(12f, 0f); t.rectTransform.offsetMax = new Vector2(-8f, 0f);
        }

        private void AddAuditField(string key, string value, bool highlight = false)
        {
            RectTransform row = WP4UI.MakePanel(pickOutputStack, "Field_" + key, new Color(0.969f, 0.961f, 0.941f, 1f), false);
            float h = value.Length > 34 ? 66f : 48f;
            LayoutElement rowLe = WP4UI.SetLayout(row.gameObject, h);
            rowLe.flexibleHeight = 0f;

            RectTransform div = WP4UI.MakePanel(row, "Div", new Color(0.875f, 0.843f, 0.788f, 1f), false);
            div.anchorMin = new Vector2(0f, 0f); div.anchorMax = new Vector2(1f, 0f);
            div.pivot = new Vector2(0.5f, 0f); div.sizeDelta = new Vector2(0f, 1f);

            string valColor = highlight ? "#14273B" : "#2B241E";
            string valBody = highlight ? $"<b>{value}</b>" : value;
            Text t = WP4UI.MakeText(row,
                $"<size=10><color=#631F2C><b>{key}</b></color></size>\n<size=13><color={valColor}>{valBody}</color></size>",
                13, WP4UI.InkPrimary, TextAnchor.MiddleLeft);
            t.lineSpacing = 1.15f;
            t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one;
            t.rectTransform.offsetMin = new Vector2(10f, 8f); t.rectTransform.offsetMax = new Vector2(-10f, -6f);
        }

        private void AddAuditNote(string note)
        {
            RectTransform box = WP4UI.MakePanel(pickOutputStack, "Note", new Color(0.969f, 0.945f, 0.882f, 1f), false);
            WP4UI.SetLayout(box.gameObject, 54f);
            RectTransform accent = WP4UI.MakePanel(box, "Accent", new Color(0.761f, 0.600f, 0.278f, 1f), false);
            accent.anchorMin = new Vector2(0f, 0f); accent.anchorMax = new Vector2(0f, 1f);
            accent.pivot = new Vector2(0f, 0.5f); accent.sizeDelta = new Vector2(3f, 0f);

            Text t = WP4UI.MakeText(box, note, 12, new Color(0.290f, 0.231f, 0.133f, 1f), TextAnchor.MiddleLeft);
            t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one;
            t.rectTransform.offsetMin = new Vector2(10f, 4f); t.rectTransform.offsetMax = new Vector2(-8f, -4f);
        }

        private void PickPortal(bool real)
        {
            if (PortalVerified) return;
            if (!real)
            {
                wrongPicks++;
                shift.RegisterMistake("look-alike portal: " + FakeAddress + " is not in the official directory", 6f);
                PersonalizationManager.Instance?.RecordMistake(DhliDomain.Navigation, 8);
                WP4UI.Clear(pickOutputStack);
                AddAuditBanner("!   LOOK-ALIKE SITE DETECTED",
                               new Color(0.988f, 0.918f, 0.918f, 1f), new Color(0.545f, 0.137f, 0.137f, 1f));
                AddAuditField("PROBLEM", "Copies the logo, but not in MDHA directory and certificate is expired.");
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
            SetActiveNav("");
            WP4UI.Clear(contentStack);

            RectTransform card = AddPortalCard(contentStack, "SessionExpired", new Color(0.984f, 0.965f, 0.945f, 1f), new Color(0.835f, 0.729f, 0.651f, 1f), 160f);
            Text t = WP4UI.MakeText(card,
                "<size=18><b>Your portal session has expired</b></size>\n\n" +
                "For patient privacy, inactive sessions are automatically signed out after 3 minutes.",
                14, WP4UI.InkPrimary, TextAnchor.UpperLeft);
            t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one;
            t.rectTransform.offsetMin = new Vector2(20f, 64f); t.rectTransform.offsetMax = new Vector2(-20f, -18f);

            Button relogin = WP4UI.MakeButton(card, "Log in again  (−15 in-game minutes)", WP4UI.AccentOchre, Color.white, () =>
            {
                shift.JumpClockTo(Mathf.RoundToInt(shift.ClockMinutes) + 15);
                toast("Logged in again. That cost you 15 minutes of the shift.");
                StartSession();
            }, 40f, 14);
            RectTransform rt = relogin.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f); rt.anchoredPosition = new Vector2(20f, 16f); rt.sizeDelta = new Vector2(320f, 40f);
            WP4Audio.Play("wrong_buzz", 0.5f);
        }

        private void ShowMenu(string id)
        {
            if (sessionExpired) return;
            if (GuidanceFound) return;
            WP4UI.Clear(contentStack);

            string navKey = (id == "visiting" || id == "flu" || id == "guidance") ? "resources" : id;
            SetActiveNav(navKey);

            switch (id)
            {
                case "home":
                    addressBar.text = "<b>TLS</b>  ·  https://" + RealAddress + "/home";
                    BuildHomeView();
                    break;
                case "appointments":
                    wrongMenuClicks++;
                    addressBar.text = "<b>TLS</b>  ·  https://" + RealAddress + "/appointments";
                    AddSectionHeader("Outpatient & GP Visits", "Appointments");
                    AddInfoCard("No upcoming appointments",
                        "You currently have no scheduled visits at Ospedale San Rocco.\nTo book an appointment with your GP or a hospital specialist, contact the Central Booking Desk (CUP).",
                        116f);
                    break;
                case "messages":
                    wrongMenuClicks++;
                    addressBar.text = "<b>TLS</b>  ·  https://" + RealAddress + "/messages";
                    AddSectionHeader("Secure Patient Inbox", "Care Team Messages");
                    AddInfoCard("0 unread messages",
                        "You have no new messages from your care team. Your inbox is up to date.",
                        96f);
                    break;
                case "notices":
                    wrongMenuClicks++;
                    addressBar.text = "<b>TLS</b>  ·  https://" + RealAddress + "/notices";
                    AddSectionHeader("Public Bulletins", "Hospital Notices");
                    AddInfoCard("Car Park B — Maintenance Works",
                        "Car park B is closed for resurfacing works until 20 December. Visitors are advised to use Car Park A or public transit.",
                        96f);
                    AddInfoCard("Patient Security Reminder",
                        "Ospedale San Rocco never asks for your fiscal code, password, or bank details by e-mail, SMS, or phone.",
                        96f);
                    break;
                case "resources":
                    addressBar.text = "<b>TLS</b>  ·  https://" + RealAddress + "/health-resources";
                    AddSectionHeader("Public Patient Information", "Health Resources",
                        "Official clinical guidance and public notices published by Ospedale San Rocco.");
                    AddArticleRow("Visiting hours and parking", "Daily schedule 15:00–19:00  ·  ICU visitor limits", () => ShowMenu("visiting"));
                    AddArticleRow("Flu season 2026: vaccination", "Free vaccination eligibility for 65+ and healthcare workers", () => ShowMenu("flu"));
                    AddArticleRow("Digital health apps: our guidance", "Updated 14 Nov 2026  ·  Medical devices, CE mark & endorsement policy", () => ShowMenu("guidance"));
                    break;
                case "visiting":
                    addressBar.text = "<b>TLS</b>  ·  https://" + RealAddress + "/health-resources/visiting";
                    AddBackRow("← Back to Health Resources", () => ShowMenu("resources"));
                    AddInfoCard("Visiting hours & parking",
                        "General wards are open to visitors every day from <b>15:00 to 19:00</b>.\nIntensive Care Units allow one visitor per patient at a time. Short-stay parking is available in Car Park A.",
                        126f);
                    break;
                case "flu":
                    addressBar.text = "<b>TLS</b>  ·  https://" + RealAddress + "/health-resources/flu-2026";
                    AddBackRow("← Back to Health Resources", () => ShowMenu("resources"));
                    AddInfoCard("Flu season 2026: vaccination",
                        "Seasonal influenza vaccination is free of charge for residents over 65, people with chronic conditions, and healthcare workers.\nAsk your GP or book through the regional vaccination portal.",
                        126f);
                    break;
                case "guidance":
                    addressBar.text = "<b>TLS</b>  ·  https://" + RealAddress + "/health-resources/digital-health-apps";
                    BuildGuidanceView();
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
            addressBar.text = "<b>TLS</b>  ·  https://" + RealAddress + "/signed-out";
            toast("Evidence: Official Clinical Evidence Guidance. San Rocco never approved VitaPulse.");

            SetActiveNav("");
            WP4UI.Clear(contentStack);
            BuildSignedOutView();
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

            RectTransform window = WP4UI.MakePanel(dim, "Window", new Color(0.957f, 0.961f, 0.969f, 1f));
            WP4UI.Center(window, new Vector2(1060f, 620f));

            // Sub-header bar aligned with HealthWire / HealthGram (navy + gold accent rule)
            RectTransform bar = WP4UI.MakePanel(window, "BrowserBar", new Color(0.137f, 0.196f, 0.271f, 1f), false);
            WP4UI.TopBand(bar, 44f);
            RectTransform barGold = WP4UI.MakePanel(bar, "GoldRule", new Color(0.761f, 0.600f, 0.278f, 1f), false);
            barGold.anchorMin = new Vector2(0f, 0f); barGold.anchorMax = new Vector2(1f, 0f);
            barGold.pivot = new Vector2(0.5f, 0f); barGold.sizeDelta = new Vector2(0f, 2f);

            addressBar = WP4UI.MakeText(bar, "<b>San Rocco Hospital Portal Check</b>   <color=#E6D4B8>·  Same logo, two addresses — verify before logging in</color>",
                                        14, WP4UI.PaperWhite, TextAnchor.MiddleLeft);
            addressBar.rectTransform.anchorMin = Vector2.zero; addressBar.rectTransform.anchorMax = Vector2.one;
            addressBar.rectTransform.offsetMin = new Vector2(16f, 2f); addressBar.rectTransform.offsetMax = new Vector2(-110f, 0f);

            Button close = WP4UI.MakeButton(bar, "✕ Close", new Color(0.388f, 0.122f, 0.173f, 1f), Color.white, Close, 30f, 13);
            Place(close.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(-54f, 1f), new Vector2(86f, 30f));

            BuildPickPage(window);
            BuildInsidePage(window);
            BuildBreach(window);
            root.SetActive(false);
        }

        private void BuildPickPage(RectTransform window)
        {
            RectTransform page = WP4UI.MakeEmpty(window, "PickPage");
            page.anchorMin = Vector2.zero; page.anchorMax = Vector2.one;
            page.offsetMin = Vector2.zero; page.offsetMax = new Vector2(0f, -44f);
            pickPage = page.gameObject;

            // ---- LEFT COLUMN (68%): Two realistic mini-browser portal cards + Rule #4 & #9 bar ----
            RectTransform left = WP4UI.MakePanel(page, "LeftArea", new Color(0.957f, 0.961f, 0.969f, 1f), false);
            left.anchorMin = new Vector2(0f, 0f); left.anchorMax = new Vector2(0.68f, 1f);
            left.offsetMin = Vector2.zero; left.offsetMax = Vector2.zero;

            RectTransform cardsArea = WP4UI.MakeEmpty(left, "CardsArea");
            cardsArea.anchorMin = Vector2.zero; cardsArea.anchorMax = Vector2.one;
            cardsArea.offsetMin = new Vector2(22f, 88f); cardsArea.offsetMax = new Vector2(-22f, -22f);

            AddressCard(cardsArea, 0, RealAddress, "Patient Portal", true);
            AddressCard(cardsArea, 1, FakeAddress, "Secure Login", false);

            // Bottom Rule #4 & #9 Tip Bar (warm cream + gold left stripe)
            RectTransform tipBg = WP4UI.MakePanel(left, "RuleTip", new Color(0.969f, 0.945f, 0.882f, 1f), false);
            tipBg.anchorMin = new Vector2(0f, 0f); tipBg.anchorMax = new Vector2(1f, 0f);
            tipBg.pivot = new Vector2(0.5f, 0f);
            tipBg.offsetMin = new Vector2(22f, 18f); tipBg.offsetMax = new Vector2(-22f, 72f);

            RectTransform tipAccent = WP4UI.MakePanel(tipBg, "Accent", new Color(0.761f, 0.600f, 0.278f, 1f), false);
            tipAccent.anchorMin = new Vector2(0f, 0f); tipAccent.anchorMax = new Vector2(0f, 1f);
            tipAccent.pivot = new Vector2(0f, 0.5f); tipAccent.sizeDelta = new Vector2(4f, 0f);

            Text tipText = WP4UI.MakeText(tipBg,
                "<b>Rule #4 & #9:</b> Never judge by the logo alone — inspect the padlock certificate or verify the address in the MDHA Official Directory.",
                13, new Color(0.290f, 0.231f, 0.133f, 1f), TextAnchor.MiddleLeft);
            tipText.rectTransform.anchorMin = Vector2.zero; tipText.rectTransform.anchorMax = Vector2.one;
            tipText.rectTransform.offsetMin = new Vector2(14f, 4f); tipText.rectTransform.offsetMax = new Vector2(-12f, -4f);

            // ---- RIGHT COLUMN (32%): DHIO Portal Audit Dossier (aligned with Day 1 & Day 2) ----
            RectTransform dossier = WP4UI.MakePanel(page, "DossierPanel", new Color(0.961f, 0.941f, 0.902f, 1f), false);
            dossier.anchorMin = new Vector2(0.68f, 0f); dossier.anchorMax = new Vector2(1f, 1f);
            dossier.offsetMin = Vector2.zero; dossier.offsetMax = Vector2.zero;

            RectTransform leftBorder = WP4UI.MakePanel(dossier, "Border", new Color(0.788f, 0.725f, 0.624f, 1f), false);
            leftBorder.anchorMin = new Vector2(0f, 0f); leftBorder.anchorMax = new Vector2(0f, 1f);
            leftBorder.pivot = new Vector2(0f, 0.5f); leftBorder.sizeDelta = new Vector2(1.5f, 0f);

            // Wine / Burgundy Dossier Header
            RectTransform dHead = WP4UI.MakePanel(dossier, "Header", new Color(0.388f, 0.122f, 0.173f, 1f), false);
            WP4UI.TopBand(dHead, 64f);
            RectTransform dGold = WP4UI.MakePanel(dHead, "GoldRule", new Color(0.761f, 0.600f, 0.278f, 1f), false);
            dGold.anchorMin = new Vector2(0f, 0f); dGold.anchorMax = new Vector2(1f, 0f);
            dGold.pivot = new Vector2(0.5f, 0f); dGold.sizeDelta = new Vector2(0f, 2f);

            Text dTitle = WP4UI.MakeText(dHead, "<b>DHIO PORTAL AUDIT</b>\n<size=12><color=#E6D4B8>Case 03  ·  Daniel Conti</color></size>",
                                         15, new Color(0.976f, 0.957f, 0.918f, 1f), TextAnchor.MiddleLeft);
            dTitle.rectTransform.anchorMin = Vector2.zero; dTitle.rectTransform.anchorMax = Vector2.one;
            dTitle.rectTransform.offsetMin = new Vector2(16f, 4f); dTitle.rectTransform.offsetMax = new Vector2(-14f, -4f);

            // Inspector Output Box
            RectTransform infoBorder = WP4UI.MakePanel(dossier, "InfoBorder", new Color(0.831f, 0.780f, 0.698f, 1f), false);
            infoBorder.anchorMin = Vector2.zero; infoBorder.anchorMax = Vector2.one;
            infoBorder.offsetMin = new Vector2(16f, 130f); infoBorder.offsetMax = new Vector2(-16f, -80f);

            RectTransform infoBox = WP4UI.MakePanel(infoBorder, "Info", new Color(0.984f, 0.976f, 0.957f, 1f), false);
            WP4UI.Fill(infoBox, 1.5f);

            Text outLabel = WP4UI.MakeText(infoBox, "<b>CERTIFICATE & DIRECTORY OUTPUT</b>", 11,
                                           new Color(0.388f, 0.122f, 0.173f, 1f), TextAnchor.UpperLeft);
            outLabel.rectTransform.anchorMin = new Vector2(0f, 1f); outLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
            outLabel.rectTransform.pivot = new Vector2(0.5f, 1f);
            outLabel.rectTransform.offsetMin = new Vector2(14f, -30f); outLabel.rectTransform.offsetMax = new Vector2(-14f, -12f);

            pickOutputStack = WP4UI.MakeEmpty(infoBox, "AuditOutputStack");
            pickOutputStack.anchorMin = Vector2.zero; pickOutputStack.anchorMax = Vector2.one;
            pickOutputStack.offsetMin = new Vector2(12f, 12f); pickOutputStack.offsetMax = new Vector2(-12f, -34f);
            VerticalLayoutGroup outV = WP4UI.AddVertical(pickOutputStack.gameObject, 6, 0);
            outV.childAlignment = TextAnchor.UpperLeft;
            outV.childControlWidth = true; outV.childForceExpandWidth = true;
            outV.childControlHeight = true; outV.childForceExpandHeight = false;
            ShowDefaultAuditOutput();

            // Dossier Action Buttons
            Button dir = WP4UI.MakeButton(dossier, "Open MDHA Official Directory", new Color(0.388f, 0.122f, 0.173f, 1f), Color.white, ShowDirectory, 44f, 14);
            RectTransform dirRt = dir.GetComponent<RectTransform>();
            dirRt.anchorMin = new Vector2(0f, 0f); dirRt.anchorMax = new Vector2(1f, 0f);
            dirRt.pivot = new Vector2(0.5f, 0f);
            dirRt.offsetMin = new Vector2(16f, 68f); dirRt.offsetMax = new Vector2(-16f, 114f);

            Button hint = WP4UI.MakeButton(dossier, "Call Daniel back (hint)", new Color(0.878f, 0.839f, 0.769f, 1f), WP4UI.InkPrimary,
                () => GiveHint("portal_verified", "I looked at both URLs just by their appearance. There isn't enough proof that either is officially recognized."), 38f, 13);
            RectTransform hintRt = hint.GetComponent<RectTransform>();
            hintRt.anchorMin = new Vector2(0f, 0f); hintRt.anchorMax = new Vector2(1f, 0f);
            hintRt.pivot = new Vector2(0.5f, 0f);
            hintRt.offsetMin = new Vector2(16f, 18f); hintRt.offsetMax = new Vector2(-16f, 58f);
        }

        private void AddressCard(RectTransform parent, int index, string address, string subtitle, bool real)
        {
            // Outer 1px border frame — two strictly symmetrical cards (zero spoiler)
            RectTransform frame = WP4UI.MakePanel(parent, "Address" + index, new Color(0.831f, 0.855f, 0.890f, 1f), false);
            frame.anchorMin = new Vector2(index == 0 ? 0f : 0.515f, 0f);
            frame.anchorMax = new Vector2(index == 0 ? 0.485f : 1f, 1f);
            frame.offsetMin = Vector2.zero; frame.offsetMax = Vector2.zero;

            RectTransform card = WP4UI.MakePanel(frame, "Card", Color.white, false);
            WP4UI.Fill(card, 1.5f);

            // 1. Mini Browser Address Bar
            RectTransform urlBar = WP4UI.MakePanel(card, "UrlBar", new Color(0.914f, 0.929f, 0.949f, 1f), false);
            WP4UI.TopBand(urlBar, 40f);
            RectTransform urlDiv = WP4UI.MakePanel(urlBar, "Div", new Color(0.831f, 0.855f, 0.890f, 1f), false);
            urlDiv.anchorMin = new Vector2(0f, 0f); urlDiv.anchorMax = new Vector2(1f, 0f);
            urlDiv.pivot = new Vector2(0.5f, 0f); urlDiv.sizeDelta = new Vector2(0f, 1f);

            Button tlsPill = WP4UI.MakeButton(urlBar, "TLS", Color.white, new Color(0.137f, 0.196f, 0.271f, 1f), () => ShowPadlock(real), 24f, 11);
            RectTransform tlsRt = tlsPill.GetComponent<RectTransform>();
            Place(tlsRt, new Vector2(0f, 0.5f), new Vector2(30f, 0f), new Vector2(42f, 24f));

            Text urlTxt = WP4UI.MakeText(urlBar, "<b>" + address + "</b>", 13, new Color(0.137f, 0.196f, 0.271f, 1f), TextAnchor.MiddleLeft);
            urlTxt.rectTransform.anchorMin = Vector2.zero; urlTxt.rectTransform.anchorMax = Vector2.one;
            urlTxt.rectTransform.offsetMin = new Vector2(58f, 0f); urlTxt.rectTransform.offsetMax = new Vector2(-10f, 0f);

            // 2. Hospital Portal Preview Body
            RectTransform body = WP4UI.MakePanel(card, "Body", new Color(0.973f, 0.980f, 0.992f, 1f), false);
            body.anchorMin = Vector2.zero; body.anchorMax = Vector2.one;
            body.offsetMin = new Vector2(0f, 64f); body.offsetMax = new Vector2(0f, -40f);

            RectTransform inner = WP4UI.MakeEmpty(body, "Inner");
            inner.anchorMin = Vector2.zero; inner.anchorMax = Vector2.one;
            inner.offsetMin = new Vector2(22f, 18f); inner.offsetMax = new Vector2(-22f, -22f);
            VerticalLayoutGroup v = WP4UI.AddVertical(inner.gameObject, 10, 0);
            v.childAlignment = TextAnchor.MiddleCenter;
            v.childControlWidth = false; v.childForceExpandWidth = false;
            v.childControlHeight = false; v.childForceExpandHeight = false;

            // Hospital SR Crest
            RectTransform logo = WP4UI.MakePanel(inner, "Logo", new Color(0.110f, 0.333f, 0.533f, 1f), false);
            logo.sizeDelta = new Vector2(58f, 58f);
            WP4UI.SetLayout(logo.gameObject, 58f, 58f);
            Text logoText = WP4UI.MakeText(logo, "<b>SR</b>", 24, Color.white, TextAnchor.MiddleCenter);
            WP4UI.Fill(logoText.rectTransform);

            // Hospital Name & Subtitle
            Text titleTxt = WP4UI.MakeText(inner, "<b>San Rocco Hospital</b>\n<size=13><color=#5B6B7C>" + subtitle + "</color></size>",
                                           17, new Color(0.102f, 0.169f, 0.235f, 1f), TextAnchor.MiddleCenter);
            titleTxt.rectTransform.sizeDelta = new Vector2(310f, 44f);
            WP4UI.SetLayout(titleTxt.gameObject, 44f, 310f);

            // Realistic Mock Login Fields (non-interactive visual preview)
            AddMockField(inner, "Fiscal Code / Email");
            AddMockField(inner, "••••••••••••");

            // 3. Bottom Action Footer (Inspect Padlock + Log in)
            RectTransform footer = WP4UI.MakePanel(card, "Footer", new Color(0.980f, 0.984f, 0.992f, 1f), false);
            footer.anchorMin = new Vector2(0f, 0f); footer.anchorMax = new Vector2(1f, 0f);
            footer.pivot = new Vector2(0.5f, 0f); footer.sizeDelta = new Vector2(0f, 64f);

            RectTransform footDiv = WP4UI.MakePanel(footer, "Div", new Color(0.890f, 0.910f, 0.937f, 1f), false);
            footDiv.anchorMin = new Vector2(0f, 1f); footDiv.anchorMax = new Vector2(1f, 1f);
            footDiv.pivot = new Vector2(0.5f, 1f); footDiv.sizeDelta = new Vector2(0f, 1f);

            Button pad = WP4UI.MakeButton(footer, "Inspect Padlock", new Color(0.902f, 0.875f, 0.824f, 1f), new Color(0.165f, 0.141f, 0.118f, 1f), () => ShowPadlock(real), 40f, 13);
            RectTransform padRt = pad.GetComponent<RectTransform>();
            padRt.anchorMin = new Vector2(0.04f, 0.5f); padRt.anchorMax = new Vector2(0.485f, 0.5f);
            padRt.pivot = new Vector2(0.5f, 0.5f); padRt.offsetMin = new Vector2(0f, -20f); padRt.offsetMax = new Vector2(0f, 20f);

            Button open = WP4UI.MakeButton(footer, "Log in  →", new Color(0.122f, 0.353f, 0.271f, 1f), Color.white, () => PickPortal(real), 40f, 14);
            RectTransform openRt = open.GetComponent<RectTransform>();
            openRt.anchorMin = new Vector2(0.515f, 0.5f); openRt.anchorMax = new Vector2(0.96f, 0.5f);
            openRt.pivot = new Vector2(0.5f, 0.5f); openRt.offsetMin = new Vector2(0f, -20f); openRt.offsetMax = new Vector2(0f, 20f);
        }

        private static void AddMockField(RectTransform parent, string placeholder)
        {
            RectTransform fieldBorder = WP4UI.MakePanel(parent, "MockField", new Color(0.863f, 0.890f, 0.925f, 1f), false);
            fieldBorder.sizeDelta = new Vector2(280f, 34f);
            WP4UI.SetLayout(fieldBorder.gameObject, 34f, 280f);

            RectTransform fieldBg = WP4UI.MakePanel(fieldBorder, "Bg", new Color(0.941f, 0.953f, 0.969f, 1f), false);
            WP4UI.Fill(fieldBg, 1f);

            Text txt = WP4UI.MakeText(fieldBg, placeholder, 12, new Color(0.490f, 0.549f, 0.612f, 1f), TextAnchor.MiddleLeft);
            txt.rectTransform.anchorMin = Vector2.zero; txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = new Vector2(10f, 0f); txt.rectTransform.offsetMax = new Vector2(-10f, 0f);
        }

        private void BuildInsidePage(RectTransform window)
        {
            RectTransform page = WP4UI.MakeEmpty(window, "InsidePage");
            page.anchorMin = Vector2.zero; page.anchorMax = Vector2.one;
            page.offsetMin = Vector2.zero; page.offsetMax = new Vector2(0f, -44f);
            insidePage = page.gameObject;

            // 1. Hospital Portal Header Banner (Option B: Full-Width Realistic Regional Hospital Portal)
            RectTransform banner = WP4UI.MakePanel(page, "Banner", new Color(0.110f, 0.333f, 0.533f, 1f), false);
            WP4UI.TopBand(banner, 62f);

            RectTransform crest = WP4UI.MakePanel(banner, "Crest", new Color(1f, 1f, 1f, 0.16f), false);
            Place(crest, new Vector2(0f, 0.5f), new Vector2(36f, 0f), new Vector2(38f, 38f));
            Text crestTxt = WP4UI.MakeText(crest, "<b>SR</b>", 16, Color.white, TextAnchor.MiddleCenter);
            WP4UI.Fill(crestTxt.rectTransform);

            Text name = WP4UI.MakeText(banner,
                "<b>OSPEDALE SAN ROCCO</b>\n<size=12><color=#CFE2F5>Official Regional Patient Portal  ·  Medora</color></size>",
                16, Color.white, TextAnchor.MiddleLeft);
            name.rectTransform.anchorMin = Vector2.zero; name.rectTransform.anchorMax = Vector2.one;
            name.rectTransform.offsetMin = new Vector2(66f, 4f); name.rectTransform.offsetMax = new Vector2(-340f, -4f);

            RectTransform sessionPill = WP4UI.MakePanel(banner, "SessionPill", new Color(0.078f, 0.239f, 0.380f, 1f), false);
            Place(sessionPill, new Vector2(1f, 0.5f), new Vector2(-132f, 0f), new Vector2(228f, 32f));
            sessionText = WP4UI.MakeText(sessionPill, "SESSION EXPIRES IN <b>3:00</b>", 13, WP4UI.PaperWhite, TextAnchor.MiddleCenter);
            WP4UI.Fill(sessionText.rectTransform, 6f);

            // 2. Left Deep Clinical-Blue Navigation Sidebar
            RectTransform sidebar = WP4UI.MakePanel(page, "Sidebar", new Color(0.082f, 0.235f, 0.380f, 1f), false);
            sidebar.anchorMin = new Vector2(0f, 0f); sidebar.anchorMax = new Vector2(0f, 1f);
            sidebar.pivot = new Vector2(0f, 0.5f);
            sidebar.offsetMin = new Vector2(0f, 0f); sidebar.offsetMax = new Vector2(224f, -62f);

            Text menuHdr = WP4UI.MakeText(sidebar, "<b>PATIENT MENU</b>", 11, new Color(0.56f, 0.70f, 0.83f, 1f), TextAnchor.MiddleLeft);
            menuHdr.rectTransform.anchorMin = new Vector2(0f, 1f); menuHdr.rectTransform.anchorMax = new Vector2(1f, 1f);
            menuHdr.rectTransform.pivot = new Vector2(0.5f, 1f);
            menuHdr.rectTransform.offsetMin = new Vector2(18f, -38f); menuHdr.rectTransform.offsetMax = new Vector2(-14f, -16f);

            navBgs.Clear();
            navLabels.Clear();
            string[] ids = { "home", "appointments", "messages", "resources", "notices" };
            string[] labels = { "Portal Home", "Appointments", "Messages", "Health Resources", "Notices" };
            for (int i = 0; i < ids.Length; i++)
            {
                string id = ids[i];
                Button b = WP4UI.MakeButton(sidebar, labels[i], new Color(1f, 1f, 1f, 0.06f), new Color(0.84f, 0.90f, 0.96f, 1f), () => ShowMenu(id), 42f, 14);
                RectTransform brt = b.GetComponent<RectTransform>();
                brt.anchorMin = new Vector2(0f, 1f); brt.anchorMax = new Vector2(1f, 1f);
                brt.pivot = new Vector2(0.5f, 1f);
                brt.offsetMin = new Vector2(12f, -90f - i * 48f); brt.offsetMax = new Vector2(-12f, -48f - i * 48f);

                Text lbl = b.GetComponentInChildren<Text>();
                if (lbl != null)
                {
                    lbl.alignment = TextAnchor.MiddleLeft;
                    lbl.rectTransform.offsetMin = new Vector2(14f, 0f);
                }
                navBgs[id] = b.GetComponent<Image>();
                navLabels[id] = lbl;
            }

            // Sidebar bottom verified seal
            Text sideFoot = WP4UI.MakeText(sidebar,
                "<size=11><color=#8FB3D4><b>Patient:</b> D. Conti\n<b>Host:</b> portal.sanrocco-hospital.it</color></size>",
                11, new Color(0.75f, 0.85f, 0.94f, 1f), TextAnchor.LowerLeft);
            sideFoot.rectTransform.anchorMin = new Vector2(0f, 0f); sideFoot.rectTransform.anchorMax = new Vector2(1f, 0f);
            sideFoot.rectTransform.pivot = new Vector2(0.5f, 0f);
            sideFoot.rectTransform.offsetMin = new Vector2(16f, 16f); sideFoot.rectTransform.offsetMax = new Vector2(-14f, 64f);

            // 3. Main Content Area (Zero dead void — top-aligned structured cards)
            RectTransform mainBg = WP4UI.MakePanel(page, "MainContentBg", new Color(0.957f, 0.965f, 0.976f, 1f), false);
            mainBg.anchorMin = Vector2.zero; mainBg.anchorMax = Vector2.one;
            mainBg.offsetMin = new Vector2(224f, 0f); mainBg.offsetMax = new Vector2(0f, -62f);

            contentStack = WP4UI.MakeEmpty(mainBg, "ContentStack");
            contentStack.anchorMin = Vector2.zero; contentStack.anchorMax = Vector2.one;
            contentStack.offsetMin = new Vector2(28f, 20f); contentStack.offsetMax = new Vector2(-28f, -22f);
            VerticalLayoutGroup stackV = WP4UI.AddVertical(contentStack.gameObject, 12, 0);
            stackV.childAlignment = TextAnchor.UpperLeft;
            stackV.childControlWidth = true; stackV.childForceExpandWidth = true;
            stackV.childControlHeight = true; stackV.childForceExpandHeight = false;

            BuildPopup(page);
            insidePage.SetActive(false);
        }

        private void SetActiveNav(string activeId)
        {
            foreach (var kv in navBgs)
            {
                bool active = kv.Key == activeId;
                if (kv.Value != null)
                    kv.Value.color = active ? new Color(1f, 1f, 1f, 0.22f) : new Color(1f, 1f, 1f, 0.05f);
                if (navLabels.TryGetValue(kv.Key, out Text lbl) && lbl != null)
                {
                    lbl.color = active ? Color.white : new Color(0.84f, 0.90f, 0.96f, 1f);
                    lbl.fontStyle = active ? FontStyle.Bold : FontStyle.Normal;
                }
            }
        }

        private void BuildHomeView()
        {
            // Welcome Banner
            RectTransform welcome = AddPortalCard(contentStack, "WelcomeCard", new Color(0.929f, 0.957f, 0.980f, 1f), new Color(0.820f, 0.875f, 0.925f, 1f), 76f);
            Text wt = WP4UI.MakeText(welcome,
                "<b>Welcome back, Daniel Conti</b>\n<size=13><color=#4C6278>Ospedale San Rocco · Verified Patient Portal · Session expires after 3 minutes of inactivity</color></size>",
                16, new Color(0.078f, 0.212f, 0.337f, 1f), TextAnchor.MiddleLeft);
            wt.rectTransform.anchorMin = Vector2.zero; wt.rectTransform.anchorMax = Vector2.one;
            wt.rectTransform.offsetMin = new Vector2(18f, 8f); wt.rectTransform.offsetMax = new Vector2(-140f, -8f);

            RectTransform badge = WP4UI.MakePanel(welcome, "TlsBadge", new Color(0.122f, 0.353f, 0.271f, 1f), false);
            Place(badge, new Vector2(1f, 0.5f), new Vector2(-66f, 0f), new Vector2(104f, 26f));
            Text bt = WP4UI.MakeText(badge, "<b>TLS VERIFIED</b>", 11, Color.white, TextAnchor.MiddleCenter);
            WP4UI.Fill(bt.rectTransform);

            // 3 Quick-Status Summary Cards Row (strictly 112px tall — never stretches!)
            RectTransform row = WP4UI.MakeEmpty(contentStack, "SummaryRow");
            row.sizeDelta = new Vector2(0f, 112f);
            LayoutElement rowLe = WP4UI.SetLayout(row.gameObject, 112f);
            rowLe.flexibleHeight = 0f;
            HorizontalLayoutGroup h = WP4UI.AddHorizontal(row.gameObject, 12, 0);
            h.childControlWidth = true; h.childForceExpandWidth = true;
            h.childControlHeight = true; h.childForceExpandHeight = false;

            AddQuickTile(row, "APPOINTMENTS", "No upcoming visits", "Book with GP or specialist", () => ShowMenu("appointments"));
            AddQuickTile(row, "CARE TEAM MESSAGES", "0 unread messages", "Inbox is up to date", () => ShowMenu("messages"));
            AddQuickTile(row, "HOSPITAL NOTICES", "2 active bulletins", "Car park B & security note", () => ShowMenu("notices"));

            // Helpful guidance bar
            RectTransform tip = AddPortalCard(contentStack, "HomeTip", new Color(0.980f, 0.969f, 0.941f, 1f), new Color(0.886f, 0.847f, 0.765f, 1f), 56f);
            RectTransform stripe = WP4UI.MakePanel(tip, "Stripe", new Color(0.761f, 0.600f, 0.278f, 1f), false);
            stripe.anchorMin = new Vector2(0f, 0f); stripe.anchorMax = new Vector2(0f, 1f);
            stripe.pivot = new Vector2(0f, 0.5f); stripe.sizeDelta = new Vector2(4f, 0f);
            Text tipTxt = WP4UI.MakeText(tip,
                "<b>Looking for official hospital statements on sleep or wellness apps?</b> Open <b>Health Resources</b> from the menu on the left.",
                13, new Color(0.290f, 0.231f, 0.133f, 1f), TextAnchor.MiddleLeft);
            tipTxt.rectTransform.anchorMin = Vector2.zero; tipTxt.rectTransform.anchorMax = Vector2.one;
            tipTxt.rectTransform.offsetMin = new Vector2(16f, 6f); tipTxt.rectTransform.offsetMax = new Vector2(-14f, -6f);
        }

        private void AddQuickTile(RectTransform row, string category, string headline, string sub, Action onClick)
        {
            RectTransform border = WP4UI.MakePanel(row, "Tile_" + category, new Color(0.863f, 0.890f, 0.925f, 1f), true);
            LayoutElement tileLe = WP4UI.SetLayout(border.gameObject, 112f);
            tileLe.flexibleHeight = 0f;
            Button btn = border.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick());

            RectTransform inner = WP4UI.MakePanel(border, "Bg", Color.white, true);
            WP4UI.Fill(inner, 1f);
            btn.targetGraphic = inner.GetComponent<Image>();

            Text txt = WP4UI.MakeText(inner,
                $"<size=11><color=#5B6B7C><b>{category}</b></color></size>\n<size=15><b>{headline}</b></size>\n<size=12><color=#667585>{sub}</color></size>",
                14, new Color(0.102f, 0.169f, 0.235f, 1f), TextAnchor.MiddleLeft);
            txt.rectTransform.anchorMin = Vector2.zero; txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = new Vector2(14f, 10f); txt.rectTransform.offsetMax = new Vector2(-12f, -10f);
        }

        private void AddSectionHeader(string eyebrow, string heading, string subtitle = null)
        {
            float h = string.IsNullOrEmpty(subtitle) ? 48f : 68f;
            RectTransform box = WP4UI.MakeEmpty(contentStack, "SectionHeader");
            WP4UI.SetLayout(box.gameObject, h);

            string body = $"<size=11><color=#1C5588><b>{eyebrow.ToUpperInvariant()}</b></color></size>\n<size=19><b>{heading}</b></size>";
            if (!string.IsNullOrEmpty(subtitle))
                body += $"\n<size=13><color=#5B6B7C>{subtitle}</color></size>";

            Text t = WP4UI.MakeText(box, body, 15, new Color(0.078f, 0.153f, 0.231f, 1f), TextAnchor.UpperLeft);
            WP4UI.Fill(t.rectTransform);
        }

        private void AddInfoCard(string title, string body, float height)
        {
            RectTransform card = AddPortalCard(contentStack, "InfoCard", Color.white, new Color(0.831f, 0.867f, 0.910f, 1f), height);
            Text t = WP4UI.MakeText(card, $"<b>{title}</b>\n<size=13><color=#3B4A59>{body}</color></size>",
                                    15, new Color(0.102f, 0.169f, 0.235f, 1f), TextAnchor.MiddleLeft);
            t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one;
            t.rectTransform.offsetMin = new Vector2(18f, 10f); t.rectTransform.offsetMax = new Vector2(-18f, -10f);
        }

        private void AddArticleRow(string title, string subtitle, Action onClick)
        {
            RectTransform card = AddPortalCard(contentStack, "Article", Color.white, new Color(0.831f, 0.867f, 0.910f, 1f), 68f);
            Image cardImg = card.GetComponent<Image>();
            cardImg.raycastTarget = true;
            Button btn = card.gameObject.AddComponent<Button>();
            btn.targetGraphic = cardImg;
            ColorBlock cb = btn.colors;
            cb.highlightedColor = new Color(0.945f, 0.969f, 0.992f, 1f);
            cb.pressedColor = new Color(0.886f, 0.933f, 0.976f, 1f);
            btn.colors = cb;
            btn.onClick.AddListener(() => onClick());

            Text t = WP4UI.MakeText(card, $"<b>{title}</b>\n<size=12><color=#5B6B7C>{subtitle}</color></size>",
                                    15, new Color(0.102f, 0.169f, 0.235f, 1f), TextAnchor.MiddleLeft);
            t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one;
            t.rectTransform.offsetMin = new Vector2(18f, 8f); t.rectTransform.offsetMax = new Vector2(-110f, -8f);

            Text read = WP4UI.MakeText(card, "<b>Read  →</b>", 13, new Color(0.110f, 0.333f, 0.533f, 1f), TextAnchor.MiddleRight);
            read.rectTransform.anchorMin = Vector2.zero; read.rectTransform.anchorMax = Vector2.one;
            read.rectTransform.offsetMin = new Vector2(18f, 8f); read.rectTransform.offsetMax = new Vector2(-18f, -8f);
        }

        private void AddBackRow(string label, Action onClick, string rightNote = null)
        {
            RectTransform row = WP4UI.MakeEmpty(contentStack, "BackRow");
            WP4UI.SetLayout(row.gameObject, 34f);

            Button back = WP4UI.MakeButton(row, label, new Color(0.902f, 0.875f, 0.824f, 1f), new Color(0.165f, 0.141f, 0.118f, 1f), onClick, 32f, 13);
            RectTransform brt = back.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0f, 0.5f); brt.anchorMax = new Vector2(0f, 0.5f);
            brt.pivot = new Vector2(0f, 0.5f); brt.anchoredPosition = Vector2.zero; brt.sizeDelta = new Vector2(224f, 32f);

            if (!string.IsNullOrEmpty(rightNote))
            {
                Text rt = WP4UI.MakeText(row, rightNote, 12, new Color(0.357f, 0.420f, 0.486f, 1f), TextAnchor.MiddleRight);
                WP4UI.Fill(rt.rectTransform);
            }
        }

        private void BuildGuidanceView()
        {
            AddBackRow("← Back to Health Resources", () => ShowMenu("resources"), "Updated 14 Nov 2026");

            // Official Clinical Advisory Document Card
            RectTransform doc = AddPortalCard(contentStack, "ClinicalAdvisory", Color.white, new Color(0.788f, 0.839f, 0.894f, 1f), 258f);

            // Document Header Band
            RectTransform hdr = WP4UI.MakePanel(doc, "DocHeader", new Color(0.929f, 0.953f, 0.976f, 1f), false);
            WP4UI.TopBand(hdr, 58f);
            RectTransform hdrDiv = WP4UI.MakePanel(hdr, "Div", new Color(0.835f, 0.882f, 0.933f, 1f), false);
            hdrDiv.anchorMin = new Vector2(0f, 0f); hdrDiv.anchorMax = new Vector2(1f, 0f);
            hdrDiv.pivot = new Vector2(0.5f, 0f); hdrDiv.sizeDelta = new Vector2(0f, 1f);

            Text hdrTxt = WP4UI.MakeText(hdr,
                "<size=11><color=#1C5588><b>OFFICIAL CLINICAL ADVISORY  ·  OSPEDALE SAN ROCCO</b></color></size>\n<size=16><b>Digital health apps: our guidance</b></size>",
                14, new Color(0.078f, 0.153f, 0.231f, 1f), TextAnchor.MiddleLeft);
            hdrTxt.rectTransform.anchorMin = Vector2.zero; hdrTxt.rectTransform.anchorMax = Vector2.one;
            hdrTxt.rectTransform.offsetMin = new Vector2(18f, 6f); hdrTxt.rectTransform.offsetMax = new Vector2(-140f, -6f);

            RectTransform pill = WP4UI.MakePanel(hdr, "PublicNotice", new Color(0.110f, 0.333f, 0.533f, 1f), false);
            Place(pill, new Vector2(1f, 0.5f), new Vector2(-68f, 0f), new Vector2(106f, 24f));
            Text pillTxt = WP4UI.MakeText(pill, "<b>PUBLIC NOTICE</b>", 10, Color.white, TextAnchor.MiddleCenter);
            WP4UI.Fill(pillTxt.rectTransform);

            // Paragraph 1
            Text p1 = WP4UI.MakeText(doc,
                "Apps that claim to detect or diagnose disease are medical devices and need suitable scientific evidence and a <b>CE mark</b> before they can make that claim.",
                14, new Color(0.133f, 0.169f, 0.208f, 1f), TextAnchor.UpperLeft);
            p1.rectTransform.anchorMin = new Vector2(0f, 1f); p1.rectTransform.anchorMax = new Vector2(1f, 1f);
            p1.rectTransform.pivot = new Vector2(0.5f, 1f);
            p1.rectTransform.offsetMin = new Vector2(18f, -118f); p1.rectTransform.offsetMax = new Vector2(-18f, -72f);

            // Highlighted Official Statement Callout (Gold left stripe)
            RectTransform callout = WP4UI.MakePanel(doc, "OfficialStatement", new Color(0.992f, 0.965f, 0.906f, 1f), false);
            callout.anchorMin = new Vector2(0f, 1f); callout.anchorMax = new Vector2(1f, 1f);
            callout.pivot = new Vector2(0.5f, 1f);
            callout.offsetMin = new Vector2(18f, -186f); callout.offsetMax = new Vector2(-18f, -126f);

            RectTransform cStripe = WP4UI.MakePanel(callout, "Stripe", new Color(0.761f, 0.600f, 0.278f, 1f), false);
            cStripe.anchorMin = new Vector2(0f, 0f); cStripe.anchorMax = new Vector2(0f, 1f);
            cStripe.pivot = new Vector2(0f, 0.5f); cStripe.sizeDelta = new Vector2(4f, 0f);

            Text cTxt = WP4UI.MakeText(callout,
                "<b>Official Statement:</b> San Rocco Hospital has <b>not approved or endorsed any sleep or wellness app</b>, including <b>VitaPulse</b>.",
                14, new Color(0.231f, 0.173f, 0.071f, 1f), TextAnchor.MiddleLeft);
            cTxt.rectTransform.anchorMin = Vector2.zero; cTxt.rectTransform.anchorMax = Vector2.one;
            cTxt.rectTransform.offsetMin = new Vector2(14f, 6f); cTxt.rectTransform.offsetMax = new Vector2(-12f, -6f);

            // Paragraph 2
            Text p2 = WP4UI.MakeText(doc,
                "A sleep score is not a diagnosis: if you are worried about your health, talk to your GP.",
                13, new Color(0.310f, 0.365f, 0.420f, 1f), TextAnchor.MiddleLeft);
            p2.rectTransform.anchorMin = new Vector2(0f, 0f); p2.rectTransform.anchorMax = new Vector2(1f, 0f);
            p2.rectTransform.pivot = new Vector2(0.5f, 0f);
            p2.rectTransform.offsetMin = new Vector2(18f, 16f); p2.rectTransform.offsetMax = new Vector2(-18f, 52f);

            // Immediate Collect Evidence Button right below the document (zero dead void!)
            Button collect = WP4UI.MakeButton(contentStack, "✓   Collect Evidence: Official Clinical Evidence Guidance",
                                              new Color(0.122f, 0.353f, 0.271f, 1f), Color.white, CollectGuidance, 46f, 15);
            WP4UI.SetLayout(collect.gameObject, 46f);
        }

        private void BuildSignedOutView()
        {
            // Clean centered Evidence Logged · Session Signed Out confirmation card (no giant white void!)
            RectTransform card = AddPortalCard(contentStack, "SignedOutCard", Color.white, new Color(0.816f, 0.855f, 0.894f, 1f), 320f);

            // Green check seal
            RectTransform seal = WP4UI.MakePanel(card, "Seal", new Color(0.122f, 0.353f, 0.271f, 1f), false);
            Place(seal, new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(54f, 54f));
            Text sealTxt = WP4UI.MakeText(seal, "<b>✓</b>", 28, Color.white, TextAnchor.MiddleCenter);
            WP4UI.Fill(sealTxt.rectTransform);

            Text title = WP4UI.MakeText(card,
                "<size=12><color=#1F5A45><b>EVIDENCE LOGGED  ·  SESSION SIGNED OUT</b></color></size>\n<size=20><b>Official Clinical Evidence Guidance Collected</b></size>",
                16, new Color(0.078f, 0.153f, 0.231f, 1f), TextAnchor.MiddleCenter);
            title.rectTransform.anchorMin = new Vector2(0f, 1f); title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.offsetMin = new Vector2(24f, -138f); title.rectTransform.offsetMax = new Vector2(-24f, -86f);

            // Parchment finding summary box (connects visually to DHIO palette)
            RectTransform sumBorder = WP4UI.MakePanel(card, "SummaryBorder", new Color(0.831f, 0.780f, 0.698f, 1f), false);
            sumBorder.anchorMin = new Vector2(0.5f, 1f); sumBorder.anchorMax = new Vector2(0.5f, 1f);
            sumBorder.pivot = new Vector2(0.5f, 1f);
            sumBorder.anchoredPosition = new Vector2(0f, -150f); sumBorder.sizeDelta = new Vector2(560f, 82f);

            RectTransform sumBg = WP4UI.MakePanel(sumBorder, "Bg", new Color(0.961f, 0.941f, 0.902f, 1f), false);
            WP4UI.Fill(sumBg, 1.5f);

            Text sumTxt = WP4UI.MakeText(sumBg,
                "<b>Key Finding:</b> San Rocco Hospital has never approved or endorsed VitaPulse.\n" +
                "<size=12><color=#5B4F42>Your patient portal session has been safely closed to protect privacy.</color></size>",
                14, new Color(0.169f, 0.141f, 0.118f, 1f), TextAnchor.MiddleCenter);
            WP4UI.Fill(sumTxt.rectTransform, 12f);

            // Wine/Burgundy Close Browser Button
            Button closeBtn = WP4UI.MakeButton(card, "Close HealthWire Browser  →", new Color(0.388f, 0.122f, 0.173f, 1f), Color.white,
                                               () => { Close(); onGuidanceFound?.Invoke(); }, 44f, 15);
            Place(closeBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(290f, 44f));
        }

        private static RectTransform AddPortalCard(RectTransform parent, string name, Color bg, Color borderColor, float height)
        {
            RectTransform outer = WP4UI.MakePanel(parent, name, borderColor, false);
            outer.sizeDelta = new Vector2(0f, height);
            WP4UI.SetLayout(outer.gameObject, height);
            RectTransform inner = WP4UI.MakePanel(outer, "Inner", bg, false);
            WP4UI.Fill(inner, 1.5f);
            return inner;
        }

        private void BuildPopup(RectTransform page)
        {
            // Anchored bottom-right so it NEVER covers the Clinical Guidance text!
            RectTransform outer = WP4UI.MakePanel(page, "FreeScannerPopup", new Color(0.851f, 0.325f, 0.310f, 1f), true);
            outer.anchorMin = new Vector2(1f, 0f); outer.anchorMax = new Vector2(1f, 0f);
            outer.pivot = new Vector2(1f, 0f);
            outer.anchoredPosition = new Vector2(-24f, 18f);
            outer.sizeDelta = new Vector2(450f, 128f);

            RectTransform inner = WP4UI.MakePanel(outer, "Inner", new Color(1f, 0.973f, 0.859f, 1f), false);
            WP4UI.Fill(inner, 2f);

            // Red "SPONSORED POP-UP" bar
            RectTransform hdr = WP4UI.MakePanel(inner, "Header", new Color(0.851f, 0.325f, 0.310f, 1f), false);
            WP4UI.TopBand(hdr, 26f);
            Text hdrTxt = WP4UI.MakeText(hdr, "<b>SPONSORED POP-UP  ·  vitalpulse-check.biz</b>", 11, Color.white, TextAnchor.MiddleLeft);
            hdrTxt.rectTransform.anchorMin = Vector2.zero; hdrTxt.rectTransform.anchorMax = Vector2.one;
            hdrTxt.rectTransform.offsetMin = new Vector2(10f, 0f); hdrTxt.rectTransform.offsetMax = new Vector2(-30f, 0f);

            Button topX = WP4UI.MakeButton(hdr, "X", new Color(0.70f, 0.20f, 0.20f, 1f), Color.white, () => ClickPopup(false), 22f, 12);
            Place(topX.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(-15f, 0f), new Vector2(26f, 22f));

            Text t = WP4UI.MakeText(inner,
                "<b>FREE VitaPulse Heart Scanner!</b>\n<size=12><color=#5C4620>Only today. Know your heart risk in 30 seconds.</color></size>",
                14, new Color(0.231f, 0.149f, 0.031f, 1f), TextAnchor.UpperLeft);
            t.rectTransform.anchorMin = new Vector2(0f, 1f); t.rectTransform.anchorMax = new Vector2(1f, 1f);
            t.rectTransform.pivot = new Vector2(0.5f, 1f);
            t.rectTransform.offsetMin = new Vector2(14f, -76f); t.rectTransform.offsetMax = new Vector2(-14f, -34f);

            Button get = WP4UI.MakeButton(inner, "Get it free", new Color(0.878f, 0.322f, 0.302f, 1f), Color.white, () => ClickPopup(true), 34f, 13);
            Place(get.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(118f, 25f), new Vector2(204f, 34f));

            Button x = WP4UI.MakeButton(inner, "✕ Close", new Color(0.890f, 0.851f, 0.776f, 1f), WP4UI.InkPrimary, () => ClickPopup(false), 34f, 13);
            Place(x.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(-118f, 25f), new Vector2(204f, 34f));

            popup = outer.gameObject;
            popup.SetActive(false);
        }

        private void BuildBreach(RectTransform window)
        {
            RectTransform cover = WP4UI.MakePanel(window, "Breach", new Color(0.18f, 0.02f, 0.03f, 0.95f));
            cover.anchorMin = Vector2.zero; cover.anchorMax = Vector2.one;
            cover.offsetMin = Vector2.zero; cover.offsetMax = new Vector2(0f, -44f);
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
