using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles.PC
{
    /// <summary>
    /// moves a Day 2-4 panel (built on a 1280x720 Day 2 canvas) into a container of the 1920x1080 HealthOS
    /// desktop (a browser tab, the Photos app, the Docs app). The panel keeps its own logic; it only gets a new parent,
    /// a scaled root so its 720p sizes look the same, a see-through dim and a stretched "Window".
    /// Unmount puts everything back (test scenes without the office keep the old overlay layout).
    /// </summary>
    [DisallowMultipleComponent]
    public class PcHostedContent : MonoBehaviour
    {
        /// <summary>Day 2 canvases use 1280x720, HealthOS uses 1920x1080 (both match 0.5): 1 Day 2 unit = 1.5 HealthOS units.</summary>
        public const float CaseCanvasToDesktopScale = 1.5f;

        private Transform originalParent;
        private int originalSibling;
        private RectTransform rootRect;
        private Vector2 rootAnchorMin, rootAnchorMax, rootOffsetMin, rootOffsetMax, rootPivot;

        private RectTransform window;
        private Vector2 winAnchorMin, winAnchorMax, winPivot, winSize, winPos;

        private Image dim;
        private Color dimColor;
        private bool dimRaycast;

        private RectTransform scaledRoot;
        private RectTransform host;
        private Vector2 lastHostSize = new Vector2(-1f, -1f);

        public bool IsMounted => scaledRoot != null;
        public RectTransform Host => host;

        /// <summary>Mounts a Day 2 panel root (dim panel with a "Window" child) into a HealthOS container.</summary>
        public static PcHostedContent Mount(GameObject panelRoot, RectTransform hostContainer, string windowChild = "Window")
        {
            if (panelRoot == null || hostContainer == null) return null;
            PcHostedContent hc = panelRoot.GetComponent<PcHostedContent>();
            if (hc == null) hc = panelRoot.AddComponent<PcHostedContent>();
            hc.DoMount(hostContainer, windowChild);
            return hc;
        }

        private void DoMount(RectTransform hostContainer, string windowChild)
        {
            if (IsMounted)
            {
                if (host == hostContainer) return;
                DoUnmount();
            }

            // A panel that was framed by the old PcScreenHost must not open HealthOS as an "external app" any more.
            var legacy = GetComponent<HealthFiles.Day2.PcScreenHost>();
            if (legacy != null) Destroy(legacy);

            rootRect = transform as RectTransform;
            originalParent = transform.parent;
            originalSibling = transform.GetSiblingIndex();
            if (rootRect != null)
            {
                rootAnchorMin = rootRect.anchorMin; rootAnchorMax = rootRect.anchorMax;
                rootOffsetMin = rootRect.offsetMin; rootOffsetMax = rootRect.offsetMax; rootPivot = rootRect.pivot;
            }

            window = transform.Find(windowChild) as RectTransform;
            if (window != null)
            {
                winAnchorMin = window.anchorMin; winAnchorMax = window.anchorMax; winPivot = window.pivot;
                winSize = window.sizeDelta; winPos = window.anchoredPosition;
            }

            dim = GetComponent<Image>();
            if (dim != null) { dimColor = dim.color; dimRaycast = dim.raycastTarget; }

            host = hostContainer;
            GameObject sr = new GameObject("HostedScaledRoot_" + name, typeof(RectTransform));
            sr.transform.SetParent(hostContainer, false);
            scaledRoot = sr.GetComponent<RectTransform>();
            scaledRoot.anchorMin = scaledRoot.anchorMax = new Vector2(0.5f, 0.5f);
            scaledRoot.pivot = new Vector2(0.5f, 0.5f);
            scaledRoot.localScale = new Vector3(CaseCanvasToDesktopScale, CaseCanvasToDesktopScale, 1f);
            // RectMask2D keeps pop-ups and long lists inside the tab.
            sr.AddComponent<RectMask2D>();
            FitScaledRoot(true);

            transform.SetParent(scaledRoot, false);
            if (rootRect != null)
            {
                rootRect.anchorMin = Vector2.zero; rootRect.anchorMax = Vector2.one;
                rootRect.pivot = new Vector2(0.5f, 0.5f);
                rootRect.offsetMin = Vector2.zero; rootRect.offsetMax = Vector2.zero;
            }
            if (dim != null)
            {
                Color c = dim.color; c.a = 0f; dim.color = c;
                dim.raycastTarget = true; // still blocks clicks to the page behind inside this tab
            }
            if (window != null)
            {
                window.anchorMin = Vector2.zero; window.anchorMax = Vector2.one;
                window.pivot = new Vector2(0.5f, 0.5f);
                window.offsetMin = Vector2.zero; window.offsetMax = Vector2.zero;
            }
        }

        /// <summary>Puts the panel back on its own Day 2 canvas with its old layout.</summary>
        public void Unmount() => DoUnmount();

        private void DoUnmount()
        {
            if (!IsMounted) return;
            if (originalParent != null)
            {
                transform.SetParent(originalParent, false);
                transform.SetSiblingIndex(Mathf.Min(originalSibling, originalParent.childCount - 1));
            }
            if (rootRect != null)
            {
                rootRect.anchorMin = rootAnchorMin; rootRect.anchorMax = rootAnchorMax; rootRect.pivot = rootPivot;
                rootRect.offsetMin = rootOffsetMin; rootRect.offsetMax = rootOffsetMax;
            }
            if (window != null)
            {
                window.anchorMin = winAnchorMin; window.anchorMax = winAnchorMax; window.pivot = winPivot;
                window.sizeDelta = winSize; window.anchoredPosition = winPos;
            }
            if (dim != null) { dim.color = dimColor; dim.raycastTarget = dimRaycast; }
            if (scaledRoot != null) Destroy(scaledRoot.gameObject);
            scaledRoot = null;
            host = null;
        }

        private void LateUpdate() => FitScaledRoot(false);

        private void FitScaledRoot(bool force)
        {
            if (scaledRoot == null || host == null) return;
            Vector2 size = host.rect.size;
            if (!force && (size - lastHostSize).sqrMagnitude < 0.25f) return;
            lastHostSize = size;
            scaledRoot.sizeDelta = new Vector2(size.x / CaseCanvasToDesktopScale, size.y / CaseCanvasToDesktopScale);
            scaledRoot.anchoredPosition = Vector2.zero;
        }

        private void OnDestroy()
        {
            if (scaledRoot != null) Destroy(scaledRoot.gameObject);
        }
    }
}
