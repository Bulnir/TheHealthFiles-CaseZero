using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HealthFiles
{
    /// <summary>
    /// "Day Arrival" screen shown at the start of every day: full-screen painted morning background (one per day),
    /// day badge, title, time + weather line and a START button. START fades to black, runs the day's callback
    /// (e.g. positions the camera for the walk-in) and then fades the black away.
    /// </summary>
    public class DayArrivalScreen : MonoBehaviour
    {
        private static readonly Color Wine = new Color(0.388f, 0.122f, 0.173f, 1f);
        private static readonly Color Gold = new Color(0.86f, 0.70f, 0.36f, 1f);
        private static readonly Color Cream = new Color(0.97f, 0.94f, 0.88f, 1f);

        private static readonly string[] WeekDays = { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday" };
        private static readonly string[] Weather = { "Light rain", "Sunny", "Cloudy", "Foggy", "Clear skies" };

        private Canvas canvas;
        private CanvasGroup contentGroup;
        private Image blackout;
        private RawImage background;
        private RectTransform backgroundRect;
        private AspectRatioFitter fitter;
        private Text badgeText;
        private Text titleText;
        private Text subText;
        private Text descText;

        /// <summary>
        /// One format for every arrival screen: the big title is the person of the day (or the day itself),
        /// the small line under it says what the day is about.
        /// </summary>
        private static readonly string[] DayTitles =
        {
            "Your First Day",
            "Alex Moretti",
            "Sofia Romano",
            "Daniel Conti",
            "Final Day Decision"
        };

        private static readonly string[] DayDescriptions =
        {
            "Orientation: the desk, the manual and your first checks",
            "The hidden letter: is VitaPulse really selling your data?",
            "The viral reel: two million views, and nobody asks who paid",
            "The false portal: a hospital approval that nobody gave",
            "The Case Zero report: what we can prove, live at noon"
        };
        private Text timeText;
        private Button startBtn;
        private bool started;
        private float kenBurns;

        public bool IsShowing => canvas != null && canvas.gameObject.activeSelf;

        public void Show(int day, string dayName, string headline, Action onStart)
        {
            if (canvas == null) Build();
            StopAllCoroutines();
            StartCoroutine(ShowRoutine(day, dayName, headline, onStart));
        }

        private IEnumerator ShowRoutine(int day, string dayName, string headline, Action onStart)
        {
            int d = Mathf.Clamp(day, 0, 4);
            Texture2D tex = Resources.Load<Texture2D>($"Backgrounds/day{d}_arrival");
            if (tex == null) tex = Resources.Load<Texture2D>("Backgrounds/day0_evening_exit");
            background.texture = tex;
            background.color = tex != null ? Color.white : new Color(0.12f, 0.14f, 0.18f, 1f);
            if (tex != null) fitter.aspectRatio = (float)tex.width / Mathf.Max(1, tex.height);

            badgeText.text = $"DAY {day}  ·  {(string.IsNullOrEmpty(dayName) ? WeekDays[d] : dayName).ToUpperInvariant()}";
            titleText.text = DayTitles[d];
            descText.text = DayDescriptions[d];
            subText.text = "Medora Health Authority  ·  Room 504";
            timeText.text = $"{WeekDays[d]}  ·  08:50  ·  {Weather[d]}";

            canvas.gameObject.SetActive(true);
            started = false;
            kenBurns = 0f;
            startBtn.interactable = false;
            contentGroup.alpha = 1f;   // the painted screen is fully opaque behind the black, so the 3D scene never shows through
            blackout.color = new Color(0f, 0f, 0f, 1f);
            blackout.raycastTarget = true;
            Case01AudioSynth.Instance?.PlayFocusBoost();

            // Fade in from black onto the arrival screen
            yield return Fade(1f, 0f, 0.8f, a => blackout.color = new Color(0f, 0f, 0f, a));
            blackout.raycastTarget = false;   // a transparent blackout must not swallow the START click
            startBtn.interactable = true;

            while (!started)
            {
                bool enter = false;
#if ENABLE_INPUT_SYSTEM
                if (Keyboard.current != null) enter = Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame;
#endif
                if (enter) OnStart();
                yield return null;
            }

            // Fade to black, run the day's start, then reveal the scene
            blackout.raycastTarget = true;
            yield return Fade(0f, 1f, 0.45f, a => blackout.color = new Color(0f, 0f, 0f, a));
            contentGroup.alpha = 0f;
            background.texture = null;
            onStart?.Invoke();
            yield return new WaitForSecondsRealtime(0.25f);
            yield return Fade(1f, 0f, 0.7f, a => blackout.color = new Color(0f, 0f, 0f, a));
            blackout.raycastTarget = false;
            canvas.gameObject.SetActive(false);
        }

        private static string TitleFromHeadline(string headline, int day)
        {
            if (string.IsNullOrEmpty(headline)) return day == 0 ? "Your First Day" : "A New Day";
            string h = headline;
            int colon = h.IndexOf(':');
            if (colon >= 0 && h.StartsWith("DAY")) h = h.Substring(colon + 1).Trim();
            if (h == h.ToUpperInvariant() && h.Length > 3)
            {
                // "YOUR FIRST DAY" -> "Your First Day"
                var words = h.ToLowerInvariant().Split(' ');
                for (int i = 0; i < words.Length; i++)
                    if (words[i].Length > 0) words[i] = char.ToUpperInvariant(words[i][0]) + words[i].Substring(1);
                h = string.Join(" ", words);
            }
            return h;
        }

        private void OnStart()
        {
            if (started || !startBtn.interactable) return;
            started = true;
            startBtn.interactable = false;
            SoundManager.Instance?.Play("ui_click", 0.6f);
        }

        private void Update()
        {
            if (!IsShowing || backgroundRect == null) return;
            kenBurns += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(kenBurns / 30f);
            float s = Mathf.Lerp(1.0f, 1.08f, u);
            backgroundRect.localScale = new Vector3(s, s, 1f);
            backgroundRect.anchoredPosition = new Vector2(Mathf.Lerp(0f, -24f, u), Mathf.Lerp(0f, 8f, u));
        }

        private static IEnumerator Fade(float from, float to, float dur, Action<float> apply)
        {
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                apply(Mathf.Lerp(from, to, Mathf.Clamp01(t / dur)));
                yield return null;
            }
            apply(to);
        }

        // =========================================================================
        // UI
        // =========================================================================

        private void Build()
        {
            Font fallback = Case01Palette.LoadCrispFont();
            Font ui = LoadFont(new[] { "Segoe UI", "Calibri", "Arial" }, 16, fallback);
            Font heading = LoadFont(new[] { "Georgia", "Cambria", "Times New Roman" }, 22, ui);

            GameObject cGo = new GameObject("DayArrivalCanvas");
            cGo.transform.SetParent(transform, false);
            canvas = cGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 48;
            CanvasScaler scaler = cGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            cGo.AddComponent<GraphicRaycaster>();
            RectTransform root = cGo.GetComponent<RectTransform>();

            GameObject contentGo = new GameObject("Content");
            contentGo.transform.SetParent(root, false);
            RectTransform content = contentGo.AddComponent<RectTransform>();
            Fill(content);
            contentGroup = contentGo.AddComponent<CanvasGroup>();

            GameObject mask = new GameObject("BgMask");
            mask.transform.SetParent(content, false);
            RectTransform mRt = mask.AddComponent<RectTransform>();
            Fill(mRt);
            mask.AddComponent<RectMask2D>();
            Image bgBase = mask.AddComponent<Image>();
            bgBase.color = new Color(0.05f, 0.05f, 0.07f, 1f);
            GameObject bg = new GameObject("Background");
            bg.transform.SetParent(mRt, false);
            backgroundRect = bg.AddComponent<RectTransform>();
            Fill(backgroundRect);
            background = bg.AddComponent<RawImage>();
            background.raycastTarget = false;
            fitter = bg.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = 16f / 9f;

            // Left-to-right darkening so the text panel reads well
            GameObject grad = new GameObject("Gradient");
            grad.transform.SetParent(content, false);
            RectTransform gRt = grad.AddComponent<RectTransform>();
            Fill(gRt);
            RawImage gImg = grad.AddComponent<RawImage>();
            gImg.texture = BuildGradient();
            gImg.raycastTarget = false;

            // Text block (bottom-left)
            badgeText = MakeText(content, ui, 18, FontStyle.Bold, Gold, TextAnchor.LowerLeft);
            Place(badgeText.rectTransform, new Vector2(0f, 0f), new Vector2(0.6f, 0f), new Vector2(120f, 372f), new Vector2(0f, 402f));
            titleText = MakeText(content, heading, 72, FontStyle.Bold, Cream, TextAnchor.LowerLeft);
            Place(titleText.rectTransform, new Vector2(0f, 0f), new Vector2(0.7f, 0f), new Vector2(116f, 278f), new Vector2(0f, 372f));
            Shadow ts = titleText.gameObject.AddComponent<Shadow>();
            ts.effectColor = new Color(0f, 0f, 0f, 0.6f); ts.effectDistance = new Vector2(2f, -3f);
            // Small line under the name: what the day is about (same format every day)
            descText = MakeText(content, heading, 24, FontStyle.Italic, Gold, TextAnchor.UpperLeft);
            Place(descText.rectTransform, new Vector2(0f, 0f), new Vector2(0.7f, 0f), new Vector2(120f, 236f), new Vector2(0f, 272f));
            Shadow dsh = descText.gameObject.AddComponent<Shadow>();
            dsh.effectColor = new Color(0f, 0f, 0f, 0.6f); dsh.effectDistance = new Vector2(1f, -2f);
            subText = MakeText(content, ui, 20, FontStyle.Normal, new Color(0.90f, 0.88f, 0.84f, 1f), TextAnchor.UpperLeft);
            Place(subText.rectTransform, new Vector2(0f, 0f), new Vector2(0.6f, 0f), new Vector2(120f, 196f), new Vector2(0f, 228f));

            GameObject rule = new GameObject("Rule");
            rule.transform.SetParent(content, false);
            RectTransform rRt = rule.AddComponent<RectTransform>();
            Place(rRt, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(120f, 182f), new Vector2(300f, 184f));
            rule.AddComponent<Image>().color = Gold;

            timeText = MakeText(content, ui, 18, FontStyle.Italic, new Color(0.86f, 0.84f, 0.80f, 1f), TextAnchor.UpperLeft);
            Place(timeText.rectTransform, new Vector2(0f, 0f), new Vector2(0.6f, 0f), new Vector2(120f, 140f), new Vector2(0f, 172f));

            // START button (bottom-right)
            GameObject b = new GameObject("StartButton");
            b.transform.SetParent(content, false);
            RectTransform bRt = b.AddComponent<RectTransform>();
            Place(bRt, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-380f, 110f), new Vector2(-120f, 182f));
            Image bImg = b.AddComponent<Image>();
            Sprite rounded = Case01IconLibrary.CrispCardSprite;
            if (rounded != null) { bImg.sprite = rounded; bImg.type = Image.Type.Sliced; }
            bImg.color = Wine;
            Outline bOl = b.AddComponent<Outline>();
            bOl.effectColor = Gold; bOl.effectDistance = new Vector2(2f, -2f);
            startBtn = b.AddComponent<Button>();
            startBtn.targetGraphic = bImg;
            startBtn.onClick.AddListener(OnStart);
            b.AddComponent<UIHoverFX>().Configure(1.04f);
            Text bTxt = MakeText(bRt, heading, 28, FontStyle.Bold, Cream, TextAnchor.MiddleCenter);
            bTxt.text = "START";
            Fill(bTxt.rectTransform);

            GameObject black = new GameObject("Blackout");
            black.transform.SetParent(root, false);
            RectTransform blRt = black.AddComponent<RectTransform>();
            Fill(blRt);
            blackout = black.AddComponent<Image>();
            blackout.color = Color.black;
            blackout.raycastTarget = false;

            cGo.SetActive(false);
        }

        private static Texture2D BuildGradient()
        {
            const int w = 64, h = 32;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float fx = x / (float)(w - 1), fy = y / (float)(h - 1);
                    float a = Mathf.Clamp01(0.78f * Mathf.Pow(1f - fx, 1.4f) + 0.55f * Mathf.Pow(1f - fy, 2.2f)) * 0.85f;
                    px[y * w + x] = new Color(0.03f, 0.02f, 0.04f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Font LoadFont(string[] names, int size, Font fallback)
        {
            try
            {
                Font f = Font.CreateDynamicFontFromOSFont(names, size);
                if (f != null) return f;
            }
            catch { }
            return fallback;
        }

        private static void Fill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        private static void Place(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 offMin, Vector2 offMax)
        {
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = offMin; rt.offsetMax = offMax;
        }

        private static Text MakeText(RectTransform parent, Font font, int size, FontStyle style, Color col, TextAnchor align)
        {
            GameObject g = new GameObject("Text");
            g.transform.SetParent(parent, false);
            g.AddComponent<RectTransform>();
            Text t = g.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.fontStyle = style; t.color = col; t.alignment = align;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }
    }
}
