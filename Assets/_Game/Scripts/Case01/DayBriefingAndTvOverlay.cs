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
        private static readonly Color AccentBurgundy = new Color(0.388f, 0.122f, 0.173f, 1f); // Warm Merlot Wine / Şarap Bordo (#631F2C)
        private static readonly Color AccentSage     = new Color(0.502f, 0.169f, 0.231f, 1f); // Warm Wine CTA Button (#802B3B)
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
        private Text tvGradeStampValue;
        private GameObject tvGradeStampObj;
        private readonly Text[] tvMiniBarLabels = new Text[3];
        private readonly Image[] tvMiniBarFills = new Image[3];
        private Text tvChannelBadge;
        private Text tvHeadlineText;
        private Text tvSublineText;
        private readonly Text[] tvMetricPillTexts = new Text[3];
        private Text tvPulseCommentsText;
        private Text tvNextShiftEyebrow;
        private Text tvNextShiftTitle;
        private GameObject tvNextShiftStrip;
        private Text tvTickerText;
        private Button tvPrimaryBtn;
        private Text tvPrimaryBtnLabel;
        private Button tvSecondaryBtn;
        private Text tvSecondaryBtnLabel;

        private Action currentPrimaryCallback;
        private Action currentSecondaryCallback;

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

        private DayArrivalScreen arrivalScreen;

        private IEnumerator TitleCardRoutine(int dayNumber, string dayName, string subtitle, Action onDone)
        {
            // Full-screen arrival screen: keeps the overlay "open" (clock paused, camera locked) until the player presses START.
            OpenPanel(null, "title_card");
            if (arrivalScreen == null)
            {
                arrivalScreen = GetComponent<DayArrivalScreen>();
                if (arrivalScreen == null) arrivalScreen = gameObject.AddComponent<DayArrivalScreen>();
            }
            string weekday = dayName;
            int dot = weekday != null ? weekday.IndexOf('·') : -1;
            if (dot > 0) weekday = weekday.Substring(0, dot).Trim();

            bool started = false;
            arrivalScreen.Show(dayNumber, weekday, subtitle, () =>
            {
                started = true;
                CloseOverlayInternal();
                onDone?.Invoke();
            });
            while (!started) yield return null;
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
            string buttonLabel = "START SHIFT  →",
            string newTodayNote = null)
        {
            if (CampaignStateManager.Instance != null && dayGoals != null && dayGoals.Length > 0)
            {
                CampaignStateManager.Instance.SetDayObjectives(dayNumber, dayGoals);
            }

            // Days 1-4: walk down the corridor into Room 504, sit down, then read the Daily Brief on the desk clipboard.
            // Closing the brief starts the day.
            if (dayNumber >= 1)
            {
                DailyBriefClipboard brief = DailyBriefClipboard.GetOrCreate();
                Action armBrief = () => brief.Arm(dayNumber, ferrettiQuote, newTodayNote, onStartShift);
                Action afterWalkIn = armBrief;
                // Days 2-4 start like a real morning: you walk into a dark office and switch the lights on yourself.
                OfficeAtmosphereController atmos = OfficeAtmosphereController.Instance;
                if (dayNumber >= 2 && atmos != null && DayTransitionController.Instance != null)
                {
                    atmos.SetOfficeCeilingLights(false, silent: true);
                    afterWalkIn = () => StartCoroutine(WaitForLightsThen(armBrief));
                }
                if (DayTransitionController.Instance != null) DayTransitionController.Instance.PlayWalkIn(afterWalkIn);
                else armBrief();
                return;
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
            sb.AppendLine("<b><color=#631F2C>TODAY'S OBJECTIVES</color></b>");
            if (dayGoals != null)
            {
                for (int i = 0; i < dayGoals.Length; i++)
                {
                    sb.AppendLine($"<b><color=#631F2C>[{i + 1:00}]</color></b>  {dayGoals[i].label}");
                }
            }
            briefingGoalsText.text = sb.ToString().TrimEnd();
            SoundManager.Instance?.Play("paper_rustle", 0.65f);
        }

        /// <summary>After the walk-in on Days 2-4: waits until the player switches the ceiling lights on, then runs next.</summary>
        private IEnumerator WaitForLightsThen(Action next)
        {
            OfficeAtmosphereController atmos = OfficeAtmosphereController.Instance;
            float waited = 0f;
            // the instruction lives in the top-left guide, not in the middle of the screen.
            if (atmos != null && !atmos.IsOfficeCeilingLightOn)
                CaseZeroHUD.PushGuide("lights", "Switch on the lights||The switch is next to the door, on your left");
            while (atmos != null && !atmos.IsOfficeCeilingLightOn && waited < 120f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            CaseZeroHUD.PopGuide("lights");
            // Never block the day: after two minutes the lights come on by themselves.
            if (atmos != null && !atmos.IsOfficeCeilingLightOn) atmos.SetOfficeCeilingLights(true);
            yield return new WaitForSecondsRealtime(0.4f);
            next?.Invoke();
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
            DayTransitionController dt = DayTransitionController.Instance;
            bool ownWalk = dt != null && !dt.IsPlaying && !dt.IsHoldingBlack;
            Action primary = onPrimary;
            Action secondary = onSecondary;
            if (ownWalk)
            {
                // We walked out for this report: lift the black screen once the player has chosen.
                primary = () => { onPrimary?.Invoke(); dt.ReleaseBlack(0.6f); };
                if (onSecondary != null) secondary = () => { onSecondary.Invoke(); dt.ReleaseBlack(0.6f); };
                dt.PlayWalkOutThen(() => ShowEndOfDayReport(completedDay, reportBodyRichText, tvChannel, tvHeadline, tvSubline,
                    primaryButtonLabel, primary, secondaryButtonLabel, secondary));
                return;
            }
            ShowEndOfDayReport(completedDay, reportBodyRichText, tvChannel, tvHeadline, tvSubline, primaryButtonLabel, primary, secondaryButtonLabel, secondary);
        }

        private void ShowEndOfDayReport(
            int completedDay,
            string reportBodyRichText,
            string tvChannel,
            string tvHeadline,
            string tvSubline,
            string primaryButtonLabel,
            Action onPrimary,
            string secondaryButtonLabel,
            Action onSecondary)
        {
            DayReportData data = BuildDayReport(completedDay, reportBodyRichText, tvChannel, tvHeadline, tvSubline, primaryButtonLabel, secondaryButtonLabel);
            DayEndReportScreen.GetOrCreate().Show(data, onPrimary, onSecondary);
        }

        private static readonly string[] WeekDayNames = { "MONDAY", "TUESDAY", "WEDNESDAY", "THURSDAY", "FRIDAY" };

        /// <summary>Report content for Days 1-3, read from the live shift/campaign state.</summary>
        private static DayReportData BuildDayReport(int day, string reportRich, string tvChannel, string tvHeadline, string tvSubline,
            string primaryLabel, string secondaryLabel)
        {
            string grade = ParseGrade(reportRich);
            CampaignStateManager cs = CampaignStateManager.Instance;
            var d = new DayReportData
            {
                day = day,
                eyebrow = $"{WeekDayNames[Mathf.Clamp(day, 0, 4)]}  ·  DAY {day}",
                title = $"Day {day} Complete",
                sealText = string.IsNullOrEmpty(grade) ? "DONE" : "GRADE " + grade,
                tvChannel = string.IsNullOrEmpty(tvChannel) ? "Medora Live" : tvChannel,
                tvHeadline = (tvHeadline ?? "").Trim('"', ' '),
                primaryLabel = CleanLabel(primaryLabel),
                secondaryLabel = string.IsNullOrEmpty(secondaryLabel) ? null : CleanLabel(secondaryLabel),
                ferrettiLine = DayReportData.FerrettiForGrade(grade)
            };

            // Split "Tomorrow ..." out of the TV text
            string story = tvSubline ?? "";
            int tom = story.IndexOf("Tomorrow", StringComparison.OrdinalIgnoreCase);
            if (tom > 0)
            {
                string t = story.Substring(tom).Trim();
                int colon = t.IndexOf(':');
                d.tomorrow = colon > 0 ? t.Substring(colon + 1).Trim().TrimEnd('.') : t;
                story = story.Substring(0, tom).Trim();
            }
            d.tvBody = story;

            bool Done(string id) => cs != null && cs.IsObjectiveCompleted(id);
            DayReportData.Card Card(string tab, string title, bool ok, string okStamp, string note) => new DayReportData.Card
            {
                tab = tab, title = title, stamp = ok ? okStamp : "OPEN", color = ok ? DayReportData.Green : DayReportData.Grey, note = ok ? note : "Not finished today"
            };
            var (doneCount, totalCount) = cs != null ? cs.GetObjectiveCounts() : (0, 0);

            if (day == 1)
            {
                d.subtitle = "Case 01: Alex Moretti and the anonymous blog";
                d.tvImage = Resources.Load<Texture2D>("Sites/site_f3");
                var sm = Case01ShiftManager.Instance;
                int files = sm != null ? sm.FilesAuditedCount : 0;
                d.cards.Add(Card("CASE 01", "Alex's blog", Done("d1_objection") || Done("d1_audit_shift"), "UNVERIFIED", "The rumor didn't hold up"));
                d.cards.Add(Card("WEBSITES", "Nine VitaPulse sites", files >= 9, $"{files}/9 CHECKED", files >= 9 ? "All stamped" : "Some left"));
                d.cards.Add(Card("EVIDENCE", "The hidden ad", Done("d1_banner"), "FOUND", "NovaSleep banner on the blog"));
                d.stats.Add(new DayReportData.Stat { value = files, suffix = "/9", label = "websites checked" });
                d.stats.Add(new DayReportData.Stat { value = sm != null ? sm.Citations : 0, suffix = "", label = "citations" });
                d.stats.Add(new DayReportData.Stat { value = sm != null ? sm.MalwareBlockedCount : 0, suffix = "", label = "pop-ups blocked" });
                d.stats.Add(new DayReportData.Stat { value = cs != null ? Mathf.RoundToInt(cs.RumorMeter) : 0, suffix = "%", label = "rumor level" });
                if (sm != null) d.bonusLine = sm.BuildBonusSummary();
                (int reported, int arrived, int fellFor) ph = Case01DesktopApps.Instance != null ? Case01DesktopApps.Instance.GetPhishingStats() : (0, 0, 0);
                if (sm != null)
                {
                    d.securityLine =
                        $"Pop-ups closed safely: <b>{sm.MalwareBlockedCount}</b>     ·     " +
                        $"Phishing mails reported: <b>{ph.reported}/{ph.arrived}</b>     ·     " +
                        (sm.InfectionsCount == 0 ? "<color=#1F5E48><b>No viruses got in</b></color>" : $"Viruses: <b>{sm.InfectionsCount}</b> got in, <b>{sm.MalwarePurgedCount}</b> cleaned");
                    if (sm.FinishedFast)
                        d.ferrettiLine = $"All nine sites done by {sm.CompletedClockText}. That was fast, and still careful. Well done.";
                }
            }
            else if (day == 2)
            {
                d.subtitle = "Case 02: Sofia Romano and the viral reel";
                d.tvImage = Resources.Load<Texture2D>("Sites/site_f2");
                d.cards.Add(Card("REEL", "Giulia's viral reel", Done("d2_reel"), "PAID AD", "Popular isn't proven"));
                d.cards.Add(Card("LUNCH", "Luca's search results", Done("d2_cafe"), "ADS FOUND", "Caffè Aurora"));
                d.cards.Add(Card("ACCOUNT", "Sofia's VitaPulse permissions", Done("d2_permissions"), "FIXED", "Only what's needed"));
                AddSofiaShiftStats(d, doneCount, totalCount);
            }
            else
            {
                d.subtitle = "Case 03: Daniel Conti and the hospital screenshot";
                d.tvImage = Resources.Load<Texture2D>("Sites/site_f7");
                d.cards.Add(Card("PORTAL", "San Rocco's real site", Done("d3_portal"), "FOUND", "Check the address"));
                d.cards.Add(Card("SCREENSHOT", "The 'approval' image", Done("d3_difference"), "ALTERED", "Three changes spotted"));
                d.cards.Add(Card("FORWARD", "Marta's message chain", Done("d3_marta"), "TRACED", "Back to Clickora"));
                AddSofiaShiftStats(d, doneCount, totalCount);
            }

            // optional curiosity points and the Clickora trail on Days 2-3
            if (day >= 2 && cs != null)
            {
                string bonus = cs.BuildBonusSummary(day);
                string trail = cs.ClueCount > 0 ? $"Clickora trail {cs.ClueCount}/{CampaignStateManager.ClickoraClueTotal}" : "";
                if (!string.IsNullOrEmpty(bonus) || !string.IsNullOrEmpty(trail))
                    d.bonusLine = string.IsNullOrEmpty(bonus) ? trail : (string.IsNullOrEmpty(trail) ? bonus : bonus + "     ·     " + trail);
            }

            // End-of-day difficulty review (one step at most, announced here)
            PersonalizationManager pm = PersonalizationManager.Instance;
            if (pm != null) d.difficultyLine = pm.AdjustTierAtDayEnd(grade);
            return d;
        }

        private static void AddSofiaShiftStats(DayReportData d, int done, int total)
        {
            var shift = HealthFiles.Day2.SofiaShift.Instance;
            d.stats.Add(new DayReportData.Stat { value = done, suffix = "/" + total, label = "goals done" });
            d.stats.Add(new DayReportData.Stat { value = shift != null ? shift.Mistakes : 0, suffix = "", label = "mistakes" });
            d.stats.Add(new DayReportData.Stat { value = CampaignStateManager.Instance != null ? Mathf.RoundToInt(CampaignStateManager.Instance.RumorMeter) : 0, suffix = "%", label = "rumor level" });
            int minutes = shift != null ? Mathf.FloorToInt(shift.ClockMinutes) : 17 * 60;
            d.stats.Add(new DayReportData.Stat { value = minutes / 60, suffix = $":{minutes % 60:00}", label = "closing time" });
        }

        private static string ParseGrade(string report)
        {
            if (string.IsNullOrEmpty(report)) return "";
            int idx = report.IndexOf("Shift Grade:", StringComparison.OrdinalIgnoreCase);
            if (idx < 0) return "";
            string tail = report.Substring(idx + 12).Replace("<b>", "").Replace("</b>", "").Trim();
            int stop = tail.IndexOfAny(new[] { ' ', '\n', '\r', '·', '•', '<' });
            string g = (stop > 0 ? tail.Substring(0, stop) : tail).Trim();
            return g.Length >= 1 && g.Length <= 2 ? g.ToUpperInvariant() : "";
        }

        private static string CleanLabel(string label)
        {
            if (string.IsNullOrEmpty(label)) return "CONTINUE";
            return label.Replace("→", "").Trim();
        }

        private void ShowHallwayTvPanel(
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
            tvTickerText.text = $"EVENING DISPATCH   ·   MDHA CORRIDOR MONITOR   ·   {tvChannel.ToUpperInvariant()}";
            tvPrimaryBtnLabel.text = primaryButtonLabel;

            // 1. Parse Shift Grade for tilted seal stamp (e.g. "Shift Grade: <b>B</b>" or Day 0 "CERT")
            string parsedGrade = completedDay == 0 ? "CERT" : "A";
            if (!string.IsNullOrEmpty(reportBodyRichText))
            {
                int idx = reportBodyRichText.IndexOf("Shift Grade:", StringComparison.OrdinalIgnoreCase);
                if (idx >= 0)
                {
                    string tail = reportBodyRichText.Substring(idx + 12);
                    tail = tail.Replace("<b>", "").Replace("</b>", "").Trim();
                    if (tail.Length > 0)
                    {
                        int stop = tail.IndexOfAny(new[] { ' ', '\n', '\r', '·', '•', '<' });
                        string g = (stop > 0 ? tail.Substring(0, stop) : tail).Trim();
                        if (g.Length >= 1 && g.Length <= 4) parsedGrade = g.ToUpperInvariant();
                    }
                }
            }
            if (tvGradeStampValue != null) tvGradeStampValue.text = parsedGrade;
            if (tvGradeStampObj != null) tvGradeStampObj.SetActive(true);

            // 2. Live Mini Metric Bars (Rumor / Reliability / Privacy)
            int rumorPct = CampaignStateManager.Instance != null ? Mathf.RoundToInt(CampaignStateManager.Instance.RumorMeter) : 20;
            int relScore = PersonalizationManager.Instance != null ? PersonalizationManager.Instance.reliabilityScore : 60;
            int privScore = PersonalizationManager.Instance != null ? PersonalizationManager.Instance.privacyScore : 60;
            int[] barVals = { Mathf.Clamp(rumorPct, 0, 100), Mathf.Clamp(relScore, 0, 100), Mathf.Clamp(privScore, 0, 100) };
            string[] barNames = { $"RUMOR  {barVals[0]}%", $"REL  {barVals[1]}", $"PRIV  {barVals[2]}" };
            for (int b = 0; b < 3; b++)
            {
                if (tvMiniBarLabels[b] != null) tvMiniBarLabels[b].text = barNames[b];
                if (tvMiniBarFills[b] != null) tvMiniBarFills[b].rectTransform.anchorMax = new Vector2(Mathf.Clamp01(barVals[b] / 100f), 1f);
            }

            // 3. Split any "Tomorrow ..." line out of tvSubline into the golden Next Shift Hook strip
            string mainStory = tvSubline ?? "";
            string nextLead = "";
            if (!string.IsNullOrEmpty(mainStory))
            {
                int tomIdx = mainStory.IndexOf("Tomorrow", StringComparison.OrdinalIgnoreCase);
                if (tomIdx > 0)
                {
                    nextLead = mainStory.Substring(tomIdx).Trim();
                    mainStory = mainStory.Substring(0, tomIdx).Trim();
                }
            }
            tvSublineText.text = mainStory;

            if (tvNextShiftStrip != null)
            {
                if (string.IsNullOrEmpty(nextLead) && completedDay == 0)
                {
                    nextLead = "Day 1 · Tuesday: Alex Moretti — First Live Investigation";
                }
                bool showNext = !string.IsNullOrEmpty(nextLead);
                tvNextShiftStrip.SetActive(showNext);
                if (showNext)
                {
                    int colon = nextLead.IndexOf(':');
                    if (colon > 0 && colon < nextLead.Length - 1)
                    {
                        if (tvNextShiftEyebrow != null) tvNextShiftEyebrow.text = "NEXT SHIFT  ·  " + nextLead.Substring(0, colon).ToUpperInvariant();
                        if (tvNextShiftTitle != null) tvNextShiftTitle.text = nextLead.Substring(colon + 1).Trim();
                    }
                    else
                    {
                        if (tvNextShiftEyebrow != null) tvNextShiftEyebrow.text = $"NEXT SHIFT  ·  DAY {completedDay + 1}";
                        if (tvNextShiftTitle != null) tvNextShiftTitle.text = nextLead;
                    }
                }
            }

            // 4. Day-specific Trend Metric Badges + 2 Citizen Comments
            string[] mTags;
            string comments;
            if (completedDay == 0)
            {
                mTags = new[] { "▲ 480K SHARES", "OVERNIGHT SPIKE", "DATA RUMOR" };
                comments = "<b><color=#631F2C>@alex_moretti:</color></b>  \"Wait — is VitaPulse really selling our sleep logs?\"\n" +
                           "<b><color=#1B6B4D>@medora_clinic:</color></b>  \"Check the official MDHA bulletin before panicking.\"";
            }
            else if (completedDay == 1)
            {
                mTags = new[] { "▲ 2.1M VIEWS", "+340% TONIGHT", "REEL VIRAL" };
                comments = "<b><color=#631F2C>@medora_mom:</color></b>  \"Finally slept 8 hours! Ordered 2 bands tonight.\"\n" +
                           "<b><color=#1B6B4D>@skeptic_md:</color></b>  \"Wait — is there a hidden sponsor tag on that reel?\"";
            }
            else if (completedDay == 2)
            {
                // Day 2 evening: the San Rocco "approval" screenshot that becomes Daniel's case on Day 3.
                mTags = new[] { "▲ 14K FORWARDS", "FAMILY CHATS", "SCREENSHOT" };
                comments = "<b><color=#631F2C>@d_conti_math:</color></b>  \"Even San Rocco approves it! My cousin sent me the screenshot.\"\n" +
                           "<b><color=#1B6B4D>@health_watch:</color></b>  \"A screenshot is not a source. Check the hospital's own website.\"";
            }
            else
            {
                mTags = new[] { "▲ CITYWIDE", "BOARD BRIEF", "FINAL HEARING" };
                comments = "<b><color=#631F2C>@medora_daily:</color></b>  \"MDHA investigators prepare final ruling on VitaPulse.\"\n" +
                           "<b><color=#1B6B4D>@citizen_504:</color></b>  \"We just want the verified truth before Friday.\"";
            }
            for (int m = 0; m < 3; m++)
            {
                if (tvMetricPillTexts[m] != null) tvMetricPillTexts[m].text = mTags[m];
            }
            if (tvPulseCommentsText != null) tvPulseCommentsText.text = comments;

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
            overlayCanvas.pixelPerfect = true;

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

            titleSkipBtn = MakeButton(btnWrap.transform, uiFont, rounded, "CONTINUE  →", AccentBurgundy, PaperWhite, 44f, () => { });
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
            Color warmInk   = new Color(0.11f, 0.08f, 0.09f, 1f);
            Color warmCream = new Color(0.980f, 0.965f, 0.933f, 1f);

            briefingPanel = CreateParchmentShell(parent, "MorningBriefingPanel", 1140f, 675f, rounded, PaperBase, PaperBorder, out _);

            VerticalLayoutGroup outerV = briefingPanel.AddComponent<VerticalLayoutGroup>();
            outerV.padding = new RectOffset(0, 0, 0, 0); outerV.spacing = 0;
            outerV.childControlWidth = true; outerV.childForceExpandWidth = true;
            outerV.childControlHeight = true; outerV.childForceExpandHeight = false;

            // Fixed 46px Wine Meeting Room Header Strip
            GameObject topStrip = new GameObject("BriefingRibbon");
            topStrip.transform.SetParent(briefingPanel.transform, false);
            topStrip.AddComponent<RectTransform>();
            LayoutElement tsLe = topStrip.AddComponent<LayoutElement>();
            tsLe.minHeight = 46f; tsLe.preferredHeight = 46f; tsLe.flexibleHeight = 0f;
            topStrip.AddComponent<Image>().color = AccentBurgundy;
            HorizontalLayoutGroup tsH = topStrip.AddComponent<HorizontalLayoutGroup>();
            tsH.padding = new RectOffset(28, 28, 4, 4); tsH.spacing = 12;
            tsH.childControlWidth = true; tsH.childControlHeight = true;
            tsH.childForceExpandWidth = false; tsH.childForceExpandHeight = true;

            briefingDayBadge = MakeText(topStrip.transform, monoFont, 15, FontStyle.Bold, warmCream, TextAnchor.MiddleLeft, 36f);
            briefingDayBadge.GetComponent<LayoutElement>().flexibleWidth = 1f;

            Text mbTag = MakeText(topStrip.transform, monoFont, 12, FontStyle.Bold, new Color(0.95f, 0.80f, 0.48f, 1f), TextAnchor.MiddleRight, 36f);
            mbTag.text = "MORNING BRIEFING";
            LayoutElement mbtLe = mbTag.GetComponent<LayoutElement>();
            mbtLe.minWidth = 160f; mbtLe.preferredWidth = 170f; mbtLe.flexibleWidth = 0f;

            MakeRule(briefingPanel.transform, GoldTrim, 2.5f);

            GameObject content = new GameObject("BriefingContent");
            content.transform.SetParent(briefingPanel.transform, false);
            content.AddComponent<RectTransform>();
            LayoutElement cLe = content.AddComponent<LayoutElement>();
            cLe.flexibleHeight = 1f; cLe.preferredHeight = 615f;
            VerticalLayoutGroup v = content.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(30, 30, 18, 18); v.spacing = 14;
            v.childControlWidth = true; v.childForceExpandWidth = true;
            v.childControlHeight = true; v.childForceExpandHeight = false;

            briefingHeaderText = MakeText(content.transform, headingFont, 26, FontStyle.Bold, warmInk, TextAnchor.MiddleLeft, 36f);
            briefingHeaderText.GetComponent<LayoutElement>().flexibleHeight = 0f;
            MakeRule(content.transform, PaperBorder, 1.5f);

            // 2 Spacious Side-by-Side Columns: Left = Ferretti Portrait + Quote | Right = Numbered Objectives Checklist
            GameObject splitRow = new GameObject("BriefingColumns");
            splitRow.transform.SetParent(content.transform, false);
            splitRow.AddComponent<RectTransform>();
            LayoutElement srLe = splitRow.AddComponent<LayoutElement>();
            srLe.flexibleHeight = 1f; srLe.preferredHeight = 458f;
            HorizontalLayoutGroup sh = splitRow.AddComponent<HorizontalLayoutGroup>();
            sh.spacing = 20; sh.childControlWidth = true; sh.childControlHeight = true;
            sh.childForceExpandWidth = false; sh.childForceExpandHeight = true;

            // LEFT COLUMN (55% width): Crisp Ivory Director Briefing Card
            GameObject leftCol = new GameObject("QuoteBox");
            leftCol.transform.SetParent(splitRow.transform, false);
            leftCol.AddComponent<RectTransform>();
            LayoutElement lcLe = leftCol.AddComponent<LayoutElement>();
            lcLe.minWidth = 0f; lcLe.preferredWidth = 0f; lcLe.flexibleWidth = 0.55f;
            Image qBg = leftCol.AddComponent<Image>();
            if (rounded != null) { qBg.sprite = rounded; qBg.type = Image.Type.Sliced; }
            qBg.color = warmCream;
            AddBorder(leftCol, PaperBorder);
            Shadow qSh = leftCol.AddComponent<Shadow>();
            qSh.effectColor = new Color(0f, 0f, 0f, 0.12f); qSh.effectDistance = new Vector2(2f, -3f);

            VerticalLayoutGroup lv = leftCol.AddComponent<VerticalLayoutGroup>();
            lv.padding = new RectOffset(22, 22, 14, 14); lv.spacing = 10;
            lv.childControlWidth = true; lv.childForceExpandWidth = true;
            lv.childControlHeight = true; lv.childForceExpandHeight = false;

            // Compact 1:1 Square Portrait + Speaker Title Row
            GameObject spkRow = new GameObject("SpeakerRow");
            spkRow.transform.SetParent(leftCol.transform, false);
            spkRow.AddComponent<RectTransform>();
            LayoutElement spkRowLe = spkRow.AddComponent<LayoutElement>();
            spkRowLe.minHeight = 76f; spkRowLe.preferredHeight = 76f; spkRowLe.flexibleHeight = 0f;
            HorizontalLayoutGroup spkH = spkRow.AddComponent<HorizontalLayoutGroup>();
            spkH.spacing = 14; spkH.childAlignment = TextAnchor.MiddleLeft;
            spkH.childControlWidth = true; spkH.childControlHeight = false;
            spkH.childForceExpandWidth = false; spkH.childForceExpandHeight = false;

            GameObject pWrap = new GameObject("FerrettiPortraitWrap");
            pWrap.transform.SetParent(spkRow.transform, false);
            pWrap.AddComponent<RectTransform>().sizeDelta = new Vector2(74f, 74f);
            LayoutElement pwLe = pWrap.AddComponent<LayoutElement>();
            pwLe.minWidth = 74f; pwLe.preferredWidth = 74f; pwLe.flexibleWidth = 0f;
            pwLe.minHeight = 74f; pwLe.preferredHeight = 74f; pwLe.flexibleHeight = 0f;
            pWrap.AddComponent<Image>().color = PaperWhite;
            AddBorder(pWrap, PaperBorder);

            GameObject pr = new GameObject("Portrait");
            pr.transform.SetParent(pWrap.transform, false);
            RectTransform prRt = pr.AddComponent<RectTransform>();
            prRt.anchorMin = Vector2.zero; prRt.anchorMax = Vector2.one;
            prRt.offsetMin = new Vector2(3f, 3f); prRt.offsetMax = new Vector2(-3f, -3f);
            briefingPortrait = pr.AddComponent<RawImage>();
            AspectRatioFitter bArf = pr.AddComponent<AspectRatioFitter>();
            bArf.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            bArf.aspectRatio = 1f;

            briefingSpeakerText = MakeText(spkRow.transform, monoFont, 13, FontStyle.Bold, AccentBurgundy, TextAnchor.MiddleLeft, 54f);
            briefingSpeakerText.lineSpacing = 1.25f;
            briefingSpeakerText.GetComponent<LayoutElement>().flexibleWidth = 1f;

            MakeRule(leftCol.transform, new Color(0.76f, 0.60f, 0.28f, 0.50f), 1.5f);

            briefingQuoteText = MakeText(leftCol.transform, uiFont, 19, FontStyle.Normal, new Color(0.06f, 0.04f, 0.05f, 1f), TextAnchor.UpperLeft, 330f);
            briefingQuoteText.lineSpacing = 1.30f;
            briefingQuoteText.resizeTextForBestFit = true;
            briefingQuoteText.resizeTextMinSize = 15;
            briefingQuoteText.resizeTextMaxSize = 19;
            briefingQuoteText.verticalOverflow = VerticalWrapMode.Truncate;
            briefingQuoteText.GetComponent<LayoutElement>().flexibleHeight = 1f;

            // RIGHT COLUMN (45% width): Numbered Objectives Checklist Card with Wine Top Stripe
            GameObject rightCol = new GameObject("GoalsBox");
            rightCol.transform.SetParent(splitRow.transform, false);
            rightCol.AddComponent<RectTransform>();
            LayoutElement rcLe = rightCol.AddComponent<LayoutElement>();
            rcLe.minWidth = 0f; rcLe.preferredWidth = 0f; rcLe.flexibleWidth = 0.45f;
            Image gBg = rightCol.AddComponent<Image>();
            if (rounded != null) { gBg.sprite = rounded; gBg.type = Image.Type.Sliced; }
            gBg.color = PaperWhite;
            AddBorder(rightCol, PaperBorder);
            Shadow gSh = rightCol.AddComponent<Shadow>();
            gSh.effectColor = new Color(0f, 0f, 0f, 0.12f); gSh.effectDistance = new Vector2(2f, -3f);

            VerticalLayoutGroup rv = rightCol.AddComponent<VerticalLayoutGroup>();
            rv.padding = new RectOffset(0, 0, 0, 0); rv.spacing = 0;
            rv.childControlWidth = true; rv.childForceExpandWidth = true;
            rv.childControlHeight = true; rv.childForceExpandHeight = false;

            MakeRule(rightCol.transform, AccentBurgundy, 4f);

            GameObject gInner = new GameObject("GoalsInner");
            gInner.transform.SetParent(rightCol.transform, false);
            gInner.AddComponent<RectTransform>();
            gInner.AddComponent<LayoutElement>().flexibleHeight = 1f;
            VerticalLayoutGroup gv = gInner.AddComponent<VerticalLayoutGroup>();
            gv.padding = new RectOffset(22, 22, 16, 14); gv.spacing = 10;
            gv.childControlWidth = true; gv.childForceExpandWidth = true;
            gv.childControlHeight = true; gv.childForceExpandHeight = false;

            briefingGoalsText = MakeText(gInner.transform, uiFont, 17, FontStyle.Normal, new Color(0.06f, 0.04f, 0.05f, 1f), TextAnchor.UpperLeft, 340f);
            briefingGoalsText.lineSpacing = 1.44f;
            briefingGoalsText.resizeTextForBestFit = true;
            briefingGoalsText.resizeTextMinSize = 14;
            briefingGoalsText.resizeTextMaxSize = 17;
            briefingGoalsText.verticalOverflow = VerticalWrapMode.Truncate;
            briefingGoalsText.GetComponent<LayoutElement>().flexibleHeight = 1f;

            MakeRule(gInner.transform, new Color(0.76f, 0.68f, 0.58f, 0.75f), 1f);
            Text hudNote = MakeText(gInner.transform, monoFont, 11, FontStyle.Bold, new Color(0.42f, 0.34f, 0.35f, 1f), TextAnchor.MiddleLeft, 20f);
            hudNote.text = "●  Added automatically to your HUD tracker";
            hudNote.GetComponent<LayoutElement>().flexibleHeight = 0f;

            // Balanced Footer Row: Left Shift Hours | Right Sleek Wine CTA Button
            GameObject footRow = new GameObject("BriefingFooter");
            footRow.transform.SetParent(content.transform, false);
            footRow.AddComponent<RectTransform>();
            LayoutElement frLe = footRow.AddComponent<LayoutElement>();
            frLe.minHeight = 46f; frLe.preferredHeight = 46f; frLe.flexibleHeight = 0f;
            HorizontalLayoutGroup fh = footRow.AddComponent<HorizontalLayoutGroup>();
            fh.spacing = 16; fh.childAlignment = TextAnchor.MiddleLeft;
            fh.childControlWidth = true; fh.childForceExpandWidth = false;
            fh.childControlHeight = false; fh.childForceExpandHeight = false;

            Text shiftHrs = MakeText(footRow.transform, monoFont, 13, FontStyle.Bold, new Color(0.36f, 0.28f, 0.30f, 1f), TextAnchor.MiddleLeft, 36f);
            shiftHrs.text = "SHIFT HOURS:  09:00 – 17:00  ·  MDHA ROOM 504";
            shiftHrs.GetComponent<LayoutElement>().flexibleWidth = 1f;

            briefingStartBtn = MakeButton(footRow.transform, uiFont, rounded, "START SHIFT  →", AccentSage, warmCream, 44f, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.65f);
                Action cb = currentPrimaryCallback;
                currentPrimaryCallback = null;
                CloseOverlayInternal();
                cb?.Invoke();
            });
            briefingStartBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(290f, 44f);
            LayoutElement bsLe = briefingStartBtn.GetComponent<LayoutElement>();
            bsLe.minWidth = 280f; bsLe.preferredWidth = 296f; bsLe.flexibleWidth = 0f;
            bsLe.minHeight = 44f; bsLe.preferredHeight = 44f; bsLe.flexibleHeight = 0f;
            AddBorder(briefingStartBtn.gameObject, new Color(0.76f, 0.60f, 0.28f, 0.72f));
            briefingStartBtnLabel = briefingStartBtn.GetComponentInChildren<Text>();
            if (briefingStartBtnLabel != null) briefingStartBtnLabel.fontSize = 15;
        }

        private void BuildHallwayTvPanel(Transform parent, Sprite rounded)
        {
            tvPanel = CreateParchmentShell(parent, "HallwayTvPanel", 1140f, 690f, rounded, PaperBase, PaperBorder, out _);

            VerticalLayoutGroup outerV = tvPanel.AddComponent<VerticalLayoutGroup>();
            outerV.padding = new RectOffset(0, 0, 0, 0); outerV.spacing = 0;
            outerV.childControlWidth = true; outerV.childForceExpandWidth = true;
            outerV.childControlHeight = true; outerV.childForceExpandHeight = false;

            // Warm Merlot Wine Corridor Debrief Ribbon
            Color execPlum = AccentBurgundy;
            Color execBtn  = AccentSage;
            Color warmInk  = new Color(0.11f, 0.08f, 0.09f, 1f);
            Color warmCream = new Color(0.980f, 0.965f, 0.933f, 1f);

            GameObject topStrip = new GameObject("TvRibbon");
            topStrip.transform.SetParent(tvPanel.transform, false);
            topStrip.AddComponent<RectTransform>();
            topStrip.AddComponent<LayoutElement>().preferredHeight = 46f;
            topStrip.AddComponent<Image>().color = execPlum;
            tvHeaderText = MakeText(topStrip.transform, monoFont, 16, FontStyle.Bold, PaperWhite, TextAnchor.MiddleLeft, 44f);
            RectTransform thRt = tvHeaderText.GetComponent<RectTransform>();
            thRt.anchorMin = Vector2.zero; thRt.anchorMax = Vector2.one;
            thRt.offsetMin = new Vector2(28f, 4f); thRt.offsetMax = new Vector2(-28f, -4f);

            MakeRule(tvPanel.transform, GoldTrim, 3f);

            GameObject content = new GameObject("TvContent");
            content.transform.SetParent(tvPanel.transform, false);
            content.AddComponent<RectTransform>();
            LayoutElement cLe = content.AddComponent<LayoutElement>();
            cLe.flexibleHeight = 1f; cLe.preferredHeight = 630f;
            VerticalLayoutGroup v = content.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(28, 28, 20, 20); v.spacing = 16;
            v.childControlWidth = true; v.childForceExpandWidth = true;
            v.childControlHeight = true; v.childForceExpandHeight = false;

            // Split Row: Left = Warm Parchment 17:00 Shift Report Receipt | Right = Warm Editorial Evening Dispatch Display
            GameObject split = new GameObject("SplitRow");
            split.transform.SetParent(content.transform, false);
            split.AddComponent<RectTransform>();
            LayoutElement sLe = split.AddComponent<LayoutElement>();
            sLe.preferredHeight = 510f; sLe.flexibleHeight = 1f;
            HorizontalLayoutGroup sh = split.AddComponent<HorizontalLayoutGroup>();
            sh.spacing = 22; sh.childControlWidth = true; sh.childControlHeight = true;
            sh.childForceExpandWidth = true; sh.childForceExpandHeight = true;

            // LEFT: 17:00 SHIFT REPORT Parchment Receipt (compact spacing so all lines fit cleanly with ZERO overflow!)
            GameObject repCard = new GameObject("EveningReportCard");
            repCard.transform.SetParent(split.transform, false);
            repCard.AddComponent<RectTransform>();
            Image repBg = repCard.AddComponent<Image>();
            if (rounded != null) { repBg.sprite = rounded; repBg.type = Image.Type.Sliced; }
            repBg.color = PaperWhite;
            AddBorder(repCard, PaperBorder);
            Shadow repSh = repCard.AddComponent<Shadow>();
            repSh.effectColor = new Color(0f, 0f, 0f, 0.14f); repSh.effectDistance = new Vector2(3f, -4f);

            VerticalLayoutGroup rv = repCard.AddComponent<VerticalLayoutGroup>();
            rv.padding = new RectOffset(0, 0, 0, 10); rv.spacing = 0;
            rv.childControlWidth = true; rv.childForceExpandWidth = true;
            rv.childControlHeight = true; rv.childForceExpandHeight = false;

            GameObject repHdr = new GameObject("ReceiptHeader");
            repHdr.transform.SetParent(repCard.transform, false);
            repHdr.AddComponent<RectTransform>();
            repHdr.AddComponent<LayoutElement>().preferredHeight = 38f;
            repHdr.AddComponent<Image>().color = PaperCard;
            tvReportStampText = MakeText(repHdr.transform, monoFont, 13, FontStyle.Bold, execPlum, TextAnchor.MiddleCenter, 36f);
            RectTransform rsRt = tvReportStampText.GetComponent<RectTransform>();
            rsRt.anchorMin = Vector2.zero; rsRt.anchorMax = Vector2.one;
            rsRt.offsetMin = new Vector2(12f, 2f); rsRt.offsetMax = new Vector2(-12f, -2f);

            MakeRule(repCard.transform, PaperBorder, 1.5f);

            GameObject repBodyWrap = new GameObject("ReportBodyWrap");
            repBodyWrap.transform.SetParent(repCard.transform, false);
            repBodyWrap.AddComponent<RectTransform>();
            LayoutElement rbwLe = repBodyWrap.AddComponent<LayoutElement>();
            rbwLe.flexibleHeight = 1f; rbwLe.preferredHeight = 385f;
            VerticalLayoutGroup rbv = repBodyWrap.AddComponent<VerticalLayoutGroup>();
            rbv.padding = new RectOffset(20, 20, 12, 8);
            rbv.childControlWidth = true; rbv.childControlHeight = true;
            tvReportText = MakeText(repBodyWrap.transform, uiFont, 15, FontStyle.Normal, warmInk, TextAnchor.UpperLeft, 360f);
            tvReportText.lineSpacing = 1.14f;

            // Tilted Shift Grade Stamp Seal (top-right inside report card)
            tvGradeStampObj = new GameObject("GradeStampSeal");
            tvGradeStampObj.transform.SetParent(repCard.transform, false);
            RectTransform gsRt = tvGradeStampObj.AddComponent<RectTransform>();
            tvGradeStampObj.AddComponent<LayoutElement>().ignoreLayout = true;
            gsRt.anchorMin = new Vector2(1f, 1f); gsRt.anchorMax = new Vector2(1f, 1f);
            gsRt.pivot = new Vector2(1f, 1f);
            gsRt.anchoredPosition = new Vector2(-10f, -44f);
            gsRt.sizeDelta = new Vector2(86f, 50f);
            gsRt.localRotation = Quaternion.Euler(0f, 0f, 7f);
            Image gsBg = tvGradeStampObj.AddComponent<Image>();
            if (rounded != null) { gsBg.sprite = rounded; gsBg.type = Image.Type.Sliced; }
            gsBg.color = new Color(0.98f, 0.96f, 0.93f, 0.92f);
            gsBg.raycastTarget = false;
            Outline gsOl = tvGradeStampObj.AddComponent<Outline>();
            gsOl.effectColor = new Color(0.388f, 0.122f, 0.173f, 0.78f); gsOl.effectDistance = new Vector2(2f, -2f);
            VerticalLayoutGroup gsV = tvGradeStampObj.AddComponent<VerticalLayoutGroup>();
            gsV.padding = new RectOffset(4, 4, 4, 4); gsV.spacing = 0;
            gsV.childControlWidth = true; gsV.childForceExpandWidth = true;
            gsV.childControlHeight = true; gsV.childForceExpandHeight = false;
            Text gsLbl = MakeText(tvGradeStampObj.transform, monoFont, 10, FontStyle.Bold, execPlum, TextAnchor.MiddleCenter, 14f);
            gsLbl.text = "SHIFT GRADE";
            tvGradeStampValue = MakeText(tvGradeStampObj.transform, headingFont, 24, FontStyle.Bold, execPlum, TextAnchor.MiddleCenter, 30f);
            tvGradeStampValue.text = "B";

            // Bottom Mini Metric Bars inside Left Report (RUMOR / REL / PRIV)
            MakeRule(repCard.transform, new Color(0.76f, 0.68f, 0.58f, 0.75f), 1f);
            GameObject miniBarsRow = new GameObject("MiniMetricBars");
            miniBarsRow.transform.SetParent(repCard.transform, false);
            miniBarsRow.AddComponent<RectTransform>();
            miniBarsRow.AddComponent<LayoutElement>().preferredHeight = 52f;
            HorizontalLayoutGroup mbH = miniBarsRow.AddComponent<HorizontalLayoutGroup>();
            mbH.padding = new RectOffset(14, 14, 8, 6); mbH.spacing = 10;
            mbH.childControlWidth = true; mbH.childControlHeight = true;
            mbH.childForceExpandWidth = true; mbH.childForceExpandHeight = true;

            Color[] miniCols =
            {
                new Color(0.68f, 0.45f, 0.12f, 1f), // Rumor Amber
                execPlum,                            // Reliability Wine
                new Color(0.11f, 0.42f, 0.30f, 1f)  // Privacy Pine
            };
            for (int b = 0; b < 3; b++)
            {
                GameObject pill = new GameObject($"MiniBar_{b}");
                pill.transform.SetParent(miniBarsRow.transform, false);
                pill.AddComponent<RectTransform>();
                Image pBg = pill.AddComponent<Image>();
                if (rounded != null) { pBg.sprite = rounded; pBg.type = Image.Type.Sliced; }
                pBg.color = warmCream;
                pBg.raycastTarget = false;
                AddBorder(pill, new Color(0.78f, 0.70f, 0.60f, 0.85f));
                VerticalLayoutGroup pv = pill.AddComponent<VerticalLayoutGroup>();
                pv.padding = new RectOffset(8, 8, 4, 5); pv.spacing = 4;
                pv.childControlWidth = true; pv.childForceExpandWidth = true;
                pv.childControlHeight = true; pv.childForceExpandHeight = false;

                tvMiniBarLabels[b] = MakeText(pill.transform, monoFont, 11, FontStyle.Bold, miniCols[b], TextAnchor.MiddleLeft, 15f);
                GameObject track = new GameObject("Track");
                track.transform.SetParent(pill.transform, false);
                track.AddComponent<RectTransform>();
                track.AddComponent<LayoutElement>().preferredHeight = 6f;
                track.AddComponent<Image>().color = new Color(0.84f, 0.78f, 0.69f, 0.90f);
                GameObject fill = new GameObject("Fill");
                fill.transform.SetParent(track.transform, false);
                RectTransform fRt = fill.AddComponent<RectTransform>();
                fRt.anchorMin = Vector2.zero; fRt.anchorMax = new Vector2(0.5f, 1f);
                fRt.offsetMin = Vector2.zero; fRt.offsetMax = Vector2.zero;
                Image fImg = fill.AddComponent<Image>();
                fImg.color = miniCols[b]; fImg.raycastTarget = false;
                tvMiniBarFills[b] = fImg;
            }

            // RIGHT: Warm Editorial MDHA Evening Dispatch Display (inviting ivory front-page monitor, zero harsh black!)
            GameObject tvBezel = new GameObject("HallwayTvBezel");
            tvBezel.transform.SetParent(split.transform, false);
            tvBezel.AddComponent<RectTransform>();
            Image bezelBg = tvBezel.AddComponent<Image>();
            if (rounded != null) { bezelBg.sprite = rounded; bezelBg.type = Image.Type.Sliced; }
            bezelBg.color = new Color(0.24f, 0.16f, 0.17f, 1f); // warm walnut-espresso display frame
            Outline bezelOl = tvBezel.AddComponent<Outline>();
            bezelOl.effectColor = new Color(0.76f, 0.60f, 0.28f, 0.65f); bezelOl.effectDistance = new Vector2(1.8f, -1.8f);
            Shadow bezelSh = tvBezel.AddComponent<Shadow>();
            bezelSh.effectColor = new Color(0f, 0f, 0f, 0.28f); bezelSh.effectDistance = new Vector2(4f, -5f);

            VerticalLayoutGroup bzV = tvBezel.AddComponent<VerticalLayoutGroup>();
            bzV.padding = new RectOffset(10, 10, 10, 8); bzV.spacing = 6;
            bzV.childControlWidth = true; bzV.childForceExpandWidth = true;
            bzV.childControlHeight = true; bzV.childForceExpandHeight = false;

            // Inner warm editorial ivory broadcast canvas
            GameObject tvScreen = new GameObject("TvScreen");
            tvScreen.transform.SetParent(tvBezel.transform, false);
            tvScreen.AddComponent<RectTransform>();
            LayoutElement scrLe = tvScreen.AddComponent<LayoutElement>();
            scrLe.flexibleHeight = 1f; scrLe.preferredHeight = 466f;
            Image scrBg = tvScreen.AddComponent<Image>();
            if (rounded != null) { scrBg.sprite = rounded; scrBg.type = Image.Type.Sliced; }
            scrBg.color = warmCream;
            AddBorder(tvScreen, new Color(0.76f, 0.60f, 0.28f, 0.55f));

            VerticalLayoutGroup tvV = tvScreen.AddComponent<VerticalLayoutGroup>();
            tvV.padding = new RectOffset(0, 0, 0, 0); tvV.spacing = 0;
            tvV.childControlWidth = true; tvV.childForceExpandWidth = true;
            tvV.childControlHeight = true; tvV.childForceExpandHeight = false;

            // Browser Address Bar (makes it unmistakably an online news portal!)
            GameObject urlBar = new GameObject("PortalUrlBar");
            urlBar.transform.SetParent(tvScreen.transform, false);
            urlBar.AddComponent<RectTransform>();
            LayoutElement ubLe = urlBar.AddComponent<LayoutElement>();
            ubLe.minHeight = 30f; ubLe.preferredHeight = 30f; ubLe.flexibleHeight = 0f;
            urlBar.AddComponent<Image>().color = PaperCard;
            HorizontalLayoutGroup ubH = urlBar.AddComponent<HorizontalLayoutGroup>();
            ubH.padding = new RectOffset(12, 12, 4, 4); ubH.spacing = 10;
            ubH.childAlignment = TextAnchor.MiddleLeft;
            ubH.childControlWidth = true; ubH.childForceExpandWidth = false;
            ubH.childControlHeight = true; ubH.childForceExpandHeight = true;

            Text dotsTxt = MakeText(urlBar.transform, monoFont, 11, FontStyle.Bold, new Color(0.55f, 0.34f, 0.36f, 0.85f), TextAnchor.MiddleLeft, 20f);
            dotsTxt.text = "● ● ●";
            LayoutElement dtLe = dotsTxt.GetComponent<LayoutElement>();
            dtLe.minWidth = 44f; dtLe.preferredWidth = 44f; dtLe.flexibleWidth = 0f;

            GameObject urlPill = new GameObject("UrlPill");
            urlPill.transform.SetParent(urlBar.transform, false);
            urlPill.AddComponent<RectTransform>();
            urlPill.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Image upBg = urlPill.AddComponent<Image>();
            if (rounded != null) { upBg.sprite = rounded; upBg.type = Image.Type.Sliced; }
            upBg.color = warmCream;
            Text urlTxt = MakeText(urlPill.transform, uiFont, 13, FontStyle.Normal, new Color(0.20f, 0.14f, 0.16f, 1f), TextAnchor.MiddleLeft, 20f);
            urlTxt.text = "  medora-news.eu / health / vitapulse-trending";
            RectTransform utRt = urlTxt.GetComponent<RectTransform>();
            utRt.anchorMin = Vector2.zero; utRt.anchorMax = Vector2.one;
            utRt.offsetMin = new Vector2(6f, 0f); utRt.offsetMax = new Vector2(-6f, 0f);

            // Top Editorial Masthead Bar (Fixed 38px height — never stretches!)
            GameObject tvTopBar = new GameObject("TvTopBar");
            tvTopBar.transform.SetParent(tvScreen.transform, false);
            tvTopBar.AddComponent<RectTransform>();
            LayoutElement ttLe = tvTopBar.AddComponent<LayoutElement>();
            ttLe.minHeight = 38f; ttLe.preferredHeight = 38f; ttLe.flexibleHeight = 0f;
            tvTopBar.AddComponent<Image>().color = execPlum;
            HorizontalLayoutGroup tvTopH = tvTopBar.AddComponent<HorizontalLayoutGroup>();
            tvTopH.padding = new RectOffset(14, 14, 6, 6); tvTopH.spacing = 10;
            tvTopH.childControlWidth = true; tvTopH.childControlHeight = true;
            tvTopH.childForceExpandWidth = false; tvTopH.childForceExpandHeight = true;

            GameObject livePill = new GameObject("LivePill");
            livePill.transform.SetParent(tvTopBar.transform, false);
            livePill.AddComponent<RectTransform>();
            LayoutElement lpLe = livePill.AddComponent<LayoutElement>();
            lpLe.preferredWidth = 88f; lpLe.minWidth = 88f; lpLe.flexibleWidth = 0f;
            Image lpBg = livePill.AddComponent<Image>();
            if (rounded != null) { lpBg.sprite = rounded; lpBg.type = Image.Type.Sliced; }
            lpBg.color = execBtn;
            AddBorder(livePill, new Color(0.88f, 0.72f, 0.40f, 0.75f));
            Text liveTxt = MakeText(livePill.transform, uiFont, 13, FontStyle.Bold, new Color(0.99f, 0.94f, 0.80f, 1f), TextAnchor.MiddleCenter, 22f);
            liveTxt.text = "● LIVE";
            RectTransform ltRt = liveTxt.GetComponent<RectTransform>();
            ltRt.anchorMin = Vector2.zero; ltRt.anchorMax = Vector2.one;
            ltRt.offsetMin = Vector2.zero; ltRt.offsetMax = Vector2.zero;

            tvChannelBadge = MakeText(tvTopBar.transform, uiFont, 15, FontStyle.Bold, warmCream, TextAnchor.MiddleLeft, 24f);
            tvChannelBadge.GetComponent<LayoutElement>().flexibleWidth = 1f;

            Text trendTag = MakeText(tvTopBar.transform, uiFont, 14, FontStyle.Bold, new Color(0.98f, 0.85f, 0.54f, 1f), TextAnchor.MiddleRight, 24f);
            trendTag.text = "#1 TRENDING";
            LayoutElement trtLe = trendTag.GetComponent<LayoutElement>();
            trtLe.minWidth = 112f; trtLe.preferredWidth = 118f; trtLe.flexibleWidth = 0f;

            MakeRule(tvScreen.transform, GoldTrim, 2.5f);

            // Main Online Article Body (compact fixed heights so ZERO elements stretch into giant bricks!)
            GameObject tvBody = new GameObject("TvBody");
            tvBody.transform.SetParent(tvScreen.transform, false);
            tvBody.AddComponent<RectTransform>();
            LayoutElement tbLe = tvBody.AddComponent<LayoutElement>();
            tbLe.flexibleHeight = 1f; tbLe.preferredHeight = 355f;
            VerticalLayoutGroup tbV = tvBody.AddComponent<VerticalLayoutGroup>();
            tbV.padding = new RectOffset(18, 18, 12, 10); tbV.spacing = 8;
            tbV.childControlWidth = true; tbV.childForceExpandWidth = true;
            tbV.childControlHeight = true; tbV.childForceExpandHeight = false;

            tvHeadlineText = MakeText(tvBody.transform, headingFont, 24, FontStyle.Bold, warmInk, TextAnchor.UpperLeft, 52f);
            tvHeadlineText.lineSpacing = 1.12f;
            tvHeadlineText.GetComponent<LayoutElement>().flexibleHeight = 0f;

            // High-Contrast 34px Trend Metric Pills Row (crisp uiFont, no BestFit shrink -> razor sharp!)
            GameObject metricRow = new GameObject("TrendMetricRow");
            metricRow.transform.SetParent(tvBody.transform, false);
            metricRow.AddComponent<RectTransform>();
            LayoutElement mrLe = metricRow.AddComponent<LayoutElement>();
            mrLe.minHeight = 34f; mrLe.preferredHeight = 34f; mrLe.flexibleHeight = 0f;
            HorizontalLayoutGroup mH = metricRow.AddComponent<HorizontalLayoutGroup>();
            mH.spacing = 8; mH.childControlWidth = true; mH.childControlHeight = true;
            mH.childForceExpandWidth = true; mH.childForceExpandHeight = true;

            Color[] mBgColors = {
                execPlum,                                    // Primary viral count: solid wine
                new Color(0.96f, 0.90f, 0.76f, 1f),          // Secondary alert: warm amber cream
                new Color(0.87f, 0.93f, 0.89f, 1f)           // Category tag: soft sage cream
            };
            Color[] mBorderColors = {
                new Color(0.84f, 0.67f, 0.34f, 0.90f),       // Gold rim on wine
                new Color(0.72f, 0.50f, 0.16f, 0.88f),       // Ochre rim
                new Color(0.16f, 0.48f, 0.34f, 0.85f)        // Emerald rim
            };
            Color[] mTextColors = {
                Color.white,                                 // Pure crisp white on dark wine
                new Color(0.36f, 0.20f, 0.02f, 1f),          // Deep espresso-amber
                new Color(0.05f, 0.28f, 0.18f, 1f)           // Deep forest emerald
            };
            for (int m = 0; m < 3; m++)
            {
                GameObject mp = new GameObject($"MetricPill_{m}");
                mp.transform.SetParent(metricRow.transform, false);
                mp.AddComponent<RectTransform>();
                Image mpBg = mp.AddComponent<Image>();
                if (rounded != null) { mpBg.sprite = rounded; mpBg.type = Image.Type.Sliced; }
                mpBg.color = mBgColors[m];
                mpBg.raycastTarget = false;
                AddBorder(mp, mBorderColors[m]);
                tvMetricPillTexts[m] = MakeText(mp.transform, uiFont, 14, FontStyle.Bold, mTextColors[m], TextAnchor.MiddleCenter, 30f);
                RectTransform mRt = tvMetricPillTexts[m].GetComponent<RectTransform>();
                mRt.anchorMin = Vector2.zero; mRt.anchorMax = Vector2.one;
                mRt.offsetMin = new Vector2(6f, 0f); mRt.offsetMax = new Vector2(-6f, 0f);
            }

            tvSublineText = MakeText(tvBody.transform, uiFont, 17, FontStyle.Normal, new Color(0.08f, 0.05f, 0.06f, 1f), TextAnchor.UpperLeft, 50f);
            tvSublineText.lineSpacing = 1.22f;
            tvSublineText.GetComponent<LayoutElement>().flexibleHeight = 0f;

            // Reader Comments Header + Compact Card
            Text cmtHdr = MakeText(tvBody.transform, uiFont, 13, FontStyle.Bold, execPlum, TextAnchor.MiddleLeft, 20f);
            cmtHdr.text = "READER COMMENTS  ·  LIVE THREAD (2)";
            cmtHdr.GetComponent<LayoutElement>().flexibleHeight = 0f;

            GameObject pulseCard = new GameObject("CitizenPulseCard");
            pulseCard.transform.SetParent(tvBody.transform, false);
            pulseCard.AddComponent<RectTransform>();
            LayoutElement pcLe = pulseCard.AddComponent<LayoutElement>();
            pcLe.minHeight = 76f; pcLe.preferredHeight = 82f; pcLe.flexibleHeight = 1f;
            Image pcBg = pulseCard.AddComponent<Image>();
            if (rounded != null) { pcBg.sprite = rounded; pcBg.type = Image.Type.Sliced; }
            pcBg.color = PaperWhite;
            AddBorder(pulseCard, new Color(0.68f, 0.59f, 0.49f, 0.90f));

            GameObject pcAccent = new GameObject("PulseAccent");
            pcAccent.transform.SetParent(pulseCard.transform, false);
            RectTransform paRt = pcAccent.AddComponent<RectTransform>();
            paRt.anchorMin = new Vector2(0f, 0.08f); paRt.anchorMax = new Vector2(0f, 0.92f);
            paRt.offsetMin = Vector2.zero; paRt.offsetMax = new Vector2(4f, 0f);
            Image paImg = pcAccent.AddComponent<Image>();
            paImg.color = execPlum; paImg.raycastTarget = false;
            pcAccent.AddComponent<LayoutElement>().ignoreLayout = true;

            VerticalLayoutGroup pcV = pulseCard.AddComponent<VerticalLayoutGroup>();
            pcV.padding = new RectOffset(16, 14, 10, 10);
            pcV.childControlWidth = true; pcV.childControlHeight = true;
            tvPulseCommentsText = MakeText(pulseCard.transform, uiFont, 17, FontStyle.Normal, new Color(0.08f, 0.05f, 0.06f, 1f), TextAnchor.MiddleLeft, 64f);
            tvPulseCommentsText.lineSpacing = 1.32f;

            // Golden-Bordered Next Shift Hook Strip (fixed 54px height)
            tvNextShiftStrip = new GameObject("NextShiftHookStrip");
            tvNextShiftStrip.transform.SetParent(tvBody.transform, false);
            tvNextShiftStrip.AddComponent<RectTransform>();
            LayoutElement nsStripLe = tvNextShiftStrip.AddComponent<LayoutElement>();
            nsStripLe.minHeight = 54f; nsStripLe.preferredHeight = 54f; nsStripLe.flexibleHeight = 0f;
            Image nsBg = tvNextShiftStrip.AddComponent<Image>();
            if (rounded != null) { nsBg.sprite = rounded; nsBg.type = Image.Type.Sliced; }
            nsBg.color = new Color(0.937f, 0.894f, 0.808f, 1f);
            AddBorder(tvNextShiftStrip, GoldTrim);

            HorizontalLayoutGroup nsH = tvNextShiftStrip.AddComponent<HorizontalLayoutGroup>();
            nsH.padding = new RectOffset(14, 14, 6, 6); nsH.spacing = 10;
            nsH.childAlignment = TextAnchor.MiddleLeft;
            nsH.childControlWidth = true; nsH.childControlHeight = true;
            nsH.childForceExpandWidth = false; nsH.childForceExpandHeight = false;

            GameObject nsCol = new GameObject("NextShiftCol");
            nsCol.transform.SetParent(tvNextShiftStrip.transform, false);
            nsCol.AddComponent<RectTransform>();
            LayoutElement nscLe = nsCol.AddComponent<LayoutElement>();
            nscLe.flexibleWidth = 1f; nscLe.preferredHeight = 44f;
            VerticalLayoutGroup nsV = nsCol.AddComponent<VerticalLayoutGroup>();
            nsV.spacing = 2; nsV.childControlWidth = true; nsV.childForceExpandWidth = true;
            nsV.childControlHeight = true; nsV.childForceExpandHeight = false;
            tvNextShiftEyebrow = MakeText(nsCol.transform, uiFont, 13, FontStyle.Bold, execPlum, TextAnchor.MiddleLeft, 17f);
            tvNextShiftTitle = MakeText(nsCol.transform, headingFont, 18, FontStyle.Bold, warmInk, TextAnchor.MiddleLeft, 24f);

            GameObject leadBadge = new GameObject("NewLeadBadge");
            leadBadge.transform.SetParent(tvNextShiftStrip.transform, false);
            leadBadge.AddComponent<RectTransform>();
            LayoutElement lbLe = leadBadge.AddComponent<LayoutElement>();
            lbLe.preferredWidth = 100f; lbLe.minWidth = 100f; lbLe.preferredHeight = 28f;
            Image lbBg = leadBadge.AddComponent<Image>();
            if (rounded != null) { lbBg.sprite = rounded; lbBg.type = Image.Type.Sliced; }
            lbBg.color = execPlum;
            Text lbTxt = MakeText(leadBadge.transform, uiFont, 13, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, 26f);
            lbTxt.text = "NEW LEAD";
            RectTransform lbRt = lbTxt.GetComponent<RectTransform>();
            lbRt.anchorMin = Vector2.zero; lbRt.anchorMax = Vector2.one;
            lbRt.offsetMin = Vector2.zero; lbRt.offsetMax = Vector2.zero;

            // Refined Warm Parchment Footer Ticker Band
            MakeRule(tvScreen.transform, GoldTrim, 2f);
            GameObject tickerBand = new GameObject("BreakingNewsTicker");
            tickerBand.transform.SetParent(tvScreen.transform, false);
            tickerBand.AddComponent<RectTransform>();
            tickerBand.AddComponent<LayoutElement>().preferredHeight = 34f;
            tickerBand.AddComponent<Image>().color = PaperCard;
            tvTickerText = MakeText(tickerBand.transform, uiFont, 13, FontStyle.Bold, execPlum, TextAnchor.MiddleLeft, 32f);
            tvTickerText.text = "EVENING DISPATCH  ·  MDHA CORRIDOR DISPLAY";
            RectTransform tkRt = tvTickerText.GetComponent<RectTransform>();
            tkRt.anchorMin = Vector2.zero; tkRt.anchorMax = Vector2.one;
            tkRt.offsetMin = new Vector2(14f, 2f); tkRt.offsetMax = new Vector2(-14f, -2f);

            // Subtle warm gold frame brand label
            Text bezelBrand = MakeText(tvBezel.transform, uiFont, 12, FontStyle.Bold, new Color(0.90f, 0.78f, 0.54f, 0.95f), TextAnchor.MiddleCenter, 17f);
            bezelBrand.text = "MDHA CORRIDOR DISPATCH  ·  CH-04  ●";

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

            tvPrimaryBtn = MakeButton(btnRow.transform, uiFont, rounded, "CONTINUE TO NEXT DAY  →", execBtn, Color.white, 50f, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.65f);
                Action cb = currentPrimaryCallback;
                currentPrimaryCallback = null;
                currentSecondaryCallback = null;
                CloseOverlayInternal();
                cb?.Invoke();
            });
            AddBorder(tvPrimaryBtn.gameObject, new Color(0.76f, 0.60f, 0.28f, 0.60f));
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
