using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles.Day4
{
    /// <summary>
    /// Closing film of Case Zero, the mirror of the opening (IntroBriefingSequence), ~30 s, skippable with
    /// Space / Enter / Esc / SKIP. Everything is drawn in code:
    ///   1. Medora on Friday evening: the light on the fifth floor of the Health Authority goes out.
    ///   2. Your phone on the way home: one message from each person you helped this week, then Ferretti.
    ///   3. Title card: THE HEALTH FILES, the CASE CLOSED stamp and the ending.
    ///   4. Credits (Group 12 and the course).
    ///   5. The week's final report on the same night backdrop, with MAIN MENU and QUIT: the game ends here.
    /// </summary>
    public class FinalOutroSequence : MonoBehaviour
    {
        /// <summary>One message on the phone in shot 2.</summary>
        public struct Message
        {
            public string sender;
            public string text;
            public bool good;
        }

        /// <summary>Everything the final report (last screen of the film) shows.</summary>
        public class Report
        {
            public string endingTitle = "";
            public string grade = "-";
            public int totalScore;
            public string rank = "";
            public int evidence;
            public int evidenceTotal = 14;
            public int rumorPct;
            public string published = "";
            public int boardScore, sortScore, vitoScore;
            public string modeLabel = "";
            public int reliability = 60, privacy = 60, navigation = 60;
            public string tip = "";
            public string ferretti = "";
            public string headline = "";
        }

        private static readonly Color Cream = new Color(0.95f, 0.92f, 0.86f, 1f);
        private static readonly Color Gold = new Color(0.91f, 0.79f, 0.52f, 1f);
        private static readonly Color WindowLit = new Color(1f, 0.82f, 0.45f, 1f);
        private static readonly Color GoodGreen = new Color(0.30f, 0.75f, 0.55f, 1f);
        private static readonly Color BadRed = new Color(0.85f, 0.35f, 0.30f, 1f);

        public static bool IsPlaying { get; private set; }

        private Action onFinished;
        private bool skipRequested, finished;
        private CanvasGroup rootGroup;
        private Font serif, mono, body;

        private char ending = 'B';
        private List<Message> messages = new List<Message>();
        private string ferrettiText = "";
        private Report report = new Report();
        private Action onMainMenu, onQuit;
        private GameObject skipButtonObj, progressTrackObj;

        private CanvasGroup cityGroup, phoneGroup, titleGroup, creditsGroup;
        private Text cityCaption, cityClock;
        private Image focusWindow;
        private Image[] cityWindows;
        private RectTransform phoneRect, chatContent;
        private RectTransform stampRect;
        private Text endingLabel, mondayLine;
        private Image progressFill;
        private float nextNotificationY;

        private const float TotalSeconds = 32f;
        private float elapsed;

        /// <summary>
        /// Plays the closing film over everything. It ends on the final report with two buttons:
        /// MAIN MENU (onMainMenu) and QUIT (onQuit). The film stays on screen until one is pressed.
        /// </summary>
        public static void Play(char ending, IList<Message> citizenMessages, string ferretti, Report finalReport,
                                Action onMainMenu, Action onQuit)
        {
            var go = new GameObject("FinalOutroSequence");
            var seq = go.AddComponent<FinalOutroSequence>();
            seq.ending = ending;
            if (citizenMessages != null) seq.messages = new List<Message>(citizenMessages);
            seq.ferrettiText = ferretti ?? "";
            if (finalReport != null) seq.report = finalReport;
            seq.onMainMenu = onMainMenu;
            seq.onQuit = onQuit;
            seq.BuildUi();
            seq.StartCoroutine(seq.RunSequence());
        }

        private void Awake()
        {
            IsPlaying = true;
        }

        // ------------------------------------------------------------------ UI

        private void BuildUi()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5000;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            rootGroup = gameObject.AddComponent<CanvasGroup>();
            rootGroup.alpha = 0f;

            serif = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Cambria", "Times New Roman" }, 40) ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            mono = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Courier New" }, 20) ?? serif;
            body = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Calibri", "Arial" }, 20) ?? serif;

            var bg = NewRect("Backdrop", transform); Stretch(bg);
            bg.gameObject.AddComponent<Image>().color = new Color(0.02f, 0.025f, 0.045f, 1f);

            BuildCity();
            BuildPhone();
            BuildTitle();
            BuildCredits();

            var track = NewRect("ProgressTrack", transform);
            progressTrackObj = track.gameObject; track.anchorMin = track.anchorMax = Vector2.zero; track.pivot = Vector2.zero;
            track.anchoredPosition = new Vector2(120f, 56f); track.sizeDelta = new Vector2(420f, 3f);
            track.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.14f);
            var fill = NewRect("Fill", track); Stretch(fill);
            progressFill = fill.gameObject.AddComponent<Image>(); progressFill.color = Gold;
            progressFill.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.zero);
            progressFill.type = Image.Type.Filled; progressFill.fillMethod = Image.FillMethod.Horizontal; progressFill.fillAmount = 0f;

            var skip = NewRect("SkipButton", transform);
            skipButtonObj = skip.gameObject; skip.anchorMin = skip.anchorMax = new Vector2(1f, 0f); skip.pivot = new Vector2(1f, 0f);
            skip.anchoredPosition = new Vector2(-90f, 40f); skip.sizeDelta = new Vector2(200f, 52f);
            var skipImg = skip.gameObject.AddComponent<Image>(); skipImg.color = new Color(0.95f, 0.92f, 0.86f, 0.12f);
            var btn = skip.gameObject.AddComponent<Button>(); btn.targetGraphic = skipImg; btn.onClick.AddListener(() => skipRequested = true);
            var skipTxt = NewText("Label", skip, body, 20, Cream, TextAnchor.MiddleCenter); Stretch(skipTxt.rectTransform);
            skipTxt.text = "SKIP  ▸";
        }

        private void BuildCity()
        {
            var root = NewRect("City", transform); Stretch(root);
            cityGroup = root.gameObject.AddComponent<CanvasGroup>(); cityGroup.alpha = 0f;

            // Friday evening: a warmer sky than the opening's Sunday night
            var sky = NewRect("Sky", root); Stretch(sky);
            sky.gameObject.AddComponent<RawImage>().texture = GradientTex(new Color(0.05f, 0.04f, 0.09f), new Color(0.22f, 0.12f, 0.18f));

            var moon = NewRect("Moon", root); moon.anchorMin = moon.anchorMax = new Vector2(0.18f, 0.80f); moon.sizeDelta = new Vector2(70f, 70f);
            var moonImg = moon.gameObject.AddComponent<Image>(); moonImg.color = new Color(0.92f, 0.90f, 0.82f, 0.85f);
            moonImg.sprite = CircleSprite();

            var rnd = new System.Random(504); // same skyline as the opening
            var windows = new List<Image>();
            for (int layer = 0; layer < 2; layer++)
            {
                float x = -40f;
                Color wall = layer == 0 ? new Color(0.07f, 0.075f, 0.11f) : new Color(0.035f, 0.04f, 0.06f);
                while (x < 1960f)
                {
                    float w = rnd.Next(110, 220);
                    float h = layer == 0 ? rnd.Next(300, 620) : rnd.Next(200, 480);
                    bool isAuthority = layer == 1 && x > 760f && focusWindow == null;
                    if (isAuthority) { w = 260f; h = 560f; }

                    var b = NewRect(isAuthority ? "HealthAuthority" : "Building", root);
                    b.anchorMin = b.anchorMax = Vector2.zero; b.pivot = Vector2.zero;
                    b.anchoredPosition = new Vector2(x, 0f); b.sizeDelta = new Vector2(w, h);
                    b.gameObject.AddComponent<Image>().color = wall;

                    float cols = Mathf.Floor((w - 20f) / 30f), rows = Mathf.Floor((h - 40f) / 44f);
                    for (int r = 0; r < rows; r++)
                        for (int c = 0; c < cols; c++)
                        {
                            bool lit = rnd.NextDouble() < (layer == 0 ? 0.18 : 0.26); // Friday evening: more lights on
                            if (isAuthority) lit = false;
                            if (!lit && !(isAuthority && r == 4 && c == 2)) continue;
                            var win = NewRect("Win", b); win.anchorMin = win.anchorMax = Vector2.zero; win.pivot = Vector2.zero;
                            win.anchoredPosition = new Vector2(14f + c * 30f, 24f + r * 44f); win.sizeDelta = new Vector2(16f, 24f);
                            var wi = win.gameObject.AddComponent<Image>();
                            if (isAuthority) { wi.color = WindowLit; focusWindow = wi; } // Room 504: still lit, for now
                            else { wi.color = new Color(WindowLit.r, WindowLit.g, WindowLit.b, layer == 0 ? 0.35f : 0.6f); windows.Add(wi); }
                        }

                    if (isAuthority)
                    {
                        var sign = NewText("Sign", b, mono, 15, new Color(0.75f, 0.80f, 0.85f, 0.55f), TextAnchor.MiddleCenter);
                        var srt = sign.rectTransform; srt.anchorMin = new Vector2(0f, 1f); srt.anchorMax = new Vector2(1f, 1f); srt.pivot = new Vector2(0.5f, 1f);
                        srt.anchoredPosition = new Vector2(0f, -8f); srt.sizeDelta = new Vector2(0f, 24f);
                        sign.text = "M D H A";
                    }
                    x += w + rnd.Next(4, 26);
                }
            }
            cityWindows = windows.ToArray();

            var band = NewRect("Band", root); band.anchorMin = Vector2.zero; band.anchorMax = new Vector2(1f, 0f); band.pivot = new Vector2(0.5f, 0f);
            band.sizeDelta = new Vector2(0f, 300f);
            band.gameObject.AddComponent<RawImage>().texture = GradientTex(new Color(0f, 0f, 0f, 0.85f), new Color(0f, 0f, 0f, 0f));

            cityClock = NewText("Clock", root, mono, 24, Gold, TextAnchor.UpperLeft);
            cityClock.rectTransform.anchorMin = cityClock.rectTransform.anchorMax = new Vector2(0f, 1f); cityClock.rectTransform.pivot = new Vector2(0f, 1f);
            cityClock.rectTransform.anchoredPosition = new Vector2(120f, -90f); cityClock.rectTransform.sizeDelta = new Vector2(900f, 40f);
            cityClock.text = "";

            cityCaption = NewText("Caption", root, serif, 42, Cream, TextAnchor.UpperLeft);
            Place(cityCaption.rectTransform, new Vector2(120f, 100f), new Vector2(1500f, 120f));
            var sh = cityCaption.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0f, 0f, 0f, 0.7f); sh.effectDistance = new Vector2(2f, -2f);
            cityCaption.text = "";
        }

        private void BuildPhone()
        {
            var root = NewRect("PhoneShot", transform); Stretch(root);
            phoneGroup = root.gameObject.AddComponent<CanvasGroup>(); phoneGroup.alpha = 0f;

            var street = NewRect("Street", root); Stretch(street);
            street.gameObject.AddComponent<RawImage>().texture = GradientTex(new Color(0.05f, 0.05f, 0.08f), new Color(0.16f, 0.10f, 0.12f));

            var caption = NewText("ShotCaption", root, serif, 34, Cream, TextAnchor.MiddleLeft);
            Place(caption.rectTransform, new Vector2(120f, 470f), new Vector2(560f, 200f));
            caption.text = "On the way home,\nyour phone keeps buzzing.";

            phoneRect = NewRect("Phone", root);
            phoneRect.anchorMin = phoneRect.anchorMax = new Vector2(0.5f, 0.5f);
            phoneRect.sizeDelta = new Vector2(460f, 900f);
            phoneRect.anchoredPosition = new Vector2(120f, -1100f);
            phoneRect.localEulerAngles = Vector3.zero; // straight: a tilted phone made the masked notifications look cut and crooked
            phoneRect.gameObject.AddComponent<Image>().color = new Color(0.06f, 0.06f, 0.07f, 1f);
            var ol = phoneRect.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0.55f, 0.56f, 0.60f, 0.8f); ol.effectDistance = new Vector2(3f, -3f);

            var screen = NewRect("Screen", phoneRect); Stretch(screen); screen.offsetMin = new Vector2(16f, 18f); screen.offsetMax = new Vector2(-16f, -18f);
            screen.gameObject.AddComponent<Image>().color = new Color(0.09f, 0.10f, 0.13f, 1f);
            screen.gameObject.AddComponent<RectMask2D>();

            var clock = NewText("LockClock", screen, body, 64, new Color(1f, 1f, 1f, 0.92f), TextAnchor.UpperCenter);
            var pc = clock.rectTransform; pc.anchorMin = new Vector2(0f, 1f); pc.anchorMax = new Vector2(1f, 1f); pc.pivot = new Vector2(0.5f, 1f);
            pc.anchoredPosition = new Vector2(0f, -36f); pc.sizeDelta = new Vector2(0f, 80f);
            clock.text = "19:58";
            var date = NewText("LockDate", screen, body, 20, new Color(1f, 1f, 1f, 0.7f), TextAnchor.UpperCenter);
            var dr = date.rectTransform; dr.anchorMin = new Vector2(0f, 1f); dr.anchorMax = new Vector2(1f, 1f); dr.pivot = new Vector2(0.5f, 1f);
            dr.anchoredPosition = new Vector2(0f, -116f); dr.sizeDelta = new Vector2(0f, 28f);
            date.text = "Friday evening";

            chatContent = NewRect("Notifications", screen);
            chatContent.anchorMin = new Vector2(0f, 1f); chatContent.anchorMax = new Vector2(1f, 1f); chatContent.pivot = new Vector2(0.5f, 1f);
            chatContent.anchoredPosition = new Vector2(0f, -156f); chatContent.sizeDelta = new Vector2(0f, 690f);
        }

        private CanvasGroup AddNotification(string sender, string text, Color accent, string tag)
        {
            var card = NewRect("Notif", chatContent);
            card.anchorMin = new Vector2(0f, 1f); card.anchorMax = new Vector2(1f, 1f); card.pivot = new Vector2(0.5f, 1f);
            card.offsetMin = new Vector2(12f, 0f); card.offsetMax = new Vector2(-12f, 0f);
            card.sizeDelta = new Vector2(-24f, 104f);
            card.anchoredPosition = new Vector2(0f, -nextNotificationY);
            nextNotificationY += 112f;
            card.gameObject.AddComponent<Image>().color = new Color(0.20f, 0.21f, 0.25f, 0.96f);
            var cg = card.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0f;

            var stripe = NewRect("Accent", card); stripe.anchorMin = Vector2.zero; stripe.anchorMax = new Vector2(0f, 1f); stripe.pivot = new Vector2(0f, 0.5f);
            stripe.sizeDelta = new Vector2(6f, 0f); stripe.anchoredPosition = Vector2.zero;
            stripe.gameObject.AddComponent<Image>().color = accent;

            var from = NewText("From", card, body, 18, Color.white, TextAnchor.UpperLeft);
            var fr = from.rectTransform; fr.anchorMin = new Vector2(0f, 1f); fr.anchorMax = new Vector2(1f, 1f); fr.pivot = new Vector2(0f, 1f);
            fr.offsetMin = new Vector2(20f, -34f); fr.offsetMax = new Vector2(-12f, -8f);
            from.fontStyle = FontStyle.Bold;
            from.text = sender + (string.IsNullOrEmpty(tag) ? "" : $"   <color=#{ColorUtility.ToHtmlStringRGB(accent)}><size=14>{tag}</size></color>");

            var msg = NewText("Msg", card, body, 16, new Color(1f, 1f, 1f, 0.88f), TextAnchor.UpperLeft);
            var mr = msg.rectTransform; mr.anchorMin = Vector2.zero; mr.anchorMax = Vector2.one;
            mr.offsetMin = new Vector2(20f, 8f); mr.offsetMax = new Vector2(-12f, -36f);
            msg.text = text;
            return cg;
        }

        private void BuildTitle()
        {
            var root = NewRect("Title", transform); Stretch(root);
            titleGroup = root.gameObject.AddComponent<CanvasGroup>(); titleGroup.alpha = 0f;
            root.gameObject.AddComponent<Image>().color = new Color(0.03f, 0.025f, 0.03f, 1f);

            var main = NewText("Main", root, serif, 110, Cream, TextAnchor.MiddleCenter);
            var tm = main.rectTransform; tm.anchorMin = tm.anchorMax = new Vector2(0.5f, 0.5f); tm.sizeDelta = new Vector2(1700f, 160f); tm.anchoredPosition = new Vector2(0f, 150f);
            main.fontStyle = FontStyle.Bold; main.text = "THE HEALTH FILES";

            endingLabel = NewText("Ending", root, mono, 26, Gold, TextAnchor.MiddleCenter);
            var el = endingLabel.rectTransform; el.anchorMin = el.anchorMax = new Vector2(0.5f, 0.5f); el.sizeDelta = new Vector2(1500f, 40f); el.anchoredPosition = new Vector2(0f, 60f);

            stampRect = NewRect("Stamp", root); stampRect.anchorMin = stampRect.anchorMax = new Vector2(0.5f, 0.5f);
            stampRect.sizeDelta = new Vector2(620f, 120f); stampRect.anchoredPosition = new Vector2(0f, -80f);
            stampRect.localEulerAngles = new Vector3(0f, 0f, -6f);
            Color stampRed = new Color(0.80f, 0.20f, 0.24f, 1f);
            for (int e = 0; e < 4; e++)
            {
                var edge = NewRect("Edge", stampRect);
                bool horizontal = e < 2;
                edge.anchorMin = horizontal ? new Vector2(0f, e == 0 ? 0f : 1f) : new Vector2(e == 2 ? 0f : 1f, 0f);
                edge.anchorMax = horizontal ? new Vector2(1f, e == 0 ? 0f : 1f) : new Vector2(e == 2 ? 0f : 1f, 1f);
                edge.pivot = new Vector2(0.5f, 0.5f);
                edge.sizeDelta = horizontal ? new Vector2(0f, 6f) : new Vector2(6f, 0f);
                edge.anchoredPosition = Vector2.zero;
                edge.gameObject.AddComponent<Image>().color = stampRed;
            }
            var st = NewText("StampText", stampRect, serif, 70, stampRed, TextAnchor.MiddleCenter); Stretch(st.rectTransform);
            st.fontStyle = FontStyle.Bold; st.text = "CASE CLOSED";
            stampRect.gameObject.SetActive(false);

            mondayLine = NewText("Monday", root, serif, 30, Cream, TextAnchor.MiddleCenter);
            var ml = mondayLine.rectTransform; ml.anchorMin = ml.anchorMax = new Vector2(0.5f, 0.5f); ml.sizeDelta = new Vector2(1500f, 50f); ml.anchoredPosition = new Vector2(0f, -230f);
            mondayLine.fontStyle = FontStyle.Italic;
            mondayLine.text = "";
        }

        private void BuildCredits()
        {
            var root = NewRect("Credits", transform); Stretch(root);
            creditsGroup = root.gameObject.AddComponent<CanvasGroup>(); creditsGroup.alpha = 0f;
            root.gameObject.AddComponent<Image>().color = new Color(0.03f, 0.025f, 0.03f, 1f);

            var head = NewText("Head", root, mono, 22, Gold, TextAnchor.MiddleCenter);
            var hr = head.rectTransform; hr.anchorMin = hr.anchorMax = new Vector2(0.5f, 0.5f); hr.sizeDelta = new Vector2(1500f, 40f); hr.anchoredPosition = new Vector2(0f, 200f);
            head.text = "A GAME BY  ·  GROUP 12";
            hr.anchoredPosition = new Vector2(0f, 300f);

            var names = NewText("Names", root, serif, 44, Cream, TextAnchor.MiddleCenter);
            var nr = names.rectTransform; nr.anchorMin = nr.anchorMax = new Vector2(0.5f, 0.5f); nr.sizeDelta = new Vector2(1500f, 340f); nr.anchoredPosition = new Vector2(0f, 70f);
            names.lineSpacing = 1.25f;
            names.text = "Ozge Ada Bozbas\nSule Korkmaz\nPraveen Babu Krishna\nDefne Ozkan\nMustafa Ozturk";

            var rule = NewRect("Rule", root); rule.anchorMin = rule.anchorMax = new Vector2(0.5f, 0.5f);
            rule.sizeDelta = new Vector2(360f, 2f); rule.anchoredPosition = new Vector2(0f, -140f);
            rule.gameObject.AddComponent<Image>().color = Gold;

            var course = NewText("Course", root, serif, 34, Gold, TextAnchor.MiddleCenter);
            var cr = course.rectTransform; cr.anchorMin = cr.anchorMax = new Vector2(0.5f, 0.5f); cr.sizeDelta = new Vector2(1600f, 60f); cr.anchoredPosition = new Vector2(0f, -190f);
            course.text = "E-Health Methods and Applications";

            var uni = NewText("University", root, body, 24, new Color(1f, 1f, 1f, 0.75f), TextAnchor.MiddleCenter);
            var ur = uni.rectTransform; ur.anchorMin = ur.anchorMax = new Vector2(0.5f, 0.5f); ur.sizeDelta = new Vector2(1600f, 40f); ur.anchoredPosition = new Vector2(0f, -240f);
            uni.text = "Politecnico di Milano  ·  2026";

            var fiction = NewText("Fiction", root, body, 18, new Color(1f, 1f, 1f, 0.45f), TextAnchor.MiddleCenter);
            var fr = fiction.rectTransform; fr.anchorMin = fr.anchorMax = new Vector2(0.5f, 0.5f); fr.sizeDelta = new Vector2(1600f, 40f); fr.anchoredPosition = new Vector2(0f, -330f);
            fiction.text = "Every person, app, company and website in this game is invented.";
        }

        // ------------------------------------------------------------ Sequence

        private string CityLine()
        {
            switch (ending)
            {
                case 'A': return "Tonight, Medora talks about evidence, not rumours. VitaPulse has stopped trending.";
                case 'B': return "Half of Medora listened tonight. The other half is still sharing.";
                default: return "Tonight, the two rumours are still running. On Monday, you start again.";
            }
        }

        private string EndingText()
        {
            switch (ending)
            {
                case 'A': return "ENDING A  ·  MEDORA CALMS DOWN";
                case 'B': return "ENDING B  ·  MEDORA HALF-LISTENS";
                default: return "ENDING C  ·  THE RUMOUR GOES ON";
            }
        }

        private IEnumerator RunSequence()
        {
            yield return Fade(rootGroup, 0f, 1f, 0.5f);

            // SHOT 1: Medora on Friday evening. Room 504's light goes out.
            yield return Fade(cityGroup, 0f, 1f, 1.2f);
            yield return TypeLine(cityClock, "MEDORA  ·  FRIDAY  ·  19:42", 0.035f);
            // the narrator from the opening closes the story; the caption is the subtitle.
            yield return Say("Outro/outro_1", "Five days ago, a million people trusted an app... because everyone else did.", cityCaption);
            if (!skipRequested && focusWindow != null)
            {
                Case01AudioSynth.Instance?.PlayVerifyTick();
                focusWindow.color = new Color(WindowLit.r, WindowLit.g, WindowLit.b, 0.05f); // the fifth floor goes dark
            }
            yield return Say("Outro/outro_city_" + char.ToLowerInvariant(ending == 'A' || ending == 'B' ? ending : 'C'), CityLine(), cityCaption);
            yield return Hold(0.6f);
            yield return Fade(cityGroup, 1f, 0f, 0.8f);

            // SHOT 2: the people of the week write to you
            phoneGroup.alpha = 1f;
            yield return Slide(phoneRect, new Vector2(120f, -1100f), new Vector2(120f, -10f), 0.45f);
            foreach (Message m in messages)
            {
                var card = AddNotification(m.sender, m.text, m.good ? GoodGreen : BadRed, m.good ? "✓ checks now" : "✕ not yet");
                yield return Notify(card, 0.85f);
            }
            if (!string.IsNullOrEmpty(ferrettiText))
            {
                var f = AddNotification("E. Ferretti  ·  MDHA", ferrettiText, Gold, "");
                yield return Notify(f, 1.3f);
            }
            yield return Fade(phoneGroup, 1f, 0f, 0.35f);

            // SHOT 3: the title and the stamp
            endingLabel.text = EndingText();
            yield return Fade(titleGroup, 0f, 1f, 0.9f);
            yield return Hold(0.8f);
            if (!skipRequested)
            {
                stampRect.gameObject.SetActive(true);
                Case01AudioSynth.Instance?.PlayStampThud();
                for (float t = 0f; t < 0.18f && !skipRequested; t += Time.unscaledDeltaTime)
                {
                    stampRect.localScale = Vector3.one * Mathf.Lerp(1.8f, 1f, t / 0.18f);
                    Tick();
                    yield return null;
                }
                stampRect.localScale = Vector3.one;
            }
            yield return Hold(0.8f);
            yield return Say("Outro/outro_closed", "Case closed.", mondayLine);
            yield return Hold(0.8f);
            yield return Fade(titleGroup, 1f, 0f, 0.6f);

            // SHOT 4: credits (held long enough to read every name)
            yield return Fade(creditsGroup, 0f, 1f, 0.9f);
            yield return Hold(7.5f);
            yield return Fade(creditsGroup, 1f, 0f, 0.7f);

            // SHOT 5: the final report on the night city. The game ends here: MAIN MENU or QUIT.
            skipRequested = false;
            if (skipButtonObj != null) skipButtonObj.SetActive(false);
            if (progressTrackObj != null) progressTrackObj.SetActive(false);
            yield return ShowFinalReport();
        }

        // ------------------------------------------------------------ Final report (last screen)

        private static readonly Color Parchment = new Color(0.969f, 0.945f, 0.902f, 0.98f);
        private static readonly Color Ink = new Color(0.12f, 0.08f, 0.08f, 1f);
        private static readonly Color InkSoft = new Color(0.33f, 0.27f, 0.24f, 1f);
        private static readonly Color Wine = new Color(0.388f, 0.122f, 0.173f, 1f);

        private Color EndingColor()
        {
            return ending == 'A' ? new Color(0.11f, 0.37f, 0.29f, 1f)
                 : ending == 'B' ? new Color(0.60f, 0.40f, 0.09f, 1f)
                                 : new Color(0.78f, 0.11f, 0.13f, 1f);
        }

        private IEnumerator ShowFinalReport()
        {
            // Backdrop: the same Medora skyline, darker, so the report sits inside the film (no office behind it).
            cityCaption.text = "";
            cityClock.text = "";
            var dim = NewRect("ReportDim", transform); Stretch(dim);
            dim.gameObject.AddComponent<Image>().color = new Color(0.01f, 0.01f, 0.03f, 0.62f);
            var dimGroup = dim.gameObject.AddComponent<CanvasGroup>(); dimGroup.alpha = 0f;

            var card = NewRect("FinalReport", transform);
            card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(1560f, 900f);
            card.anchoredPosition = new Vector2(0f, 10f);
            card.gameObject.AddComponent<Image>().color = Parchment;
            var ol = card.gameObject.AddComponent<Outline>(); ol.effectColor = Gold; ol.effectDistance = new Vector2(3f, -3f);
            var cardGroup = card.gameObject.AddComponent<CanvasGroup>(); cardGroup.alpha = 0f;

            Color accent = EndingColor();
            var band = NewRect("Band", card); band.anchorMin = new Vector2(0f, 1f); band.anchorMax = new Vector2(1f, 1f); band.pivot = new Vector2(0.5f, 1f);
            band.sizeDelta = new Vector2(0f, 14f); band.anchoredPosition = Vector2.zero;
            band.gameObject.AddComponent<Image>().color = accent;

            Text T(string name, Font f, int size, Color c, TextAnchor a, float x, float y, float w, float h, string text, FontStyle st = FontStyle.Normal)
            {
                var t = NewText(name, card, f, size, c, a);
                var rt = t.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(x, -y); rt.sizeDelta = new Vector2(w, h);
                t.fontStyle = st; t.text = text;
                return t;
            }

            // Header
            T("Eyebrow", mono, 20, Wine, TextAnchor.UpperLeft, 60f, 44f, 900f, 30f, "CASE ZERO  ·  FINAL REPORT  ·  FRIDAY", FontStyle.Bold);
            T("Title", serif, 58, Ink, TextAnchor.UpperLeft, 56f, 78f, 1100f, 76f, report.endingTitle, FontStyle.Bold);
            T("Headline", serif, 22, InkSoft, TextAnchor.UpperLeft, 60f, 158f, 1100f, 34f, string.IsNullOrEmpty(report.headline) ? "" : "Medora Live: " + report.headline, FontStyle.Italic);

            var tag = NewRect("EndingTag", card); tag.anchorMin = tag.anchorMax = new Vector2(1f, 1f); tag.pivot = new Vector2(1f, 1f);
            tag.sizeDelta = new Vector2(300f, 54f); tag.anchoredPosition = new Vector2(-60f, -52f);
            tag.gameObject.AddComponent<Image>().color = accent;
            var tagT = NewText("TagText", tag, mono, 22, Color.white, TextAnchor.MiddleCenter); Stretch(tagT.rectTransform);
            tagT.fontStyle = FontStyle.Bold; tagT.text = "ENDING " + ending;

            var rule = NewRect("Rule", card); rule.anchorMin = new Vector2(0f, 1f); rule.anchorMax = new Vector2(1f, 1f); rule.pivot = new Vector2(0.5f, 1f);
            rule.sizeDelta = new Vector2(-120f, 2f); rule.anchoredPosition = new Vector2(0f, -206f);
            rule.gameObject.AddComponent<Image>().color = new Color(Gold.r, Gold.g, Gold.b, 0.8f);

            // Column 1: grade and numbers
            T("GradeLbl", mono, 18, InkSoft, TextAnchor.UpperLeft, 60f, 232f, 300f, 26f, "WEEK GRADE", FontStyle.Bold);
            Text gradeBig = T("Grade", serif, 150, accent, TextAnchor.UpperLeft, 52f, 252f, 300f, 170f, report.grade, FontStyle.Bold);
            T("Score", body, 26, Ink, TextAnchor.UpperLeft, 60f, 430f, 420f, 36f, $"<b>{report.totalScore}</b> / 100  report score");
            T("Rank", mono, 18, Wine, TextAnchor.UpperLeft, 60f, 474f, 420f, 28f, (report.rank ?? "").ToUpperInvariant(), FontStyle.Bold);
            T("Facts", body, 21, InkSoft, TextAnchor.UpperLeft, 60f, 520f, 420f, 140f,
              $"Evidence collected: <b>{report.evidence} / {report.evidenceTotal}</b>\n" +
              $"City rumor meter: <b>{report.rumorPct}%</b>\n" +
              $"{report.published}");

            // Column 2: what the score is made of + DHLI profile
            float cx = 520f;
            T("PartsLbl", mono, 18, InkSoft, TextAnchor.UpperLeft, cx, 232f, 460f, 26f, "THE CASE ZERO REPORT", FontStyle.Bold);
            var fills = new List<(RectTransform fill, float value)>();
            void Bar(string label, float y, int value, int max, Color c)
            {
                T(label + "Lbl", body, 20, Ink, TextAnchor.UpperLeft, cx, y, 300f, 28f, label);
                T(label + "Val", body, 20, Ink, TextAnchor.UpperRight, cx + 300f, y, 160f, 28f, $"<b>{value}</b> / {max}");
                var track = NewRect(label + "Track", card); track.anchorMin = track.anchorMax = new Vector2(0f, 1f); track.pivot = new Vector2(0f, 1f);
                track.anchoredPosition = new Vector2(cx, -(y + 32f)); track.sizeDelta = new Vector2(460f, 12f);
                track.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.10f);
                var fill = NewRect("Fill", track); fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(0f, 1f);
                fill.offsetMin = fill.offsetMax = Vector2.zero;
                fill.gameObject.AddComponent<Image>().color = c;
                fills.Add((fill, max > 0 ? Mathf.Clamp01(value / (float)max) : 0f));
            }
            Bar("Evidence board", 268f, report.boardScore, 40, Wine);
            Bar("Report statements", 328f, report.sortScore, 40, Wine);
            Bar("Vito's claims", 388f, report.vitoScore, 20, Wine);

            T("DhliLbl", mono, 18, InkSoft, TextAnchor.UpperLeft, cx, 468f, 460f, 26f, "YOUR DIGITAL HEALTH LITERACY", FontStyle.Bold);
            Color green = new Color(0.11f, 0.45f, 0.31f, 1f);
            Bar("Reliability", 502f, report.reliability, 100, green);
            Bar("Privacy", 562f, report.privacy, 100, green);
            Bar("Navigation", 622f, report.navigation, 100, green);
            T("Mode", body, 18, InkSoft, TextAnchor.UpperLeft, cx, 682f, 460f, 26f, report.modeLabel, FontStyle.Italic);

            // Column 3: the people of the week
            float px = 1040f;
            T("PeopleLbl", mono, 18, InkSoft, TextAnchor.UpperLeft, px, 232f, 460f, 26f, "THE PEOPLE YOU HELPED", FontStyle.Bold);
            float py = 270f;
            foreach (Message m in messages)
            {
                string mark = m.good ? "<color=#1C7A52>✓</color>" : "<color=#B3262B>✕</color>";
                T("Person", body, 21, Ink, TextAnchor.UpperLeft, px, py, 460f, 30f, $"{mark}  <b>{m.sender}</b>");
                T("PersonLine", body, 17, InkSoft, TextAnchor.UpperLeft, px + 30f, py + 30f, 430f, 44f, m.text);
                py += 82f;
            }

            // Footer: Ferretti and the next thing to practise
            var foot = NewRect("FootRule", card); foot.anchorMin = new Vector2(0f, 0f); foot.anchorMax = new Vector2(1f, 0f); foot.pivot = new Vector2(0.5f, 0f);
            foot.sizeDelta = new Vector2(-120f, 2f); foot.anchoredPosition = new Vector2(0f, 150f);
            foot.gameObject.AddComponent<Image>().color = new Color(Gold.r, Gold.g, Gold.b, 0.8f);
            var ferr = NewText("Ferretti", card, serif, 22, Ink, TextAnchor.UpperLeft);
            var frt = ferr.rectTransform; frt.anchorMin = frt.anchorMax = Vector2.zero; frt.pivot = Vector2.zero;
            frt.anchoredPosition = new Vector2(60f, 82f); frt.sizeDelta = new Vector2(940f, 60f);
            ferr.fontStyle = FontStyle.Italic; ferr.text = $"\"{report.ferretti}\"  <color=#631F2C>— Director E. Ferretti</color>";
            var tip = NewText("Tip", card, body, 17, InkSoft, TextAnchor.UpperLeft);
            var tpt = tip.rectTransform; tpt.anchorMin = tpt.anchorMax = Vector2.zero; tpt.pivot = Vector2.zero;
            tpt.anchoredPosition = new Vector2(60f, 30f); tpt.sizeDelta = new Vector2(940f, 48f);
            tip.text = report.tip;

            // The two ways out of the game
            Button MakeBtn(string label, Color bg, Color fg, float x, Action onClick)
            {
                var b = NewRect("Btn_" + label, card); b.anchorMin = b.anchorMax = new Vector2(1f, 0f); b.pivot = new Vector2(1f, 0f);
                b.sizeDelta = new Vector2(230f, 62f); b.anchoredPosition = new Vector2(x, 44f);
                var img = b.gameObject.AddComponent<Image>(); img.color = bg;
                var o = b.gameObject.AddComponent<Outline>(); o.effectColor = Gold; o.effectDistance = new Vector2(1.5f, -1.5f);
                var btn = b.gameObject.AddComponent<Button>(); btn.targetGraphic = img;
                btn.onClick.AddListener(() =>
                {
                    Case01AudioSynth.Instance?.PlayVerifyTick();
                    onClick?.Invoke();
                });
                var lt = NewText("Label", b, body, 22, fg, TextAnchor.MiddleCenter); Stretch(lt.rectTransform);
                lt.fontStyle = FontStyle.Bold; lt.text = label;
                return btn;
            }
            MakeBtn("QUIT", Wine, Color.white, -60f, onQuit);
            MakeBtn("MAIN MENU", new Color(0.92f, 0.88f, 0.80f, 1f), Ink, -310f, onMainMenu);

            // Reveal: backdrop dims, the city comes back behind it, the card slides up, bars fill, grade stamps.
            cityGroup.alpha = 1f;
            for (float t = 0f; t < 0.8f; t += Time.unscaledDeltaTime)
            {
                float k = t / 0.8f;
                dimGroup.alpha = k;
                cardGroup.alpha = k;
                card.anchoredPosition = new Vector2(0f, Mathf.Lerp(-40f, 10f, 1f - (1f - k) * (1f - k)));
                yield return null;
            }
            dimGroup.alpha = 1f; cardGroup.alpha = 1f; card.anchoredPosition = new Vector2(0f, 10f);

            Case01AudioSynth.Instance?.PlayStampThud();
            for (float t = 0f; t < 0.2f; t += Time.unscaledDeltaTime)
            {
                gradeBig.transform.localScale = Vector3.one * Mathf.Lerp(1.8f, 1f, t / 0.2f);
                yield return null;
            }
            gradeBig.transform.localScale = Vector3.one;

            for (float t = 0f; t < 0.9f; t += Time.unscaledDeltaTime)
            {
                float k = 1f - Mathf.Pow(1f - t / 0.9f, 3f);
                foreach (var f in fills) f.fill.anchorMax = new Vector2(f.value * k, 1f);
                yield return null;
            }
            foreach (var f in fills) f.fill.anchorMax = new Vector2(f.value, 1f);
            // The film stays here until MAIN MENU or QUIT is pressed.
        }

        private void Tick()
        {
            if (SkipPressed()) skipRequested = true;
            elapsed += Time.unscaledDeltaTime;
            if (progressFill != null) progressFill.fillAmount = Mathf.Clamp01(elapsed / TotalSeconds);
            if (cityWindows != null && cityWindows.Length > 0 && UnityEngine.Random.value < 0.04f)
            {
                var w = cityWindows[UnityEngine.Random.Range(0, cityWindows.Length)];
                var c = w.color; c.a = c.a > 0.2f ? 0.08f : 0.6f; w.color = c;
            }
        }

        private IEnumerator Hold(float seconds)
        {
            for (float t = 0f; t < seconds && !skipRequested; t += Time.unscaledDeltaTime) { Tick(); yield return null; }
        }

        private IEnumerator Fade(CanvasGroup g, float from, float to, float seconds)
        {
            if (skipRequested) { g.alpha = to; yield break; }
            for (float t = 0f; t < seconds && !skipRequested; t += Time.unscaledDeltaTime)
            {
                g.alpha = Mathf.Lerp(from, to, t / seconds);
                Tick();
                yield return null;
            }
            g.alpha = to;
        }

        private IEnumerator Slide(RectTransform rt, Vector2 from, Vector2 to, float seconds)
        {
            for (float t = 0f; t < seconds && !skipRequested; t += Time.unscaledDeltaTime)
            {
                float k = 1f - Mathf.Pow(1f - t / seconds, 3f);
                rt.anchoredPosition = Vector2.LerpUnclamped(from, to, k);
                Tick();
                yield return null;
            }
            rt.anchoredPosition = to;
        }

        private AudioSource narrator;

        /// <summary>plays a narrator clip (Resources path) and shows its line as the subtitle.</summary>
        private IEnumerator Say(string clipPath, string line, Text target)
        {
            if (skipRequested) { target.text = line; yield break; }
            target.text = line;
            if (narrator == null)
            {
                narrator = gameObject.AddComponent<AudioSource>();
                narrator.playOnAwake = false;
                narrator.spatialBlend = 0f;
            }
            AudioClip clip = Resources.Load<AudioClip>(clipPath);
            float length = clip != null ? clip.length + 0.5f : Mathf.Max(2.5f, line.Length * 0.06f);
            if (clip != null && (SoundManager.Instance == null || !SoundManager.Instance.IsMuted))
            {
                narrator.volume = GameSettings.Sfx;
                narrator.clip = clip;
                narrator.Play();
            }
            for (float t = 0f; t < length && !skipRequested; t += Time.unscaledDeltaTime) { Tick(); yield return null; }
            if (skipRequested) narrator.Stop();
        }

        private IEnumerator TypeLine(Text target, string line, float perChar)
        {
            target.text = "";
            for (int i = 1; i <= line.Length && !skipRequested; i++)
            {
                target.text = line.Substring(0, i);
                for (float t = 0f; t < perChar && !skipRequested; t += Time.unscaledDeltaTime) { Tick(); yield return null; }
            }
            target.text = line;
        }

        private IEnumerator Notify(CanvasGroup card, float holdSeconds)
        {
            if (skipRequested) yield break;
            Case01AudioSynth.Instance?.PlayPopupSpawn();
            var rt = (RectTransform)card.transform;
            Vector2 end = rt.anchoredPosition, start = end + new Vector2(0f, 40f);
            for (float t = 0f; t < 0.15f && !skipRequested; t += Time.unscaledDeltaTime)
            {
                float k = t / 0.15f;
                card.alpha = k;
                rt.anchoredPosition = Vector2.Lerp(start, end, k);
                Tick();
                yield return null;
            }
            card.alpha = 1f; rt.anchoredPosition = end;
            yield return Hold(holdSeconds);
        }

        private static bool SkipPressed()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            return kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame);
        }

        private void Finish()
        {
            if (finished) return;
            finished = true;
            IsPlaying = false;
            var callback = onFinished;
            onFinished = null;
            Destroy(gameObject);
            callback?.Invoke();
        }

        private void OnDestroy()
        {
            IsPlaying = false;
            foreach (var tex in createdTextures) if (tex != null) Destroy(tex);
            onFinished = null;
        }

        // ------------------------------------------------------------- Helpers

        private readonly List<Texture2D> createdTextures = new List<Texture2D>();
        private Sprite circleSprite;

        private Texture2D GradientTex(Color bottom, Color top)
        {
            var tex = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++) tex.SetPixel(0, y, Color.Lerp(bottom, top, y / 63f));
            tex.Apply();
            createdTextures.Add(tex);
            return tex;
        }

        private Sprite CircleSprite()
        {
            if (circleSprite != null) return circleSprite;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = x - n / 2f + 0.5f, dy = y - n / 2f + 0.5f;
                    float a = Mathf.Clamp01(n / 2f - Mathf.Sqrt(dx * dx + dy * dy));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();
            createdTextures.Add(tex);
            circleSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
            return circleSprite;
        }

        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }
        private static void Stretch(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; }
        private static void Place(RectTransform rt, Vector2 pos, Vector2 size) { rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = Vector2.zero; rt.anchoredPosition = pos; rt.sizeDelta = size; }
        private static Text NewText(string name, Transform parent, Font font, int size, Color color, TextAnchor anchor)
        {
            var rt = NewRect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.color = color; t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            t.raycastTarget = false;
            return t;
        }
    }
}
