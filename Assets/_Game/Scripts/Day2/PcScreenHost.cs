using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles.Day2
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
        private const float TitleBarHeight = 38f;
        private const float FramePad = 4f;
        private const float TaskbarHeight = 44f;   // 64px HealthOS taskbar on 1080p = ~43px on 720p canvas
        private const float DesktopDim = 0.0f;

        private RectTransform window;
        private RectTransform chrome;
        private Vector2 baseOffset;
        private Vector2 baseSize;
        private Image dimImage;
        private Color dimColor;
        private bool counted;
        private bool maximize = true;
        private Text titleLabel;

        /// <summary>Adds the HealthOS frame to an app root that has a centred child called "Window".</summary>
        /// <param name="maximize">true: the app fills the HealthOS desktop (browser pages). false: the app keeps its
        /// own size and sits in the middle of the desktop as a small app window (Vito, VitaPulse settings).</param>
        public static PcScreenHost Attach(GameObject root, string title, string iconAppId, bool maximize = true)
        {
            if (root == null) return null;
            PcScreenHost host = root.GetComponent<PcScreenHost>();
            if (host == null) host = root.AddComponent<PcScreenHost>();
            host.maximize = maximize;
            host.Build(title, iconAppId);
            return host;
        }

        /// <summary>Changes the text in the HealthOS title bar.</summary>
        public void SetTitle(string title)
        {
            if (titleLabel != null) titleLabel.text = "<b>" + title + "</b>";
        }

        private void Build(string title, string iconAppId)
        {
            if (chrome != null) return;
            window = transform.Find("Window") as RectTransform;
            dimImage = GetComponent<Image>();
            if (dimImage != null) dimColor = dimImage.color;
            if (window == null) return;

            baseOffset = window.anchoredPosition;
            baseSize = window.sizeDelta;
            Vector2 size = baseSize;

            chrome = CaseUI.MakePanel(transform, "HealthOSWindowFrame", Case01Palette.GlassDark, false);
            chrome.anchorMin = chrome.anchorMax = new Vector2(0.5f, 0.5f);
            chrome.pivot = new Vector2(0.5f, 0.5f);
            chrome.sizeDelta = new Vector2(size.x + FramePad * 2f, size.y + TitleBarHeight + FramePad * 2f);
            chrome.SetSiblingIndex(window.GetSiblingIndex()); // behind the app content
            Outline outline = chrome.gameObject.AddComponent<Outline>();
            outline.effectColor = Case01Palette.GlassBorder;
            outline.effectDistance = new Vector2(2f, -2f);

            RectTransform bar = CaseUI.MakePanel(chrome, "TitleBar", Case01Palette.GlassElevated, false);
            CaseUI.TopBand(bar, TitleBarHeight);

            Image icon = Case01IconLibrary.AttachIcon(bar, iconAppId, 22f, Color.white);
            if (icon != null)
            {
                RectTransform irt = icon.rectTransform;
                irt.anchorMin = irt.anchorMax = new Vector2(0f, 0.5f);
                irt.pivot = new Vector2(0f, 0.5f);
                irt.anchoredPosition = new Vector2(16f, 0f);
            }

            Text label = CaseUI.MakeText(bar, "<b>" + title + "</b>", 16, Case01Palette.TextLight, TextAnchor.MiddleLeft);
            titleLabel = label;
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
            chrome.localScale = Vector3.one;
            window.localScale = Vector3.one;
            if (onDesktop && !maximize)
            {
                // A small app window in the middle of the HealthOS desktop, above the taskbar.
                // LateUpdate keeps the frame around the app when the app changes its own height.
                chrome.anchorMin = chrome.anchorMax = new Vector2(0.5f, 0.5f);
                chrome.pivot = new Vector2(0.5f, 0.5f);
                window.anchorMin = window.anchorMax = new Vector2(0.5f, 0.5f);
                window.pivot = new Vector2(0.5f, 0.5f);
                window.sizeDelta = new Vector2(baseSize.x, window.sizeDelta.y);
                window.anchoredPosition = new Vector2(baseOffset.x, baseOffset.y + TaskbarHeight * 0.5f - TitleBarHeight * 0.5f);
                FitChromeToWindow();
            }
            else if (onDesktop)
            {
                // Fullscreen maximized window inside HealthOS, sitting cleanly above the bottom taskbar (just like Day 1).
                chrome.anchorMin = Vector2.zero;
                chrome.anchorMax = Vector2.one;
                chrome.pivot = new Vector2(0.5f, 0.5f);
                chrome.offsetMin = new Vector2(0f, TaskbarHeight);
                chrome.offsetMax = Vector2.zero;

                window.anchorMin = Vector2.zero;
                window.anchorMax = Vector2.one;
                window.pivot = new Vector2(0.5f, 0.5f);
                window.offsetMin = new Vector2(FramePad, TaskbarHeight + FramePad);
                window.offsetMax = new Vector2(-FramePad, -(TitleBarHeight + FramePad));
            }
            else
            {
                window.anchorMin = window.anchorMax = new Vector2(0.5f, 0.5f);
                window.pivot = new Vector2(0.5f, 0.5f);
                window.sizeDelta = baseSize;
                window.anchoredPosition = baseOffset;
            }
        }

        private void LateUpdate()
        {
            if (!maximize && chrome != null && chrome.gameObject.activeSelf) FitChromeToWindow();
        }

        private void FitChromeToWindow()
        {
            Vector2 size = window.rect.size;
            chrome.sizeDelta = new Vector2(size.x + FramePad * 2f, size.y + TitleBarHeight + FramePad * 2f);
            chrome.anchoredPosition = window.anchoredPosition + new Vector2(0f, TitleBarHeight * 0.5f);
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
            // Back to the normal overlay layout: a panel that is only sometimes on the PC (the shared call window,
            // which shows Vito on the PC but people on calls) must not keep the HealthOS frame.
            Layout(false);
            if (dimImage != null) dimImage.color = dimColor;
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
