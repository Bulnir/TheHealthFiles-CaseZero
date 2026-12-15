using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles
{
    /// <summary>
    /// a flat TV hanging from the ceiling in Room 504, above the glass wall, facing the desk.
    /// Off most of the week; on Day 4 it carries Medora Live: a slideshow of news pictures with a slow
    /// Ken Burns move, a LIVE bug, a lower-third headline and a running ticker. The camera turns to it.
    /// </summary>
    public class OfficeTV : MonoBehaviour
    {
        public static OfficeTV Instance { get; private set; }

        private static readonly Vector3 TvPosition = new Vector3(0.95f, 2.42f, 3.30f);
        private static readonly Vector3 ViewPosition = new Vector3(0.15f, 1.50f, 0.75f);
        private const float ScreenW = 1.20f, ScreenH = 0.675f;
        private const float PxW = 960f, PxH = 540f;

        private Transform root;
        private GameObject screenOn;
        private RawImage slideA;
        private RawImage slideB;
        private Text headline;
        private Text subline;
        private Text ticker;
        private Text clock;
        private RectTransform tickerRt;
        private Image offGlass;
        private Coroutine routine;
        private Texture2D[] slides = new Texture2D[0];
        private Font font;

        public bool IsOn => screenOn != null && screenOn.activeSelf;

        public static OfficeTV EnsureExists()
        {
            if (Instance != null) return Instance;
            if (OfficeWorldEnricher.Instance == null) return null; // no Room 504 (test scenes)
            GameObject go = new GameObject("OfficeTV");
            return go.AddComponent<OfficeTV>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            try { font = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial" }, 32); } catch { }
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Build();
            RegisterViewpoint();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // ------------------------------------------------------------------ public

        /// <summary>
        /// Turns the TV on and plays a broadcast: the camera turns to the TV, pictures change every few seconds,
        /// the ticker runs. onDone runs after `seconds` (the TV keeps playing until TurnOff).
        /// </summary>
        public void PlayBroadcast(string head, string sub, string tickerLine, string[] imageKeys, float seconds, Action onDone)
        {
            LoadSlides(imageKeys);
            headline.text = head;
            subline.text = sub;
            ticker.text = tickerLine + "     ·     " + tickerLine;
            screenOn.SetActive(true);
            offGlass.color = new Color(0f, 0f, 0f, 0f);
            CameraViewpointController.Instance?.MoveToViewpoint("TV");
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(BroadcastRoutine(seconds, onDone));
        }

        public void TurnOff()
        {
            if (routine != null) StopCoroutine(routine);
            routine = null;
            screenOn.SetActive(false);
            offGlass.color = new Color(0.02f, 0.02f, 0.03f, 1f);
            if (voice != null) voice.Stop();
            if (subtitleRoot != null) subtitleRoot.SetActive(false);
        }

        // ------------------------------------------------------------------ playback

        private void LoadSlides(string[] keys)
        {
            var list = new System.Collections.Generic.List<Texture2D>();
            if (keys != null)
                foreach (string k in keys)
                {
                    Texture2D t = Resources.Load<Texture2D>("News/" + k);
                    if (t != null) list.Add(t);
                }
            slides = list.ToArray();
        }

        private IEnumerator BroadcastRoutine(float seconds, Action onDone)
        {
            SoundManager.Instance?.Play("objection_sting", 0.35f);
            float elapsed = 0f;
            int index = 0;
            float slideTime = 0f;
            const float SlideSeconds = 3.2f;
            ShowSlide(slideA, index);
            slideB.color = new Color(1f, 1f, 1f, 0f);
            bool doneCalled = false;
            float tickerX = 0f;
            while (true)
            {
                float dt = Time.unscaledDeltaTime;
                elapsed += dt;
                slideTime += dt;

                // Ken Burns: slow zoom and drift on the visible picture
                float k = slideTime / SlideSeconds;
                slideA.rectTransform.localScale = Vector3.one * (1.04f + 0.10f * k);
                slideA.rectTransform.anchoredPosition = new Vector2((index % 2 == 0 ? -1f : 1f) * 18f * k, 6f * k);

                if (slideTime >= SlideSeconds && slides.Length > 1)
                {
                    // Cross-fade to the next picture
                    index = (index + 1) % slides.Length;
                    ShowSlide(slideB, index);
                    slideB.color = new Color(1f, 1f, 1f, 0f);
                    slideB.transform.SetSiblingIndex(2); // the new picture fades in above the old one
                    float f = 0f;
                    while (f < 0.6f)
                    {
                        f += Time.unscaledDeltaTime;
                        slideB.color = new Color(1f, 1f, 1f, f / 0.6f);
                        yield return null;
                    }
                    RawImage tmp = slideA; slideA = slideB; slideB = tmp;
                    slideB.color = new Color(1f, 1f, 1f, 0f);
                    slideTime = 0f;
                }

                tickerX -= dt * 90f;
                float w = ticker.preferredWidth * 0.5f;
                if (w > 10f && -tickerX > w) tickerX += w;
                tickerRt.anchoredPosition = new Vector2(tickerX, 0f);
                clock.text = DateTime.Now.ToString("HH:mm");

                if (!doneCalled && elapsed >= seconds)
                {
                    doneCalled = true;
                    onDone?.Invoke();
                }
                yield return null;
            }
        }

        private void ShowSlide(RawImage img, int index)
        {
            if (slides.Length == 0)
            {
                img.texture = null;
                img.color = new Color(0.10f, 0.16f, 0.30f, 1f);
                return;
            }
            img.texture = slides[index % slides.Length];
            img.color = Color.white;
            img.rectTransform.localScale = Vector3.one * 1.04f;
            img.rectTransform.anchoredPosition = Vector2.zero;
        }

        // ------------------------------------------------------------------ build

        private void RegisterViewpoint()
        {
            GameObject vp = new GameObject("VP_TV");
            vp.transform.SetParent(transform, false);
            vp.transform.position = ViewPosition;
            vp.transform.rotation = Quaternion.LookRotation(TvPosition - ViewPosition);
            CameraViewpoint cv = vp.AddComponent<CameraViewpoint>();
            cv.viewpointId = "TV";
            cv.displayName = "TV";
            CameraViewpointController.Instance?.RegisterViewpoint(cv);

            // close-up, the screen fills the view (watching the bulletin)
            Vector3 normal = Quaternion.Euler(8f, 180f, 0f) * Vector3.forward; // the screen faces the desk, tilted down
            Vector3 zoomPos = TvPosition + normal * 0.95f;
            GameObject zp = new GameObject("VP_TVZoom");
            zp.transform.SetParent(transform, false);
            zp.transform.position = zoomPos;
            zp.transform.rotation = Quaternion.LookRotation(TvPosition - zoomPos);
            CameraViewpoint cz = zp.AddComponent<CameraViewpoint>();
            cz.viewpointId = "TVZoom";
            cz.displayName = "TV";
            CameraViewpointController.Instance?.RegisterViewpoint(cz);
        }

        // ------------------------------------------------------------------ news bulletin with voice-over

        public struct Segment
        {
            public string Image;     // Resources/News/<key>
            public string Head;      // lower-third headline
            public string Sub;       // lower-third second line
            public string Voice;     // Resources path of the anchor's clip (or null)
            public string Subtitle;  // what the anchor says (shown at the bottom of the screen)
            public float MinSeconds;
        }

        private AudioSource voice;
        private Text subtitleText;
        private GameObject subtitleRoot;

        /// <summary>
        /// The camera zooms into the TV and Medora Live plays: one picture, headline and spoken line per segment,
        /// with subtitles. onDone runs after the last segment (the TV keeps its last picture until TurnOff).
        /// </summary>
        public void PlayBulletin(Segment[] segments, string tickerLine, Action onDone)
        {
            var keys = new System.Collections.Generic.List<string>();
            foreach (Segment s in segments) keys.Add(s.Image);
            LoadSlides(keys.ToArray());
            ticker.text = tickerLine + "     ·     " + tickerLine;
            screenOn.SetActive(true);
            offGlass.color = new Color(0f, 0f, 0f, 0f);
            slideB.color = new Color(1f, 1f, 1f, 0f);
            EnsureSubtitles();
            if (voice == null)
            {
                voice = gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = 0f;
            }
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(BulletinRoutine(segments, onDone));
        }

        private IEnumerator BulletinRoutine(Segment[] segments, Action onDone)
        {
            CameraViewpointController cam = CameraViewpointController.Instance;
            cam?.MoveToViewpoint("TV");
            yield return new WaitForSecondsRealtime(1.2f);
            cam?.MoveToViewpoint("TVZoom");
            SoundManager.Instance?.Play("objection_sting", 0.3f);
            yield return new WaitForSecondsRealtime(1.0f);

            float tickerX = 0f;
            for (int i = 0; i < segments.Length; i++)
            {
                Segment s = segments[i];
                headline.text = s.Head;
                subline.text = s.Sub;
                ShowSlide(slideA, i);
                AudioClip clip = string.IsNullOrEmpty(s.Voice) ? null : Resources.Load<AudioClip>(s.Voice);
                float length = Mathf.Max(s.MinSeconds, clip != null ? clip.length + 0.3f : 4.0f);
                if (clip != null && (SoundManager.Instance == null || !SoundManager.Instance.IsMuted))
                {
                    voice.volume = GameSettings.Sfx;
                    voice.clip = clip;
                    voice.Play();
                }
                subtitleRoot.SetActive(!string.IsNullOrEmpty(s.Subtitle));
                subtitleText.text = s.Subtitle;

                float t = 0f;
                while (t < length)
                {
                    float dt = Time.unscaledDeltaTime;
                    t += dt;
                    float k = t / length;
                    slideA.rectTransform.localScale = Vector3.one * (1.04f + 0.10f * k);
                    slideA.rectTransform.anchoredPosition = new Vector2((i % 2 == 0 ? -1f : 1f) * 18f * k, 6f * k);
                    tickerX -= dt * 90f;
                    float w = ticker.preferredWidth * 0.5f;
                    if (w > 10f && -tickerX > w) tickerX += w;
                    tickerRt.anchoredPosition = new Vector2(tickerX, 0f);
                    clock.text = DateTime.Now.ToString("HH:mm");
                    yield return null;
                }
            }
            subtitleRoot.SetActive(false);
            if (voice != null) voice.Stop();
            routine = null;
            onDone?.Invoke();
        }

        private void EnsureSubtitles()
        {
            if (subtitleRoot != null) return;
            GameObject cgo = new GameObject("TVSubtitles");
            cgo.transform.SetParent(transform, false);
            Canvas c = cgo.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 60;
            CanvasScaler sc = cgo.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920f, 1080f);
            sc.matchWidthOrHeight = 0.5f;
            Image band = Panel(cgo.transform, "Band", new Color(0f, 0f, 0f, 0.62f));
            Place(band.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(1400f, 96f));
            subtitleText = Label(band.transform, "", 30, Color.white, TextAnchor.MiddleCenter);
            subtitleText.rectTransform.offsetMin = new Vector2(30f, 6f);
            subtitleText.rectTransform.offsetMax = new Vector2(-30f, -6f);
            subtitleText.resizeTextForBestFit = true;
            subtitleText.resizeTextMinSize = 20;
            subtitleText.resizeTextMaxSize = 30;
            subtitleRoot = cgo;
            subtitleRoot.SetActive(false);
        }

        private void Build()
        {
            root = new GameObject("TV").transform;
            root.SetParent(transform, false);
            root.position = TvPosition;
            root.rotation = Quaternion.Euler(8f, 180f, 0f); // tilted slightly down towards the desk

            Material dark = Mat(new Color(0.05f, 0.05f, 0.06f), 0.6f);
            Material metal = Mat(new Color(0.25f, 0.26f, 0.28f), 0.7f);
            Part(PrimitiveType.Cube, "Body", root, new Vector3(0f, 0f, -0.02f), new Vector3(ScreenW + 0.06f, ScreenH + 0.06f, 0.05f), dark);
            Part(PrimitiveType.Cube, "Bracket", root, new Vector3(0f, 0.20f, -0.10f), new Vector3(0.18f, 0.10f, 0.12f), metal);
            Transform pole = Part(PrimitiveType.Cylinder, "Pole", transform, Vector3.zero, new Vector3(0.04f, (3.30f - TvPosition.y - 0.25f) * 0.5f, 0.04f), metal);
            pole.position = new Vector3(TvPosition.x, (3.30f + TvPosition.y + 0.25f) * 0.5f, TvPosition.z + 0.05f);

            // Screen canvas (faces the desk)
            GameObject cgo = new GameObject("Screen");
            cgo.transform.SetParent(root, false);
            cgo.transform.localPosition = new Vector3(0f, 0f, 0.006f);
            cgo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Canvas canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            RectTransform crt = cgo.GetComponent<RectTransform>();
            crt.sizeDelta = new Vector2(PxW, PxH);
            crt.localScale = new Vector3(ScreenW / PxW, ScreenH / PxH, 1f);

            offGlass = Panel(crt, "OffGlass", new Color(0.02f, 0.02f, 0.03f, 1f));
            Fill(offGlass.rectTransform);

            GameObject on = new GameObject("On", typeof(RectTransform));
            on.transform.SetParent(crt, false);
            Fill(on.GetComponent<RectTransform>());
            on.AddComponent<RectMask2D>();
            screenOn = on;
            Image bg = Panel(on.transform, "Bg", new Color(0.06f, 0.09f, 0.16f, 1f));
            Fill(bg.rectTransform);
            slideB = Raw(on.transform, "SlideB");
            slideA = Raw(on.transform, "SlideA");

            // LIVE bug + clock
            Image bug = Panel(on.transform, "Bug", new Color(0.70f, 0.10f, 0.12f, 0.95f));
            Place(bug.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -20f), new Vector2(250f, 44f));
            Label(bug.transform, "<b>MEDORA LIVE</b>   ● LIVE", 24, Color.white, TextAnchor.MiddleCenter);
            Image clockBg = Panel(on.transform, "ClockBg", new Color(0f, 0f, 0f, 0.55f));
            Place(clockBg.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-22f, -20f), new Vector2(110f, 44f));
            clock = Label(clockBg.transform, "12:00", 24, Color.white, TextAnchor.MiddleCenter);

            // Lower third
            Image lower = Panel(on.transform, "LowerThird", new Color(0.39f, 0.12f, 0.17f, 0.94f));
            Place(lower.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 46f), new Vector2(-60f, 112f));
            headline = Label(lower.transform, "", 34, Color.white, TextAnchor.UpperLeft);
            headline.fontStyle = FontStyle.Bold;
            headline.rectTransform.offsetMin = new Vector2(22f, 40f); headline.rectTransform.offsetMax = new Vector2(-22f, -10f);
            subline = Label(lower.transform, "", 20, new Color(0.98f, 0.88f, 0.68f, 1f), TextAnchor.LowerLeft);
            subline.rectTransform.offsetMin = new Vector2(22f, 10f); subline.rectTransform.offsetMax = new Vector2(-22f, -60f);

            // Ticker band
            Image band = Panel(on.transform, "TickerBand", new Color(0.96f, 0.82f, 0.46f, 1f));
            Place(band.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 46f));
            band.gameObject.AddComponent<RectMask2D>();
            ticker = Label(band.transform, "", 22, new Color(0.15f, 0.08f, 0.06f, 1f), TextAnchor.MiddleLeft);
            ticker.fontStyle = FontStyle.Bold;
            ticker.horizontalOverflow = HorizontalWrapMode.Overflow;
            tickerRt = ticker.rectTransform;
            tickerRt.anchorMin = new Vector2(0f, 0f); tickerRt.anchorMax = new Vector2(0f, 1f);
            tickerRt.pivot = new Vector2(0f, 0.5f);
            tickerRt.sizeDelta = new Vector2(4000f, 0f);

            screenOn.SetActive(false);
        }

        // ------------------------------------------------------------------ helpers

        private static Material Mat(Color c, float smooth)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = new Material(s);
            m.SetColor("_BaseColor", c);
            m.color = c;
            m.SetFloat("_Smoothness", smooth);
            return m;
        }

        private static Transform Part(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material m)
        {
            GameObject g = GameObject.CreatePrimitive(type);
            g.name = name;
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localScale = scale;
            g.GetComponent<MeshRenderer>().sharedMaterial = m;
            return g.transform;
        }

        private static Image Panel(Transform parent, string name, Color c)
        {
            GameObject g = new GameObject(name, typeof(RectTransform));
            g.transform.SetParent(parent, false);
            Image img = g.AddComponent<Image>();
            img.color = c;
            img.raycastTarget = false;
            return img;
        }

        private static RawImage Raw(Transform parent, string name)
        {
            GameObject g = new GameObject(name, typeof(RectTransform));
            g.transform.SetParent(parent, false);
            RawImage r = g.AddComponent<RawImage>();
            r.raycastTarget = false;
            Fill(r.rectTransform);
            return r;
        }

        private Text Label(Transform parent, string text, int size, Color c, TextAnchor a)
        {
            GameObject g = new GameObject("T", typeof(RectTransform));
            g.transform.SetParent(parent, false);
            Text t = g.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.color = c; t.alignment = a;
            t.supportRichText = true; t.raycastTarget = false; t.text = text;
            Fill(t.rectTransform);
            return t;
        }

        private static void Fill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        private static void Place(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.pivot = new Vector2(aMin.x == aMax.x ? aMin.x : 0.5f, aMin.y);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
