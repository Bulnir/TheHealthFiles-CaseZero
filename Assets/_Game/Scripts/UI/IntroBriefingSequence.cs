using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles
{
    /// <summary>
    /// Cold open shown once after "START INVESTIGATION" (~24 s, skippable with Space / Enter / Esc / SKIP).
    /// Everything is drawn in code, with no generated images or voice-over:
    ///   1. Medora at night: a city skyline, one window still lit on the 5th floor of the Health Authority.
    ///   2. A phone on a desk: a VitaPulse ad, a panicked forwarded chain message, then a text from Director Ferretti.
    ///   3. Title card: THE HEALTH FILES, then the CASE ZERO stamp.
    /// Public API (Play / IsPlaying) is unchanged, so MainMenuOverlay and the HUD need no changes.
    /// </summary>
    public class IntroBriefingSequence : MonoBehaviour
    {
        private static readonly Color Burgundy = new Color(0.388f, 0.122f, 0.173f, 1f);
        private static readonly Color Cream = new Color(0.95f, 0.92f, 0.86f, 1f);
        private static readonly Color Gold = new Color(0.91f, 0.79f, 0.52f, 1f);
        private static readonly Color WindowLit = new Color(1f, 0.82f, 0.45f, 1f);

        public static bool IsPlaying { get; private set; }

        private Action onFinished;
        private bool skipRequested, finished;
        private CanvasGroup rootGroup;
        private Font serif, mono, body;

        // Shot groups
        private CanvasGroup cityGroup, phoneGroup, titleGroup;
        private Text cityCaption, cityClock;
        private Image focusWindow;
        private Image[] cityWindows;
        private RectTransform phoneRect, chatContent;
        private Text phoneClock;
        private Text titleMain, titleSub;
        private RectTransform stampRect;
        private Image progressFill;

        private const float TotalSeconds = 28f;
        private float elapsed;

        public static void Play(Action finishedCallback)
        {
            var go = new GameObject("IntroBriefingSequence");
            var seq = go.AddComponent<IntroBriefingSequence>();
            seq.onFinished = finishedCallback;
        }

        private void Awake()
        {
            IsPlaying = true;
            BuildUi();
            StartCoroutine(RunSequence());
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
            BuildSubtitles();

            // Progress line + skip button (bottom)
            var track = NewRect("ProgressTrack", transform); track.anchorMin = track.anchorMax = Vector2.zero; track.pivot = Vector2.zero;
            track.anchoredPosition = new Vector2(120f, 56f); track.sizeDelta = new Vector2(420f, 3f);
            track.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.14f);
            var fill = NewRect("Fill", track); Stretch(fill);
            progressFill = fill.gameObject.AddComponent<Image>(); progressFill.color = Gold;
            progressFill.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.zero);
            progressFill.type = Image.Type.Filled; progressFill.fillMethod = Image.FillMethod.Horizontal; progressFill.fillAmount = 0f;

            var skip = NewRect("SkipButton", transform); skip.anchorMin = skip.anchorMax = new Vector2(1f, 0f); skip.pivot = new Vector2(1f, 0f);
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

            // Sky gradient
            var sky = NewRect("Sky", root); Stretch(sky);
            var skyImg = sky.gameObject.AddComponent<RawImage>();
            skyImg.texture = GradientTex(new Color(0.02f, 0.03f, 0.07f), new Color(0.10f, 0.08f, 0.16f));

            // Moon
            var moon = NewRect("Moon", root); moon.anchorMin = moon.anchorMax = new Vector2(0.82f, 0.82f); moon.sizeDelta = new Vector2(70f, 70f);
            var moonImg = moon.gameObject.AddComponent<Image>(); moonImg.color = new Color(0.92f, 0.90f, 0.82f, 0.85f);
            moonImg.sprite = CircleSprite();

            var rnd = new System.Random(504);
            var windows = new System.Collections.Generic.List<Image>();

            // Back row (darker, smaller) and front row of buildings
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

                    // Windows grid
                    float cols = Mathf.Floor((w - 20f) / 30f), rows = Mathf.Floor((h - 40f) / 44f);
                    for (int r = 0; r < rows; r++)
                        for (int c = 0; c < cols; c++)
                        {
                            bool lit = rnd.NextDouble() < (layer == 0 ? 0.10 : 0.16);
                            if (isAuthority) lit = false;
                            if (!lit && !(isAuthority && r == 4 && c == 2)) continue;
                            var win = NewRect("Win", b); win.anchorMin = win.anchorMax = Vector2.zero; win.pivot = Vector2.zero;
                            win.anchoredPosition = new Vector2(14f + c * 30f, 24f + r * 44f); win.sizeDelta = new Vector2(16f, 24f);
                            var wi = win.gameObject.AddComponent<Image>();
                            if (isAuthority) { wi.color = new Color(WindowLit.r, WindowLit.g, WindowLit.b, 0f); focusWindow = wi; }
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

            // Caption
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

            // Dark desk surface with lamp light
            var desk = NewRect("Desk", root); Stretch(desk);
            desk.gameObject.AddComponent<RawImage>().texture = GradientTex(new Color(0.10f, 0.07f, 0.05f), new Color(0.03f, 0.025f, 0.03f));

            phoneRect = NewRect("Phone", root);
            phoneRect.anchorMin = phoneRect.anchorMax = new Vector2(0.5f, 0.5f);
            phoneRect.sizeDelta = new Vector2(440f, 860f);
            phoneRect.anchoredPosition = new Vector2(0f, -1100f);
            phoneRect.localEulerAngles = new Vector3(0f, 0f, -4f);
            var bodyImg = phoneRect.gameObject.AddComponent<Image>(); bodyImg.color = new Color(0.06f, 0.06f, 0.07f, 1f);
            var ol = phoneRect.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0.55f, 0.56f, 0.60f, 0.8f); ol.effectDistance = new Vector2(3f, -3f);

            var screen = NewRect("Screen", phoneRect); Stretch(screen); screen.offsetMin = new Vector2(16f, 18f); screen.offsetMax = new Vector2(-16f, -18f);
            screen.gameObject.AddComponent<Image>().color = new Color(0.09f, 0.10f, 0.13f, 1f);
            screen.gameObject.AddComponent<RectMask2D>();

            var notch = NewRect("Notch", screen); notch.anchorMin = notch.anchorMax = new Vector2(0.5f, 1f); notch.pivot = new Vector2(0.5f, 1f);
            notch.sizeDelta = new Vector2(120f, 26f); notch.anchoredPosition = Vector2.zero;
            notch.gameObject.AddComponent<Image>().color = new Color(0.03f, 0.03f, 0.035f, 1f);

            phoneClock = NewText("LockClock", screen, body, 96, new Color(1f, 1f, 1f, 0.92f), TextAnchor.UpperCenter);
            var pc = phoneClock.rectTransform; pc.anchorMin = new Vector2(0f, 1f); pc.anchorMax = new Vector2(1f, 1f); pc.pivot = new Vector2(0.5f, 1f);
            pc.anchoredPosition = new Vector2(0f, -60f); pc.sizeDelta = new Vector2(0f, 120f);
            phoneClock.text = "23:47";
            var date = NewText("LockDate", screen, body, 22, new Color(1f, 1f, 1f, 0.7f), TextAnchor.UpperCenter);
            var dr = date.rectTransform; dr.anchorMin = new Vector2(0f, 1f); dr.anchorMax = new Vector2(1f, 1f); dr.pivot = new Vector2(0.5f, 1f);
            dr.anchoredPosition = new Vector2(0f, -180f); dr.sizeDelta = new Vector2(0f, 30f);
            date.text = "Sunday night";

            chatContent = NewRect("Notifications", screen);
            chatContent.anchorMin = new Vector2(0f, 1f); chatContent.anchorMax = new Vector2(1f, 1f); chatContent.pivot = new Vector2(0.5f, 1f);
            chatContent.anchoredPosition = new Vector2(0f, -232f); chatContent.sizeDelta = new Vector2(0f, 560f);
        }

        private float nextNotificationY;

        private CanvasGroup AddNotification(string app, string sender, string text, Color accent)
        {
            var card = NewRect("Notif", chatContent);
            card.anchorMin = new Vector2(0f, 1f); card.anchorMax = new Vector2(1f, 1f); card.pivot = new Vector2(0.5f, 1f);
            card.offsetMin = new Vector2(14f, 0f); card.offsetMax = new Vector2(-14f, 0f);
            card.sizeDelta = new Vector2(-28f, 172f);
            card.anchoredPosition = new Vector2(0f, -nextNotificationY);
            nextNotificationY += 182f;
            card.gameObject.AddComponent<Image>().color = new Color(0.20f, 0.21f, 0.25f, 0.96f);
            var cg = card.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0f;

            var stripe = NewRect("Accent", card); stripe.anchorMin = Vector2.zero; stripe.anchorMax = new Vector2(0f, 1f); stripe.pivot = new Vector2(0f, 0.5f);
            stripe.sizeDelta = new Vector2(6f, 0f); stripe.anchoredPosition = Vector2.zero;
            stripe.gameObject.AddComponent<Image>().color = accent;

            var head = NewText("App", card, body, 16, new Color(1f, 1f, 1f, 0.6f), TextAnchor.UpperLeft);
            var hr = head.rectTransform; hr.anchorMin = new Vector2(0f, 1f); hr.anchorMax = new Vector2(1f, 1f); hr.pivot = new Vector2(0f, 1f);
            hr.offsetMin = new Vector2(22f, -34f); hr.offsetMax = new Vector2(-14f, -10f);
            head.text = app.ToUpperInvariant() + "  ·  now";

            var from = NewText("From", card, body, 20, Color.white, TextAnchor.UpperLeft);
            var fr = from.rectTransform; fr.anchorMin = new Vector2(0f, 1f); fr.anchorMax = new Vector2(1f, 1f); fr.pivot = new Vector2(0f, 1f);
            fr.offsetMin = new Vector2(22f, -64f); fr.offsetMax = new Vector2(-14f, -36f);
            from.fontStyle = FontStyle.Bold; from.text = sender;

            var msg = NewText("Msg", card, body, 18, new Color(1f, 1f, 1f, 0.88f), TextAnchor.UpperLeft);
            var mr = msg.rectTransform; mr.anchorMin = Vector2.zero; mr.anchorMax = Vector2.one;
            mr.offsetMin = new Vector2(22f, 10f); mr.offsetMax = new Vector2(-14f, -66f);
            msg.text = text;
            return cg;
        }

        private void BuildTitle()
        {
            var root = NewRect("Title", transform); Stretch(root);
            titleGroup = root.gameObject.AddComponent<CanvasGroup>(); titleGroup.alpha = 0f;
            root.gameObject.AddComponent<Image>().color = new Color(0.03f, 0.025f, 0.03f, 1f);

            titleMain = NewText("Main", root, serif, 110, Cream, TextAnchor.MiddleCenter);
            var tm = titleMain.rectTransform; tm.anchorMin = tm.anchorMax = new Vector2(0.5f, 0.5f); tm.sizeDelta = new Vector2(1700f, 160f); tm.anchoredPosition = new Vector2(0f, 70f);
            titleMain.fontStyle = FontStyle.Bold; titleMain.text = "THE HEALTH FILES";

            titleSub = NewText("Sub", root, mono, 24, Gold, TextAnchor.MiddleCenter);
            var ts = titleSub.rectTransform; ts.anchorMin = ts.anchorMax = new Vector2(0.5f, 0.5f); ts.sizeDelta = new Vector2(1500f, 40f); ts.anchoredPosition = new Vector2(0f, -20f);
            titleSub.text = "MEDORA DIGITAL HEALTH AUTHORITY  ·  INVESTIGATION OFFICE  ·  ROOM 504";

            stampRect = NewRect("Stamp", root); stampRect.anchorMin = stampRect.anchorMax = new Vector2(0.5f, 0.5f);
            stampRect.sizeDelta = new Vector2(460f, 110f); stampRect.anchoredPosition = new Vector2(0f, -150f);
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
            st.fontStyle = FontStyle.Bold; st.text = "CASE ZERO";
            stampRect.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------ Sequence

        private IEnumerator RunSequence()
        {
            yield return Fade(rootGroup, 0f, 1f, 0.3f);

            // the narrator (the original voice of the game) tells the opening, straight through, ~28 s.
            // SHOT 1 — the city at night
            StartCoroutine(TypeLine(cityClock, "MEDORA  ·  SUNDAY  ·  23:47", 0.02f));
            yield return Fade(cityGroup, 0f, 1f, 0.6f);
            yield return Say("Intro/narration_1", "Medora, 2026. Health advice now spreads faster than any virus.", cityCaption, 0.1f);
            yield return Say("Intro/narration_2", "A new app called VitaPulse promises perfect health... and a million people are about to trust it.", cityCaption, 0.1f);
            // The last light on the 5th floor of the Health Authority switches on.
            if (!skipRequested && focusWindow != null) Case01AudioSynth.Instance?.PlayVerifyTick();
            StartCoroutine(LightTheWindow());
            yield return Say("Intro/narration_6", "Tonight, the rumours started. And someone on the fifth floor is still awake.", cityCaption, 0.1f);
            cityCaption.text = "";
            yield return Fade(cityGroup, 1f, 0f, 0.45f);

            // SHOT 2 — the phone: the messages pop in while the narrator keeps talking
            phoneGroup.alpha = 1f;
            yield return Slide(phoneRect, new Vector2(0f, -1100f), new Vector2(0f, -20f), 0.55f);
            StartCoroutine(PhoneMessages());
            yield return Say("Intro/narration_3", "You've just joined the Digital Health Investigation Office. Room 504.", subtitleText, 0.2f);
            yield return Hold(0.5f);
            yield return Fade(phoneGroup, 1f, 0f, 0.45f);

            // SHOT 3 — the title
            yield return Fade(titleGroup, 0f, 1f, 0.5f);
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
            yield return Say("Intro/narration_5", "Director Ferretti is waiting. Your first case starts now.", subtitleText, 0.2f);
            subtitleBand.SetActive(false);

            // Fade to black (not to transparent): the Day Arrival screen takes over from a black frame.
            var blackGo = new GameObject("FadeToBlack", typeof(RectTransform), typeof(Image));
            blackGo.transform.SetParent(transform, false);
            var blackRt = (RectTransform)blackGo.transform; Stretch(blackRt);
            var blackImg = blackGo.GetComponent<Image>(); blackImg.raycastTarget = false;
            for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime)
            {
                blackImg.color = new Color(0f, 0f, 0f, t / 0.6f);
                yield return null;
            }
            blackImg.color = Color.black;
            Finish();
        }

        // ------------------------------------------------------------ narrator + subtitles

        private AudioSource narrator;
        private Text subtitleText;
        private GameObject subtitleBand;

        private void BuildSubtitles()
        {
            var band = NewRect("SubtitleBand", transform);
            band.anchorMin = band.anchorMax = new Vector2(0.5f, 0f); band.pivot = new Vector2(0.5f, 0f);
            band.anchoredPosition = new Vector2(0f, 120f); band.sizeDelta = new Vector2(1500f, 92f);
            band.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.62f);
            subtitleText = NewText("Subtitle", band, serif, 32, Cream, TextAnchor.MiddleCenter);
            Stretch(subtitleText.rectTransform);
            subtitleText.rectTransform.offsetMin = new Vector2(30f, 6f); subtitleText.rectTransform.offsetMax = new Vector2(-30f, -6f);
            subtitleBand = band.gameObject;
            subtitleBand.SetActive(false);
            narrator = gameObject.AddComponent<AudioSource>();
            narrator.playOnAwake = false;
            narrator.spatialBlend = 0f;
        }

        /// <summary>Plays a narrator clip and shows its line (in the city caption, or in the subtitle band).</summary>
        private IEnumerator Say(string clipPath, string line, Text target, float tail = 0.45f)
        {
            if (skipRequested) yield break;
            if (target == subtitleText) subtitleBand.SetActive(true);
            target.text = line;
            AudioClip clip = Resources.Load<AudioClip>(clipPath);
            float length = clip != null ? clip.length + tail : Mathf.Max(2.5f, line.Length * 0.06f);
            if (clip != null && (SoundManager.Instance == null || !SoundManager.Instance.IsMuted))
            {
                narrator.volume = GameSettings.Sfx;
                narrator.clip = clip;
                narrator.Play();
            }
            for (float t = 0f; t < length && !skipRequested; t += Time.unscaledDeltaTime) { Tick(); yield return null; }
            if (skipRequested && narrator != null) narrator.Stop();
        }

        private IEnumerator PhoneMessages()
        {
            var n1 = AddNotification("VitaPulse", "VitaPulse Band", "Sleep perfectly from tonight. Join 1,000,000 happy users. Code SAFE20 for 20% off!", new Color(0.30f, 0.75f, 0.60f, 1f));
            yield return Notify(n1, 0.9f);
            var n2 = AddNotification("Messages", "Family chat (Forwarded many times)", "URGENT!! VitaPulse SELLS your sleep data to insurers!!! Send to everyone you love", new Color(0.85f, 0.35f, 0.30f, 1f));
            yield return Notify(n2, 0.9f);
            var n3 = AddNotification("Messages", "E. Ferretti · MDHA", "Welcome to the team. Room 504, 9:00 tomorrow. Before you trust anything: check who said it, and what proof they have.", Gold);
            yield return Notify(n3, 0.2f);
        }

        private IEnumerator LightTheWindow()
        {
            for (float t = 0f; t < 1.2f && focusWindow != null; t += Time.unscaledDeltaTime)
            {
                var c = focusWindow.color; c.a = Mathf.Clamp01(t / 1.2f); focusWindow.color = c;
                yield return null;
            }
        }

        private void Tick()
        {
            if (SkipPressed()) skipRequested = true;
            elapsed += Time.unscaledDeltaTime;
            if (progressFill != null) progressFill.fillAmount = Mathf.Clamp01(elapsed / TotalSeconds);

            // Gentle flicker of a few city windows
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

        private IEnumerator TypeLine(Text target, string line, float perChar, bool lightWindow = false)
        {
            target.text = "";
            for (int i = 1; i <= line.Length && !skipRequested; i++)
            {
                target.text = line.Substring(0, i);
                if (lightWindow && focusWindow != null)
                {
                    var c = focusWindow.color; c.a = Mathf.Clamp01(i / 12f); focusWindow.color = c;
                }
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
            for (float t = 0f; t < 0.3f && !skipRequested; t += Time.unscaledDeltaTime)
            {
                float k = t / 0.3f;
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

        private readonly System.Collections.Generic.List<Texture2D> createdTextures = new System.Collections.Generic.List<Texture2D>();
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
            t.raycastTarget = false;
            return t;
        }
    }
}
