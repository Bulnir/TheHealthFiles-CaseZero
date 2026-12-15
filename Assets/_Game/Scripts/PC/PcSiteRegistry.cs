using System;
using System.Collections.Generic;
using UnityEngine;

namespace HealthFiles.PC
{
    /// <summary>One page of a hosted site (a Day 2-4 panel shown inside a HealthWire Browser tab).</summary>
    public sealed class PcSitePage
    {
        public string Id;
        public string Url;                  // full address shown in the address bar
        public GameObject Root;             // Day 2 panel root (dim panel with a "Window" child)
        public Action Open;                 // controller opens the panel in the right mode
        public Action Hide;                 // controller closes the panel (default: Root.SetActive(false))
        public Func<bool> IsAvailable;      // null = always
        public string UnavailableTitle = "Page not available";
        public string UnavailableBody = "There is nothing new here yet.";
        public Func<bool> TryConsumeEscape; // closes a card inside the page first
        public bool AlwaysReopen;           // the panel is shared by several sites: run Open on every tab switch
    }

    /// <summary>A website the investigator can open in the real HealthOS browser on Days 2-4.</summary>
    public sealed class PcSite
    {
        public string Id;
        public string TabTitle;
        public string FaviconHost;          // used for the favicon colour/letter (Case01WorkstationUI.FaviconColor)
        public bool CertValid = true;
        public string CertText;             // body of the padlock box
        public Action OnReportFake;         // fake sites: "Report fake site" in the padlock box
        public Func<bool> IsReported;       // hides the report button once used
        public Action OnCertInspected;      // e.g. a Clickora clue hidden in the certificate
        public string BookmarkLabel;        // shown in the bookmarks bar when ShowBookmark() is true
        public Func<bool> ShowBookmark;
        public readonly List<PcSitePage> Pages = new List<PcSitePage>();

        public PcSitePage GetPage(string pageId)
        {
            if (Pages.Count == 0) return null;
            if (string.IsNullOrEmpty(pageId)) return Pages[0];
            foreach (PcSitePage p in Pages) if (p.Id == pageId) return p;
            return Pages[0];
        }

        public PcSite AddPage(PcSitePage page)
        {
            if (page != null) Pages.Add(page);
            return this;
        }
    }

    /// <summary>
    /// registry of the Day 2-4 "websites". Day controllers register their panels here; Mail links, bookmarks and
    /// HealthFind results call Open(siteId, pageId), which opens HealthOS (if needed), the browser and the right tab.
    /// Without the 3D office (Day 2/Day 3/Day 4 test scenes) Open just runs the page's own Open (old overlay behaviour).
    /// </summary>
    public static class PcSiteRegistry
    {
        private static readonly Dictionary<string, PcSite> sites = new Dictionary<string, PcSite>(StringComparer.OrdinalIgnoreCase);

        /// <summary>(siteId, pageId) after a page became visible in the browser.</summary>
        public static event Action<string, string> OnSiteOpened;

        public static IEnumerable<PcSite> All => sites.Values;

        public static void Register(PcSite site)
        {
            if (site == null || string.IsNullOrEmpty(site.Id)) return;
            sites[site.Id] = site;
        }

        public static void Unregister(string siteId)
        {
            if (!string.IsNullOrEmpty(siteId)) sites.Remove(siteId);
        }

        public static PcSite Get(string siteId)
        {
            if (string.IsNullOrEmpty(siteId)) return null;
            return sites.TryGetValue(siteId, out PcSite s) ? s : null;
        }

        /// <summary>True when the real HealthOS desktop and browser exist (the 3D office scene).</summary>
        public static bool HasHealthOS => Case01DesktopOS.Instance != null && Case01WorkstationUI.Instance != null;

        /// <summary>Opens a site page in the HealthWire Browser (opens the PC first when needed).</summary>
        public static bool Open(string siteId, string pageId = null)
        {
            PcSite site = Get(siteId);
            if (site == null)
            {
                Debug.LogWarning($"[PC] Unknown site '{siteId}'.");
                return false;
            }
            PcSitePage page = site.GetPage(pageId);
            if (page == null) return false;

            if (page.IsAvailable != null && !page.IsAvailable())
            {
                Case01DesktopOS.Instance?.ShowOSToast(page.UnavailableTitle, page.UnavailableBody, false, null);
                SoundManager.Instance?.Play("ui_click", 0.3f);
                return false;
            }

            if (!HasHealthOS)
            {
                page.Open?.Invoke();
                OnSiteOpened?.Invoke(site.Id, page.Id);
                return true;
            }

            Case01DesktopOS os = Case01DesktopOS.Instance;
            Action show = () =>
            {
                os.OpenApp("browser", playSound: false);
                Case01WorkstationUI.Instance.ShowHostedSite(site, page);
                OnSiteOpened?.Invoke(site.Id, page.Id);
            };
            if (os.IsOpen && !os.IsTransitioning) show();
            else os.OpenForDay(show);
            return true;
        }

        /// <summary>Called by the browser after a hosted page became visible (also for tab switches).</summary>
        internal static void RaiseOpened(string siteId, string pageId) => OnSiteOpened?.Invoke(siteId, pageId);

        public static void Clear() => sites.Clear();
    }
}
