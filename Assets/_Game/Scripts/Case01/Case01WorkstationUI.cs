using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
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
    public partial class Case01WorkstationUI : MonoBehaviour
    {
        public static Case01WorkstationUI Instance { get; private set; }

        public bool IsOpen => Case01DesktopOS.Instance != null && Case01DesktopOS.Instance.IsOpen;

        private enum BrowserViewMode { SearchHome, ActiveAuditSite, TyposquatDecoy, NewsFeed, HostedPage }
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

        // Top Shift Dossier Progress Strip
        private readonly Image[] dossierWavePills = new Image[9];
        private readonly Text[] dossierWavePillTexts = new Text[9];
        private readonly Image[] checkSlotBgs = new Image[4];
        private readonly Text[] checkSlotTexts = new Text[4];
        private Text checkProgressLabel;
        private GameObject streakPillObj;
        private Text streakPillText;
        private readonly Image[] strikeDots = new Image[3];

        // Left Styled Webpage Elements
        private RectTransform leftWebpageRect;
        private RectTransform webMastheadBg;
        private Text webMastheadIconText;
        private Text webMastheadBrandText;
        private Text webCategoryBadgeText;
        private Image webHeroBg;
        private GameObject webRibbonObj;
        private Image webRibbonBg;
        private Text webRibbonText;
        private GameObject webTemplateAsideObj;
        private Image webTemplateAsideBg;
        private Text webTemplateAsideTitle;
        private Text webTemplateAsideSub;
        private GameObject novaSleepBannerObj;
        private Image novaSleepBannerBg;
        private Text novaSleepBannerTitle;
        private Text novaSleepBannerBtnText;
        private Button novaSleepBannerBtn;
        private Text webHeroHeadlineText;
        private Text webHeroSublineText;
        private Text webAuthorText;
        private Button webSslChipBtn;
        private Image webSslChipBg;
        private Text webSslChipText;
        private Text webDisclosureText;
        private Text webSidebarTitleText;
        private Text webSidebarNavText;
        private Text webFooterText;
        private readonly Button[] leftFieldBtns = new Button[4];
        private readonly Image[] leftFieldBgs = new Image[4];
        private readonly Outline[] leftFieldOutlines = new Outline[4];
        private readonly Image[] leftFieldAccentBars = new Image[4];
        private readonly Text[] leftFieldBadges = new Text[4];
        private readonly Image[] leftFieldBadgeBgs = new Image[4];
        private readonly Text[] leftFieldValues = new Text[4];
        private readonly Text[] leftFieldProofSublines = new Text[4];
        private readonly Text[] leftFieldStatusGlyphs = new Text[4];

        // Stamp Overlay + Reward Banner
        private GameObject stampOverlayObj;
        private RectTransform stampOverlayRect;
        private Image stampOverlayBg;
        private Text stampOverlayText;
        private Text stampSubText;
        private GameObject stampRewardObj;
        private RectTransform stampRewardRect;
        private Text stampRewardText;

        // Right Reference Binder
        private RefTab activeRefTab = RefTab.Rulebook;
        private Image binderLinkBannerBg;
        private Text binderLinkBannerText;
        private readonly Button[] refTabBtns = new Button[3];
        private readonly Image[] refTabBgs = new Image[3];
        private readonly Text[] refTabTexts = new Text[3];
        private Transform refCardsParent;
        private ScrollRect refCardsScrollRect;
        private readonly List<Button> refCardBtns = new List<Button>();
        private readonly List<RefEntryDef> visibleRefEntries = new List<RefEntryDef>();

        // Dual-Color Connector Thread & Cross-Check Diff Spotlight
        private RectTransform redThreadRect;
        private Image redThreadImg;
        private RectTransform threadPinA;
        private RectTransform threadPinB;
        private Image threadPinAImg;
        private Image threadPinBImg;
        private float redThreadTimer;

        private RectTransform diffSpotlightRect;
        private Image diffSpotlightBg;
        private Outline diffSpotlightOutline;
        private Text diffSpotlightTitle;
        private Text diffSpotlightBody;
        private Coroutine diffSpotlightRoutine;

        // Bottom Dock
        private Text findingsSummaryText;
        private Text verdictHintText;
        private string hoveredVerdictHint = "";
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
        private RefEntryDef selectedRefEntry;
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

        /// <summary>Days 2-4: only the padlock popover and a hosted page's own card use Esc.</summary>
        public bool TryConsumeEscapeLight()
        {
            if (sslPopoverObj != null && sslPopoverObj.activeInHierarchy)
            {
                sslPopoverObj.SetActive(false);
                return true;
            }
            return TryConsumeHostedEscape();
        }

        public bool TryConsumeEscape()
        {
            if (sslPopoverObj != null && sslPopoverObj.activeSelf)
            {
                sslPopoverObj.SetActive(false);
                return true;
            }
            if (TryConsumeHostedEscape()) return true;
            if (searchInputField != null && searchInputField.isFocused)
            {
                searchInputField.DeactivateInputField();
                return true;
            }
            if (selectedLeftFieldIdx >= 0 || selectedRefEntry != null)
            {
                selectedLeftFieldIdx = -1;
                selectedRefEntry = null;
                RefreshAuditWorkspace();
                return true;
            }
            return false;
        }

        public void ResetForNewShift()
        {
            flaggedTyposquatUrls.Clear();
            backStack.Clear();
            forwardStack.Clear();
            ClearHostedHistory();
            activeDecoyResult = null;
            loadedCurrentAuditFile = false;
            inspectMode = false;
            selectedLeftFieldIdx = -1;
            selectedRefEntry = null;
            hoveredVerdictHint = "";
            isAdvancingFile = false;
            deferNavigationUntilStampDone = false;
            lastSearchQuery = "";
            cachedSearchSignature = "";
            if (searchInputField != null) searchInputField.text = "";
            if (stampOverlayObj != null) stampOverlayObj.SetActive(false);
            if (stampRewardObj != null) stampRewardObj.SetActive(false);
            HideConnectorThread();
            if (diffSpotlightRect != null) diffSpotlightRect.gameObject.SetActive(false);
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
                if (redThreadTimer <= 0f) HideConnectorThread();
            }

            if (Case01DesktopOS.Instance == null || !Case01DesktopOS.Instance.IsOpen) return;
            if (Case01DesktopOS.Instance.ActiveAppId != "browser") return;
            MonitorHostedPages();

            // CertGuardSSL module pulses padlock smoothly when viewing an invalid cert!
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

        private static bool IsPreShift(Case01ShiftManager sm)
        {
            if (sm != null && sm.IsTrainingMode) return false;
            return (MissionManager.Instance != null && MissionManager.Instance.CurrentState < MissionState.Alex_InspectBlogAndPolicy)
                   || (sm != null && sm.Phase == ShiftPhase.LockedPreShift);
        }

        // ================= DAY 0 TUTORIAL HOOKS =================

        public bool IsOnSearchHome => viewMode == BrowserViewMode.SearchHome;
        public bool IsOnActiveAuditSite => viewMode == BrowserViewMode.ActiveAuditSite;
        public bool IsOnDecoySite => viewMode == BrowserViewMode.TyposquatDecoy;
        public bool HasSearched => !string.IsNullOrEmpty(lastSearchQuery);
        public bool IsStampAnimating => isAdvancingFile;
        public RefTab ActiveRefTab => activeRefTab;
        public int SelectedFieldIndex => selectedLeftFieldIdx;

        /// <summary>Returns a RectTransform for the Day 0 spotlight (null if not currently visible).</summary>
        public RectTransform GetTutorialAnchor(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            switch (key)
            {
                case "search_prompt": return searchTicketPromptText != null ? searchTicketPromptText.rectTransform : null;
                case "search_input": return searchInputField != null ? searchInputField.GetComponent<RectTransform>() : null;
                case "search_suggestions": return autocompleteParent as RectTransform;
                case "url_bar": return browserUrlText != null ? browserUrlText.rectTransform : null;
                case "web_page": return leftWebpageRect;
                case "binder": return refCardsParent != null ? (refCardsScrollRect != null ? refCardsScrollRect.GetComponent<RectTransform>() : refCardsParent as RectTransform) : null;
                case "binder_tabs": return refTabBtns[0] != null ? refTabBtns[0].transform.parent as RectTransform : null;
                case "stamp_row": return FindStampRow();
            }
            if (key.StartsWith("web_field:") && int.TryParse(key.Substring(10), out int fi))
            {
                return fi >= 0 && fi < leftFieldBtns.Length && leftFieldBtns[fi] != null ? leftFieldBtns[fi].GetComponent<RectTransform>() : null;
            }
            if (key.StartsWith("ref_tab:") && int.TryParse(key.Substring(8), out int ti))
            {
                return ti >= 0 && ti < refTabBtns.Length && refTabBtns[ti] != null ? refTabBtns[ti].GetComponent<RectTransform>() : null;
            }
            if (key.StartsWith("stamp:") && auditTabObj != null)
            {
                string btnName = "Stamp" + key.Substring(6);
                foreach (Button b in auditTabObj.GetComponentsInChildren<Button>(true))
                {
                    if (b.name == btnName) return b.GetComponent<RectTransform>();
                }
                return null;
            }
            if (key.StartsWith("ref_card:"))
            {
                string badge = key.Substring(9);
                for (int i = 0; i < visibleRefEntries.Count && i < refCardBtns.Count; i++)
                {
                    if (visibleRefEntries[i].badge == badge && refCardBtns[i] != null && refCardBtns[i].gameObject.activeInHierarchy)
                        return refCardBtns[i].GetComponent<RectTransform>();
                }
                return null;
            }
            if (key.StartsWith("result:"))
            {
                bool wantDecoy = key == "result:decoy";
                if (searchResultsParent == null) return null;
                foreach (Transform child in searchResultsParent)
                {
                    if (child.name != "ResCard" || !child.gameObject.activeInHierarchy) continue;
                    Text url = null;
                    foreach (Text tx in child.GetComponentsInChildren<Text>(true))
                    {
                        if (tx.name == "Url") { url = tx; break; }
                    }
                    if (url == null) continue;
                    bool isDecoy = url.text.Contains(HostOf(Day0TrainingData.DecoyUrl));
                    if (isDecoy == wantDecoy) return child as RectTransform;
                }
                return null;
            }
            return null;
        }

        private RectTransform cachedStampRow;
        private RectTransform FindStampRow()
        {
            if (cachedStampRow != null) return cachedStampRow;
            if (auditTabObj == null) return null;
            foreach (Button b in auditTabObj.GetComponentsInChildren<Button>(true))
            {
                if (b.name.StartsWith("Stamp") && b.transform.parent != null)
                {
                    cachedStampRow = b.transform.parent as RectTransform;
                    return cachedStampRow;
                }
            }
            return null;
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
            if (viewMode != next) { PlayPageLoading(); selectedLeftFieldIdx = -1; selectedRefEntry = null; }
            if (recordHistory && viewMode != next)
            {
                backStack.Push(viewMode);
                backHostedKeys.Push(CurrentHostedKey());
                forwardStack.Clear();
                forwardHostedKeys.Clear();
            }
            viewMode = next;
            if (next == BrowserViewMode.ActiveAuditSite)
            {
                loadedCurrentAuditFile = true;
                if (leftWebpageRect != null && isActiveAndEnabled)
                {
                    StartCoroutine(Case01Palette.ScalePop(leftWebpageRect, 0.975f, 1f, 0.16f, Case01Palette.OutCubic));
                }
            }
            if (next == BrowserViewMode.NewsFeed) Day1IntroController.Instance?.NotifyOpenedMorningNews();
            RefreshAll();
        }

        private void NavigateBack()
        {
            if (backStack.Count == 0) return;
            SoundManager.Instance?.Play("ui_click", 0.35f);
            forwardStack.Push(viewMode);
            forwardHostedKeys.Push(CurrentHostedKey());
            viewMode = backStack.Pop();
            string key = backHostedKeys.Count > 0 ? backHostedKeys.Pop() : "";
            if (RestoreHostedAfterPop(key)) return;
            RefreshAll();
        }

        private void NavigateForward()
        {
            if (forwardStack.Count == 0) return;
            SoundManager.Instance?.Play("ui_click", 0.35f);
            backStack.Push(viewMode);
            backHostedKeys.Push(CurrentHostedKey());
            viewMode = forwardStack.Pop();
            string key = forwardHostedKeys.Count > 0 ? forwardHostedKeys.Pop() : "";
            if (RestoreHostedAfterPop(key)) return;
            RefreshAll();
        }

        private void HandleFileChanged(AuditFileDef file)
        {
            selectedLeftFieldIdx = -1;
            selectedRefEntry = null;
            hoveredVerdictHint = "";
            loadedCurrentAuditFile = false;
            cachedSearchSignature = "";
            HideConnectorThread();
            if (diffSpotlightRect != null) diffSpotlightRect.gameObject.SetActive(false);
            if (sslPopoverObj != null) sslPopoverObj.SetActive(false);
            if (searchInputField != null) searchInputField.text = "";
            lastSearchQuery = "";

            if (isAdvancingFile)
            {
                // Keep the stamped webpage visible until StampSlamAndAdvanceRoutine finishes its animation!
                deferNavigationUntilStampDone = true;
                return;
            }

            if (stampOverlayObj != null) stampOverlayObj.SetActive(false);
            if (stampRewardObj != null) stampRewardObj.SetActive(false);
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

        public void GoHome()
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
            PlayPageLoading();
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
            string activeHint = sm != null && CurrentDay < 2 ? sm.CurrentFile.searchQueryHint : "";
            string q = (typed ?? "").Trim().ToLowerInvariant();
            var matches = new List<string>();

            // Always prioritize the current active ticket suggestion first if it matches or search is empty
            if (!string.IsNullOrEmpty(activeHint) && (string.IsNullOrEmpty(q) || activeHint.ToLowerInvariant().Contains(q)))
            {
                matches.Add(activeHint);
            }
            foreach (string s in Case01SearchEngineData.ActiveSuggestions)
            {
                if (matches.Contains(s)) continue;
                if (string.IsNullOrEmpty(q) || s.ToLowerInvariant().Contains(q))
                {
                    matches.Add(s);
                    if (matches.Count >= 3) break;
                }
            }

            autocompleteParent.gameObject.SetActive(matches.Count > 0 && searchLayoutIsHome != false);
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
            bool preShift = IsPreShift(sm);
            bool showStartPage = string.IsNullOrEmpty(lastSearchQuery);
            string effectiveQuery = showStartPage ? (sm != null ? sm.CurrentFile.searchQueryHint : "vitapulse") : lastSearchQuery;

            string sig = $"{fileIdx}|{lastSearchQuery}|{hasWhois}|{flaggedTyposquatUrls.Count}|{preShift}|{CurrentDay}";
            if (!force && sig == cachedSearchSignature) return;
            cachedSearchSignature = sig;

            for (int i = searchResultsParent.childCount - 1; i >= 0; i--) Destroy(searchResultsParent.GetChild(i).gameObject);
            ApplySearchLayout(showStartPage);

            // Start page when no query has been searched yet
            if (showStartPage)
            {
                if (searchMetaHintText != null) searchMetaHintText.gameObject.SetActive(false);

                if (CurrentDay >= 2)
                {
                    BuildDayStartPage(CurrentDay);
                    return;
                }

                if (sm != null && sm.IsTrainingMode)
                {
                    AddSpeedDialCard(searchResultsParent, $"Search your practice ticket ({sm.CurrentFile.code})", $"Find \"{sm.CurrentFile.searchQueryHint}\" on HealthFind", "Click to search", new Color(0.14f, 0.38f, 0.76f, 1f), () => RunSearch(sm.CurrentFile.searchQueryHint));
                    if (searchResultsScrollRect != null)
                    {
                        Canvas.ForceUpdateCanvases();
                        searchResultsScrollRect.verticalNormalizedPosition = 1f;
                    }
                    return;
                }

                // Trending in Medora (3 news-style cards)
                Text trHdr = MakeText(searchResultsParent, "TrHdr", "TRENDING IN MEDORA", 12, new Color(0.38f, 0.45f, 0.55f, 1f), TextAnchor.MiddleLeft, true);
                LayoutElement trhLe = trHdr.gameObject.AddComponent<LayoutElement>();
                trhLe.minHeight = 22f; trhLe.preferredHeight = 22f; trhLe.flexibleHeight = 0f;
                GameObject trRow = new GameObject("TrendingRow");
                trRow.transform.SetParent(searchResultsParent, false);
                trRow.AddComponent<RectTransform>();
                LayoutElement trLe = trRow.AddComponent<LayoutElement>();
                trLe.minHeight = 74f; trLe.preferredHeight = 76f; trLe.flexibleHeight = 0f;
                HorizontalLayoutGroup trLay = trRow.AddComponent<HorizontalLayoutGroup>();
                trLay.spacing = 12; trLay.childControlWidth = true; trLay.childForceExpandWidth = true; trLay.childControlHeight = true; trLay.childForceExpandHeight = true;
                string[,] trending =
                {
                    { "1", "VitaPulse passes 2 million downloads", "vitapulse" },
                    { "2", "Doctors: \"Check who wrote that health tip\"", "health europa vitapulse directory" },
                    { "3", "Flu season starts early this year", "vitapulse official faq" }
                };
                for (int t = 0; t < 3; t++)
                {
                    string q = trending[t, 2];
                    RectTransform tc = MakePanel(trRow.transform, "Trend_" + t, new Color(0.97f, 0.98f, 1f, 1f), true, true);
                    Outline tcOl = tc.gameObject.AddComponent<Outline>();
                    tcOl.effectColor = new Color(0.86f, 0.89f, 0.94f, 1f); tcOl.effectDistance = new Vector2(1f, -1f);
                    Button tb = tc.gameObject.AddComponent<Button>();
                    tb.targetGraphic = tc.GetComponent<Image>();
                    tb.onClick.AddListener(() => RunSearch(q));
                    tc.gameObject.AddComponent<UIHoverFX>().Configure(1.02f);
                    Text num = MakeText(tc, "Num", trending[t, 0], 26, new Color(0.15f, 0.39f, 0.92f), TextAnchor.MiddleCenter, true);
                    RectTransform nRt = num.GetComponent<RectTransform>();
                    nRt.anchorMin = new Vector2(0f, 0f); nRt.anchorMax = new Vector2(0f, 1f); nRt.pivot = new Vector2(0f, 0.5f);
                    nRt.sizeDelta = new Vector2(48f, 0f); nRt.anchoredPosition = new Vector2(6f, 0f);
                    Text head = MakeText(tc, "Head", trending[t, 1], 15, Case01Palette.WebInk, TextAnchor.MiddleLeft, true);
                    RectTransform hRt = head.GetComponent<RectTransform>();
                    hRt.anchorMin = Vector2.zero; hRt.anchorMax = Vector2.one;
                    hRt.offsetMin = new Vector2(58f, 6f); hRt.offsetMax = new Vector2(-12f, -6f);
                }

                Text sdHdr = MakeText(searchResultsParent, "SdHdr", "QUICK ACCESS", 12, new Color(0.38f, 0.45f, 0.55f, 1f), TextAnchor.MiddleLeft, true);
                LayoutElement sdhLe = sdHdr.gameObject.AddComponent<LayoutElement>();
                sdhLe.minHeight = 22f; sdhLe.preferredHeight = 22f; sdhLe.flexibleHeight = 0f;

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

                bool waitNews = Day1IntroController.Instance != null && Day1IntroController.Instance.IsWaitingForMorningNews;
                AddSpeedDialCard(
                    gridGo.transform,
                    waitNews ? "●  HealthWire Daily (BREAKING)" : "▪  HealthWire Daily",
                    waitNews ? "Viral app 'VitaPulse' hits 2.1M downloads overnight — read morning report!" : "Breaking VitaPulse coverage & European digital health news",
                    "https://news.healthwire.europa.eu",
                    waitNews ? new Color(0.72f, 0.16f, 0.20f, 1f) : new Color(0.14f, 0.45f, 0.72f, 1f),
                    () => NavigateTo(BrowserViewMode.NewsFeed));
                AddSpeedDialCard(gridGo.transform, "✚  VitaPulse Official Portal", "Search official FAQ, Privacy Policy v4.2 & user data controls", "https://vitapulse.com/faq", new Color(0.08f, 0.52f, 0.42f, 1f), () => RunSearch("vitapulse official faq"));
                AddSpeedDialCard(gridGo.transform, "◈  EU Digital Health Registry", "Verify registered wellness apps & active compliance audits", "https://health.europa.eu/vitapulse", new Color(0.24f, 0.36f, 0.68f, 1f), () => RunSearch("health europa vitapulse directory"));
                AddSpeedDialCard(gridGo.transform, "▤  VitaPulse Privacy Policy v4.2", "Open full official PDF document in DHIO Document Reader", "Local DHIO Archive  •  PDF", new Color(0.68f, 0.22f, 0.26f, 1f), () => Case01DesktopOS.Instance?.OpenApp("policy"));

                if (!preShift && sm != null)
                {
                    AddSpeedDialCard(searchResultsParent, $"▸  Search Active Audit Ticket ({sm.CurrentFile.code})", $"Find \"{sm.CurrentFile.searchQueryHint}\" on HealthFind now", "Click to run live search", new Color(0.14f, 0.38f, 0.76f, 1f), () => RunSearch(sm.CurrentFile.searchQueryHint));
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
            Text rCountTxt = MakeText(resHdrRow.transform, "RCount", $"About {results.Count} results for <b>\"{lastSearchQuery}\"</b>", 13, new Color(0.36f, 0.42f, 0.52f, 1f), TextAnchor.MiddleLeft, false);
            rCountTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Button clearBtn = MakeButton(resHdrRow.transform, "ClearSearchBtn", "←  Back to Home", new Color(0.88f, 0.91f, 0.96f, 1f), Case01Palette.WebInk, 12, GoHome);
            LayoutElement cbLe = clearBtn.gameObject.AddComponent<LayoutElement>();
            cbLe.minWidth = 148f; cbLe.preferredWidth = 148f; cbLe.flexibleWidth = 0f;

            foreach (SearchResultDef res in results)
            {
                SearchResultDef captured = res;
                bool isQuarantined = res.isTyposquatDecoy && flaggedTyposquatUrls.Contains(res.displayUrl);

                Color cardBg = isQuarantined ? new Color(0.93f, 0.98f, 0.95f, 1f) : Color.white;
                RectTransform card = MakePanel(searchResultsParent, "ResCard", cardBg, true, true);
                LayoutElement cardLe = card.gameObject.AddComponent<LayoutElement>();
                cardLe.minHeight = res.isSponsored ? 120f : 108f; cardLe.preferredHeight = res.isSponsored ? 122f : 110f; cardLe.flexibleHeight = 0f;
                if (isQuarantined || res.isSponsored)
                {
                    Outline ol = card.gameObject.AddComponent<Outline>();
                    ol.effectColor = isQuarantined ? Case01Palette.VerifiedPine : new Color(0.92f, 0.82f, 0.55f, 0.9f);
                    ol.effectDistance = new Vector2(1f, -1f);
                }

                Button btn = card.gameObject.AddComponent<Button>();
                btn.targetGraphic = card.GetComponent<Image>();
                btn.onClick.AddListener(() => OnSearchResultClicked(captured));
                if (!isQuarantined) card.gameObject.AddComponent<UIHoverFX>().Configure(1.01f, card.GetComponent<Image>(), new Color(0.97f, 0.98f, 1f, 1f));

                VerticalLayoutGroup v = card.gameObject.AddComponent<VerticalLayoutGroup>();
                v.padding = new RectOffset(14, 18, 8, 8); v.spacing = 3;
                v.childControlWidth = true; v.childForceExpandWidth = true;
                v.childControlHeight = false; v.childForceExpandHeight = false;

                if (res.isSponsored || isQuarantined)
                {
                    Text adTag = MakeText(card, "AdTag", isQuarantined ? "<color=#047857><b>Reported as fake</b></color>" : "<b>Sponsored</b>", 13, Case01Palette.WebInk, TextAnchor.MiddleLeft, false);
                    adTag.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 16f);
                }

                // Site line: favicon + site name + breadcrumb
                string host = HostOf(res.displayUrl);
                GameObject siteRow = new GameObject("SiteRow");
                siteRow.transform.SetParent(card, false);
                siteRow.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 34f);
                HorizontalLayoutGroup srLay = siteRow.AddComponent<HorizontalLayoutGroup>();
                srLay.spacing = 10; srLay.childControlWidth = true; srLay.childForceExpandWidth = false;
                srLay.childControlHeight = true; srLay.childForceExpandHeight = false; srLay.childAlignment = TextAnchor.MiddleLeft;
                MakeFavicon(siteRow.transform, host, 28f);
                GameObject meta = new GameObject("Meta");
                meta.transform.SetParent(siteRow.transform, false);
                meta.AddComponent<RectTransform>();
                meta.AddComponent<LayoutElement>().flexibleWidth = 1f;
                VerticalLayoutGroup mLay = meta.AddComponent<VerticalLayoutGroup>();
                mLay.spacing = 0; mLay.childControlWidth = true; mLay.childForceExpandWidth = true; mLay.childControlHeight = false; mLay.childForceExpandHeight = false;
                string siteName = res.title != null && res.title.Contains(" — ") ? res.title.Substring(0, res.title.IndexOf(" — ")) : host;
                Text nameTxt = MakeText(meta.transform, "SiteName", siteName, 13, new Color(0.13f, 0.15f, 0.18f, 1f), TextAnchor.MiddleLeft, false);
                nameTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 16f);
                string whoisHint = hasWhois ? $"   <color=#2563EB>(site age: {res.whoisAge})</color>" : "";
                Text urlTxt = MakeText(meta.transform, "Url", $"{BreadcrumbOf(res.displayUrl)}{whoisHint}", 12, new Color(0.30f, 0.36f, 0.42f, 1f), TextAnchor.MiddleLeft, false);
                urlTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 16f);

                string shownTitle = res.title != null && res.title.Contains(" — ") ? res.title.Substring(res.title.IndexOf(" — ") + 3) : res.title;
                Text titleTxt = MakeText(card, "Title", isQuarantined ? $"<i>{shownTitle}</i>" : shownTitle, 19, isQuarantined ? Case01Palette.WebMuted : new Color(0.10f, 0.05f, 0.67f, 1f), TextAnchor.MiddleLeft, false);
                titleTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 26f);

                Text snipTxt = MakeText(card, "Snip", isQuarantined ? res.typosquatExplanation : res.snippet, 14, new Color(0.30f, 0.33f, 0.37f, 1f), TextAnchor.UpperLeft, false);
                snipTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 22f);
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
            if (!string.IsNullOrEmpty(res.hostedSiteId))
            {
                HealthFiles.PC.PcSiteRegistry.Open(res.hostedSiteId, res.hostedPageId);
                return;
            }
            var sm = Case01ShiftManager.Instance;
            bool preShift = IsPreShift(sm) && CurrentDay < 2;

            if (res.isTyposquatDecoy && CurrentDay >= 2)
            {
                if (flaggedTyposquatUrls.Contains(res.displayUrl))
                {
                    Case01DesktopOS.Instance?.ShowOSToast("ALREADY REPORTED", $"{HostOf(res.displayUrl)} is already on the block list.", false, null);
                    return;
                }
                activeDecoyResult = res;
                NavigateTo(BrowserViewMode.TyposquatDecoy);
                return;
            }

            if (res.isTyposquatDecoy)
            {
                if (flaggedTyposquatUrls.Contains(res.displayUrl))
                {
                    Case01DesktopOS.Instance?.ShowOSToast(
                        "ALREADY REPORTED",
                        $"{HostOf(res.displayUrl)} is already on the block list.",
                        false,
                        null);
                    return;
                }
                activeDecoyResult = res;
                NavigateTo(BrowserViewMode.TyposquatDecoy);
                if (!preShift && (sm == null || !sm.IsTrainingMode)) Case01ThreatController.Instance?.SpawnTyposquatPopup();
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
                    AuditFileDef refFile = Case01AuditData.ActiveFiles[Mathf.Clamp(res.targetFileIndex, 0, Case01AuditData.ActiveFiles.Length - 1)];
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
            if (CurrentDay >= 2)
            {
                CampaignStateManager.Instance?.AddBonus(CurrentDay, 1, "fake site reported");
                PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Navigation, 3);
            }
            else Case01ShiftManager.Instance?.RecordTyposquatCaught();
            string tell = activeDecoyResult.funnyTemplate >= 0
                ? Case01FunnyDecoys.Get(activeDecoyResult.funnyTemplate).tell
                : activeDecoyResult.typosquatExplanation;
            Case01DesktopApps.Instance?.AppendCaseNote($"Reported fake site: {activeDecoyResult.displayUrl}. {tell}");
            Case01DesktopApps.Instance?.PushCustomChatLine($"<color=#67E8F9><b>[IT · Marco]:</b></color> Nice catch. <b>{HostOf(activeDecoyResult.displayUrl)}</b> is on the block list now.");
            Case01DesktopOS.Instance?.ShowOSToast("+1 BONUS  ·  FAKE SITE REPORTED", tell, false, null);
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
            if (FillHostedSslPopover())
            {
                return;
            }
            RestoreDay1FlagButton();
            if (viewMode == BrowserViewMode.ActiveAuditSite && sm != null)
            {
                AuditFileDef f = sm.CurrentFile;
                sm.RecordSslInspected(f.index);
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
                selectedRefEntry = null;
                sslPopoverObj.SetActive(false);
                SelectRefTab(RefTab.Rulebook);
                SetStatusLine("Certificate problem selected. Now click Rule 4 or Certificates in the Binder.", Case01Palette.HighlightGold);
                RefreshAuditWorkspace();
            }
        }

        // ================= AUDIT INTERACTIONS (DUAL-OUTCOME & TWO-WAY CROSS-CHECK) =================

        private void ToggleInspectMode()
        {
            inspectMode = !inspectMode;
            SoundManager.Instance?.Play("ui_click", 0.45f);
            SetStatusLine(
                inspectMode
                    ? "Lens on: every claim you can check is highlighted."
                    : "Lens off.",
                inspectMode ? Case01Palette.HighlightGold : Case01Palette.TextLight);
            RefreshAuditWorkspace();
        }

        private void OnLeftFieldClicked(int idx)
        {
            var sm = Case01ShiftManager.Instance;
            if (sm != null && !sm.IsShiftRunning) sm.StartShiftIfReady();
            if (sm == null || isAdvancingFile) return;
            if (!sm.IsShiftRunning)
            {
                SoundManager.Instance?.Play("ui_click", 0.35f);
                SetStatusLine("Answer Alex's call and read his letter first.", Case01Palette.HighlightGold);
                return;
            }
            AuditFileDef file = sm.CurrentFile;
            if (idx < 0 || idx >= file.fields.Length) return;

            AuditField f = file.fields[idx];
            bool alreadyCaught = f.discrepancyId >= 0 && sm.HasMatchedDiscrepancy(f.discrepancyId);
            bool alreadyVerified = sm.HasVerifiedField(file.index, idx);
            if (alreadyCaught || alreadyVerified)
            {
                selectedLeftFieldIdx = -1;
                selectedRefEntry = null;
                RefreshAuditWorkspace();
                SoundManager.Instance?.Play("ui_click", 0.3f);
                string proof = sm.GetFieldProofLabel(file.index, idx);
                string kind = alreadyCaught ? "CONTRADICTION LOGGED" : "CLAIM ALREADY VERIFIED";
                ShowDiffSpotlight(
                    alreadyCaught ? DiffOutcome.Contradiction : DiffOutcome.Verified,
                    $"{kind}  •  [{f.badge}]",
                    string.IsNullOrEmpty(f.diffNote)
                        ? (string.IsNullOrEmpty(proof) ? f.value : $"Resolved against {proof}")
                        : f.diffNote);
                SetStatusLine($"Already done. Check another claim or stamp a verdict.", alreadyCaught ? new Color(1f, 0.62f, 0.60f) : new Color(0.55f, 0.95f, 0.72f));
                return;
            }

            // Two-way cross-check: if a Right Binder record was selected first, resolve immediately!
            if (selectedRefEntry != null)
            {
                RectTransform refRt = FindVisibleRefRect(selectedRefEntry);
                ResolveCrossCheck(idx, selectedRefEntry, leftFieldBtns[idx].GetComponent<RectTransform>(), refRt);
                return;
            }

            selectedLeftFieldIdx = (selectedLeftFieldIdx == idx) ? -1 : idx;
            SoundManager.Instance?.Play("ui_click", 0.42f);
            if (selectedLeftFieldIdx >= 0)
            {
                SetStatusLine($"{f.badge} selected. Now pick a record in the Binder.", Case01Palette.HighlightGold);
            }
            else
            {
                SetStatusLine("Selection cleared.", Case01Palette.TextLight);
            }
            RefreshAuditWorkspace();
        }

        private void OnRefCardClicked(int visibleIdx)
        {
            var sm = Case01ShiftManager.Instance;
            if (sm != null && !sm.IsShiftRunning) sm.StartShiftIfReady();
            if (sm == null || isAdvancingFile) return;
            if (!sm.IsShiftRunning)
            {
                SoundManager.Instance?.Play("ui_click", 0.35f);
                SetStatusLine("Answer Alex's call and read his letter first.", Case01Palette.HighlightGold);
                return;
            }
            if (visibleIdx < 0 || visibleIdx >= visibleRefEntries.Count) return;

            RefEntryDef refEntry = visibleRefEntries[visibleIdx];
            RectTransform refRt = refCardBtns[visibleIdx].GetComponent<RectTransform>();

            // If a Left Webpage claim is already selected, resolve immediately!
            if (selectedLeftFieldIdx >= 0 && selectedLeftFieldIdx < sm.CurrentFile.fields.Length)
            {
                ResolveCrossCheck(selectedLeftFieldIdx, refEntry, leftFieldBtns[selectedLeftFieldIdx].GetComponent<RectTransform>(), refRt);
                return;
            }

            // Two-way linking: allow selecting a Right Binder document first, then clicking a Left claim!
            selectedRefEntry = (selectedRefEntry == refEntry) ? null : refEntry;
            SoundManager.Instance?.Play("ui_click", 0.42f);
            if (selectedRefEntry != null)
            {
                SetStatusLine($"{refEntry.badge} selected. Now pick a claim on the website.", Case01Palette.HighlightGold);
            }
            else
            {
                SetStatusLine("Selection cleared.", Case01Palette.TextLight);
            }
            RefreshAuditWorkspace();
        }

        private RectTransform FindVisibleRefRect(RefEntryDef entry)
        {
            for (int i = 0; i < visibleRefEntries.Count && i < refCardBtns.Count; i++)
            {
                if (visibleRefEntries[i] == entry) return refCardBtns[i].GetComponent<RectTransform>();
            }
            return null;
        }

        private enum DiffOutcome { Verified, Contradiction, Neutral, Ad }
        private Text decoyTrapBtnLabel;
        private bool lastSupWait;

        /// <summary>True when the discrepancy is a hidden ad / miracle cure (matched by the "Is it an ad?" rule). Shown in yellow.</summary>
        public static bool IsAdDiscrepancy(int discrepancyId)
        {
            if (discrepancyId < 0) return false;
            foreach (RefEntryDef r in Case01AuditData.ActiveReferenceEntries)
            {
                if (r.badge != null && r.badge.Contains("AN AD") && Array.IndexOf(r.matchingDiscrepancyIds, discrepancyId) >= 0) return true;
            }
            return false;
        }

        private void OnDisable()
        {
            // Closing/minimizing the workstation never leaves a half-made pairing behind
            selectedLeftFieldIdx = -1;
            selectedRefEntry = null;
        }

        private void ResolveCrossCheck(int leftIdx, RefEntryDef refEntry, RectTransform leftRt, RectTransform refRt)
        {
            var sm = Case01ShiftManager.Instance;
            if (sm == null) return;
            AuditFileDef file = sm.CurrentFile;
            if (leftIdx < 0 || leftIdx >= file.fields.Length) return;

            AuditField leftField = file.fields[leftIdx];
            selectedLeftFieldIdx = -1;
            selectedRefEntry = null;

            // 1. Check Contradiction Match (Red Flag ✕)
            if (leftField.discrepancyId >= 0)
            {
                bool matched = Array.IndexOf(refEntry.matchingDiscrepancyIds, leftField.discrepancyId) >= 0;
                if (matched)
                {
                    bool isAd = IsAdDiscrepancy(leftField.discrepancyId);
                    ShowConnectorThreadBetween(leftRt, refRt, isAd ? new Color(0.98f, 0.74f, 0.14f, 1f) : Case01Palette.MalwareRed);
                    sm.RecordDiscrepancyMatched(leftField.discrepancyId, file.index, leftIdx, refEntry.badge);
                    StartCoroutine(Case01Palette.ScalePop(leftRt, 1.05f, 1f, 0.24f, Case01Palette.OutBack));
                    Case01DesktopApps.Instance?.AppendCaseNote($"{file.code}: ✕ CONTRADICTION [{leftField.badge}] vs {refEntry.badge}.");

                    string note = !string.IsNullOrEmpty(leftField.diffNote)
                        ? leftField.diffNote
                        : $"Webpage [{leftField.badge}] contradicts official record {refEntry.badge}.";
                    if (isAd) ShowDiffSpotlight(DiffOutcome.Ad, $"$ HIDDEN AD FOUND  •  {refEntry.badge}", note);
                    else ShowDiffSpotlight(DiffOutcome.Contradiction, $"✕ CONTRADICTION FOUND  •  {refEntry.badge}", note);

                    int caughtReq = sm.CountMatchedForCurrentFile();
                    int req = file.requiredDiscrepancyIds.Length;
                    if (sm.IsFullAuditReadyForCurrentFile())
                    {
                        SetStatusLine("Everything checked. Stamp your verdict.", Case01Palette.HighlightGold);
                    }
                    else if (caughtReq >= req)
                    {
                        SetStatusLine($"All {req} problems found. Check the rest for a bonus, or stamp now.", new Color(0.55f, 0.95f, 0.72f));
                    }
                    else
                    {
                        SetStatusLine($"Problem found ({caughtReq}/{req}). Keep going.", new Color(1f, 0.66f, 0.62f));
                    }
                    RefreshAuditWorkspace();
                    return;
                }

                // Wrong document for this contradiction — gentle guidance, no harsh penalty
                Case01AudioSynth.Instance?.PlayNeutralBump();
                StartCoroutine(Case01Palette.ShakeRect(leftRt, 5f, 0.16f));
                ShowDiffSpotlight(
                    DiffOutcome.Neutral,
                    $"○ NO MATCH  •  {leftField.badge} vs. {refEntry.badge}",
                    string.IsNullOrEmpty(leftField.hintOnWrong) ? "Try comparing this claim against a different Binder tab (Keys 1 · 2 · 3)." : leftField.hintOnWrong);
                SetStatusLine($"No match. {leftField.hintOnWrong}", new Color(1f, 0.78f, 0.45f));
                RefreshAuditWorkspace();
                return;
            }

            // 2. Check Positive Verification Match (Green Checkmark ✓)
            if (leftField.verificationId >= 0)
            {
                bool confirmed = Array.IndexOf(refEntry.confirmingVerificationIds, leftField.verificationId) >= 0;
                if (confirmed)
                {
                    ShowConnectorThreadBetween(leftRt, refRt, new Color(0.08f, 0.72f, 0.50f, 1f));
                    sm.RecordFieldVerified(file.index, leftIdx, refEntry.badge);
                    StartCoroutine(Case01Palette.ScalePop(leftRt, 1.05f, 1f, 0.24f, Case01Palette.OutBack));
                    Case01DesktopApps.Instance?.AppendCaseNote($"{file.code}: ✓ VERIFIED [{leftField.badge}] via {refEntry.badge}.");

                    string note = !string.IsNullOrEmpty(leftField.diffNote)
                        ? leftField.diffNote
                        : $"Webpage [{leftField.badge}] confirmed consistent with {refEntry.badge}.";
                    ShowDiffSpotlight(DiffOutcome.Verified, $"✓ VERIFIED  •  {refEntry.badge}", note);

                    int checkedNow = sm.CountCheckedForCurrentFile();
                    int checkable = sm.CountCheckableForCurrentFile();
                    if (sm.IsFullAuditReadyForCurrentFile())
                    {
                        SetStatusLine("Everything checked. Stamp your verdict.", Case01Palette.HighlightGold);
                    }
                    else
                    {
                        SetStatusLine($"Verified ({checkedNow}/{checkable} checked).", new Color(0.55f, 0.95f, 0.72f));
                    }
                    RefreshAuditWorkspace();
                    return;
                }

                Case01AudioSynth.Instance?.PlayNeutralBump();
                StartCoroutine(Case01Palette.ShakeRect(leftRt, 4f, 0.14f));
                ShowDiffSpotlight(
                    DiffOutcome.Neutral,
                    $"○ NO MATCH  •  {leftField.badge} vs. {refEntry.badge}",
                    string.IsNullOrEmpty(leftField.hintOnWrong) ? "This record covers a different topic — try another tab in the Binder!" : leftField.hintOnWrong);
                SetStatusLine($"Those don't go together. {leftField.hintOnWrong}", new Color(1f, 0.80f, 0.48f));
                RefreshAuditWorkspace();
                return;
            }

            // 3. Context-only field (neither violation nor official registry claim)
            Case01AudioSynth.Instance?.PlayNeutralBump();
            ShowDiffSpotlight(
                DiffOutcome.Neutral,
                $"ℹ CONTEXT DETAIL  •  [{leftField.badge}]",
                string.IsNullOrEmpty(leftField.hintOnWrong) ? "Background context only — focus on verifiable claims or rule violations!" : leftField.hintOnWrong);
            SetStatusLine($"[{leftField.badge}] is context only — {leftField.hintOnWrong}", new Color(0.82f, 0.88f, 0.96f));
            RefreshAuditWorkspace();
        }

        private void OnStampClicked(AuditVerdict verdict)
        {
            var sm = Case01ShiftManager.Instance;
            if (sm == null || !sm.IsShiftRunning || isAdvancingFile) return;

            if (!sm.IsCryptoKeyPlugged)
            {
                SoundManager.Instance?.Play("wrong_buzz", 0.6f);
                SetStatusLine("Your ID key is unplugged. Plug it back in at the back of the PC tower to stamp.", new Color(1f, 0.55f, 0.45f));
                return;
            }

            // Hold file navigation until the rubber stamp slam animation completes!
            isAdvancingFile = true;
            deferNavigationUntilStampDone = false;

            bool ok = sm.EvaluateStamp(verdict, out string fb);
            if (ok)
            {
                StartCoroutine(StampSlamAndAdvanceRoutine(verdict, fb, sm.LastStampDhliAwarded, sm.LastStampHadFullAuditBonus, sm.CleanAuditStreak));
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

        private IEnumerator StampSlamAndAdvanceRoutine(AuditVerdict verdict, string feedback, int dhliAwarded, bool fullAuditBonus, int streak)
        {
            // Keep the streak badge in step with the reward text right away
            if (streakPillObj != null && streakPillText != null)
            {
                streakPillObj.SetActive(streak >= 2);
                if (streak >= 2) streakPillText.text = $"★ {streak}x STREAK";
            }
            SetStampVisual(verdict);
            SetStatusLine(feedback, new Color(0.55f, 0.95f, 0.72f));
            HideConnectorThread();
            if (diffSpotlightRect != null) diffSpotlightRect.gameObject.SetActive(false);

            Case01DesktopOS.Instance?.ShakeDesktop(4.5f, 0.14f);

            if (stampOverlayObj != null && stampOverlayRect != null)
            {
                stampOverlayObj.SetActive(true);
                yield return Case01Palette.ScalePop(stampOverlayRect, 1.95f, 1f, 0.22f, Case01Palette.OutBack);
            }

            if (stampRewardObj != null && stampRewardRect != null && stampRewardText != null && !Case01ShiftManager.IsTrainingActive)
            {
                string bonusStr = fullAuditBonus ? "  •  ★ ALL CHECKED +1 BONUS" : "";
                string streakStr = streak >= 2 ? $"  •  {streak}x STREAK" : "";
                stampRewardText.text = $"+{dhliAwarded} DHLI{bonusStr}{streakStr}";
                stampRewardObj.SetActive(true);
                yield return Case01Palette.ScalePop(stampRewardRect, 0.72f, 1f, 0.20f, Case01Palette.OutBack);
            }

            yield return new WaitForSecondsRealtime(0.72f);
            if (stampOverlayObj != null) stampOverlayObj.SetActive(false);
            if (stampRewardObj != null) stampRewardObj.SetActive(false);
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
                    stampOverlayBg.color = new Color(Case01Palette.VerifiedPine.r, Case01Palette.VerifiedPine.g, Case01Palette.VerifiedPine.b, 0.96f);
                    stampOverlayText.text = "✓  VERIFIED";
                    if (stampSubText != null) stampSubText.text = "DHIO COMPLIANCE CLEARED  •  OCT 2026";
                    break;
                case AuditVerdict.MisleadingAd:
                    stampOverlayBg.color = new Color(Case01Palette.WarningOchre.r, Case01Palette.WarningOchre.g, Case01Palette.WarningOchre.b, 0.96f);
                    stampOverlayText.text = "⚠  MISLEADING AD";
                    if (stampSubText != null) stampSubText.text = "FLAGGED COMMERCIAL VIOLATION  •  OCT 2026";
                    break;
                default:
                    stampOverlayBg.color = new Color(Case01Palette.AlertCrimson.r, Case01Palette.AlertCrimson.g, Case01Palette.AlertCrimson.b, 0.96f);
                    stampOverlayText.text = "✕  UNVERIFIED";
                    if (stampSubText != null) stampSubText.text = "REJECTED · UNSUBSTANTIATED  •  OCT 2026";
                    break;
            }
        }

        private void ShowDiffSpotlight(DiffOutcome outcome, string title, string body)
        {
            if (diffSpotlightRect == null || diffSpotlightTitle == null || diffSpotlightBody == null) return;
            if (diffSpotlightRoutine != null) StopCoroutine(diffSpotlightRoutine);
            diffSpotlightRoutine = StartCoroutine(DiffSpotlightRoutine(outcome, title, body));
        }

        private IEnumerator DiffSpotlightRoutine(DiffOutcome outcome, string title, string body)
        {
            Color bg, border, titleCol;
            if (outcome == DiffOutcome.Verified)
            {
                bg = new Color(0.06f, 0.22f, 0.16f, 0.97f);
                border = new Color(0.20f, 0.84f, 0.60f, 1f);
                titleCol = new Color(0.58f, 0.98f, 0.80f, 1f);
            }
            else if (outcome == DiffOutcome.Contradiction)
            {
                bg = new Color(0.26f, 0.07f, 0.09f, 0.97f);
                border = new Color(0.95f, 0.30f, 0.32f, 1f);
                titleCol = new Color(1f, 0.72f, 0.70f, 1f);
            }
            else if (outcome == DiffOutcome.Ad)
            {
                bg = new Color(0.26f, 0.19f, 0.04f, 0.97f);
                border = new Color(0.98f, 0.76f, 0.18f, 1f);
                titleCol = new Color(1f, 0.88f, 0.48f, 1f);
            }
            else
            {
                bg = new Color(0.14f, 0.17f, 0.22f, 0.96f);
                border = new Color(0.55f, 0.62f, 0.72f, 1f);
                titleCol = new Color(0.82f, 0.86f, 0.92f, 1f);
            }

            if (diffSpotlightBg != null) diffSpotlightBg.color = bg;
            if (diffSpotlightOutline != null) diffSpotlightOutline.effectColor = border;
            diffSpotlightTitle.color = titleCol;
            diffSpotlightTitle.text = title;
            diffSpotlightBody.text = body;
            diffSpotlightRect.gameObject.SetActive(true);

            yield return Case01Palette.TweenUnscaled(0.20f, t =>
            {
                if (diffSpotlightRect != null)
                    diffSpotlightRect.anchoredPosition = new Vector2(0f, Mathf.Lerp(-86f, 12f, t));
            }, Case01Palette.OutBack);

            yield return new WaitForSecondsRealtime(3.2f);

            yield return Case01Palette.TweenUnscaled(0.18f, t =>
            {
                if (diffSpotlightRect != null)
                    diffSpotlightRect.anchoredPosition = new Vector2(0f, Mathf.Lerp(12f, -86f, t));
            }, Case01Palette.OutCubic);

            if (diffSpotlightRect != null) diffSpotlightRect.gameObject.SetActive(false);
            diffSpotlightRoutine = null;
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
            citationBodyText.text = $"{reason}\n<color=#B82028><b>PENALTY: -8 Reliability DHLI  •  Streak Reset</b></color>";
            citationSlipRect.gameObject.SetActive(true);

            yield return Case01Palette.TweenUnscaled(0.28f, t =>
            {
                citationSlipRect.anchoredPosition = new Vector2(24f, Mathf.Lerp(-220f, 102f, t));
            }, Case01Palette.OutBack);

            yield return new WaitForSecondsRealtime(4.5f);

            yield return Case01Palette.TweenUnscaled(0.20f, t =>
            {
                citationSlipRect.anchoredPosition = new Vector2(24f, Mathf.Lerp(102f, -220f, t));
            }, Case01Palette.OutCubic);

            citationSlipRect.gameObject.SetActive(false);
        }

        private void ShowConnectorThreadBetween(RectTransform fromRt, RectTransform toRt, Color threadColor)
        {
            if (redThreadRect == null || fromRt == null || toRt == null || workspaceBodyRect == null) return;
            Vector3 wA = fromRt.TransformPoint(new Vector3(fromRt.rect.width * 0.46f, 0f, 0f));
            Vector3 wB = toRt.TransformPoint(new Vector3(-toRt.rect.width * 0.46f, 0f, 0f));
            Vector2 lA = workspaceBodyRect.InverseTransformPoint(wA);
            Vector2 lB = workspaceBodyRect.InverseTransformPoint(wB);
            Vector2 diff = lB - lA;
            redThreadRect.anchoredPosition = (lA + lB) * 0.5f;
            redThreadRect.sizeDelta = new Vector2(diff.magnitude, 5f);
            redThreadRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg);
            if (redThreadImg != null) redThreadImg.color = threadColor;
            redThreadRect.gameObject.SetActive(true);

            if (threadPinA != null && threadPinB != null)
            {
                threadPinA.anchoredPosition = lA;
                threadPinB.anchoredPosition = lB;
                if (threadPinAImg != null) threadPinAImg.color = threadColor;
                if (threadPinBImg != null) threadPinBImg.color = threadColor;
                threadPinA.gameObject.SetActive(true);
                threadPinB.gameObject.SetActive(true);
            }
            redThreadTimer = 2.4f;
        }

        private void HideConnectorThread()
        {
            if (redThreadRect != null) redThreadRect.gameObject.SetActive(false);
            if (threadPinA != null) threadPinA.gameObject.SetActive(false);
            if (threadPinB != null) threadPinB.gameObject.SetActive(false);
            redThreadTimer = 0f;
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
            bool preShift = IsPreShift(sm);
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
            RefreshHostedChrome(online);

            if (online && viewMode == BrowserViewMode.SearchHome)
            {
                if (searchTicketPromptText != null && CurrentDay >= 2)
                {
                    searchTicketPromptText.text = HealthFiles.PC.PcDayContent.SearchPrompt(CurrentDay);
                }
                else if (searchTicketPromptText != null)
                {
                    if (preShift || sm == null)
                    {
                        bool waitNews = Day1IntroController.Instance != null && Day1IntroController.Instance.IsWaitingForMorningNews;
                        searchTicketPromptText.text = waitNews
                            ? "<b><color=#B91C1C>MORNING BRIEFING:</color></b>  Open <b>HealthWire Daily</b> below to read today's breaking report on the viral <b>VitaPulse</b> app!"
                            : "<b><color=#1D4ED8>HEALTHFIND BROWSER READY</color></b>  —  Search VitaPulse claims or explore HealthWire Daily. " +
                              "<color=#475569>(Collect Alex's Envelope in Drawer B-02 to unlock live Audit Tickets.)</color>";
                    }
                    else
                    {
                        AuditFileDef f = sm.CurrentFile;
                        searchTicketPromptText.text = sm.IsTrainingMode
                            ? $"<b>PRACTICE TICKET ({sm.CurrentFileIndex + 1} of {Day0TrainingData.Files.Length}):</b>  " +
                              $"Find <color=#1D4ED8><b>\"{f.searchQueryHint}\"</b></color> on HealthFind."
                            : $"<b>TICKET {sm.CurrentFileIndex + 1} of 9  ·  BATCH {sm.CurrentWave}:</b>  " +
                              $"Find <color=#1D4ED8><b>\"{f.searchQueryHint}\"</b></color> on HealthFind.";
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
                    brandName = "▪  Independent Health Watch";
                    navLinks = "Latest    ·    Investigations    ·    Opinion    ·    Community";
                    catTag = "PUBLIC HEALTH ARTICLE  •  WEB PREVIEW";
                    sideTitle = "SOURCE & DOMAIN INFO";
                    sideBody = $"<b>Domain:</b> {activeDecoyResult.displayUrl}\n<b>WHOIS Age:</b> {activeDecoyResult.whoisAge}\n<b>Verification:</b> Pending DHIO Audit\n<b>Tip:</b> Always check author credentials & primary studies.";
                    footerTxt = "© 2026 Web Archive Preview  •  DHIO Read-Only Sandbox";
                }

                Case01FunnyDecoys.Template funny = default;
                bool isFunny = isDecoy && activeDecoyResult.funnyTemplate >= 0;
                if (isFunny)
                {
                    funny = Case01FunnyDecoys.Get(activeDecoyResult.funnyTemplate);
                    navCol = funny.navColor; heroCol = funny.heroColor;
                    brandName = funny.brand; navLinks = funny.navLinks; catTag = funny.category;
                    sideTitle = funny.sideTitle; sideBody = funny.sideBody; footerTxt = funny.footer;
                }
                if (decoyTrapBtnLabel == null && decoyTrapRowObj != null) decoyTrapBtnLabel = decoyTrapRowObj.GetComponentInChildren<Text>(true);
                if (decoyTrapBtnLabel != null) decoyTrapBtnLabel.text = isFunny ? funny.cta : "Verify Account & Download Patch (.exe)";

                if (decoyNavbarBg != null) decoyNavbarBg.color = navCol;
                if (decoyHeroBg != null) decoyHeroBg.color = heroCol;
                if (decoyUrlBadgeText != null) decoyUrlBadgeText.text = brandName;
                if (decoyNavLinksText != null) decoyNavLinksText.text = navLinks;
                if (decoyCategoryTagText != null) decoyCategoryTagText.text = catTag;
                if (decoySidebarTitleText != null) decoySidebarTitleText.text = sideTitle;
                if (decoySidebarBodyText != null) decoySidebarBodyText.text = sideBody;
                if (decoyFooterText != null)
                {
                    decoyFooterText.text = footerTxt;
                    bool clk = footerTxt != null && footerTxt.Contains("CLK Media");
                    HealthFiles.PC.ClueHotspot hot = decoyFooterText.GetComponent<HealthFiles.PC.ClueHotspot>();
                    if (clk && hot == null) hot = HealthFiles.PC.ClueHotspot.Attach(decoyFooterText.gameObject, HealthFiles.PC.ClickoraClues.D1DecoyFooter);
                    if (hot != null) hot.enabled = clk;
                    decoyFooterText.raycastTarget = clk;
                }

                if (decoySandboxLabelText != null)
                {
                    decoySandboxLabelText.text = isDecoy
                        ? "<b>Something feels off?</b>  Report fake sites for bonus points."
                        : $"<b>Preview:</b>  <color=#67E8F9>{activeDecoyResult.displayUrl}</color>";
                }

                if (isFunny)
                {
                    decoyHeadlineText.text = funny.headline;
                    decoyBodyText.text = funny.body;
                }
                else if (isDecoy)
                {
                    decoyHeadlineText.text = activeDecoyResult.decoyHeadline;
                    decoyBodyText.text =
                        $"{activeDecoyResult.decoyBody}\n\n" +
                        "<b>Recommended Action:</b>\n" +
                        "•  Click the verification button below to apply the immediate account patch.\n" +
                        "•  Keep this browser window open until the download completes.";
                }
                else
                {
                    AuditFileDef[] previewSet = Case01AuditData.ActiveFiles;
                    AuditFileDef previewFile = (activeDecoyResult.targetFileIndex >= 0 && activeDecoyResult.targetFileIndex < previewSet.Length)
                        ? previewSet[activeDecoyResult.targetFileIndex]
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
                // Big centered incoming-call card (like Alex's call), not a corner notification
                supervisorWaitOverlay.SetActive(supWait);
                if (supWait && supervisorWaitText != null)
                {
                    int batchDone = sm.Phase == ShiftPhase.WaitingSupervisorCall1 ? 1 : 2;
                    supervisorWaitText.text =
                        "<size=19><b>Director Ferretti is calling</b></size>\n" +
                        $"Batch {batchDone} is done. That's my desk phone, I should answer it before the next websites.";
                }
                if (supWait && !lastSupWait) supervisorWaitOverlay.transform.SetAsLastSibling();
            }
            lastSupWait = supWait;

            bool failed = sm.Phase == ShiftPhase.ShiftFailed;
            if (shiftFailedOverlay != null)
            {
                shiftFailedOverlay.SetActive(failed);
                if (failed)
                {
                    shiftFailedReasonText.text = sm.FailReason;
                    shiftFailedStatsText.text =
                        $"Batch {sm.CurrentWave} of 3   ·   Websites done: {sm.FilesAuditedCount}/9";
                    retryWaveBtnText.text = $"Retry Batch {sm.CurrentWave}";
                }
            }

            bool done = sm.Phase == ShiftPhase.ShiftCompleted ||
                        (MissionManager.Instance != null && MissionManager.Instance.CurrentState > MissionState.Alex_InspectBlogAndPolicy);
            // Only while Alex's case is open: on Days 2-4 the "CALL ALEX" banner was stale.
            bool alexStillOpen = MissionManager.Instance == null || MissionManager.Instance.CurrentState < MissionState.Sofia_Ready;
            if (postAuditBanner != null) postAuditBanner.SetActive(done && !failed && !supWait && !sm.IsTrainingMode && alexStillOpen);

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
                if (viewMode == BrowserViewMode.TyposquatDecoy && activeDecoyResult != null)
                {
                    string h = HostOf(activeDecoyResult.displayUrl);
                    tabSiteLabel.text = $"<color=#{ColorUtility.ToHtmlStringRGB(FaviconColor(h))}>●</color>  {h}";
                }
                else if (sm != null && loadedCurrentAuditFile)
                {
                    string h = HostOf(sm.CurrentFile.domainDisplay);
                    tabSiteLabel.text = $"<color=#{ColorUtility.ToHtmlStringRGB(FaviconColor(h))}>●</color>  {sm.CurrentFile.siteHeader}";
                }
                else tabSiteLabel.text = "New Tab";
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
            else if (viewMode == BrowserViewMode.HostedPage && TryGetHostedUrl(out string hostedUrl, out bool hostedSsl))
            {
                url = hostedUrl;
                sslOk = hostedSsl;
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
            if (CurrentDay >= 2)
            {
                var (ticker, headline, body) = HealthFiles.PC.PcDayContent.News(CurrentDay);
                if (!string.IsNullOrEmpty(headline))
                {
                    newsTickerText.text = ticker;
                    newsHeadlineText.text = headline;
                    newsBodyText.text = body;
                    return;
                }
            }
            bool morningPreCall= Day1IntroController.Instance != null &&
                                  (Day1IntroController.Instance.IsWaitingForMorningNews ||
                                   (MissionManager.Instance != null && MissionManager.Instance.CurrentState <= MissionState.Prologue_SupervisorCall));
            if (morningPreCall)
            {
                newsTickerText.text = "BREAKING  •  Viral wellness app 'VitaPulse' surges past 2.1M downloads overnight across EU";
                newsHeadlineText.text = "New Viral Health App 'VitaPulse' Sparks Overnight Boom — And Privacy Rumors";
                newsBodyText.text =
                    "•  Overnight social media posts propelled VitaPulse to #1 on European app charts within 48 hours.\n" +
                    "•  Viral threads allege hidden data sales, while official FAQ cites Privacy Policy v4.2 (Oct 2026).\n" +
                    "•  European digital health regulators are reviewing public complaints as misinformation spreads rapidly.";
            }
            else if (wave == 1)
            {
                newsTickerText.text = "LIVE  •  VitaPulse crosses 2.1M European downloads as leaked v1.0 privacy rumors circulate online";
                newsHeadlineText.text = "VitaPulse Boom: Legitimate Wellness Tool or Outdated Leak Panic?";
                newsBodyText.text =
                    "The official VitaPulse FAQ shows policy v4.2 from October 2026.\n" +
                    "Some anonymous blogs are quoting an old 2022 policy.\n" +
                    "Search each ticket in HealthFind and check it against the Binder.";
            }
            else if (wave == 2)
            {
                newsTickerText.text = "LIVE  •  Viral reel @DrMiracleHealth hits 4.2M views + typosquat mirrors proliferate";
                newsHeadlineText.text = "Influencer Miracle Claims & Typosquat Clones Flood Health Feeds";
                newsBodyText.text =
                    "Hidden ads in reels and copycat download sites are spreading.\n" +
                    "New rules: watch for hidden ads, and click the padlock to check certificates.\n" +
                    "Only install Defender updates that match IT's email in DHIO Mail.";
            }
            else
            {
                newsTickerText.text = "BREAKING  •  Anonymous blog 'TruthHealthWatch' goes viral alleging VitaPulse sells all medical records";
                newsHeadlineText.text = "Viral Blog Sparks Mass Deletions — Final Wave 3 Audit Underway";
                newsBodyText.text =
                    "Look up every study code, and remember: sharing data isn't the same as selling records.\n" +
                    "If a virus locks your network, unplug the network cable at the back of the PC tower.";
            }
        }

        private void RefreshAuditWorkspace()
        {
            var sm = Case01ShiftManager.Instance;
            if (sm == null) return;
            AuditFileDef file = sm.CurrentFile;

            // 1. Update Top Shift Dossier Progress Strip (9 files across 3 waves + current checks + streak + strikes)
            RefreshDossierStrip(sm, file);

            // 2. Style Left Webpage dynamically per webTemplate!
            string tplKey = string.IsNullOrEmpty(file.webTemplate) ? "portal" : file.webTemplate.ToLowerInvariant();
            bool lightNav = tplKey == "portal" || tplKey == "social";
            Color mastCol = lightNav ? Color.white : GetTemplateColor(file.webTemplate);
            Color brandCol = lightNav ? GetTemplateColor(file.webTemplate) : Color.white;
            string host = HostOf(file.domainDisplay);
            if (webMastheadBg != null) webMastheadBg.GetComponent<Image>().color = mastCol;
            if (webMastheadIconText != null)
            {
                webMastheadIconText.text = string.IsNullOrEmpty(host) ? "?" : host.Substring(0, 1).ToUpperInvariant();
                webMastheadIconText.color = FaviconColor(host);
            }
            if (webMastheadBrandText != null)
            {
                webMastheadBrandText.text = file.siteHeader;
                webMastheadBrandText.color = brandCol;
            }
            if (webCategoryBadgeText != null)
            {
                webCategoryBadgeText.text = tplKey == "blog" ? "Home     Posts     Archive     About"
                    : tplKey == "social" ? "Feed     Explore     Reels     Profile"
                    : tplKey == "forum" ? "Topics     Latest     Members     Rules"
                    : tplKey == "brief" ? "Reports     Methods     Team     Contact"
                    : "Home     Health     News     Contact";
                webCategoryBadgeText.color = lightNav ? new Color(0.30f, 0.34f, 0.40f, 1f) : new Color(0.85f, 0.88f, 0.92f, 1f);
                webCategoryBadgeText.fontStyle = FontStyle.Normal;
            }
            if (webHeroImage != null)
            {
                Texture2D heroTex = SiteHeroTexture(file);
                webHeroImage.texture = heroTex;
                webHeroImage.color = heroTex != null ? Color.white : new Color(0.88f, 0.90f, 0.93f, 1f);
                if (webHeroImageFitter != null && heroTex != null) webHeroImageFitter.aspectRatio = (float)heroTex.width / Mathf.Max(1, heroTex.height);
                if (webHeroImageHolder != null) webHeroImageHolder.SetActive(heroTex != null);
            }
            if (webBreadcrumbText != null)
            {
                string section = tplKey == "blog" ? "Posts" : tplKey == "social" ? "@" + host : tplKey == "forum" ? "Topics" : tplKey == "brief" ? "Reports" : "Health";
                webBreadcrumbText.text = $"Home  ›  {section}";
            }

            ApplyTemplateHeroStyle(file);

            if (webHeroHeadlineText != null) webHeroHeadlineText.text = file.heroHeadline;
            if (webHeroSublineText != null) webHeroSublineText.text = file.heroSubline;
            if (webAuthorText != null) webAuthorText.text = $"Author: <b>{file.authorDisplay}</b>   •   <i>{file.disclosureBadge}</i>";

            // Interactive TLS/SSL Quick-Chip + WHOIS/Trial Info Strip
            if (webSslChipBg != null && webSslChipText != null)
            {
                bool sslChecked = sm.HasInspectedSsl(file.index);
                bool sslMatched = file.sslDiscrepancyId >= 0 && sm.HasMatchedDiscrepancy(file.sslDiscrepancyId);
                if (sslMatched)
                {
                    webSslChipBg.color = new Color(0.74f, 0.14f, 0.16f, 1f);
                    webSslChipText.text = "✕ BAD TLS LOGGED";
                    webSslChipText.color = Color.white;
                }
                else if (sslChecked && file.sslValid)
                {
                    webSslChipBg.color = new Color(0.08f, 0.45f, 0.32f, 1f);
                    webSslChipText.text = "✓ TLS 1.3 VALID";
                    webSslChipText.color = Color.white;
                }
                else if (sslChecked && !file.sslValid)
                {
                    webSslChipBg.color = new Color(0.84f, 0.24f, 0.16f, 1f);
                    webSslChipText.text = "⚠ BAD CERT · FLAG IT";
                    webSslChipText.color = Color.white;
                }
                else
                {
                    webSslChipBg.color = file.isSecureHttps
                        ? new Color(0.86f, 0.93f, 0.96f, 1f)
                        : new Color(0.99f, 0.90f, 0.88f, 1f);
                    webSslChipText.text = file.isSecureHttps ? "[TLS] Inspect Cert" : "[!] Unsecured HTTP · Check";
                    webSslChipText.color = file.isSecureHttps ? new Color(0.10f, 0.30f, 0.44f, 1f) : new Color(0.72f, 0.15f, 0.15f, 1f);
                }
            }

            if (webDisclosureText != null)
            {
                string trialTag = string.IsNullOrEmpty(file.clinicalTrialId)
                    ? ""
                    : $"\n<color=#631F2C><b>Trial: {file.clinicalTrialId}</b></color>";
                webDisclosureText.text = $"<b>WHOIS</b>\n{file.whoisAge}{trialTag}";
            }
            if (webSidebarTitleText != null && webSidebarNavText != null)
            {
                string tpl = string.IsNullOrEmpty(file.webTemplate) ? "portal" : file.webTemplate.ToLowerInvariant();
                if (tpl == "blog")
                {
                    webSidebarTitleText.text = "BLOG INFO";
                    webSidebarNavText.text = "•  <b>Latest Posts</b>\n•  Archive\n•  Community Tips\n•  About Author";
                }
                else if (tpl == "social" || tpl == "reel")
                {
                    webSidebarTitleText.text = "CREATOR INFO";
                    webSidebarNavText.text = "•  <b>Featured Reel</b>\n•  Comments\n•  Sponsor Info\n•  Profile Bio";
                }
                else if (tpl == "ad" || tpl == "promo" || tpl == "shop")
                {
                    webSidebarTitleText.text = "OFFER INFO";
                    webSidebarNavText.text = "•  <b>Product Page</b>\n•  Reviews\n•  Disclaimers\n•  Terms of Sale";
                }
                else if (tpl == "news")
                {
                    webSidebarTitleText.text = "NEWS DESK";
                    webSidebarNavText.text = "•  <b>Health Desk</b>\n•  EU Bulletins\n•  Fact Checks\n•  Corrections";
                }
                else if (tpl == "forum")
                {
                    webSidebarTitleText.text = "THREAD INFO";
                    webSidebarNavText.text = "•  <b>Pinned Post</b>\n•  Replies\n•  Community Rules\n•  Moderator Log";
                }
                else
                {
                    webSidebarTitleText.text = "SITE INFO";
                    webSidebarNavText.text = "•  Overview\n•  <b>Privacy FAQ</b>\n•  Data Rights\n•  EU Registry";
                }
            }
            if (webFooterText != null) webFooterText.text = file.engagementFooter;
            RefreshNovaSleepBanner(file);

            // 3. Update 4 Interactive Claim Cards with Dual-Outcome States (✓ VERIFIED / ✕ CAUGHT / SELECTED / LENS)
            for (int i = 0; i < leftFieldBtns.Length; i++)
            {
                if (i >= file.fields.Length)
                {
                    leftFieldBtns[i].gameObject.SetActive(false);
                    continue;
                }
                leftFieldBtns[i].gameObject.SetActive(true);
                AuditField f = file.fields[i];

                bool isCaught = f.discrepancyId >= 0 && sm.HasMatchedDiscrepancy(f.discrepancyId);
                bool isVerified = sm.HasVerifiedField(file.index, i);
                bool isSel = selectedLeftFieldIdx == i;
                bool lensHighlight = inspectMode && !isCaught && !isVerified && f.IsCheckable;
                bool isAdCatch = isCaught && IsAdDiscrepancy(f.discrepancyId);
                string proofLabel = sm.GetFieldProofLabel(file.index, i);

                if (isAdCatch)
                {
                    leftFieldBadges[i].text = "$ HIDDEN AD";
                    leftFieldBadgeBgs[i].color = new Color(0.80f, 0.56f, 0.06f, 1f);
                    leftFieldBgs[i].color = new Color(1f, 0.96f, 0.80f, 1f);
                    if (leftFieldAccentBars[i] != null) leftFieldAccentBars[i].color = new Color(0.92f, 0.66f, 0.10f, 1f);
                    if (leftFieldOutlines[i] != null) leftFieldOutlines[i].effectColor = new Color(0.90f, 0.66f, 0.12f, 0.95f);
                    if (leftFieldStatusGlyphs[i] != null)
                    {
                        leftFieldStatusGlyphs[i].text = "$";
                        leftFieldStatusGlyphs[i].color = new Color(0.80f, 0.56f, 0.06f, 1f);
                    }
                    if (leftFieldProofSublines[i] != null)
                    {
                        leftFieldProofSublines[i].gameObject.SetActive(true);
                        leftFieldProofSublines[i].color = new Color(0.55f, 0.38f, 0.02f, 1f);
                        leftFieldProofSublines[i].text = string.IsNullOrEmpty(proofLabel) ? "Hidden ad found" : $"Hidden ad found with <b>{proofLabel}</b>";
                    }
                }
                else if (isCaught)
                {
                    leftFieldBadges[i].text = "✕ CAUGHT";
                    leftFieldBadgeBgs[i].color = Case01Palette.AlertCrimson;
                    leftFieldBgs[i].color = new Color(0.98f, 0.91f, 0.91f, 1f);
                    if (leftFieldAccentBars[i] != null) leftFieldAccentBars[i].color = Case01Palette.AlertCrimson;
                    if (leftFieldOutlines[i] != null) leftFieldOutlines[i].effectColor = new Color(0.84f, 0.24f, 0.26f, 0.95f);
                    if (leftFieldStatusGlyphs[i] != null)
                    {
                        leftFieldStatusGlyphs[i].text = "✕";
                        leftFieldStatusGlyphs[i].color = Case01Palette.AlertCrimson;
                    }
                    if (leftFieldProofSublines[i] != null)
                    {
                        leftFieldProofSublines[i].gameObject.SetActive(true);
                        leftFieldProofSublines[i].color = new Color(0.68f, 0.12f, 0.15f, 1f);
                        leftFieldProofSublines[i].text = string.IsNullOrEmpty(proofLabel)
                            ? "✕ Contradiction logged"
                            : $"✕ Refuted by <b>{proofLabel}</b>";
                    }
                }
                else if (isVerified)
                {
                    leftFieldBadges[i].text = "✓ VERIFIED";
                    leftFieldBadgeBgs[i].color = Case01Palette.VerifiedPine;
                    leftFieldBgs[i].color = new Color(0.90f, 0.97f, 0.93f, 1f);
                    if (leftFieldAccentBars[i] != null) leftFieldAccentBars[i].color = new Color(0.08f, 0.62f, 0.42f, 1f);
                    if (leftFieldOutlines[i] != null) leftFieldOutlines[i].effectColor = new Color(0.14f, 0.62f, 0.44f, 0.95f);
                    if (leftFieldStatusGlyphs[i] != null)
                    {
                        leftFieldStatusGlyphs[i].text = "✓";
                        leftFieldStatusGlyphs[i].color = Case01Palette.VerifiedPine;
                    }
                    if (leftFieldProofSublines[i] != null)
                    {
                        leftFieldProofSublines[i].gameObject.SetActive(true);
                        leftFieldProofSublines[i].color = new Color(0.06f, 0.44f, 0.30f, 1f);
                        leftFieldProofSublines[i].text = string.IsNullOrEmpty(proofLabel)
                            ? "✓ Verified against official record"
                            : $"✓ Confirmed by <b>{proofLabel}</b>";
                    }
                }
                else if (isSel)
                {
                    Color selBlue = new Color(0.20f, 0.45f, 0.86f, 1f);
                    leftFieldBadges[i].text = f.badge;
                    leftFieldBadgeBgs[i].color = selBlue;
                    leftFieldBgs[i].color = new Color(0.91f, 0.95f, 1f, 1f);
                    if (leftFieldAccentBars[i] != null) leftFieldAccentBars[i].color = selBlue;
                    if (leftFieldOutlines[i] != null) leftFieldOutlines[i].effectColor = selBlue;
                    if (leftFieldStatusGlyphs[i] != null)
                    {
                        leftFieldStatusGlyphs[i].text = "●";
                        leftFieldStatusGlyphs[i].color = selBlue;
                    }
                    if (leftFieldProofSublines[i] != null)
                    {
                        leftFieldProofSublines[i].gameObject.SetActive(true);
                        leftFieldProofSublines[i].color = new Color(0.14f, 0.34f, 0.68f, 1f);
                        leftFieldProofSublines[i].text = "Selected. Now pick a record in the Binder.";
                    }
                }
                else
                {
                    leftFieldBadges[i].text = f.badge;
                    leftFieldBadgeBgs[i].color = f.IsCheckable
                        ? new Color(0.388f, 0.122f, 0.173f, 1f) // Warm Merlot Wine (#631F2C)
                        : new Color(0.46f, 0.41f, 0.40f, 1f);
                    leftFieldBgs[i].color = lensHighlight
                        ? new Color(0.99f, 0.97f, 0.89f, 1f)
                        : Case01Palette.WebSurface;
                    if (leftFieldAccentBars[i] != null)
                    {
                        leftFieldAccentBars[i].color = lensHighlight
                            ? Case01Palette.HighlightGold
                            : (f.IsCheckable ? new Color(0.72f, 0.52f, 0.52f, 1f) : new Color(0.82f, 0.78f, 0.75f, 1f));
                    }
                    if (leftFieldOutlines[i] != null)
                    {
                        leftFieldOutlines[i].effectColor = lensHighlight
                            ? new Color(0.86f, 0.64f, 0.16f, 0.95f)
                            : Case01Palette.WebBorder;
                    }
                    if (leftFieldStatusGlyphs[i] != null)
                    {
                        leftFieldStatusGlyphs[i].text = f.IsCheckable ? "○" : "·";
                        leftFieldStatusGlyphs[i].color = lensHighlight ? Case01Palette.WarningOchre : new Color(0.64f, 0.70f, 0.78f, 1f);
                    }
                    if (leftFieldProofSublines[i] != null)
                    {
                        if (selectedRefEntry != null && f.IsCheckable)
                        {
                            leftFieldProofSublines[i].gameObject.SetActive(true);
                            leftFieldProofSublines[i].color = new Color(0.16f, 0.42f, 0.72f, 1f);
                            leftFieldProofSublines[i].text = $"Click to compare against [{selectedRefEntry.badge}]";
                        }
                        else
                        {
                            leftFieldProofSublines[i].gameObject.SetActive(false);
                        }
                    }
                }

                leftFieldValues[i].text = f.value;
            }

            // 4. Update Bottom Dock Inspect Lens + Live Findings Summary + Hover Criteria Hint
            if (inspectToggleBg != null && inspectToggleText != null)
            {
                inspectToggleBg.color = inspectMode ? Case01Palette.HighlightGold : new Color(0.18f, 0.23f, 0.31f, 1f);
                inspectToggleText.color = inspectMode ? Case01Palette.InkPrimary : Case01Palette.TextLight;
                inspectToggleText.text = inspectMode ? "● LENS ON [Space]" : "○ LENS [Space]";
            }

            RefreshDockSummary(sm, file);
            RefreshReferenceBinder();
        }

        private void RefreshDossierStrip(Case01ShiftManager sm, AuditFileDef file)
        {
            int curIdx = sm.CurrentFileIndex;
            int waveMaxUnlockedIdx = sm.CurrentWave * 3 - 1;
            int visiblePills = sm.IsTrainingMode ? Day0TrainingData.Files.Length : dossierWavePills.Length;
            for (int i = 0; i < dossierWavePills.Length; i++)
            {
                if (dossierWavePills[i] == null) continue;
                bool pillVisible = i < visiblePills;
                if (dossierWavePills[i].gameObject.activeSelf != pillVisible) dossierWavePills[i].gameObject.SetActive(pillVisible);
                if (!pillVisible) continue;
                bool completed = i < sm.FilesAuditedCount;
                bool current = i == curIdx && sm.IsShiftRunning;
                bool unlocked = i <= waveMaxUnlockedIdx;

                if (completed)
                {
                    dossierWavePills[i].color = new Color(0.10f, 0.48f, 0.34f, 1f);
                    if (dossierWavePillTexts[i] != null)
                    {
                        dossierWavePillTexts[i].text = "✓";
                        dossierWavePillTexts[i].color = Color.white;
                    }
                }
                else if (current)
                {
                    dossierWavePills[i].color = Case01Palette.HighlightGold;
                    if (dossierWavePillTexts[i] != null)
                    {
                        dossierWavePillTexts[i].text = $"{i + 1:00}";
                        dossierWavePillTexts[i].color = Case01Palette.InkPrimary;
                    }
                }
                else if (unlocked)
                {
                    dossierWavePills[i].color = new Color(0.20f, 0.26f, 0.35f, 1f);
                    if (dossierWavePillTexts[i] != null)
                    {
                        dossierWavePillTexts[i].text = $"{i + 1:00}";
                        dossierWavePillTexts[i].color = Case01Palette.TextMuted;
                    }
                }
                else
                {
                    dossierWavePills[i].color = new Color(0.11f, 0.14f, 0.19f, 0.9f);
                    if (dossierWavePillTexts[i] != null)
                    {
                        dossierWavePillTexts[i].text = "·";
                        dossierWavePillTexts[i].color = new Color(0.42f, 0.48f, 0.56f, 1f);
                    }
                }
            }

            // Current file 4 claim slots
            for (int i = 0; i < checkSlotBgs.Length; i++)
            {
                if (checkSlotBgs[i] == null) continue;
                if (i >= file.fields.Length)
                {
                    checkSlotBgs[i].gameObject.SetActive(false);
                    continue;
                }
                checkSlotBgs[i].gameObject.SetActive(true);
                AuditField f = file.fields[i];
                bool caught = f.discrepancyId >= 0 && sm.HasMatchedDiscrepancy(f.discrepancyId);
                bool verified = sm.HasVerifiedField(file.index, i);

                if (caught)
                {
                    checkSlotBgs[i].color = Case01Palette.AlertCrimson;
                    checkSlotTexts[i].text = "✕";
                    checkSlotTexts[i].color = Color.white;
                }
                else if (verified)
                {
                    checkSlotBgs[i].color = Case01Palette.VerifiedPine;
                    checkSlotTexts[i].text = "✓";
                    checkSlotTexts[i].color = Color.white;
                }
                else if (f.IsCheckable)
                {
                    checkSlotBgs[i].color = new Color(0.20f, 0.27f, 0.36f, 1f);
                    checkSlotTexts[i].text = "○";
                    checkSlotTexts[i].color = Case01Palette.TextLight;
                }
                else
                {
                    checkSlotBgs[i].color = new Color(0.14f, 0.18f, 0.24f, 0.8f);
                    checkSlotTexts[i].text = "·";
                    checkSlotTexts[i].color = Case01Palette.TextMuted;
                }
            }

            if (checkProgressLabel != null)
            {
                int checkedNow = sm.CountCheckedForCurrentFile();
                int checkable = sm.CountCheckableForCurrentFile();
                if (sm.IsFullAuditReadyForCurrentFile())
                {
                    checkProgressLabel.color = Case01Palette.HighlightGold;
                    checkProgressLabel.text = $"★ FULL AUDIT ({checkedNow}/{checkable}) +2 DHLI";
                }
                else
                {
                    checkProgressLabel.color = Case01Palette.TextLight;
                    checkProgressLabel.text = $"CHECKS {checkedNow}/{checkable}";
                }
            }

            if (streakPillObj != null && streakPillText != null)
            {
                bool showStreak = sm.CleanAuditStreak >= 2;
                streakPillObj.SetActive(showStreak);
                if (showStreak) streakPillText.text = $"★ {sm.CleanAuditStreak}x STREAK";
            }

            for (int s = 0; s < strikeDots.Length; s++)
            {
                if (strikeDots[s] == null) continue;
                bool used = s < sm.Citations;
                strikeDots[s].color = used ? Case01Palette.MalwareRed : new Color(0.24f, 0.30f, 0.38f, 1f);
            }
        }

        private void ApplyTemplateHeroStyle(AuditFileDef file)
        {
            if (webHeroBg == null) return;
            switch (file.webTemplate)
            {
                case "portal":
                    webHeroBg.color = new Color(0.955f, 0.965f, 0.975f, 1f);
                    SetWebRibbon(true, new Color(0.24f, 0.29f, 0.34f, 1f), "◈  OFFICIAL DIRECTORY  ›  COMPLIANCE RECORD");
                    SetTemplateAside(false, Color.clear, "", "");
                    break;
                case "social":
                    webHeroBg.color = new Color(0.97f, 0.95f, 0.99f, 1f);
                    bool disclosed = (file.disclosureBadge ?? "").Contains("#PaidPartner");
                    SetWebRibbon(true,
                        disclosed ? new Color(0.11f, 0.45f, 0.36f, 1f) : new Color(0.31f, 0.15f, 0.44f, 1f),
                        disclosed ? "▶  HEALTHGRAM REEL  •  #PAIDPARTNER LABELED" : "▶  TRENDING HEALTHGRAM REEL  •  NO AD TAG");
                    SetTemplateAside(true, new Color(0.12f, 0.08f, 0.20f, 1f), "▶  0:30", disclosed ? "NURSE REVIEW" : "4.2M VIEWS");
                    break;
                case "blog":
                    webHeroBg.color = new Color(0.945f, 0.978f, 0.962f, 1f);
                    SetWebRibbon(true, new Color(0.12f, 0.42f, 0.33f, 1f), "✦  HEALTH BLOG  •  COMMUNITY EDITORIAL");
                    SetTemplateAside(false, Color.clear, "", "");
                    break;
                case "forum":
                    webHeroBg.color = new Color(0.985f, 0.965f, 0.935f, 1f);
                    bool isMirror = (file.categoryTag ?? "").Contains("MIRROR");
                    SetWebRibbon(true, new Color(0.55f, 0.32f, 0.11f, 1f),
                        isMirror ? "⚠  EXTERNAL FAST MIRROR  •  URGENT DOWNLOAD" : "★  HOT FORUM THREAD  •  COMMUNITY DISCUSSION");
                    SetTemplateAside(true, new Color(0.22f, 0.14f, 0.06f, 1f), isMirror ? "⬇ APK" : "▲ 19K", isMirror ? "MIRROR" : "UPVOTES");
                    break;
                default: // brief
                    webHeroBg.color = new Color(0.94f, 0.97f, 0.99f, 1f);
                    SetWebRibbon(true, new Color(0.12f, 0.32f, 0.48f, 1f), "✦  INDEPENDENT TECHNICAL BRIEF  •  PEER REVIEWED");
                    SetTemplateAside(false, Color.clear, "", "");
                    break;
            }
        }

        private void SetWebRibbon(bool show, Color bg, string text)
        {
            if (webRibbonObj != null) webRibbonObj.SetActive(show);
            if (webRibbonBg != null) webRibbonBg.color = bg;
            if (webRibbonText != null) webRibbonText.text = text;
        }

        private void SetTemplateAside(bool show, Color bg, string title, string sub)
        {
            if (webTemplateAsideObj != null) webTemplateAsideObj.SetActive(show);
            if (webTemplateAsideBg != null) webTemplateAsideBg.color = bg;
            if (webTemplateAsideTitle != null) webTemplateAsideTitle.text = title;
            if (webTemplateAsideSub != null) webTemplateAsideSub.text = sub;
        }

        private void RefreshNovaSleepBanner(AuditFileDef file)
        {
            if (novaSleepBannerObj == null) return;
            bool isAlexBlog = file != null && file.index == 8;
            novaSleepBannerObj.SetActive(isAlexBlog);
            if (!isAlexBlog) return;

            bool collected = EvidenceManager.Instance != null && EvidenceManager.Instance.HasEvidence("affiliate_link");
            if (novaSleepBannerBg != null)
            {
                novaSleepBannerBg.color = collected
                    ? new Color(0.86f, 0.97f, 0.90f, 1f)
                    : new Color(0.99f, 0.95f, 0.78f, 1f);
            }
            if (novaSleepBannerTitle != null)
            {
                novaSleepBannerTitle.text = collected
                    ? "<b><color=#15803D>✓ EVIDENCE COLLECTED (affiliate_link)</color></b>\nNovaSleep SAFE20 affiliate ad logged — Clickora Ad Network."
                    : "<b><color=#92400E>SPONSORED SIDEBAR AD  •  NOVASLEEP SLEEP DROPS</color></b>\n\"Worried about health apps? Use code <b>SAFE20</b> for 20% off — <i>Clickora Partner</i>\"";
            }
            if (novaSleepBannerBtnText != null)
            {
                novaSleepBannerBtnText.text = collected ? "✓ COLLECTED" : "+ COLLECT AD";
            }
            if (novaSleepBannerBtn != null)
            {
                novaSleepBannerBtn.interactable = !collected;
            }
        }

        private void OnNovaSleepBannerClicked()
        {
            bool added = MissionManager.Instance != null && MissionManager.Instance.CollectNovaSleepAffiliateBanner();
            var sm = Case01ShiftManager.Instance;
            if (sm != null) RefreshNovaSleepBanner(sm.CurrentFile);
            if (added)
            {
                Case01DesktopOS.Instance?.ShowOSToast(
                    "EVIDENCE SAVED",
                    "The NovaSleep ad on Alex's blog. Could be useful later.",
                    false,
                    null);
            }
        }

        private void RefreshDockSummary(Case01ShiftManager sm, AuditFileDef file)
        {
            if (findingsSummaryText != null)
            {
                int vCount = sm.CountVerifiedForCurrentFile();
                int cCount = sm.CountCaughtDiscrepanciesForCurrentFile();
                int checkable = sm.CountCheckableForCurrentFile();
                int rem = Mathf.Max(0, checkable - (vCount + cCount));
                int adCount = 0;
                foreach (AuditField af in file.fields)
                    if (af.discrepancyId >= 0 && sm.HasMatchedDiscrepancy(af.discrepancyId) && IsAdDiscrepancy(af.discrepancyId)) adCount++;
                int redCount = Mathf.Max(0, cCount - adCount);
                string bonusReady = sm.IsFullAuditReadyForCurrentFile()
                    ? "   <color=#F5CC5C><b>★ All checked</b></color>"
                    : "";
                findingsSummaryText.text =
                    $"<b>FINDINGS:</b>  <color=#4ADE80><b>✓ {vCount} verified</b></color>   ·   " +
                    $"<color=#F87171><b>✕ {redCount} false</b></color>   ·   " +
                    $"<color=#FBBF24><b>$ {adCount} ads</b></color>   ·   " +
                    $"<color=#94A3B8>○ {rem} unchecked</color>{bonusReady}";
            }

            if (verdictHintText != null)
            {
                verdictHintText.text = string.IsNullOrEmpty(hoveredVerdictHint)
                    ? "Click any claim + Binder doc to verify (✓) or refute (✕) — or hover a stamp for verdict rules"
                    : hoveredVerdictHint;
            }
        }

        private void SetVerdictHoverHint(string hint)
        {
            hoveredVerdictHint = hint ?? "";
            if (verdictHintText != null)
            {
                verdictHintText.text = string.IsNullOrEmpty(hoveredVerdictHint)
                    ? "Click any claim + Binder doc to verify (✓) or refute (✕) — or hover a stamp for verdict rules"
                    : hoveredVerdictHint;
            }
        }

        private static string GetTemplateIcon(string tpl)
        {
            switch (tpl)
            {
                case "portal": return "EU";
                case "social": return "▶";
                case "blog":   return "NW";
                case "forum":  return "FM";
                default:       return "DX";
            }
        }

        private static Color GetTemplateColor(string tpl)
        {
            switch (tpl)
            {
                case "portal": return new Color(0.18f, 0.22f, 0.26f, 1f); // Matte institutional charcoal-slate (distinct from UI burgundy)
                case "social": return new Color(0.23f, 0.12f, 0.34f, 1f); // Deeper matte plum-purple
                case "blog":   return new Color(0.11f, 0.37f, 0.29f, 1f); // Natural health-blog emerald green
                case "forum":  return new Color(0.48f, 0.27f, 0.10f, 1f); // Warm copper-amber community forum
                default:       return new Color(0.10f, 0.27f, 0.40f, 1f); // Academic / technical brief navy
            }
        }

        private void RefreshReferenceBinder()
        {
            if (refCardsParent == null) return;
            var sm = Case01ShiftManager.Instance;
            int wave = sm != null ? sm.CurrentWave : 1;
            AuditFileDef curFile = sm != null ? sm.CurrentFile : null;

            // Live Two-Way Linking Banner inside Right Binder
            if (binderLinkBannerBg != null && binderLinkBannerText != null)
            {
                if (selectedLeftFieldIdx >= 0 && curFile != null && selectedLeftFieldIdx < curFile.fields.Length)
                {
                    binderLinkBannerBg.color = new Color(0.95f, 0.78f, 0.32f, 1f);
                    binderLinkBannerText.color = Case01Palette.InkPrimary;
                    binderLinkBannerText.text = $"→ LINKING [{curFile.fields[selectedLeftFieldIdx].badge}]  →  Click matching official record below!";
                }
                else if (selectedRefEntry != null)
                {
                    binderLinkBannerBg.color = new Color(0.388f, 0.122f, 0.173f, 1f);
                    binderLinkBannerText.color = new Color(0.98f, 0.96f, 0.92f, 1f);
                    binderLinkBannerText.text = $"← [{selectedRefEntry.badge}] SELECTED  ←  Click a claim on the LEFT site!";
                }
                else
                {
                    binderLinkBannerBg.color = new Color(0.84f, 0.78f, 0.68f, 1f);
                    binderLinkBannerText.color = Case01Palette.InkSecondary;
                    binderLinkBannerText.text = "Select a claim on the LEFT or a record below to cross-check (Keys 1 · 2 · 3)";
                }
            }

            // Guided / Clear-Sight tab glow supports BOTH discrepancies AND positive verifications!
            bool showGuidedGlow = sm != null && (sm.ShowGuidedTabHints || sm.IsClearSightActive) && selectedLeftFieldIdx >= 0 && curFile != null && selectedLeftFieldIdx < curFile.fields.Length;
            int targetDiscrepancyId = showGuidedGlow ? curFile.fields[selectedLeftFieldIdx].discrepancyId : -1;
            int targetVerificationId = showGuidedGlow ? curFile.fields[selectedLeftFieldIdx].verificationId : -1;

            for (int t = 0; t < 3; t++)
            {
                bool active = (int)activeRefTab == t;
                bool hasGuidedMatch = false;
                if (targetDiscrepancyId >= 0 || targetVerificationId >= 0)
                {
                    foreach (var entry in Case01AuditData.ActiveReferenceEntries)
                    {
                        if ((int)entry.tab != t || entry.minWaveUnlocked > wave) continue;
                        bool dHit = targetDiscrepancyId >= 0 && Array.IndexOf(entry.matchingDiscrepancyIds, targetDiscrepancyId) >= 0;
                        bool vHit = targetVerificationId >= 0 && Array.IndexOf(entry.confirmingVerificationIds, targetVerificationId) >= 0;
                        if (dHit || vHit) { hasGuidedMatch = true; break; }
                    }
                }

                refTabBgs[t].color = active
                    ? new Color(0.388f, 0.122f, 0.173f, 1f) // Active tab: Warm Merlot Wine (#631F2C)
                    : (hasGuidedMatch ? new Color(0.95f, 0.80f, 0.42f, 0.96f) : new Color(0.84f, 0.78f, 0.69f, 1f));
                refTabTexts[t].color = active
                    ? new Color(0.98f, 0.96f, 0.92f, 1f)
                    : (hasGuidedMatch ? Case01Palette.InkPrimary : new Color(0.26f, 0.18f, 0.20f, 1f));
            }

            if (sm != null && sm.IsTrainingMode)
            {
                for (int t = 0; t < 3; t++) refTabTexts[t].text = Day0TrainingData.BinderTabLabels[t];
            }
            else
            {
                refTabTexts[0].text = wave >= 2 ? $"[1] RULES (1-{wave * 2})" : "[1] RULES (1-2)";
                refTabTexts[1].text = "[2] POLICY v4.2";
                refTabTexts[2].text = "[3] EU & SSL DB";
            }

            for (int i = refCardsParent.childCount - 1; i >= 0; i--) Destroy(refCardsParent.GetChild(i).gameObject);
            refCardBtns.Clear();
            visibleRefEntries.Clear();

            foreach (RefEntryDef entry in Case01AuditData.ActiveReferenceEntries)
            {
                if (entry.tab != activeRefTab || entry.minWaveUnlocked > wave) continue;

                int visIdx = visibleRefEntries.Count;
                visibleRefEntries.Add(entry);

                // Check whether THIS official card has already refuted or confirmed a claim on the CURRENT file!
                bool refutedOnCurrent = false;
                bool confirmedOnCurrent = false;
                if (sm != null && curFile != null)
                {
                    for (int fi = 0; fi < curFile.fields.Length; fi++)
                    {
                        AuditField af = curFile.fields[fi];
                        if (af.discrepancyId >= 0 && sm.HasMatchedDiscrepancy(af.discrepancyId) &&
                            Array.IndexOf(entry.matchingDiscrepancyIds, af.discrepancyId) >= 0)
                        {
                            refutedOnCurrent = true;
                        }
                        if (af.verificationId >= 0 && sm.HasVerifiedField(curFile.index, fi) &&
                            Array.IndexOf(entry.confirmingVerificationIds, af.verificationId) >= 0)
                        {
                            confirmedOnCurrent = true;
                        }
                    }
                }
                bool isSelectedAnchor = selectedRefEntry == entry;

                GameObject card = new GameObject($"RefCard_{visIdx}");
                card.transform.SetParent(refCardsParent, false);
                card.AddComponent<RectTransform>();
                LayoutElement cardLe = card.AddComponent<LayoutElement>();
                cardLe.minHeight = 108f; cardLe.preferredHeight = 114f; cardLe.flexibleHeight = 0f;

                Image bg = card.AddComponent<Image>();
                bg.sprite = roundedSprite; bg.type = Image.Type.Sliced;
                if (isSelectedAnchor) bg.color = new Color(1f, 0.94f, 0.74f, 0.99f);
                else if (refutedOnCurrent) bg.color = new Color(0.99f, 0.91f, 0.91f, 0.98f);
                else if (confirmedOnCurrent) bg.color = new Color(0.89f, 0.97f, 0.92f, 0.98f);
                else bg.color = new Color(0.985f, 0.968f, 0.935f, 0.99f);

                Outline ol = card.AddComponent<Outline>();
                if (isSelectedAnchor) ol.effectColor = Case01Palette.WarningOchre;
                else if (refutedOnCurrent) ol.effectColor = Case01Palette.AlertCrimson;
                else if (confirmedOnCurrent) ol.effectColor = Case01Palette.VerifiedPine;
                else ol.effectColor = Case01Palette.PaperLine;
                ol.effectDistance = isSelectedAnchor ? new Vector2(2.4f, -2.4f) : new Vector2(1.5f, -1.5f);

                Button btn = card.AddComponent<Button>();
                btn.targetGraphic = bg;
                btn.onClick.AddListener(() => OnRefCardClicked(visIdx));
                card.AddComponent<UIHoverFX>().Configure(1.012f);

                VerticalLayoutGroup vLay = card.AddComponent<VerticalLayoutGroup>();
                vLay.padding = new RectOffset(12, 12, 8, 8); vLay.spacing = 4;
                vLay.childControlWidth = true; vLay.childForceExpandWidth = true;
                vLay.childControlHeight = false; vLay.childForceExpandHeight = false;

                string statusTag = "";
                if (isSelectedAnchor) statusTag = "  <color=#B45309>[LINKING...]</color>";
                else if (refutedOnCurrent && confirmedOnCurrent) statusTag = "  <color=#1B6B4D>[✓/✕ USED]</color>";
                else if (refutedOnCurrent) statusTag = "  <color=#B82028>[✕ CITED]</color>";
                else if (confirmedOnCurrent) statusTag = "  <color=#1B6B4D>[✓ CONFIRMED]</color>";
                string newBadge = (entry.minWaveUnlocked == wave && wave >= 2) ? "  <color=#B82028>[NEW]</color>" : "";

                Text badgeTxt = MakeText(card.transform, "Badge", $"<b>{entry.badge}</b>{newBadge}{statusTag}", 13, new Color(0.388f, 0.122f, 0.173f, 1f), TextAnchor.MiddleLeft, true);
                badgeTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 22f);

                Text bodyTxt = MakeText(card.transform, "Body", entry.text, 15, new Color(0.11f, 0.08f, 0.09f, 1f), TextAnchor.UpperLeft, false);
                bodyTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 68f);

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
                bool preShiftNow = IsPreShift(sm);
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
                        "Open the ticket's real website from the results below. Watch out for copycat addresses.",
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

            BuildHostedTabStrip(tabStrip.transform);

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
            AddBookmarkChip(bmBar, "▪  HealthWire Daily", 156f, () => NavigateTo(BrowserViewMode.NewsFeed));
            AddBookmarkChip(bmBar, "▸  VitaPulse Search", 152f, () => RunSearch("vitapulse"));
            AddBookmarkChip(bmBar, "▤  Policy v4.2 PDF",  148f, () => Case01DesktopOS.Instance?.OpenApp("policy"));
            AddBookmarkChip(bmBar, "◈  DHIO Defender",    140f, () => Case01DesktopOS.Instance?.OpenApp("defender"));
            CaptureDay1Bookmarks(bmBar);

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
            BuildHostedViewport(viewport);
            // Global shift overlayslive directly on BrowserViewport so they are NEVER hidden behind other tabs!
            BuildPostAuditBanner(viewport);
            BuildSupervisorWaitOverlay(viewport);
            BuildShiftFailedOverlay(viewport);
            BuildSslPopover(viewport);

            // Thin page-loading bar along the top of the viewport (plays on every navigation)
            RectTransform lb = MakePanel(viewport, "PageLoadingBar", new Color(0.23f, 0.51f, 0.96f, 1f), false, false);
            lb.anchorMin = new Vector2(0f, 1f); lb.anchorMax = new Vector2(0f, 1f); lb.pivot = new Vector2(0f, 1f);
            lb.sizeDelta = new Vector2(0f, 3f); lb.anchoredPosition = Vector2.zero;
            pageLoadingBar = lb;
            pageLoadingBar.gameObject.SetActive(false);
        }

        private RectTransform pageLoadingBar;
        private Coroutine pageLoadingRoutine;

        private void PlayPageLoading()
        {
            if (pageLoadingBar == null || !isActiveAndEnabled) return;
            if (pageLoadingRoutine != null) StopCoroutine(pageLoadingRoutine);
            pageLoadingRoutine = StartCoroutine(PageLoadingRoutine());
        }

        private System.Collections.IEnumerator PageLoadingRoutine()
        {
            RectTransform parentRt = pageLoadingBar.parent as RectTransform;
            float width = parentRt != null ? parentRt.rect.width : 1200f;
            pageLoadingBar.gameObject.SetActive(true);
            pageLoadingBar.SetAsLastSibling();
            Image img = pageLoadingBar.GetComponent<Image>();
            float t = 0f;
            while (t < 0.45f)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / 0.45f);
                pageLoadingBar.sizeDelta = new Vector2(width * (1f - Mathf.Pow(1f - u, 3f)), 3f);
                if (img != null) img.color = new Color(0.23f, 0.51f, 0.96f, 1f);
                yield return null;
            }
            t = 0f;
            while (t < 0.2f)
            {
                t += Time.unscaledDeltaTime;
                if (img != null) img.color = new Color(0.23f, 0.51f, 0.96f, 1f - t / 0.2f);
                yield return null;
            }
            pageLoadingBar.gameObject.SetActive(false);
            pageLoadingRoutine = null;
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

            sslInspectCertBtn = MakeButton(row.transform, "InspectSsl", "Flag Fake Certificate", Case01Palette.WarningOchre, Color.white, 14, OnInspectSslCertClicked);
            sslFlagTypoBtn = MakeButton(row.transform, "FlagTypoSsl", "Report Fake Site", Case01Palette.VerifiedPine, Color.white, 14, OnFlagTyposquatClicked);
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
            // Clean white search engine start page (centered logo + pill search bar, compact header once you search)
            RectTransform page = MakePanel(parent, "SearchHomePage", Color.white, true, true);
            SetFill(page, 0f, 0f);
            VerticalLayoutGroup v = page.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(86, 86, 14, 10); v.spacing = 10;
            v.childControlWidth = true; v.childForceExpandWidth = true;
            v.childControlHeight = true; v.childForceExpandHeight = false;

            // Active ticket strip (slim)
            RectTransform ticketCard = MakePanel(page, "TicketBanner", new Color(0.93f, 0.96f, 1f, 1f), false, true);
            LayoutElement tcLe = ticketCard.gameObject.AddComponent<LayoutElement>();
            tcLe.preferredHeight = 38f; tcLe.minHeight = 34f; tcLe.flexibleHeight = 0f;
            Outline tOl = ticketCard.gameObject.AddComponent<Outline>();
            tOl.effectColor = new Color(0.74f, 0.84f, 0.97f, 1f); tOl.effectDistance = new Vector2(1f, -1f);
            searchTicketPromptText = MakeText(ticketCard, "TickTxt", "", 14, new Color(0.08f, 0.16f, 0.28f, 1f), TextAnchor.MiddleLeft, false);
            SetFill(searchTicketPromptText.GetComponent<RectTransform>(), 16f, 3f);

            // Logo (big + centered on the start page, small + left on results)
            searchBrandText = MakeText(page, "Brand",
                "<color=#2563EB>H</color><color=#DC2626>e</color><color=#F59E0B>a</color><color=#2563EB>l</color><color=#059669>t</color><color=#DC2626>h</color><color=#2563EB>Find</color>",
                58, Case01Palette.WebInk, TextAnchor.MiddleCenter, true);
            searchBrandLe = searchBrandText.gameObject.AddComponent<LayoutElement>();
            searchBrandLe.preferredHeight = 78f; searchBrandLe.minHeight = 40f; searchBrandLe.flexibleHeight = 0f;

            searchTaglineText = MakeText(page, "Tagline", "Public health search for Europe", 14, new Color(0.40f, 0.45f, 0.53f, 1f), TextAnchor.MiddleCenter, false);
            LayoutElement tgLe = searchTaglineText.gameObject.AddComponent<LayoutElement>();
            tgLe.preferredHeight = 20f; tgLe.minHeight = 18f; tgLe.flexibleHeight = 0f;

            GameObject searchRow = new GameObject("SearchBarRow");
            searchRow.transform.SetParent(page, false);
            searchRow.AddComponent<RectTransform>();
            LayoutElement srLe = searchRow.AddComponent<LayoutElement>();
            srLe.preferredHeight = 48f; srLe.minHeight = 44f; srLe.flexibleHeight = 0f;
            HorizontalLayoutGroup sLay = searchRow.AddComponent<HorizontalLayoutGroup>();
            sLay.spacing = 10; sLay.childControlWidth = true; sLay.childForceExpandWidth = false; sLay.childControlHeight = true; sLay.childForceExpandHeight = true;
            searchRowLayout = sLay;

            RectTransform inpRt = MakePanel(searchRow.transform, "InputBg", Case01Palette.WebWhite, true, true);
            LayoutElement inpLe = inpRt.gameObject.AddComponent<LayoutElement>();
            inpLe.minWidth = 200f; inpLe.preferredWidth = 0f; inpLe.flexibleWidth = 1f;
            Outline iOl = inpRt.gameObject.AddComponent<Outline>();
            iOl.effectColor = new Color(0.80f, 0.84f, 0.90f, 1f); iOl.effectDistance = new Vector2(1.5f, -1.5f);
            Shadow iSh = inpRt.gameObject.AddComponent<Shadow>();
            iSh.effectColor = new Color(0f, 0f, 0f, 0.10f); iSh.effectDistance = new Vector2(0f, -3f);
            Image searchGlass = Case01IconLibrary.AttachIcon(inpRt, "search", 20f, new Color(0.50f, 0.55f, 0.62f));
            if (searchGlass != null)
            {
                RectTransform sgRt = searchGlass.rectTransform;
                sgRt.anchorMin = new Vector2(0f, 0.5f); sgRt.anchorMax = new Vector2(0f, 0.5f); sgRt.pivot = new Vector2(0f, 0.5f);
                sgRt.anchoredPosition = new Vector2(16f, 0f);
                searchGlass.raycastTarget = false;
            }

            searchInputField = inpRt.gameObject.AddComponent<InputField>();
            Text inpTxt = MakeText(inpRt, "Text", "", 17, Case01Palette.WebInk, TextAnchor.MiddleLeft, false);
            inpTxt.supportRichText = false;
            SetFill(inpTxt.GetComponent<RectTransform>(), 48f, 4f);
            Text phTxt = MakeText(inpRt, "Placeholder", "Search health topics, websites or people", 15, new Color(0.50f, 0.55f, 0.62f, 1f), TextAnchor.MiddleLeft, false);
            SetFill(phTxt.GetComponent<RectTransform>(), 48f, 4f);
            searchInputField.textComponent = inpTxt;
            searchInputField.placeholder = phTxt;
            searchInputField.caretColor = Case01Palette.WebBlue;
            searchInputField.onValueChanged.AddListener(OnSearchInputChanged);
            searchInputField.onEndEdit.AddListener(val => { if (!string.IsNullOrEmpty(val)) RunSearch(val); });

            Button searchGoBtn = MakeButton(searchRow.transform, "SearchGo", "Search", Case01Palette.WebBlue, Color.white, 16, () => RunSearch(searchInputField.text));
            LayoutElement sgLe = searchGoBtn.gameObject.AddComponent<LayoutElement>();
            sgLe.minWidth = 130f; sgLe.preferredWidth = 130f; sgLe.flexibleWidth = 0f;

            // Quick-search chips
            GameObject autoBox = new GameObject("AutocompleteChips");
            autoBox.transform.SetParent(page, false);
            autoBox.AddComponent<RectTransform>();
            LayoutElement abLe = autoBox.AddComponent<LayoutElement>();
            abLe.preferredHeight = 34f; abLe.minHeight = 32f; abLe.flexibleHeight = 0f;
            HorizontalLayoutGroup aLay = autoBox.AddComponent<HorizontalLayoutGroup>();
            aLay.spacing = 8; aLay.childControlWidth = true; aLay.childForceExpandWidth = true; aLay.childControlHeight = true; aLay.childForceExpandHeight = true;
            autocompleteParent = autoBox.transform;
            searchChipsLayout = aLay;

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

            searchFooterText = MakeText(page, "Footer", "Privacy     Terms     About HealthFind     EU Public Health Network", 12, new Color(0.50f, 0.55f, 0.62f, 1f), TextAnchor.MiddleCenter, false);
            LayoutElement ftLe = searchFooterText.gameObject.AddComponent<LayoutElement>();
            ftLe.preferredHeight = 22f; ftLe.minHeight = 20f; ftLe.flexibleHeight = 0f;

            searchHomeObj = page.gameObject;
        }

        private RawImage webHeroImage;
        private AspectRatioFitter webHeroImageFitter;
        private GameObject webHeroImageHolder;
        private Text webBreadcrumbText;
        private readonly Dictionary<string, Texture2D> siteHeroCache = new Dictionary<string, Texture2D>();

        /// <summary>Hero picture for a site: Resources/Sites/site_t{n} (Day 0 practice) or site_f{n} (Day 1 files).</summary>
        private Texture2D SiteHeroTexture(AuditFileDef file)
        {
            if (file == null) return null;
            bool training = System.Array.IndexOf(Day0TrainingData.Files, file) >= 0;
            string key = (training ? "Sites/site_t" : "Sites/site_f") + file.index;
            if (!siteHeroCache.TryGetValue(key, out Texture2D tex))
            {
                tex = Resources.Load<Texture2D>(key);
                siteHeroCache[key] = tex;
            }
            return tex;
        }

        private Text searchBrandText;
        private LayoutElement searchBrandLe;
        private Text searchTaglineText;
        private Text searchFooterText;
        private HorizontalLayoutGroup searchRowLayout;
        private HorizontalLayoutGroup searchChipsLayout;
        private bool? searchLayoutIsHome;

        /// <summary>Start page: big centered logo and a narrower search bar. Results: compact logo on the left, full-width bar.</summary>
        private void ApplySearchLayout(bool home)
        {
            if (searchLayoutIsHome == home) return;
            searchLayoutIsHome = home;
            if (searchBrandText != null)
            {
                searchBrandText.fontSize = home ? 58 : 30;
                searchBrandText.alignment = home ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            }
            if (searchBrandLe != null) searchBrandLe.preferredHeight = home ? 78f : 40f;
            if (searchTaglineText != null) searchTaglineText.gameObject.SetActive(home);
            if (searchFooterText != null) searchFooterText.gameObject.SetActive(home);
            int pad = home ? 170 : 0;
            if (searchRowLayout != null) searchRowLayout.padding = new RectOffset(pad, pad, 0, 0);
            if (searchChipsLayout != null) searchChipsLayout.padding = new RectOffset(pad, pad, 0, 0);
            if (autocompleteParent != null && !home) autocompleteParent.gameObject.SetActive(false);
        }

        private static string HostOf(string url)
        {
            string u = url ?? "";
            int p = u.IndexOf("://");
            if (p >= 0) u = u.Substring(p + 3);
            int slash = u.IndexOf('/');
            string host = slash >= 0 ? u.Substring(0, slash) : u;
            if (host.StartsWith("www.")) host = host.Substring(4);
            return host;
        }

        private static string BreadcrumbOf(string url)
        {
            string u = url ?? "";
            int p = u.IndexOf("://");
            if (p >= 0) u = u.Substring(p + 3);
            return u.TrimEnd('/').Replace("/", "  ›  ");
        }

        private static Color FaviconColor(string host)
        {
            int h = 0;
            foreach (char c in host ?? "") h = h * 31 + c;
            Color[] palette =
            {
                new Color(0.15f, 0.39f, 0.92f), new Color(0.02f, 0.59f, 0.41f), new Color(0.86f, 0.15f, 0.15f),
                new Color(0.96f, 0.62f, 0.04f), new Color(0.49f, 0.23f, 0.93f), new Color(0.06f, 0.46f, 0.43f)
            };
            return palette[Mathf.Abs(h) % palette.Length];
        }

        /// <summary>Small round "favicon" with the site's first letter.</summary>
        private RectTransform MakeFavicon(Transform parent, string host, float size)
        {
            RectTransform fav = MakePanel(parent, "Favicon", FaviconColor(host), false, true);
            fav.sizeDelta = new Vector2(size, size);
            LayoutElement le = fav.gameObject.AddComponent<LayoutElement>();
            le.minWidth = size; le.preferredWidth = size; le.flexibleWidth = 0f;
            le.minHeight = size; le.preferredHeight = size;
            string letter = string.IsNullOrEmpty(host) ? "?" : host.Substring(0, 1).ToUpperInvariant();
            Text t = MakeText(fav, "L", letter, Mathf.RoundToInt(size * 0.55f), Color.white, TextAnchor.MiddleCenter, true);
            SetFill(t.GetComponent<RectTransform>(), 0f, 0f);
            return fav;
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

            Button flagBtn = MakeButton(sandboxBar, "FlagTypo", "REPORT THIS FAKE SITE", Case01Palette.VerifiedPine, Color.white, 14, OnFlagTyposquatClicked);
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

            Button goSearch = MakeButton(actRow.transform, "GoSearchBtn", "Investigate on HealthFind  →", Case01Palette.WebBlue, Color.white, 15, () => RunSearch("vitapulse"));
            goSearch.GetComponent<RectTransform>().sizeDelta = new Vector2(290f, 46f);

            Button goPolicy = MakeButton(actRow.transform, "GoPolicyBtn", "Read Privacy Policy v4.2", new Color(0.14f, 0.42f, 0.36f, 1f), Color.white, 15, () => Case01DesktopOS.Instance?.OpenApp("policy"));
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
            AddNewsSidebarLink(mostCard, "2.  Viral influencer claims & hidden promo codes under review", () => RunSearch("drmirko leaks vitapulse"));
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
            tLay.padding = new RectOffset(10, 10, 6, 6); tLay.spacing = 6;
            tLay.childControlWidth = true; tLay.childForceExpandWidth = true;
            tLay.childControlHeight = true; tLay.childForceExpandHeight = false;

            BuildShiftDossierStrip(tab.transform);

            RectTransform body = MakePanel(tab.transform, "AuditBody", new Color(0.08f, 0.11f, 0.16f, 0.96f), false, true);
            LayoutElement bodyLe = body.gameObject.AddComponent<LayoutElement>();
            bodyLe.flexibleHeight = 1f; bodyLe.minHeight = 250f; bodyLe.preferredHeight = 0f;
            workspaceBodyRect = body;

            BuildAuditDesk(body);

            BuildBottomControlDock(tab.transform);
            BuildCitationSlip(tab.transform);

            auditTabObj = tab;
        }

        private void BuildShiftDossierStrip(Transform parent)
        {
            RectTransform strip = MakePanel(parent, "ShiftDossierStrip", new Color(0.09f, 0.13f, 0.19f, 0.98f), false, true);
            LayoutElement stripLe = strip.gameObject.AddComponent<LayoutElement>();
            stripLe.preferredHeight = 36f; stripLe.minHeight = 34f; stripLe.flexibleHeight = 0f;
            Outline ol = strip.gameObject.AddComponent<Outline>();
            ol.effectColor = Case01Palette.GlassBorder; ol.effectDistance = new Vector2(1f, -1f);

            HorizontalLayoutGroup hLay = strip.gameObject.AddComponent<HorizontalLayoutGroup>();
            hLay.padding = new RectOffset(12, 12, 5, 5); hLay.spacing = 8;
            hLay.childAlignment = TextAnchor.MiddleLeft;
            hLay.childControlWidth = true; hLay.childForceExpandWidth = false;
            hLay.childControlHeight = true; hLay.childForceExpandHeight = true;

            Text queueLbl = MakeText(strip, "QueueLbl", "SHIFT QUEUE", 11, Case01Palette.TextMuted, TextAnchor.MiddleLeft, true);
            LayoutElement qlLe = queueLbl.gameObject.AddComponent<LayoutElement>();
            qlLe.minWidth = 82f; qlLe.preferredWidth = 82f; qlLe.flexibleWidth = 0f;

            // 9 mini dossier pills grouped across 3 waves
            for (int i = 0; i < 9; i++)
            {
                if (i == 3 || i == 6)
                {
                    RectTransform sep = MakePanel(strip, "WaveSep_" + i, new Color(0.32f, 0.40f, 0.52f, 0.5f), false, false);
                    LayoutElement sepLe = sep.gameObject.AddComponent<LayoutElement>();
                    sepLe.minWidth = 2f; sepLe.preferredWidth = 2f; sepLe.flexibleWidth = 0f;
                }
                RectTransform pill = MakePanel(strip, "DossierPill_" + i, new Color(0.18f, 0.24f, 0.32f, 1f), false, true);
                LayoutElement pLe = pill.gameObject.AddComponent<LayoutElement>();
                pLe.minWidth = 28f; pLe.preferredWidth = 28f; pLe.flexibleWidth = 0f;
                Text pTxt = MakeText(pill, "Txt", $"{i + 1:00}", 11, Case01Palette.TextMuted, TextAnchor.MiddleCenter, true);
                SetFill(pTxt.GetComponent<RectTransform>(), 0f, 0f);
                dossierWavePills[i] = pill.GetComponent<Image>();
                dossierWavePillTexts[i] = pTxt;
            }

            // Flexible spacer
            GameObject sp1 = new GameObject("Spacer1");
            sp1.transform.SetParent(strip, false);
            sp1.AddComponent<RectTransform>();
            sp1.AddComponent<LayoutElement>().flexibleWidth = 1f;

            // Current file 4 claim verification slots + live bonus indicator
            checkProgressLabel = MakeText(strip, "CheckProg", "CHECKS 0/4", 12, Case01Palette.TextLight, TextAnchor.MiddleRight, true);
            LayoutElement cpLe = checkProgressLabel.gameObject.AddComponent<LayoutElement>();
            cpLe.minWidth = 190f; cpLe.preferredWidth = 210f; cpLe.flexibleWidth = 0f;

            for (int c = 0; c < 4; c++)
            {
                RectTransform slot = MakePanel(strip, "CheckSlot_" + c, new Color(0.20f, 0.27f, 0.36f, 1f), false, true);
                LayoutElement sLe = slot.gameObject.AddComponent<LayoutElement>();
                sLe.minWidth = 24f; sLe.preferredWidth = 24f; sLe.flexibleWidth = 0f;
                Text sTxt = MakeText(slot, "Glyph", "○", 13, Case01Palette.TextLight, TextAnchor.MiddleCenter, true);
                SetFill(sTxt.GetComponent<RectTransform>(), 0f, 0f);
                checkSlotBgs[c] = slot.GetComponent<Image>();
                checkSlotTexts[c] = sTxt;
            }

            // Clean Streak Pill (auto-shown at >= 2x streak)
            RectTransform streakPill = MakePanel(strip, "StreakPill", new Color(0.56f, 0.30f, 0.06f, 1f), false, true);
            LayoutElement stLe = streakPill.gameObject.AddComponent<LayoutElement>();
            stLe.minWidth = 104f; stLe.preferredWidth = 104f; stLe.flexibleWidth = 0f;
            streakPillText = MakeText(streakPill, "Txt", "★ 2x STREAK", 11, Case01Palette.HighlightGold, TextAnchor.MiddleCenter, true);
            SetFill(streakPillText.GetComponent<RectTransform>(), 4f, 0f);
            streakPillObj = streakPill.gameObject;
            streakPillObj.SetActive(false);

            // Citation Strike Dots
            Text strikeLbl = MakeText(strip, "StrikeLbl", "STRIKES", 11, Case01Palette.TextMuted, TextAnchor.MiddleRight, true);
            LayoutElement slLe = strikeLbl.gameObject.AddComponent<LayoutElement>();
            slLe.minWidth = 56f; slLe.preferredWidth = 56f; slLe.flexibleWidth = 0f;

            for (int s = 0; s < 3; s++)
            {
                RectTransform dot = MakePanel(strip, "StrikeDot_" + s, new Color(0.24f, 0.30f, 0.38f, 1f), false, true);
                LayoutElement dLe = dot.gameObject.AddComponent<LayoutElement>();
                dLe.minWidth = 16f; dLe.preferredWidth = 16f; dLe.flexibleWidth = 0f;
                strikeDots[s] = dot.GetComponent<Image>();
            }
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

            Button browseBtn = MakeButton(btnRow.transform, "PreBrowse", "Open HealthFind Search  →", Case01Palette.WebBlue, Color.white, 15, () => NavigateTo(BrowserViewMode.SearchHome));
            browseBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(280f, 50f);

            Button backBtn = MakeButton(btnRow.transform, "PreBack", "Step Back to Office Desk", Case01Palette.VerifiedPine, Color.white, 15, () => CloseToOffice(true));
            backBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(260f, 50f);
            preShiftView = pre.gameObject;
        }

        private void BuildAuditDesk(Transform parent)
        {
            GameObject view = new GameObject("AuditView");
            view.transform.SetParent(parent, false);
            SetFill(view.AddComponent<RectTransform>(), 8f, 6f);

            GameObject cols = new GameObject("SplitCols");
            cols.transform.SetParent(view.transform, false);
            SetFill(cols.AddComponent<RectTransform>(), 0f, 0f);
            HorizontalLayoutGroup hLay = cols.AddComponent<HorizontalLayoutGroup>();
            hLay.spacing = 14;
            hLay.childControlWidth = true; hLay.childForceExpandWidth = false;
            hLay.childControlHeight = true; hLay.childForceExpandHeight = true;

            // LEFT (~60%): Template-Aware Realistic Live Webpage Viewport
            RectTransform leftSite = MakePanel(cols.transform, "LeftWebpage", Case01Palette.WebWhite, true, true);
            leftWebpageRect = leftSite;
            LayoutElement lsLe = leftSite.gameObject.AddComponent<LayoutElement>();
            lsLe.minWidth = 0f; lsLe.preferredWidth = 0f; lsLe.flexibleWidth = 0.60f;
            Outline lOut = leftSite.gameObject.AddComponent<Outline>();
            lOut.effectColor = Case01Palette.WebBorder; lOut.effectDistance = new Vector2(2f, -2f);
            VerticalLayoutGroup lLay = leftSite.gameObject.AddComponent<VerticalLayoutGroup>();
            lLay.padding = new RectOffset(0, 0, 0, 4); lLay.spacing = 5;
            lLay.childControlWidth = true; lLay.childForceExpandWidth = true;
            lLay.childControlHeight = true; lLay.childForceExpandHeight = false;

            // 1. Site Masthead Banner
            webMastheadBg = MakePanel(leftSite, "SiteMasthead", new Color(0.08f, 0.32f, 0.48f, 1f), false, false);
            LayoutElement mhLe = webMastheadBg.gameObject.AddComponent<LayoutElement>();
            mhLe.preferredHeight = 42f; mhLe.minHeight = 38f; mhLe.flexibleHeight = 0f;
            HorizontalLayoutGroup mhLay = webMastheadBg.gameObject.AddComponent<HorizontalLayoutGroup>();
            mhLay.padding = new RectOffset(14, 16, 4, 4); mhLay.spacing = 8;
            mhLay.childControlWidth = true; mhLay.childForceExpandWidth = false; mhLay.childControlHeight = true; mhLay.childForceExpandHeight = true;

            webMastheadIconText = MakeText(webMastheadBg, "Icon", "EU", 15, Color.white, TextAnchor.MiddleCenter, true);
            LayoutElement miLe = webMastheadIconText.gameObject.AddComponent<LayoutElement>();
            miLe.minWidth = 26f; miLe.preferredWidth = 26f; miLe.flexibleWidth = 0f;

            webMastheadBrandText = MakeText(webMastheadBg, "Brand", "Site", 16, Color.white, TextAnchor.MiddleLeft, true);
            LayoutElement mbLe = webMastheadBrandText.gameObject.AddComponent<LayoutElement>();
            mbLe.minWidth = 0f; mbLe.preferredWidth = 0f; mbLe.flexibleWidth = 1f;

            webCategoryBadgeText = MakeText(webMastheadBg, "Cat", "PORTAL", 12, new Color(0.97f, 0.90f, 0.56f), TextAnchor.MiddleRight, true);
            LayoutElement mcLe = webCategoryBadgeText.gameObject.AddComponent<LayoutElement>();
            mcLe.minWidth = 210f; mcLe.preferredWidth = 225f; mcLe.flexibleWidth = 0f;

            // 2. Two-Column Editorial Website Body (Left SITE INFO Sidebar + Right Hero & 4 Interactive Claim Cards)
            GameObject webBodySplit = new GameObject("WebBodySplit");
            webBodySplit.transform.SetParent(leftSite, false);
            webBodySplit.AddComponent<RectTransform>();
            LayoutElement wbsLe = webBodySplit.AddComponent<LayoutElement>();
            wbsLe.minHeight = 320f; wbsLe.flexibleHeight = 1f;
            HorizontalLayoutGroup wbsLay = webBodySplit.AddComponent<HorizontalLayoutGroup>();
            wbsLay.spacing = 0;
            wbsLay.childControlWidth = true; wbsLay.childForceExpandWidth = false;
            wbsLay.childControlHeight = true; wbsLay.childForceExpandHeight = true;

            // Left Site Info & Navigation Sidebar (Spoiler-Free Neutral Portal Chrome)
            RectTransform siteSidebar = MakePanel(webBodySplit.transform, "SiteSidebar", new Color(0.953f, 0.933f, 0.894f, 1f), false, false);
            LayoutElement ssLe = siteSidebar.gameObject.AddComponent<LayoutElement>();
            ssLe.minWidth = 196f; ssLe.preferredWidth = 204f; ssLe.flexibleWidth = 0f;
            VerticalLayoutGroup ssLay = siteSidebar.gameObject.AddComponent<VerticalLayoutGroup>();
            ssLay.padding = new RectOffset(12, 12, 12, 12); ssLay.spacing = 8;
            ssLay.childControlWidth = true; ssLay.childForceExpandWidth = true;
            ssLay.childControlHeight = true; ssLay.childForceExpandHeight = false;

            webSidebarTitleText = MakeText(siteSidebar, "SideTitle", "SITE INFO", 12, new Color(0.388f, 0.122f, 0.173f, 1f), TextAnchor.MiddleLeft, true);
            LayoutElement sttLe = webSidebarTitleText.gameObject.AddComponent<LayoutElement>();
            sttLe.minHeight = 20f; sttLe.preferredHeight = 20f; sttLe.flexibleHeight = 0f;

            // Interactive TLS Inspect Button (remains neutral until clicked — zero spoilers!)
            webSslChipBtn = MakeButton(siteSidebar, "WebSslChip", "[TLS] Inspect Cert", new Color(0.86f, 0.93f, 0.96f, 1f), new Color(0.10f, 0.30f, 0.44f, 1f), 12, ToggleSslPopover);
            LayoutElement sslLe = webSslChipBtn.gameObject.AddComponent<LayoutElement>();
            sslLe.minHeight = 32f; sslLe.preferredHeight = 32f; sslLe.flexibleHeight = 0f;
            webSslChipBg = webSslChipBtn.GetComponent<Image>();
            webSslChipText = webSslChipBtn.GetComponentInChildren<Text>();

            // Neutral WHOIS & Trial Info Box
            RectTransform whoisBox = MakePanel(siteSidebar, "WhoisBox", new Color(0.992f, 0.988f, 0.976f, 1f), false, true);
            Outline wbOl = whoisBox.gameObject.AddComponent<Outline>();
            wbOl.effectColor = new Color(0.82f, 0.76f, 0.67f, 0.90f); wbOl.effectDistance = new Vector2(1.2f, -1.2f);
            LayoutElement wbLe = whoisBox.gameObject.AddComponent<LayoutElement>();
            wbLe.minHeight = 52f; wbLe.preferredHeight = 58f; wbLe.flexibleHeight = 0f;
            webDisclosureText = MakeText(whoisBox, "HD", "<b>WHOIS</b>\nRegistered 5y ago", 12, new Color(0.20f, 0.17f, 0.16f, 1f), TextAnchor.MiddleLeft, false);
            webDisclosureText.lineSpacing = 1.20f;
            SetFill(webDisclosureText.GetComponent<RectTransform>(), 8f, 4f);

            // Subtle Sidebar Divider
            RectTransform sideRule = MakePanel(siteSidebar, "SideRule", new Color(0.82f, 0.76f, 0.67f, 0.85f), false, false);
            LayoutElement srLe = sideRule.gameObject.AddComponent<LayoutElement>();
            srLe.minHeight = 1.5f; srLe.preferredHeight = 1.5f; srLe.flexibleHeight = 0f;

            // Realistic Site Navigation Links (adapts per webTemplate)
            webSidebarNavText = MakeText(siteSidebar, "SideNav", "•  Overview\n•  <b>Privacy FAQ</b>\n•  Data Rights\n•  EU Registry", 13, new Color(0.30f, 0.24f, 0.21f, 1f), TextAnchor.UpperLeft, false);
            webSidebarNavText.lineSpacing = 1.48f;
            LayoutElement snLe = webSidebarNavText.gameObject.AddComponent<LayoutElement>();
            snLe.minHeight = 96f; snLe.flexibleHeight = 1f;

            // Subtle Footer Hint inside Sidebar
            RectTransform sideTip = MakePanel(siteSidebar, "SideTip", new Color(0.90f, 0.85f, 0.76f, 1f), false, true);
            LayoutElement tipLe = sideTip.gameObject.AddComponent<LayoutElement>();
            tipLe.minHeight = 32f; tipLe.preferredHeight = 34f; tipLe.flexibleHeight = 0f;
            Text sideTipTxt = MakeText(sideTip, "TipTxt", "Click [TLS] to verify cert", 11, new Color(0.388f, 0.122f, 0.173f, 1f), TextAnchor.MiddleCenter, true);
            SetFill(sideTipTxt.GetComponent<RectTransform>(), 6f, 2f);

            // Crisp Vertical Divider between Sidebar & Main Article Column
            RectTransform sideVertDivider = MakePanel(webBodySplit.transform, "SideVertDiv", new Color(0.84f, 0.79f, 0.71f, 1f), false, false);
            LayoutElement svdLe = sideVertDivider.gameObject.AddComponent<LayoutElement>();
            svdLe.minWidth = 1.5f; svdLe.preferredWidth = 1.5f; svdLe.flexibleWidth = 0f;

            // Right Main Article Column (Hero + 4 Interactive Claim Cards)
            GameObject siteMainCol = new GameObject("SiteMainCol");
            siteMainCol.transform.SetParent(webBodySplit.transform, false);
            siteMainCol.AddComponent<RectTransform>();
            LayoutElement smcLe = siteMainCol.AddComponent<LayoutElement>();
            smcLe.minWidth = 0f; smcLe.preferredWidth = 0f; smcLe.flexibleWidth = 1f;
            VerticalLayoutGroup smcLay = siteMainCol.AddComponent<VerticalLayoutGroup>();
            smcLay.padding = new RectOffset(0, 0, 0, 0); smcLay.spacing = 4;
            smcLay.childControlWidth = true; smcLay.childForceExpandWidth = true;
            smcLay.childControlHeight = true; smcLay.childForceExpandHeight = false;

            // Site hero picture (AI image per site), cropped to a wide banner
            GameObject heroImgHolder = new GameObject("HeroImage");
            heroImgHolder.transform.SetParent(siteMainCol.transform, false);
            heroImgHolder.AddComponent<RectTransform>();
            LayoutElement hiLe = heroImgHolder.AddComponent<LayoutElement>();
            hiLe.preferredHeight = 96f; hiLe.minHeight = 80f; hiLe.flexibleHeight = 0f;
            heroImgHolder.AddComponent<RectMask2D>();
            GameObject heroImgGo = new GameObject("Img");
            heroImgGo.transform.SetParent(heroImgHolder.transform, false);
            RectTransform hiRt = heroImgGo.AddComponent<RectTransform>();
            hiRt.anchorMin = Vector2.zero; hiRt.anchorMax = Vector2.one; hiRt.offsetMin = Vector2.zero; hiRt.offsetMax = Vector2.zero;
            webHeroImage = heroImgGo.AddComponent<RawImage>();
            webHeroImage.raycastTarget = false;
            webHeroImageFitter = heroImgGo.AddComponent<AspectRatioFitter>();
            webHeroImageFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            webHeroImageFitter.aspectRatio = 2.4f;
            webHeroImageHolder = heroImgHolder;

            // Template-Aware Hero Box (Ribbon + optional Social/Forum Aside + Headline/Author)
            RectTransform heroBox = MakePanel(siteMainCol.transform, "HeroBox", Case01Palette.WebSurface, false, false);
            webHeroBg = heroBox.GetComponent<Image>();
            LayoutElement hbLe = heroBox.gameObject.AddComponent<LayoutElement>();
            hbLe.preferredHeight = 104f; hbLe.minHeight = 98f; hbLe.flexibleHeight = 0f;
            VerticalLayoutGroup hbLay = heroBox.gameObject.AddComponent<VerticalLayoutGroup>();
            hbLay.padding = new RectOffset(14, 14, 8, 6); hbLay.spacing = 4;
            hbLay.childControlWidth = true; hbLay.childForceExpandWidth = true;
            hbLay.childControlHeight = true; hbLay.childForceExpandHeight = false;

            // Template Ribbon Strip
            RectTransform ribbon = MakePanel(heroBox, "TemplateRibbon", new Color(0.08f, 0.36f, 0.52f, 1f), false, true);
            LayoutElement ribLe = ribbon.gameObject.AddComponent<LayoutElement>();
            ribLe.preferredHeight = 20f; ribLe.minHeight = 20f; ribLe.flexibleHeight = 0f;
            webRibbonText = MakeText(ribbon, "RibbonTxt", "OFFICIAL DIRECTORY", 11, Color.white, TextAnchor.MiddleLeft, true);
            SetFill(webRibbonText.GetComponent<RectTransform>(), 10f, 0f);
            webRibbonObj = ribbon.gameObject;
            webRibbonBg = ribbon.GetComponent<Image>();
            webBreadcrumbText = MakeText(ribbon, "Breadcrumb", "", 11, new Color(0.92f, 0.94f, 0.97f, 0.85f), TextAnchor.MiddleRight, false);
            SetFill(webBreadcrumbText.GetComponent<RectTransform>(), 10f, 0f);

            // Middle Hero Row: Optional Social Reel / Forum Upvote Aside + Text Stack
            GameObject heroMid = new GameObject("HeroMidRow");
            heroMid.transform.SetParent(heroBox, false);
            heroMid.AddComponent<RectTransform>();
            LayoutElement hmLe = heroMid.AddComponent<LayoutElement>();
            hmLe.preferredHeight = 68f; hmLe.minHeight = 64f; hmLe.flexibleHeight = 0f;
            HorizontalLayoutGroup hmLay = heroMid.AddComponent<HorizontalLayoutGroup>();
            hmLay.spacing = 10; hmLay.childControlWidth = true; hmLay.childForceExpandWidth = false;
            hmLay.childControlHeight = true; hmLay.childForceExpandHeight = true;

            // Aside Card (Social Reel Video Frame or Forum Upvote Box)
            RectTransform aside = MakePanel(heroMid.transform, "TemplateAside", new Color(0.14f, 0.10f, 0.22f, 1f), false, true);
            LayoutElement asLe = aside.gameObject.AddComponent<LayoutElement>();
            asLe.minWidth = 86f; asLe.preferredWidth = 86f; asLe.flexibleWidth = 0f;
            VerticalLayoutGroup asLay = aside.gameObject.AddComponent<VerticalLayoutGroup>();
            asLay.padding = new RectOffset(6, 6, 6, 6); asLay.spacing = 2;
            asLay.childAlignment = TextAnchor.MiddleCenter;
            asLay.childControlWidth = true; asLay.childForceExpandWidth = true;
            asLay.childControlHeight = false; asLay.childForceExpandHeight = false;
            webTemplateAsideTitle = MakeText(aside, "AsideTitle", "▶ 0:30", 15, Color.white, TextAnchor.MiddleCenter, true);
            webTemplateAsideTitle.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 24f);
            webTemplateAsideSub = MakeText(aside, "AsideSub", "4.2M VIEWS", 10, new Color(0.85f, 0.90f, 1f, 1f), TextAnchor.MiddleCenter, true);
            webTemplateAsideSub.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 18f);
            webTemplateAsideObj = aside.gameObject;
            webTemplateAsideBg = aside.GetComponent<Image>();
            webTemplateAsideObj.SetActive(false);

            // Headline + Subline + Author Stack
            GameObject heroTexts = new GameObject("HeroTexts");
            heroTexts.transform.SetParent(heroMid.transform, false);
            heroTexts.AddComponent<RectTransform>();
            heroTexts.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup htLay = heroTexts.AddComponent<VerticalLayoutGroup>();
            htLay.spacing = 3; htLay.childControlWidth = true; htLay.childForceExpandWidth = true;
            htLay.childControlHeight = false; htLay.childForceExpandHeight = false;
            webHeroHeadlineText = MakeText(heroTexts.transform, "HH", "", 19, new Color(0.08f, 0.06f, 0.07f, 1f), TextAnchor.MiddleLeft, true);
            webHeroHeadlineText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 25f);
            webHeroSublineText = MakeText(heroTexts.transform, "HS", "", 14, new Color(0.18f, 0.14f, 0.16f, 1f), TextAnchor.MiddleLeft, false);
            webHeroSublineText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 21f);
            webAuthorText = MakeText(heroTexts.transform, "HA", "", 13, new Color(0.15f, 0.11f, 0.13f, 1f), TextAnchor.MiddleLeft, false);
            webAuthorText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 19f);

            // 3. 4 Inspectable Webpage Content Cards inside responsive ScrollRect
            RectTransform fieldsWrap = MakeScrollArea(siteMainCol.transform, "FieldsScroll", new Color(0f, 0f, 0f, 0f), false, out _);
            VerticalLayoutGroup fwLay = fieldsWrap.gameObject.AddComponent<VerticalLayoutGroup>();
            fwLay.padding = new RectOffset(12, 12, 4, 8); fwLay.spacing = 7;
            fwLay.childControlWidth = true; fwLay.childForceExpandWidth = true;
            fwLay.childControlHeight = true; fwLay.childForceExpandHeight = false;

            // Day 1 Continuity Story Piece: Clickable NovaSleep SAFE20 Affiliate Banner (visible on Alex's Blog File 09)
            GameObject adRow = new GameObject("NovaSleepAffiliateBanner");
            adRow.transform.SetParent(fieldsWrap, false);
            adRow.AddComponent<RectTransform>();
            LayoutElement adLe = adRow.AddComponent<LayoutElement>();
            adLe.minHeight = 58f; adLe.preferredHeight = 60f; adLe.flexibleHeight = 0f;
            novaSleepBannerBg = adRow.AddComponent<Image>();
            novaSleepBannerBg.sprite = roundedSprite; novaSleepBannerBg.type = Image.Type.Sliced;
            novaSleepBannerBg.color = new Color(0.99f, 0.95f, 0.78f, 1f);
            Outline adOl = adRow.AddComponent<Outline>();
            adOl.effectColor = new Color(0.85f, 0.47f, 0.02f, 0.95f); adOl.effectDistance = new Vector2(1.8f, -1.8f);
            HorizontalLayoutGroup adLay = adRow.AddComponent<HorizontalLayoutGroup>();
            adLay.padding = new RectOffset(12, 10, 6, 6); adLay.spacing = 10;
            adLay.childAlignment = TextAnchor.MiddleLeft;
            adLay.childControlWidth = true; adLay.childForceExpandWidth = false;
            adLay.childControlHeight = true; adLay.childForceExpandHeight = true;

            novaSleepBannerTitle = MakeText(adRow.transform, "AdTxt", "", 13, new Color(0.20f, 0.14f, 0.04f, 1f), TextAnchor.MiddleLeft, false);
            novaSleepBannerTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            novaSleepBannerBtn = MakeButton(adRow.transform, "CollectAdBtn", "+ COLLECT AD", new Color(0.85f, 0.47f, 0.02f, 1f), Color.white, 13, OnNovaSleepBannerClicked);
            LayoutElement adBtnLe = novaSleepBannerBtn.gameObject.AddComponent<LayoutElement>();
            adBtnLe.minWidth = 148f; adBtnLe.preferredWidth = 152f; adBtnLe.flexibleWidth = 0f;
            novaSleepBannerBtnText = novaSleepBannerBtn.GetComponentInChildren<Text>();
            novaSleepBannerObj = adRow;
            novaSleepBannerObj.SetActive(false);

            for (int i = 0; i < leftFieldBtns.Length; i++)
            {
                int idx = i;
                GameObject row = new GameObject($"FieldRow_{i}");
                row.transform.SetParent(fieldsWrap, false);
                row.AddComponent<RectTransform>();
                LayoutElement rowLe = row.AddComponent<LayoutElement>();
                rowLe.minHeight = 84f; rowLe.preferredHeight = 88f; rowLe.flexibleHeight = 0f;

                Image rowBg = row.AddComponent<Image>();
                rowBg.sprite = roundedSprite; rowBg.type = Image.Type.Sliced; rowBg.color = Case01Palette.WebSurface;
                Outline rowOl = row.AddComponent<Outline>();
                rowOl.effectColor = Case01Palette.WebBorder; rowOl.effectDistance = new Vector2(1.6f, -1.6f);

                Button btn = row.AddComponent<Button>();
                btn.targetGraphic = rowBg;
                btn.onClick.AddListener(() => OnLeftFieldClicked(idx));
                row.AddComponent<UIHoverFX>().Configure(1.012f);

                HorizontalLayoutGroup rLay = row.AddComponent<HorizontalLayoutGroup>();
                rLay.padding = new RectOffset(0, 12, 0, 0); rLay.spacing = 10;
                rLay.childAlignment = TextAnchor.MiddleLeft;
                rLay.childControlWidth = true; rLay.childForceExpandWidth = false;
                rLay.childControlHeight = true; rLay.childForceExpandHeight = false;

                // Left 6px Vertical Status Accent Bar
                RectTransform accentBar = MakePanel(row.transform, "AccentBar", new Color(0.72f, 0.52f, 0.52f, 1f), false, false);
                LayoutElement acLe = accentBar.gameObject.AddComponent<LayoutElement>();
                acLe.minWidth = 6f; acLe.preferredWidth = 6f; acLe.flexibleWidth = 0f;
                acLe.minHeight = 84f; acLe.preferredHeight = 88f; acLe.flexibleHeight = 1f;

                // Category / Resolution Badge Pill
                RectTransform badgeRt = MakePanel(row.transform, "Badge", new Color(0.388f, 0.122f, 0.173f, 1f), false, true);
                LayoutElement bLe = badgeRt.gameObject.AddComponent<LayoutElement>();
                bLe.minWidth = 116f; bLe.preferredWidth = 116f; bLe.flexibleWidth = 0f;
                bLe.minHeight = 34f; bLe.preferredHeight = 34f; bLe.flexibleHeight = 0f;
                Text badgeTxt = MakeText(badgeRt, "Lbl", "URL", 12, Color.white, TextAnchor.MiddleCenter, true);
                SetFill(badgeTxt.GetComponent<RectTransform>(), 4f, 2f);

                // Value + Dynamic Proof Subline Stack
                GameObject textCol = new GameObject("TextCol");
                textCol.transform.SetParent(row.transform, false);
                textCol.AddComponent<RectTransform>();
                LayoutElement tcLe = textCol.AddComponent<LayoutElement>();
                tcLe.minWidth = 0f; tcLe.preferredWidth = 0f; tcLe.flexibleWidth = 1f;
                tcLe.minHeight = 72f; tcLe.preferredHeight = 76f; tcLe.flexibleHeight = 0f;
                VerticalLayoutGroup tcLay = textCol.AddComponent<VerticalLayoutGroup>();
                tcLay.padding = new RectOffset(0, 0, 6, 4); tcLay.spacing = 2;
                tcLay.childAlignment = TextAnchor.MiddleLeft;
                tcLay.childControlWidth = true; tcLay.childForceExpandWidth = true;
                tcLay.childControlHeight = true; tcLay.childForceExpandHeight = false;

                Text valTxt = MakeText(textCol.transform, "Val", "", 17, new Color(0.11f, 0.08f, 0.09f, 1f), TextAnchor.MiddleLeft, false);
                LayoutElement vLe = valTxt.gameObject.AddComponent<LayoutElement>();
                vLe.minHeight = 40f; vLe.preferredHeight = 46f; vLe.flexibleHeight = 1f;

                Text proofTxt = MakeText(textCol.transform, "ProofSub", "", 12, Case01Palette.VerifiedPine, TextAnchor.MiddleLeft, false);
                LayoutElement pfLe = proofTxt.gameObject.AddComponent<LayoutElement>();
                pfLe.minHeight = 18f; pfLe.preferredHeight = 18f; pfLe.flexibleHeight = 0f;
                proofTxt.gameObject.SetActive(false);

                // Right-Side Crisp Status Glyph (○ / → / ✓ / ✕)
                Text glyphTxt = MakeText(row.transform, "Glyph", "○", 20, new Color(0.64f, 0.70f, 0.78f, 1f), TextAnchor.MiddleCenter, true);
                LayoutElement gLe = glyphTxt.gameObject.AddComponent<LayoutElement>();
                gLe.minWidth = 28f; gLe.preferredWidth = 28f; gLe.flexibleWidth = 0f;
                gLe.minHeight = 36f; gLe.preferredHeight = 36f; gLe.flexibleHeight = 0f;

                leftFieldBtns[i] = btn;
                leftFieldBgs[i] = rowBg;
                leftFieldOutlines[i] = rowOl;
                leftFieldAccentBars[i] = accentBar.GetComponent<Image>();
                leftFieldBadges[i] = badgeTxt;
                leftFieldBadgeBgs[i] = badgeRt.GetComponent<Image>();
                leftFieldValues[i] = valTxt;
                leftFieldProofSublines[i] = proofTxt;
                leftFieldStatusGlyphs[i] = glyphTxt;
            }

            RectTransform footPanel = MakePanel(leftSite, "Footer", new Color(0.933f, 0.902f, 0.847f, 1f), false, false);
            LayoutElement fpLe = footPanel.gameObject.AddComponent<LayoutElement>();
            fpLe.preferredHeight = 28f; fpLe.minHeight = 26f; fpLe.flexibleHeight = 0f;
            webFooterText = MakeText(footPanel, "FootTxt", "", 12, new Color(0.36f, 0.29f, 0.25f, 1f), TextAnchor.MiddleLeft, false);
            SetFill(webFooterText.GetComponent<RectTransform>(), 14f, 2f);

            // Big Rotated Double-Frame Rubber Stamp Overlay
            RectTransform stOv = MakePanel(leftSite, "StampOverlay", Case01Palette.AlertCrimson, false, true);
            stOv.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            stOv.anchorMin = new Vector2(0.5f, 0.54f); stOv.anchorMax = new Vector2(0.5f, 0.54f); stOv.pivot = new Vector2(0.5f, 0.5f);
            stOv.sizeDelta = new Vector2(440f, 118f); stOv.anchoredPosition = Vector2.zero;
            stOv.localRotation = Quaternion.Euler(0f, 0f, -9f);
            Outline stOl = stOv.gameObject.AddComponent<Outline>();
            stOl.effectColor = Case01Palette.WebWhite; stOl.effectDistance = new Vector2(4f, -4f);

            RectTransform stInner = MakePanel(stOv, "InnerFrame", new Color(1f, 1f, 1f, 0.08f), false, true);
            SetFill(stInner, 8f, 8f);
            Outline stInnerOl = stInner.gameObject.AddComponent<Outline>();
            stInnerOl.effectColor = new Color(1f, 1f, 1f, 0.65f); stInnerOl.effectDistance = new Vector2(1.5f, -1.5f);

            stampOverlayText = MakeText(stInner, "StampTxt", "✓  VERIFIED", 33, Color.white, TextAnchor.MiddleCenter, true);
            RectTransform sotRt = stampOverlayText.GetComponent<RectTransform>();
            sotRt.anchorMin = new Vector2(0f, 0.30f); sotRt.anchorMax = new Vector2(1f, 0.96f);
            sotRt.offsetMin = Vector2.zero; sotRt.offsetMax = Vector2.zero;

            stampSubText = MakeText(stInner, "StampSub", "DHIO COMPLIANCE CLEARED  •  OCT 2026", 12, new Color(1f, 1f, 1f, 0.92f), TextAnchor.MiddleCenter, true);
            if (monoFont != null) stampSubText.font = monoFont;
            RectTransform sstRt = stampSubText.GetComponent<RectTransform>();
            sstRt.anchorMin = new Vector2(0f, 0.05f); sstRt.anchorMax = new Vector2(1f, 0.34f);
            sstRt.offsetMin = Vector2.zero; sstRt.offsetMax = Vector2.zero;

            stampOverlayObj = stOv.gameObject; stampOverlayRect = stOv; stampOverlayBg = stOv.GetComponent<Image>();
            stampOverlayObj.SetActive(false);

            // Floating Stamp Reward Pill (+DHLI / Full Audit Bonus / Streak)
            RectTransform rwPill = MakePanel(leftSite, "StampRewardPill", new Color(0.08f, 0.14f, 0.22f, 0.97f), false, true);
            rwPill.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            rwPill.anchorMin = new Vector2(0.5f, 0.30f); rwPill.anchorMax = new Vector2(0.5f, 0.30f); rwPill.pivot = new Vector2(0.5f, 0.5f);
            rwPill.sizeDelta = new Vector2(460f, 44f); rwPill.anchoredPosition = Vector2.zero;
            Outline rwOl = rwPill.gameObject.AddComponent<Outline>();
            rwOl.effectColor = Case01Palette.HighlightGold; rwOl.effectDistance = new Vector2(2f, -2f);
            stampRewardText = MakeText(rwPill, "RwTxt", "+8 RELIABILITY DHLI  •  ★ FULL AUDIT!", 15, Case01Palette.HighlightGold, TextAnchor.MiddleCenter, true);
            SetFill(stampRewardText.GetComponent<RectTransform>(), 10f, 4f);
            stampRewardObj = rwPill.gameObject; stampRewardRect = rwPill;
            stampRewardObj.SetActive(false);

            // RIGHT (~40%): Tactile Archival Manila Reference Binder
            RectTransform rightBinder = MakePanel(cols.transform, "RightBinder", Case01Palette.ManilaBinder, true, true);
            LayoutElement rbLe = rightBinder.gameObject.AddComponent<LayoutElement>();
            rbLe.minWidth = 0f; rbLe.preferredWidth = 0f; rbLe.flexibleWidth = 0.40f;
            Outline rOut = rightBinder.gameObject.AddComponent<Outline>();
            rOut.effectColor = new Color(0.65f, 0.57f, 0.45f, 1f); rOut.effectDistance = new Vector2(2f, -2f);
            VerticalLayoutGroup rLayRoot = rightBinder.gameObject.AddComponent<VerticalLayoutGroup>();
            rLayRoot.padding = new RectOffset(14, 14, 10, 10); rLayRoot.spacing = 6;
            rLayRoot.childControlWidth = true; rLayRoot.childForceExpandWidth = true;
            rLayRoot.childControlHeight = true; rLayRoot.childForceExpandHeight = false;

            // Wine & Gold Editorial Dossier Header Bar
            RectTransform binderHdrBar = MakePanel(rightBinder, "BinderHdrBar", new Color(0.388f, 0.122f, 0.173f, 1f), false, true);
            LayoutElement bhbLe = binderHdrBar.gameObject.AddComponent<LayoutElement>();
            bhbLe.preferredHeight = 32f; bhbLe.minHeight = 30f; bhbLe.flexibleHeight = 0f;
            HorizontalLayoutGroup bhbLay = binderHdrBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            bhbLay.padding = new RectOffset(12, 12, 4, 4); bhbLay.spacing = 8;
            bhbLay.childControlWidth = true; bhbLay.childForceExpandWidth = false;
            bhbLay.childControlHeight = true; bhbLay.childForceExpandHeight = true;

            Text binderHdr = MakeText(binderHdrBar, "BinderHdr", "DHIO AUDIT DOSSIER", 13, new Color(0.980f, 0.965f, 0.933f, 1f), TextAnchor.MiddleLeft, true);
            LayoutElement bhLe = binderHdr.gameObject.AddComponent<LayoutElement>();
            bhLe.minWidth = 0f; bhLe.preferredWidth = 0f; bhLe.flexibleWidth = 1f;

            Text binderKeys = MakeText(binderHdrBar, "BinderKeys", "KEYS 1 · 2 · 3", 12, new Color(0.95f, 0.80f, 0.48f, 1f), TextAnchor.MiddleRight, true);
            LayoutElement bkLe = binderKeys.gameObject.AddComponent<LayoutElement>();
            bkLe.minWidth = 96f; bkLe.preferredWidth = 104f; bkLe.flexibleWidth = 0f;

            // Live Two-Way Linking Status Banner
            RectTransform linkBan = MakePanel(rightBinder, "BinderLinkBanner", new Color(0.84f, 0.78f, 0.68f, 1f), false, true);
            LayoutElement lbLe = linkBan.gameObject.AddComponent<LayoutElement>();
            lbLe.preferredHeight = 28f; lbLe.minHeight = 26f; lbLe.flexibleHeight = 0f;
            binderLinkBannerBg = linkBan.GetComponent<Image>();
            binderLinkBannerText = MakeText(linkBan, "LinkTxt", "Select a claim on the LEFT or a record below to cross-check", 12, Case01Palette.InkSecondary, TextAnchor.MiddleLeft, true);
            SetFill(binderLinkBannerText.GetComponent<RectTransform>(), 10f, 2f);

            GameObject tabRow = new GameObject("BinderTabs");
            tabRow.transform.SetParent(rightBinder, false);
            tabRow.AddComponent<RectTransform>();
            LayoutElement trLe = tabRow.AddComponent<LayoutElement>();
            trLe.preferredHeight = 38f; trLe.minHeight = 34f; trLe.flexibleHeight = 0f;
            HorizontalLayoutGroup tLay = tabRow.AddComponent<HorizontalLayoutGroup>();
            tLay.spacing = 7; tLay.childControlWidth = true; tLay.childForceExpandWidth = true; tLay.childControlHeight = true; tLay.childForceExpandHeight = true;

            for (int t = 0; t < 3; t++)
            {
                RefTab captured = (RefTab)t;
                Button tb = MakeButton(tabRow.transform, $"Tab_{t}", "TAB", new Color(0.24f, 0.22f, 0.20f, 1f), Case01Palette.TextLight, 13, () => SelectRefTab(captured));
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

            // Dual-Color Connector Thread + Pin Endpoints (non-blocking)
            RectTransform threadRt = MakePanel(parent, "ConnectorThread", Case01Palette.MalwareRed, false, false);
            threadRt.anchorMin = new Vector2(0.5f, 0.5f); threadRt.anchorMax = new Vector2(0.5f, 0.5f); threadRt.pivot = new Vector2(0.5f, 0.5f);
            threadRt.sizeDelta = new Vector2(120f, 5f);
            redThreadRect = threadRt;
            redThreadImg = threadRt.GetComponent<Image>();
            redThreadRect.gameObject.SetActive(false);

            threadPinA = MakePanel(parent, "ThreadPinA", Case01Palette.MalwareRed, false, true);
            threadPinA.anchorMin = new Vector2(0.5f, 0.5f); threadPinA.anchorMax = new Vector2(0.5f, 0.5f); threadPinA.pivot = new Vector2(0.5f, 0.5f);
            threadPinA.sizeDelta = new Vector2(14f, 14f);
            threadPinAImg = threadPinA.GetComponent<Image>();
            threadPinA.gameObject.SetActive(false);

            threadPinB = MakePanel(parent, "ThreadPinB", Case01Palette.MalwareRed, false, true);
            threadPinB.anchorMin = new Vector2(0.5f, 0.5f); threadPinB.anchorMax = new Vector2(0.5f, 0.5f); threadPinB.pivot = new Vector2(0.5f, 0.5f);
            threadPinB.sizeDelta = new Vector2(14f, 14f);
            threadPinBImg = threadPinB.GetComponent<Image>();
            threadPinB.gameObject.SetActive(false);

            // Floating Non-Blocking Cross-Check Diff Spotlight Card
            RectTransform diffCard = MakePanel(parent, "CrossCheckDiffSpotlight", new Color(0.06f, 0.22f, 0.16f, 0.97f), false, true);
            diffCard.anchorMin = new Vector2(0.5f, 0f); diffCard.anchorMax = new Vector2(0.5f, 0f); diffCard.pivot = new Vector2(0.5f, 0f);
            diffCard.sizeDelta = new Vector2(780f, 68f); diffCard.anchoredPosition = new Vector2(0f, -86f);
            Outline diffOl = diffCard.gameObject.AddComponent<Outline>();
            diffOl.effectColor = new Color(0.20f, 0.84f, 0.60f, 1f); diffOl.effectDistance = new Vector2(2f, -2f);
            VerticalLayoutGroup dLay = diffCard.gameObject.AddComponent<VerticalLayoutGroup>();
            dLay.padding = new RectOffset(18, 18, 8, 8); dLay.spacing = 3;
            dLay.childControlWidth = true; dLay.childForceExpandWidth = true;
            dLay.childControlHeight = false; dLay.childForceExpandHeight = false;
            diffSpotlightTitle = MakeText(diffCard, "Title", "✓ CLAIM VERIFIED", 13, new Color(0.58f, 0.98f, 0.80f, 1f), TextAnchor.MiddleLeft, true);
            diffSpotlightTitle.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 20f);
            diffSpotlightBody = MakeText(diffCard, "Body", "", 14, Color.white, TextAnchor.MiddleLeft, false);
            diffSpotlightBody.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 28f);
            diffSpotlightRect = diffCard;
            diffSpotlightBg = diffCard.GetComponent<Image>();
            diffSpotlightOutline = diffOl;
            diffCard.gameObject.SetActive(false);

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
            dockLe.preferredHeight = 84f; dockLe.minHeight = 78f; dockLe.flexibleHeight = 0f;
            Outline ol = dock.gameObject.AddComponent<Outline>();
            ol.effectColor = Case01Palette.GlassBorder; ol.effectDistance = new Vector2(1.5f, -1.5f);

            VerticalLayoutGroup vLay = dock.gameObject.AddComponent<VerticalLayoutGroup>();
            vLay.padding = new RectOffset(14, 14, 6, 8); vLay.spacing = 5;
            vLay.childControlWidth = true; vLay.childForceExpandWidth = true;
            vLay.childControlHeight = true; vLay.childForceExpandHeight = false;

            // Row 1: Findings Summary + Dynamic Verdict Criteria Hover Hint
            GameObject infoRow = new GameObject("DockInfoRow");
            infoRow.transform.SetParent(dock, false);
            infoRow.AddComponent<RectTransform>();
            LayoutElement irLe = infoRow.AddComponent<LayoutElement>();
            irLe.preferredHeight = 20f; irLe.minHeight = 18f; irLe.flexibleHeight = 0f;
            HorizontalLayoutGroup irLay = infoRow.AddComponent<HorizontalLayoutGroup>();
            irLay.spacing = 12; irLay.childControlWidth = true; irLay.childForceExpandWidth = false;
            irLay.childControlHeight = true; irLay.childForceExpandHeight = true;

            findingsSummaryText = MakeText(infoRow.transform, "FindingsSummary", "<b>FINDINGS:</b>  ✓ 0 Verified  ·  ✕ 0 Contradictions", 12, Case01Palette.TextLight, TextAnchor.MiddleLeft, false);
            LayoutElement fsLe = findingsSummaryText.gameObject.AddComponent<LayoutElement>();
            fsLe.minWidth = 420f; fsLe.preferredWidth = 450f; fsLe.flexibleWidth = 0f;

            verdictHintText = MakeText(infoRow.transform, "VerdictHint", "Click any claim + Binder doc to verify (✓) or refute (✕) — or hover a stamp for verdict rules", 12, Case01Palette.TextMuted, TextAnchor.MiddleRight, false);
            LayoutElement vhLe = verdictHintText.gameObject.AddComponent<LayoutElement>();
            vhLe.minWidth = 0f; vhLe.preferredWidth = 0f; vhLe.flexibleWidth = 1f;

            // Row 2: Lens Toggle + Status Line + 3 Tactile Verdict Stamp Buttons
            GameObject actRow = new GameObject("DockActionRow");
            actRow.transform.SetParent(dock, false);
            actRow.AddComponent<RectTransform>();
            LayoutElement arLe = actRow.AddComponent<LayoutElement>();
            arLe.preferredHeight = 44f; arLe.minHeight = 40f; arLe.flexibleHeight = 1f;
            HorizontalLayoutGroup hLay = actRow.AddComponent<HorizontalLayoutGroup>();
            hLay.spacing = 10;
            hLay.childControlWidth = true; hLay.childForceExpandWidth = false;
            hLay.childControlHeight = true; hLay.childForceExpandHeight = true;

            inspectToggleBtn = MakeButton(actRow.transform, "InspectBtn", "○ LENS [Space]", new Color(0.18f, 0.23f, 0.31f, 1f), Case01Palette.TextLight, 14, ToggleInspectMode);
            LayoutElement itLe = inspectToggleBtn.gameObject.AddComponent<LayoutElement>();
            itLe.minWidth = 172f; itLe.preferredWidth = 176f; itLe.flexibleWidth = 0f;
            inspectToggleBg = inspectToggleBtn.GetComponent<Image>();
            inspectToggleText = inspectToggleBtn.GetComponentInChildren<Text>();

            statusLineText = MakeText(actRow.transform, "StatusLine", "Compare the site against the Binder, then stamp a verdict!", 15, Case01Palette.TextLight, TextAnchor.MiddleLeft, false);
            LayoutElement slLe = statusLineText.gameObject.AddComponent<LayoutElement>();
            slLe.minWidth = 0f; slLe.preferredWidth = 0f; slLe.flexibleWidth = 1f;

            Button sv = MakeButton(actRow.transform, "StampVerified", "✓  VERIFIED", Case01Palette.VerifiedPine, Color.white, 15, () => OnStampClicked(AuditVerdict.Verified));
            LayoutElement svLe = sv.gameObject.AddComponent<LayoutElement>();
            svLe.minWidth = 162f; svLe.preferredWidth = 166f; svLe.flexibleWidth = 0f;
            sv.gameObject.AddComponent<VerdictHoverBridge>().Init(
                () => SetVerdictHoverHint(Case01ShiftManager.IsTrainingActive
                    ? "<color=#4ADE80><b>VERIFIED:</b></color> A real expert, up to date, nothing hidden."
                    : "<color=#4ADE80><b>VERIFIED:</b></color> A real source, the current policy, a valid certificate, nothing hidden."),
                () => SetVerdictHoverHint(""));

            Button smBtn = MakeButton(actRow.transform, "StampMisleading", "⚠  MISLEADING AD", Case01Palette.WarningOchre, Color.white, 15, () => OnStampClicked(AuditVerdict.MisleadingAd));
            LayoutElement smLe = smBtn.gameObject.AddComponent<LayoutElement>();
            smLe.minWidth = 196f; smLe.preferredWidth = 204f; smLe.flexibleWidth = 0f;
            smBtn.gameObject.AddComponent<VerdictHoverBridge>().Init(
                () => SetVerdictHoverHint(Case01ShiftManager.IsTrainingActive
                    ? "<color=#FBBF24><b>MISLEADING AD:</b></color> Selling something without saying so, like a secret discount code."
                    : "<color=#FBBF24><b>MISLEADING AD:</b></color> A miracle cure, a hidden discount code, or a fake study."),
                () => SetVerdictHoverHint(""));

            Button su = MakeButton(actRow.transform, "StampUnverified", "✕  UNVERIFIED", Case01Palette.AlertCrimson, Color.white, 15, () => OnStampClicked(AuditVerdict.Unverified));
            LayoutElement suLe = su.gameObject.AddComponent<LayoutElement>();
            suLe.minWidth = 172f; suLe.preferredWidth = 178f; suLe.flexibleWidth = 0f;
            su.gameObject.AddComponent<VerdictHoverBridge>().Init(
                () => SetVerdictHoverHint(Case01ShiftManager.IsTrainingActive
                    ? "<color=#F87171><b>UNVERIFIED:</b></color> Unknown author, brand-new site, or false information."
                    : "<color=#F87171><b>UNVERIFIED:</b></color> Unknown author, brand-new or copycat site, old policy, or false facts."),
                () => SetVerdictHoverHint(""));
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
            // Subtle dim scrim behind compact HealthOS VoIP Desk Phone notification (#1 + #2 hybrid)
            RectTransform scrim = MakePanel(parent, "SupervisorWaitOverlay", new Color(0.03f, 0.05f, 0.09f, 0.56f), true, false);
            SetFill(scrim, 0f, 0f);

            RectTransform ov = MakePanel(scrim, "SupervisorCard", new Color(0.075f, 0.094f, 0.133f, 0.97f), true, true);
            ov.anchorMin = new Vector2(0.5f, 0.5f); ov.anchorMax = new Vector2(0.5f, 0.5f);
            ov.pivot = new Vector2(0.5f, 0.5f);
            ov.sizeDelta = new Vector2(780f, 300f);
            ov.anchoredPosition = Vector2.zero;
            Outline ol = ov.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0.20f, 0.82f, 0.58f, 0.65f); ol.effectDistance = new Vector2(2f, -2f);
            Shadow sh = ov.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.55f); sh.effectDistance = new Vector2(0f, -8f);

            VerticalLayoutGroup vLay = ov.gameObject.AddComponent<VerticalLayoutGroup>();
            vLay.padding = new RectOffset(22, 22, 16, 18); vLay.spacing = 12;
            vLay.childControlWidth = true; vLay.childForceExpandWidth = true;
            vLay.childControlHeight = true; vLay.childForceExpandHeight = false;

            // 1. VoIP Status Strip (MDHA VOIP-504 | ● LINE 1 · RINGING)
            GameObject topRow = new GameObject("VoipTopRow");
            topRow.transform.SetParent(ov, false);
            topRow.AddComponent<RectTransform>();
            LayoutElement trLe = topRow.AddComponent<LayoutElement>();
            trLe.minHeight = 28f; trLe.preferredHeight = 28f; trLe.flexibleHeight = 0f;
            HorizontalLayoutGroup trH = topRow.AddComponent<HorizontalLayoutGroup>();
            trH.spacing = 10; trH.childControlWidth = true; trH.childControlHeight = true;
            trH.childForceExpandWidth = false; trH.childForceExpandHeight = true;

            Text voipLbl = MakeText(topRow.transform, "VoipId", "☎  INCOMING CALL  ·  EXT. 5001", 12, new Color(0.60f, 0.70f, 0.82f, 1f), TextAnchor.MiddleLeft, true);
            if (monoFont != null) voipLbl.font = monoFont;
            voipLbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            RectTransform ringPill = MakePanel(topRow.transform, "RingingPill", new Color(0.06f, 0.36f, 0.25f, 0.90f), false, true);
            LayoutElement rpLe = ringPill.gameObject.AddComponent<LayoutElement>();
            rpLe.minWidth = 152f; rpLe.preferredWidth = 158f; rpLe.flexibleWidth = 0f;
            Text ringTxt = MakeText(ringPill, "RingTxt", "●  RINGING", 11, new Color(0.45f, 0.96f, 0.76f, 1f), TextAnchor.MiddleCenter, true);
            if (monoFont != null) ringTxt.font = monoFont;
            SetFill(ringTxt.GetComponent<RectTransform>(), 6f, 2f);

            // 2. Inner LCD Body: Emerald-Ringed Ferretti Portrait + Crisp VoIP LCD Readout
            RectTransform lcdBox = MakePanel(ov, "VoipLcdBox", new Color(0.055f, 0.082f, 0.135f, 1f), false, true);
            LayoutElement lcdLe = lcdBox.gameObject.AddComponent<LayoutElement>();
            lcdLe.minHeight = 122f; lcdLe.preferredHeight = 128f; lcdLe.flexibleHeight = 1f;
            Outline lcdOl = lcdBox.gameObject.AddComponent<Outline>();
            lcdOl.effectColor = new Color(0.22f, 0.30f, 0.42f, 0.90f); lcdOl.effectDistance = new Vector2(1.2f, -1.2f);

            HorizontalLayoutGroup lcdH = lcdBox.gameObject.AddComponent<HorizontalLayoutGroup>();
            lcdH.padding = new RectOffset(16, 18, 14, 14); lcdH.spacing = 16;
            lcdH.childAlignment = TextAnchor.MiddleLeft;
            lcdH.childControlWidth = true; lcdH.childForceExpandWidth = false;
            lcdH.childControlHeight = false; lcdH.childForceExpandHeight = false;

            // Emerald-ringed 1:1 Portrait Frame
            RectTransform avWrap = MakePanel(lcdBox, "CallerAvatar", new Color(0.06f, 0.62f, 0.42f, 1f), false, true);
            avWrap.sizeDelta = new Vector2(86f, 86f);
            LayoutElement avLe = avWrap.gameObject.AddComponent<LayoutElement>();
            avLe.minWidth = 86f; avLe.preferredWidth = 86f; avLe.flexibleWidth = 0f;
            avLe.minHeight = 86f; avLe.preferredHeight = 86f; avLe.flexibleHeight = 0f;

            GameObject avRawGo = new GameObject("Portrait");
            avRawGo.transform.SetParent(avWrap, false);
            RectTransform arRt = avRawGo.AddComponent<RectTransform>();
            SetFill(arRt, 3f, 3f);
            RawImage avRaw = avRawGo.AddComponent<RawImage>();
            Texture2D supTex = Resources.Load<Texture2D>("Portraits/supervisor");
            if (supTex != null) avRaw.texture = supTex;
            AspectRatioFitter avArf = avRawGo.AddComponent<AspectRatioFitter>();
            avArf.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            avArf.aspectRatio = 1f;

            supervisorWaitText = MakeText(lcdBox, "Body", "", 15, new Color(0.92f, 0.95f, 0.99f, 1f), TextAnchor.MiddleLeft, false);
            supervisorWaitText.lineSpacing = 1.28f;
            LayoutElement swLe = supervisorWaitText.gameObject.AddComponent<LayoutElement>();
            swLe.flexibleWidth = 1f; swLe.minHeight = 88f; swLe.preferredHeight = 96f;

            // 3. Bottom Action Row: Left subtle hint | Right Crisp Emerald Pick Up Button
            GameObject footRow = new GameObject("VoipFooterRow");
            footRow.transform.SetParent(ov, false);
            footRow.AddComponent<RectTransform>();
            LayoutElement frLe = footRow.AddComponent<LayoutElement>();
            frLe.minHeight = 46f; frLe.preferredHeight = 46f; frLe.flexibleHeight = 0f;
            HorizontalLayoutGroup frH = footRow.AddComponent<HorizontalLayoutGroup>();
            frH.spacing = 14; frH.childAlignment = TextAnchor.MiddleLeft;
            frH.childControlWidth = true; frH.childForceExpandWidth = false;
            frH.childControlHeight = false; frH.childForceExpandHeight = false;

            Text hintTxt = MakeText(footRow.transform, "VoipHint", "Your desk phone is ringing", 13, new Color(0.60f, 0.68f, 0.78f, 1f), TextAnchor.MiddleLeft, false);
            hintTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            Button ansBtn = MakeButton(footRow.transform, "AnswerDeskPhoneBtn", "ANSWER THE PHONE  →", new Color(0.06f, 0.58f, 0.39f, 1f), Color.white, 14, () =>
            {
                CloseToOffice(true, true);
            });
            ansBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(252f, 42f);
            LayoutElement abLe = ansBtn.gameObject.AddComponent<LayoutElement>();
            abLe.minWidth = 248f; abLe.preferredWidth = 256f; abLe.flexibleWidth = 0f;
            abLe.minHeight = 42f; abLe.preferredHeight = 42f; abLe.flexibleHeight = 0f;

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

            Text hdr = MakeText(ov, "Hdr", "SHIFT FAILED", Case01Palette.FontDisplay, new Color(1f, 0.45f, 0.45f), TextAnchor.MiddleCenter, true);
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

            Button retryWave = MakeButton(btnRow.transform, "RetryWaveBtn", "Retry This Batch", Case01Palette.VerifiedPine, Color.white, Case01Palette.FontBody, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.6f);
                Case01ShiftManager.Instance?.RetryCurrentWave();
            });
            retryWaveBtnText = retryWave.GetComponentInChildren<Text>();

            MakeButton(btnRow.transform, "RestartShiftBtn", "Restart the Day (09:00)", Case01Palette.BezelCharcoal, Case01Palette.TextLight, Case01Palette.FontBody, () =>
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

    /// <summary>
    /// Lightweight pointer-enter/exit helper for showing dynamic verdict criteria tooltips on hover.
    /// </summary>
    internal sealed class VerdictHoverBridge : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private Action onEnter;
        private Action onExit;

        public void Init(Action enter, Action exit)
        {
            onEnter = enter;
            onExit = exit;
        }

        public void OnPointerEnter(PointerEventData eventData) => onEnter?.Invoke();
        public void OnPointerExit(PointerEventData eventData) => onExit?.Invoke();
    }
}
