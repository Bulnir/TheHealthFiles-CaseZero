using System.Collections.Generic;
using HealthFiles.PC;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles
{
    /// <summary>
    /// Day 2-4 websites (HealthGram, vitapulse.app, San Rocco portals, MDHA directory) live inside the real
    /// HealthWire Browser. Each site gets a tab (favicon, title, close button), the address bar and padlock follow the
    /// site, back/forward remember hosted pages, and the bookmarks bar shows the day's sites.
    /// </summary>
    public partial class Case01WorkstationUI
    {
        private sealed class HostedTab
        {
            public string SiteId;
            public GameObject Go;
            public Image Bg;
            public Text Label;
        }

        private Transform hostedTabStrip;
        private RectTransform hostedViewport;
        private CanvasGroup hostedViewportGroup;
        private readonly Dictionary<string, RectTransform> hostedSiteContainers = new Dictionary<string, RectTransform>();
        private readonly Dictionary<string, string> hostedLastPage = new Dictionary<string, string>();
        private readonly List<HostedTab> hostedTabs = new List<HostedTab>();
        private string activeHostedSiteId = "";
        private string activeHostedPageId = "";
        private readonly Stack<string> backHostedKeys = new Stack<string>();
        private readonly Stack<string> forwardHostedKeys = new Stack<string>();

        private RectTransform bookmarkBarRect;
        private readonly List<GameObject> day1BookmarkChips = new List<GameObject>();
        private readonly List<GameObject> dayBookmarkChips = new List<GameObject>();
        private string bookmarkSignature = "";

        private const int MaxHostedTabs = 4;

        public bool IsOnHostedPage => viewMode == BrowserViewMode.HostedPage;
        public string ActiveHostedSiteId => IsOnHostedPage ? activeHostedSiteId : "";
        public string ActiveHostedPageId => IsOnHostedPage ? activeHostedPageId : "";

        public string ActiveHostedTabTitle
        {
            get
            {
                if (!IsOnHostedPage) return null;
                PcSite s = PcSiteRegistry.Get(activeHostedSiteId);
                return s != null ? s.TabTitle : null;
            }
        }

        public bool IsHostedSiteOpen(string siteId) => hostedTabs.Exists(t => t.SiteId == siteId);

        private static int CurrentDay => CampaignStateManager.Instance != null ? CampaignStateManager.Instance.ActiveDay : 1;

        // ------------------------------------------------------------------ building (called from BuildBrowserUI)

        private void BuildHostedTabStrip(Transform tabStrip)
        {
            GameObject go = new GameObject("HostedTabs", typeof(RectTransform));
            go.transform.SetParent(tabStrip, false);
            HorizontalLayoutGroup h = go.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 6; h.childControlWidth = true; h.childForceExpandWidth = false;
            h.childControlHeight = true; h.childForceExpandHeight = true;
            LayoutElement le = go.AddComponent<LayoutElement>();
            le.flexibleWidth = 0f;
            hostedTabStrip = go.transform;
        }

        private void BuildHostedViewport(Transform viewport)
        {
            RectTransform vp = MakePanel(viewport, "HostedSiteViewport", new Color(0.96f, 0.96f, 0.97f, 1f), false, false);
            SetFill(vp, 0f, 0f);
            hostedViewport = vp;
            hostedViewportGroup = vp.gameObject.AddComponent<CanvasGroup>();
            SetGroupVisible(hostedViewportGroup, false);
        }

        private void CaptureDay1Bookmarks(RectTransform bmBar)
        {
            bookmarkBarRect = bmBar;
            day1BookmarkChips.Clear();
            foreach (Transform c in bmBar) day1BookmarkChips.Add(c.gameObject);
        }

        private static void SetGroupVisible(CanvasGroup g, bool visible)
        {
            if (g == null) return;
            g.alpha = visible ? 1f : 0f;
            g.blocksRaycasts = visible;
            g.interactable = visible;
        }

        // ------------------------------------------------------------------ public API

        /// <summary>Shows a hosted page in its tab (called by PcSiteRegistry.Open; always runs the page's Open).</summary>
        public void ShowHostedSite(PcSite site, PcSitePage page)
        {
            if (site == null || page == null || hostedViewport == null) return;
            ActivateHosted(site, page, recordHistory: true, runOpen: true);
        }

        /// <summary>Closes a site's tab (its pages are hidden; timers inside them pause).</summary>
        public void CloseHostedTab(string siteId)
        {
            HostedTab tab = hostedTabs.Find(t => t.SiteId == siteId);
            if (tab == null) return;
            PcSite site = PcSiteRegistry.Get(siteId);
            hostedSiteContainers.TryGetValue(siteId, out RectTransform siteCont);
            if (site != null)
            {
                foreach (PcSitePage p in site.Pages)
                {
                    // A panel shared by several sites may currently live in another tab: leave it alone.
                    if (p.Root != null && siteCont != null && !p.Root.transform.IsChildOf(siteCont)) continue;
                    HidePage(p);
                }
            }
            if (tab.Go != null) Destroy(tab.Go);
            hostedTabs.Remove(tab);
            if (hostedSiteContainers.TryGetValue(siteId, out RectTransform cont) && cont != null)
                SetGroupVisible(cont.GetComponent<CanvasGroup>(), false);
            SoundManager.Instance?.Play("ui_click", 0.35f);
            if (IsOnHostedPage && activeHostedSiteId == siteId)
            {
                activeHostedSiteId = "";
                activeHostedPageId = "";
                NavigateTo(BrowserViewMode.SearchHome, recordHistory: false);
            }
            else RefreshAll();
        }

        // ------------------------------------------------------------------ internals

        private RectTransform GetSiteContainer(PcSite site)
        {
            if (hostedSiteContainers.TryGetValue(site.Id, out RectTransform cont) && cont != null) return cont;
            GameObject go = new GameObject("Site_" + site.Id, typeof(RectTransform));
            go.transform.SetParent(hostedViewport, false);
            cont = go.GetComponent<RectTransform>();
            SetFill(cont, 0f, 0f);
            CanvasGroup g = go.AddComponent<CanvasGroup>();
            SetGroupVisible(g, false);
            hostedSiteContainers[site.Id] = cont;
            return cont;
        }

        private static void HidePage(PcSitePage p)
        {
            if (p == null || p.Root == null || !p.Root.activeSelf) return;
            if (p.Hide != null) p.Hide();
            else p.Root.SetActive(false);
        }

        private void ActivateHosted(PcSite site, PcSitePage page, bool recordHistory, bool runOpen)
        {
            RectTransform cont = GetSiteContainer(site);
            foreach (PcSitePage p in site.Pages)
            {
                if (p.Root != null) PcHostedContent.Mount(p.Root, cont);
            }

            string newKey = site.Id + "|" + page.Id;
            string oldKey = activeHostedSiteId + "|" + activeHostedPageId;
            bool changed = viewMode != BrowserViewMode.HostedPage || newKey != oldKey;
            if (recordHistory && changed)
            {
                backStack.Push(viewMode);
                backHostedKeys.Push(IsOnHostedPage ? oldKey : "");
                forwardStack.Clear();
                forwardHostedKeys.Clear();
            }

            EnsureTab(site);
            activeHostedSiteId = site.Id;
            activeHostedPageId = page.Id;
            hostedLastPage[site.Id] = page.Id;

            foreach (var kv in hostedSiteContainers)
                SetGroupVisible(kv.Value != null ? kv.Value.GetComponent<CanvasGroup>() : null, kv.Key == site.Id);

            foreach (PcSitePage p in site.Pages)
            {
                if (p != page) HidePage(p);
            }
            if (runOpen || page.AlwaysReopen || page.Root == null || !page.Root.activeSelf)
            {
                if (page.Open != null) page.Open();
                else if (page.Root != null) page.Root.SetActive(true);
            }

            if (sslPopoverObj != null) sslPopoverObj.SetActive(false);
            if (changed) PlayPageLoading();
            viewMode = BrowserViewMode.HostedPage;
            RefreshAll();
            if (!runOpen) PcSiteRegistry.RaiseOpened(site.Id, page.Id);
        }

        private void ActivateHostedKey(string key, bool recordHistory)
        {
            if (string.IsNullOrEmpty(key)) return;
            int bar = key.IndexOf('|');
            string siteId = bar >= 0 ? key.Substring(0, bar) : key;
            string pageId = bar >= 0 ? key.Substring(bar + 1) : null;
            PcSite site = PcSiteRegistry.Get(siteId);
            if (site == null) return;
            ActivateHosted(site, site.GetPage(pageId), recordHistory, runOpen: false);
        }

        private void EnsureTab(PcSite site)
        {
            if (hostedTabStrip == null || hostedTabs.Exists(t => t.SiteId == site.Id)) return;
            if (hostedTabs.Count >= MaxHostedTabs)
            {
                // Close the oldest tab that is not the one we are opening.
                CloseHostedTab(hostedTabs[0].SiteId);
            }

            string siteId = site.Id;
            Button tabBtn = MakeButton(hostedTabStrip, "HostedTab_" + siteId, "", new Color(0.11f, 0.14f, 0.20f, 1f), Case01Palette.TextLight, 15, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.35f);
                PcSite s = PcSiteRegistry.Get(siteId);
                if (s == null) return;
                string last = hostedLastPage.TryGetValue(siteId, out string lp) ? lp : null;
                ActivateHosted(s, s.GetPage(last), recordHistory: true, runOpen: false);
            });
            LayoutElement le = tabBtn.gameObject.AddComponent<LayoutElement>();
            le.minWidth = 236f; le.preferredWidth = 236f; le.flexibleWidth = 0f;
            Text lbl = tabBtn.GetComponentInChildren<Text>();
            lbl.alignment = TextAnchor.MiddleLeft;
            lbl.rectTransform.offsetMin = new Vector2(14f, 2f);
            lbl.rectTransform.offsetMax = new Vector2(-34f, -2f);
            lbl.fontStyle = FontStyle.Normal;
            lbl.horizontalOverflow = HorizontalWrapMode.Wrap;
            lbl.verticalOverflow = VerticalWrapMode.Truncate;
            string host = string.IsNullOrEmpty(site.FaviconHost) ? site.Id : site.FaviconHost;
            lbl.text = $"<color=#{ColorUtility.ToHtmlStringRGB(FaviconColor(host))}>●</color>  {site.TabTitle}";

            Button close = MakeButton(tabBtn.transform, "CloseTab", "✕", new Color(0f, 0f, 0f, 0f), new Color(0.80f, 0.85f, 0.92f, 1f), 13, () => CloseHostedTab(siteId));
            RectTransform cr = close.GetComponent<RectTransform>();
            cr.anchorMin = cr.anchorMax = new Vector2(1f, 0.5f);
            cr.pivot = new Vector2(1f, 0.5f);
            cr.sizeDelta = new Vector2(28f, 26f);
            cr.anchoredPosition = new Vector2(-4f, 0f);

            hostedTabs.Add(new HostedTab { SiteId = siteId, Go = tabBtn.gameObject, Bg = tabBtn.GetComponent<Image>(), Label = lbl });
        }

        /// <summary>Per-frame-cheap chrome refresh: hosted viewport, tab colours, Day 1 tab, bookmarks.</summary>
        private void RefreshHostedChrome(bool online)
        {
            SetGroupVisible(hostedViewportGroup, online && IsOnHostedPage);
            foreach (HostedTab t in hostedTabs)
            {
                if (t.Bg == null) continue;
                bool active = IsOnHostedPage && t.SiteId == activeHostedSiteId;
                t.Bg.color = active ? new Color(0.22f, 0.29f, 0.40f, 1f) : new Color(0.11f, 0.14f, 0.20f, 1f);
            }

            int day = CurrentDay;
            bool laterDay = day >= 2;
            // Day 1's "Active Site (Audit)" tab has nothing to show on Days 2-4.
            if (tabSiteBtn != null) tabSiteBtn.gameObject.SetActive(!laterDay);
            RefreshDayBookmarks(day);
        }

        private void RefreshDayBookmarks(int day)
        {
            if (bookmarkBarRect == null) return;
            var sb = new System.Text.StringBuilder();
            sb.Append(day).Append(':');
            var list = new List<PcSite>();
            if (day >= 2)
            {
                foreach (PcSite s in PcSiteRegistry.All)
                {
                    if (string.IsNullOrEmpty(s.BookmarkLabel)) continue;
                    if (s.ShowBookmark != null && !s.ShowBookmark()) continue;
                    list.Add(s);
                    sb.Append(s.Id).Append(',');
                }
            }
            string sig = sb.ToString();
            if (sig == bookmarkSignature) return;
            bookmarkSignature = sig;

            foreach (GameObject c in day1BookmarkChips)
            {
                if (c == null) continue;
                // Keep "HealthFind Home" and "HealthWire Daily" every day; the rest is Day 0/1 work.
                bool always = c.name.Contains("HealthFind Home") || c.name.Contains("HealthWire Daily");
                c.SetActive(day < 2 || always);
            }
            foreach (GameObject c in dayBookmarkChips) if (c != null) Destroy(c);
            dayBookmarkChips.Clear();
            foreach (PcSite s in list)
            {
                string id = s.Id;
                Button b = MakeButton(bookmarkBarRect, "BM_day_" + id, "◉  " + s.BookmarkLabel, new Color(0.13f, 0.17f, 0.24f, 0.92f),
                    new Color(0.84f, 0.90f, 0.96f, 1f), 12, () =>
                    {
                        SoundManager.Instance?.Play("ui_click", 0.35f);
                        PcSiteRegistry.Open(id);
                    });
                b.GetComponent<RectTransform>().sizeDelta = new Vector2(Mathf.Max(140f, s.BookmarkLabel.Length * 8f + 48f), 24f);
                dayBookmarkChips.Add(b.gameObject);
            }
        }

        /// <summary>Address and padlock for the visible hosted page. Returns false when no hosted page is visible.</summary>
        private bool TryGetHostedUrl(out string url, out bool sslOk)
        {
            url = null; sslOk = true;
            if (!IsOnHostedPage) return false;
            PcSite site = PcSiteRegistry.Get(activeHostedSiteId);
            if (site == null) return false;
            PcSitePage page = site.GetPage(activeHostedPageId);
            url = page != null && !string.IsNullOrEmpty(page.Url) ? page.Url : "https://" + site.FaviconHost;
            sslOk = site.CertValid;
            return true;
        }

        private bool FillHostedSslPopover()
        {
            if (!IsOnHostedPage) return false;
            PcSite site = PcSiteRegistry.Get(activeHostedSiteId);
            if (site == null) return false;
            string status = site.CertValid
                ? "<color=#10B981><b>VALID & TRUSTED</b></color>"
                : "<color=#EF4444><b>NOT TRUSTED: this certificate does not belong to the site</b></color>";
            sslPopoverBodyText.text =
                "<b>CERTIFICATE</b>\n\n" +
                $"<b>Site:</b>  {(string.IsNullOrEmpty(site.FaviconHost) ? site.Id : site.FaviconHost)}\n" +
                $"<b>Status:</b>  {status}\n" +
                (string.IsNullOrEmpty(site.CertText) ? "" : site.CertText);
            if (sslInspectCertBtn != null) sslInspectCertBtn.gameObject.SetActive(false);
            if (sslFlagTypoBtn != null)
            {
                bool canReport = site.OnReportFake != null && (site.IsReported == null || !site.IsReported());
                sslFlagTypoBtn.gameObject.SetActive(canReport);
                sslFlagTypoBtn.onClick.RemoveAllListeners();
                if (canReport)
                {
                    sslFlagTypoBtn.onClick.AddListener(() =>
                    {
                        site.OnReportFake?.Invoke();
                        if (sslPopoverObj != null) sslPopoverObj.SetActive(false);
                        RestoreDay1FlagButton();
                        RefreshAll();
                    });
                }
                else RestoreDay1FlagButton();
            }
            site.OnCertInspected?.Invoke();
            return true;
        }

        /// <summary>The padlock's "Report Fake Site" button belongs to Day 1 again once a hosted site is done with it.</summary>
        private void RestoreDay1FlagButton()
        {
            if (sslFlagTypoBtn == null) return;
            sslFlagTypoBtn.onClick.RemoveAllListeners();
            sslFlagTypoBtn.onClick.AddListener(OnFlagTyposquatClicked);
        }

        private bool TryConsumeHostedEscape()
        {
            if (!IsOnHostedPage) return false;
            PcSite site = PcSiteRegistry.Get(activeHostedSiteId);
            PcSitePage page = site?.GetPage(activeHostedPageId);
            return page != null && page.TryConsumeEscape != null && page.TryConsumeEscape();
        }

        /// <summary>HealthFind start page on Days 2-4: today's trending searches and quick access to today's sites.</summary>
        private void BuildDayStartPage(int day)
        {
            Text trHdr = MakeText(searchResultsParent, "TrHdr", "TRENDING IN MEDORA", 12, new Color(0.38f, 0.45f, 0.55f, 1f), TextAnchor.MiddleLeft, true);
            LayoutElement trhLe = trHdr.gameObject.AddComponent<LayoutElement>();
            trhLe.minHeight = 22f; trhLe.preferredHeight = 22f; trhLe.flexibleHeight = 0f;

            GameObject trRow = new GameObject("TrendingRow", typeof(RectTransform));
            trRow.transform.SetParent(searchResultsParent, false);
            LayoutElement trLe = trRow.AddComponent<LayoutElement>();
            trLe.minHeight = 74f; trLe.preferredHeight = 76f; trLe.flexibleHeight = 0f;
            HorizontalLayoutGroup trLay = trRow.AddComponent<HorizontalLayoutGroup>();
            trLay.spacing = 12; trLay.childControlWidth = true; trLay.childForceExpandWidth = true;
            trLay.childControlHeight = true; trLay.childForceExpandHeight = true;

            var trending = PcDayContent.Trending(day);
            for (int t = 0; t < trending.Length; t++)
            {
                string q = trending[t].query;
                RectTransform tc = MakePanel(trRow.transform, "Trend_" + t, new Color(0.97f, 0.98f, 1f, 1f), true, true);
                Outline tcOl = tc.gameObject.AddComponent<Outline>();
                tcOl.effectColor = new Color(0.86f, 0.89f, 0.94f, 1f); tcOl.effectDistance = new Vector2(1f, -1f);
                Button tb = tc.gameObject.AddComponent<Button>();
                tb.targetGraphic = tc.GetComponent<Image>();
                tb.onClick.AddListener(() => RunSearch(q));
                tc.gameObject.AddComponent<UIHoverFX>().Configure(1.02f);
                Text num = MakeText(tc, "Num", (t + 1).ToString(), 26, new Color(0.15f, 0.39f, 0.92f), TextAnchor.MiddleCenter, true);
                RectTransform nRt = num.GetComponent<RectTransform>();
                nRt.anchorMin = new Vector2(0f, 0f); nRt.anchorMax = new Vector2(0f, 1f); nRt.pivot = new Vector2(0f, 0.5f);
                nRt.sizeDelta = new Vector2(48f, 0f); nRt.anchoredPosition = new Vector2(6f, 0f);
                Text head = MakeText(tc, "Head", trending[t].label, 15, Case01Palette.WebInk, TextAnchor.MiddleLeft, true);
                RectTransform hRt = head.GetComponent<RectTransform>();
                hRt.anchorMin = Vector2.zero; hRt.anchorMax = Vector2.one;
                hRt.offsetMin = new Vector2(58f, 6f); hRt.offsetMax = new Vector2(-12f, -6f);
            }

            var quick = new List<PcSite>();
            foreach (PcSite s in PcSiteRegistry.All)
            {
                if (string.IsNullOrEmpty(s.BookmarkLabel)) continue;
                if (s.ShowBookmark != null && !s.ShowBookmark()) continue;
                quick.Add(s);
            }
            Text sdHdr = MakeText(searchResultsParent, "SdHdr", "QUICK ACCESS", 12, new Color(0.38f, 0.45f, 0.55f, 1f), TextAnchor.MiddleLeft, true);
            LayoutElement sdhLe = sdHdr.gameObject.AddComponent<LayoutElement>();
            sdhLe.minHeight = 22f; sdhLe.preferredHeight = 22f; sdhLe.flexibleHeight = 0f;
            AddSpeedDialCard(searchResultsParent, "▪  HealthWire Daily", "Today's news from Medora", "https://news.healthwire.europa.eu",
                new Color(0.14f, 0.45f, 0.72f, 1f), () => NavigateTo(BrowserViewMode.NewsFeed));
            foreach (PcSite s in quick)
            {
                string id = s.Id;
                PcSitePage first = s.GetPage(null);
                string url = first != null ? first.Url : s.FaviconHost;
                AddSpeedDialCard(searchResultsParent, "◉  " + s.TabTitle, s.BookmarkLabel, url, FaviconColor(s.FaviconHost ?? s.Id), () => PcSiteRegistry.Open(id));
            }
            if (searchResultsScrollRect != null)
            {
                Canvas.ForceUpdateCanvases();
                searchResultsScrollRect.verticalNormalizedPosition = 1f;
            }
        }

        /// <summary>A hosted app pressed its own Close button: close its tab instead of leaving an empty page.</summary>
        private void MonitorHostedPages()
        {
            if (!IsOnHostedPage) return;
            PcSite site = PcSiteRegistry.Get(activeHostedSiteId);
            PcSitePage page = site?.GetPage(activeHostedPageId);
            if (page == null || page.Root == null) return;
            if (!page.Root.activeSelf) CloseHostedTab(activeHostedSiteId);
        }

        private string CurrentHostedKey() =>IsOnHostedPage ? activeHostedSiteId + "|" + activeHostedPageId : "";

        private void ClearHostedHistory()
        {
            backHostedKeys.Clear();
            forwardHostedKeys.Clear();
        }

        /// <summary>Back/forward: viewMode was just popped; restores the hosted page that belongs to it.</summary>
        private bool RestoreHostedAfterPop(string key)
        {
            if (viewMode != BrowserViewMode.HostedPage) return false;
            if (string.IsNullOrEmpty(key) || PcSiteRegistry.Get(key.Split('|')[0]) == null)
            {
                viewMode = BrowserViewMode.SearchHome;
                return false;
            }
            viewMode = BrowserViewMode.SearchHome; // so ActivateHosted sees a change and plays the loading bar
            ActivateHostedKey(key, recordHistory: false);
            return true;
        }
    }
}
