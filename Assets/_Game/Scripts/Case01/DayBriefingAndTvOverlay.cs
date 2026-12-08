using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles
{
    /// <summary>
    /// Shared Editorial Aged-Parchment & Corridor TV overlay for Days 0-4 (zero scene edits):
    /// - Day Title Card (burgundy/gold editorial dossier cover)
    /// - Day 0 Narrated Opening (3 themed artifacts: Gazette Newspaper, Vito Sponsored Pop-Up, MDHA SMS)
    /// - Meeting Room Morning Briefing with Director Elena Ferretti + inset Day Goals checklist
    /// - Evening 17:00 Shift Report receipt (parchment) + dark-bezel MDHA Corridor TV broadcast
    /// Automatically pauses the shift clock via CampaignStateManager while open.
    /// </summary>
    public class DayBriefingAndTvOverlay : MonoBehaviour
    {
        public static DayBriefingAndTvOverlay Instance { get; private set; }

        public bool IsOpen => overlayRoot != null && overlayRoot.activeSelf;

        // Editorial Aged-Parchment Palette (1:1 with CaseZeroHUD & MainMenuOverlay)
        private static readonly Color PaperBase      = new Color(0.875f, 0.835f, 0.765f, 0.99f);
        private static readonly Color PaperCard      = new Color(0.824f, 0.773f, 0.686f, 1f);
        private static readonly Color PaperBtn       = new Color(0.765f, 0.706f, 0.612f, 1f);
        private static readonly Color PaperWhite     = new Color(0.950f, 0.920f, 0.860f, 1f);
        private static readonly Color PaperBorder    = new Color(0.56f, 0.49f, 0.39f, 0.95f);
        private static readonly Color InkPrimary     = new Color(0.11f, 0.12f, 0.14f, 1f);
        private static readonly Color InkMuted       = new Color(0.30f, 0.29f, 0.27f, 1f);
        private static readonly Color AccentBurgundy = new Color(0.49f, 0.15f, 0.16f, 1f);
        private static readonly Color AccentSage     = new Color(0.17f, 0.37f, 0.30f, 1f);
        private static readonly Color AccentOchre    = new Color(0.58f, 0.39f, 0.12f, 1f);
        private static readonly Color GoldTrim       = new Color(0.76f, 0.60f, 0.28f, 1f);

        private Font uiFont;
        private Font headingFont;
        private Font monoFont;

        private Canvas overlayCanvas;
        private GameObject overlayRoot;
        private CanvasGroup canvasGroup;
        private Image backdropImg;

        // Title Card Panel
        private GameObject titleCardPanel;
        private Text titleDayBadge;
        private Text titleHeadline;
        private Text titleSubtitle;
        private Button titleSkipBtn;

        // Narrated Opening Panel (3 artifact themes)
        private GameObject openingPanel;
        private Image openingPanelBg;
        private Outline openingPanelOutline;
        private Image openingTopStripBg;
        private Text openingTopStripText;
        private Image openingAccentRule;
        private Text openingTagText;
        private Text openingTitleText;
        private Image openingBodyBoxBg;
        private Text openingBodyText;
        private Text openingFooterText;
        private RawImage openingPortrait;
        private GameObject openingPortraitWrap;
        private Image openingPortraitFrameBg;
        private Button openingNextBtn;
        private Image openingNextBtnImg;
        private Text openingNextBtnLabel;

        // Meeting Room Briefing Panel
        private GameObject briefingPanel;
        private Text briefingDayBadge;
        private Text briefingHeaderText;
        private RawImage briefingPortrait;
        private Text briefingSpeakerText;
        private Text briefingQuoteText;
        private Text briefingGoalsText;
        private Button briefingStartBtn;
        private Text briefingStartBtnLabel;

        // Evening Report + Hallway TV Teaser Panel
        private GameObject tvPanel;
        private Text tvHeaderText;
        private Text tvReportStampText;
        private Text tvReportText;
        private Text tvChannelBadge;
        private Text tvHeadlineText;
        private Text tvSublineText;
        private Text tvTickerText;
        private Button tvPrimaryBtn;
        private Text tvPrimaryBtnLabel;
        private Button tvSecondaryBtn;
        private Text tvSecondaryBtnLabel;

        private Action currentPrimaryCallback;
        private Action currentSecondaryCallback;
        private bool titleDismissed;
        private int openingSlideIndex;
        private Action openingCompleteCallback;
        private Coroutine popAnimRoutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            Font fallback = Case01Palette.LoadCrispFont();
            uiFont = LoadBestFont(new[] { "Segoe UI", "Calibri", "Helvetica Neue", "Arial" }, 16, fallback);
            headingFont = LoadBestFont(new[] { "Georgia", "Palatino Linotype", "Cambria", "Times New Roman" }, 24, uiFont);
            monoFont = LoadBestFont(new[] { "Consolas", "Courier New", "Menlo" }, 14, uiFont);

            BuildUI();
            CloseOverlayInternal();
        }

        private static Font LoadBestFont(string[] candidates, int size, Font fallback)
        {
            try
            {
                Font f = Font.CreateDynamicFontFromOSFont(candidates, size);
                if (f != null) return f;
            }
            catch
            {
                // Fall back safely on platforms without OS fonts
            }
            return fallback;
        }

        public void ShowDayTitleCard(int dayNumber, string dayName, string subtitle, Action onDone)
        {
            StartCoroutine(TitleCardRoutine(dayNumber, dayName, subtitle, onDone));
        }

        private IEnumerator TitleCardRoutine(int dayNumber, string dayName, string subtitle, Action onDone)
        {
            OpenPanel(titleCardPanel, "title_card");
            titleDismissed = false;
            titleDayBadge.text = $"DAY {dayNumber}  ·  {dayName.ToUpperInvariant()}";
            titleHeadline.text = subtitle;
            titleSubtitle.text = "MDHA — Digital Health Investigation Office · Room 504";

            Case01AudioSynth.Instance?.PlayFocusBoost();

            float elapsed = 0f;
            while (elapsed < 2.8f && !titleDismissed)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            CloseOverlayInternal();
            onDone?.Invoke();
        }

        public void ShowNarratedOpening(Action onDone)
        {
            openingCompleteCallback = onDone;
            openingSlideIndex = 0;
            OpenPanel(openingPanel, "opening");
            RefreshOpeningSlide();
        }

        private void RefreshOpeningSlide()
        {
            SoundManager.Instance?.Play("paper_rustle", 0.55f);
            if (openingSlideIndex == 0)
            {
                // Slide 1: Medora Daily Health Gazette (Newspaper Card)
                openingPanelBg.color = PaperWhite;
                openingPanelOutline.effectColor = PaperBorder;
                openingTopStripBg.color = new Color(0.16f, 0.14f, 0.13f, 1f);
                openingTopStripText.text = "MEDORA DAILY HEALTH GAZETTE  ·  SPECIAL MORNING EDITION";
                openingAccentRule.color = AccentBurgundy;
                openingTagText.text = "FRONT PAGE  ·  MONDAY, OCTOBER 2026  ·  08:10 AM";
                openingTagText.color = AccentBurgundy;
                openingTitleText.font = headingFont;
                openingTitleText.text = "VITAPULSE GOES VIRAL OVERNIGHT";
                openingBodyBoxBg.color = PaperBase;
                openingBodyText.text =
                    "In less than a week, a glossy new health-tracking app called <b>VitaPulse</b> has flooded every feed in Medora.\n\n" +
                    "Neighborhood group chats are split between miracle testimonials and panic rumors claiming the app secretly sells medical records.\n\n" +
                    "<i>Nobody has checked the actual evidence yet.</i>";
                openingFooterText.text = "Gazette Edition #412  ·  Slide 1 of 3";
                openingPortraitWrap.SetActive(false);
                openingNextBtnImg.color = AccentBurgundy;
                openingNextBtnLabel.text = "CONTINUE  →";
            }
            else if (openingSlideIndex == 1)
            {
                // Slide 2: Sponsored Pop-Up Card (Vito Mascot)
                openingPanelBg.color = new Color(0.945f, 0.898f, 0.790f, 0.99f);
                openingPanelOutline.effectColor = AccentOchre;
                openingTopStripBg.color = AccentOchre;
                openingTopStripText.text = "★  SPONSORED POP-UP  ·  VITAPULSE WELLNESS PROMOTION";
                openingAccentRule.color = GoldTrim;
                openingTagText.text = "PAID FEATURE  ·  VITAPULSE MASCOT CAMPAIGN";
                openingTagText.color = AccentOchre;
                openingTitleText.font = headingFont;
                openingTitleText.text = "MEET VITO — \"ONE MILLION SMILES CAN'T BE WRONG!\"";
                openingBodyBoxBg.color = PaperWhite;
                openingBodyText.text =
                    "\"Hey there, friend! Why read boring 40-page policies when <b>VitaPulse</b> does all the thinking for you?\n\n" +
                    "Tap <b>Allow All</b>, grab our partner sleep bundle, and join the wellness revolution!\"";
                openingFooterText.text = "Sponsored Ad · Slide 2 of 3 · Vito's cheerful pitch is everywhere...";
                openingPortraitFrameBg.color = AccentOchre;
                Texture2D vitoTex = Resources.Load<Texture2D>("Portraits/Avatars/vito");
                if (vitoTex != null)
                {
                    openingPortrait.texture = vitoTex;
                    openingPortraitWrap.SetActive(true);
                }
                else
                {
                    openingPortraitWrap.SetActive(false);
                }
                openingNextBtnImg.color = AccentOchre;
                openingNextBtnLabel.text = "CONTINUE  →";
            }
            else
            {
                // Slide 3: MDHA SMS / Official Message Card (Director Ferretti)
                openingPanelBg.color = PaperBase;
                openingPanelOutline.effectColor = AccentSage;
                openingTopStripBg.color = AccentSage;
                openingTopStripText.text = "✉  MDHA SECURE SMS  ·  DIR. ELENA FERRETTI (EXT. 5001)";
                openingAccentRule.color = AccentSage;
                openingTagText.text = "INCOMING DISPATCH  ·  08:42 AM  ·  PRIORITY ORIENTATION";
                openingTagText.color = AccentSage;
                openingTitleText.font = headingFont;
                openingTitleText.text = "REPORT TO MEETING ROOM 505 — FIRST MORNING";
                openingBodyBoxBg.color = PaperWhite;
                openingBodyText.text =
                    "<b>From: Director Elena Ferretti</b>\n" +
                    "\"Welcome to the Medora Digital Health Authority. Step into <b>Meeting Room 505</b> right across from your new office (Room 504) — I'm waiting inside.\n\n" +
                    "Heads up: <b>Caffè Aurora</b> downstairs is closed for renovation until Wednesday, so you're stuck with desk espresso until then.\n\n" +
                    "Let's have a quick face-to-face chat and get you cleared for your office.\"";
                openingFooterText.text = "Slide 3 of 3  ·  Monday Morning · Day 0";
                openingPortraitFrameBg.color = PaperBorder;
                Texture2D supTex = Resources.Load<Texture2D>("Portraits/supervisor");
                if (supTex != null)
                {
                    openingPortrait.texture = supTex;
                    openingPortraitWrap.SetActive(true);
                }
                else
                {
                    openingPortraitWrap.SetActive(false);
                }
                openingNextBtnImg.color = AccentSage;
                openingNextBtnLabel.text = "WALK TO MEETING ROOM 505  →";
            }
        }

        private void OnOpeningNextClicked()
        {
            if (openingSlideIndex < 2)
            {
                openingSlideIndex++;
                RefreshOpeningSlide();
            }
            else
            {
                Action cb = openingCompleteCallback;
                openingCompleteCallback = null;
                CloseOverlayInternal();
                cb?.Invoke();
            }
        }

        public void ShowMorningBriefing(
            int dayNumber,
            string dayHeader,
            string ferrettiQuote,
            (string id, string label)[] dayGoals,
            Action onStartShift,
            string buttonLabel = "START SHIFT  →")
        {
            if (CampaignStateManager.Instance != null && dayGoals != null && dayGoals.Length > 0)
            {
                CampaignStateManager.Instance.SetDayObjectives(dayNumber, dayGoals);
            }

            currentPrimaryCallback = onStartShift;
            OpenPanel(briefingPanel, "morning_briefing");

            briefingDayBadge.text = $"MEETING ROOM  ·  09:00 AM  ·  DAY {dayNumber}";
            briefingHeaderText.text = dayHeader;
            briefingSpeakerText.text = "DIRECTOR ELENA FERRETTI  —  MDHA CHIEF OF INVESTIGATIONS";
            briefingQuoteText.text = ferrettiQuote;
            briefingStartBtnLabel.text = buttonLabel;

            Texture2D supTex = Resources.Load<Texture2D>("Portraits/supervisor");
            if (supTex != null && briefingPortrait != null) briefingPortrait.texture = supTex;

            var sb = new StringBuilder();
            sb.AppendLine("<b><color=#7D2629>TODAY'S OBJECTIVES (ADDED TO HUD):</color></b>");
            if (dayGoals != null)
            {
                for (int i = 0; i < dayGoals.Length; i++)
                {
                    sb.AppendLine($"  <color=#7D2629><b>▸</b></color>  {dayGoals[i].label}");
                }
            }
            briefingGoalsText.text = sb.ToString().TrimEnd();
            SoundManager.Instance?.Play("paper_rustle", 0.65f);
        }

        public void ShowHallwayTvTeaser(
            int completedDay,
            string reportBodyRichText,
            string tvChannel,
            string tvHeadline,
            string tvSubline,
            string primaryButtonLabel,
            Action onPrimary,
            string secondaryButtonLabel = null,
            Action onSecondary = null)
        {
            currentPrimaryCallback = onPrimary;
            currentSecondaryCallback = onSecondary;
            OpenPanel(tvPanel, "hallway_tv");

            tvHeaderText.text = $"HALLWAY EXIT  ·  END OF DAY {completedDay} DEBRIEF";
            tvReportStampText.text = $"MDHA  ·  17:00 SHIFT REPORT  ·  DAY {completedDay}";
            tvReportText.text = reportBodyRichText;
            tvChannelBadge.text = tvChannel.ToUpperInvariant();
            tvHeadlineText.text = tvHeadline;
            tvSublineText.text = tvSubline;
            tvTickerText.text = $"BREAKING NEWS   ·   MDHA CORRIDOR MONITOR   ·   {tvChannel.ToUpperInvariant()}";
            tvPrimaryBtnLabel.text = primaryButtonLabel;

            bool hasSecondary = !string.IsNullOrEmpty(secondaryButtonLabel) && onSecondary != null;
            tvSecondaryBtn.gameObject.SetActive(hasSecondary);
            if (hasSecondary) tvSecondaryBtnLabel.text = secondaryButtonLabel;

            Case01AudioSynth.Instance?.PlayFocusBoost();
        }

        public void ForceClose()
        {
            currentPrimaryCallback = null;
            currentSecondaryCallback = null;
            openingCompleteCallback = null;
            CloseOverlayInternal();
        }

        private void OpenPanel(GameObject targetPanel, string pauseKey)
        {
            overlayRoot.SetActive(true);
            titleCardPanel.SetActive(targetPanel == titleCardPanel);
            openingPanel.SetActive(targetPanel == openingPanel);
            briefingPanel.SetActive(targetPanel == briefingPanel);
            tvPanel.SetActive(targetPanel == tvPanel);

            if (targetPanel != null)
            {
                if (popAnimRoutine != null) StopCoroutine(popAnimRoutine);
                popAnimRoutine = StartCoroutine(PopInPanelRoutine(targetPanel.GetComponent<RectTransform>()));
            }

            CampaignStateManager.Instance?.PushClockPause("overlay_briefing_tv");
            if (CameraViewpointController.Instance != null)
            {
                CameraViewpointController.Instance.IsCameraLockedByModal = true;
            }
        }

        private IEnumerator PopInPanelRoutine(RectTransform rt)
        {
            if (rt == null) yield break;
            float elapsed = 0f;
            const float dur = 0.18f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Case01Palette.OutCubic(elapsed / dur);
                float s = Mathf.Lerp(0.94f, 1f, t);
                rt.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            rt.localScale = Vector3.one;
        }

        private void CloseOverlayInternal()
        {
            if (overlayRoot != null) overlayRoot.SetActive(false);
            CampaignStateManager.Instance?.PopClockPause("overlay_briefing_tv");
            if (CameraViewpointController.Instance != null &&
                (CaseZeroHUD.Instance == null || !CaseZeroHUD.Instance.HasAnyModalOpen) &&
                (Case01DesktopOS.Instance == null || !Case01DesktopOS.Instance.IsOpen))
            {
                CameraViewpointController.Instance.IsCameraLockedByModal = false;
            }
        }

        private void BuildUI()
        {
            GameObject cGo = new GameObject("DayBriefingAndTvCanvas");
            cGo.transform.SetParent(transform, false);
            overlayCanvas = cGo.AddComponent<Canvas>();
            overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            overlayCanvas.sortingOrder = 45;

            CanvasScaler scaler = cGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            cGo.AddComponent<GraphicRaycaster>();
            canvasGroup = cGo.AddComponent<CanvasGroup>();
            overlayRoot = cGo;

            Sprite rounded = Case01IconLibrary.CrispCardSprite;

            // Warm dark espresso editorial backdrop
            GameObject bgGo = new GameObject("Backdrop");
            bgGo.transform.SetParent(cGo.transform, false);
            RectTransform bgRt = bgGo.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
            backdropImg = bgGo.AddComponent<Image>();
            backdropImg.color = new Color(0.06f, 0.05f, 0.04f, 0.88f);

            BuildTitleCardPanel(cGo.transform, rounded);
            BuildOpeningPanel(cGo.transform, rounded);
            BuildBriefingPanel(cGo.transform, rounded);
            BuildHallwayTvPanel(cGo.transform, rounded);
        }

        private void BuildTitleCardPanel(Transform parent, Sprite rounded)
        {
            titleCardPanel = CreateParchmentShell(parent, "DayTitleCardPanel", 940f, 360f, rounded, PaperBase, PaperBorder, out _);

            VerticalLayoutGroup v = titleCardPanel.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(46, 46, 30, 30); v.spacing = 14;
            v.childAlignment = TextAnchor.MiddleCenter;
            v.childControlWidth = true; v.childForceExpandWidth = true;
            v.childControlHeight = true; v.childForceExpandHeight = false;

            // Editorial burgundy + gold top double rule
            MakeRule(titleCardPanel.transform, AccentBurgundy, 6f);
            MakeRule(titleCardPanel.transform, GoldTrim, 2f);

            titleDayBadge = MakeText(titleCardPanel.transform, monoFont, 18, FontStyle.Bold, AccentBurgundy, TextAnchor.MiddleCenter, 28f);
            titleHeadline = MakeText(titleCardPanel.transform, headingFont, 42, FontStyle.Bold, InkPrimary, TextAnchor.MiddleCenter, 60f);
            titleSubtitle = MakeText(titleCardPanel.transform, uiFont, 19, FontStyle.Italic, InkMuted, TextAnchor.MiddleCenter, 30f);

            MakeRule(titleCardPanel.transform, GoldTrim, 2f);

            GameObject btnWrap = new GameObject("BtnWrap");
            btnWrap.transform.SetParent(titleCardPanel.transform, false);
            btnWrap.AddComponent<RectTransform>();
            btnWrap.AddComponent<LayoutElement>().preferredHeight = 46f;
            HorizontalLayoutGroup bh = btnWrap.AddComponent<HorizontalLayoutGroup>();
            bh.childAlignment = TextAnchor.MiddleCenter;
            bh.childControlWidth = false; bh.childControlHeight = true;
            bh.childForceExpandWidth = false; bh.childForceExpandHeight = true;

            titleSkipBtn = MakeButton(btnWrap.transform, uiFont, rounded, "CONTINUE  →", AccentBurgundy, PaperWhite, 44f, () => titleDismissed = true);
            titleSkipBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(260f, 44f);
            titleSkipBtn.GetComponent<LayoutElement>().preferredWidth = 260f;
        }

        private void BuildOpeningPanel(Transform parent, Sprite rounded)
        {
            openingPanel = CreateParchmentShell(parent, "NarratedOpeningPanel", 980f, 560f, rounded, PaperBase, PaperBorder, out openingPanelOutline);
            openingPanelBg = openingPanel.GetComponent<Image>();

            VerticalLayoutGroup outerV = openingPanel.AddComponent<VerticalLayoutGroup>();
            outerV.padding = new RectOffset(0, 0, 0, 0); outerV.spacing = 0;
            outerV.childControlWidth = true; outerV.childForceExpandWidth = true;
            outerV.childControlHeight = true; outerV.childForceExpandHeight = false;

            // Top themed ribbon strip
            GameObject topStrip = new GameObject("TopRibbon");
            topStrip.transform.SetParent(openingPanel.transform, false);
            topStrip.AddComponent<RectTransform>();
            topStrip.AddComponent<LayoutElement>().preferredHeight = 46f;
            openingTopStripBg = topStrip.AddComponent<Image>();
            openingTopStripBg.color = AccentBurgundy;
            openingTopStripText = MakeText(topStrip.transform, monoFont, 15, FontStyle.Bold, PaperWhite, TextAnchor.MiddleLeft, 44f);
            RectTransform tstRt = openingTopStripText.GetComponent<RectTransform>();
            tstRt.anchorMin = Vector2.zero; tstRt.anchorMax = Vector2.one;
            tstRt.offsetMin = new Vector2(28f, 4f); tstRt.offsetMax = new Vector2(-28f, -4f);

            openingAccentRule = MakeRule(openingPanel.transform, GoldTrim, 4f);

            // Inner content area
            GameObject content = new GameObject("Content");
            content.transform.SetParent(openingPanel.transform, false);
            content.AddComponent<RectTransform>();
            LayoutElement cLe = content.AddComponent<LayoutElement>();
            cLe.flexibleHeight = 1f; cLe.preferredHeight = 500f;
            VerticalLayoutGroup v = content.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(36, 36, 22, 24); v.spacing = 14;
            v.childControlWidth = true; v.childForceExpandWidth = true;
            v.childControlHeight = true; v.childForceExpandHeight = false;

            openingTagText = MakeText(content.transform, monoFont, 14, FontStyle.Bold, AccentBurgundy, TextAnchor.MiddleLeft, 22f);
            openingTitleText = MakeText(content.transform, headingFont, 30, FontStyle.Bold, InkPrimary, TextAnchor.MiddleLeft, 44f);
            MakeRule(content.transform, PaperBorder, 1.5f);

            // Middle row: optional framed portrait + paper body box
            GameObject midRow = new GameObject("MidRow");
            midRow.transform.SetParent(content.transform, false);
            midRow.AddComponent<RectTransform>();
            LayoutElement midLe = midRow.AddComponent<LayoutElement>();
            midLe.preferredHeight = 270f; midLe.flexibleHeight = 1f;
            HorizontalLayoutGroup h = midRow.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 22; h.childControlWidth = true; h.childControlHeight = true;
            h.childForceExpandWidth = false; h.childForceExpandHeight = true;

            openingPortraitWrap = new GameObject("PortraitWrap");
            openingPortraitWrap.transform.SetParent(midRow.transform, false);
            openingPortraitWrap.AddComponent<RectTransform>();
            LayoutElement pLe = openingPortraitWrap.AddComponent<LayoutElement>();
            pLe.preferredWidth = 192f; pLe.minWidth = 192f; pLe.flexibleWidth = 0f;
            openingPortraitFrameBg = openingPortraitWrap.AddComponent<Image>();
            openingPortraitFrameBg.color = PaperBorder;
            Shadow pSh = openingPortraitWrap.AddComponent<Shadow>();
            pSh.effectColor = new Color(0f, 0f, 0f, 0.22f); pSh.effectDistance = new Vector2(3f, -4f);

            GameObject pMat = new GameObject("Mat");
            pMat.transform.SetParent(openingPortraitWrap.transform, false);
            RectTransform pmRt = pMat.AddComponent<RectTransform>();
            pmRt.anchorMin = Vector2.zero; pmRt.anchorMax = Vector2.one;
            pmRt.offsetMin = new Vector2(4f, 4f); pmRt.offsetMax = new Vector2(-4f, -4f);
            pMat.AddComponent<Image>().color = PaperWhite;

            GameObject rawGo = new GameObject("Portrait");
            rawGo.transform.SetParent(pMat.transform, false);
            RectTransform rawRt = rawGo.AddComponent<RectTransform>();
            rawRt.anchorMin = Vector2.zero; rawRt.anchorMax = Vector2.one;
            rawRt.offsetMin = new Vector2(5f, 5f); rawRt.offsetMax = new Vector2(-5f, -5f);
            openingPortrait = rawGo.AddComponent<RawImage>();

            // Inset parchment body box
            GameObject bodyBox = new GameObject("BodyBox");
            bodyBox.transform.SetParent(midRow.transform, false);
            bodyBox.AddComponent<RectTransform>();
            bodyBox.AddComponent<LayoutElement>().flexibleWidth = 1f;
            openingBodyBoxBg = bodyBox.AddComponent<Image>();
            if (rounded != null) { openingBodyBoxBg.sprite = rounded; openingBodyBoxBg.type = Image.Type.Sliced; }
            openingBodyBoxBg.color = PaperWhite;
            AddBorder(bodyBox, PaperBorder);
            VerticalLayoutGroup bv = bodyBox.AddComponent<VerticalLayoutGroup>();
            bv.padding = new RectOffset(22, 22, 18, 18);
            bv.childControlWidth = true; bv.childControlHeight = true;
            openingBodyText = MakeText(bodyBox.transform, uiFont, 19, FontStyle.Normal, InkPrimary, TextAnchor.UpperLeft, 230f);
            openingBodyText.lineSpacing = 1.24f;

            // Footer row
            GameObject footRow = new GameObject("FooterRow");
            footRow.transform.SetParent(content.transform, false);
            footRow.AddComponent<RectTransform>();
            footRow.AddComponent<LayoutElement>().preferredHeight = 50f;
            HorizontalLayoutGroup fh = footRow.AddComponent<HorizontalLayoutGroup>();
            fh.spacing = 16; fh.childControlWidth = true; fh.childControlHeight = true;
            fh.childForceExpandWidth = false; fh.childForceExpandHeight = true;

            openingFooterText = MakeText(footRow.transform, uiFont, 15, FontStyle.Italic, InkMuted, TextAnchor.MiddleLeft, 48f);
            openingFooterText.GetComponent<LayoutElement>().flexibleWidth = 1f;

            openingNextBtn = MakeButton(footRow.transform, uiFont, rounded, "CONTINUE  →", AccentBurgundy, PaperWhite, 48f, OnOpeningNextClicked);
            openingNextBtn.GetComponent<LayoutElement>().preferredWidth = 280f;
            openingNextBtnImg = openingNextBtn.GetComponent<Image>();
            openingNextBtnLabel = openingNextBtn.GetComponentInChildren<Text>();
        }

        private void BuildBriefingPanel(Transform parent, Sprite rounded)
        {
            briefingPanel = CreateParchmentShell(parent, "MorningBriefingPanel", 1000f, 640f, rounded, PaperBase, PaperBorder, out _);

            VerticalLayoutGroup outerV = briefingPanel.AddComponent<VerticalLayoutGroup>();
            outerV.padding = new RectOffset(0, 0, 0, 0); outerV.spacing = 0;
            outerV.childControlWidth = true; outerV.childForceExpandWidth = true;
            outerV.childControlHeight = true; outerV.childForceExpandHeight = false;

            // Burgundy Meeting Room Header Strip
            GameObject topStrip = new GameObject("BriefingRibbon");
            topStrip.transform.SetParent(briefingPanel.transform, false);
            topStrip.AddComponent<RectTransform>();
            topStrip.AddComponent<LayoutElement>().preferredHeight = 46f;
            topStrip.AddComponent<Image>().color = AccentBurgundy;
            briefingDayBadge = MakeText(topStrip.transform, monoFont, 15, FontStyle.Bold, PaperWhite, TextAnchor.MiddleLeft, 44f);
            RectTransform bdbRt = briefingDayBadge.GetComponent<RectTransform>();
            bdbRt.anchorMin = Vector2.zero; bdbRt.anchorMax = Vector2.one;
            bdbRt.offsetMin = new Vector2(28f, 4f); bdbRt.offsetMax = new Vector2(-28f, -4f);

            MakeRule(briefingPanel.transform, GoldTrim, 3f);

            GameObject content = new GameObject("BriefingContent");
            content.transform.SetParent(briefingPanel.transform, false);
            content.AddComponent<RectTransform>();
            LayoutElement cLe = content.AddComponent<LayoutElement>();
            cLe.flexibleHeight = 1f; cLe.preferredHeight = 580f;
            VerticalLayoutGroup v = content.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(34, 34, 20, 22); v.spacing = 14;
            v.childControlWidth = true; v.childForceExpandWidth = true;
            v.childControlHeight = true; v.childForceExpandHeight = false;

            briefingHeaderText = MakeText(content.transform, headingFont, 28, FontStyle.Bold, InkPrimary, TextAnchor.MiddleLeft, 38f);
            MakeRule(content.transform, PaperBorder, 1.5f);

            // Speaker Portrait + Quote Box Row
            GameObject topRow = new GameObject("BriefingTopRow");
            topRow.transform.SetParent(content.transform, false);
            topRow.AddComponent<RectTransform>();
            topRow.AddComponent<LayoutElement>().preferredHeight = 205f;
            HorizontalLayoutGroup th = topRow.AddComponent<HorizontalLayoutGroup>();
            th.spacing = 20; th.childControlWidth = true; th.childControlHeight = true;
            th.childForceExpandWidth = false; th.childForceExpandHeight = true;

            GameObject pWrap = new GameObject("FerrettiPortraitWrap");
            pWrap.transform.SetParent(topRow.transform, false);
            pWrap.AddComponent<RectTransform>();
            LayoutElement pwLe = pWrap.AddComponent<LayoutElement>();
            pwLe.preferredWidth = 172f; pwLe.minWidth = 172f;
            pWrap.AddComponent<Image>().color = PaperWhite;
            AddBorder(pWrap, PaperBorder);
            Shadow pSh = pWrap.AddComponent<Shadow>();
            pSh.effectColor = new Color(0f, 0f, 0f, 0.18f); pSh.effectDistance = new Vector2(2f, -3f);

            GameObject pr = new GameObject("Portrait");
            pr.transform.SetParent(pWrap.transform, false);
            RectTransform prRt = pr.AddComponent<RectTransform>();
            prRt.anchorMin = Vector2.zero; prRt.anchorMax = Vector2.one;
            prRt.offsetMin = new Vector2(6f, 6f); prRt.offsetMax = new Vector2(-6f, -6f);
            briefingPortrait = pr.AddComponent<RawImage>();

            GameObject qBox = new GameObject("QuoteBox");
            qBox.transform.SetParent(topRow.transform, false);
            qBox.AddComponent<RectTransform>();
            qBox.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Image qBg = qBox.AddComponent<Image>();
            if (rounded != null) { qBg.sprite = rounded; qBg.type = Image.Type.Sliced; }
            qBg.color = PaperWhite;
            AddBorder(qBox, PaperBorder);
            VerticalLayoutGroup qv = qBox.AddComponent<VerticalLayoutGroup>();
            qv.padding = new RectOffset(20, 20, 14, 14); qv.spacing = 8;
            qv.childControlWidth = true; qv.childForceExpandWidth = true;
            qv.childControlHeight = true; qv.childForceExpandHeight = false;

            briefingSpeakerText = MakeText(qBox.transform, monoFont, 13, FontStyle.Bold, AccentBurgundy, TextAnchor.MiddleLeft, 20f);
            briefingQuoteText = MakeText(qBox.transform, uiFont, 18, FontStyle.Normal, InkPrimary, TextAnchor.UpperLeft, 152f);
            briefingQuoteText.lineSpacing = 1.22f;

            // Inset PaperCard Daily Objectives Box
            GameObject gBox = new GameObject("GoalsBox");
            gBox.transform.SetParent(content.transform, false);
            gBox.AddComponent<RectTransform>();
            LayoutElement gLe = gBox.AddComponent<LayoutElement>();
            gLe.preferredHeight = 180f; gLe.flexibleHeight = 1f;
            Image gBg = gBox.AddComponent<Image>();
            if (rounded != null) { gBg.sprite = rounded; gBg.type = Image.Type.Sliced; }
            gBg.color = PaperCard;
            AddBorder(gBox, PaperBorder);
            VerticalLayoutGroup gv = gBox.AddComponent<VerticalLayoutGroup>();
            gv.padding = new RectOffset(22, 22, 14, 14);
            gv.childControlWidth = true; gv.childControlHeight = true;
            briefingGoalsText = MakeText(gBox.transform, uiFont, 17, FontStyle.Normal, InkPrimary, TextAnchor.UpperLeft, 150f);
            briefingGoalsText.lineSpacing = 1.26f;

            briefingStartBtn = MakeButton(content.transform, uiFont, rounded, "START SHIFT  →", AccentSage, PaperWhite, 52f, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.65f);
                Action cb = currentPrimaryCallback;
                currentPrimaryCallback = null;
                CloseOverlayInternal();
                cb?.Invoke();
            });
            briefingStartBtnLabel = briefingStartBtn.GetComponentInChildren<Text>();
        }

        private void BuildHallwayTvPanel(Transform parent, Sprite rounded)
        {
            tvPanel = CreateParchmentShell(parent, "HallwayTvPanel", 1120f, 660f, rounded, PaperBase, PaperBorder, out _);

            VerticalLayoutGroup outerV = tvPanel.AddComponent<VerticalLayoutGroup>();
            outerV.padding = new RectOffset(0, 0, 0, 0); outerV.spacing = 0;
            outerV.childControlWidth = true; outerV.childForceExpandWidth = true;
            outerV.childControlHeight = true; outerV.childForceExpandHeight = false;

            // Burgundy Corridor Debrief Ribbon
            GameObject topStrip = new GameObject("TvRibbon");
            topStrip.transform.SetParent(tvPanel.transform, false);
            topStrip.AddComponent<RectTransform>();
            topStrip.AddComponent<LayoutElement>().preferredHeight = 46f;
            topStrip.AddComponent<Image>().color = AccentBurgundy;
            tvHeaderText = MakeText(topStrip.transform, monoFont, 16, FontStyle.Bold, PaperWhite, TextAnchor.MiddleLeft, 44f);
            RectTransform thRt = tvHeaderText.GetComponent<RectTransform>();
            thRt.anchorMin = Vector2.zero; thRt.anchorMax = Vector2.one;
            thRt.offsetMin = new Vector2(28f, 4f); thRt.offsetMax = new Vector2(-28f, -4f);

            MakeRule(tvPanel.transform, GoldTrim, 3f);

            GameObject content = new GameObject("TvContent");
            content.transform.SetParent(tvPanel.transform, false);
            content.AddComponent<RectTransform>();
            LayoutElement cLe = content.AddComponent<LayoutElement>();
            cLe.flexibleHeight = 1f; cLe.preferredHeight = 600f;
            VerticalLayoutGroup v = content.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(30, 30, 22, 22); v.spacing = 18;
            v.childControlWidth = true; v.childForceExpandWidth = true;
            v.childControlHeight = true; v.childForceExpandHeight = false;

            // Split Row: Left = Warm Parchment 17:00 Shift Report Receipt | Right = Dark-Bezel Corridor TV
            GameObject split = new GameObject("SplitRow");
            split.transform.SetParent(content.transform, false);
            split.AddComponent<RectTransform>();
            LayoutElement sLe = split.AddComponent<LayoutElement>();
            sLe.preferredHeight = 470f; sLe.flexibleHeight = 1f;
            HorizontalLayoutGroup sh = split.AddComponent<HorizontalLayoutGroup>();
            sh.spacing = 24; sh.childControlWidth = true; sh.childControlHeight = true;
            sh.childForceExpandWidth = true; sh.childForceExpandHeight = true;

            // LEFT: 17:00 SHIFT REPORT Parchment Receipt
            GameObject repCard = new GameObject("EveningReportCard");
            repCard.transform.SetParent(split.transform, false);
            repCard.AddComponent<RectTransform>();
            Image repBg = repCard.AddComponent<Image>();
            if (rounded != null) { repBg.sprite = rounded; repBg.type = Image.Type.Sliced; }
            repBg.color = PaperWhite;
            AddBorder(repCard, PaperBorder);
            Shadow repSh = repCard.AddComponent<Shadow>();
            repSh.effectColor = new Color(0f, 0f, 0f, 0.16f); repSh.effectDistance = new Vector2(3f, -4f);

            VerticalLayoutGroup rv = repCard.AddComponent<VerticalLayoutGroup>();
            rv.padding = new RectOffset(0, 0, 0, 16); rv.spacing = 0;
            rv.childControlWidth = true; rv.childForceExpandWidth = true;
            rv.childControlHeight = true; rv.childForceExpandHeight = false;

            GameObject repHdr = new GameObject("ReceiptHeader");
            repHdr.transform.SetParent(repCard.transform, false);
            repHdr.AddComponent<RectTransform>();
            repHdr.AddComponent<LayoutElement>().preferredHeight = 38f;
            repHdr.AddComponent<Image>().color = PaperCard;
            tvReportStampText = MakeText(repHdr.transform, monoFont, 13, FontStyle.Bold, AccentBurgundy, TextAnchor.MiddleCenter, 36f);
            RectTransform rsRt = tvReportStampText.GetComponent<RectTransform>();
            rsRt.anchorMin = Vector2.zero; rsRt.anchorMax = Vector2.one;
            rsRt.offsetMin = new Vector2(12f, 2f); rsRt.offsetMax = new Vector2(-12f, -2f);

            MakeRule(repCard.transform, PaperBorder, 1.5f);

            GameObject repBodyWrap = new GameObject("ReportBodyWrap");
            repBodyWrap.transform.SetParent(repCard.transform, false);
            repBodyWrap.AddComponent<RectTransform>();
            LayoutElement rbwLe = repBodyWrap.AddComponent<LayoutElement>();
            rbwLe.flexibleHeight = 1f; rbwLe.preferredHeight = 390f;
            VerticalLayoutGroup rbv = repBodyWrap.AddComponent<VerticalLayoutGroup>();
            rbv.padding = new RectOffset(22, 22, 16, 12);
            rbv.childControlWidth = true; rbv.childControlHeight = true;
            tvReportText = MakeText(repBodyWrap.transform, uiFont, 16, FontStyle.Normal, InkPrimary, TextAnchor.UpperLeft, 360f);
            tvReportText.lineSpacing = 1.24f;

            // RIGHT: Dark-Bezel MDHA Corridor TV Monitor
            GameObject tvBezel = new GameObject("HallwayTvBezel");
            tvBezel.transform.SetParent(split.transform, false);
            tvBezel.AddComponent<RectTransform>();
            Image bezelBg = tvBezel.AddComponent<Image>();
            if (rounded != null) { bezelBg.sprite = rounded; bezelBg.type = Image.Type.Sliced; }
            bezelBg.color = new Color(0.11f, 0.12f, 0.14f, 1f);
            Outline bezelOl = tvBezel.AddComponent<Outline>();
            bezelOl.effectColor = new Color(0.28f, 0.30f, 0.34f, 1f); bezelOl.effectDistance = new Vector2(2f, -2f);
            Shadow bezelSh = tvBezel.AddComponent<Shadow>();
            bezelSh.effectColor = new Color(0f, 0f, 0f, 0.42f); bezelSh.effectDistance = new Vector2(5f, -6f);

            VerticalLayoutGroup bzV = tvBezel.AddComponent<VerticalLayoutGroup>();
            bzV.padding = new RectOffset(14, 14, 14, 14); bzV.spacing = 8;
            bzV.childControlWidth = true; bzV.childForceExpandWidth = true;
            bzV.childControlHeight = true; bzV.childForceExpandHeight = false;

            // Inner glowing broadcast glass screen
            GameObject tvScreen = new GameObject("TvScreen");
            tvScreen.transform.SetParent(tvBezel.transform, false);
            tvScreen.AddComponent<RectTransform>();
            LayoutElement scrLe = tvScreen.AddComponent<LayoutElement>();
            scrLe.flexibleHeight = 1f; scrLe.preferredHeight = 415f;
            Image scrBg = tvScreen.AddComponent<Image>();
            scrBg.color = new Color(0.05f, 0.08f, 0.14f, 1f);
            AddBorder(tvScreen, new Color(0.20f, 0.32f, 0.48f, 0.85f));

            VerticalLayoutGroup tvV = tvScreen.AddComponent<VerticalLayoutGroup>();
            tvV.padding = new RectOffset(0, 0, 0, 0); tvV.spacing = 0;
            tvV.childControlWidth = true; tvV.childForceExpandWidth = true;
            tvV.childControlHeight = true; tvV.childForceExpandHeight = false;

            // Top broadcast channel bar with red ● LIVE badge
            GameObject tvTopBar = new GameObject("TvTopBar");
            tvTopBar.transform.SetParent(tvScreen.transform, false);
            tvTopBar.AddComponent<RectTransform>();
            tvTopBar.AddComponent<LayoutElement>().preferredHeight = 42f;
            tvTopBar.AddComponent<Image>().color = new Color(0.08f, 0.12f, 0.20f, 1f);
            HorizontalLayoutGroup tvTopH = tvTopBar.AddComponent<HorizontalLayoutGroup>();
            tvTopH.padding = new RectOffset(14, 14, 7, 7); tvTopH.spacing = 12;
            tvTopH.childControlWidth = true; tvTopH.childControlHeight = true;
            tvTopH.childForceExpandWidth = false; tvTopH.childForceExpandHeight = true;

            GameObject livePill = new GameObject("LivePill");
            livePill.transform.SetParent(tvTopBar.transform, false);
            livePill.AddComponent<RectTransform>();
            LayoutElement lpLe = livePill.AddComponent<LayoutElement>();
            lpLe.preferredWidth = 86f; lpLe.minWidth = 86f;
            Image lpBg = livePill.AddComponent<Image>();
            if (rounded != null) { lpBg.sprite = rounded; lpBg.type = Image.Type.Sliced; }
            lpBg.color = new Color(0.80f, 0.14f, 0.16f, 1f);
            Text liveTxt = MakeText(livePill.transform, monoFont, 13, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, 26f);
            liveTxt.text = "● LIVE";
            RectTransform ltRt = liveTxt.GetComponent<RectTransform>();
            ltRt.anchorMin = Vector2.zero; ltRt.anchorMax = Vector2.one;
            ltRt.offsetMin = Vector2.zero; ltRt.offsetMax = Vector2.zero;

            tvChannelBadge = MakeText(tvTopBar.transform, monoFont, 14, FontStyle.Bold, new Color(0.88f, 0.92f, 0.98f, 1f), TextAnchor.MiddleLeft, 26f);
            tvChannelBadge.GetComponent<LayoutElement>().flexibleWidth = 1f;

            // Main broadcast body
            GameObject tvBody = new GameObject("TvBody");
            tvBody.transform.SetParent(tvScreen.transform, false);
            tvBody.AddComponent<RectTransform>();
            LayoutElement tbLe = tvBody.AddComponent<LayoutElement>();
            tbLe.flexibleHeight = 1f; tbLe.preferredHeight = 325f;
            VerticalLayoutGroup tbV = tvBody.AddComponent<VerticalLayoutGroup>();
            tbV.padding = new RectOffset(22, 22, 22, 16); tbV.spacing = 14;
            tbV.childControlWidth = true; tbV.childForceExpandWidth = true;
            tbV.childControlHeight = true; tbV.childForceExpandHeight = false;

            tvHeadlineText = MakeText(tvBody.transform, headingFont, 29, FontStyle.Bold, Color.white, TextAnchor.UpperLeft, 122f);
            tvHeadlineText.lineSpacing = 1.16f;
            MakeRule(tvBody.transform, new Color(0.80f, 0.18f, 0.20f, 0.85f), 2.5f);
            tvSublineText = MakeText(tvBody.transform, uiFont, 17, FontStyle.Normal, new Color(0.80f, 0.86f, 0.94f, 1f), TextAnchor.UpperLeft, 150f);
            tvSublineText.lineSpacing = 1.24f;

            // Bottom red/gold BREAKING NEWS chyron band
            MakeRule(tvScreen.transform, GoldTrim, 3f);
            GameObject tickerBand = new GameObject("BreakingNewsTicker");
            tickerBand.transform.SetParent(tvScreen.transform, false);
            tickerBand.AddComponent<RectTransform>();
            tickerBand.AddComponent<LayoutElement>().preferredHeight = 36f;
            tickerBand.AddComponent<Image>().color = new Color(0.72f, 0.13f, 0.15f, 1f);
            tvTickerText = MakeText(tickerBand.transform, monoFont, 13, FontStyle.Bold, new Color(1f, 0.94f, 0.72f, 1f), TextAnchor.MiddleLeft, 34f);
            tvTickerText.text = "BREAKING NEWS  ·  MDHA CORRIDOR DISPLAY";
            RectTransform tkRt = tvTickerText.GetComponent<RectTransform>();
            tkRt.anchorMin = Vector2.zero; tkRt.anchorMax = Vector2.one;
            tkRt.offsetMin = new Vector2(14f, 2f); tkRt.offsetMax = new Vector2(-14f, -2f);

            // Subtle TV bezel power LED + brand label
            Text bezelBrand = MakeText(tvBezel.transform, monoFont, 11, FontStyle.Bold, new Color(0.55f, 0.58f, 0.62f, 1f), TextAnchor.MiddleCenter, 16f);
            bezelBrand.text = "MDHA CORRIDOR DISPLAY  ·  CH-04  ●";

            // Bottom Action Row
            GameObject btnRow = new GameObject("BtnRow");
            btnRow.transform.SetParent(content.transform, false);
            btnRow.AddComponent<RectTransform>();
            btnRow.AddComponent<LayoutElement>().preferredHeight = 52f;
            HorizontalLayoutGroup bh = btnRow.AddComponent<HorizontalLayoutGroup>();
            bh.spacing = 16; bh.childControlWidth = true; bh.childControlHeight = true;
            bh.childForceExpandWidth = true; bh.childForceExpandHeight = true;

            tvSecondaryBtn = MakeButton(btnRow.transform, uiFont, rounded, "REPLAY", PaperBtn, InkPrimary, 50f, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.6f);
                Action cb = currentSecondaryCallback;
                currentPrimaryCallback = null;
                currentSecondaryCallback = null;
                CloseOverlayInternal();
                cb?.Invoke();
            });
            AddBorder(tvSecondaryBtn.gameObject, PaperBorder);
            tvSecondaryBtnLabel = tvSecondaryBtn.GetComponentInChildren<Text>();

            tvPrimaryBtn = MakeButton(btnRow.transform, uiFont, rounded, "CONTINUE TO NEXT DAY  →", AccentSage, PaperWhite, 50f, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.65f);
                Action cb = currentPrimaryCallback;
                currentPrimaryCallback = null;
                currentSecondaryCallback = null;
                CloseOverlayInternal();
                cb?.Invoke();
            });
            tvPrimaryBtnLabel = tvPrimaryBtn.GetComponentInChildren<Text>();
        }

        private static GameObject CreateParchmentShell(Transform parent, string name, float w, float h, Sprite rounded, Color bgCol, Color borderCol, out Outline outline)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            Image bg = go.AddComponent<Image>();
            if (rounded != null) { bg.sprite = rounded; bg.type = Image.Type.Sliced; }
            bg.color = bgCol;

            Shadow shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
            shadow.effectDistance = new Vector2(6f, -8f);

            outline = go.AddComponent<Outline>();
            outline.effectColor = borderCol;
            outline.effectDistance = new Vector2(2f, -2f);
            return go;
        }

        private static Image MakeRule(Transform parent, Color col, float height)
        {
            GameObject go = new GameObject("Rule");
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            LayoutElement le = go.AddComponent<LayoutElement>();
            le.preferredHeight = height; le.minHeight = height;
            Image img = go.AddComponent<Image>();
            img.color = col;
            img.raycastTarget = false;
            return img;
        }

        private static void AddBorder(GameObject go, Color borderColor)
        {
            Outline ol = go.AddComponent<Outline>();
            ol.effectColor = borderColor;
            ol.effectDistance = new Vector2(1.5f, -1.5f);
        }

        private static Text MakeText(Transform parent, Font font, int size, FontStyle style, Color color, TextAnchor align, float prefH)
        {
            GameObject go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            LayoutElement le = go.AddComponent<LayoutElement>();
            le.preferredHeight = prefH; le.minHeight = Mathf.Min(prefH, 16f);
            Text t = go.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.fontStyle = style;
            t.color = color; t.alignment = align; t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        private static Button MakeButton(Transform parent, Font font, Sprite rounded, string label, Color bgCol, Color txtCol, float height, Action onClick)
        {
            GameObject go = new GameObject("Button_" + label);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            LayoutElement le = go.AddComponent<LayoutElement>();
            le.preferredHeight = height; le.minHeight = height;
            Image img = go.AddComponent<Image>();
            if (rounded != null) { img.sprite = rounded; img.type = Image.Type.Sliced; }
            img.color = bgCol;
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.94f, 0.92f, 0.89f, 1f);
            cb.pressedColor = new Color(0.84f, 0.81f, 0.77f, 1f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            btn.onClick.AddListener(() => onClick?.Invoke());

            GameObject tGo = new GameObject("Label");
            tGo.transform.SetParent(go.transform, false);
            RectTransform trt = tGo.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(14f, 4f); trt.offsetMax = new Vector2(-14f, -4f);
            Text txt = tGo.AddComponent<Text>();
            txt.font = font; txt.fontSize = 18; txt.fontStyle = FontStyle.Bold;
            txt.color = txtCol; txt.alignment = TextAnchor.MiddleCenter;
            txt.text = label;
            return btn;
        }
    }
}
