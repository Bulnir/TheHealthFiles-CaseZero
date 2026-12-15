using System;
using System.Collections.Generic;
using HealthFiles.PC;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles
{
    /// <summary>
    /// Day 2-4 mode of HealthOS. The monitor opens the plain desktop (no Day 1 shift start), the day's apps
    /// (Photos, DHIO Docs) are real windows of the OS, and other systems (Vito, the evidence picker) can take the Esc key.
    /// </summary>
    public partial class Case01DesktopOS
    {
        private sealed class HostedAppDef
        {
            public string Id, Title, IconKey, MirrorLabel;
            public Color Accent;
            public GameObject Container;
            public GameObject Root;
            public Action OnOpen;
            public Func<bool> TryConsumeEscape;
            public GameObject TaskbarButton;
            public GameObject DesktopIcon;
        }

        private Action pendingAfterOpen;
        private float lastTransitionStart = -10f;
        private float lastEscTime = -10f;
        private RectTransform appWindowBody;
        private RectTransform taskbarRect;
        private Transform taskbarSpacer;
        private readonly Dictionary<string, HostedAppDef> hostedApps = new Dictionary<string, HostedAppDef>();
        private int hostedIconSlot;

        /// <summary>Systems that may use the Esc key before HealthOS closes (Vito's chat, the evidence picker...).
        /// Return true when the key was used.</summary>
        public static readonly List<Func<bool>> EscapeInterceptors = new List<Func<bool>>();

        /// <summary>Raised when the Defender app is opened (Day 4: "Remove VitaPulse Companion").</summary>
        public static event Action OnDefenderOpened;

        /// <summary>Day 4: Vito has taken over the screen. Esc and "step back to office" are locked.</summary>
        public bool IsTakeoverActive { get; set; }

        public RectTransform DesktopRoot => desktopRootRect;
        public Font UiFont => uiFont;
        public Font MonoFont => monoFont;
        public Sprite RoundedSprite => roundedSprite;

        /// <summary>
        /// Days 2-4: opens HealthOS to the clean desktop (same zoom, hum and first-boot chime as Day 1, no Day 1 shift).
        /// afterOpen runs once the desktop is fully visible (used to open Mail or a browser tab).
        /// </summary>
        public void OpenForDay(Action afterOpen = null)
        {
            ExternalAppCount = 0; // Days 2-4 have no PcScreenHost windows any more
            if (IsOpen && !isTransitioning)
            {
                afterOpen?.Invoke();
                return;
            }
            if (isTransitioning && opening)
            {
                if (afterOpen != null) pendingAfterOpen += afterOpen;
                return;
            }
            if (Case01HardwarePanel.Instance != null && Case01HardwarePanel.Instance.IsOpen)
                Case01HardwarePanel.Instance.NotifyExitedPCBackView();

            pendingAfterOpen = afterOpen;
            if (transitionRoutine != null) StopCoroutine(transitionRoutine);
            transitionRoutine = StartCoroutine(OpenRoutine(external: true));

            int today = CampaignStateManager.Instance != null ? CampaignStateManager.Instance.ActiveDay : 0;
            if (today != lastBootChimeDay)
            {
                lastBootChimeDay = today;
                Case01AudioSynth.Instance?.PlayPcPowerOn();
                StartCoroutine(PlayChimeAfter(0.9f));
            }
        }

        /// <summary>
        /// Adds a Day 2-4 app window to HealthOS (Photos, DHIO Docs). The Day 2 panel is moved into the window body;
        /// a taskbar button and (optionally) a desktop icon open it. Safe to call again (updates the callbacks).
        /// </summary>
        public void RegisterHostedApp(string appId, string title, string iconKey, Color accent, GameObject panelRoot,
                                      Action onOpen, string desktopLabel = null, string mirrorLabel = null,
                                      Func<bool> tryConsumeEscape = null)
        {
            if (string.IsNullOrEmpty(appId) || appWindowBody == null) return;
            if (!hostedApps.TryGetValue(appId, out HostedAppDef def))
            {
                def = new HostedAppDef { Id = appId };
                GameObject cont = new GameObject("Container_" + appId);
                cont.transform.SetParent(appWindowBody, false);
                SetFill(cont.AddComponent<RectTransform>(), 0f, 0f);
                cont.SetActive(false);
                def.Container = cont;
                appContainers[appId] = cont;
                hostedApps[appId] = def;
            }
            def.Title = title;
            def.IconKey = string.IsNullOrEmpty(iconKey) ? "files" : iconKey;
            def.Accent = accent;
            def.OnOpen = onOpen;
            def.TryConsumeEscape = tryConsumeEscape;
            def.MirrorLabel = string.IsNullOrEmpty(mirrorLabel) ? title.ToUpperInvariant() : mirrorLabel;

            if (panelRoot != null && def.Root != panelRoot)
            {
                def.Root = panelRoot;
                PcHostedContent.Mount(panelRoot, def.Container.GetComponent<RectTransform>());
            }

            if (def.TaskbarButton == null && taskbarRect != null) def.TaskbarButton = BuildHostedTaskbarButton(def);
            if (!string.IsNullOrEmpty(desktopLabel) && def.DesktopIcon == null) def.DesktopIcon = BuildHostedDesktopIcon(def, desktopLabel);
        }

        /// <summary>Shows or hides a hosted app's taskbar button and desktop icon (for example Docs only on Day 4).</summary>
        public void SetHostedAppVisible(string appId, bool visible)
        {
            if (!hostedApps.TryGetValue(appId, out HostedAppDef def)) return;
            if (def.TaskbarButton != null) def.TaskbarButton.SetActive(visible);
            if (def.DesktopIcon != null) def.DesktopIcon.SetActive(visible);
            if (!visible && ActiveAppId == appId) MinimizeToDesktop(false);
        }

        public bool HasHostedApp(string appId) => hostedApps.ContainsKey(appId);

        private bool TryOpenHostedApp(string appId)
        {
            if (!hostedApps.TryGetValue(appId, out HostedAppDef def)) return false;
            def.OnOpen?.Invoke();
            return true;
        }

        private string HostedTitleFor(string appId) =>
            hostedApps.TryGetValue(appId, out HostedAppDef def) ? def.Title : GetWindowTitle(appId);

        private Color HostedAccentFor(string appId) =>
            hostedApps.TryGetValue(appId, out HostedAppDef def) ? def.Accent : GetAppAccent(appId);

        private string HostedIconFor(string appId) =>
            hostedApps.TryGetValue(appId, out HostedAppDef def) ? def.IconKey : appId;

        private string HostedMirrorLabel()
        {
            if (hostedApps.TryGetValue(ActiveAppId, out HostedAppDef def)) return def.MirrorLabel;
            if (ActiveAppId == "browser" && Case01WorkstationUI.Instance != null)
            {
                string site = Case01WorkstationUI.Instance.ActiveHostedTabTitle;
                if (!string.IsNullOrEmpty(site)) return site.ToUpperInvariant();
            }
            return null;
        }

        private void OnDefenderOpenedForDay() => OnDefenderOpened?.Invoke();

        /// <summary>A hosted app pressed its own Close button: back to the desktop instead of an empty window.</summary>
        private void MonitorHostedApps()
        {
            if (string.IsNullOrEmpty(ActiveAppId)) return;
            if (!hostedApps.TryGetValue(ActiveAppId, out HostedAppDef def) || def.Root == null) return;
            if (!def.Root.activeSelf) MinimizeToDesktop(false);
        }

        private bool TryConsumeDayEscape()
        {
            if (IsTakeoverActive)
            {
                ShowOSToast("Screen locked", "VitaPulse Companion has taken over this screen. Answer Vito first.", false, null);
                return true;
            }
            for (int i = EscapeInterceptors.Count - 1; i >= 0; i--)
            {
                Func<bool> f = EscapeInterceptors[i];
                if (f == null) { EscapeInterceptors.RemoveAt(i); continue; }
                bool used;
                try { used = f(); }
                catch (MissingReferenceException) { EscapeInterceptors.RemoveAt(i); continue; }
                if (used)
                {
                    SoundManager.Instance?.Play("ui_click", 0.3f);
                    return true;
                }
            }
            if (hostedApps.TryGetValue(ActiveAppId, out HostedAppDef def) && def.TryConsumeEscape != null && def.TryConsumeEscape())
            {
                SoundManager.Instance?.Play("ui_click", 0.3f);
                return true;
            }
            return false;
        }

        private GameObject BuildHostedTaskbarButton(HostedAppDef def)
        {
            string appId = def.Id;
            RectTransform rt = MakePanel(taskbarRect, "Task_" + appId, new Color(0.11f, 0.14f, 0.20f, 0.92f), true, true);
            SetFixedWidth(rt.gameObject, 52f);
            if (taskbarSpacer != null) rt.SetSiblingIndex(taskbarSpacer.GetSiblingIndex());
            Button btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = rt.GetComponent<Image>();
            btn.onClick.AddListener(() =>
            {
                if (ActiveAppId == appId) MinimizeToDesktop(true);
                else OpenApp(appId);
            });
            rt.gameObject.AddComponent<UIHoverFX>().Configure(1.07f);

            Color accent = def.Accent;
            RectTransform badgeBg = MakePanel(rt, "AppIconBadge", new Color(accent.r * 0.85f, accent.g * 0.85f, accent.b * 0.85f, 1f), false, true);
            badgeBg.anchorMin = badgeBg.anchorMax = new Vector2(0.5f, 0.5f);
            badgeBg.pivot = new Vector2(0.5f, 0.5f);
            badgeBg.sizeDelta = new Vector2(34f, 34f);
            badgeBg.anchoredPosition = new Vector2(0f, 1f);
            Image ic = Case01IconLibrary.AttachIcon(badgeBg, def.IconKey, 22f, Color.white);
            ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            ic.rectTransform.anchoredPosition = Vector2.zero;

            RectTransform ul = MakePanel(rt, "ActivePill", Case01Palette.FocusCyan, false, true);
            ul.anchorMin = new Vector2(0.24f, 0f); ul.anchorMax = new Vector2(0.76f, 0f);
            ul.pivot = new Vector2(0.5f, 0f); ul.sizeDelta = new Vector2(0f, 3f); ul.anchoredPosition = new Vector2(0f, 2f);
            ul.gameObject.SetActive(false);

            AttachTaskbarTooltip(rt, def.Title.Split('—')[0].Trim());
            taskbarAppBtns[appId] = btn;
            taskbarAppBgs[appId] = rt.GetComponent<Image>();
            taskbarUnderlines[appId] = ul.gameObject;
            return rt.gameObject;
        }

        private GameObject BuildHostedDesktopIcon(HostedAppDef def, string label)
        {
            string appId = def.Id;
            Vector2 pos = new Vector2(376f, -38f - 168f * hostedIconSlot);
            hostedIconSlot++;
            RectTransform rt = MakePanel(desktopRootRect, "Icon_" + appId, new Color(0.07f, 0.10f, 0.16f, 0.50f), true, true);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(142f, 144f); rt.anchoredPosition = pos;
            // keep icons behind the window chrome and the taskbar
            if (appWindowFrame != null) rt.SetSiblingIndex(appWindowFrame.transform.GetSiblingIndex());
            Button btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = rt.GetComponent<Image>();
            btn.onClick.AddListener(() => OpenApp(appId));
            rt.gameObject.AddComponent<UIHoverFX>().Configure(1.04f, rt.GetComponent<Image>(), new Color(0.14f, 0.20f, 0.30f, 0.80f));

            RectTransform tile = MakePanel(rt, "Tile", new Color(def.Accent.r * 0.55f, def.Accent.g * 0.55f, def.Accent.b * 0.55f, 1f), false, true);
            tile.anchorMin = tile.anchorMax = new Vector2(0.5f, 1f); tile.pivot = new Vector2(0.5f, 1f);
            tile.sizeDelta = new Vector2(74f, 74f); tile.anchoredPosition = new Vector2(0f, -12f);
            Case01IconLibrary.AttachIcon(tile, def.IconKey, 46f, Color.white);

            Text lbl = MakeText(rt, "Label", label, 15, Case01Palette.TextLight, TextAnchor.UpperCenter, true);
            RectTransform lRt = lbl.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0f, 0f); lRt.anchorMax = new Vector2(1f, 0f); lRt.pivot = new Vector2(0.5f, 0f);
            lRt.sizeDelta = new Vector2(0f, 44f); lRt.anchoredPosition = new Vector2(0f, 6f);
            return rt.gameObject;
        }
    }
}
