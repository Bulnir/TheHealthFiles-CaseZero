using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using HealthFiles.Day2;

namespace HealthFiles.Day3
{
    /// <summary>
    /// Day 3, Day 3 (Screenplay 3.5 + 3.6): the PC browser for Daniel's two links.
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
    /// (right of the monitor) and pull the RJ-45 network cable (the 3D office's Case01HardwarePanel, ETH0) within 35 s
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
            CaseUI.Fill(go.GetComponent<RectTransform>());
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
            CaseAudio.Play("ui_click", 0.5f);
        }

        public void Close()
        {
            root.SetActive(false);
        }

        // ------------------------------------------------------------------ three real websites in the browser

        public GameObject Root => root;
        public bool FakeReported { get; private set; }

        private GameObject browserBar;
        private RectTransform card0Frame;
        private RectTransform card1Frame;
        private GameObject directoryPage;
        private bool hostedLayout;

        /// <summary>
        /// Opens one of the three sites inside the HealthWire Browser: "real" (portal.sanrocco-hospital.it),
        /// "fake" (sanrocco-portal-login.com) or "directory" (MDHA Official Directory).
        /// </summary>
        public void OpenHosted(string mode)
        {
            SetHostedLayout(true);
            root.SetActive(true);
            if (directoryPage != null) directoryPage.SetActive(mode == "directory");
            if (mode == "directory")
            {
                sawDirectory = true;
                pickPage.SetActive(false);
                insidePage.SetActive(false);
                if (realLanding != null) realLanding.SetActive(false);
                if (fakeLanding != null) fakeLanding.SetActive(false);
                CaseAudio.Play("paper_rustle", 0.5f);
                return;
            }
            bool real = mode == "real";
            if (realLanding != null) realLanding.SetActive(false);
            if (fakeLanding != null) fakeLanding.SetActive(false);
            pickPage.SetActive(false);
            if (real && PortalVerified)
            {
                insidePage.SetActive(true);
                if (!GuidanceFound && sessionLeft <= 0f && !sessionExpired) StartSession();
                return;
            }
            insidePage.SetActive(false);
            // each address is a real-looking website (hero image, menu, login), not a side-by-side card.
            if (real) { realLanding.SetActive(true); RefreshPortalChecks(); }
            else fakeLanding.SetActive(true);
            CaseAudio.Play("ui_click", 0.5f);
        }

        public bool SawDirectory => sawDirectory;

        private GameObject realLanding;
        private GameObject fakeLanding;
        private Text checksText;

        private void RefreshPortalChecks()
        {
            if (checksText == null) return;
            string Box(bool done, string t) => done ? $"<color=#1F5A45>☑  {t}</color>" : $"☐  {t}";
            checksText.text = "<b>DHIO PORTAL CHECK</b>\n" +
                              Box(sawDirectory, "Opened the MDHA Directory") + "\n" +
                              Box(sawDirectory, "Address matches the directory") + "\n" +
                              Box(sawRealPadlock, "Padlock checked (click it in the address bar)");
        }

        private static RawImage AddImage(Transform parent, string resource, Color fallback)
        {
            GameObject g = new GameObject("Img", typeof(RectTransform));
            g.transform.SetParent(parent, false);
            RawImage ri = g.AddComponent<RawImage>();
            ri.raycastTarget = false;
            Texture2D tex = Resources.Load<Texture2D>(resource);
            if (tex != null) ri.texture = tex; else ri.color = fallback;
            return ri;
        }

        private void BuildRealLanding(RectTransform window)
        {
            RectTransform page = CaseUI.MakePanel(window, "RealLanding", Color.white, false);
            page.anchorMin = Vector2.zero; page.anchorMax = Vector2.one; page.offsetMin = Vector2.zero; page.offsetMax = Vector2.zero;
            realLanding = page.gameObject;

            // Navbar
            RectTransform nav = CaseUI.MakePanel(page, "Nav", Color.white, false);
            CaseUI.TopBand(nav, 58f);
            RectTransform navLine = CaseUI.MakePanel(nav, "Line", new Color(0.88f, 0.90f, 0.93f, 1f), false);
            navLine.anchorMin = new Vector2(0f, 0f); navLine.anchorMax = new Vector2(1f, 0f); navLine.sizeDelta = new Vector2(0f, 1f);
            RectTransform crest = CaseUI.MakePanel(nav, "Crest", new Color(0.110f, 0.333f, 0.533f, 1f), false);
            Place(crest, new Vector2(0f, 0.5f), new Vector2(40f, 0f), new Vector2(40f, 40f));
            Text cr = CaseUI.MakeText(crest, "<b>SR</b>", 17, Color.white, TextAnchor.MiddleCenter);
            CaseUI.Fill(cr.rectTransform);
            Text brand = CaseUI.MakeText(nav, "<b>Ospedale San Rocco</b>   <size=12><color=#5B6B7C>Medora</color></size>", 19,
                                        new Color(0.08f, 0.20f, 0.33f, 1f), TextAnchor.MiddleLeft);
            brand.rectTransform.anchorMin = new Vector2(0f, 0f); brand.rectTransform.anchorMax = new Vector2(0.45f, 1f);
            brand.rectTransform.offsetMin = new Vector2(72f, 0f); brand.rectTransform.offsetMax = Vector2.zero;
            Text links = CaseUI.MakeText(nav, "Patients        Visitors        Health resources        News", 14,
                                        new Color(0.25f, 0.32f, 0.40f, 1f), TextAnchor.MiddleRight);
            links.rectTransform.anchorMin = new Vector2(0.45f, 0f); links.rectTransform.anchorMax = new Vector2(1f, 1f);
            links.rectTransform.offsetMin = Vector2.zero; links.rectTransform.offsetMax = new Vector2(-28f, 0f);

            // Hero
            RectTransform hero = CaseUI.MakeEmpty(page, "Hero");
            hero.anchorMin = new Vector2(0f, 1f); hero.anchorMax = new Vector2(1f, 1f); hero.pivot = new Vector2(0.5f, 1f);
            hero.sizeDelta = new Vector2(0f, 300f); hero.anchoredPosition = new Vector2(0f, -58f);
            RawImage heroImg = AddImage(hero, "Sites/SanRocco/hero", new Color(0.62f, 0.76f, 0.86f, 1f));
            CaseUI.Fill(heroImg.rectTransform);
            AspectRatioFitter hf = heroImg.gameObject.AddComponent<AspectRatioFitter>();
            hf.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; hf.aspectRatio = 16f / 9f;
            hero.gameObject.AddComponent<RectMask2D>();
            RectTransform shade = CaseUI.MakePanel(hero, "Shade", new Color(0.04f, 0.14f, 0.25f, 0.55f), false);
            shade.anchorMin = new Vector2(0f, 0f); shade.anchorMax = new Vector2(0.55f, 1f); shade.offsetMin = shade.offsetMax = Vector2.zero;
            Text heroTxt = CaseUI.MakeText(hero, "<size=34><b>Your health, close to home</b></size>\n\n<size=16>Appointments, results and messages from your care team, in one secure place.</size>",
                                          16, Color.white, TextAnchor.MiddleLeft);
            heroTxt.rectTransform.anchorMin = new Vector2(0f, 0.25f); heroTxt.rectTransform.anchorMax = new Vector2(0.52f, 0.95f);
            heroTxt.rectTransform.offsetMin = new Vector2(40f, 0f); heroTxt.rectTransform.offsetMax = Vector2.zero;
            Button login = CaseUI.MakeButton(hero, "Patient login  →", new Color(0.122f, 0.353f, 0.271f, 1f), Color.white, () => PickPortal(true), 46f, 16);
            Place(login.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(140f, 52f), new Vector2(200f, 46f));

            // Service cards
            RectTransform cards = CaseUI.MakeEmpty(page, "Cards");
            cards.anchorMin = new Vector2(0f, 1f); cards.anchorMax = new Vector2(1f, 1f); cards.pivot = new Vector2(0.5f, 1f);
            cards.sizeDelta = new Vector2(-80f, 96f); cards.anchoredPosition = new Vector2(0f, -378f);
            HorizontalLayoutGroup h = CaseUI.AddHorizontal(cards.gameObject, 16);
            h.childForceExpandWidth = true;
            string[] cardTitles = { "Appointments", "Messages", "Health resources", "Notices" };
            string[] cardSubs = { "Book or change a visit", "Your care team", "Official guidance", "Car parks, hours" };
            for (int i = 0; i < cardTitles.Length; i++)
            {
                RectTransform c = CaseUI.MakePanel(cards, "Card", new Color(0.96f, 0.97f, 0.99f, 1f), false);
                Outline o = c.gameObject.AddComponent<Outline>();
                o.effectColor = new Color(0.86f, 0.89f, 0.93f, 1f); o.effectDistance = new Vector2(1f, -1f);
                Text t = CaseUI.MakeText(c, $"<b>{cardTitles[i]}</b>\n<size=12><color=#5B6B7C>{cardSubs[i]}  ·  login required</color></size>",
                                        15, new Color(0.08f, 0.20f, 0.33f, 1f), TextAnchor.MiddleLeft);
                CaseUI.Fill(t.rectTransform, 16f);
            }

            // Footer
            RectTransform foot = CaseUI.MakePanel(page, "Footer", new Color(0.08f, 0.17f, 0.27f, 1f), false);
            CaseUI.BottomBand(foot, 54f, 0f);
            Text ft = CaseUI.MakeText(foot, "Ospedale San Rocco  ·  Via dei Tigli 12, Medora  ·  +39 0571 440 100        <color=#9FE3C5><b>✔ MDHA registered provider</b></color>",
                                     13, new Color(0.82f, 0.88f, 0.94f, 1f), TextAnchor.MiddleCenter);
            CaseUI.Fill(ft.rectTransform, 12f);

            // The DHIO check card (top right of the hero)
            RectTransform check = CaseUI.MakePanel(page, "PortalCheck", new Color(0.98f, 0.96f, 0.90f, 0.97f), false);
            check.anchorMin = check.anchorMax = new Vector2(1f, 1f); check.pivot = new Vector2(1f, 1f);
            check.sizeDelta = new Vector2(360f, 118f); check.anchoredPosition = new Vector2(-24f, -74f);
            Outline co = check.gameObject.AddComponent<Outline>();
            co.effectColor = new Color(0.76f, 0.60f, 0.28f, 1f); co.effectDistance = new Vector2(2f, -2f);
            checksText = CaseUI.MakeText(check, "", 13, new Color(0.25f, 0.18f, 0.12f, 1f), TextAnchor.MiddleLeft);
            checksText.lineSpacing = 1.2f;
            CaseUI.Fill(checksText.rectTransform, 14f);

            realLanding.SetActive(false);
        }

        private void BuildFakeLanding(RectTransform window)
        {
            RectTransform page = CaseUI.MakePanel(window, "FakeLanding", new Color(0.97f, 0.97f, 0.97f, 1f), false);
            page.anchorMin = Vector2.zero; page.anchorMax = Vector2.one; page.offsetMin = Vector2.zero; page.offsetMax = Vector2.zero;
            fakeLanding = page.gameObject;

            RectTransform alert = CaseUI.MakePanel(page, "Alert", new Color(0.80f, 0.10f, 0.10f, 1f), false);
            CaseUI.TopBand(alert, 40f);
            Text at = CaseUI.MakeText(alert, "<b>⚠  YOUR SESION HAS EXPIRED!  Log in NOW to keep acess to your results  ⚠</b>", 15, Color.white, TextAnchor.MiddleCenter);
            CaseUI.Fill(at.rectTransform);

            RectTransform nav = CaseUI.MakePanel(page, "Nav", new Color(0.16f, 0.42f, 0.70f, 1f), false);
            nav.anchorMin = new Vector2(0f, 1f); nav.anchorMax = new Vector2(1f, 1f); nav.pivot = new Vector2(0.5f, 1f);
            nav.sizeDelta = new Vector2(0f, 52f); nav.anchoredPosition = new Vector2(0f, -40f);
            Text brand = CaseUI.MakeText(nav, "<b>SR  San Rocco Hospital Online</b>   <size=12>Secure Patient Login Portal 24/7</size>", 18, Color.white, TextAnchor.MiddleLeft);
            CaseUI.Fill(brand.rectTransform, 24f);

            RectTransform body = CaseUI.MakeEmpty(page, "Body");
            body.anchorMin = Vector2.zero; body.anchorMax = Vector2.one;
            body.offsetMin = new Vector2(40f, 60f); body.offsetMax = new Vector2(-40f, -112f);

            RectTransform imgBox = CaseUI.MakeEmpty(body, "Stock");
            imgBox.anchorMin = new Vector2(0f, 0f); imgBox.anchorMax = new Vector2(0.5f, 1f); imgBox.offsetMin = imgBox.offsetMax = Vector2.zero;
            imgBox.gameObject.AddComponent<RectMask2D>();
            RawImage stock = AddImage(imgBox, "Sites/SanRocco/fake_stock", new Color(0.75f, 0.82f, 0.88f, 1f));
            CaseUI.Fill(stock.rectTransform);
            AspectRatioFitter sf = stock.gameObject.AddComponent<AspectRatioFitter>();
            sf.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; sf.aspectRatio = 4f / 3f;

            RectTransform form = CaseUI.MakePanel(body, "Form", Color.white, false);
            form.anchorMin = new Vector2(0.55f, 0.05f); form.anchorMax = new Vector2(1f, 0.95f); form.offsetMin = form.offsetMax = Vector2.zero;
            Outline fo = form.gameObject.AddComponent<Outline>();
            fo.effectColor = new Color(0.80f, 0.80f, 0.84f, 1f); fo.effectDistance = new Vector2(1f, -1f);
            Text ft = CaseUI.MakeText(form, "<size=22><b>Patient Acess</b></size>\n\n<color=#555>Fiscal code or e-mail</color>\n<color=#999>______________________________</color>\n\n" +
                                           "<color=#555>Password</color>\n<color=#999>______________________________</color>\n\n<size=11><color=#888>By loging in you accept our partner terms.</color></size>",
                                     15, new Color(0.15f, 0.15f, 0.18f, 1f), TextAnchor.UpperLeft);
            ft.rectTransform.anchorMin = Vector2.zero; ft.rectTransform.anchorMax = Vector2.one;
            ft.rectTransform.offsetMin = new Vector2(26f, 70f); ft.rectTransform.offsetMax = new Vector2(-26f, -22f);
            Button login = CaseUI.MakeButton(form, "LOG IN NOW", new Color(0.86f, 0.20f, 0.16f, 1f), Color.white, () => PickPortal(false), 46f, 16);
            RectTransform lr = login.GetComponent<RectTransform>();
            lr.anchorMin = new Vector2(0f, 0f); lr.anchorMax = new Vector2(1f, 0f); lr.pivot = new Vector2(0.5f, 0f);
            lr.offsetMin = new Vector2(26f, 18f); lr.offsetMax = new Vector2(-26f, 62f);

            RectTransform foot = CaseUI.MakePanel(page, "Footer", new Color(0.90f, 0.90f, 0.92f, 1f), false);
            CaseUI.BottomBand(foot, 44f, 0f);
            Text fft = CaseUI.MakeText(foot, "© San Rocco Online Services  ·  Not affiliated with any public authority  ·  Privacy", 12, new Color(0.45f, 0.45f, 0.50f, 1f), TextAnchor.MiddleCenter);
            CaseUI.Fill(fft.rectTransform);

            fakeLanding.SetActive(false);
        }

        /// <summary>Browser padlock clicked on one of the San Rocco sites: same output as "Inspect Padlock".</summary>
        public void NotePadlockChecked(bool real) => ShowPadlock(real);

        /// <summary>"Report fake site" from the browser padlock on the look-alike portal.</summary>
        public void ReportFake()
        {
            if (FakeReported) return;
            FakeReported = true;
            PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Navigation, 3);
            CampaignStateManager.Instance?.AddBonus(3, 1, "fake site reported");
            shift.AddRumor(-2f);
            CaseAudio.Play("evidence_unlock", 0.6f);
            Case01DesktopOS.Instance?.ShowOSToast("+1 BONUS  ·  FAKE SITE REPORTED", FakeAddress + " is on the block list now.", false, null);
        }

        private void SetHostedLayout(bool hosted)
        {
            if (hostedLayout == hosted) return;
            hostedLayout = hosted;
            float top = hosted ? 0f : -44f;
            if (browserBar != null) browserBar.SetActive(!hosted);
            foreach (GameObject p in new[] { pickPage, insidePage, directoryPage })
            {
                if (p == null) continue;
                RectTransform rt = p.GetComponent<RectTransform>();
                rt.offsetMax = new Vector2(0f, top);
            }
        }

        private void BuildDirectoryPage(RectTransform window)
        {
            RectTransform page = CaseUI.MakePanel(window, "DirectoryPage", new Color(0.965f, 0.957f, 0.941f, 1f), false);
            page.anchorMin = Vector2.zero; page.anchorMax = Vector2.one;
            page.offsetMin = Vector2.zero; page.offsetMax = new Vector2(0f, -44f);
            directoryPage = page.gameObject;

            RectTransform head = CaseUI.MakePanel(page, "Head", new Color(0.388f, 0.122f, 0.173f, 1f), false);
            CaseUI.TopBand(head, 70f);
            Text ht = CaseUI.MakeText(head, "<b>MDHA OFFICIAL DIRECTORY</b>\n<size=12><color=#E6D4B8>Medora Digital Health Authority  ·  official health offices and hospital portals</color></size>",
                                     18, Color.white, TextAnchor.MiddleLeft);
            CaseUI.Fill(ht.rectTransform, 18f);

            RectTransform list = CaseUI.MakeEmpty(page, "List");
            list.anchorMin = Vector2.zero; list.anchorMax = Vector2.one;
            list.offsetMin = new Vector2(30f, 60f); list.offsetMax = new Vector2(-30f, -90f);
            CaseUI.AddVertical(list.gameObject, 10, 0);

            AddDirectoryRow(list, "Medora Health Office", "health.medora.gov", null);
            AddDirectoryRow(list, "Ospedale San Rocco (Medora)", RealAddress, () => HealthFiles.PC.PcSiteRegistry.Open("sanrocco_real", "portal"));
            AddDirectoryRow(list, "Policlinico Medora Nord", "portale.policlinico-medora.it", null);
            AddDirectoryRow(list, "Medora Regional Vaccination Service", "vaccini.medora.gov", null);

            Text note = CaseUI.MakeText(page, "<b>Rule 9:</b> reach an official portal through this directory, not through a link someone sent you.",
                                       13, new Color(0.290f, 0.231f, 0.133f, 1f), TextAnchor.MiddleLeft);
            RectTransform nr = note.rectTransform;
            nr.anchorMin = new Vector2(0f, 0f); nr.anchorMax = new Vector2(1f, 0f); nr.pivot = new Vector2(0.5f, 0f);
            nr.offsetMin = new Vector2(30f, 14f); nr.offsetMax = new Vector2(-30f, 50f);
            directoryPage.SetActive(false);
        }

        private void AddDirectoryRow(RectTransform list, string name, string address, Action open)
        {
            RectTransform row = CaseUI.MakePanel(list, "Row_" + name, Color.white, false);
            CaseUI.SetLayout(row.gameObject, 60f);
            Text t = CaseUI.MakeText(row, $"<b>{name}</b>\n<size=13><color=#1C5588>{address}</color></size>", 15, CaseUI.InkPrimary, TextAnchor.MiddleLeft);
            t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one;
            t.rectTransform.offsetMin = new Vector2(16f, 4f); t.rectTransform.offsetMax = new Vector2(-160f, -4f);
            if (open == null) return;
            Button b = CaseUI.MakeButton(row, "Open portal  ›", new Color(0.110f, 0.333f, 0.533f, 1f), Color.white, () => open(), 36f, 13);
            Place(b.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(-80f, 0f), new Vector2(140f, 36f));
        }

        // ------------------------------------------------------------------ page 1: which portal is real?

        private void ShowPadlock(bool real)
        {
            CaseUI.Clear(pickOutputStack);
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
                AddAuditField("ISSUED TO", "Clickora Media Ltd (Malta), not a hospital");
                AddAuditField("ISSUER", "FreeCert Auto (unverified)");
                AddAuditField("DOMAIN AGE", "Registered 4 days ago");
                AddAuditNote("<b>Rule 4:</b> look-alike addresses often add extra words like \"portal-login\".");
                HealthFiles.PC.ClickoraClues.Collect(HealthFiles.PC.ClickoraClues.D3FakeCert);
            }
            CaseAudio.Play("ui_click", 0.6f);
            RefreshPortalChecks();
        }

        private void ShowDirectory()
        {
            sawDirectory = true;
            CaseUI.Clear(pickOutputStack);
            AddAuditBanner("MDHA OFFICIAL DIRECTORY",
                           new Color(0.965f, 0.925f, 0.933f, 1f), new Color(0.388f, 0.122f, 0.173f, 1f));
            AddAuditField("REGISTRY", "directory.mdha.medora.gov.it");
            AddAuditField("PROVIDER", "Ospedale San Rocco (Medora)");
            AddAuditField("OFFICIAL PORTAL", RealAddress, true);
            AddAuditNote("<b>Rule 9:</b> Always reach an official portal via the directory, not a link someone sent you.");
            CaseAudio.Play("paper_rustle", 0.5f);
        }

        private void ShowDefaultAuditOutput()
        {
            CaseUI.Clear(pickOutputStack);
            AddAuditBanner("AWAITING VERIFICATION",
                           new Color(0.937f, 0.922f, 0.890f, 1f), new Color(0.35f, 0.30f, 0.24f, 1f));
            AddAuditField("STEP 1", "Click Inspect Padlock on either portal to check its TLS certificate.");
            AddAuditField("STEP 2", "Open the MDHA Official Directory below to confirm the official address.");
        }

        private void AddAuditBanner(string label, Color bg, Color fg)
        {
            RectTransform bar = CaseUI.MakePanel(pickOutputStack, "Banner", bg, false);
            CaseUI.SetLayout(bar.gameObject, 34f);
            RectTransform leftBar = CaseUI.MakePanel(bar, "Stripe", fg, false);
            leftBar.anchorMin = new Vector2(0f, 0f); leftBar.anchorMax = new Vector2(0f, 1f);
            leftBar.pivot = new Vector2(0f, 0.5f); leftBar.sizeDelta = new Vector2(3.5f, 0f);

            Text t = CaseUI.MakeText(bar, "<b>" + label + "</b>", 12, fg, TextAnchor.MiddleLeft);
            t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one;
            t.rectTransform.offsetMin = new Vector2(12f, 0f); t.rectTransform.offsetMax = new Vector2(-8f, 0f);
        }

        private void AddAuditField(string key, string value, bool highlight = false)
        {
            RectTransform row = CaseUI.MakePanel(pickOutputStack, "Field_" + key, new Color(0.969f, 0.961f, 0.941f, 1f), false);
            float h = value.Length > 34 ? 66f : 48f;
            LayoutElement rowLe = CaseUI.SetLayout(row.gameObject, h);
            rowLe.flexibleHeight = 0f;

            RectTransform div = CaseUI.MakePanel(row, "Div", new Color(0.875f, 0.843f, 0.788f, 1f), false);
            div.anchorMin = new Vector2(0f, 0f); div.anchorMax = new Vector2(1f, 0f);
            div.pivot = new Vector2(0.5f, 0f); div.sizeDelta = new Vector2(0f, 1f);

            string valColor = highlight ? "#14273B" : "#2B241E";
            string valBody = highlight ? $"<b>{value}</b>" : value;
            Text t = CaseUI.MakeText(row,
                $"<size=10><color=#631F2C><b>{key}</b></color></size>\n<size=13><color={valColor}>{valBody}</color></size>",
                13, CaseUI.InkPrimary, TextAnchor.MiddleLeft);
            t.lineSpacing = 1.15f;
            t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one;
            t.rectTransform.offsetMin = new Vector2(10f, 8f); t.rectTransform.offsetMax = new Vector2(-10f, -6f);
        }

        private void AddAuditNote(string note)
        {
            RectTransform box = CaseUI.MakePanel(pickOutputStack, "Note", new Color(0.969f, 0.945f, 0.882f, 1f), false);
            CaseUI.SetLayout(box.gameObject, 54f);
            RectTransform accent = CaseUI.MakePanel(box, "Accent", new Color(0.761f, 0.600f, 0.278f, 1f), false);
            accent.anchorMin = new Vector2(0f, 0f); accent.anchorMax = new Vector2(0f, 1f);
            accent.pivot = new Vector2(0f, 0.5f); accent.sizeDelta = new Vector2(3f, 0f);

            Text t = CaseUI.MakeText(box, note, 12, new Color(0.290f, 0.231f, 0.133f, 1f), TextAnchor.MiddleLeft);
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
                CaseUI.Clear(pickOutputStack);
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
            CaseAudio.Play("objection_sting", 0.6f);
            toast(sawDirectory && sawRealPadlock
                ? "Evidence: Official Portal Verified. Directory, exact address, valid padlock: the three checks."
                : "Evidence: Official Portal Verified. (Next time: check the directory AND the padlock first.)");
            onPortalVerified?.Invoke();

            pickPage.SetActive(false);
            if (realLanding != null) realLanding.SetActive(false);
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
            sessionText.color = sessionLeft < 20f ? new Color(1f, 0.55f, 0.5f) : CaseUI.PaperWhite;

            if (!popupDone && !popup.activeSelf && insideTime > PopupAfterSeconds)
            {
                Case01ThreatController threats = Case01ThreatController.Instance;
                if (hostedLayout && threats != null)
                {
                    // the same pop-up style as Day 1 (drag bar, hover link preview).
                    popupDone = true;
                    threats.SpawnDayPopup("SPONSORED  ·  HEALTH SCANNER", "FREE VitalPulse heart scanner!\nCheck your heart in 30 seconds",
                        "GET IT FREE", "http://vitalpulse-check.biz/scanner.exe", () => ClickPopup(true), () => ClickPopup(false));
                }
                else
                {
                    popup.SetActive(true);
                    popup.transform.SetAsLastSibling();
                    CaseAudio.Play("evidence_unlock", 0.4f);
                }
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
            CaseUI.Clear(contentStack);

            RectTransform card = AddPortalCard(contentStack, "SessionExpired", new Color(0.984f, 0.965f, 0.945f, 1f), new Color(0.835f, 0.729f, 0.651f, 1f), 160f);
            Text t = CaseUI.MakeText(card,
                "<size=18><b>Your portal session has expired</b></size>\n\n" +
                "For patient privacy, inactive sessions are automatically signed out after 3 minutes.",
                14, CaseUI.InkPrimary, TextAnchor.UpperLeft);
            t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one;
            t.rectTransform.offsetMin = new Vector2(20f, 64f); t.rectTransform.offsetMax = new Vector2(-20f, -18f);

            Button relogin = CaseUI.MakeButton(card, "Log in again  (−15 in-game minutes)", CaseUI.AccentOchre, Color.white, () =>
            {
                shift.JumpClockTo(Mathf.RoundToInt(shift.ClockMinutes) + 15);
                toast("Logged in again. That cost you 15 minutes of the shift.");
                StartSession();
            }, 40f, 14);
            RectTransform rt = relogin.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f); rt.anchoredPosition = new Vector2(20f, 16f); rt.sizeDelta = new Vector2(320f, 40f);
            CaseAudio.Play("wrong_buzz", 0.5f);
        }

        private void ShowMenu(string id)
        {
            if (sessionExpired) return;
            if (GuidanceFound) return;
            CaseUI.Clear(contentStack);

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
            CaseAudio.Play("ui_click", 0.4f);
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
            CaseAudio.Play("objection_sting", 0.6f);
            sessionText.text = "SIGNED OUT";
            addressBar.text = "<b>TLS</b>  ·  https://" + RealAddress + "/signed-out";
            toast("Evidence: Official Clinical Evidence Guidance. San Rocco never approved VitaPulse.");

            SetActiveNav("");
            CaseUI.Clear(contentStack);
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
            CaseAudio.Play("wrong_buzz", 0.9f);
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
            RectTransform dim = CaseUI.MakePanel(transform, "DanielBrowser", new Color(0f, 0f, 0f, 0.55f));
            CaseUI.Fill(dim);
            root = dim.gameObject;

            RectTransform window = CaseUI.MakePanel(dim, "Window", new Color(0.957f, 0.961f, 0.969f, 1f));
            CaseUI.Center(window, new Vector2(1060f, 620f));

            // Sub-header bar aligned with HealthWire / HealthGram (navy + gold accent rule)
            RectTransform bar = CaseUI.MakePanel(window, "BrowserBar", new Color(0.137f, 0.196f, 0.271f, 1f), false);
            CaseUI.TopBand(bar, 44f);
            RectTransform barGold = CaseUI.MakePanel(bar, "GoldRule", new Color(0.761f, 0.600f, 0.278f, 1f), false);
            barGold.anchorMin = new Vector2(0f, 0f); barGold.anchorMax = new Vector2(1f, 0f);
            barGold.pivot = new Vector2(0.5f, 0f); barGold.sizeDelta = new Vector2(0f, 2f);

            addressBar = CaseUI.MakeText(bar, "<b>San Rocco Hospital Portal Check</b>   <color=#E6D4B8>·  Same logo, two addresses — verify before logging in</color>",
                                        14, CaseUI.PaperWhite, TextAnchor.MiddleLeft);
            addressBar.rectTransform.anchorMin = Vector2.zero; addressBar.rectTransform.anchorMax = Vector2.one;
            addressBar.rectTransform.offsetMin = new Vector2(16f, 2f); addressBar.rectTransform.offsetMax = new Vector2(-110f, 0f);

            Button close = CaseUI.MakeButton(bar, "✕ Close", new Color(0.388f, 0.122f, 0.173f, 1f), Color.white, Close, 30f, 13);
            Place(close.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(-54f, 1f), new Vector2(86f, 30f));
            browserBar = bar.gameObject;

            BuildPickPage(window);
            BuildInsidePage(window);
            BuildDirectoryPage(window);
            BuildRealLanding(window);
            BuildFakeLanding(window);
            BuildBreach(window);
            root.SetActive(false);
        }

        private void BuildPickPage(RectTransform window)
        {
            RectTransform page = CaseUI.MakeEmpty(window, "PickPage");
            page.anchorMin = Vector2.zero; page.anchorMax = Vector2.one;
            page.offsetMin = Vector2.zero; page.offsetMax = new Vector2(0f, -44f);
            pickPage = page.gameObject;

            // ---- LEFT COLUMN (68%): Two realistic mini-browser portal cards + Rule #4 & #9 bar ----
            RectTransform left = CaseUI.MakePanel(page, "LeftArea", new Color(0.957f, 0.961f, 0.969f, 1f), false);
            left.anchorMin = new Vector2(0f, 0f); left.anchorMax = new Vector2(0.68f, 1f);
            left.offsetMin = Vector2.zero; left.offsetMax = Vector2.zero;

            RectTransform cardsArea = CaseUI.MakeEmpty(left, "CardsArea");
            cardsArea.anchorMin = Vector2.zero; cardsArea.anchorMax = Vector2.one;
            cardsArea.offsetMin = new Vector2(22f, 88f); cardsArea.offsetMax = new Vector2(-22f, -22f);

            AddressCard(cardsArea, 0, RealAddress, "Patient Portal", true);
            AddressCard(cardsArea, 1, FakeAddress, "Secure Login", false);

            // Bottom Rule #4 & #9 Tip Bar (warm cream + gold left stripe)
            RectTransform tipBg = CaseUI.MakePanel(left, "RuleTip", new Color(0.969f, 0.945f, 0.882f, 1f), false);
            tipBg.anchorMin = new Vector2(0f, 0f); tipBg.anchorMax = new Vector2(1f, 0f);
            tipBg.pivot = new Vector2(0.5f, 0f);
            tipBg.offsetMin = new Vector2(22f, 18f); tipBg.offsetMax = new Vector2(-22f, 72f);

            RectTransform tipAccent = CaseUI.MakePanel(tipBg, "Accent", new Color(0.761f, 0.600f, 0.278f, 1f), false);
            tipAccent.anchorMin = new Vector2(0f, 0f); tipAccent.anchorMax = new Vector2(0f, 1f);
            tipAccent.pivot = new Vector2(0f, 0.5f); tipAccent.sizeDelta = new Vector2(4f, 0f);

            Text tipText = CaseUI.MakeText(tipBg,
                "<b>Rules 4 and 9:</b> Never judge by the logo alone: inspect the padlock certificate or verify the address in the MDHA Official Directory.",
                13, new Color(0.290f, 0.231f, 0.133f, 1f), TextAnchor.MiddleLeft);
            tipText.rectTransform.anchorMin = Vector2.zero; tipText.rectTransform.anchorMax = Vector2.one;
            tipText.rectTransform.offsetMin = new Vector2(14f, 4f); tipText.rectTransform.offsetMax = new Vector2(-12f, -4f);

            // ---- RIGHT COLUMN (32%): DHIO Portal Audit Dossier (aligned with Day 1 & Day 2) ----
            RectTransform dossier = CaseUI.MakePanel(page, "DossierPanel", new Color(0.961f, 0.941f, 0.902f, 1f), false);
            dossier.anchorMin = new Vector2(0.68f, 0f); dossier.anchorMax = new Vector2(1f, 1f);
            dossier.offsetMin = Vector2.zero; dossier.offsetMax = Vector2.zero;

            RectTransform leftBorder = CaseUI.MakePanel(dossier, "Border", new Color(0.788f, 0.725f, 0.624f, 1f), false);
            leftBorder.anchorMin = new Vector2(0f, 0f); leftBorder.anchorMax = new Vector2(0f, 1f);
            leftBorder.pivot = new Vector2(0f, 0.5f); leftBorder.sizeDelta = new Vector2(1.5f, 0f);

            // Wine / Burgundy Dossier Header
            RectTransform dHead = CaseUI.MakePanel(dossier, "Header", new Color(0.388f, 0.122f, 0.173f, 1f), false);
            CaseUI.TopBand(dHead, 64f);
            RectTransform dGold = CaseUI.MakePanel(dHead, "GoldRule", new Color(0.761f, 0.600f, 0.278f, 1f), false);
            dGold.anchorMin = new Vector2(0f, 0f); dGold.anchorMax = new Vector2(1f, 0f);
            dGold.pivot = new Vector2(0.5f, 0f); dGold.sizeDelta = new Vector2(0f, 2f);

            Text dTitle = CaseUI.MakeText(dHead, "<b>DHIO PORTAL AUDIT</b>\n<size=12><color=#E6D4B8>Case 03  ·  Daniel Conti</color></size>",
                                         15, new Color(0.976f, 0.957f, 0.918f, 1f), TextAnchor.MiddleLeft);
            dTitle.rectTransform.anchorMin = Vector2.zero; dTitle.rectTransform.anchorMax = Vector2.one;
            dTitle.rectTransform.offsetMin = new Vector2(16f, 4f); dTitle.rectTransform.offsetMax = new Vector2(-14f, -4f);

            // Inspector Output Box
            RectTransform infoBorder = CaseUI.MakePanel(dossier, "InfoBorder", new Color(0.831f, 0.780f, 0.698f, 1f), false);
            infoBorder.anchorMin = Vector2.zero; infoBorder.anchorMax = Vector2.one;
            infoBorder.offsetMin = new Vector2(16f, 130f); infoBorder.offsetMax = new Vector2(-16f, -80f);

            RectTransform infoBox = CaseUI.MakePanel(infoBorder, "Info", new Color(0.984f, 0.976f, 0.957f, 1f), false);
            CaseUI.Fill(infoBox, 1.5f);

            Text outLabel = CaseUI.MakeText(infoBox, "<b>CERTIFICATE & DIRECTORY OUTPUT</b>", 11,
                                           new Color(0.388f, 0.122f, 0.173f, 1f), TextAnchor.UpperLeft);
            outLabel.rectTransform.anchorMin = new Vector2(0f, 1f); outLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
            outLabel.rectTransform.pivot = new Vector2(0.5f, 1f);
            outLabel.rectTransform.offsetMin = new Vector2(14f, -30f); outLabel.rectTransform.offsetMax = new Vector2(-14f, -12f);

            pickOutputStack = CaseUI.MakeEmpty(infoBox, "AuditOutputStack");
            pickOutputStack.anchorMin = Vector2.zero; pickOutputStack.anchorMax = Vector2.one;
            pickOutputStack.offsetMin = new Vector2(12f, 12f); pickOutputStack.offsetMax = new Vector2(-12f, -34f);
            VerticalLayoutGroup outV = CaseUI.AddVertical(pickOutputStack.gameObject, 6, 0);
            outV.childAlignment = TextAnchor.UpperLeft;
            outV.childControlWidth = true; outV.childForceExpandWidth = true;
            outV.childControlHeight = true; outV.childForceExpandHeight = false;
            ShowDefaultAuditOutput();

            // Dossier Action Buttons
            Button dir = CaseUI.MakeButton(dossier, "Open MDHA Official Directory", new Color(0.388f, 0.122f, 0.173f, 1f), Color.white, ShowDirectory, 44f, 14);
            RectTransform dirRt = dir.GetComponent<RectTransform>();
            dirRt.anchorMin = new Vector2(0f, 0f); dirRt.anchorMax = new Vector2(1f, 0f);
            dirRt.pivot = new Vector2(0.5f, 0f);
            dirRt.offsetMin = new Vector2(16f, 68f); dirRt.offsetMax = new Vector2(-16f, 114f);

            Button hint = CaseUI.MakeButton(dossier, "Call Daniel back (hint)", new Color(0.878f, 0.839f, 0.769f, 1f), CaseUI.InkPrimary,
                () => GiveHint("portal_verified", "I looked at both URLs just by their appearance. There isn't enough proof that either is officially recognized."), 38f, 13);
            RectTransform hintRt = hint.GetComponent<RectTransform>();
            hintRt.anchorMin = new Vector2(0f, 0f); hintRt.anchorMax = new Vector2(1f, 0f);
            hintRt.pivot = new Vector2(0.5f, 0f);
            hintRt.offsetMin = new Vector2(16f, 18f); hintRt.offsetMax = new Vector2(-16f, 58f);
        }

        private void AddressCard(RectTransform parent, int index, string address, string subtitle, bool real)
        {
            // Outer 1px border frame — two strictly symmetrical cards (zero spoiler)
            RectTransform frame = CaseUI.MakePanel(parent, "Address" + index, new Color(0.831f, 0.855f, 0.890f, 1f), false);
            frame.anchorMin = new Vector2(index == 0 ? 0f : 0.515f, 0f);
            frame.anchorMax = new Vector2(index == 0 ? 0.485f : 1f, 1f);
            frame.offsetMin = Vector2.zero; frame.offsetMax = Vector2.zero;
            if (index == 0) card0Frame = frame; else card1Frame = frame;

            RectTransform card = CaseUI.MakePanel(frame, "Card", Color.white, false);
            CaseUI.Fill(card, 1.5f);

            // 1. Mini Browser Address Bar
            RectTransform urlBar = CaseUI.MakePanel(card, "UrlBar", new Color(0.914f, 0.929f, 0.949f, 1f), false);
            CaseUI.TopBand(urlBar, 40f);
            RectTransform urlDiv = CaseUI.MakePanel(urlBar, "Div", new Color(0.831f, 0.855f, 0.890f, 1f), false);
            urlDiv.anchorMin = new Vector2(0f, 0f); urlDiv.anchorMax = new Vector2(1f, 0f);
            urlDiv.pivot = new Vector2(0.5f, 0f); urlDiv.sizeDelta = new Vector2(0f, 1f);

            Button tlsPill = CaseUI.MakeButton(urlBar, "TLS", Color.white, new Color(0.137f, 0.196f, 0.271f, 1f), () => ShowPadlock(real), 24f, 11);
            RectTransform tlsRt = tlsPill.GetComponent<RectTransform>();
            Place(tlsRt, new Vector2(0f, 0.5f), new Vector2(30f, 0f), new Vector2(42f, 24f));

            Text urlTxt = CaseUI.MakeText(urlBar, "<b>" + address + "</b>", 13, new Color(0.137f, 0.196f, 0.271f, 1f), TextAnchor.MiddleLeft);
            urlTxt.rectTransform.anchorMin = Vector2.zero; urlTxt.rectTransform.anchorMax = Vector2.one;
            urlTxt.rectTransform.offsetMin = new Vector2(58f, 0f); urlTxt.rectTransform.offsetMax = new Vector2(-10f, 0f);

            // 2. Hospital Portal Preview Body
            RectTransform body = CaseUI.MakePanel(card, "Body", new Color(0.973f, 0.980f, 0.992f, 1f), false);
            body.anchorMin = Vector2.zero; body.anchorMax = Vector2.one;
            body.offsetMin = new Vector2(0f, 64f); body.offsetMax = new Vector2(0f, -40f);

            RectTransform inner = CaseUI.MakeEmpty(body, "Inner");
            inner.anchorMin = Vector2.zero; inner.anchorMax = Vector2.one;
            inner.offsetMin = new Vector2(22f, 18f); inner.offsetMax = new Vector2(-22f, -22f);
            VerticalLayoutGroup v = CaseUI.AddVertical(inner.gameObject, 10, 0);
            v.childAlignment = TextAnchor.MiddleCenter;
            v.childControlWidth = false; v.childForceExpandWidth = false;
            v.childControlHeight = false; v.childForceExpandHeight = false;

            // Hospital SR Crest
            RectTransform logo = CaseUI.MakePanel(inner, "Logo", new Color(0.110f, 0.333f, 0.533f, 1f), false);
            logo.sizeDelta = new Vector2(58f, 58f);
            CaseUI.SetLayout(logo.gameObject, 58f, 58f);
            Text logoText = CaseUI.MakeText(logo, "<b>SR</b>", 24, Color.white, TextAnchor.MiddleCenter);
            CaseUI.Fill(logoText.rectTransform);

            // Hospital Name & Subtitle
            Text titleTxt = CaseUI.MakeText(inner, "<b>San Rocco Hospital</b>\n<size=13><color=#5B6B7C>" + subtitle + "</color></size>",
                                           17, new Color(0.102f, 0.169f, 0.235f, 1f), TextAnchor.MiddleCenter);
            titleTxt.rectTransform.sizeDelta = new Vector2(310f, 44f);
            CaseUI.SetLayout(titleTxt.gameObject, 44f, 310f);

            // Realistic Mock Login Fields (non-interactive visual preview)
            AddMockField(inner, "Fiscal Code / Email");
            AddMockField(inner, "••••••••••••");

            // 3. Bottom Action Footer (Inspect Padlock + Log in)
            RectTransform footer = CaseUI.MakePanel(card, "Footer", new Color(0.980f, 0.984f, 0.992f, 1f), false);
            footer.anchorMin = new Vector2(0f, 0f); footer.anchorMax = new Vector2(1f, 0f);
            footer.pivot = new Vector2(0.5f, 0f); footer.sizeDelta = new Vector2(0f, 64f);

            RectTransform footDiv = CaseUI.MakePanel(footer, "Div", new Color(0.890f, 0.910f, 0.937f, 1f), false);
            footDiv.anchorMin = new Vector2(0f, 1f); footDiv.anchorMax = new Vector2(1f, 1f);
            footDiv.pivot = new Vector2(0.5f, 1f); footDiv.sizeDelta = new Vector2(0f, 1f);

            Button pad = CaseUI.MakeButton(footer, "Inspect Padlock", new Color(0.902f, 0.875f, 0.824f, 1f), new Color(0.165f, 0.141f, 0.118f, 1f), () => ShowPadlock(real), 40f, 13);
            RectTransform padRt = pad.GetComponent<RectTransform>();
            padRt.anchorMin = new Vector2(0.04f, 0.5f); padRt.anchorMax = new Vector2(0.485f, 0.5f);
            padRt.pivot = new Vector2(0.5f, 0.5f); padRt.offsetMin = new Vector2(0f, -20f); padRt.offsetMax = new Vector2(0f, 20f);

            Button open = CaseUI.MakeButton(footer, "Log in  →", new Color(0.122f, 0.353f, 0.271f, 1f), Color.white, () => PickPortal(real), 40f, 14);
            RectTransform openRt = open.GetComponent<RectTransform>();
            openRt.anchorMin = new Vector2(0.515f, 0.5f); openRt.anchorMax = new Vector2(0.96f, 0.5f);
            openRt.pivot = new Vector2(0.5f, 0.5f); openRt.offsetMin = new Vector2(0f, -20f); openRt.offsetMax = new Vector2(0f, 20f);
        }

        private static void AddMockField(RectTransform parent, string placeholder)
        {
            RectTransform fieldBorder = CaseUI.MakePanel(parent, "MockField", new Color(0.863f, 0.890f, 0.925f, 1f), false);
            fieldBorder.sizeDelta = new Vector2(280f, 34f);
            CaseUI.SetLayout(fieldBorder.gameObject, 34f, 280f);

            RectTransform fieldBg = CaseUI.MakePanel(fieldBorder, "Bg", new Color(0.941f, 0.953f, 0.969f, 1f), false);
            CaseUI.Fill(fieldBg, 1f);

            Text txt = CaseUI.MakeText(fieldBg, placeholder, 12, new Color(0.490f, 0.549f, 0.612f, 1f), TextAnchor.MiddleLeft);
            txt.rectTransform.anchorMin = Vector2.zero; txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = new Vector2(10f, 0f); txt.rectTransform.offsetMax = new Vector2(-10f, 0f);
        }

        private void BuildInsidePage(RectTransform window)
        {
            RectTransform page = CaseUI.MakeEmpty(window, "InsidePage");
            page.anchorMin = Vector2.zero; page.anchorMax = Vector2.one;
            page.offsetMin = Vector2.zero; page.offsetMax = new Vector2(0f, -44f);
            insidePage = page.gameObject;

            // 1. Hospital Portal Header Banner (Option B: Full-Width Realistic Regional Hospital Portal)
            RectTransform banner = CaseUI.MakePanel(page, "Banner", new Color(0.110f, 0.333f, 0.533f, 1f), false);
            CaseUI.TopBand(banner, 62f);

            RectTransform crest = CaseUI.MakePanel(banner, "Crest", new Color(1f, 1f, 1f, 0.16f), false);
            Place(crest, new Vector2(0f, 0.5f), new Vector2(36f, 0f), new Vector2(38f, 38f));
            Text crestTxt = CaseUI.MakeText(crest, "<b>SR</b>", 16, Color.white, TextAnchor.MiddleCenter);
            CaseUI.Fill(crestTxt.rectTransform);

            Text name = CaseUI.MakeText(banner,
                "<b>OSPEDALE SAN ROCCO</b>\n<size=12><color=#CFE2F5>Official Regional Patient Portal  ·  Medora</color></size>",
                16, Color.white, TextAnchor.MiddleLeft);
            name.rectTransform.anchorMin = Vector2.zero; name.rectTransform.anchorMax = Vector2.one;
            name.rectTransform.offsetMin = new Vector2(66f, 4f); name.rectTransform.offsetMax = new Vector2(-340f, -4f);

            RectTransform sessionPill = CaseUI.MakePanel(banner, "SessionPill", new Color(0.078f, 0.239f, 0.380f, 1f), false);
            Place(sessionPill, new Vector2(1f, 0.5f), new Vector2(-132f, 0f), new Vector2(228f, 32f));
            sessionText = CaseUI.MakeText(sessionPill, "SESSION EXPIRES IN <b>3:00</b>", 13, CaseUI.PaperWhite, TextAnchor.MiddleCenter);
            CaseUI.Fill(sessionText.rectTransform, 6f);

            // 2. Left Deep Clinical-Blue Navigation Sidebar
            RectTransform sidebar = CaseUI.MakePanel(page, "Sidebar", new Color(0.082f, 0.235f, 0.380f, 1f), false);
            sidebar.anchorMin = new Vector2(0f, 0f); sidebar.anchorMax = new Vector2(0f, 1f);
            sidebar.pivot = new Vector2(0f, 0.5f);
            sidebar.offsetMin = new Vector2(0f, 0f); sidebar.offsetMax = new Vector2(224f, -62f);

            Text menuHdr = CaseUI.MakeText(sidebar, "<b>PATIENT MENU</b>", 11, new Color(0.56f, 0.70f, 0.83f, 1f), TextAnchor.MiddleLeft);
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
                Button b = CaseUI.MakeButton(sidebar, labels[i], new Color(1f, 1f, 1f, 0.06f), new Color(0.84f, 0.90f, 0.96f, 1f), () => ShowMenu(id), 42f, 14);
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
            Text sideFoot = CaseUI.MakeText(sidebar,
                "<size=11><color=#8FB3D4><b>Patient:</b> D. Conti\n<b>Host:</b> portal.sanrocco-hospital.it</color></size>",
                11, new Color(0.75f, 0.85f, 0.94f, 1f), TextAnchor.LowerLeft);
            sideFoot.rectTransform.anchorMin = new Vector2(0f, 0f); sideFoot.rectTransform.anchorMax = new Vector2(1f, 0f);
            sideFoot.rectTransform.pivot = new Vector2(0.5f, 0f);
            sideFoot.rectTransform.offsetMin = new Vector2(16f, 16f); sideFoot.rectTransform.offsetMax = new Vector2(-14f, 64f);

            // 3. Main Content Area (Zero dead void — top-aligned structured cards)
            RectTransform mainBg = CaseUI.MakePanel(page, "MainContentBg", new Color(0.957f, 0.965f, 0.976f, 1f), false);
            mainBg.anchorMin = Vector2.zero; mainBg.anchorMax = Vector2.one;
            mainBg.offsetMin = new Vector2(224f, 0f); mainBg.offsetMax = new Vector2(0f, -62f);

            contentStack = CaseUI.MakeEmpty(mainBg, "ContentStack");
            contentStack.anchorMin = Vector2.zero; contentStack.anchorMax = Vector2.one;
            contentStack.offsetMin = new Vector2(28f, 20f); contentStack.offsetMax = new Vector2(-28f, -22f);
            VerticalLayoutGroup stackV = CaseUI.AddVertical(contentStack.gameObject, 12, 0);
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
            Text wt = CaseUI.MakeText(welcome,
                "<b>Welcome back, Daniel Conti</b>\n<size=13><color=#4C6278>Ospedale San Rocco · Verified Patient Portal · Session expires after 3 minutes of inactivity</color></size>",
                16, new Color(0.078f, 0.212f, 0.337f, 1f), TextAnchor.MiddleLeft);
            wt.rectTransform.anchorMin = Vector2.zero; wt.rectTransform.anchorMax = Vector2.one;
            wt.rectTransform.offsetMin = new Vector2(18f, 8f); wt.rectTransform.offsetMax = new Vector2(-140f, -8f);

            RectTransform badge = CaseUI.MakePanel(welcome, "TlsBadge", new Color(0.122f, 0.353f, 0.271f, 1f), false);
            Place(badge, new Vector2(1f, 0.5f), new Vector2(-66f, 0f), new Vector2(104f, 26f));
            Text bt = CaseUI.MakeText(badge, "<b>TLS VERIFIED</b>", 11, Color.white, TextAnchor.MiddleCenter);
            CaseUI.Fill(bt.rectTransform);

            // 3 Quick-Status Summary Cards Row (strictly 112px tall — never stretches!)
            RectTransform row = CaseUI.MakeEmpty(contentStack, "SummaryRow");
            row.sizeDelta = new Vector2(0f, 112f);
            LayoutElement rowLe = CaseUI.SetLayout(row.gameObject, 112f);
            rowLe.flexibleHeight = 0f;
            HorizontalLayoutGroup h = CaseUI.AddHorizontal(row.gameObject, 12, 0);
            h.childControlWidth = true; h.childForceExpandWidth = true;
            h.childControlHeight = true; h.childForceExpandHeight = false;

            AddQuickTile(row, "APPOINTMENTS", "No upcoming visits", "Book with GP or specialist", () => ShowMenu("appointments"));
            AddQuickTile(row, "CARE TEAM MESSAGES", "0 unread messages", "Inbox is up to date", () => ShowMenu("messages"));
            AddQuickTile(row, "HOSPITAL NOTICES", "2 active bulletins", "Car park B & security note", () => ShowMenu("notices"));

            // Helpful guidance bar
            RectTransform tip = AddPortalCard(contentStack, "HomeTip", new Color(0.980f, 0.969f, 0.941f, 1f), new Color(0.886f, 0.847f, 0.765f, 1f), 56f);
            RectTransform stripe = CaseUI.MakePanel(tip, "Stripe", new Color(0.761f, 0.600f, 0.278f, 1f), false);
            stripe.anchorMin = new Vector2(0f, 0f); stripe.anchorMax = new Vector2(0f, 1f);
            stripe.pivot = new Vector2(0f, 0.5f); stripe.sizeDelta = new Vector2(4f, 0f);
            Text tipTxt = CaseUI.MakeText(tip,
                "<b>Looking for official hospital statements on sleep or wellness apps?</b> Open <b>Health Resources</b> from the menu on the left.",
                13, new Color(0.290f, 0.231f, 0.133f, 1f), TextAnchor.MiddleLeft);
            tipTxt.rectTransform.anchorMin = Vector2.zero; tipTxt.rectTransform.anchorMax = Vector2.one;
            tipTxt.rectTransform.offsetMin = new Vector2(16f, 6f); tipTxt.rectTransform.offsetMax = new Vector2(-14f, -6f);
        }

        private void AddQuickTile(RectTransform row, string category, string headline, string sub, Action onClick)
        {
            RectTransform border = CaseUI.MakePanel(row, "Tile_" + category, new Color(0.863f, 0.890f, 0.925f, 1f), true);
            LayoutElement tileLe = CaseUI.SetLayout(border.gameObject, 112f);
            tileLe.flexibleHeight = 0f;
            Button btn = border.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick());

            RectTransform inner = CaseUI.MakePanel(border, "Bg", Color.white, true);
            CaseUI.Fill(inner, 1f);
            btn.targetGraphic = inner.GetComponent<Image>();

            Text txt = CaseUI.MakeText(inner,
                $"<size=11><color=#5B6B7C><b>{category}</b></color></size>\n<size=15><b>{headline}</b></size>\n<size=12><color=#667585>{sub}</color></size>",
                14, new Color(0.102f, 0.169f, 0.235f, 1f), TextAnchor.MiddleLeft);
            txt.rectTransform.anchorMin = Vector2.zero; txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = new Vector2(14f, 10f); txt.rectTransform.offsetMax = new Vector2(-12f, -10f);
        }

        private void AddSectionHeader(string eyebrow, string heading, string subtitle = null)
        {
            float h = string.IsNullOrEmpty(subtitle) ? 48f : 68f;
            RectTransform box = CaseUI.MakeEmpty(contentStack, "SectionHeader");
            CaseUI.SetLayout(box.gameObject, h);

            string body = $"<size=11><color=#1C5588><b>{eyebrow.ToUpperInvariant()}</b></color></size>\n<size=19><b>{heading}</b></size>";
            if (!string.IsNullOrEmpty(subtitle))
                body += $"\n<size=13><color=#5B6B7C>{subtitle}</color></size>";

            Text t = CaseUI.MakeText(box, body, 15, new Color(0.078f, 0.153f, 0.231f, 1f), TextAnchor.UpperLeft);
            CaseUI.Fill(t.rectTransform);
        }

        private void AddInfoCard(string title, string body, float height)
        {
            RectTransform card = AddPortalCard(contentStack, "InfoCard", Color.white, new Color(0.831f, 0.867f, 0.910f, 1f), height);
            Text t = CaseUI.MakeText(card, $"<b>{title}</b>\n<size=13><color=#3B4A59>{body}</color></size>",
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

            Text t = CaseUI.MakeText(card, $"<b>{title}</b>\n<size=12><color=#5B6B7C>{subtitle}</color></size>",
                                    15, new Color(0.102f, 0.169f, 0.235f, 1f), TextAnchor.MiddleLeft);
            t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one;
            t.rectTransform.offsetMin = new Vector2(18f, 8f); t.rectTransform.offsetMax = new Vector2(-110f, -8f);

            Text read = CaseUI.MakeText(card, "<b>Read  →</b>", 13, new Color(0.110f, 0.333f, 0.533f, 1f), TextAnchor.MiddleRight);
            read.rectTransform.anchorMin = Vector2.zero; read.rectTransform.anchorMax = Vector2.one;
            read.rectTransform.offsetMin = new Vector2(18f, 8f); read.rectTransform.offsetMax = new Vector2(-18f, -8f);
        }

        private void AddBackRow(string label, Action onClick, string rightNote = null)
        {
            RectTransform row = CaseUI.MakeEmpty(contentStack, "BackRow");
            CaseUI.SetLayout(row.gameObject, 34f);

            Button back = CaseUI.MakeButton(row, label, new Color(0.902f, 0.875f, 0.824f, 1f), new Color(0.165f, 0.141f, 0.118f, 1f), onClick, 32f, 13);
            RectTransform brt = back.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0f, 0.5f); brt.anchorMax = new Vector2(0f, 0.5f);
            brt.pivot = new Vector2(0f, 0.5f); brt.anchoredPosition = Vector2.zero; brt.sizeDelta = new Vector2(224f, 32f);

            if (!string.IsNullOrEmpty(rightNote))
            {
                Text rt = CaseUI.MakeText(row, rightNote, 12, new Color(0.357f, 0.420f, 0.486f, 1f), TextAnchor.MiddleRight);
                CaseUI.Fill(rt.rectTransform);
            }
        }

        private void BuildGuidanceView()
        {
            AddBackRow("← Back to Health Resources", () => ShowMenu("resources"), "Updated 14 Nov 2026");

            // Official Clinical Advisory Document Card
            RectTransform doc = AddPortalCard(contentStack, "ClinicalAdvisory", Color.white, new Color(0.788f, 0.839f, 0.894f, 1f), 258f);

            // Document Header Band
            RectTransform hdr = CaseUI.MakePanel(doc, "DocHeader", new Color(0.929f, 0.953f, 0.976f, 1f), false);
            CaseUI.TopBand(hdr, 58f);
            RectTransform hdrDiv = CaseUI.MakePanel(hdr, "Div", new Color(0.835f, 0.882f, 0.933f, 1f), false);
            hdrDiv.anchorMin = new Vector2(0f, 0f); hdrDiv.anchorMax = new Vector2(1f, 0f);
            hdrDiv.pivot = new Vector2(0.5f, 0f); hdrDiv.sizeDelta = new Vector2(0f, 1f);

            Text hdrTxt = CaseUI.MakeText(hdr,
                "<size=11><color=#1C5588><b>OFFICIAL CLINICAL ADVISORY  ·  OSPEDALE SAN ROCCO</b></color></size>\n<size=16><b>Digital health apps: our guidance</b></size>",
                14, new Color(0.078f, 0.153f, 0.231f, 1f), TextAnchor.MiddleLeft);
            hdrTxt.rectTransform.anchorMin = Vector2.zero; hdrTxt.rectTransform.anchorMax = Vector2.one;
            hdrTxt.rectTransform.offsetMin = new Vector2(18f, 6f); hdrTxt.rectTransform.offsetMax = new Vector2(-140f, -6f);

            RectTransform pill = CaseUI.MakePanel(hdr, "PublicNotice", new Color(0.110f, 0.333f, 0.533f, 1f), false);
            Place(pill, new Vector2(1f, 0.5f), new Vector2(-68f, 0f), new Vector2(106f, 24f));
            Text pillTxt = CaseUI.MakeText(pill, "<b>PUBLIC NOTICE</b>", 10, Color.white, TextAnchor.MiddleCenter);
            CaseUI.Fill(pillTxt.rectTransform);

            // Paragraph 1
            Text p1 = CaseUI.MakeText(doc,
                "Apps that claim to detect or diagnose disease are medical devices and need suitable scientific evidence and a <b>CE mark</b> before they can make that claim.",
                14, new Color(0.133f, 0.169f, 0.208f, 1f), TextAnchor.UpperLeft);
            p1.rectTransform.anchorMin = new Vector2(0f, 1f); p1.rectTransform.anchorMax = new Vector2(1f, 1f);
            p1.rectTransform.pivot = new Vector2(0.5f, 1f);
            p1.rectTransform.offsetMin = new Vector2(18f, -118f); p1.rectTransform.offsetMax = new Vector2(-18f, -72f);

            // Highlighted Official Statement Callout (Gold left stripe)
            RectTransform callout = CaseUI.MakePanel(doc, "OfficialStatement", new Color(0.992f, 0.965f, 0.906f, 1f), false);
            callout.anchorMin = new Vector2(0f, 1f); callout.anchorMax = new Vector2(1f, 1f);
            callout.pivot = new Vector2(0.5f, 1f);
            callout.offsetMin = new Vector2(18f, -186f); callout.offsetMax = new Vector2(-18f, -126f);

            RectTransform cStripe = CaseUI.MakePanel(callout, "Stripe", new Color(0.761f, 0.600f, 0.278f, 1f), false);
            cStripe.anchorMin = new Vector2(0f, 0f); cStripe.anchorMax = new Vector2(0f, 1f);
            cStripe.pivot = new Vector2(0f, 0.5f); cStripe.sizeDelta = new Vector2(4f, 0f);

            Text cTxt = CaseUI.MakeText(callout,
                "<b>Official Statement:</b> San Rocco Hospital has <b>not approved or endorsed any sleep or wellness app</b>, including <b>VitaPulse</b>.",
                14, new Color(0.231f, 0.173f, 0.071f, 1f), TextAnchor.MiddleLeft);
            cTxt.rectTransform.anchorMin = Vector2.zero; cTxt.rectTransform.anchorMax = Vector2.one;
            cTxt.rectTransform.offsetMin = new Vector2(14f, 6f); cTxt.rectTransform.offsetMax = new Vector2(-12f, -6f);

            // Paragraph 2
            Text p2 = CaseUI.MakeText(doc,
                "A sleep score is not a diagnosis: if you are worried about your health, talk to your GP.",
                13, new Color(0.310f, 0.365f, 0.420f, 1f), TextAnchor.MiddleLeft);
            p2.rectTransform.anchorMin = new Vector2(0f, 0f); p2.rectTransform.anchorMax = new Vector2(1f, 0f);
            p2.rectTransform.pivot = new Vector2(0.5f, 0f);
            p2.rectTransform.offsetMin = new Vector2(18f, 16f); p2.rectTransform.offsetMax = new Vector2(-18f, 52f);

            // Immediate Collect Evidence Button right below the document (zero dead void!)
            Button collect = CaseUI.MakeButton(contentStack, "✓   Collect Evidence: Official Clinical Evidence Guidance",
                                              new Color(0.122f, 0.353f, 0.271f, 1f), Color.white, CollectGuidance, 46f, 15);
            CaseUI.SetLayout(collect.gameObject, 46f);
        }

        private void BuildSignedOutView()
        {
            // Clean centered Evidence Logged · Session Signed Out confirmation card (no giant white void!)
            RectTransform card = AddPortalCard(contentStack, "SignedOutCard", Color.white, new Color(0.816f, 0.855f, 0.894f, 1f), 320f);

            // Green check seal
            RectTransform seal = CaseUI.MakePanel(card, "Seal", new Color(0.122f, 0.353f, 0.271f, 1f), false);
            Place(seal, new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(54f, 54f));
            Text sealTxt = CaseUI.MakeText(seal, "<b>✓</b>", 28, Color.white, TextAnchor.MiddleCenter);
            CaseUI.Fill(sealTxt.rectTransform);

            Text title = CaseUI.MakeText(card,
                "<size=12><color=#1F5A45><b>EVIDENCE LOGGED  ·  SESSION SIGNED OUT</b></color></size>\n<size=20><b>Official Clinical Evidence Guidance Collected</b></size>",
                16, new Color(0.078f, 0.153f, 0.231f, 1f), TextAnchor.MiddleCenter);
            title.rectTransform.anchorMin = new Vector2(0f, 1f); title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.offsetMin = new Vector2(24f, -138f); title.rectTransform.offsetMax = new Vector2(-24f, -86f);

            // Parchment finding summary box (connects visually to DHIO palette)
            RectTransform sumBorder = CaseUI.MakePanel(card, "SummaryBorder", new Color(0.831f, 0.780f, 0.698f, 1f), false);
            sumBorder.anchorMin = new Vector2(0.5f, 1f); sumBorder.anchorMax = new Vector2(0.5f, 1f);
            sumBorder.pivot = new Vector2(0.5f, 1f);
            sumBorder.anchoredPosition = new Vector2(0f, -150f); sumBorder.sizeDelta = new Vector2(560f, 82f);

            RectTransform sumBg = CaseUI.MakePanel(sumBorder, "Bg", new Color(0.961f, 0.941f, 0.902f, 1f), false);
            CaseUI.Fill(sumBg, 1.5f);

            Text sumTxt = CaseUI.MakeText(sumBg,
                "<b>Key Finding:</b> San Rocco Hospital has never approved or endorsed VitaPulse.\n" +
                "<size=12><color=#5B4F42>Your patient portal session has been safely closed to protect privacy.</color></size>",
                14, new Color(0.169f, 0.141f, 0.118f, 1f), TextAnchor.MiddleCenter);
            CaseUI.Fill(sumTxt.rectTransform, 12f);

            // Wine/Burgundy Close Browser Button
            Button closeBtn = CaseUI.MakeButton(card, "Close HealthWire Browser  →", new Color(0.388f, 0.122f, 0.173f, 1f), Color.white,
                                               () => { Close(); onGuidanceFound?.Invoke(); }, 44f, 15);
            Place(closeBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(290f, 44f));
        }

        private static RectTransform AddPortalCard(RectTransform parent, string name, Color bg, Color borderColor, float height)
        {
            RectTransform outer = CaseUI.MakePanel(parent, name, borderColor, false);
            outer.sizeDelta = new Vector2(0f, height);
            CaseUI.SetLayout(outer.gameObject, height);
            RectTransform inner = CaseUI.MakePanel(outer, "Inner", bg, false);
            CaseUI.Fill(inner, 1.5f);
            return inner;
        }

        private void BuildPopup(RectTransform page)
        {
            // Anchored bottom-right so it NEVER covers the Clinical Guidance text!
            RectTransform outer = CaseUI.MakePanel(page, "FreeScannerPopup", new Color(0.851f, 0.325f, 0.310f, 1f), true);
            outer.anchorMin = new Vector2(1f, 0f); outer.anchorMax = new Vector2(1f, 0f);
            outer.pivot = new Vector2(1f, 0f);
            outer.anchoredPosition = new Vector2(-24f, 18f);
            outer.sizeDelta = new Vector2(450f, 128f);

            RectTransform inner = CaseUI.MakePanel(outer, "Inner", new Color(1f, 0.973f, 0.859f, 1f), false);
            CaseUI.Fill(inner, 2f);

            // Red "SPONSORED POP-UP" bar
            RectTransform hdr = CaseUI.MakePanel(inner, "Header", new Color(0.851f, 0.325f, 0.310f, 1f), false);
            CaseUI.TopBand(hdr, 26f);
            Text hdrTxt = CaseUI.MakeText(hdr, "<b>SPONSORED POP-UP  ·  vitalpulse-check.biz</b>", 11, Color.white, TextAnchor.MiddleLeft);
            hdrTxt.rectTransform.anchorMin = Vector2.zero; hdrTxt.rectTransform.anchorMax = Vector2.one;
            hdrTxt.rectTransform.offsetMin = new Vector2(10f, 0f); hdrTxt.rectTransform.offsetMax = new Vector2(-30f, 0f);

            Button topX = CaseUI.MakeButton(hdr, "X", new Color(0.70f, 0.20f, 0.20f, 1f), Color.white, () => ClickPopup(false), 22f, 12);
            Place(topX.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(-15f, 0f), new Vector2(26f, 22f));

            Text t = CaseUI.MakeText(inner,
                "<b>FREE VitaPulse Heart Scanner!</b>\n<size=12><color=#5C4620>Only today. Know your heart risk in 30 seconds.</color></size>",
                14, new Color(0.231f, 0.149f, 0.031f, 1f), TextAnchor.UpperLeft);
            t.rectTransform.anchorMin = new Vector2(0f, 1f); t.rectTransform.anchorMax = new Vector2(1f, 1f);
            t.rectTransform.pivot = new Vector2(0.5f, 1f);
            t.rectTransform.offsetMin = new Vector2(14f, -76f); t.rectTransform.offsetMax = new Vector2(-14f, -34f);

            Button get = CaseUI.MakeButton(inner, "Get it free", new Color(0.878f, 0.322f, 0.302f, 1f), Color.white, () => ClickPopup(true), 34f, 13);
            Place(get.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(118f, 25f), new Vector2(204f, 34f));

            Button x = CaseUI.MakeButton(inner, "✕ Close", new Color(0.890f, 0.851f, 0.776f, 1f), CaseUI.InkPrimary, () => ClickPopup(false), 34f, 13);
            Place(x.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(-118f, 25f), new Vector2(204f, 34f));

            popup = outer.gameObject;
            popup.SetActive(false);
        }

        private void BuildBreach(RectTransform window)
        {
            RectTransform cover = CaseUI.MakePanel(window, "Breach", new Color(0.18f, 0.02f, 0.03f, 0.95f));
            cover.anchorMin = Vector2.zero; cover.anchorMax = Vector2.one;
            cover.offsetMin = Vector2.zero; cover.offsetMax = new Vector2(0f, -44f);
            breachText = CaseUI.MakeText(cover, "", 18, new Color(1f, 0.78f, 0.75f, 1f), TextAnchor.MiddleCenter);
            RectTransform bt = breachText.rectTransform;
            bt.anchorMin = Vector2.zero; bt.anchorMax = Vector2.one;
            bt.offsetMin = new Vector2(40f, 110f); bt.offsetMax = new Vector2(-40f, -30f);
            Button go = CaseUI.MakeButton(cover, "Go to the PC tower now", new Color(0.78f, 0.10f, 0.12f, 1f), Color.white,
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
