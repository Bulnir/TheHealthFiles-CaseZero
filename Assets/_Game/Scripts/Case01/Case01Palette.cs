using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles
{
    /// <summary>
    /// Centralized visual design tokens, 1080p type/spacing scale, and unscaled-time UI easing helpers
    /// for Case 01 ("Tactile Retro-Modern Archival Bureaucracy meets Sleek Clinical OS").
    /// </summary>
    public static class Case01Palette
    {
        // Surfaces
        public static readonly Color DeskSlate      = Hex("#171A1F");
        public static readonly Color BezelCharcoal  = Hex("#22262E");
        public static readonly Color TopBarBg       = Hex("#101318");
        public static readonly Color PaperIvory     = Hex("#F7F4EC");
        public static readonly Color ManilaBinder   = Hex("#EFE7D6");
        public static readonly Color PaperLine      = Hex("#D8CEBC");
        public static readonly Color CardHoverTint  = Hex("#FAF3DC");

        // Typography & Accents
        public static readonly Color InkPrimary     = Hex("#181A1F");
        public static readonly Color InkSecondary   = Hex("#525660");
        public static readonly Color TextLight      = Hex("#F3F0E8");
        public static readonly Color TextMuted      = Hex("#9AA3B0");

        public static readonly Color VerifiedPine   = Hex("#1B6B4D");
        public static readonly Color WarningOchre   = Hex("#C87F14");
        public static readonly Color AlertCrimson   = Hex("#B82028");
        public static readonly Color FocusCyan      = Hex("#2B8FB8");
        public static readonly Color HighlightGold  = Hex("#F5CC5C");
        public static readonly Color MalwareRed     = Hex("#DC2626");
        public static readonly Color StampPaper     = Hex("#F2ECE0");

        // Modern Dark-Glass OS Surfaces
        public static readonly Color GlassDark      = Hex("#0E141E", 0.92f);
        public static readonly Color GlassPanel     = Hex("#151D2B", 0.94f);
        public static readonly Color GlassElevated  = Hex("#1D2738", 0.96f);
        public static readonly Color GlassBorder    = Hex("#3B4C66", 0.55f);
        public static readonly Color TaskbarGlass   = Hex("#0B1018", 0.94f);

        // Clean Browser / Webpage Surfaces
        public static readonly Color WebWhite       = Hex("#FFFFFF");
        public static readonly Color WebSurface     = Hex("#F8FAFC");
        public static readonly Color WebBorder      = Hex("#E2E8F0");
        public static readonly Color WebInk         = Hex("#0F172A");
        public static readonly Color WebMuted       = Hex("#64748B");
        public static readonly Color WebBlue        = Hex("#2563EB");
        public static readonly Color WebLink        = Hex("#1D4ED8");

        // 1920x1080 Type Scale
        public const int FontCaption = 15;
        public const int FontBody    = 18;
        public const int FontField   = 20;
        public const int FontHeading = 26;
        public const int FontDisplay = 38;

        // 1920x1080 Spacing Scale
        public const int PadXS = 6;
        public const int PadSM = 10;
        public const int PadMD = 16;
        public const int PadLG = 24;

        public static Color Hex(string hex, float alpha = 1f)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c))
            {
                c.a = alpha;
                return c;
            }
            return new Color(1f, 1f, 1f, alpha);
        }

        // Standard easing curves
        public static float OutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }

        public static float OutBack(float t)
        {
            t = Mathf.Clamp01(t);
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        public static float OutElastic(float t)
        {
            t = Mathf.Clamp01(t);
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            const float c4 = (2f * Mathf.PI) / 3f;
            return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * c4) + 1f;
        }

        public static IEnumerator TweenUnscaled(float duration, Action<float> apply, Func<float, float> ease)
        {
            if (duration <= 0.001f)
            {
                apply?.Invoke(1f);
                yield break;
            }
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                apply?.Invoke(ease != null ? ease(t) : t);
                yield return null;
            }
            apply?.Invoke(1f);
        }

        public static IEnumerator ScalePop(RectTransform rt, float startScale, float endScale, float duration, Func<float, float> ease = null)
        {
            if (rt == null) yield break;
            Func<float, float> curve = ease ?? OutBack;
            yield return TweenUnscaled(duration, v =>
            {
                if (rt != null)
                {
                    float s = Mathf.LerpUnclamped(startScale, endScale, v);
                    rt.localScale = new Vector3(s, s, 1f);
                }
            }, curve);
        }

        public static IEnumerator ShakeRect(RectTransform rt, float amplitude, float duration)
        {
            if (rt == null) yield break;
            Vector2 origin = rt.anchoredPosition;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (rt == null) yield break;
                elapsed += Time.unscaledDeltaTime;
                float decay = 1f - Mathf.Clamp01(elapsed / duration);
                float dx = Mathf.Sin(elapsed * 65f) * amplitude * decay;
                float dy = Mathf.Cos(elapsed * 52f) * amplitude * 0.6f * decay;
                rt.anchoredPosition = origin + new Vector2(dx, dy);
                yield return null;
            }
            if (rt != null) rt.anchoredPosition = origin;
        }

        public static Sprite CreateRoundedSprite(int size = 64, int radius = 12)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            float r = Mathf.Clamp(radius, 1, size / 2 - 1);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, r, size - r);
                    float cy = Mathf.Clamp(y + 0.5f, r, size - r);
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float a = Mathf.Clamp01((r - dist) + 0.75f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            Vector4 border = new Vector4(r, r, r, r);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        public static Font LoadCrispFont()
        {
            Font fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            try
            {
                Font f = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Calibri", "Helvetica Neue", "Arial" }, 18);
                if (f != null) return f;
            }
            catch { }
            return fallback;
        }

        public static Font LoadMonoFont(Font fallback)
        {
            try
            {
                Font f = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Courier New", "Menlo" }, 16);
                if (f != null) return f;
            }
            catch { }
            return fallback;
        }
    }
}
