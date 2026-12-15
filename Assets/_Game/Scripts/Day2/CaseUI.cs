using System;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles.Day2
{
    /// <summary>
    /// Day 2 (Sofia): small helper that builds Unity UI elements from code.
    /// The rest of the project (CaseZeroHUD, WorldSpaceMonitorOS) also builds its UI in code,
    /// so Day 2 follows the same style. Colours match the paper-dossier palette of CaseZeroHUD.
    /// </summary>
    public static class CaseUI
    {
        // ---------- Palette (same values as CaseZeroHUD) ----------
        public static readonly Color PaperBase      = new Color(0.875f, 0.835f, 0.765f, 0.99f);
        public static readonly Color PaperCard      = new Color(0.824f, 0.773f, 0.686f, 1f);
        public static readonly Color PaperBtn       = new Color(0.765f, 0.706f, 0.612f, 1f);
        public static readonly Color PaperWhite     = new Color(0.95f, 0.92f, 0.86f, 1f);
        public static readonly Color InkPrimary     = new Color(0.11f, 0.12f, 0.14f, 1f);
        public static readonly Color InkMuted       = new Color(0.30f, 0.29f, 0.27f, 1f);
        public static readonly Color AccentBurgundy = new Color(0.49f, 0.15f, 0.16f, 1f);
        public static readonly Color AccentSage     = new Color(0.17f, 0.37f, 0.30f, 1f);
        public static readonly Color AccentOchre    = new Color(0.58f, 0.39f, 0.12f, 1f);

        // ---------- Social app palette (HealthGram, a fictional social network) ----------
        public static readonly Color SocialBg       = new Color(0.97f, 0.97f, 0.98f, 1f);
        public static readonly Color SocialCard     = Color.white;
        public static readonly Color SocialViolet   = new Color(0.231f, 0.122f, 0.341f, 1f);
        public static readonly Color SocialCoral    = new Color(0.93f, 0.40f, 0.38f, 1f);
        public static readonly Color SocialInk      = new Color(0.13f, 0.13f, 0.17f, 1f);
        public static readonly Color SocialMuted    = new Color(0.45f, 0.45f, 0.52f, 1f);

        // ---------- Phone settings palette ----------
        public static readonly Color PhoneBg        = new Color(0.10f, 0.11f, 0.13f, 1f);
        public static readonly Color PhoneCard      = new Color(0.17f, 0.18f, 0.21f, 1f);
        public static readonly Color SwitchOn       = new Color(0.20f, 0.70f, 0.40f, 1f);
        public static readonly Color SwitchOff      = new Color(0.40f, 0.40f, 0.44f, 1f);

        private static Font cachedFont;

        /// <summary>Segoe UI / Arial if installed (Windows), otherwise Unity's built-in font.</summary>
        public static Font UIFont
        {
            get
            {
                if (cachedFont != null) return cachedFont;
                Font fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                try
                {
                    cachedFont = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial", "Helvetica Neue" }, 14);
                }
                catch
                {
                    cachedFont = null;
                }
                if (cachedFont == null) cachedFont = fallback;
                return cachedFont;
            }
        }

        /// <summary>Creates a full-screen overlay canvas. Higher sortingOrder = drawn on top (HUD uses 10).</summary>
        public static Canvas CreateCanvas(string name, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        /// <summary>A coloured rectangle (Image). raycast=true blocks clicks behind it.</summary>
        public static RectTransform MakePanel(Transform parent, string name, Color color, bool raycast = true)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return go.GetComponent<RectTransform>();
        }

        /// <summary>An empty object with only a RectTransform (useful as a layout container).</summary>
        public static RectTransform MakeEmpty(Transform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        /// <summary>Stretches a RectTransform over its whole parent, with optional padding.</summary>
        public static void Fill(RectTransform rt, float padding = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(padding, padding);
            rt.offsetMax = new Vector2(-padding, -padding);
        }

        /// <summary>Centres a RectTransform in its parent with a fixed size.</summary>
        public static void Center(RectTransform rt, Vector2 size, Vector2 offset = default)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = offset;
        }

        /// <summary>Anchors a RectTransform to a band at the top of its parent.</summary>
        public static void TopBand(RectTransform rt, float height, float topOffset = 0f)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(0f, height);
            rt.anchoredPosition = new Vector2(0f, -topOffset);
        }

        /// <summary>Anchors a RectTransform to a band at the bottom of its parent.</summary>
        public static void BottomBand(RectTransform rt, float height, float bottomOffset = 0f)
        {
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(0f, height);
            rt.anchoredPosition = new Vector2(0f, bottomOffset);
        }

        /// <summary>A text label. Supports rich text such as &lt;b&gt;bold&lt;/b&gt; and &lt;i&gt;italic&lt;/i&gt;.</summary>
        public static Text MakeText(Transform parent, string content, int fontSize, Color color,
                                    TextAnchor align = TextAnchor.UpperLeft, FontStyle style = FontStyle.Normal)
        {
            GameObject go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Text txt = go.AddComponent<Text>();
            txt.font = UIFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = align;
            txt.supportRichText = true;
            txt.raycastTarget = false;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        /// <summary>A clickable button with a centred label. Works inside layout groups (fixed height).</summary>
        public static Button MakeButton(Transform parent, string label, Color background, Color textColor,
                                        Action onClick, float height = 36f, int fontSize = 14)
        {
            GameObject go = new GameObject("Button_" + label, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(160f, height);

            LayoutElement le = go.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;

            Image img = go.AddComponent<Image>();
            img.color = background;

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            cb.pressedColor = new Color(0.80f, 0.80f, 0.80f, 1f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            if (onClick != null) btn.onClick.AddListener(() => onClick());

            Text txt = MakeText(go.transform, label, fontSize, textColor, TextAnchor.MiddleCenter);
            Fill(txt.rectTransform, 6f);
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = 10;
            txt.resizeTextMaxSize = fontSize;
            return btn;
        }

        /// <summary>Adds a vertical layout: children are stacked top to bottom and stretched to full width.</summary>
        public static VerticalLayoutGroup AddVertical(GameObject go, int spacing, int padding)
        {
            VerticalLayoutGroup v = go.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = new RectOffset(padding, padding, padding, padding);
            v.childAlignment = TextAnchor.UpperLeft;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return v;
        }

        /// <summary>Adds a horizontal layout: children side by side, sharing the width.</summary>
        public static HorizontalLayoutGroup AddHorizontal(GameObject go, int spacing, int padding = 0)
        {
            HorizontalLayoutGroup h = go.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.padding = new RectOffset(padding, padding, padding, padding);
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = true;
            h.childForceExpandHeight = true;
            return h;
        }

        /// <summary>Sets the preferred size of an element inside a layout group (-1 = leave unchanged).</summary>
        public static LayoutElement SetLayout(GameObject go, float preferredHeight = -1f, float preferredWidth = -1f,
                                              float flexibleWidth = -1f)
        {
            LayoutElement le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            if (preferredHeight >= 0f) { le.preferredHeight = preferredHeight; le.minHeight = preferredHeight; }
            if (preferredWidth >= 0f) { le.preferredWidth = preferredWidth; le.minWidth = preferredWidth; }
            if (flexibleWidth >= 0f) le.flexibleWidth = flexibleWidth;
            return le;
        }

        /// <summary>
        /// A vertical scroll area that fills its parent. Put children into the returned content transform;
        /// it grows automatically with its children.
        /// </summary>
        /// <summary>
        /// A smartphone drawn in UI: dark body with a metal edge, status bar (time, signal, battery), a notch and a
        /// home bar. Returns the screen, where the app content goes. The phone is centred in its parent.
        /// </summary>
        public static RectTransform MakePhone(Transform parent, Vector2 size, string clock)
        {
            Color bodyColor = new Color(0.07f, 0.07f, 0.08f, 1f);
            RectTransform body = MakePanel(parent, "Phone", bodyColor, false);
            body.anchorMin = body.anchorMax = new Vector2(0.5f, 0.5f);
            body.pivot = new Vector2(0.5f, 0.5f);
            body.sizeDelta = size;
            body.anchoredPosition = Vector2.zero;
            Outline edge = body.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color(0.58f, 0.60f, 0.64f, 1f);
            edge.effectDistance = new Vector2(3f, -3f);
            Shadow drop = body.gameObject.AddComponent<Shadow>();
            drop.effectColor = new Color(0f, 0f, 0f, 0.35f);
            drop.effectDistance = new Vector2(6f, -8f);

            RectTransform status = MakeEmpty(body, "StatusBar");
            status.anchorMin = new Vector2(0f, 1f);
            status.anchorMax = new Vector2(1f, 1f);
            status.pivot = new Vector2(0.5f, 1f);
            status.sizeDelta = new Vector2(0f, 34f);
            status.anchoredPosition = Vector2.zero;
            Text time = MakeText(status, "<b>" + clock + "</b>", 12, Color.white, TextAnchor.MiddleLeft);
            Fill(time.rectTransform);
            time.rectTransform.offsetMin = new Vector2(22f, 0f);
            Text icons = MakeText(status, "<b>5G    76%</b>", 11, Color.white, TextAnchor.MiddleRight);
            Fill(icons.rectTransform);
            icons.rectTransform.offsetMax = new Vector2(-20f, 0f);
            RectTransform notch = MakePanel(status, "Notch", Color.black, false);
            notch.anchorMin = notch.anchorMax = new Vector2(0.5f, 0.5f);
            notch.sizeDelta = new Vector2(84f, 18f);

            RectTransform screen = MakePanel(body, "Screen", Color.white, false);
            screen.anchorMin = Vector2.zero;
            screen.anchorMax = Vector2.one;
            screen.offsetMin = new Vector2(9f, 24f);
            screen.offsetMax = new Vector2(-9f, -34f);

            RectTransform home = MakePanel(body, "HomeBar", new Color(0.85f, 0.85f, 0.88f, 1f), false);
            home.anchorMin = home.anchorMax = new Vector2(0.5f, 0f);
            home.pivot = new Vector2(0.5f, 0f);
            home.sizeDelta = new Vector2(96f, 4f);
            home.anchoredPosition = new Vector2(0f, 9f);
            return screen;
        }

        public static RectTransform MakeScrollArea(Transform parent, Color background, int spacing, int padding)
        {
            RectTransform root = MakePanel(parent, "ScrollArea", background);
            Fill(root);

            ScrollRect scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;

            RectTransform viewport = MakeEmpty(root, "Viewport");
            Fill(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform content = MakeEmpty(viewport, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            AddVertical(content.gameObject, spacing, padding);
            ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            scroll.viewport = viewport;
            scroll.content = content;
            return content;
        }

        /// <summary>A card: a coloured box that stacks its own children vertically.</summary>
        public static RectTransform MakeCard(Transform parent, Color color, int spacing = 6, int padding = 12)
        {
            RectTransform card = MakePanel(parent, "Card", color);
            AddVertical(card.gameObject, spacing, padding);
            return card;
        }

        /// <summary>Destroys every child of a transform (used to rebuild a view).</summary>
        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                GameObject child = t.GetChild(i).gameObject;
                child.SetActive(false); // leaves the layout immediately
                UnityEngine.Object.Destroy(child);
            }
        }

        /// <summary>Formats seconds as mm:ss.</summary>
        public static string FormatTime(float seconds)
        {
            int s = Mathf.Max(0, Mathf.CeilToInt(seconds));
            return $"{s / 60:00}:{s % 60:00}";
        }
    }
}
