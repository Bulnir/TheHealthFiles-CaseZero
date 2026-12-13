using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles
{
    /// <summary>
    /// ~27 s voiced slide briefing shown once after "START INVESTIGATION".
    /// Assets (optional): Resources/Intro/slide_1..5 (Texture2D) and Resources/Intro/narration_1..5 (AudioClip).
    /// Missing assets fall back to typographic parchment cards, so the sequence never blocks the game.
    /// </summary>
    public class IntroBriefingSequence : MonoBehaviour
    {
        private struct Slide { public string Tag, Caption, Fallback; public float FocusFromTop; }

        private static readonly Slide[] Slides =
        {
            new Slide{ Tag="CASE FILE #00  ·  MEDORA, 2026", Caption="Medora, 2026. Health advice now spreads faster than any virus.", Fallback="MEDORA · 2026", FocusFromTop=.56f },
            new Slide{ Tag="TRENDING  ·  VITAPULSE", Caption="A new app called VitaPulse promises perfect health, and a million people are about to trust it.", Fallback="VitaPulse", FocusFromTop=.46f },
            new Slide{ Tag="MEDORA DIGITAL HEALTH AUTHORITY", Caption="You've just joined the Digital Health Investigation Office. Room 504.", Fallback="ROOM 504", FocusFromTop=.55f },
            new Slide{ Tag="SOURCE  ·  EVIDENCE  ·  CONTEXT", Caption="Your job: check the source, weigh the evidence and read the context. Then stamp it: Verified, Misleading or Unverified.", Fallback="VERIFIED · MISLEADING · UNVERIFIED", FocusFromTop=.60f },
            new Slide{ Tag="DIRECTOR ELENA FERRETTI", Caption="Director Ferretti is waiting. Your first case starts now.", Fallback="CASE ZERO", FocusFromTop=.50f },
        };

        private const float MinSlideSeconds = 4.5f;
        private const float NarrationTail = 0.35f;
        private const float CrossFade = 0.6f;
        private static readonly Color Burgundy = new Color(0.388f, 0.122f, 0.173f, 1f);
        private static readonly Color Cream = new Color(0.95f, 0.92f, 0.86f, 1f);

        public static bool IsPlaying { get; private set; }

        private Action onFinished;
        private bool skipRequested, finished;
        private RawImage imageA, imageB;
        private Text tagText, captionText, fallbackA, fallbackB;
        private Image progressFill;
        private CanvasGroup rootGroup;
        private AudioSource voice;
        private Texture2D[] textures;
        private AudioClip[] clips;

        public static void Play(Action finishedCallback)
        {
            var go = new GameObject("IntroBriefingSequence");
            var seq = go.AddComponent<IntroBriefingSequence>();
            seq.onFinished = finishedCallback;
        }

        private void Awake()
        {
            IsPlaying = true;
            textures = new Texture2D[Slides.Length];
            clips = new AudioClip[Slides.Length];
            for (int i = 0; i < Slides.Length; i++)
            {
                textures[i] = Resources.Load<Texture2D>("Intro/slide_" + (i + 1));
                clips[i] = Resources.Load<AudioClip>("Intro/narration_" + (i + 1));
            }
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0f;
            BuildUi();
            StartCoroutine(RunSequence());
        }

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

            Font serif = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Cambria", "Times New Roman" }, 40) ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Font mono = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Courier New" }, 20) ?? serif;
            Font body = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Calibri", "Arial" }, 20) ?? serif;

            var bg = NewRect("Backdrop", transform); Stretch(bg); bg.gameObject.AddComponent<Image>().color = new Color(0.06f, 0.05f, 0.05f, 1f);
            imageA = NewSlideImage("SlideA", out fallbackA, serif);
            imageB = NewSlideImage("SlideB", out fallbackB, serif);

            var band = NewRect("CaptionBand", transform);
            band.anchorMin = new Vector2(0f, 0f); band.anchorMax = new Vector2(1f, 0f); band.pivot = new Vector2(0.5f, 0f);
            band.sizeDelta = new Vector2(0f, 360f);
            var bandImg = band.gameObject.AddComponent<RawImage>();
            bandImg.texture = VerticalGradient(); bandImg.color = Color.white;

            tagText = NewText("Tag", transform, mono, 22, new Color(0.91f, 0.79f, 0.52f, 1f), TextAnchor.LowerLeft);
            Place(tagText.rectTransform, new Vector2(120f, 230f), new Vector2(1400f, 40f));
            var rule = NewRect("Rule", transform); rule.anchorMin = rule.anchorMax = Vector2.zero; rule.pivot = Vector2.zero;
            rule.anchoredPosition = new Vector2(120f, 218f); rule.sizeDelta = new Vector2(420f, 3f);
            rule.gameObject.AddComponent<Image>().color = Burgundy;

            captionText = NewText("Caption", transform, serif, 44, Cream, TextAnchor.UpperLeft);
            Place(captionText.rectTransform, new Vector2(120f, 90f), new Vector2(1460f, 120f));
            var shadow = captionText.gameObject.AddComponent<Shadow>(); shadow.effectColor = new Color(0f, 0f, 0f, 0.6f); shadow.effectDistance = new Vector2(2f, -2f);

            var track = NewRect("ProgressTrack", transform); track.anchorMin = track.anchorMax = Vector2.zero; track.pivot = Vector2.zero;
            track.anchoredPosition = new Vector2(120f, 56f); track.sizeDelta = new Vector2(420f, 4f);
            track.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.18f);
            var fill = NewRect("Fill", track); Stretch(fill);
            progressFill = fill.gameObject.AddComponent<Image>(); progressFill.color = new Color(0.91f, 0.79f, 0.52f, 1f);
            progressFill.type = Image.Type.Filled; progressFill.fillMethod = Image.FillMethod.Horizontal; progressFill.fillAmount = 0f;
            progressFill.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.zero);

            var skip = NewRect("SkipButton", transform); skip.anchorMin = skip.anchorMax = new Vector2(1f, 0f); skip.pivot = new Vector2(1f, 0f);
            skip.anchoredPosition = new Vector2(-90f, 44f); skip.sizeDelta = new Vector2(200f, 52f);
            var skipImg = skip.gameObject.AddComponent<Image>(); skipImg.color = new Color(0.95f, 0.92f, 0.86f, 0.14f);
            var btn = skip.gameObject.AddComponent<Button>(); btn.targetGraphic = skipImg; btn.onClick.AddListener(() => skipRequested = true);
            var skipTxt = NewText("Label", skip, body, 20, Cream, TextAnchor.MiddleCenter); Stretch(skipTxt.rectTransform);
            skipTxt.text = "SKIP  ▸";
        }

        private RawImage NewSlideImage(string name, out Text fallback, Font serif)
        {
            var rt = NewRect(name, transform); Stretch(rt);
            var img = rt.gameObject.AddComponent<RawImage>(); img.color = new Color(1f, 1f, 1f, 0f);
            fallback = NewText("FallbackTitle", rt, serif, 96, new Color(0.388f, 0.122f, 0.173f, 0f), TextAnchor.MiddleCenter);
            Stretch(fallback.rectTransform); fallback.rectTransform.offsetMin = new Vector2(80f, 260f); fallback.rectTransform.offsetMax = new Vector2(-80f, -80f);
            fallback.fontStyle = FontStyle.Bold;
            return img;
        }

        private void ShowSlide(RawImage img, Text fallback, int index)
        {
            if (textures[index] != null)
            {
                img.texture = textures[index];
                fallback.text = "";
                float screenAspect = Screen.height > 0 ? (float)Screen.width / Screen.height : 16f / 9f;
                float texAspect = (float)textures[index].width / textures[index].height;
                if (texAspect < screenAspect)
                {
                    float h = texAspect / screenAspect;
                    float centre = 1f - Slides[index].FocusFromTop;
                    img.uvRect = new Rect(0f, Mathf.Clamp(centre - h * 0.5f, 0f, 1f - h), 1f, h);
                }
                else
                {
                    float w = screenAspect / texAspect;
                    img.uvRect = new Rect((1f - w) * 0.5f, 0f, w, 1f);
                }
            }
            else
            {
                img.texture = ParchmentTexture();
                img.uvRect = new Rect(0f, 0f, 1f, 1f);
                fallback.text = Slides[index].Fallback;
            }
            img.rectTransform.localScale = Vector3.one;
        }

        private IEnumerator RunSequence()
        {
            for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime) { rootGroup.alpha = t / 0.5f; yield return null; }
            rootGroup.alpha = 1f;

            float total = 0f;
            float[] durations = new float[Slides.Length];
            for (int i = 0; i < Slides.Length; i++)
            {
                durations[i] = Mathf.Max(MinSlideSeconds, clips[i] != null ? clips[i].length + NarrationTail : 0f);
                total += durations[i];
            }

            float elapsedTotal = 0f;
            RawImage current = imageA, next = imageB;
            Text currentFallback = fallbackA, nextFallback = fallbackB;
            for (int i = 0; i < Slides.Length && !skipRequested; i++)
            {
                ShowSlide(next, nextFallback, i);
                tagText.text = Slides[i].Tag;
                captionText.text = Slides[i].Caption;
                if (clips[i] != null && (SoundManager.Instance == null || !SoundManager.Instance.IsMuted))
                {
                    voice.volume = SoundManager.Instance != null ? SoundManager.Instance.SfxVolume : 1f;
                    voice.clip = clips[i];
                    voice.Play();
                }

                Vector2 panFrom = new Vector2(i % 2 == 0 ? -18f : 18f, -8f), panTo = -panFrom;
                for (float t = 0f; t < durations[i] && !skipRequested; t += Time.unscaledDeltaTime)
                {
                    float fade = Mathf.Clamp01(t / CrossFade);
                    next.color = new Color(1f, 1f, 1f, fade);
                    nextFallback.color = new Color(Burgundy.r, Burgundy.g, Burgundy.b, fade);
                    current.color = new Color(1f, 1f, 1f, 1f - fade);
                    currentFallback.color = new Color(Burgundy.r, Burgundy.g, Burgundy.b, 1f - fade);
                    float k = t / durations[i];
                    next.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.04f, 1.11f, k);
                    next.rectTransform.anchoredPosition = Vector2.Lerp(panFrom, panTo, k);
                    captionText.color = new Color(Cream.r, Cream.g, Cream.b, Mathf.Clamp01((t - 0.25f) / 0.5f));
                    progressFill.fillAmount = (elapsedTotal + t) / total;
                    if (SkipPressed()) skipRequested = true;
                    yield return null;
                }
                elapsedTotal += durations[i];
                var swapImg = current; current = next; next = swapImg;
                var swapTxt = currentFallback; currentFallback = nextFallback; nextFallback = swapTxt;
            }

            // Fade to black (not to transparent): the Day Arrival screen takes over from a black frame,
            // so the office/corridor is never visible in between.
            var blackGo = new GameObject("FadeToBlack", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            blackGo.transform.SetParent(transform, false);
            var blackRt = (RectTransform)blackGo.transform;
            blackRt.anchorMin = Vector2.zero; blackRt.anchorMax = Vector2.one;
            blackRt.offsetMin = Vector2.zero; blackRt.offsetMax = Vector2.zero;
            var blackImg = blackGo.GetComponent<UnityEngine.UI.Image>();
            blackImg.color = new Color(0f, 0f, 0f, 0f);
            blackImg.raycastTarget = false;
            for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime)
            {
                blackImg.color = new Color(0f, 0f, 0f, t / 0.6f);
                voice.volume = Mathf.Lerp(voice.volume, 0f, t / 0.6f);
                yield return null;
            }
            blackImg.color = Color.black;
            Finish();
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
            if (gradientTex != null) Destroy(gradientTex);
            if (parchmentTex != null) Destroy(parchmentTex);
            onFinished = null;
        }

        private Texture2D gradientTex, parchmentTex;
        private Texture2D VerticalGradient()
        {
            if (gradientTex != null) return gradientTex;
            gradientTex = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++) gradientTex.SetPixel(0, y, new Color(0.03f, 0.02f, 0.02f, Mathf.Lerp(0.92f, 0f, Mathf.Pow(y / 63f, 1.4f))));
            gradientTex.Apply();
            return gradientTex;
        }
        private Texture2D ParchmentTexture()
        {
            if (parchmentTex != null) return parchmentTex;
            const int n = 256;
            parchmentTex = new Texture2D(n, n / 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var rnd = new System.Random(504);
            for (int y = 0; y < n / 2; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = x / (float)n - 0.5f, v = y / (n / 2f) - 0.5f;
                    float vignette = 1f - Mathf.Clamp01((u * u + v * v) * 1.6f) * 0.35f;
                    float grain = 0.96f + 0.04f * (float)rnd.NextDouble();
                    parchmentTex.SetPixel(x, y, new Color(0.875f, 0.835f, 0.765f) * vignette * grain);
                }
            parchmentTex.Apply();
            return parchmentTex;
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
