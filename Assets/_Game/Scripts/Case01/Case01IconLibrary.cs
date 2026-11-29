using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HealthFiles
{
    /// <summary>
    /// Smooth unscaled-time hover feedback (subtle scale + optional color tint) for HealthOS buttons/icons.
    /// </summary>
    public class UIHoverFX : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private Vector3 baseScale = Vector3.one;
        private float hoverScale = 1.035f;
        private Image tintTarget;
        private Color normalColor;
        private Color hoverColor;
        private bool hasTint;
        private bool isHovered;

        public void Configure(float scaleMultiplier = 1.035f, Image target = null, Color? hoverTint = null)
        {
            baseScale = transform.localScale;
            hoverScale = scaleMultiplier;
            if (target != null && hoverTint.HasValue)
            {
                tintTarget = target;
                normalColor = target.color;
                hoverColor = hoverTint.Value;
                hasTint = true;
            }
        }

        public void SetBaseColor(Color c)
        {
            normalColor = c;
            if (!isHovered && tintTarget != null) tintTarget.color = c;
        }

        public void OnPointerEnter(PointerEventData eventData) => isHovered = true;
        public void OnPointerExit(PointerEventData eventData) => isHovered = false;

        private void OnDisable()
        {
            isHovered = false;
            transform.localScale = baseScale;
            if (hasTint && tintTarget != null) tintTarget.color = normalColor;
        }

        private void Update()
        {
            Vector3 targetScale = isHovered ? baseScale * hoverScale : baseScale;
            if ((transform.localScale - targetScale).sqrMagnitude > 0.00001f)
            {
                transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Mathf.Clamp01(Time.unscaledDeltaTime * 16f));
            }
            if (hasTint && tintTarget != null)
            {
                Color targetCol = isHovered ? hoverColor : normalColor;
                if ((Vector4)(tintTarget.color - targetCol) != Vector4.zero)
                {
                    tintTarget.color = Color.Lerp(tintTarget.color, targetCol, Mathf.Clamp01(Time.unscaledDeltaTime * 14f));
                }
            }
        }
    }

    /// <summary>
    /// Procedural anti-aliased 128x128 vector-quality icon and 9-slice UI chrome factory for HealthOS 26.2.
    /// Eliminates raw Unicode emoji dependence so every icon looks sharp and cohesive.
    /// </summary>
    public static class Case01IconLibrary
    {
        private static readonly Dictionary<string, Sprite> iconCache = new Dictionary<string, Sprite>();
        private static Sprite softShadowSprite;
        private static Sprite glassPillSprite;
        private static Sprite crispCardSprite;

        public static Sprite SoftShadowSprite
        {
            get
            {
                if (softShadowSprite == null) softShadowSprite = BuildSoftShadowSprite();
                return softShadowSprite;
            }
        }

        public static Sprite GlassPillSprite
        {
            get
            {
                if (glassPillSprite == null) glassPillSprite = Case01Palette.CreateRoundedSprite(64, 30);
                return glassPillSprite;
            }
        }

        public static Sprite CrispCardSprite
        {
            get
            {
                if (crispCardSprite == null) crispCardSprite = BuildCrispCardSprite();
                return crispCardSprite;
            }
        }

        public static Sprite GetIcon(string id)
        {
            if (string.IsNullOrEmpty(id)) id = "warning";
            if (iconCache.TryGetValue(id, out Sprite cached) && cached != null) return cached;

            Sprite created = RenderIcon(id);
            iconCache[id] = created;
            return created;
        }

        public static Image AttachIcon(Transform parent, string iconId, float size, Color tint)
        {
            GameObject go = new GameObject("Icon_" + iconId);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(size, size);
            Image img = go.AddComponent<Image>();
            img.sprite = GetIcon(iconId);
            img.color = tint;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        private static Sprite BuildSoftShadowSprite()
        {
            const int s = 64;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            const float pad = 14f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, pad, s - pad);
                    float cy = Mathf.Clamp(y + 0.5f, pad, s - pad);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float a = Mathf.Clamp01(1f - d / pad);
                    a = a * a * 0.65f;
                    tex.SetPixel(x, y, new Color(0f, 0f, 0f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(20, 20, 20, 20));
        }

        private static Sprite BuildCrispCardSprite()
        {
            const int s = 64;
            const float r = 16f;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, r, s - r);
                    float cy = Mathf.Clamp(y + 0.5f, r, s - r);
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float alpha = Mathf.Clamp01((r - dist) + 0.75f);
                    float edge = Mathf.Clamp01(1f - Mathf.Abs(r - dist) * 0.7f);
                    float lum = 1f - edge * 0.04f;
                    tex.SetPixel(x, y, new Color(lum, lum, lum, alpha));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
        }

        private static Sprite RenderIcon(string id)
        {
            const int S = 128;
            float[] buf = new float[S * S];

            switch (id)
            {
                case "browser":
                    DrawRing(buf, S, 64f, 64f, 44f, 6.5f);
                    DrawRing(buf, S, 64f, 64f, 22f, 4.5f, xScale: 0.56f);
                    DrawLine(buf, S, new Vector2(20f, 64f), new Vector2(108f, 64f), 4.5f);
                    DrawLine(buf, S, new Vector2(26f, 44f), new Vector2(102f, 44f), 3.8f);
                    DrawLine(buf, S, new Vector2(26f, 84f), new Vector2(102f, 84f), 3.8f);
                    DrawLine(buf, S, new Vector2(64f, 20f), new Vector2(64f, 108f), 4.5f);
                    break;

                case "mail":
                    DrawRoundBoxOutline(buf, S, new Vector2(64f, 64f), new Vector2(46f, 32f), 8f, 6f);
                    DrawLine(buf, S, new Vector2(22f, 86f), new Vector2(64f, 56f), 5.5f);
                    DrawLine(buf, S, new Vector2(106f, 86f), new Vector2(64f, 56f), 5.5f);
                    break;

                case "chat":
                    DrawRoundBoxOutline(buf, S, new Vector2(64f, 70f), new Vector2(44f, 32f), 12f, 6f);
                    DrawLine(buf, S, new Vector2(36f, 38f), new Vector2(26f, 20f), 6f);
                    DrawLine(buf, S, new Vector2(26f, 20f), new Vector2(52f, 38f), 6f);
                    DrawDisc(buf, S, 44f, 70f, 5.5f);
                    DrawDisc(buf, S, 64f, 70f, 5.5f);
                    DrawDisc(buf, S, 84f, 70f, 5.5f);
                    break;

                case "defender":
                    DrawLine(buf, S, new Vector2(64f, 108f), new Vector2(26f, 92f), 6.5f);
                    DrawLine(buf, S, new Vector2(64f, 108f), new Vector2(102f, 92f), 6.5f);
                    DrawLine(buf, S, new Vector2(26f, 92f), new Vector2(28f, 54f), 6.5f);
                    DrawLine(buf, S, new Vector2(102f, 92f), new Vector2(100f, 54f), 6.5f);
                    DrawLine(buf, S, new Vector2(28f, 54f), new Vector2(64f, 20f), 6.5f);
                    DrawLine(buf, S, new Vector2(100f, 54f), new Vector2(64f, 20f), 6.5f);
                    // Inner check
                    DrawLine(buf, S, new Vector2(45f, 62f), new Vector2(59f, 48f), 6.5f);
                    DrawLine(buf, S, new Vector2(59f, 48f), new Vector2(85f, 78f), 6.5f);
                    break;

                case "files":
                    DrawRoundBoxOutline(buf, S, new Vector2(64f, 58f), new Vector2(44f, 32f), 8f, 6f);
                    DrawLine(buf, S, new Vector2(20f, 88f), new Vector2(26f, 100f), 6f);
                    DrawLine(buf, S, new Vector2(26f, 100f), new Vector2(56f, 100f), 6f);
                    DrawLine(buf, S, new Vector2(56f, 100f), new Vector2(66f, 90f), 6f);
                    break;

                case "policy":
                    DrawRoundBoxOutline(buf, S, new Vector2(64f, 64f), new Vector2(36f, 44f), 7f, 6f);
                    DrawLine(buf, S, new Vector2(44f, 84f), new Vector2(84f, 84f), 5f);
                    DrawLine(buf, S, new Vector2(44f, 66f), new Vector2(84f, 66f), 5f);
                    DrawLine(buf, S, new Vector2(44f, 48f), new Vector2(72f, 48f), 5f);
                    break;

                case "notes":
                    DrawRoundBoxOutline(buf, S, new Vector2(64f, 62f), new Vector2(38f, 42f), 7f, 6f);
                    DrawLine(buf, S, new Vector2(42f, 76f), new Vector2(86f, 76f), 4.5f);
                    DrawLine(buf, S, new Vector2(42f, 58f), new Vector2(86f, 58f), 4.5f);
                    DrawLine(buf, S, new Vector2(42f, 40f), new Vector2(70f, 40f), 4.5f);
                    DrawDisc(buf, S, 44f, 104f, 4.5f);
                    DrawDisc(buf, S, 64f, 104f, 4.5f);
                    DrawDisc(buf, S, 84f, 104f, 4.5f);
                    break;

                case "recycle":
                    DrawLine(buf, S, new Vector2(26f, 94f), new Vector2(102f, 94f), 6f);
                    DrawLine(buf, S, new Vector2(50f, 94f), new Vector2(54f, 104f), 5.5f);
                    DrawLine(buf, S, new Vector2(54f, 104f), new Vector2(74f, 104f), 5.5f);
                    DrawLine(buf, S, new Vector2(74f, 104f), new Vector2(78f, 94f), 5.5f);
                    DrawLine(buf, S, new Vector2(34f, 94f), new Vector2(42f, 24f), 6f);
                    DrawLine(buf, S, new Vector2(94f, 94f), new Vector2(86f, 24f), 6f);
                    DrawLine(buf, S, new Vector2(42f, 24f), new Vector2(86f, 24f), 6f);
                    DrawLine(buf, S, new Vector2(54f, 78f), new Vector2(56f, 38f), 4.5f);
                    DrawLine(buf, S, new Vector2(74f, 78f), new Vector2(72f, 38f), 4.5f);
                    break;

                case "start":
                    DrawRoundBoxFill(buf, S, new Vector2(43f, 85f), new Vector2(17f, 17f), 4f);
                    DrawRoundBoxFill(buf, S, new Vector2(85f, 85f), new Vector2(17f, 17f), 4f);
                    DrawRoundBoxFill(buf, S, new Vector2(43f, 43f), new Vector2(17f, 17f), 4f);
                    DrawRoundBoxFill(buf, S, new Vector2(85f, 43f), new Vector2(17f, 17f), 4f);
                    break;

                case "power":
                    DrawArc(buf, S, 64f, 60f, 34f, 7f, 125f, 415f);
                    DrawLine(buf, S, new Vector2(64f, 62f), new Vector2(64f, 104f), 7f);
                    break;

                case "lock_ok":
                    DrawRoundBoxFill(buf, S, new Vector2(64f, 50f), new Vector2(32f, 24f), 6f);
                    DrawArc(buf, S, 64f, 74f, 20f, 6.5f, 0f, 180f);
                    DrawLine(buf, S, new Vector2(44f, 74f), new Vector2(44f, 66f), 6.5f);
                    DrawLine(buf, S, new Vector2(84f, 74f), new Vector2(84f, 66f), 6.5f);
                    break;

                case "lock_warn":
                    DrawRoundBoxOutline(buf, S, new Vector2(64f, 50f), new Vector2(32f, 24f), 6f, 6f);
                    DrawArc(buf, S, 64f, 74f, 20f, 6.5f, 0f, 150f);
                    DrawLine(buf, S, new Vector2(44f, 74f), new Vector2(44f, 66f), 6.5f);
                    DrawLine(buf, S, new Vector2(64f, 58f), new Vector2(64f, 46f), 5.5f);
                    DrawDisc(buf, S, 64f, 36f, 4f);
                    break;

                case "lan_on":
                    DrawRoundBoxOutline(buf, S, new Vector2(64f, 84f), new Vector2(24f, 18f), 5f, 5.5f);
                    DrawLine(buf, S, new Vector2(64f, 66f), new Vector2(64f, 32f), 5.5f);
                    DrawLine(buf, S, new Vector2(26f, 32f), new Vector2(102f, 32f), 5.5f);
                    DrawDisc(buf, S, 26f, 32f, 8f);
                    DrawDisc(buf, S, 64f, 32f, 8f);
                    DrawDisc(buf, S, 102f, 32f, 8f);
                    break;

                case "lan_off":
                    DrawRoundBoxOutline(buf, S, new Vector2(64f, 84f), new Vector2(24f, 18f), 5f, 5.5f);
                    DrawLine(buf, S, new Vector2(26f, 32f), new Vector2(102f, 32f), 5f);
                    DrawLine(buf, S, new Vector2(24f, 24f), new Vector2(104f, 104f), 6.5f);
                    break;

                case "back":
                    DrawLine(buf, S, new Vector2(78f, 96f), new Vector2(42f, 64f), 7f);
                    DrawLine(buf, S, new Vector2(42f, 64f), new Vector2(78f, 32f), 7f);
                    break;

                case "forward":
                    DrawLine(buf, S, new Vector2(50f, 96f), new Vector2(86f, 64f), 7f);
                    DrawLine(buf, S, new Vector2(86f, 64f), new Vector2(50f, 32f), 7f);
                    break;

                case "reload":
                    DrawArc(buf, S, 64f, 64f, 32f, 6.5f, 35f, 315f);
                    DrawLine(buf, S, new Vector2(92f, 84f), new Vector2(74f, 88f), 6f);
                    DrawLine(buf, S, new Vector2(92f, 84f), new Vector2(94f, 64f), 6f);
                    break;

                case "home":
                    DrawLine(buf, S, new Vector2(22f, 64f), new Vector2(64f, 102f), 6.5f);
                    DrawLine(buf, S, new Vector2(106f, 64f), new Vector2(64f, 102f), 6.5f);
                    DrawLine(buf, S, new Vector2(34f, 70f), new Vector2(34f, 26f), 6.5f);
                    DrawLine(buf, S, new Vector2(94f, 70f), new Vector2(94f, 26f), 6.5f);
                    DrawLine(buf, S, new Vector2(34f, 26f), new Vector2(94f, 26f), 6.5f);
                    break;

                case "search":
                    DrawRing(buf, S, 54f, 74f, 26f, 6.5f);
                    DrawLine(buf, S, new Vector2(74f, 54f), new Vector2(102f, 26f), 7.5f);
                    break;

                case "audio_on":
                    DrawLine(buf, S, new Vector2(26f, 76f), new Vector2(44f, 76f), 6f);
                    DrawLine(buf, S, new Vector2(44f, 76f), new Vector2(66f, 96f), 6f);
                    DrawLine(buf, S, new Vector2(66f, 96f), new Vector2(66f, 32f), 6f);
                    DrawLine(buf, S, new Vector2(66f, 32f), new Vector2(44f, 52f), 6f);
                    DrawLine(buf, S, new Vector2(44f, 52f), new Vector2(26f, 52f), 6f);
                    DrawLine(buf, S, new Vector2(26f, 52f), new Vector2(26f, 76f), 6f);
                    DrawArc(buf, S, 72f, 64f, 18f, 5.5f, -50f, 50f);
                    DrawArc(buf, S, 72f, 64f, 32f, 5.5f, -55f, 55f);
                    break;

                case "audio_off":
                    DrawLine(buf, S, new Vector2(26f, 76f), new Vector2(44f, 76f), 6f);
                    DrawLine(buf, S, new Vector2(44f, 76f), new Vector2(66f, 96f), 6f);
                    DrawLine(buf, S, new Vector2(66f, 96f), new Vector2(66f, 32f), 6f);
                    DrawLine(buf, S, new Vector2(66f, 32f), new Vector2(44f, 52f), 6f);
                    DrawLine(buf, S, new Vector2(44f, 52f), new Vector2(26f, 52f), 6f);
                    DrawLine(buf, S, new Vector2(26f, 52f), new Vector2(26f, 76f), 6f);
                    DrawLine(buf, S, new Vector2(82f, 80f), new Vector2(106f, 48f), 6.5f);
                    DrawLine(buf, S, new Vector2(82f, 48f), new Vector2(106f, 80f), 6.5f);
                    break;

                case "phone":
                    DrawRoundBoxOutline(buf, S, new Vector2(64f, 64f), new Vector2(24f, 40f), 8f, 6f);
                    DrawDisc(buf, S, 64f, 36f, 4.5f);
                    DrawLine(buf, S, new Vector2(54f, 92f), new Vector2(74f, 92f), 4.5f);
                    break;

                case "usb":
                    DrawRoundBoxOutline(buf, S, new Vector2(64f, 50f), new Vector2(18f, 26f), 5f, 5.5f);
                    DrawRoundBoxOutline(buf, S, new Vector2(64f, 88f), new Vector2(13f, 12f), 2f, 5f);
                    DrawDisc(buf, S, 58f, 88f, 2.5f);
                    DrawDisc(buf, S, 70f, 88f, 2.5f);
                    break;

                default: // warning triangle
                    DrawLine(buf, S, new Vector2(64f, 104f), new Vector2(22f, 28f), 6.5f);
                    DrawLine(buf, S, new Vector2(64f, 104f), new Vector2(106f, 28f), 6.5f);
                    DrawLine(buf, S, new Vector2(22f, 28f), new Vector2(106f, 28f), 6.5f);
                    DrawLine(buf, S, new Vector2(64f, 78f), new Vector2(64f, 54f), 6f);
                    DrawDisc(buf, S, 64f, 40f, 4.5f);
                    break;
            }

            Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color[] px = new Color[S * S];
            for (int i = 0; i < px.Length; i++) px[i] = new Color(1f, 1f, 1f, Mathf.Clamp01(buf[i]));
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
        }

        private static void Paint(float[] buf, int s, int x, int y, float alpha)
        {
            if (x < 0 || x >= s || y < 0 || y >= s) return;
            int idx = y * s + x;
            if (alpha > buf[idx]) buf[idx] = alpha;
        }

        private static void DrawDisc(float[] buf, int s, float cx, float cy, float r)
        {
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                Paint(buf, s, x, y, Mathf.Clamp01(r - d + 0.75f));
            }
        }

        private static void DrawRing(float[] buf, int s, float cx, float cy, float r, float thickness, float xScale = 1f)
        {
            float half = thickness * 0.5f;
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = (x + 0.5f - cx) / xScale;
                float dy = (y + 0.5f - cy);
                float d = Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - r);
                Paint(buf, s, x, y, Mathf.Clamp01(half - d + 0.75f));
            }
        }

        private static void DrawArc(float[] buf, int s, float cx, float cy, float r, float thickness, float degMin, float degMax)
        {
            float half = thickness * 0.5f;
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = x + 0.5f - cx;
                float dy = y + 0.5f - cy;
                float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                bool inRange = (ang >= degMin && ang <= degMax) || (ang + 360f >= degMin && ang + 360f <= degMax);
                if (!inRange) continue;
                float d = Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - r);
                Paint(buf, s, x, y, Mathf.Clamp01(half - d + 0.75f));
            }
        }

        private static void DrawLine(float[] buf, int s, Vector2 a, Vector2 b, float thickness)
        {
            float half = thickness * 0.5f;
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.0001f) return;
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
                float d = Vector2.Distance(p, a + ab * t);
                Paint(buf, s, x, y, Mathf.Clamp01(half - d + 0.75f));
            }
        }

        private static void DrawRoundBoxOutline(float[] buf, int s, Vector2 center, Vector2 halfExt, float radius, float thickness)
        {
            float half = thickness * 0.5f;
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - center;
                Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - (halfExt - Vector2.one * radius);
                float sdf = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
                Paint(buf, s, x, y, Mathf.Clamp01(half - Mathf.Abs(sdf) + 0.75f));
            }
        }

        private static void DrawRoundBoxFill(float[] buf, int s, Vector2 center, Vector2 halfExt, float radius)
        {
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - center;
                Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - (halfExt - Vector2.one * radius);
                float sdf = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
                Paint(buf, s, x, y, Mathf.Clamp01(-sdf + 0.75f));
            }
        }
    }
}
