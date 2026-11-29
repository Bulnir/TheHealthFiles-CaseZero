using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HealthFiles
{
    /// <summary>
    /// Modern Chromium/Arc-style HealthWire Browser mounted inside Case01DesktopOS:
    /// - Tab Strip: HealthFind Search | Active Website | HealthWire Daily
    /// - Nav Bar: Back/Forward/Reload/Home, Interactive SSL Padlock (opens TLS Cert Inspector), Smart URL Bar, WHOIS Auto-Lens Pill
    /// - Google-style HealthFind Search with InputField, live Autocomplete suggestions, and Typosquat clone traps
    /// - 5 Distinct Realistic Website Templates (portal, social, blog, forum, brief) + Docked DHIO Verification Desk
    /// - Offline ERR_INTERNET_DISCONNECTED view when Ethernet is unplugged at the PC Tower!
    /// </summary>
    public class Case01WorkstationUI : MonoBehaviour
    {
        public static Case01WorkstationUI Instance { get; private set; }

        public bool IsOpen => Case01DesktopOS.Instance != null && Case01DesktopOS.Instance.IsOpen;

        private enum BrowserViewMode { SearchHome, ActiveAuditSite, TyposquatDecoy, NewsFeed }
        private BrowserViewMode viewMode = BrowserViewMode.SearchHome;
        private readonly Stack<BrowserViewMode> backStack = new Stack<BrowserViewMode>();
        private readonly Stack<BrowserViewMode> forwardStack = new Stack<BrowserViewMode>();

        private RectTransform workspaceBodyRect;
        private Font uiFont;
        private Font monoFont;
        private Sprite roundedSprite;

        // Browser Chrome, Tabs & Nav Bar
        private Button tabSearchBtn;
        private Button tabSiteBtn;
        private Button tabNewsBtn;
        private Image tabSearchBg;
        private Image tabSiteBg;
        private Image tabNewsBg;
        private Text tabSiteLabel;

        private Button navBackBtn;
        private Button navFwdBtn;
        private Button sslPadlockBtn;
        private Image sslPadlockBg;
        private Image sslPadlockIcon;
        private Text browserUrlText;
        private GameObject whoisLensPillObj;
        private Text whoisLensPillText;

        // TLS Certificate Inspector Popover
        private GameObject sslPopoverObj;
        private Text sslPopoverBodyText;
        private Button sslInspectCertBtn;
        private Button sslFlagTypoBtn;

        // Main Pages
        private GameObject offlineViewObj;
        private GameObject searchHomeObj;
        private GameObject decoySiteObj;
        private GameObject newsTabObj;
        private GameObject auditTabObj;

        // HealthFind Search Elements
        private Text searchTicketPromptText;
        private Text searchMetaHintText;
        private InputField searchInputField;
        private Transform autocompleteParent;
        private Transform searchResultsParent;
        private ScrollRect searchResultsScrollRect;
        private string lastSearchQuery = "";
        private string cachedSearchSignature = "";
        private readonly HashSet<string> flaggedTyposquatUrls = new HashSet<string>();

        // Typosquat Decoy Elements
        private Text decoyUrlBadgeText;
        private Image decoyNavbarBg;
        private Text decoyNavLinksText;
        private Image decoyHeroBg;
        private Text decoyCategoryTagText;
        private Text decoyHeadlineText;
        private Text decoyBodyText;
        private Text decoySidebarTitleText;
        private Text decoySidebarBodyText;
        private Text decoyFooterText;
        private GameObject decoyTrapRowObj;
        private GameObject decoyFlagBtnObj;
        private Text decoySandboxLabelText;
        private SearchResultDef activeDecoyResult;

        // News Feed Elements
        private Text newsHeadlineText;
        private Text newsTickerText;
        private Text newsBodyText;

        // Audit Views
        private GameObject preShiftView;
        private GameObject auditView;
        private GameObject postAuditBanner;
        private GameObject supervisorWaitOverlay;
        private Text supervisorWaitText;
        private GameObject shiftFailedOverlay;
        private Text shiftFailedReasonText;
        private Text shiftFailedStatsText;
        private Text retryWaveBtnText;

        // Left Styled Webpage Elements
        private RectTransform webMastheadBg;
        private Text webMastheadBrandText;
        private Text webCategoryBadgeText;
        private Text webHeroHeadlineText;
        private Text webHeroSublineText;
        private Text webAuthorText;
        private Text webDisclosureText;
        private Text webFooterText;
        private readonly Button[] leftFieldBtns = new Button[4];
        private readonly Image[] leftFieldBgs = new Image[4];
        private readonly Text[] leftFieldBadges = new Text[4];
        private readonly Image[] leftFieldBadgeBgs = new Image[4];
        private readonly Text[] leftFieldValues = new Text[4];

        // Stamp Overlay
        private GameObject stampOverlayObj;
        private RectTransform stampOverlayRect;
        private Image stampOverlayBg;
        private Text stampOverlayText;

        // Right Reference Binder
        private RefTab activeRefTab = RefTab.Rulebook;
        private readonly Button[] refTabBtns = new Button[3];
        private readonly Image[] refTabBgs = new Image[3];
        private readonly Text[] refTabTexts = new Text[3];
        private Transform refCardsParent;
        private ScrollRect refCardsScrollRect;
        private readonly List<Button> refCardBtns = new List<Button>();
        private readonly List<RefEntryDef> visibleRefEntries = new List<RefEntryDef>();

        // Red Detective Thread
        private RectTransform redThreadRect;
        private float redThreadTimer;

        // Bottom Dock
        private Button inspectToggleBtn;
        private Image inspectToggleBg;
        private Text inspectToggleText;
        private Text statusLineText;

        // Dot-Matrix Citation Slip
        private RectTransform citationSlipRect;
        private Text citationHeaderText;
        private Text citationBodyText;
        private Coroutine citationRoutine;

        private bool inspectMode;
        private int selectedLeftFieldIdx = -1;
        private bool isAdvancingFile;
        private bool deferNavigationUntilStampDone;
        private bool loadedCurrentAuditFile;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            if (Case01ShiftManager.Instance != null)
            {
                Case01ShiftManager.Instance.OnShiftStateChanged += RefreshAll;
                Case01ShiftManager.Instance.OnHardwareStateChanged += RefreshAll;
                Case01ShiftManager.Instance.OnFileChanged += HandleFileChanged;
                Case01ShiftManager.Instance.OnCitationIssued += ShowCitationSlip;
                Case01ShiftManager.Instance.OnShiftFailed += HandleShiftFailed;
            }
        }

        private void OnDestroy()
        {
            if (Case01ShiftManager.Instance != null)
            {
                Case01ShiftManager.Instance.OnShiftStateChanged -= RefreshAll;
                Case01ShiftManager.Instance.OnHardwareStateChanged -= RefreshAll;
                Case01ShiftManager.Instance.OnFileChanged -= HandleFileChanged;
                Case01ShiftManager.Instance.OnCitationIssued -= ShowCitationSlip;
                Case01ShiftManager.Instance.OnShiftFailed -= HandleShiftFailed;
            }
        }

        public void OpenFromMonitorClick() => Case01DesktopOS.Instance?.OpenFromMonitorClick();

        public void CloseToOffice(bool returnToDesk = true, bool triggerPhoneAfter = false) =>
            Case01DesktopOS.Instance?.CloseToOffice(returnToDesk, triggerPhoneAfter);

        public bool TryConsumeEscape()
        {
            if (sslPopoverObj != null && sslPopoverObj.activeSelf)
            {
                sslPopoverObj.SetActive(false);
                return true;
            }
            if (searchInputField != null && searchInputField.isFocused)
            {
                searchInputField.DeactivateInputField();
                return true;
            }
            return false;
        }

        public void ResetForNewShift()
        {
            flaggedTyposquatUrls.Clear();
            backStack.Clear();
            forwardStack.Clear();
            activeDecoyResult = null;
            loadedCurrentAuditFile = false;
            inspectMode = false;
            selectedLeftFieldIdx = -1;
            isAdvancingFile = false;
            deferNavigationUntilStampDone = false;
            lastSearchQuery = "";
            cachedSearchSignature = "";
            if (searchInputField != null) searchInputField.text = "";
            if (stampOverlayObj != null) stampOverlayObj.SetActive(false);
            if (redThreadRect != null) redThreadRect.gameObject.SetActive(false);
            if (sslPopoverObj != null) sslPopoverObj.SetActive(false);
            NavigateTo(BrowserViewMode.SearchHome, recordHistory: false);
        }

        public void MountIntoBrowserContainer(Transform browserParent, Font ui, Font mono, Sprite rounded)
        {
            uiFont = ui;
            monoFont = mono;
            roundedSprite = rounded;

            BuildBrowserUI(browserParent);
            NavigateTo(BrowserViewMode.SearchHome, recordHistory: false);
            RefreshAll();
        }

        private void Update()
        {
            if (redThreadTimer > 0f && redThreadRect != null)
            {
                redThreadTimer -= Time.unscaledDeltaTime;
                if (redThreadTimer <= 0f) redThreadRect.gameObject.SetActive(false);
            }

            if (Case01DesktopOS.Instance == null || !Case01DesktopOS.Instance.IsOpen) return;
            if (Case01DesktopOS.Instance.ActiveAppId != "browser") return;

            // CertGuard SSL module pulses padlock smoothly when viewing an invalid cert!
            var sm = Case01ShiftManager.Instance;
            if (sm != null && sm.HasCertGuardModule && sslPadlockBg != null && viewMode == BrowserViewMode.ActiveAuditSite && !sm.CurrentFile.sslValid)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.2f);
                sslPadlockBg.color = Color.Lerp(new Color(0.62f, 0.16f, 0.16f, 1f), new Color(0.78f, 0.42f, 0.14f, 1f), pulse);
            }

            // Guard InputField focus so typing spaces or 1/2/3 in search never triggers audit hotkeys
            if (searchInputField != null && searchInputField.isFocused) return;
            if (viewMode != BrowserViewMode.ActiveAuditSite) return;
            if (sm == null || !sm.IsShiftRunning || isAdvancingFile) return;

            bool space = false;
            int tabKey = -1;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                space = kb.spaceKey.wasPressedThisFrame;
                if (kb.digit1Key.wasPressedThisFrame) tabKey = 0;
                else if (kb.digit2Key.wasPressedThisFrame) tabKey = 1;
                else if (kb.digit3Key.wasPressedThisFrame) tabKey = 2;
            }
#else
            space = Input.GetKeyDown(KeyCode.Space);
            if (Input.GetKeyDown(KeyCode.Alpha1)) tabKey = 0;
            else if (Input.GetKeyDown(KeyCode.Alpha2)) tabKey = 1;
            else if (Input.GetKeyDown(KeyCode.Alpha3)) tabKey = 2;
#endif
            if (space) ToggleInspectMode();
            if (tabKey >= 0) SelectRefTab((RefTab)tabKey);
        }

        public void SetStatusLine(string text, Color color)
        {
            if (statusLineText == null) return;
            statusLineText.color = color;
            statusLineText.text = text;
        }

        private void NavigateTo(BrowserViewMode next, bool recordHistory = true)
        {
            if (sslPopoverObj != null) sslPopoverObj.SetActive(false);
            if (recordHistory && viewMode != next)
            {
                backStack.Push(viewMode);
                forwardStack.Clear();
            }
            viewMode = next;
            if (next == BrowserViewMode.ActiveAuditSite) loadedCurrentAuditFile = true;
            RefreshAll();
        }

        private void NavigateBack()
        {
            if (backStack.Count == 0) return;
            SoundManager.Instance?.Play("ui_click", 0.35f);
            forwardStack.Push(viewMode);
            viewMode = backStack.Pop();
            RefreshAll();
        }

        private void NavigateForward()
        {
            if (forwardStack.Count == 0) return;
            SoundManager.Instance?.Play("ui_click", 0.35f);
            backStack.Push(viewMode);
            viewMode = forwardStack.Pop();
            RefreshAll();
        }

        private void HandleFileChanged(AuditFileDef file)
        {
            selectedLeftFieldIdx = -1;
            loadedCurrentAuditFile = false;
            cachedSearchSignature = "";
            if (redThreadRect != null) redThreadRect.gameObject.SetActive(false);
            if (sslPopoverObj != null) sslPopoverObj.SetActive(false);
            if (searchInputField != null) searchInputField.text = "";
            lastSearchQuery = "";

            if (isAdvancingFile)
            {
                // Keep the stamped webpage visible until StampSlamAndAdvanceRoutine finishes its 0.72s animation!
                deferNavigationUntilStampDone = true;
                return;
            }

            if (stampOverlayObj != null) stampOverlayObj.SetActive(false);
            NavigateTo(BrowserViewMode.SearchHome, recordHistory: false);
        }

        private void HandleShiftFailed(string reason)
        {
            Case01ThreatController.Instance?.ClearAllThreats();
            RefreshAll();
        }

        // ================= HEALTHFIND SEARCH & TYPOSQUATS =================

        private void OnSearchInputChanged(string val)
        {
            RefreshAutocomplete(val);
        }

        private void GoHome()
        {
            SoundManager.Instance?.Play("ui_click", 0.35f);
            lastSearchQuery = "";
            if (searchInputField != null) searchInputField.text = "";
            cachedSearchSignature = "";
            if (viewMode != BrowserViewMode.SearchHome)
                NavigateTo(BrowserViewMode.SearchHome);
            else
                RefreshAll();
        }

        private void RunSearch(string query)
        {
            var sm = Case01ShiftManager.Instance;
            if (sm != null && !sm.IsLanConnected)
            {
                RefreshAll();
                return;
            }
            SoundManager.Instance?.Play("ui_click", 0.4f);
            lastSearchQuery = (query ?? "").Trim();
            if (searchInputField != null && searchInputField.text != lastSearchQuery)
                searchInputField.text = lastSearchQuery;
            cachedSearchSignature = "";
            if (viewMode != BrowserViewMode.SearchHome)
                NavigateTo(BrowserViewMode.SearchHome);
            else
                RefreshSearchResults(force: true);
        }

        private void RefreshAutocomplete(string typed)
        {
            if (autocompleteParent == null) return;
            for (int i = autocompleteParent.childCount - 1; i >= 0; i--) Destroy(autocompleteParent.GetChild(i).gameObject);

            var sm = Case01ShiftManager.Instance;
            string activeHint = sm != null ? sm.CurrentFile.searchQueryHint : "";
            string q = (typed ?? "").Trim().ToLowerInvariant();
            var matches = new List<string>();

            // Always prioritize the current active ticket suggestion first if it matches or search is empty
            if (!string.IsNullOrEmpty(activeHint) && (string.IsNullOrEmpty(q) || activeHint.ToLowerInvariant().Contains(q)))
            {
                matches.Add(activeHint);
            }
            foreach (string s in Case01SearchEngineData.AutocompleteSuggestions)
            {
                if (matches.Contains(s)) continue;
                if (string.IsNullOrEmpty(q) || s.ToLowerInvariant().Contains(q))
                {
                    matches.Add(s);
                    if (matches.Count >= 3) break;
                }
            }

            autocompleteParent.gameObject.SetActive(matches.Count > 0);
            for (int i = 0; i < matches.Count; i++)
            {
                string captured = matches[i];
                bool isActiveHint = captured == activeHint;
                Color bgCol = isActiveHint ? new Color(0.85f, 0.92f, 1f, 1f) : Case01Palette.WebWhite;
                Color txtCol = isActiveHint ? new Color(0.11f, 0.31f, 0.72f, 1f) : Case01Palette.WebInk;
                Button b = MakeButton(autocompleteParent, "Chip_" + i, captured, bgCol, txtCol, 14, () => RunSearch(captured));
                LayoutElement le = b.gameObject.AddComponent<LayoutElement>();
                le.minWidth = 0f; le.preferredWidth = 0f; le.flexibleWidth = 1f;
                le.minHeight = 34f; le.preferredHeight = 34f; le.flexibleHeight = 0f;
                Outline ol = b.gameObject.AddComponent<Outline>();
                ol.effectColor = isActiveHint ? new Color(0.42f, 0.68f, 0.96f, 1f) : Case01Palette.WebBorder;
                ol.effectDistance = new Vector2(1f, -1f);
            }
        }

        private void RefreshSearchResults(bool force = false)
        {
            if (searchResultsParent == null) return;

            var sm = Case01ShiftManager.Instance;
            int fileIdx = sm != null ? sm.CurrentFileIndex : 0;
            bool hasWhois = sm != null && sm.HasWhoisLensModule;
            bool preShift = (MissionManager.Instance != null && MissionManager.Instance.CurrentState < MissionState.Alex_InspectBlogAndPolicy)
                            || (sm != null && sm.Phase == ShiftPhase.LockedPreShift);
            bool showStartPage = string.IsNullOrEmpty(lastSearchQuery);
            string effectiveQuery = showStartPage ? (sm != null ? sm.CurrentFile.searchQueryHint : "vitapulse") : lastSearchQuery;

            string sig = $"{fileIdx}|{lastSearchQuery}|{hasWhois}|{flaggedTyposquatUrls.Count}|{preShift}";
            if (!force && sig == cachedSearchSignature) return;
            cachedSearchSignature = sig;

            for (int i = searchResultsParent.childCount - 1; i >= 0; i--) Destroy(searchResultsParent.GetChild(i).gameObject);

            // Real Chrome / Google Start Page Speed-Dial when no query has been searched yet!
            if (showStartPage)
            {
                if (searchMetaHintText != null) searchMetaHintText.gameObject.SetActive(false);

                Text sdHdr = MakeText(searchResultsParent, "SdHdr", "QUICK ACCESS  •  FEATURED HEALTH PORTALS", 12, new Color(0.38f, 0.45f, 0.55f, 1f), TextAnchor.MiddleLeft, true);
                LayoutElement sdhLe = sdHdr.gameObject.AddComponent<LayoutElement>();
                sdhLe.minHeight = 24f; sdhLe.preferredHeight = 24f; sdhLe.flexibleHeight = 0f;

                GameObject gridGo = new GameObject("SpeedDialGrid");
                gridGo.transform.SetParent(searchResultsParent, false);
                gridGo.AddComponent<RectTransform>();
                LayoutElement gdLe = gridGo.AddComponent<LayoutElement>();
                gdLe.minHeight = 232f; gdLe.preferredHeight = 236f; gdLe.flexibleHeight = 0f;
                GridLayoutGroup grid = gridGo.AddComponent<GridLayoutGroup>();
                grid.cellSize = new Vector2(490f, 108f);
                grid.spacing = new Vector2(14f, 14f);
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = 2;

                AddSpeedDialCard(gridGo.transform, "📰  HealthWire Daily", "Breaking VitaPulse coverage & European digital health news", "https://news.healthwire.europa.eu", new Color(0.14f, 0.45f, 0.72f, 1f), () => NavigateTo(BrowserViewMode.NewsFeed));
                AddSpeedDialCard(gridGo.transform, "🏥  VitaPulse Official Portal", "Search official FAQ, Privacy Policy v4.2 & user data controls", "https://vitapulse.com/faq", new Color(0.08f, 0.52f, 0.42f, 1f), () => RunSearch("vitapulse official faq"));
                AddSpeedDialCard(gridGo.transform, "🏛  EU Digital Health Registry", "Verify registered wellness apps & active compliance audits", "https://health.europa.eu/vitapulse", new Color(0.24f, 0.36f, 0.68f, 1f), () => RunSearch("health europa vitapulse directory"));
                AddSpeedDialCard(gridGo.transform, "📄  VitaPulse Privacy Policy v4.2", "Open full official PDF document in DHIO Document Reader", "Local DHIO Archive  •  PDF", new Color(0.68f, 0.22f, 0.26f, 1f), () => Case01DesktopOS.Instance?.OpenApp("policy"));

                if (!preShift && sm != null)
                {
                    AddSpeedDialCard(searchResultsParent, $"🎯  Search Active Audit Ticket ({sm.CurrentFile.code})", $"Find \"{sm.CurrentFile.searchQueryHint}\" on HealthFind now", "Click to run live search", new Color(0.14f, 0.38f, 0.76f, 1f), () => RunSearch(sm.CurrentFile.searchQueryHint));
                }

                if (searchResultsScrollRect != null)
                {
                    Canvas.ForceUpdateCanvases();
                    searchResultsScrollRect.verticalNormalizedPosition = 1f;
                }
                return;
            }

            List<SearchResultDef> results = Case01SearchEngineData.ExecuteSearch(effectiveQuery, fileIdx, out bool matchedExplicit);
            if (searchMetaHintText != null)
            {
                if (!matchedExplicit && !string.IsNullOrEmpty(lastSearchQuery))
                {
                    searchMetaHintText.gameObject.SetActive(true);
                    searchMetaHintText.text = $"Showing related HealthFind results for \"{lastSearchQuery}\":";
                }
                else
                {
                    searchMetaHintText.gameObject.SetActive(false);
                }
            }

            // Clean "Showing results + Back to Home" strip
            GameObject resHdrRow = new GameObject("ResHdrRow");
            resHdrRow.transform.SetParent(searchResultsParent, false);
            resHdrRow.AddComponent<RectTransform>();
            LayoutElement rhrLe = resHdrRow.AddComponent<LayoutElement>();
            rhrLe.minHeight = 32f; rhrLe.preferredHeight = 32f; rhrLe.flexibleHeight = 0f;
            HorizontalLayoutGroup rhrLay = resHdrRow.AddComponent<HorizontalLayoutGroup>();
            rhrLay.spacing = 12; rhrLay.childControlWidth = true; rhrLay.childForceExpandWidth = false; rhrLay.childControlHeight = true;
            Text rCountTxt = MakeText(resHdrRow.transform, "RCount", $"About {results.Count} verified & external results for <b>\"{lastSearchQuery}\"</b>", 13, new Color(0.36f, 0.42f, 0.52f, 1f), TextAnchor.MiddleLeft, false);
            rCountTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Button clearBtn = MakeButton(resHdrRow.transform, "ClearSearchBtn", "←  Back to Home", new Color(0.88f, 0.91f, 0.96f, 1f), Case01Palette.WebInk, 12, GoHome);
            LayoutElement cbLe = clearBtn.gameObject.AddComponent<LayoutElement>();
            cbLe.minWidth = 148f; cbLe.preferredWidth = 148f; cbLe.flexibleWidth = 0f;

            foreach (SearchResultDef res in results)
            {
                SearchResultDef captured = res;
                bool isQuarantined = res.isTyposquatDecoy && flaggedTyposquatUrls.Contains(res.displayUrl);

                Color cardBg = isQuarantined ? new Color(0.90f, 0.96f, 0.93f, 1f) : Case01Palette.WebWhite;
                RectTransform card = MakePanel(searchResultsParent, "ResCard", cardBg, true, true);
                LayoutElement cardLe = card.gameObject.AddComponent<LayoutElement>();
                cardLe.minHeight = 104f; cardLe.preferredHeight = 106f; cardLe.flexibleHeight = 0f;
                Outline ol = card.gameObject.AddComponent<Outline>();
                ol.effectColor = isQuarantined
                    ? Case01Palette.VerifiedPine
                    : (res.isSponsored ? new Color(0.92f, 0.72f, 0.25f, 0.9f) : new Color(0.82f, 0.86f, 0.92f, 1f));
                ol.effectDistance = new Vector2(1.2f, -1.2f);

                Button btn = card.gameObject.AddComponent<Button>();
                btn.targetGraphic = card.GetComponent<Image>();
                btn.onClick.AddListener(() => OnSearchResultClicked(captured));
                if (!isQuarantined) card.gameObject.AddComponent<UIHoverFX>().Configure(1.01f);

                VerticalLayoutGroup v = card.gameObject.AddComponent<VerticalLayoutGroup>();
                v.padding = new RectOffset(18, 18, 10, 8); v.spacing = 4;
                v.childControlWidth = true; v.childForceExpandWidth = true;
                v.childControlHeight = false; v.childForceExpandHeight = false;

                string tag = isQuarantined
                    ? "<color=#047857><b>[QUARANTINED BY DHIO]</b></color>  "
                    : (res.isSponsored ? "<color=#B45309><b>[SPONSORED AD]</b></color>  " : "");
                string whoisHint = hasWhois ? $"   <color=#2563EB>[WHOIS: {res.whoisAge}]</color>" : "";
                Text urlTxt = MakeText(card, "Url", $"{tag}<color=#047857>{res.displayUrl}</color>{whoisHint}", 14, Case01Palette.WebMuted, TextAnchor.MiddleLeft, false);
                if (monoFont != null) urlTxt.font = monoFont;
                urlTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 20f);

                Text titleTxt = MakeText(card, "Title", isQuarantined ? $"<i>{res.title} (Blocked)</i>" : res.title, 19, isQuarantined ? Case01Palette.WebMuted : new Color(0.11f, 0.30f, 0.78f, 1f), TextAnchor.MiddleLeft, true);
                titleTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 28f);

                Text snipTxt = MakeText(card, "Snip", isQuarantined ? res.typosquatExplanation : res.snippet, 14, new Color(0.28f, 0.34f, 0.42f, 1f), TextAnchor.UpperLeft, false);
                snipTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 34f);
            }

            if (searchResultsScrollRect != null)
            {
                Canvas.ForceUpdateCanvases();
                searchResultsScrollRect.verticalNormalizedPosition = 1f;
            }
        }

        private void OnSearchResultClicked(SearchResultDef res)
        {
            SoundManager.Instance?.Play("ui_click", 0.45f);
            var sm = Case01ShiftManager.Instance;
            bool preShift = (MissionManager.Instance != null && MissionManager.Instance.CurrentState < MissionState.Alex_InspectBlogAndPolicy)
                            || (sm != null && sm.Phase == ShiftPhase.LockedPreShift);

            if (res.isTyposquatDecoy)
            {
                if (flaggedTyposquatUrls.Contains(res.displayUrl))
                {
                    Case01DesktopOS.Instance?.ShowOSToast(
                        "TYPOSQUAT ALREADY BLOCKED",
                        $"{res.displayUrl} is already quarantined in the DHIO blocklist.",
                        false,
                        null);
                    return;
                }
                activeDecoyResult = res;
                NavigateTo(BrowserViewMode.TyposquatDecoy);
                if (!preShift) Case01ThreatController.Instance?.SpawnTyposquatPopup();
                return;
            }

            if (preShift)
            {
                // Actually open a clean, readable webpage preview instead of just popping a toast!
                activeDecoyResult = res;
                NavigateTo(BrowserViewMode.TyposquatDecoy);
                return;
            }

            if (res.targetFileIndex >= 0 && sm != null)
            {
                if (res.targetFileIndex == sm.CurrentFileIndex)
                {
                    NavigateTo(BrowserViewMode.ActiveAuditSite);
                }
                else
                {
                    AuditFileDef refFile = Case01AuditData.Files[res.targetFileIndex];
                    Case01DesktopOS.Instance?.ShowOSToast(
                        refFile.siteHeader,
                        $"Official reference ({refFile.domainDisplay}) is already available in your Reference Binder. Open the active ticket site ({sm.CurrentFile.domainDisplay}) to audit!",
                        false,
                        null);
                }
            }
        }

        private void OnFlagTyposquatClicked()
        {
            if (activeDecoyResult == null) return;
            if (flaggedTyposquatUrls.Contains(activeDecoyResult.displayUrl))
            {
                activeDecoyResult = null;
                NavigateTo(BrowserViewMode.SearchHome, recordHistory: false);
                return;
            }

            flaggedTyposquatUrls.Add(activeDecoyResult.displayUrl);
            cachedSearchSignature = "";
            Case01AudioSynth.Instance?.PlayDiscrepancyMatch();
            Case01ShiftManager.Instance?.RecordTyposquatCaught();
            Case01DesktopApps.Instance?.AppendCaseNote($"TYPOSQUAT FLAGGED: {activeDecoyResult.displayUrl} — {activeDecoyResult.typosquatExplanation}");
            Case01DesktopApps.Instance?.PushCustomChatLine($"<color=#67E8F9><b>[IT · Marco]:</b></color> Great eye! Flagged lookalike <b>{activeDecoyResult.displayUrl}</b> to the DHIO blocklist (+5 Nav DHLI).");
            Case01DesktopOS.Instance?.ShowOSToast("TYPOSQUAT QUARANTINED", $"{activeDecoyResult.typosquatExplanation} (+5 Navigation DHLI)", false, null);
            activeDecoyResult = null;
            if (sslPopoverObj != null) sslPopoverObj.SetActive(false);
            NavigateTo(BrowserViewMode.SearchHome, recordHistory: false);
        }

        // ================= SSL POPOVER & INSPECTION =================

        private void ToggleSslPopover()
        {
            if (sslPopoverObj == null) return;
            SoundManager.Instance?.Play("ui_click", 0.4f);
            bool next = !sslPopoverObj.activeSelf;
            sslPopoverObj.SetActive(next);
            if (!next) return;

            var sm = Case01ShiftManager.Instance;
            if (viewMode == BrowserViewMode.ActiveAuditSite && sm != null)
            {
                AuditFileDef f = sm.CurrentFile;
                string statusCol = f.sslValid ? "#10B981" : "#EF4444";
                string statusStr = f.sslValid ? "VALID & TRUSTED TLS 1.3" : "UNTRUSTED / SELF-SIGNED / NO HTTPS";
                sslPopoverBodyText.text =
                    $"<b>TLS/SSL CERTIFICATE INSPECTOR</b>\n\n" +
                    $"<b>Domain:</b>  {f.domainDisplay}\n" +
                    $"<b>Status:</b>  <color={statusCol}><b>{statusStr}</b></color>\n" +
                    $"<b>Issued To:</b>  {f.sslIssuedTo}\n" +
                    $"<b>Issued By:</b>  {f.sslIssuer}\n" +
                    $"<b>Expires:</b>  {f.sslValidUntil}\n" +
                    $"<b>WHOIS Age:</b>  {f.whoisAge}";
                sslInspectCertBtn.gameObject.SetActive(f.sslDiscrepancyId >= 0 && !sm.HasMatchedDiscrepancy(f.sslDiscrepancyId));
                if (sslFlagTypoBtn != null) sslFlagTypoBtn.gameObject.SetActive(false);
            }
            else if (viewMode == BrowserViewMode.TyposquatDecoy && activeDecoyResult != null)
            {
                sslPopoverBodyText.text =
                    $"<b>TLS/SSL CERTIFICATE INSPECTOR</b>\n\n" +
                    $"<b>Domain:</b>  {activeDecoyResult.displayUrl}\n" +
                    $"<b>Status:</b>  <color=#EF4444><b>DANGEROUS TYPOSQUAT / BAD CERT</b></color>\n" +
                    $"<b>Issued By:</b>  {activeDecoyResult.sslIssuer}\n" +
                    $"<b>WHOIS Age:</b>  {activeDecoyResult.whoisAge}";
                sslInspectCertBtn.gameObject.SetActive(false);
                if (sslFlagTypoBtn != null) sslFlagTypoBtn.gameObject.SetActive(!flaggedTyposquatUrls.Contains(activeDecoyResult.displayUrl));
            }
            else
            {
                sslPopoverBodyText.text =
                    "<b>TLS/SSL CERTIFICATE INSPECTOR</b>\n\n" +
                    "<b>Domain:</b>  dhio.europa.eu\n" +
                    "<b>Status:</b>  <color=#10B981><b>VALID (EU Institutions Root CA)</b></color>\n" +
                    "<b>Issued To:</b>  *.dhio.europa.eu\n" +
                    "<b>Valid Until:</b>  2029-06-01";
                sslInspectCertBtn.gameObject.SetActive(false);
                if (sslFlagTypoBtn != null) sslFlagTypoBtn.gameObject.SetActive(false);
            }
        }

        private void OnInspectSslCertClicked()
        {
            var sm = Case01ShiftManager.Instance;
            if (sm == null || !sm.IsShiftRunning) return;
            AuditFileDef f = sm.CurrentFile;
            if (f.sslDiscrepancyId < 0) return;

            if (!inspectMode) inspectMode = true;
            // Find matching field index for sslDiscrepancyId if present, else select field 0/2
            int idx = -1;
            for (int i = 0; i < f.fields.Length; i++)
            {
                if (f.fields[i].discrepancyId == f.sslDiscrepancyId) { idx = i; break; }
            }
            if (idx >= 0)
            {
                selectedLeftFieldIdx = idx;
                sslPopoverObj.SetActive(false);
                SelectRefTab(RefTab.Rulebook);
                SetStatusLine("SSL discrepancy selected! Now click RULE #4 (TLS/SSL) or TLS/SSL CERT LOG in the right Binder!", Case01Palette.HighlightGold);
                RefreshAuditWorkspace();
            }
        }

        // ================= AUDIT INTERACTIONS =================

        private void ToggleInspectMode()
        {
            inspectMode = !inspectMode;
            selectedLeftFieldIdx = -1;
            SoundManager.Instance?.Play("ui_click", 0.45f);
            SetStatusLine(
                inspectMode
                    ? "INSPECT MODE ON: Click a suspicious field on the webpage, then click its proof in the right Binder."
                    : "Ready to stamp! Click VERIFIED, MISLEADING AD, or UNVERIFIED anytime.",
                inspectMode ? Case01Palette.HighlightGold : Case01Palette.TextLight);
            RefreshAuditWorkspace();
        }

        private void OnLeftFieldClicked(int idx)
        {
            var sm = Case01ShiftManager.Instance;
            if (sm == null || !sm.IsShiftRunning || isAdvancingFile) return;
            AuditFileDef file = sm.CurrentFile;
            if (idx < 0 || idx >= file.fields.Length) return;

            if (!inspectMode) inspectMode = true;

            AuditField f = file.fields[idx];
            if (f.discrepancyId >= 0 && sm.HasMatchedDiscrepancy(f.discrepancyId))
            {
                SetStatusLine("Contradiction already logged! Inspect another field or stamp your verdict.", Case01Palette.VerifiedPine);
                return;
            }

            selectedLeftFieldIdx = (selectedLeftFieldIdx == idx) ? -1 : idx;
            SoundManager.Instance?.Play("ui_click", 0.4f);
            if (selectedLeftFieldIdx >= 0)
            {
                SetStatusLine($"Selected [{f.badge}] — click the matching proof in the RIGHT Reference Binder!", Case01Palette.HighlightGold);
            }
            RefreshAuditWorkspace();
        }

        private void OnRefCardClicked(int visibleIdx)
        {
            var sm = Case01ShiftManager.Instance;
            if (sm == null || !sm.IsShiftRunning || isAdvancingFile) return;
            if (visibleIdx < 0 || visibleIdx >= visibleRefEntries.Count) return;

            if (!inspectMode || selectedLeftFieldIdx < 0)
            {
                SetStatusLine("Tip: Click a highlighted claim on the webpage first, then click the contradicting record here.", Case01Palette.TextMuted);
                return;
            }

            AuditFileDef file = sm.CurrentFile;
            if (selectedLeftFieldIdx >= file.fields.Length) return;

            AuditField leftField = file.fields[selectedLeftFieldIdx];
            RefEntryDef refEntry = visibleRefEntries[visibleIdx];

            if (leftField.discrepancyId < 0)
            {
                SoundManager.Instance?.Play("wrong_buzz", 0.55f);
                SetStatusLine($"[{leftField.badge}] is accurate — {leftField.hintOnWrong}", new Color(1f, 0.72f, 0.45f));
                selectedLeftFieldIdx = -1;
                RefreshAuditWorkspace();
                return;
            }

            bool matched = Array.IndexOf(refEntry.matchingDiscrepancyIds, leftField.discrepancyId) >= 0;
            if (matched)
            {
                ShowRedThreadBetween(
                    leftFieldBtns[selectedLeftFieldIdx].GetComponent<RectTransform>(),
                    refCardBtns[visibleIdx].GetComponent<RectTransform>());
                selectedLeftFieldIdx = -1;
                sm.RecordDiscrepancyMatched(leftField.discrepancyId);
                Case01DesktopApps.Instance?.AppendCaseNote($"{file.code}: Flagged [{leftField.badge}] vs {refEntry.badge}.");

                int caught = sm.CountMatchedForCurrentFile();
                int req = file.requiredDiscrepancyIds.Length;
                SetStatusLine(
                    caught >= req
                        ? $"ALL {req} CONTRADICTIONS EXPOSED! Slam the verdict stamp below!"
                        : $"CONTRADICTION LOGGED ({caught}/{req})! Inspect next field or stamp verdict.",
                    new Color(0.55f, 0.95f, 0.72f));
            }
            else
            {
                SoundManager.Instance?.Play("wrong_buzz", 0.55f);
                PersonalizationManager.Instance?.RecordMistake(DhliDomain.Reliability, 3);
                Case01DesktopOS.Instance?.ShakeDesktop(6f, 0.18f);
                SetStatusLine($"No contradiction between those two! {leftField.hintOnWrong}", new Color(1f, 0.54f, 0.52f));
            }

            RefreshAuditWorkspace();
        }

        private void OnStampClicked(AuditVerdict verdict)
        {
            var sm = Case01ShiftManager.Instance;
            if (sm == null || !sm.IsShiftRunning || isAdvancingFile) return;

            if (!sm.IsCryptoKeyPlugged)
            {
                SoundManager.Instance?.Play("wrong_buzz", 0.6f);
                SetStatusLine("HARDWARE AUTH MISSING: Re-insert DHIO Crypto Token into USB-1 on PC Tower!", new Color(1f, 0.55f, 0.45f));
                return;
            }

            // Hold file navigation until the rubber stamp slam animation completes!
            isAdvancingFile = true;
            deferNavigationUntilStampDone = false;

            bool ok = sm.EvaluateStamp(verdict, out string fb);
            if (ok)
            {
                StartCoroutine(StampSlamAndAdvanceRoutine(verdict, fb));
            }
            else
            {
                isAdvancingFile = false;
                deferNavigationUntilStampDone = false;
                Case01DesktopOS.Instance?.ShakeDesktop(11f, 0.30f);
                SetStatusLine(fb, new Color(1f, 0.48f, 0.48f));
                RefreshAll();
            }
        }

        private IEnumerator StampSlamAndAdvanceRoutine(AuditVerdict verdict, string feedback)
        {
            SetStampVisual(verdict);
            SetStatusLine(feedback, new Color(0.55f, 0.95f, 0.72f));

            if (stampOverlayObj != null && stampOverlayRect != null)
            {
                stampOverlayObj.SetActive(true);
                yield return Case01Palette.ScalePop(stampOverlayRect, 1.85f, 1f, 0.22f, Case01Palette.OutBack);
            }

            yield return new WaitForSecondsRealtime(0.52f);
            if (stampOverlayObj != null) stampOverlayObj.SetActive(false);
            isAdvancingFile = false;

            if (deferNavigationUntilStampDone)
            {
                deferNavigationUntilStampDone = false;
                var sm = Case01ShiftManager.Instance;
                if (sm != null && sm.IsShiftRunning)
                {
                    NavigateTo(BrowserViewMode.SearchHome, recordHistory: false);
                    yield break;
                }
            }
            RefreshAll();
        }

        private void SetStampVisual(AuditVerdict v)
        {
            if (stampOverlayBg == null || stampOverlayText == null) return;
            switch (v)
            {
                case AuditVerdict.Verified:
                    stampOverlayBg.color = new Color(Case01Palette.VerifiedPine.r, Case01Palette.VerifiedPine.g, Case01Palette.VerifiedPine.b, 0.95f);
                    stampOverlayText.text = "VERIFIED";
                    break;
                case AuditVerdict.MisleadingAd:
                    stampOverlayBg.color = new Color(Case01Palette.WarningOchre.r, Case01Palette.WarningOchre.g, Case01Palette.WarningOchre.b, 0.95f);
                    stampOverlayText.text = "MISLEADING AD";
                    break;
                default:
                    stampOverlayBg.color = new Color(Case01Palette.AlertCrimson.r, Case01Palette.AlertCrimson.g, Case01Palette.AlertCrimson.b, 0.95f);
                    stampOverlayText.text = "UNVERIFIED";
                    break;
            }
        }

        private void ShowCitationSlip(int count, int maxCount, string reason)
        {
            if (citationSlipRect == null) return;
            if (citationRoutine != null) StopCoroutine(citationRoutine);
            citationRoutine = StartCoroutine(CitationSlipRoutine(count, maxCount, reason));
        }

        private IEnumerator CitationSlipRoutine(int count, int maxCount, string reason)
        {
            citationHeaderText.text = $"DHIO DOT-MATRIX CITATION  •  STRIKE {count} / {maxCount}";
            citationBodyText.text = $"{reason}\n<color=#B82028><b>PENALTY: -8 Reliability DHLI</b></color>";
            citationSlipRect.gameObject.SetActive(true);

            yield return Case01Palette.TweenUnscaled(0.28f, t =>
            {
                citationSlipRect.anchoredPosition = new Vector2(24f, Mathf.Lerp(-220f, 92f, t));
            }, Case01Palette.OutBack);

            yield return new WaitForSecondsRealtime(4.5f);

            yield return Case01Palette.TweenUnscaled(0.20f, t =>
            {
                citationSlipRect.anchoredPosition = new Vector2(24f, Mathf.Lerp(92f, -220f, t));
            }, Case01Palette.OutCubic);

            citationSlipRect.gameObject.SetActive(false);
        }

        private void ShowRedThreadBetween(RectTransform fromRt, RectTransform toRt)
        {
            if (redThreadRect == null || fromRt == null || toRt == null || workspaceBodyRect == null) return;
            Vector3 wA = fromRt.TransformPoint(new Vector3(fromRt.rect.width * 0.45f, 0f, 0f));
            Vector3 wB = toRt.TransformPoint(new Vector3(-toRt.rect.width * 0.45f, 0f, 0f));
            Vector2 lA = workspaceBodyRect.InverseTransformPoint(wA);
            Vector2 lB = workspaceBodyRect.InverseTransformPoint(wB);
            Vector2 diff = lB - lA;
            redThreadRect.anchoredPosition = (lA + lB) * 0.5f;
            redThreadRect.sizeDelta = new Vector2(diff.magnitude, 5f);
            redThreadRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg);
            redThreadRect.gameObject.SetActive(true);
            redThreadTimer = 2.0f;
        }

        private void SelectRefTab(RefTab tab)
        {
            activeRefTab = tab;
            SoundManager.Instance?.Play("paper_rustle", 0.45f);
            RefreshReferenceBinder();
        }

        // ================= REFRESH ALL =================

        public void RefreshAll()
        {
            if (auditTabObj == null) return;
            // While a rubber stamp animation is playing, keep the current stamped webpage frozen on screen
            if (isAdvancingFile) return;

            var sm = Case01ShiftManager.Instance;
            bool preShift = (MissionManager.Instance != null && MissionManager.Instance.CurrentState < MissionState.Alex_InspectBlogAndPolicy)
                            || (sm != null && sm.Phase == ShiftPhase.LockedPreShift);
            bool lanOn = sm == null || sm.IsLanConnected;

            RefreshChromeAndUrl(sm, lanOn);
            RefreshNewsContent(sm != null ? sm.CurrentWave : 1);

            if (offlineViewObj != null) offlineViewObj.SetActive(!lanOn);
            if (preShiftView != null) preShiftView.SetActive(preShift && lanOn && viewMode == BrowserViewMode.ActiveAuditSite);

            bool online = lanOn;
            bool onlineShift = !preShift && lanOn;
            if (searchHomeObj != null) searchHomeObj.SetActive(online && viewMode == BrowserViewMode.SearchHome);
            if (decoySiteObj != null) decoySiteObj.SetActive(online && viewMode == BrowserViewMode.TyposquatDecoy);
            if (newsTabObj != null) newsTabObj.SetActive(online && viewMode == BrowserViewMode.NewsFeed);
            if (auditTabObj != null) auditTabObj.SetActive(onlineShift && viewMode == BrowserViewMode.ActiveAuditSite);

            if (online && viewMode == BrowserViewMode.SearchHome)
            {
                if (searchTicketPromptText != null)
                {
                    if (preShift || sm == null)
                    {
                        searchTicketPromptText.text =
                            "<b><color=#1D4ED8>HEALTHFIND BROWSER READY</color></b>  —  Search VitaPulse claims or explore HealthWire Daily. " +
                            "<color=#475569>(Collect Alex's Envelope in Drawer B-02 to unlock live Audit Tickets.)</color>";
                    }
                    else
                    {
                        AuditFileDef f = sm.CurrentFile;
                        searchTicketPromptText.text =
                            $"<b>ACTIVE AUDIT TICKET ({f.code}  •  WAVE {sm.CurrentWave}/3):</b>  " +
                            $"Find <color=#1D4ED8><b>\"{f.searchQueryHint}\"</b></color> on HealthFind — watch closely for lookalike URLs!";
                    }
                }
                RefreshAutocomplete(searchInputField != null ? searchInputField.text : "");
                RefreshSearchResults(force: false);
            }
            else if (online && viewMode == BrowserViewMode.TyposquatDecoy && activeDecoyResult != null)
            {
                bool isDecoy = activeDecoyResult.isTyposquatDecoy;
                if (decoyTrapRowObj != null) decoyTrapRowObj.SetActive(isDecoy);
                if (decoyFlagBtnObj != null) decoyFlagBtnObj.SetActive(isDecoy);

                string urlLower = (activeDecoyResult.displayUrl ?? "").ToLowerInvariant();
                bool isEuGov = urlLower.Contains("europa.eu");
                bool isOfficialVita = !isDecoy && urlLower.Contains("vitapulse.com");

                // Style the entire website dynamically so every site feels like a distinct real website!
                Color navCol, heroCol;
                string brandName, navLinks, catTag, sideTitle, sideBody, footerTxt;

                if (isEuGov)
                {
                    navCol = new Color(0.06f, 0.20f, 0.46f, 1f);
                    heroCol = new Color(0.91f, 0.94f, 0.99f, 1f);
                    brandName = "★  EUROPEAN HEALTH DATA PORTAL";
                    navLinks = "Registries    ·    Clinical Guidance    ·    Audits    ·    Contact EU";
                    catTag = "OFFICIAL EU REGULATORY DIRECTORY";
                    sideTitle = "EU COMPLIANCE RECORD";
                    sideBody = "<b>Registry ID:</b> EU-HLTH-2026-0412\n<b>App:</b> VitaPulse Wellness\n<b>Status:</b> <color=#047857><b>ACTIVE</b></color>\n<b>Enforcement:</b> Zero bans or suspensions\n<b>Authority:</b> DG SANTE · Brussels";
                    footerTxt = "© 2026 European Union Digital Health Portal  •  Official Public Record  •  Accessibility";
                }
                else if (isOfficialVita)
                {
                    navCol = new Color(0.05f, 0.36f, 0.34f, 1f);
                    heroCol = new Color(0.90f, 0.97f, 0.96f, 1f);
                    brandName = "♥  VitaPulse Health";
                    navLinks = "Features    ·    Patient FAQ    ·    Privacy v4.2    ·    Support";
                    catTag = "OFFICIAL PATIENT SUPPORT CENTER";
                    sideTitle = "VERIFIED COMPANY INFO";
                    sideBody = "<b>Entity:</b> VitaPulse Health S.r.l.\n<b>HQ:</b> Via Brera 28, Milan, Italy\n<b>Privacy Policy:</b> v4.2 (Oct 2026)\n<b>Data Rights:</b> Full GDPR Export/Delete\n<b>TLS Cert:</b> Verified EV Certificate";
                    footerTxt = "© 2026 VitaPulse Health S.r.l. (Milan, Italy)  •  Privacy Policy v4.2  •  GDPR Center";
                }
                else if (isDecoy)
                {
                    navCol = new Color(0.16f, 0.22f, 0.32f, 1f);
                    heroCol = new Color(0.99f, 0.95f, 0.89f, 1f);
                    brandName = "⚡  VitaPulse Quick-Support Mirror";
                    navLinks = "Fast Downloads    ·    Security Patch    ·    Mirror Status    ·    Help";
                    catTag = "URGENT ACCOUNT NOTICE  •  EXTERNAL MIRROR";
                    sideTitle = "SERVER & MIRROR INFO";
                    sideBody = $"<b>Host:</b> {activeDecoyResult.displayUrl}\n<b>SSL Status:</b> Self-Signed / Unverified\n<b>WHOIS Age:</b> {activeDecoyResult.whoisAge}\n<b>Package:</b> vitapulse_fix_2026.exe\n<b>Note:</b> Verify URL spelling carefully!";
                    footerTxt = "Fast-Mirror CDN Network  •  Terms  •  Disclaimer  •  Contact Webmaster";
                }
                else
                {
                    navCol = new Color(0.28f, 0.14f, 0.20f, 1f);
                    heroCol = new Color(0.97f, 0.93f, 0.94f, 1f);
                    brandName = "📰  Independent Health Watch";
                    navLinks = "Latest    ·    Investigations    ·    Opinion    ·    Community";
                    catTag = "PUBLIC HEALTH ARTICLE  •  WEB PREVIEW";
                    sideTitle = "SOURCE & DOMAIN INFO";
                    sideBody = $"<b>Domain:</b> {activeDecoyResult.displayUrl}\n<b>WHOIS Age:</b> {activeDecoyResult.whoisAge}\n<b>Verification:</b> Pending DHIO Audit\n<b>Tip:</b> Always check author credentials & primary studies.";
                    footerTxt = "© 2026 Web Archive Preview  •  DHIO Read-Only Sandbox";
                }

                if (decoyNavbarBg != null) decoyNavbarBg.color = navCol;
                if (decoyHeroBg != null) decoyHeroBg.color = heroCol;
                if (decoyUrlBadgeText != null) decoyUrlBadgeText.text = brandName;
                if (decoyNavLinksText != null) decoyNavLinksText.text = navLinks;
                if (decoyCategoryTagText != null) decoyCategoryTagText.text = catTag;
                if (decoySidebarTitleText != null) decoySidebarTitleText.text = sideTitle;
                if (decoySidebarBodyText != null) decoySidebarBodyText.text = sideBody;
                if (decoyFooterText != null) decoyFooterText.text = footerTxt;

                if (decoySandboxLabelText != null)
                {
                    decoySandboxLabelText.text = isDecoy
                        ? "<b>DHIO SANDBOX INSPECTOR:</b>  Spot a lookalike URL or bad SSL padlock?"
                        : $"<b>DHIO BROWSER PREVIEW:</b>  Viewing <color=#67E8F9>{activeDecoyResult.displayUrl}</color>";
                }

                if (isDecoy)
                {
                    decoyHeadlineText.text = activeDecoyResult.decoyHeadline;
                    decoyBodyText.text =
                        $"{activeDecoyResult.decoyBody}\n\n" +
                        "<b>Recommended Action:</b>\n" +
                        "•  Click the verification button below to apply the immediate account patch.\n" +
                        "•  Keep this browser window open until the download completes.\n\n" +
                        "<color=#64748B><i>DHIO Sandbox Tip: Inspect the URL spelling & Padlock icon above before interacting with unknown downloads.</i></color>";
                }
                else
                {
                    AuditFileDef previewFile = (activeDecoyResult.targetFileIndex >= 0 && activeDecoyResult.targetFileIndex < Case01AuditData.Files.Length)
                        ? Case01AuditData.Files[activeDecoyResult.targetFileIndex]
                        : null;
                    decoyHeadlineText.text = previewFile != null ? previewFile.heroHeadline : activeDecoyResult.title;
                    if (previewFile != null)
                    {
                        var sb = new System.Text.StringBuilder();
                        sb.AppendLine($"<b>{previewFile.heroSubline}</b>");
                        sb.AppendLine($"<color=#64748B>Published by {previewFile.authorDisplay}  •  {previewFile.disclosureBadge}</color>\n");
                        foreach (AuditField f in previewFile.fields)
                        {
                            sb.AppendLine($"<b>{f.badge}:</b>  {f.value}\n");
                        }
                        sb.Append("<color=#047857><i>Read-only web preview — collect Alex's Envelope (Drawer B-02) to enable live DHIO Audit discrepancy tagging.</i></color>");
                        decoyBodyText.text = sb.ToString();
                    }
                    else
                    {
                        decoyBodyText.text = $"{activeDecoyResult.snippet}\n\n<color=#64748B><i>Read-only browser preview.</i></color>";
                    }
                }
            }

            if (preShift || sm == null)
            {
                if (supervisorWaitOverlay != null) supervisorWaitOverlay.SetActive(false);
                if (shiftFailedOverlay != null) shiftFailedOverlay.SetActive(false);
                if (postAuditBanner != null) postAuditBanner.SetActive(false);
                return;
            }

            bool supWait = sm.HasPendingSupervisorCall;
            if (supervisorWaitOverlay != null)
            {
                supervisorWaitOverlay.SetActive(supWait);
                if (supWait && supervisorWaitText != null)
                {
                    supervisorWaitText.text = sm.Phase == ShiftPhase.WaitingSupervisorCall1
                        ? "<b>DIR. ELENA FERRETTI CALLING — WAVE 1 COMPLETE</b>\nRules #3 & #4 (Hidden Ads + SSL/Typosquat Check) unlocked on your Desk Phone."
                        : "<b>DIR. ELENA FERRETTI CALLING — WAVE 2 COMPLETE</b>\nAlex Moretti's blog just went viral. Answer your Desk Phone for Wave 3!";
                }
            }

            bool failed = sm.Phase == ShiftPhase.ShiftFailed;
            if (shiftFailedOverlay != null)
            {
                shiftFailedOverlay.SetActive(failed);
                if (failed)
                {
                    shiftFailedReasonText.text = sm.FailReason;
                    shiftFailedStatsText.text =
                        $"Wave Reached: <b>{sm.CurrentWave}/3</b>   •   Files Cleared: <b>{sm.FilesAuditedCount}/9</b>   •   Typosquats Caught: <b>{sm.TyposquatsCaughtCount}</b>";
                    retryWaveBtnText.text = $"Retry Wave {sm.CurrentWave} Checkpoint";
                }
            }

            bool done = sm.Phase == ShiftPhase.ShiftCompleted ||
                        (MissionManager.Instance != null && MissionManager.Instance.CurrentState > MissionState.Alex_InspectBlogAndPolicy);
            if (postAuditBanner != null) postAuditBanner.SetActive(done && !failed && !supWait);

            if (viewMode == BrowserViewMode.ActiveAuditSite)
            {
                RefreshAuditWorkspace();
            }
        }

        private void RefreshChromeAndUrl(Case01ShiftManager sm, bool lanOn)
        {
            if (tabSearchBg != null) tabSearchBg.color = viewMode == BrowserViewMode.SearchHome ? new Color(0.22f, 0.29f, 0.40f, 1f) : new Color(0.11f, 0.14f, 0.20f, 1f);
            if (tabSiteBg != null) tabSiteBg.color = (viewMode == BrowserViewMode.ActiveAuditSite || viewMode == BrowserViewMode.TyposquatDecoy) ? new Color(0.22f, 0.29f, 0.40f, 1f) : new Color(0.11f, 0.14f, 0.20f, 1f);
            if (tabNewsBg != null) tabNewsBg.color = viewMode == BrowserViewMode.NewsFeed ? new Color(0.22f, 0.29f, 0.40f, 1f) : new Color(0.11f, 0.14f, 0.20f, 1f);

            if (tabSiteLabel != null)
            {
                if (viewMode == BrowserViewMode.TyposquatDecoy && activeDecoyResult != null) tabSiteLabel.text = "External Site";
                else if (sm != null && loadedCurrentAuditFile) tabSiteLabel.text = sm.CurrentFile.siteHeader;
                else tabSiteLabel.text = "Active Site (Search First)";
            }

            if (navBackBtn != null) navBackBtn.interactable = backStack.Count > 0;
            if (navFwdBtn != null) navFwdBtn.interactable = forwardStack.Count > 0;

            bool sslOk = true;
            string url = "https://search.healthfind.europa.eu/";
            string whoisAge = "";

            if (!lanOn)
            {
                sslOk = false;
                url = "chrome-error://err_internet_disconnected";
            }
            else if (viewMode == BrowserViewMode.NewsFeed)
            {
                url = "https://news.healthwire.europa.eu/live/vitapulse";
            }
            else if (viewMode == BrowserViewMode.TyposquatDecoy && activeDecoyResult != null)
            {
                sslOk = activeDecoyResult.sslValid;
                url = activeDecoyResult.displayUrl;
                whoisAge = activeDecoyResult.whoisAge;
            }
            else if (viewMode == BrowserViewMode.ActiveAuditSite && sm != null)
            {
                AuditFileDef f = sm.CurrentFile;
                sslOk = f.sslValid;
                url = (f.isSecureHttps ? "https://" : "http://") + f.domainDisplay;
                whoisAge = f.whoisAge;
            }

            if (browserUrlText != null) browserUrlText.text = url;
            if (sslPadlockIcon != null && sslPadlockBg != null)
            {
                sslPadlockIcon.sprite = Case01IconLibrary.GetIcon(sslOk ? "lock_ok" : "lock_warn");
                sslPadlockIcon.color = sslOk ? new Color(0.45f, 0.95f, 0.72f) : new Color(1f, 0.62f, 0.52f);
                sslPadlockBg.color = sslOk ? new Color(0.10f, 0.24f, 0.20f, 1f) : new Color(0.32f, 0.14f, 0.14f, 1f);
            }

            if (whoisLensPillObj != null && whoisLensPillText != null)
            {
                bool showWhois = sm != null && sm.HasWhoisLensModule && !string.IsNullOrEmpty(whoisAge);
                whoisLensPillObj.SetActive(showWhois);
                if (showWhois) whoisLensPillText.text = $"WHOIS: {whoisAge}";
            }
        }

        private void RefreshNewsContent(int wave)
        {
            if (newsTickerText == null || newsHeadlineText == null || newsBodyText == null) return;
            if (wave == 1)
            {
                newsTickerText.text = "LIVE  •  VitaPulse crosses 2.1M European downloads as leaked v1.0 privacy rumors circulate online";
                newsHeadlineText.text = "VitaPulse Boom: Legitimate Wellness Tool or Outdated Leak Panic?";
                newsBodyText.text =
                    "•  Official VitaPulse FAQ lists Privacy Policy v4.2 (October 2026) and active EU Wellness status.\n" +
                    "•  Self-styled 'whistleblowers' on free subdomains are citing a deprecated 2022 policy draft.\n" +
                    "•  Use HealthFind Search to locate each flagged link and inspect it against DHIO rules before 17:00.";
            }
            else if (wave == 2)
            {
                newsTickerText.text = "LIVE  •  Viral reel @DrMiracleHealth hits 4.2M views + typosquat mirrors proliferate";
                newsHeadlineText.text = "Influencer Miracle Claims & Typosquat Clones Flood Health Feeds";
                newsBodyText.text =
                    "•  Sponsored reels without disclosure and offshore '.biz' clones with self-signed SSL certs are spreading adware.\n" +
                    "•  Dir. Ferretti's Rules #3 & #4 are now active — click the URL Padlock to inspect TLS certificates!\n" +
                    "•  Install Marco's signed Defender upgrades via pop-ups ONLY after verifying Ticket # and SHA in DHIO Chat.";
            }
            else
            {
                newsTickerText.text = "BREAKING  •  Anonymous blog 'TruthHealthWatch' goes viral alleging VitaPulse sells all medical records";
                newsHeadlineText.text = "Viral Blog Sparks Mass Deletions — Final Wave 3 Audit Underway";
                newsBodyText.text =
                    "•  Check every cited Clinical Trial ID (Rule #5) and separate Sec. 4.2 sharing from record sales (Rule #6).\n" +
                    "•  C2 Network-Locked trojans may require unplugging Ethernet behind your 3D PC Tower!";
            }
        }

        private void RefreshAuditWorkspace()
        {
            var sm = Case01ShiftManager.Instance;
            if (sm == null) return;
            AuditFileDef file = sm.CurrentFile;

            // Style webpage header dynamically by webTemplate!
            Color mastCol = GetTemplateColor(file.webTemplate);
            if (webMastheadBg != null) webMastheadBg.GetComponent<Image>().color = mastCol;
            if (webMastheadBrandText != null) webMastheadBrandText.text = $"{file.siteHeader}   •   <color=#E2E8F0>{file.domainDisplay}</color>";
            if (webCategoryBadgeText != null) webCategoryBadgeText.text = $"{file.code} · {file.categoryTag}";
            if (webHeroHeadlineText != null) webHeroHeadlineText.text = file.heroHeadline;
            if (webHeroSublineText != null) webHeroSublineText.text = file.heroSubline;
            if (webAuthorText != null) webAuthorText.text = $"Author: <b>{file.authorDisplay}</b>   |   Badge: <b>{file.disclosureBadge}</b>";
            if (webDisclosureText != null) webDisclosureText.text = string.IsNullOrEmpty(file.clinicalTrialId)
                ? $"WHOIS: {file.whoisAge}"
                : $"WHOIS: {file.whoisAge}   |   Trial ID: <b>{file.clinicalTrialId}</b>";
            if (webFooterText != null) webFooterText.text = file.engagementFooter;

            for (int i = 0; i < leftFieldBtns.Length; i++)
            {
                if (i >= file.fields.Length)
                {
                    leftFieldBtns[i].gameObject.SetActive(false);
                    continue;
                }
                leftFieldBtns[i].gameObject.SetActive(true);
                AuditField f = file.fields[i];

                bool isMatched = f.discrepancyId >= 0 && sm.HasMatchedDiscrepancy(f.discrepancyId);
                bool isSel = selectedLeftFieldIdx == i;

                leftFieldBadges[i].text = isMatched ? "CAUGHT" : f.badge;
                leftFieldBadgeBgs[i].color = isMatched
                    ? Case01Palette.AlertCrimson
                    : (isSel ? Case01Palette.WarningOchre : new Color(0.16f, 0.22f, 0.30f, 1f));

                leftFieldValues[i].text = f.value;
                leftFieldBgs[i].color = isMatched
                    ? new Color(0.86f, 0.16f, 0.18f, 0.10f)
                    : (isSel ? new Color(0.96f, 0.85f, 0.44f, 0.35f) : Case01Palette.WebSurface);
            }

            if (inspectToggleBg != null && inspectToggleText != null)
            {
                inspectToggleBg.color = inspectMode ? Case01Palette.HighlightGold : new Color(0.18f, 0.23f, 0.31f, 1f);
                inspectToggleText.color = inspectMode ? Case01Palette.InkPrimary : Case01Palette.TextLight;
                inspectToggleText.text = inspectMode ? "INSPECTING [Space]" : "INSPECT [Space]";
            }

            RefreshReferenceBinder();
        }

        private static Color GetTemplateColor(string tpl)
        {
            switch (tpl)
            {
                case "portal": return new Color(0.08f, 0.32f, 0.48f, 1f);
                case "social": return new Color(0.36f, 0.18f, 0.52f, 1f);
                case "blog":   return new Color(0.58f, 0.14f, 0.16f, 1f);
                case "forum":  return new Color(0.62f, 0.34f, 0.08f, 1f);
                default:       return new Color(0.11f, 0.38f, 0.30f, 1f);
            }
        }

        private void RefreshReferenceBinder()
        {
            if (refCardsParent == null) return;
            var sm = Case01ShiftManager.Instance;
            int wave = sm != null ? sm.CurrentWave : 1;
            bool showGuidedGlow = sm != null && (sm.ShowGuidedTabHints || sm.IsClearSightActive) && inspectMode && selectedLeftFieldIdx >= 0;
            int targetDiscrepancyId = (showGuidedGlow && selectedLeftFieldIdx < sm.CurrentFile.fields.Length)
                ? sm.CurrentFile.fields[selectedLeftFieldIdx].discrepancyId
                : -1;

            for (int t = 0; t < 3; t++)
            {
                bool active = (int)activeRefTab == t;
                bool hasGuidedMatch = false;
                if (targetDiscrepancyId >= 0)
                {
                    foreach (var entry in Case01AuditData.ReferenceEntries)
                    {
                        if ((int)entry.tab == t && entry.minWaveUnlocked <= wave && Array.IndexOf(entry.matchingDiscrepancyIds, targetDiscrepancyId) >= 0)
                        {
                            hasGuidedMatch = true;
                            break;
                        }
                    }
                }

                refTabBgs[t].color = active
                    ? Case01Palette.ManilaBinder
                    : (hasGuidedMatch ? new Color(0.95f, 0.80f, 0.42f, 0.90f) : new Color(0.22f, 0.21f, 0.19f, 1f));
                refTabTexts[t].color = (active || hasGuidedMatch) ? Case01Palette.InkPrimary : new Color(0.84f, 0.80f, 0.72f);
            }

            refTabTexts[0].text = wave >= 2 ? "[1] RULES (1-6)" : "[1] RULES";
            refTabTexts[1].text = "[2] POLICY v4.2";
            refTabTexts[2].text = "[3] EU & SSL DB";

            for (int i = refCardsParent.childCount - 1; i >= 0; i--) Destroy(refCardsParent.GetChild(i).gameObject);
            refCardBtns.Clear();
            visibleRefEntries.Clear();

            foreach (RefEntryDef entry in Case01AuditData.ReferenceEntries)
            {
                if (entry.tab != activeRefTab || entry.minWaveUnlocked > wave) continue;

                int visIdx = visibleRefEntries.Count;
                visibleRefEntries.Add(entry);

                bool isMatchedHere = false;
                if (sm != null)
                {
                    foreach (int id in entry.matchingDiscrepancyIds)
                    {
                        if (sm.HasMatchedDiscrepancy(id)) { isMatchedHere = true; break; }
                    }
                }

                GameObject card = new GameObject($"RefCard_{visIdx}");
                card.transform.SetParent(refCardsParent, false);
                card.AddComponent<RectTransform>();
                LayoutElement cardLe = card.AddComponent<LayoutElement>();
                cardLe.minHeight = 94f; cardLe.preferredHeight = 98f; cardLe.flexibleHeight = 0f;

                Image bg = card.AddComponent<Image>();
                bg.sprite = roundedSprite; bg.type = Image.Type.Sliced;
                bg.color = isMatchedHere ? new Color(0.14f, 0.46f, 0.34f, 0.16f) : new Color(0.98f, 0.96f, 0.91f, 0.96f);

                Outline ol = card.AddComponent<Outline>();
                ol.effectColor = isMatchedHere ? Case01Palette.VerifiedPine : Case01Palette.PaperLine;
                ol.effectDistance = new Vector2(1.5f, -1.5f);

                Button btn = card.AddComponent<Button>();
                btn.targetGraphic = bg;
                btn.onClick.AddListener(() => OnRefCardClicked(visIdx));
                card.AddComponent<UIHoverFX>().Configure(1.012f);

                VerticalLayoutGroup vLay = card.AddComponent<VerticalLayoutGroup>();
                vLay.padding = new RectOffset(12, 12, 8, 8); vLay.spacing = 4;
                vLay.childControlWidth = true; vLay.childForceExpandWidth = true;
                vLay.childControlHeight = false; vLay.childForceExpandHeight = false;

                string newBadge = (entry.minWaveUnlocked == wave && wave >= 2) ? "  <color=#B82028>[NEW]</color>" : "";
                Text badgeTxt = MakeText(card.transform, "Badge", $"<b>{entry.badge}</b>{newBadge}", 13, Case01Palette.AlertCrimson, TextAnchor.MiddleLeft, true);
                badgeTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 20f);

                Text bodyTxt = MakeText(card.transform, "Body", entry.text, 14, Case01Palette.InkPrimary, TextAnchor.UpperLeft, false);
                bodyTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 56f);

                refCardBtns.Add(btn);
            }
            if (refCardsScrollRect != null)
            {
                Canvas.ForceUpdateCanvases();
                refCardsScrollRect.verticalNormalizedPosition = 1f;
            }
        }

        // ================= BROWSER MOUNT BUILDER =================

        private void BuildBrowserUI(Transform parent)
        {
            GameObject root = new GameObject("HealthWireBrowserRoot");
            root.transform.SetParent(parent, false);
            SetFill(root.AddComponent<RectTransform>(), 0f, 0f);

            VerticalLayoutGroup rootLay = root.AddComponent<VerticalLayoutGroup>();
            rootLay.padding = new RectOffset(8, 8, 6, 6); rootLay.spacing = 6;
            rootLay.childControlWidth = true; rootLay.childForceExpandWidth = true;
            rootLay.childControlHeight = true; rootLay.childForceExpandHeight = false;

            // 1. Tab Strip (38px)
            GameObject tabStrip = new GameObject("BrowserTabs");
            tabStrip.transform.SetParent(root.transform, false);
            tabStrip.AddComponent<RectTransform>();
            LayoutElement tabStripLe = tabStrip.AddComponent<LayoutElement>();
            tabStripLe.preferredHeight = 38f; tabStripLe.minHeight = 36f; tabStripLe.flexibleHeight = 0f;
            HorizontalLayoutGroup tLay = tabStrip.AddComponent<HorizontalLayoutGroup>();
            tLay.spacing = 6; tLay.childControlWidth = true; tLay.childForceExpandWidth = false; tLay.childControlHeight = true; tLay.childForceExpandHeight = true;

            tabSearchBtn = MakeButton(tabStrip.transform, "TabSearch", "HealthFind Search", new Color(0.22f, 0.29f, 0.40f, 1f), Color.white, 15, GoHome);
            LayoutElement tsLe = tabSearchBtn.gameObject.AddComponent<LayoutElement>();
            tsLe.minWidth = 210f; tsLe.preferredWidth = 210f; tsLe.flexibleWidth = 0f;
            tabSearchBg = tabSearchBtn.GetComponent<Image>();

            tabSiteBtn = MakeButton(tabStrip.transform, "TabSite", "Active Site (Audit)", new Color(0.11f, 0.14f, 0.20f, 1f), Case01Palette.TextLight, 15, () =>
            {
                var sm = Case01ShiftManager.Instance;
                bool preShiftNow = (MissionManager.Instance != null && MissionManager.Instance.CurrentState < MissionState.Alex_InspectBlogAndPolicy)
                                   || (sm != null && sm.Phase == ShiftPhase.LockedPreShift);
                if (preShiftNow)
                {
                    NavigateTo(BrowserViewMode.ActiveAuditSite);
                    return;
                }
                if (activeDecoyResult != null && viewMode == BrowserViewMode.TyposquatDecoy) return;
                if (!loadedCurrentAuditFile)
                {
                    SoundManager.Instance?.Play("ui_click", 0.35f);
                    Case01DesktopOS.Instance?.ShowOSToast(
                        "Find Site on HealthFind First",
                        "Select the active ticket's real website from HealthFind Search below (watch out for typosquat clones!).",
                        false,
                        null);
                    NavigateTo(BrowserViewMode.SearchHome, recordHistory: false);
                    return;
                }
                NavigateTo(BrowserViewMode.ActiveAuditSite);
            });
            LayoutElement tSiteLe = tabSiteBtn.gameObject.AddComponent<LayoutElement>();
            tSiteLe.minWidth = 275f; tSiteLe.preferredWidth = 275f; tSiteLe.flexibleWidth = 0f;
            tabSiteBg = tabSiteBtn.GetComponent<Image>();
            tabSiteLabel = tabSiteBtn.GetComponentInChildren<Text>();

            tabNewsBtn = MakeButton(tabStrip.transform, "TabNews", "HealthWire Daily", new Color(0.11f, 0.14f, 0.20f, 1f), Case01Palette.TextLight, 15, () => NavigateTo(BrowserViewMode.NewsFeed));
            LayoutElement tNewsLe = tabNewsBtn.gameObject.AddComponent<LayoutElement>();
            tNewsLe.minWidth = 205f; tNewsLe.preferredWidth = 205f; tNewsLe.flexibleWidth = 0f;
            tabNewsBg = tabNewsBtn.GetComponent<Image>();

            GameObject spacer = new GameObject("TabSpacer");
            spacer.transform.SetParent(tabStrip.transform, false);
            spacer.AddComponent<RectTransform>();
            spacer.AddComponent<LayoutElement>().flexibleWidth = 1f;

            // 2. Navigation & Smart Address Bar (42px)
            RectTransform navBar = MakePanel(root.transform, "NavBar", Case01Palette.GlassElevated, false, true);
            LayoutElement navBarLe = navBar.gameObject.AddComponent<LayoutElement>();
            navBarLe.preferredHeight = 42f; navBarLe.minHeight = 38f; navBarLe.flexibleHeight = 0f;
            HorizontalLayoutGroup nLay = navBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            nLay.padding = new RectOffset(8, 8, 4, 4); nLay.spacing = 6;
            nLay.childControlWidth = true; nLay.childForceExpandWidth = false; nLay.childControlHeight = true; nLay.childForceExpandHeight = true;

            navBackBtn = MakeNavIconButton(navBar, "Back", "back", NavigateBack);
            navFwdBtn = MakeNavIconButton(navBar, "Fwd", "forward", NavigateForward);
            MakeNavIconButton(navBar, "Reload", "reload", () => { SoundManager.Instance?.Play("ui_click", 0.35f); cachedSearchSignature = ""; RefreshAll(); });
            MakeNavIconButton(navBar, "Home", "home", GoHome);

            // Interactive SSL Padlock Button
            RectTransform lockRt = MakePanel(navBar, "SslPadlock", new Color(0.10f, 0.24f, 0.20f, 1f), true, true);
            LayoutElement lockLe = lockRt.gameObject.AddComponent<LayoutElement>();
            lockLe.minWidth = 42f; lockLe.preferredWidth = 42f; lockLe.flexibleWidth = 0f;
            sslPadlockBg = lockRt.GetComponent<Image>();
            sslPadlockBtn = lockRt.gameObject.AddComponent<Button>();
            sslPadlockBtn.targetGraphic = sslPadlockBg;
            sslPadlockBtn.onClick.AddListener(ToggleSslPopover);
            sslPadlockIcon = Case01IconLibrary.AttachIcon(lockRt, "lock_ok", 20f, new Color(0.45f, 0.95f, 0.72f));

            // Address URL Field
            RectTransform urlBar = MakePanel(navBar, "UrlBar", new Color(0.06f, 0.08f, 0.12f, 1f), false, true);
            LayoutElement urlLe = urlBar.gameObject.AddComponent<LayoutElement>();
            urlLe.minWidth = 120f; urlLe.preferredWidth = 0f; urlLe.flexibleWidth = 1f;
            browserUrlText = MakeText(urlBar, "UrlTxt", "https://search.healthfind.europa.eu/", 15, new Color(0.84f, 0.90f, 0.96f), TextAnchor.MiddleLeft, false);
            if (monoFont != null) browserUrlText.font = monoFont;
            SetFill(browserUrlText.GetComponent<RectTransform>(), 14f, 2f);

            // WHOIS Auto-Lens Pill (appears when module installed)
            RectTransform wPill = MakePanel(navBar, "WhoisPill", new Color(0.12f, 0.24f, 0.42f, 1f), false, true);
            LayoutElement wpLe = wPill.gameObject.AddComponent<LayoutElement>();
            wpLe.minWidth = 260f; wpLe.preferredWidth = 260f; wpLe.flexibleWidth = 0f;
            whoisLensPillText = MakeText(wPill, "WT", "", 13, new Color(0.75f, 0.90f, 1f), TextAnchor.MiddleCenter, true);
            SetFill(whoisLensPillText.GetComponent<RectTransform>(), 8f, 2f);
            whoisLensPillObj = wPill.gameObject;
            whoisLensPillObj.SetActive(false);

            // 2b. Authentic Chrome / Edge Bookmarks Bar
            RectTransform bmBar = MakePanel(root.transform, "BookmarksBar", new Color(0.08f, 0.11f, 0.16f, 1f), false, false);
            LayoutElement bmLe = bmBar.gameObject.AddComponent<LayoutElement>();
            bmLe.preferredHeight = 32f; bmLe.minHeight = 30f; bmLe.flexibleHeight = 0f;
            HorizontalLayoutGroup bmLay = bmBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            bmLay.padding = new RectOffset(12, 12, 3, 3); bmLay.spacing = 8;
            bmLay.childControlWidth = false; bmLay.childForceExpandWidth = false;
            bmLay.childControlHeight = true; bmLay.childForceExpandHeight = true;

            AddBookmarkChip(bmBar, "★  HealthFind Home",   148f, GoHome);
            AddBookmarkChip(bmBar, "📰  HealthWire Daily", 156f, () => NavigateTo(BrowserViewMode.NewsFeed));
            AddBookmarkChip(bmBar, "🔍  VitaPulse Search", 152f, () => RunSearch("vitapulse"));
            AddBookmarkChip(bmBar, "📄  Policy v4.2 PDF",  148f, () => Case01DesktopOS.Instance?.OpenApp("policy"));
            AddBookmarkChip(bmBar, "🛡  DHIO Defender",    140f, () => Case01DesktopOS.Instance?.OpenApp("defender"));

            // 3. Responsive Viewport (fills 100% of remaining window height at ANY resolution/aspect ratio!)
            RectTransform viewport = MakePanel(root.transform, "BrowserViewport", Case01Palette.GlassDark, false, true);
            LayoutElement vpLe = viewport.gameObject.AddComponent<LayoutElement>();
            vpLe.flexibleHeight = 1f; vpLe.minHeight = 300f; vpLe.preferredHeight = 0f;

            BuildPreShiftView(viewport);
            BuildOfflineView(viewport);
            BuildSearchHomePage(viewport);
            BuildTyposquatDecoyPage(viewport);
            BuildNewsTab(viewport);
            BuildAuditTab(viewport);
            // Global shift overlays live directly on BrowserViewport so they are NEVER hidden behind other tabs!
            BuildPostAuditBanner(viewport);
            BuildSupervisorWaitOverlay(viewport);
            BuildShiftFailedOverlay(viewport);
            BuildSslPopover(viewport);
        }

        private void BuildSslPopover(Transform parent)
        {
            RectTransform pop = MakePanel(parent, "SslCertPopover", Case01Palette.GlassDark, true, true);
            pop.anchorMin = new Vector2(0f, 1f); pop.anchorMax = new Vector2(0f, 1f); pop.pivot = new Vector2(0f, 1f);
            pop.sizeDelta = new Vector2(510f, 326f); pop.anchoredPosition = new Vector2(140f, -8f);
            Outline ol = pop.gameObject.AddComponent<Outline>();
            ol.effectColor = Case01Palette.FocusCyan; ol.effectDistance = new Vector2(2f, -2f);

            VerticalLayoutGroup v = pop.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(20, 20, 18, 16); v.spacing = 12;
            v.childControlWidth = true; v.childForceExpandWidth = true;
            v.childControlHeight = false; v.childForceExpandHeight = false;

            sslPopoverBodyText = MakeText(pop, "Body", "", 15, Case01Palette.TextLight, TextAnchor.UpperLeft, false);
            if (monoFont != null) sslPopoverBodyText.font = monoFont;
            sslPopoverBodyText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 226f);

            GameObject row = new GameObject("Row");
            row.transform.SetParent(pop, false);
            row.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 42f);
            HorizontalLayoutGroup h = row.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 10; h.childControlWidth = true; h.childForceExpandWidth = true; h.childControlHeight = true;

            sslInspectCertBtn = MakeButton(row.transform, "InspectSsl", "Flag Bad SSL (Rule #4)", Case01Palette.WarningOchre, Color.white, 14, OnInspectSslCertClicked);
            sslFlagTypoBtn = MakeButton(row.transform, "FlagTypoSsl", "Flag Typosquat (+5 DHLI)", Case01Palette.VerifiedPine, Color.white, 14, OnFlagTyposquatClicked);
            sslFlagTypoBtn.gameObject.SetActive(false);
            MakeButton(row.transform, "CloseSsl", "Close", new Color(0.22f, 0.26f, 0.34f), Color.white, 14, () => pop.gameObject.SetActive(false));

            sslPopoverObj = pop.gameObject;
            sslPopoverObj.SetActive(false);
        }

        private void BuildOfflineView(Transform parent)
        {
            RectTransform off = MakePanel(parent, "OfflineView", Case01Palette.WebWhite, true, true);
            SetFill(off, 0f, 0f);
            VerticalLayoutGroup v = off.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(140, 140, 120, 80); v.spacing = 18;
            v.childControlWidth = true; v.childForceExpandWidth = false;
            v.childControlHeight = false; v.childForceExpandHeight = false;

            Image offIc = Case01IconLibrary.AttachIcon(off, "lan_off", 72f, Case01Palette.WarningOchre);
            LayoutElement icLe = offIc.gameObject.AddComponent<LayoutElement>();
            icLe.minWidth = 72f; icLe.preferredWidth = 72f; icLe.flexibleWidth = 0f;
            Text offT = MakeText(off, "T", "No Internet Connection", 34, Case01Palette.WebInk, TextAnchor.MiddleLeft, true);
            offT.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 46f);
            offT.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Text offD = MakeText(off, "D",
                "Workstation-12 is physically air-gapped (Ethernet cable unplugged).\n\n" +
                "•  Error: <b>ERR_INTERNET_DISCONNECTED</b>\n" +
                "•  Press <b>[Esc]</b>, click the <b>PC Tower</b> on the right side of your desk, and plug the RJ-45 Ethernet cable back in.",
                19, Case01Palette.WebMuted, TextAnchor.UpperLeft, false);
            offD.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 150f);
            offD.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            Button exitBtn = MakeButton(off, "ExitToTower", "Step Out to Desk [Esc]", Case01Palette.WebBlue, Color.white, 17, () => CloseToOffice(true));
            exitBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(280f, 52f);
            LayoutElement ebLe = exitBtn.gameObject.AddComponent<LayoutElement>();
            ebLe.minWidth = 280f; ebLe.preferredWidth = 280f; ebLe.flexibleWidth = 0f;

            offlineViewObj = off.gameObject;
            offlineViewObj.SetActive(false);
        }

        private void AddBookmarkChip(Transform parent, string label, float width, UnityEngine.Events.UnityAction onClick)
        {
            Button btn = MakeButton(parent, "BM_" + label, label, new Color(0.13f, 0.17f, 0.24f, 0.92f), new Color(0.84f, 0.90f, 0.96f, 1f), 12, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.35f);
                onClick?.Invoke();
            });
            btn.GetComponent<RectTransform>().sizeDelta = new Vector2(width, 24f);
        }

        private void AddSpeedDialCard(Transform parent, string title, string subtitle, string urlHint, Color stripeCol, UnityEngine.Events.UnityAction onClick)
        {
            RectTransform card = MakePanel(parent, "SD_" + title, Case01Palette.WebWhite, true, true);
            LayoutElement le = card.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 96f; le.preferredHeight = 104f; le.flexibleHeight = 0f;
            Outline ol = card.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0.80f, 0.85f, 0.92f, 1f); ol.effectDistance = new Vector2(1.2f, -1.2f);
            Button btn = card.gameObject.AddComponent<Button>();
            btn.targetGraphic = card.GetComponent<Image>();
            btn.onClick.AddListener(onClick);
            card.gameObject.AddComponent<UIHoverFX>().Configure(1.018f);

            HorizontalLayoutGroup hl = card.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.padding = new RectOffset(0, 16, 0, 0); hl.spacing = 14;
            hl.childControlWidth = true; hl.childForceExpandWidth = false;
            hl.childControlHeight = true; hl.childForceExpandHeight = true;

            RectTransform stripe = MakePanel(card, "Stripe", stripeCol, false, false);
            LayoutElement sLe = stripe.gameObject.AddComponent<LayoutElement>();
            sLe.minWidth = 6f; sLe.preferredWidth = 6f; sLe.flexibleWidth = 0f;

            GameObject col = new GameObject("TxtCol");
            col.transform.SetParent(card, false);
            col.AddComponent<RectTransform>();
            col.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup vl = col.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(2, 2, 12, 10); vl.spacing = 4;
            vl.childControlWidth = true; vl.childForceExpandWidth = true;
            vl.childControlHeight = false; vl.childForceExpandHeight = false;

            Text t = MakeText(col.transform, "T", title, 16, Case01Palette.WebInk, TextAnchor.MiddleLeft, true);
            t.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 24f);
            Text sub = MakeText(col.transform, "S", subtitle, 13, new Color(0.30f, 0.36f, 0.46f, 1f), TextAnchor.UpperLeft, false);
            sub.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 34f);
            Text u = MakeText(col.transform, "U", urlHint, 12, new Color(0.04f, 0.48f, 0.36f, 1f), TextAnchor.MiddleLeft, false);
            if (monoFont != null) u.font = monoFont;
            u.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 18f);
        }

        private void BuildSearchHomePage(Transform parent)
        {
            // Airy, Aesthetic Soft Cloud-Mist Chrome Start & Search Page (never gloomy, never glaring!)
            RectTransform page = MakePanel(parent, "SearchHomePage", new Color(0.93f, 0.95f, 0.98f, 1f), true, true);
            SetFill(page, 0f, 0f);
            VerticalLayoutGroup v = page.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(86, 86, 20, 16); v.spacing = 12;
            v.childControlWidth = true; v.childForceExpandWidth = true;
            v.childControlHeight = true; v.childForceExpandHeight = false;

            // Active Ticket / Standby Prompt Banner
            RectTransform ticketCard = MakePanel(page, "TicketBanner", new Color(0.87f, 0.93f, 0.99f, 1f), false, true);
            LayoutElement tcLe = ticketCard.gameObject.AddComponent<LayoutElement>();
            tcLe.preferredHeight = 44f; tcLe.minHeight = 40f; tcLe.flexibleHeight = 0f;
            Outline tOl = ticketCard.gameObject.AddComponent<Outline>();
            tOl.effectColor = new Color(0.62f, 0.78f, 0.96f, 1f); tOl.effectDistance = new Vector2(1f, -1f);
            searchTicketPromptText = MakeText(ticketCard, "TickTxt", "", 15, new Color(0.08f, 0.16f, 0.28f, 1f), TextAnchor.MiddleLeft, false);
            SetFill(searchTicketPromptText.GetComponent<RectTransform>(), 18f, 4f);

            // Brand + Search Input Row
            Text brand = MakeText(page, "Brand", "<color=#2563EB><b>Health</b></color><color=#059669><b>Find</b></color>   <color=#475569><size=15>EU Public Health Search Engine  •  Inspect URLs Carefully Before Clicking</size></color>", 30, Case01Palette.WebInk, TextAnchor.MiddleLeft, true);
            LayoutElement brLe = brand.gameObject.AddComponent<LayoutElement>();
            brLe.preferredHeight = 38f; brLe.minHeight = 34f; brLe.flexibleHeight = 0f;

            GameObject searchRow = new GameObject("SearchBarRow");
            searchRow.transform.SetParent(page, false);
            searchRow.AddComponent<RectTransform>();
            LayoutElement srLe = searchRow.AddComponent<LayoutElement>();
            srLe.preferredHeight = 48f; srLe.minHeight = 44f; srLe.flexibleHeight = 0f;
            HorizontalLayoutGroup sLay = searchRow.AddComponent<HorizontalLayoutGroup>();
            sLay.spacing = 10; sLay.childControlWidth = true; sLay.childForceExpandWidth = false; sLay.childControlHeight = true; sLay.childForceExpandHeight = true;

            RectTransform inpRt = MakePanel(searchRow.transform, "InputBg", Case01Palette.WebWhite, true, true);
            LayoutElement inpLe = inpRt.gameObject.AddComponent<LayoutElement>();
            inpLe.minWidth = 200f; inpLe.preferredWidth = 0f; inpLe.flexibleWidth = 1f;
            Outline iOl = inpRt.gameObject.AddComponent<Outline>();
            iOl.effectColor = new Color(0.75f, 0.81f, 0.88f, 1f); iOl.effectDistance = new Vector2(1.5f, -1.5f);

            searchInputField = inpRt.gameObject.AddComponent<InputField>();
            Text inpTxt = MakeText(inpRt, "Text", "", 17, Case01Palette.WebInk, TextAnchor.MiddleLeft, false);
            inpTxt.supportRichText = false;
            SetFill(inpTxt.GetComponent<RectTransform>(), 18f, 4f);
            Text phTxt = MakeText(inpRt, "Placeholder", "Search HealthFind — type a domain, topic, or click a quick-search chip...", 15, new Color(0.45f, 0.52f, 0.62f, 1f), TextAnchor.MiddleLeft, false);
            SetFill(phTxt.GetComponent<RectTransform>(), 18f, 4f);
            searchInputField.textComponent = inpTxt;
            searchInputField.placeholder = phTxt;
            searchInputField.caretColor = Case01Palette.WebBlue;
            searchInputField.onValueChanged.AddListener(OnSearchInputChanged);
            searchInputField.onEndEdit.AddListener(val => { if (!string.IsNullOrEmpty(val)) RunSearch(val); });

            Button searchGoBtn = MakeButton(searchRow.transform, "SearchGo", "🔍  Search", Case01Palette.WebBlue, Color.white, 16, () => RunSearch(searchInputField.text));
            LayoutElement sgLe = searchGoBtn.gameObject.AddComponent<LayoutElement>();
            sgLe.minWidth = 150f; sgLe.preferredWidth = 150f; sgLe.flexibleWidth = 0f;

            // Compact Horizontal Quick-Search Suggestions Strip (38px — never pushes results off-screen!)
            GameObject autoBox = new GameObject("AutocompleteChips");
            autoBox.transform.SetParent(page, false);
            autoBox.AddComponent<RectTransform>();
            LayoutElement abLe = autoBox.AddComponent<LayoutElement>();
            abLe.preferredHeight = 36f; abLe.minHeight = 34f; abLe.flexibleHeight = 0f;
            HorizontalLayoutGroup aLay = autoBox.AddComponent<HorizontalLayoutGroup>();
            aLay.spacing = 8; aLay.childControlWidth = true; aLay.childForceExpandWidth = true; aLay.childControlHeight = true; aLay.childForceExpandHeight = true;
            autocompleteParent = autoBox.transform;

            // Optional "no exact match" feedback note
            searchMetaHintText = MakeText(page, "MetaHint", "", 14, new Color(0.70f, 0.36f, 0.08f), TextAnchor.MiddleLeft, false);
            LayoutElement mhLe = searchMetaHintText.gameObject.AddComponent<LayoutElement>();
            mhLe.preferredHeight = 22f; mhLe.minHeight = 20f; mhLe.flexibleHeight = 0f;
            searchMetaHintText.gameObject.SetActive(false);

            // Scrollable Results Container (fits 100% of remaining height with smooth scroll!)
            RectTransform resContent = MakeScrollArea(page, "ResultsScroll", new Color(0f, 0f, 0f, 0f), false, out searchResultsScrollRect);
            VerticalLayoutGroup rLay = resContent.gameObject.AddComponent<VerticalLayoutGroup>();
            rLay.spacing = 10; rLay.padding = new RectOffset(2, 8, 2, 12);
            rLay.childControlWidth = true; rLay.childForceExpandWidth = true;
            rLay.childControlHeight = true; rLay.childForceExpandHeight = false;
            searchResultsParent = resContent;

            searchHomeObj = page.gameObject;
        }

        private void BuildTyposquatDecoyPage(Transform parent)
        {
            // Full Multi-Section Realistic Website Renderer (adapts branding/colors/layout per site!)
            RectTransform page = MakePanel(parent, "TyposquatDecoyPage", new Color(0.95f, 0.96f, 0.98f, 1f), true, true);
            SetFill(page, 0f, 0f);
            VerticalLayoutGroup v = page.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(0, 0, 0, 0); v.spacing = 0;
            v.childControlWidth = true; v.childForceExpandWidth = true;
            v.childControlHeight = true; v.childForceExpandHeight = false;

            // 1. Real Website Top Navigation Bar (Brand Logo + Site Menu Links)
            RectTransform navHdr = MakePanel(page, "SiteNavbar", new Color(0.10f, 0.26f, 0.42f, 1f), false, false);
            LayoutElement nhLe = navHdr.gameObject.AddComponent<LayoutElement>();
            nhLe.preferredHeight = 56f; nhLe.minHeight = 54f; nhLe.flexibleHeight = 0f;
            decoyNavbarBg = navHdr.GetComponent<Image>();
            HorizontalLayoutGroup nhLay = navHdr.gameObject.AddComponent<HorizontalLayoutGroup>();
            nhLay.padding = new RectOffset(44, 44, 8, 8); nhLay.spacing = 16;
            nhLay.childControlWidth = true; nhLay.childForceExpandWidth = false;
            nhLay.childControlHeight = true; nhLay.childForceExpandHeight = true;

            decoyUrlBadgeText = MakeText(navHdr, "SiteBrand", "PORTAL", 18, Color.white, TextAnchor.MiddleLeft, true);
            decoyUrlBadgeText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            decoyNavLinksText = MakeText(navHdr, "SiteNavLinks", "Home   ·   About   ·   Privacy   ·   Contact", 13, new Color(0.86f, 0.92f, 0.98f, 0.92f), TextAnchor.MiddleRight, false);
            LayoutElement nlLe = decoyNavLinksText.gameObject.AddComponent<LayoutElement>();
            nlLe.minWidth = 360f; nlLe.preferredWidth = 420f; nlLe.flexibleWidth = 0f;

            // 2. Scrollable Webpage Body (Hero Banner + 2-Column Article/Sidebar + Footer)
            RectTransform webScroll = MakeScrollArea(page, "WebPageScroll", new Color(0.95f, 0.96f, 0.98f, 1f), false, out _);
            VerticalLayoutGroup wsLay = webScroll.gameObject.AddComponent<VerticalLayoutGroup>();
            wsLay.padding = new RectOffset(0, 0, 0, 18); wsLay.spacing = 18;
            wsLay.childControlWidth = true; wsLay.childForceExpandWidth = true;
            wsLay.childControlHeight = true; wsLay.childForceExpandHeight = false;

            // 2a. Website Hero Banner
            RectTransform hero = MakePanel(webScroll, "SiteHero", new Color(0.90f, 0.94f, 0.99f, 1f), false, false);
            decoyHeroBg = hero.GetComponent<Image>();
            VerticalLayoutGroup hLay = hero.gameObject.AddComponent<VerticalLayoutGroup>();
            hLay.padding = new RectOffset(52, 52, 22, 22); hLay.spacing = 6;
            hLay.childControlWidth = true; hLay.childForceExpandWidth = true;
            hLay.childControlHeight = true; hLay.childForceExpandHeight = false;

            decoyCategoryTagText = MakeText(hero, "CatTag", "OFFICIAL PORTAL", 12, new Color(0.12f, 0.36f, 0.62f, 1f), TextAnchor.MiddleLeft, true);
            LayoutElement ctLe = decoyCategoryTagText.gameObject.AddComponent<LayoutElement>();
            ctLe.preferredHeight = 20f; ctLe.minHeight = 18f; ctLe.flexibleHeight = 0f;

            decoyHeadlineText = MakeText(hero, "H", "", 27, Case01Palette.InkPrimary, TextAnchor.UpperLeft, true);
            decoyHeadlineText.lineSpacing = 1.15f;

            // 2b. 2-Column Main Content + Right Sidebar
            GameObject colsGo = new GameObject("WebCols");
            colsGo.transform.SetParent(webScroll, false);
            colsGo.AddComponent<RectTransform>();
            HorizontalLayoutGroup colsLay = colsGo.AddComponent<HorizontalLayoutGroup>();
            colsLay.padding = new RectOffset(52, 52, 0, 0); colsLay.spacing = 24;
            colsLay.childControlWidth = true; colsLay.childForceExpandWidth = false;
            colsLay.childControlHeight = true; colsLay.childForceExpandHeight = false;

            // Left Main Article Card
            RectTransform mainCard = MakePanel(colsGo.transform, "MainArticleCard", Case01Palette.WebWhite, false, true);
            LayoutElement mcLe = mainCard.gameObject.AddComponent<LayoutElement>();
            mcLe.flexibleWidth = 1f; mcLe.minWidth = 420f;
            Outline mcOl = mainCard.gameObject.AddComponent<Outline>();
            mcOl.effectColor = new Color(0.84f, 0.88f, 0.93f, 1f); mcOl.effectDistance = new Vector2(1f, -1f);
            VerticalLayoutGroup mcLay = mainCard.gameObject.AddComponent<VerticalLayoutGroup>();
            mcLay.padding = new RectOffset(28, 28, 24, 24); mcLay.spacing = 16;
            mcLay.childControlWidth = true; mcLay.childForceExpandWidth = true;
            mcLay.childControlHeight = true; mcLay.childForceExpandHeight = false;

            decoyBodyText = MakeText(mainCard, "B", "", 16, new Color(0.14f, 0.18f, 0.25f, 1f), TextAnchor.UpperLeft, false);
            decoyBodyText.lineSpacing = 1.32f;

            // The fake website's own deceptive CTA button (only shown on typosquat clones!)
            GameObject fakeCtaRow = new GameObject("FakeSiteCta");
            fakeCtaRow.transform.SetParent(mainCard, false);
            decoyTrapRowObj = fakeCtaRow;
            fakeCtaRow.AddComponent<RectTransform>();
            LayoutElement fcLe = fakeCtaRow.AddComponent<LayoutElement>();
            fcLe.preferredHeight = 52f; fcLe.minHeight = 48f; fcLe.flexibleHeight = 0f;
            HorizontalLayoutGroup fcH = fakeCtaRow.AddComponent<HorizontalLayoutGroup>();
            fcH.spacing = 14; fcH.childControlWidth = false; fcH.childForceExpandWidth = false; fcH.childControlHeight = true; fcH.childForceExpandHeight = true;

            Button trapBtn = MakeButton(fakeCtaRow.transform, "TrapSubmit", "Verify Account & Download Patch (.exe)", Case01Palette.WarningOchre, Color.white, 16, () =>
            {
                Case01ThreatController.Instance?.TriggerInfection($"Executed payload on typosquat clone {activeDecoyResult?.displayUrl}!", forceC2Lock: true);
            });
            trapBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(390f, 48f);

            // Right Info Sidebar Card
            RectTransform sideCard = MakePanel(colsGo.transform, "SideInfoCard", Case01Palette.WebWhite, false, true);
            LayoutElement scLe = sideCard.gameObject.AddComponent<LayoutElement>();
            scLe.minWidth = 310f; scLe.preferredWidth = 330f; scLe.flexibleWidth = 0f;
            Outline scOl = sideCard.gameObject.AddComponent<Outline>();
            scOl.effectColor = new Color(0.84f, 0.88f, 0.93f, 1f); scOl.effectDistance = new Vector2(1f, -1f);
            VerticalLayoutGroup scLay = sideCard.gameObject.AddComponent<VerticalLayoutGroup>();
            scLay.padding = new RectOffset(20, 20, 18, 20); scLay.spacing = 10;
            scLay.childControlWidth = true; scLay.childForceExpandWidth = true;
            scLay.childControlHeight = true; scLay.childForceExpandHeight = false;

            decoySidebarTitleText = MakeText(sideCard, "SideHdr", "SITE DETAILS", 12, new Color(0.14f, 0.36f, 0.62f, 1f), TextAnchor.MiddleLeft, true);
            RectTransform sDiv = MakePanel(sideCard, "SDiv", Case01Palette.WebBorder, false, false);
            LayoutElement sdLe = sDiv.gameObject.AddComponent<LayoutElement>();
            sdLe.preferredHeight = 1f; sdLe.minHeight = 1f; sdLe.flexibleHeight = 0f;
            decoySidebarBodyText = MakeText(sideCard, "SideBody", "", 14, new Color(0.22f, 0.27f, 0.35f, 1f), TextAnchor.UpperLeft, false);
            decoySidebarBodyText.lineSpacing = 1.38f;

            // 2c. Website Footer Strip
            decoyFooterText = MakeText(webScroll, "SiteFooter", "© 2026 Digital Health Web Portal", 12, new Color(0.45f, 0.50f, 0.58f, 1f), TextAnchor.MiddleCenter, false);
            LayoutElement ftLe = decoyFooterText.gameObject.AddComponent<LayoutElement>();
            ftLe.preferredHeight = 32f; ftLe.minHeight = 28f; ftLe.flexibleHeight = 0f;

            // 3. Distinct Dark-Glass DHIO Sandbox Forensic Toolbar at bottom
            RectTransform sandboxBar = MakePanel(page, "DhioSandboxBar", Case01Palette.GlassDark, false, false);
            LayoutElement sbLe = sandboxBar.gameObject.AddComponent<LayoutElement>();
            sbLe.preferredHeight = 62f; sbLe.minHeight = 58f; sbLe.flexibleHeight = 0f;
            HorizontalLayoutGroup sbH = sandboxBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            sbH.padding = new RectOffset(22, 22, 10, 10); sbH.spacing = 14;
            sbH.childControlWidth = true; sbH.childForceExpandWidth = false; sbH.childControlHeight = true; sbH.childForceExpandHeight = true;

            decoySandboxLabelText = MakeText(sandboxBar, "SbLbl", "<b>DHIO SANDBOX INSPECTOR:</b>  Spot a lookalike URL or bad SSL padlock?", 14, Case01Palette.TextLight, TextAnchor.MiddleLeft, false);
            LayoutElement sblLe = decoySandboxLabelText.gameObject.AddComponent<LayoutElement>();
            sblLe.minWidth = 120f; sblLe.preferredWidth = 0f; sblLe.flexibleWidth = 1f;

            Button flagBtn = MakeButton(sandboxBar, "FlagTypo", "FLAG TYPOSQUAT & REPORT (+5 DHLI)", Case01Palette.VerifiedPine, Color.white, 14, OnFlagTyposquatClicked);
            decoyFlagBtnObj = flagBtn.gameObject;
            LayoutElement flLe = flagBtn.gameObject.AddComponent<LayoutElement>();
            flLe.minWidth = 310f; flLe.preferredWidth = 310f; flLe.flexibleWidth = 0f;

            Button backSearchBtn = MakeButton(sandboxBar, "BackToSearch", "← Back to HealthFind", new Color(0.22f, 0.27f, 0.36f), Color.white, 14, () =>
            {
                activeDecoyResult = null;
                NavigateTo(BrowserViewMode.SearchHome, recordHistory: false);
            });
            LayoutElement bsLe = backSearchBtn.gameObject.AddComponent<LayoutElement>();
            bsLe.minWidth = 200f; bsLe.preferredWidth = 200f; bsLe.flexibleWidth = 0f;

            decoySiteObj = page.gameObject;
            decoySiteObj.SetActive(false);
        }

        private void BuildNewsTab(Transform parent)
        {
            // Editorial European Digital Health News Portal (Reuters / Politico Europe aesthetic)
            RectTransform page = MakePanel(parent, "NewsTab", new Color(0.94f, 0.96f, 0.98f, 1f), true, true);
            SetFill(page, 0f, 0f);
            VerticalLayoutGroup vLay = page.gameObject.AddComponent<VerticalLayoutGroup>();
            vLay.padding = new RectOffset(0, 0, 0, 0); vLay.spacing = 0;
            vLay.childControlWidth = true; vLay.childForceExpandWidth = true;
            vLay.childControlHeight = true; vLay.childForceExpandHeight = false;

            // 1. Editorial Navy Masthead
            RectTransform mast = MakePanel(page, "NewsMast", new Color(0.07f, 0.11f, 0.18f, 1f), false, false);
            LayoutElement mLe = mast.gameObject.AddComponent<LayoutElement>();
            mLe.preferredHeight = 62f; mLe.minHeight = 58f; mLe.flexibleHeight = 0f;
            HorizontalLayoutGroup mLay = mast.gameObject.AddComponent<HorizontalLayoutGroup>();
            mLay.padding = new RectOffset(44, 44, 8, 8); mLay.spacing = 16;
            mLay.childControlWidth = true; mLay.childForceExpandWidth = false;
            mLay.childControlHeight = true; mLay.childForceExpandHeight = true;

            Text brand = MakeText(mast, "Brand", "<b>HEALTHWIRE DAILY</b>   <color=#38BDF8><size=14>EUROPEAN DIGITAL HEALTH DESK</size></color>", 23, Color.white, TextAnchor.MiddleLeft, true);
            brand.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            Text navMenu = MakeText(mast, "NewsNav", "Top Stories   ·   Digital Health   ·   Privacy   ·   EU Policy", 13, new Color(0.76f, 0.83f, 0.92f, 1f), TextAnchor.MiddleRight, false);
            LayoutElement nmLe = navMenu.gameObject.AddComponent<LayoutElement>();
            nmLe.minWidth = 360f; nmLe.preferredWidth = 400f; nmLe.flexibleWidth = 0f;

            // 2. Full-Bleed Breaking News Ticker
            RectTransform tick = MakePanel(page, "Ticker", new Color(0.64f, 0.11f, 0.14f, 1f), false, false);
            LayoutElement tkLe = tick.gameObject.AddComponent<LayoutElement>();
            tkLe.preferredHeight = 36f; tkLe.minHeight = 34f; tkLe.flexibleHeight = 0f;
            newsTickerText = MakeText(tick, "TickTxt", "", 14, Color.white, TextAnchor.MiddleLeft, true);
            SetFill(newsTickerText.GetComponent<RectTransform>(), 44f, 4f);

            // 3. Scrollable 2-Column Editorial Newspaper Body
            RectTransform newsScroll = MakeScrollArea(page, "NewsScroll", new Color(0.94f, 0.96f, 0.98f, 1f), false, out _);
            VerticalLayoutGroup nsLay = newsScroll.gameObject.AddComponent<VerticalLayoutGroup>();
            nsLay.padding = new RectOffset(44, 44, 24, 28); nsLay.spacing = 18;
            nsLay.childControlWidth = true; nsLay.childForceExpandWidth = true;
            nsLay.childControlHeight = true; nsLay.childForceExpandHeight = false;

            GameObject cols = new GameObject("NewsCols");
            cols.transform.SetParent(newsScroll, false);
            cols.AddComponent<RectTransform>();
            HorizontalLayoutGroup cLay = cols.AddComponent<HorizontalLayoutGroup>();
            cLay.spacing = 24;
            cLay.childControlWidth = true; cLay.childForceExpandWidth = false;
            cLay.childControlHeight = true; cLay.childForceExpandHeight = false;

            // Left Column: Lead Feature Article Card
            RectTransform leadCard = MakePanel(cols.transform, "LeadStoryCard", Case01Palette.WebWhite, false, true);
            LayoutElement lcLe = leadCard.gameObject.AddComponent<LayoutElement>();
            lcLe.flexibleWidth = 1f; lcLe.minWidth = 480f;
            Outline lcOl = leadCard.gameObject.AddComponent<Outline>();
            lcOl.effectColor = new Color(0.83f, 0.87f, 0.92f, 1f); lcOl.effectDistance = new Vector2(1f, -1f);
            VerticalLayoutGroup lcLay = leadCard.gameObject.AddComponent<VerticalLayoutGroup>();
            lcLay.padding = new RectOffset(32, 32, 26, 26); lcLay.spacing = 14;
            lcLay.childControlWidth = true; lcLay.childForceExpandWidth = true;
            lcLay.childControlHeight = true; lcLay.childForceExpandHeight = false;

            Text catBadge = MakeText(leadCard, "CatBadge", "FEATURED INVESTIGATION   •   VITAPULSE REPORT", 12, Case01Palette.AlertCrimson, TextAnchor.MiddleLeft, true);
            LayoutElement cbLe = catBadge.gameObject.AddComponent<LayoutElement>();
            cbLe.preferredHeight = 20f; cbLe.minHeight = 18f; cbLe.flexibleHeight = 0f;

            newsHeadlineText = MakeText(leadCard, "LeadTitle", "", 29, new Color(0.06f, 0.09f, 0.15f, 1f), TextAnchor.UpperLeft, true);
            newsHeadlineText.lineSpacing = 1.14f;

            Text byline = MakeText(leadCard, "Byline", "By <b>Elena Conti</b> & Digital Health Desk   •   Milan / Brussels   •   Updated 09:00 CET   •   3 min read", 13, new Color(0.38f, 0.44f, 0.54f, 1f), TextAnchor.MiddleLeft, false);
            LayoutElement byLe = byline.gameObject.AddComponent<LayoutElement>();
            byLe.preferredHeight = 22f; byLe.minHeight = 20f; byLe.flexibleHeight = 0f;

            RectTransform leadDiv = MakePanel(leadCard, "LeadDiv", Case01Palette.WebBorder, false, false);
            LayoutElement ldLe = leadDiv.gameObject.AddComponent<LayoutElement>();
            ldLe.preferredHeight = 1f; ldLe.minHeight = 1f; ldLe.flexibleHeight = 0f;

            // Editorial Key-Briefing Box (soft cool card with left accent stripe + dark high-contrast body text!)
            RectTransform briefBox = MakePanel(leadCard, "BriefBox", new Color(0.95f, 0.97f, 0.99f, 1f), false, true);
            HorizontalLayoutGroup bbLay = briefBox.gameObject.AddComponent<HorizontalLayoutGroup>();
            bbLay.padding = new RectOffset(0, 20, 0, 0); bbLay.spacing = 18;
            bbLay.childControlWidth = true; bbLay.childForceExpandWidth = false;
            bbLay.childControlHeight = true; bbLay.childForceExpandHeight = true;

            RectTransform bStripe = MakePanel(briefBox, "BStripe", new Color(0.14f, 0.38f, 0.72f, 1f), false, false);
            LayoutElement bsLe = bStripe.gameObject.AddComponent<LayoutElement>();
            bsLe.minWidth = 5f; bsLe.preferredWidth = 5f; bsLe.flexibleWidth = 0f;

            GameObject bTextWrap = new GameObject("BTextWrap");
            bTextWrap.transform.SetParent(briefBox, false);
            bTextWrap.AddComponent<RectTransform>();
            bTextWrap.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup btwLay = bTextWrap.AddComponent<VerticalLayoutGroup>();
            btwLay.padding = new RectOffset(0, 0, 16, 16);
            btwLay.childControlWidth = true; btwLay.childForceExpandWidth = true;
            btwLay.childControlHeight = true; btwLay.childForceExpandHeight = false;

            newsBodyText = MakeText(bTextWrap.transform, "LeadBody", "", 17, new Color(0.12f, 0.16f, 0.24f, 1f), TextAnchor.UpperLeft, false);
            newsBodyText.lineSpacing = 1.38f;

            // Action Buttons Row
            GameObject actRow = new GameObject("NewsActions");
            actRow.transform.SetParent(leadCard, false);
            actRow.AddComponent<RectTransform>();
            LayoutElement arLe = actRow.AddComponent<LayoutElement>();
            arLe.preferredHeight = 48f; arLe.minHeight = 46f; arLe.flexibleHeight = 0f;
            HorizontalLayoutGroup arLay = actRow.AddComponent<HorizontalLayoutGroup>();
            arLay.spacing = 14; arLay.childControlWidth = false; arLay.childForceExpandWidth = false;
            arLay.childControlHeight = true; arLay.childForceExpandHeight = true;

            Button goSearch = MakeButton(actRow.transform, "GoSearchBtn", "🔍  Investigate on HealthFind  →", Case01Palette.WebBlue, Color.white, 15, () => RunSearch("vitapulse"));
            goSearch.GetComponent<RectTransform>().sizeDelta = new Vector2(290f, 46f);

            Button goPolicy = MakeButton(actRow.transform, "GoPolicyBtn", "📄  Read Privacy Policy v4.2", new Color(0.14f, 0.42f, 0.36f, 1f), Color.white, 15, () => Case01DesktopOS.Instance?.OpenApp("policy"));
            goPolicy.GetComponent<RectTransform>().sizeDelta = new Vector2(260f, 46f);

            // Right Column: Most Read + Fact-Check Sidebar
            GameObject sideCol = new GameObject("NewsSideCol");
            sideCol.transform.SetParent(cols.transform, false);
            sideCol.AddComponent<RectTransform>();
            LayoutElement scLe = sideCol.AddComponent<LayoutElement>();
            scLe.minWidth = 340f; scLe.preferredWidth = 360f; scLe.flexibleWidth = 0f;
            VerticalLayoutGroup scLay = sideCol.AddComponent<VerticalLayoutGroup>();
            scLay.spacing = 16;
            scLay.childControlWidth = true; scLay.childForceExpandWidth = true;
            scLay.childControlHeight = true; scLay.childForceExpandHeight = false;

            // Card 1: Most Read Today (interactive clickable headlines!)
            RectTransform mostCard = MakePanel(sideCol.transform, "MostReadCard", Case01Palette.WebWhite, false, true);
            Outline mrOl = mostCard.gameObject.AddComponent<Outline>();
            mrOl.effectColor = new Color(0.83f, 0.87f, 0.92f, 1f); mrOl.effectDistance = new Vector2(1f, -1f);
            VerticalLayoutGroup mrLay = mostCard.gameObject.AddComponent<VerticalLayoutGroup>();
            mrLay.padding = new RectOffset(20, 20, 18, 18); mrLay.spacing = 10;
            mrLay.childControlWidth = true; mrLay.childForceExpandWidth = true;
            mrLay.childControlHeight = true; mrLay.childForceExpandHeight = false;

            Text mrHdr = MakeText(mostCard, "MrHdr", "MOST READ TODAY", 12, Case01Palette.AlertCrimson, TextAnchor.MiddleLeft, true);
            LayoutElement mrhLe = mrHdr.gameObject.AddComponent<LayoutElement>();
            mrhLe.preferredHeight = 20f; mrhLe.minHeight = 18f; mrhLe.flexibleHeight = 0f;

            AddNewsSidebarLink(mostCard, "1.  VitaPulse hits 2.1M downloads — what Policy v4.2 actually says", () => RunSearch("vitapulse official faq"));
            AddNewsSidebarLink(mostCard, "2.  Viral influencer claims & hidden promo codes under review", () => RunSearch("drmarco leaks vitapulse"));
            AddNewsSidebarLink(mostCard, "3.  How to verify wellness apps in the EU Health Directory", () => RunSearch("health europa vitapulse directory"));

            // Card 2: DHIO Fact-Check Box
            RectTransform fcCard = MakePanel(sideCol.transform, "FactCheckCard", new Color(0.09f, 0.14f, 0.22f, 1f), false, true);
            VerticalLayoutGroup fcLay = fcCard.gameObject.AddComponent<VerticalLayoutGroup>();
            fcLay.padding = new RectOffset(20, 20, 18, 18); fcLay.spacing = 8;
            fcLay.childControlWidth = true; fcLay.childForceExpandWidth = true;
            fcLay.childControlHeight = true; fcLay.childForceExpandHeight = false;

            MakeText(fcCard, "FcHdr", "DHIO FACT-CHECK CHECKLIST", 12, Case01Palette.HighlightGold, TextAnchor.MiddleLeft, true);
            Text fcBody = MakeText(fcCard, "FcBody",
                "•  <b>Source:</b> Who owns the domain?\n" +
                "•  <b>Evidence:</b> Is there a traceable clinical study?\n" +
                "•  <b>Context:</b> Are dates & policy clauses current?",
                14, Case01Palette.TextLight, TextAnchor.UpperLeft, false);
            fcBody.lineSpacing = 1.32f;

            newsTabObj = page.gameObject;
        }

        private void AddNewsSidebarLink(Transform parent, string headline, UnityEngine.Events.UnityAction onClick)
        {
            Button btn = MakeButton(parent, "NewsLink", headline, new Color(0.96f, 0.97f, 0.99f, 1f), new Color(0.11f, 0.24f, 0.48f, 1f), 14, onClick);
            LayoutElement le = btn.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 52f; le.preferredHeight = 54f; le.flexibleHeight = 0f;
            Text t = btn.GetComponentInChildren<Text>();
            t.alignment = TextAnchor.MiddleLeft;
            t.fontStyle = FontStyle.Bold;
            t.lineSpacing = 1.15f;
        }

        private void BuildAuditTab(Transform parent)
        {
            GameObject tab = new GameObject("AuditTab");
            tab.transform.SetParent(parent, false);
            SetFill(tab.AddComponent<RectTransform>(), 0f, 0f);
            VerticalLayoutGroup tLay = tab.AddComponent<VerticalLayoutGroup>();
            tLay.padding = new RectOffset(10, 10, 8, 8); tLay.spacing = 8;
            tLay.childControlWidth = true; tLay.childForceExpandWidth = true;
            tLay.childControlHeight = true; tLay.childForceExpandHeight = false;

            RectTransform body = MakePanel(tab.transform, "AuditBody", new Color(0.08f, 0.11f, 0.16f, 0.96f), false, true);
            LayoutElement bodyLe = body.gameObject.AddComponent<LayoutElement>();
            bodyLe.flexibleHeight = 1f; bodyLe.minHeight = 260f; bodyLe.preferredHeight = 0f;
            workspaceBodyRect = body;

            BuildAuditDesk(body);

            BuildBottomControlDock(tab.transform);
            BuildCitationSlip(tab.transform);

            auditTabObj = tab;
        }

        private void BuildPreShiftView(Transform parent)
        {
            RectTransform pre = MakePanel(parent, "PreShiftView", new Color(0.08f, 0.11f, 0.16f, 1f), true, true);
            SetFill(pre, 80f, 50f);
            Outline preOl = pre.gameObject.AddComponent<Outline>();
            preOl.effectColor = Case01Palette.GlassBorder; preOl.effectDistance = new Vector2(1.5f, -1.5f);
            VerticalLayoutGroup vLay = pre.gameObject.AddComponent<VerticalLayoutGroup>();
            vLay.padding = new RectOffset(44, 44, 36, 36); vLay.spacing = 18;
            vLay.childControlWidth = true; vLay.childForceExpandWidth = false;
            vLay.childControlHeight = false; vLay.childForceExpandHeight = false;

            Text title = MakeText(pre, "Title", "AUDIT DESK STANDBY — COLLECT ALEX'S ENVELOPE", Case01Palette.FontHeading, Color.white, TextAnchor.MiddleLeft, true);
            title.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 44f);
            title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            Text body = MakeText(pre, "Body",
                "•  Answer the ringing <b>Desk Phone</b> (Director Ferretti → Manual → Alex Moretti).\n" +
                "•  Check the <b>Mail Delivery Log</b> on your desk.\n" +
                "•  Open <b>Archive Drawer B-02</b> and collect Alex's Yellow Envelope to begin your audit shift!\n\n" +
                "<color=#94A3B8><i>Tip: You can already browse HealthFind Search and HealthWire Daily right now.</i></color>",
                Case01Palette.FontField, Case01Palette.TextLight, TextAnchor.UpperLeft, false);
            body.lineSpacing = 1.28f;
            body.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 220f);
            body.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            GameObject btnRow = new GameObject("PreBtns");
            btnRow.transform.SetParent(pre, false);
            btnRow.AddComponent<RectTransform>().sizeDelta = new Vector2(660f, 52f);
            HorizontalLayoutGroup hLay = btnRow.AddComponent<HorizontalLayoutGroup>();
            hLay.spacing = 14; hLay.childControlWidth = false; hLay.childForceExpandWidth = false;
            hLay.childControlHeight = true; hLay.childForceExpandHeight = true;

            Button browseBtn = MakeButton(btnRow.transform, "PreBrowse", "🔍  Open HealthFind Search", Case01Palette.WebBlue, Color.white, 15, () => NavigateTo(BrowserViewMode.SearchHome));
            browseBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(280f, 50f);

            Button backBtn = MakeButton(btnRow.transform, "PreBack", "Step Back to Office Desk", Case01Palette.VerifiedPine, Color.white, 15, () => CloseToOffice(true));
            backBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(260f, 50f);
            preShiftView = pre.gameObject;
        }

        private void BuildAuditDesk(Transform parent)
        {
            GameObject view = new GameObject("AuditView");
            view.transform.SetParent(parent, false);
            SetFill(view.AddComponent<RectTransform>(), 8f, 8f);

            GameObject cols = new GameObject("SplitCols");
            cols.transform.SetParent(view.transform, false);
            SetFill(cols.AddComponent<RectTransform>(), 0f, 0f);
            HorizontalLayoutGroup hLay = cols.AddComponent<HorizontalLayoutGroup>();
            hLay.spacing = 14;
            hLay.childControlWidth = true; hLay.childForceExpandWidth = false;
            hLay.childControlHeight = true; hLay.childForceExpandHeight = true;

            // LEFT (~61%): Styled Live Webpage Viewport
            RectTransform leftSite = MakePanel(cols.transform, "LeftWebpage", Case01Palette.WebWhite, true, true);
            LayoutElement lsLe = leftSite.gameObject.AddComponent<LayoutElement>();
            lsLe.minWidth = 0f; lsLe.preferredWidth = 0f; lsLe.flexibleWidth = 0.61f;
            Outline lOut = leftSite.gameObject.AddComponent<Outline>();
            lOut.effectColor = Case01Palette.WebBorder; lOut.effectDistance = new Vector2(2f, -2f);
            VerticalLayoutGroup lLay = leftSite.gameObject.AddComponent<VerticalLayoutGroup>();
            lLay.padding = new RectOffset(0, 0, 0, 4); lLay.spacing = 6;
            lLay.childControlWidth = true; lLay.childForceExpandWidth = true;
            lLay.childControlHeight = true; lLay.childForceExpandHeight = false;

            // Site Masthead Banner
            webMastheadBg = MakePanel(leftSite, "SiteMasthead", new Color(0.08f, 0.32f, 0.48f, 1f), false, false);
            LayoutElement mhLe = webMastheadBg.gameObject.AddComponent<LayoutElement>();
            mhLe.preferredHeight = 44f; mhLe.minHeight = 40f; mhLe.flexibleHeight = 0f;
            HorizontalLayoutGroup mhLay = webMastheadBg.gameObject.AddComponent<HorizontalLayoutGroup>();
            mhLay.padding = new RectOffset(18, 18, 4, 4); mhLay.spacing = 10;
            mhLay.childControlWidth = true; mhLay.childForceExpandWidth = false; mhLay.childControlHeight = true; mhLay.childForceExpandHeight = true;
            webMastheadBrandText = MakeText(webMastheadBg, "Brand", "Site", 17, Color.white, TextAnchor.MiddleLeft, true);
            LayoutElement mbLe = webMastheadBrandText.gameObject.AddComponent<LayoutElement>();
            mbLe.minWidth = 0f; mbLe.preferredWidth = 0f; mbLe.flexibleWidth = 1f;
            webCategoryBadgeText = MakeText(webMastheadBg, "Cat", "PORTAL", 13, new Color(0.95f, 0.88f, 0.55f), TextAnchor.MiddleRight, true);
            LayoutElement mcLe = webCategoryBadgeText.gameObject.AddComponent<LayoutElement>();
            mcLe.minWidth = 220f; mcLe.preferredWidth = 220f; mcLe.flexibleWidth = 0f;

            // Hero + Author Block
            RectTransform heroBox = MakePanel(leftSite, "HeroBox", Case01Palette.WebSurface, false, false);
            LayoutElement hbLe = heroBox.gameObject.AddComponent<LayoutElement>();
            hbLe.preferredHeight = 114f; hbLe.minHeight = 104f; hbLe.flexibleHeight = 0f;
            VerticalLayoutGroup hbLay = heroBox.gameObject.AddComponent<VerticalLayoutGroup>();
            hbLay.padding = new RectOffset(20, 20, 8, 8); hbLay.spacing = 3;
            hbLay.childControlWidth = true; hbLay.childForceExpandWidth = true;
            hbLay.childControlHeight = false; hbLay.childForceExpandHeight = false;
            webHeroHeadlineText = MakeText(heroBox, "HH", "", 20, Case01Palette.WebInk, TextAnchor.MiddleLeft, true);
            webHeroHeadlineText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 30f);
            webHeroSublineText = MakeText(heroBox, "HS", "", 15, Case01Palette.WebMuted, TextAnchor.MiddleLeft, false);
            webHeroSublineText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 22f);
            webAuthorText = MakeText(heroBox, "HA", "", 14, Case01Palette.WebInk, TextAnchor.MiddleLeft, false);
            webAuthorText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 20f);
            webDisclosureText = MakeText(heroBox, "HD", "", 13, Case01Palette.WebBlue, TextAnchor.MiddleLeft, false);
            webDisclosureText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 18f);

            // 4 Inspectable Webpage Content Cards inside responsive ScrollRect
            RectTransform fieldsWrap = MakeScrollArea(leftSite, "FieldsScroll", new Color(0f, 0f, 0f, 0f), false, out _);
            VerticalLayoutGroup fwLay = fieldsWrap.gameObject.AddComponent<VerticalLayoutGroup>();
            fwLay.padding = new RectOffset(18, 18, 4, 8); fwLay.spacing = 8;
            fwLay.childControlWidth = true; fwLay.childForceExpandWidth = true;
            fwLay.childControlHeight = true; fwLay.childForceExpandHeight = false;

            for (int i = 0; i < leftFieldBtns.Length; i++)
            {
                int idx = i;
                GameObject row = new GameObject($"FieldRow_{i}");
                row.transform.SetParent(fieldsWrap, false);
                row.AddComponent<RectTransform>();
                LayoutElement rowLe = row.AddComponent<LayoutElement>();
                rowLe.minHeight = 82f; rowLe.preferredHeight = 86f; rowLe.flexibleHeight = 0f;

                Image rowBg = row.AddComponent<Image>();
                rowBg.sprite = roundedSprite; rowBg.type = Image.Type.Sliced; rowBg.color = Case01Palette.WebSurface;
                Outline rowOl = row.AddComponent<Outline>();
                rowOl.effectColor = Case01Palette.WebBorder; rowOl.effectDistance = new Vector2(1.5f, -1.5f);

                Button btn = row.AddComponent<Button>();
                btn.targetGraphic = rowBg;
                btn.onClick.AddListener(() => OnLeftFieldClicked(idx));
                row.AddComponent<UIHoverFX>().Configure(1.01f);

                HorizontalLayoutGroup rLay = row.AddComponent<HorizontalLayoutGroup>();
                rLay.padding = new RectOffset(12, 14, 8, 8); rLay.spacing = 14;
                rLay.childAlignment = TextAnchor.MiddleLeft;
                rLay.childControlWidth = true; rLay.childForceExpandWidth = false;
                rLay.childControlHeight = true; rLay.childForceExpandHeight = false;

                RectTransform badgeRt = MakePanel(row.transform, "Badge", new Color(0.16f, 0.22f, 0.30f, 1f), false, true);
                LayoutElement bLe = badgeRt.gameObject.AddComponent<LayoutElement>();
                bLe.minWidth = 118f; bLe.preferredWidth = 118f; bLe.flexibleWidth = 0f;
                bLe.minHeight = 36f; bLe.preferredHeight = 36f; bLe.flexibleHeight = 0f;
                Text badgeTxt = MakeText(badgeRt, "Lbl", "URL", 13, Color.white, TextAnchor.MiddleCenter, true);
                SetFill(badgeTxt.GetComponent<RectTransform>(), 4f, 2f);

                Text valTxt = MakeText(row.transform, "Val", "", 17, Case01Palette.WebInk, TextAnchor.MiddleLeft, false);
                LayoutElement vLe = valTxt.gameObject.AddComponent<LayoutElement>();
                vLe.minWidth = 0f; vLe.preferredWidth = 0f; vLe.flexibleWidth = 1f;
                vLe.minHeight = 64f; vLe.preferredHeight = 68f; vLe.flexibleHeight = 0f;

                leftFieldBtns[i] = btn;
                leftFieldBgs[i] = rowBg;
                leftFieldBadges[i] = badgeTxt;
                leftFieldBadgeBgs[i] = badgeRt.GetComponent<Image>();
                leftFieldValues[i] = valTxt;
            }

            RectTransform footPanel = MakePanel(leftSite, "Footer", new Color(0.93f, 0.95f, 0.97f, 1f), false, false);
            LayoutElement fpLe = footPanel.gameObject.AddComponent<LayoutElement>();
            fpLe.preferredHeight = 32f; fpLe.minHeight = 28f; fpLe.flexibleHeight = 0f;
            webFooterText = MakeText(footPanel, "FootTxt", "", 14, Case01Palette.WebMuted, TextAnchor.MiddleLeft, false);
            SetFill(webFooterText.GetComponent<RectTransform>(), 18f, 2f);

            // Big Rotated Rubber Stamp Overlay
            RectTransform stOv = MakePanel(leftSite, "StampOverlay", Case01Palette.AlertCrimson, false, true);
            stOv.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            stOv.anchorMin = new Vector2(0.5f, 0.5f); stOv.anchorMax = new Vector2(0.5f, 0.5f); stOv.pivot = new Vector2(0.5f, 0.5f);
            stOv.sizeDelta = new Vector2(390f, 102f); stOv.anchoredPosition = Vector2.zero;
            stOv.localRotation = Quaternion.Euler(0f, 0f, -11f);
            Outline stOl = stOv.gameObject.AddComponent<Outline>();
            stOl.effectColor = Case01Palette.WebWhite; stOl.effectDistance = new Vector2(4f, -4f);
            stampOverlayText = MakeText(stOv, "StampTxt", "VERIFIED", 34, Color.white, TextAnchor.MiddleCenter, true);
            SetFill(stampOverlayText.GetComponent<RectTransform>(), 10f, 6f);
            stampOverlayObj = stOv.gameObject; stampOverlayRect = stOv; stampOverlayBg = stOv.GetComponent<Image>();
            stampOverlayObj.SetActive(false);

            // RIGHT (~39%): Archival Manila Reference Binder
            RectTransform rightBinder = MakePanel(cols.transform, "RightBinder", Case01Palette.ManilaBinder, true, true);
            LayoutElement rbLe = rightBinder.gameObject.AddComponent<LayoutElement>();
            rbLe.minWidth = 0f; rbLe.preferredWidth = 0f; rbLe.flexibleWidth = 0.39f;
            Outline rOut = rightBinder.gameObject.AddComponent<Outline>();
            rOut.effectColor = new Color(0.65f, 0.57f, 0.45f, 1f); rOut.effectDistance = new Vector2(2f, -2f);
            VerticalLayoutGroup rLayRoot = rightBinder.gameObject.AddComponent<VerticalLayoutGroup>();
            rLayRoot.padding = new RectOffset(14, 14, 12, 10); rLayRoot.spacing = 8;
            rLayRoot.childControlWidth = true; rLayRoot.childForceExpandWidth = true;
            rLayRoot.childControlHeight = true; rLayRoot.childForceExpandHeight = false;

            Text binderHdr = MakeText(rightBinder, "BinderHdr", "DHIO VERIFICATION BINDER  (KEYS 1 · 2 · 3  •  SCROLL)", 13, Case01Palette.InkSecondary, TextAnchor.MiddleLeft, true);
            LayoutElement bhLe = binderHdr.gameObject.AddComponent<LayoutElement>();
            bhLe.preferredHeight = 20f; bhLe.minHeight = 18f; bhLe.flexibleHeight = 0f;

            GameObject tabRow = new GameObject("BinderTabs");
            tabRow.transform.SetParent(rightBinder, false);
            tabRow.AddComponent<RectTransform>();
            LayoutElement trLe = tabRow.AddComponent<LayoutElement>();
            trLe.preferredHeight = 40f; trLe.minHeight = 36f; trLe.flexibleHeight = 0f;
            HorizontalLayoutGroup tLay = tabRow.AddComponent<HorizontalLayoutGroup>();
            tLay.spacing = 8; tLay.childControlWidth = true; tLay.childForceExpandWidth = true; tLay.childControlHeight = true; tLay.childForceExpandHeight = true;

            for (int t = 0; t < 3; t++)
            {
                RefTab captured = (RefTab)t;
                Button tb = MakeButton(tabRow.transform, $"Tab_{t}", "TAB", new Color(0.24f, 0.22f, 0.20f, 1f), Case01Palette.TextLight, 14, () => SelectRefTab(captured));
                LayoutElement tbTabLe = tb.gameObject.AddComponent<LayoutElement>();
                tbTabLe.minWidth = 0f; tbTabLe.preferredWidth = 0f; tbTabLe.flexibleWidth = 1f;
                refTabBtns[t] = tb;
                refTabBgs[t] = tb.GetComponent<Image>();
                refTabTexts[t] = tb.GetComponentInChildren<Text>();
            }

            // Scrollable Reference Cards (handles all 6 Wave-3 rules cleanly with zero overflow!)
            RectTransform cardsContent = MakeScrollArea(rightBinder, "RefCardsScroll", new Color(0f, 0f, 0f, 0f), false, out refCardsScrollRect);
            VerticalLayoutGroup cLay = cardsContent.gameObject.AddComponent<VerticalLayoutGroup>();
            cLay.spacing = 8; cLay.padding = new RectOffset(2, 6, 2, 10);
            cLay.childControlWidth = true; cLay.childForceExpandWidth = true;
            cLay.childControlHeight = true; cLay.childForceExpandHeight = false;
            refCardsParent = cardsContent;

            // Red Detective Thread
            RectTransform threadRt = MakePanel(parent, "RedDetectiveThread", Case01Palette.MalwareRed, false, false);
            threadRt.anchorMin = new Vector2(0.5f, 0.5f); threadRt.anchorMax = new Vector2(0.5f, 0.5f); threadRt.pivot = new Vector2(0.5f, 0.5f);
            threadRt.sizeDelta = new Vector2(120f, 5f);
            redThreadRect = threadRt;
            redThreadRect.gameObject.SetActive(false);

            auditView = view;
        }

        private void BuildPostAuditBanner(Transform parent)
        {
            RectTransform postBan = MakePanel(parent, "PostAuditBanner", new Color(0.11f, 0.36f, 0.26f, 0.97f), true, true);
            postBan.anchorMin = new Vector2(0.06f, 0.04f); postBan.anchorMax = new Vector2(0.94f, 0.17f);
            postBan.offsetMin = Vector2.zero; postBan.offsetMax = Vector2.zero;
            Outline ol = postBan.gameObject.AddComponent<Outline>();
            ol.effectColor = Case01Palette.HighlightGold; ol.effectDistance = new Vector2(2f, -2f);
            Text postTxt = MakeText(postBan, "Txt", "ALL 9 FILES AUDITED! Step back and confront Alex on the Desk Phone!", 19, Color.white, TextAnchor.MiddleLeft, true);
            RectTransform ptRt = postTxt.GetComponent<RectTransform>();
            ptRt.anchorMin = Vector2.zero; ptRt.anchorMax = Vector2.one;
            ptRt.offsetMin = new Vector2(22f, 6f); ptRt.offsetMax = new Vector2(-240f, -6f);
            Button postExit = MakeButton(postBan, "GoCallAlex", "CALL ALEX →", Case01Palette.HighlightGold, Case01Palette.InkPrimary, 17, () => CloseToOffice(true, true));
            RectTransform peRt = postExit.GetComponent<RectTransform>();
            peRt.anchorMin = new Vector2(1f, 0.5f); peRt.anchorMax = new Vector2(1f, 0.5f); peRt.pivot = new Vector2(1f, 0.5f);
            peRt.sizeDelta = new Vector2(210f, 50f); peRt.anchoredPosition = new Vector2(-16f, 0f);
            postAuditBanner = postBan.gameObject;
            postAuditBanner.SetActive(false);
        }

        private void BuildBottomControlDock(Transform parent)
        {
            RectTransform dock = MakePanel(parent, "BottomDock", Case01Palette.GlassElevated, false, true);
            LayoutElement dockLe = dock.gameObject.AddComponent<LayoutElement>();
            dockLe.preferredHeight = 64f; dockLe.minHeight = 58f; dockLe.flexibleHeight = 0f;
            Outline ol = dock.gameObject.AddComponent<Outline>();
            ol.effectColor = Case01Palette.GlassBorder; ol.effectDistance = new Vector2(1.5f, -1.5f);

            HorizontalLayoutGroup hLay = dock.gameObject.AddComponent<HorizontalLayoutGroup>();
            hLay.padding = new RectOffset(14, 14, 10, 10); hLay.spacing = 12;
            hLay.childControlWidth = true; hLay.childForceExpandWidth = false; hLay.childControlHeight = true; hLay.childForceExpandHeight = true;

            inspectToggleBtn = MakeButton(dock, "InspectBtn", "INSPECT [Space]", new Color(0.18f, 0.23f, 0.31f, 1f), Case01Palette.TextLight, 16, ToggleInspectMode);
            LayoutElement itLe = inspectToggleBtn.gameObject.AddComponent<LayoutElement>();
            itLe.minWidth = 200f; itLe.preferredWidth = 200f; itLe.flexibleWidth = 0f;
            inspectToggleBg = inspectToggleBtn.GetComponent<Image>();
            inspectToggleText = inspectToggleBtn.GetComponentInChildren<Text>();

            statusLineText = MakeText(dock, "StatusLine", "Compare the site against the Binder, then stamp a verdict!", 16, Case01Palette.TextLight, TextAnchor.MiddleLeft, false);
            LayoutElement slLe = statusLineText.gameObject.AddComponent<LayoutElement>();
            slLe.minWidth = 0f; slLe.preferredWidth = 0f; slLe.flexibleWidth = 1f;

            Button sv = MakeButton(dock, "StampVerified", "VERIFIED", Case01Palette.VerifiedPine, Color.white, 16, () => OnStampClicked(AuditVerdict.Verified));
            LayoutElement svLe = sv.gameObject.AddComponent<LayoutElement>();
            svLe.minWidth = 170f; svLe.preferredWidth = 170f; svLe.flexibleWidth = 0f;
            Button sm = MakeButton(dock, "StampMisleading", "MISLEADING AD", Case01Palette.WarningOchre, Color.white, 16, () => OnStampClicked(AuditVerdict.MisleadingAd));
            LayoutElement smLe = sm.gameObject.AddComponent<LayoutElement>();
            smLe.minWidth = 205f; smLe.preferredWidth = 205f; smLe.flexibleWidth = 0f;
            Button su = MakeButton(dock, "StampUnverified", "UNVERIFIED", Case01Palette.AlertCrimson, Color.white, 16, () => OnStampClicked(AuditVerdict.Unverified));
            LayoutElement suLe = su.gameObject.AddComponent<LayoutElement>();
            suLe.minWidth = 180f; suLe.preferredWidth = 180f; suLe.flexibleWidth = 0f;
        }

        private void BuildCitationSlip(Transform parent)
        {
            RectTransform slip = MakePanel(parent, "DotMatrixCitationSlip", new Color(0.97f, 0.94f, 0.88f, 0.99f), true, true);
            slip.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            slip.anchorMin = new Vector2(0f, 0f); slip.anchorMax = new Vector2(0f, 0f); slip.pivot = new Vector2(0f, 0f);
            slip.sizeDelta = new Vector2(540f, 164f); slip.anchoredPosition = new Vector2(24f, -220f);
            Outline ol = slip.gameObject.AddComponent<Outline>();
            ol.effectColor = Case01Palette.AlertCrimson; ol.effectDistance = new Vector2(3f, -3f);

            VerticalLayoutGroup vLay = slip.gameObject.AddComponent<VerticalLayoutGroup>();
            vLay.padding = new RectOffset(18, 18, 12, 12); vLay.spacing = 8;
            vLay.childControlWidth = true; vLay.childForceExpandWidth = true;
            vLay.childControlHeight = false; vLay.childForceExpandHeight = false;

            RectTransform hdr = MakePanel(slip, "CitHdr", Case01Palette.AlertCrimson, false, false);
            hdr.sizeDelta = new Vector2(0f, 34f);
            citationHeaderText = MakeText(hdr, "Txt", "DHIO CITATION", 16, Color.white, TextAnchor.MiddleLeft, true);
            if (monoFont != null) citationHeaderText.font = monoFont;
            SetFill(citationHeaderText.GetComponent<RectTransform>(), 10f, 2f);

            citationBodyText = MakeText(slip, "Body", "", 16, Case01Palette.InkPrimary, TextAnchor.UpperLeft, false);
            if (monoFont != null) citationBodyText.font = monoFont;
            citationBodyText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 96f);

            citationSlipRect = slip;
            slip.gameObject.SetActive(false);
        }

        private void BuildSupervisorWaitOverlay(Transform parent)
        {
            RectTransform scrim = MakePanel(parent, "SupervisorWaitOverlay", new Color(0.03f, 0.05f, 0.08f, 0.78f), true, false);
            SetFill(scrim, 0f, 0f);

            RectTransform ov = MakePanel(scrim, "SupervisorCard", Case01Palette.GlassDark, true, true);
            SetFill(ov, 180f, 110f);
            Outline ol = ov.gameObject.AddComponent<Outline>();
            ol.effectColor = Case01Palette.WarningOchre; ol.effectDistance = new Vector2(3f, -3f);

            VerticalLayoutGroup vLay = ov.gameObject.AddComponent<VerticalLayoutGroup>();
            vLay.padding = new RectOffset(40, 40, 38, 38); vLay.spacing = 20;
            vLay.childAlignment = TextAnchor.MiddleCenter;
            vLay.childControlWidth = true; vLay.childForceExpandWidth = true;
            vLay.childControlHeight = false; vLay.childForceExpandHeight = false;

            Text hdr = MakeText(ov, "Hdr", "DIRECTOR FERRETTI CALLING ON DESK PHONE", Case01Palette.FontHeading, Case01Palette.HighlightGold, TextAnchor.MiddleCenter, true);
            hdr.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 40f);

            supervisorWaitText = MakeText(ov, "Body", "", Case01Palette.FontField, Case01Palette.TextLight, TextAnchor.MiddleCenter, false);
            supervisorWaitText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 120f);

            Button ansBtn = MakeButton(ov, "AnswerDeskPhoneBtn", "Answer Desk Telephone Now →", Case01Palette.WarningOchre, Color.white, Case01Palette.FontField, () =>
            {
                CloseToOffice(true, true);
            });
            ansBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(420f, 58f);

            supervisorWaitOverlay = scrim.gameObject;
            supervisorWaitOverlay.SetActive(false);
        }

        private void BuildShiftFailedOverlay(Transform parent)
        {
            RectTransform scrim = MakePanel(parent, "ShiftFailedOverlay", new Color(0.05f, 0.02f, 0.03f, 0.84f), true, false);
            SetFill(scrim, 0f, 0f);

            RectTransform ov = MakePanel(scrim, "ShiftFailedCard", new Color(0.10f, 0.06f, 0.07f, 0.98f), true, true);
            SetFill(ov, 180f, 80f);
            Outline ol = ov.gameObject.AddComponent<Outline>();
            ol.effectColor = Case01Palette.MalwareRed; ol.effectDistance = new Vector2(3f, -3f);

            VerticalLayoutGroup vLay = ov.gameObject.AddComponent<VerticalLayoutGroup>();
            vLay.padding = new RectOffset(44, 44, 34, 34); vLay.spacing = 18;
            vLay.childAlignment = TextAnchor.MiddleCenter;
            vLay.childControlWidth = true; vLay.childForceExpandWidth = true;
            vLay.childControlHeight = false; vLay.childForceExpandHeight = false;

            Text hdr = MakeText(ov, "Hdr", "SHIFT SUSPENDED — AUDIT FAILED", Case01Palette.FontDisplay, new Color(1f, 0.45f, 0.45f), TextAnchor.MiddleCenter, true);
            hdr.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 48f);

            shiftFailedReasonText = MakeText(ov, "Reason", "", Case01Palette.FontField, Case01Palette.TextLight, TextAnchor.MiddleCenter, false);
            shiftFailedReasonText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 90f);

            shiftFailedStatsText = MakeText(ov, "Stats", "", Case01Palette.FontBody, Case01Palette.TextMuted, TextAnchor.MiddleCenter, false);
            shiftFailedStatsText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 40f);

            GameObject btnRow = new GameObject("RetryRow");
            btnRow.transform.SetParent(ov, false);
            btnRow.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 62f);
            HorizontalLayoutGroup bLay = btnRow.AddComponent<HorizontalLayoutGroup>();
            bLay.spacing = 18; bLay.childControlWidth = true; bLay.childForceExpandWidth = true; bLay.childControlHeight = true;

            Button retryWave = MakeButton(btnRow.transform, "RetryWaveBtn", "Retry Wave Checkpoint", Case01Palette.VerifiedPine, Color.white, Case01Palette.FontBody, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.6f);
                Case01ShiftManager.Instance?.RetryCurrentWave();
            });
            retryWaveBtnText = retryWave.GetComponentInChildren<Text>();

            MakeButton(btnRow.transform, "RestartShiftBtn", "Restart Full Shift (09:00)", Case01Palette.BezelCharcoal, Case01Palette.TextLight, Case01Palette.FontBody, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.6f);
                Case01ShiftManager.Instance?.RestartFullShift();
            });

            shiftFailedOverlay = scrim.gameObject;
            shiftFailedOverlay.SetActive(false);
        }

        private Button MakeNavIconButton(Transform parent, string name, string iconId, UnityEngine.Events.UnityAction onClick)
        {
            RectTransform rt = MakePanel(parent, "Nav_" + name, new Color(0.14f, 0.18f, 0.25f, 1f), true, true);
            LayoutElement le = rt.gameObject.AddComponent<LayoutElement>();
            le.minWidth = 38f; le.preferredWidth = 38f; le.flexibleWidth = 0f;
            Button btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = rt.GetComponent<Image>();
            btn.onClick.AddListener(onClick);
            rt.gameObject.AddComponent<UIHoverFX>().Configure(1.04f);
            Case01IconLibrary.AttachIcon(rt, iconId, 18f, Case01Palette.TextLight);
            return btn;
        }

        private RectTransform MakeScrollArea(Transform parent, string name, Color bgCol, bool rounded, out ScrollRect scrollRect)
        {
            RectTransform scrollRt = MakePanel(parent, name, bgCol, true, rounded);
            LayoutElement sLe = scrollRt.gameObject.AddComponent<LayoutElement>();
            sLe.flexibleHeight = 1f; sLe.minHeight = 120f; sLe.preferredHeight = 0f;
            scrollRt.gameObject.AddComponent<RectMask2D>();

            scrollRect = scrollRt.gameObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 36f;

            GameObject contentGo = new GameObject("Content");
            contentGo.transform.SetParent(scrollRt, false);
            RectTransform contentRt = contentGo.AddComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.offsetMin = Vector2.zero;
            contentRt.offsetMax = Vector2.zero;
            ContentSizeFitter fitter = contentGo.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.viewport = scrollRt;
            scrollRect.content = contentRt;
            return contentRt;
        }

        private RectTransform MakePanel(Transform parent, string name, Color color, bool raycast, bool rounded)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            Image img = go.AddComponent<Image>();
            img.color = color; img.raycastTarget = raycast;
            if (rounded && roundedSprite != null) { img.sprite = roundedSprite; img.type = Image.Type.Sliced; }
            return rt;
        }

        private Text MakeText(Transform parent, string name, string content, int size, Color col, TextAnchor align, bool bold)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            Text t = go.AddComponent<Text>();
            t.font = uiFont != null ? uiFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = size; t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.color = col; t.alignment = align; t.supportRichText = true; t.raycastTarget = false; t.text = content;
            return t;
        }

        private Button MakeButton(Transform parent, string name, string label, Color bgCol, Color txtCol, int size, UnityEngine.Events.UnityAction onClick)
        {
            RectTransform rt = MakePanel(parent, name, bgCol, true, true);
            Button btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = rt.GetComponent<Image>();
            btn.onClick.AddListener(onClick);
            rt.gameObject.AddComponent<UIHoverFX>().Configure(1.02f);
            Text t = MakeText(rt, "Lbl", label, size, txtCol, TextAnchor.MiddleCenter, true);
            SetFill(t.GetComponent<RectTransform>(), 8f, 4f);
            return btn;
        }

        private static void SetFill(RectTransform rt, float padX, float padY)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY); rt.offsetMax = new Vector2(-padX, -padY);
        }
    }
}
