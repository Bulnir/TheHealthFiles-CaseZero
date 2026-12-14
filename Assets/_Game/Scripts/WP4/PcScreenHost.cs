using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles.WP4
{
    /// <summary>
    /// Shows a Day 2-3 PC app (Sofia's HealthGram and comment audit, Daniel's mail screenshot and the San Rocco
    /// portal) as a window on the same HealthOS desktop that Day 1 uses. Opening the app zooms into the monitor and
    /// brings up HealthOS (desktop, taskbar, monitor hum); closing the last open app goes back to the office.
    /// The app keeps its own content and gets the HealthOS window frame (dark glass, title bar, icon) around it.
    /// Outside the 3D office (test scenes) nothing changes: the app stays a normal overlay.
    /// </summary>
    public class PcScreenHost : MonoBehaviour
    {
        private const float TitleBarHeight = 46f;
        private const float FramePad = 8f;
        private const float TaskbarLift = 37f;   // half of the HealthOS taskbar, so the window sits above it
        private const float DesktopDim = 0.12f;

        private RectTransform window;
        private RectTransform chrome;
        private Vector2 baseOffset;
        private Image dimImage;
        private Color dimColor;
        private bool counted;

        /// <summary>Adds the HealthOS frame to an app root that has a centred child called "Window".</summary>
        public static void Attach(GameObject root, string title, string iconAppId)
        {
            if (root == null) return;
            PcScreenHost host = root.GetComponent<PcScreenHost>();
            if (host == null) host = root.AddComponent<PcScreenHost>();
            host.Build(title, iconAppId);
        }

        private void Build(string title, string iconAppId)
        {
            if (chrome != null) return;
            window = transform.Find("Window") as RectTransform;
            dimImage = GetComponent<Image>();
            if (dimImage != null) dimColor = dimImage.color;
            if (window == null) return;

            baseOffset = window.anchoredPosition;
            Vector2 size = window.sizeDelta;

            chrome = WP4UI.MakePanel(transform, "HealthOSWindowFrame", Case01Palette.GlassDark, false);
            chrome.anchorMin = chrome.anchorMax = new Vector2(0.5f, 0.5f);
            chrome.pivot = new Vector2(0.5f, 0.5f);
            chrome.sizeDelta = new Vector2(size.x + FramePad * 2f, size.y + TitleBarHeight + FramePad * 2f);
            chrome.SetSiblingIndex(window.GetSiblingIndex()); // behind the app content
            Outline outline = chrome.gameObject.AddComponent<Outline>();
            outline.effectColor = Case01Palette.GlassBorder;
            outline.effectDistance = new Vector2(2f, -2f);

            RectTransform bar = WP4UI.MakePanel(chrome, "TitleBar", Case01Palette.GlassElevated, false);
            WP4UI.TopBand(bar, TitleBarHeight);

            Image icon = Case01IconLibrary.AttachIcon(bar, iconAppId, 22f, Color.white);
            if (icon != null)
            {
                RectTransform irt = icon.rectTransform;
                irt.anchorMin = irt.anchorMax = new Vector2(0f, 0.5f);
                irt.pivot = new Vector2(0f, 0.5f);
                irt.anchoredPosition = new Vector2(16f, 0f);
            }

            Text label = WP4UI.MakeText(bar, "<b>" + title + "</b>", 16, Case01Palette.TextLight, TextAnchor.MiddleLeft);
            RectTransform lrt = label.rectTransform;
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(50f, 0f);
            lrt.offsetMax = new Vector2(-16f, 0f);

            Layout(false);
        }

        private void Layout(bool onDesktop)
        {
            if (window == null || chrome == null) return;
            chrome.gameObject.SetActive(onDesktop);
            float lift = onDesktop ? TaskbarLift : 0f;
            float down = onDesktop ? TitleBarHeight * 0.5f : 0f;
            chrome.anchoredPosition = baseOffset + new Vector2(0f, lift);
            window.anchoredPosition = baseOffset + new Vector2(0f, lift - down);
        }

        private void OnEnable()
        {
            Case01DesktopOS os = Case01DesktopOS.Instance;
            bool onDesktop = os != null && window != null;
            Layout(onDesktop);
            if (dimImage != null) dimImage.color = onDesktop ? new Color(0f, 0f, 0f, DesktopDim) : dimColor;
            if (!onDesktop) return;

            counted = true;
            Case01DesktopOS.ExternalAppCount++;
            os.OpenForExternalApp();
        }

        private void OnDisable()
        {
            if (!counted) return;
            counted = false;
            Case01DesktopOS.ExternalAppCount = Mathf.Max(0, Case01DesktopOS.ExternalAppCount - 1);
            Case01DesktopOS os = Case01DesktopOS.Instance;
            // Wait one frame: an app often closes and the next one opens straight away (HealthGram → comments).
            if (os != null && os.isActiveAndEnabled) os.StartCoroutine(CloseIfNoAppNextFrame());
        }

        private static IEnumerator CloseIfNoAppNextFrame()
        {
            yield return null;
            if (Case01DesktopOS.ExternalAppCount == 0 && Case01DesktopOS.Instance != null)
                Case01DesktopOS.Instance.CloseAfterExternalApp();
        }
    }
}
