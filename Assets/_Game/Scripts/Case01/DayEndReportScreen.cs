using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles
{
    /// <summary>Everything the end-of-day report shows. Built per day by the caller.</summary>
    public class DayReportData
    {
        public struct Card { public string tab, title, stamp, note; public Color color; }
        public struct Stat { public int value; public string suffix, label; }

        public int day;
        public string eyebrow = "";
        public string title = "Day Complete";
        public string subtitle = "";
        public string sealText = "DONE";
        public readonly List<Card> cards = new List<Card>();
        public readonly List<Stat> stats = new List<Stat>();
        public readonly List<string> badges = new List<string>();
        public readonly List<bool> badgeEarned = new List<bool>();
        public bool showGoals = true;
        public string ferrettiLine = "";
        public string difficultyLine = "";
        public string bonusLine = "";
        /// <summary>Optional one-line security summary (pop-ups, phishing, viruses).</summary>
        public string securityLine = "";
        public string tvChannel = "MEDORA LIVE";
        public string tvHeadline = "";
        public string tvBody = "";
        public string tomorrow = "";
        public Texture2D tvImage;
        public string primaryLabel = "CONTINUE";
        public string secondaryLabel;

        public static readonly Color Green = new Color(0.11f, 0.45f, 0.31f, 1f);
        public static readonly Color Amber = new Color(0.72f, 0.45f, 0.10f, 1f);
        public static readonly Color Red = new Color(0.62f, 0.16f, 0.18f, 1f);
        public static readonly Color Grey = new Color(0.55f, 0.52f, 0.48f, 1f);

        public static Color VerdictColor(AuditVerdict v) =>
            v == AuditVerdict.Verified ? Green : (v == AuditVerdict.Unverified ? Amber : Red);

        /// <summary>Ferretti's one-line comment for a shift grade (S/A/B/C).</summary>
        public static string FerrettiForGrade(string grade)
        {
            switch ((grade ?? "").ToUpperInvariant())
            {
                case "S": return "Spotless. Fast, careful, and the rumor never took off.";
                case "A": return "Good work today. You checked before you judged.";
                case "B": return "Solid. A bit messy in places, but solid.";
                default: return "We got there. Tomorrow, slow down and check the source first.";
            }
        }
    }

    /// <summary>
    /// Animated end-of-day report used by every day (0-3). Left: parchment dossier that builds itself
    /// (cards with stamp slams, count-up numbers, goals checklist, badges, profile, Ferretti's comment, seal).
    /// Right: the evening TV news panel with tomorrow's hook. Background: evening street with a slow zoom.
    /// </summary>
    public class DayEndReportScreen : MonoBehaviour
    {
        private static readonly Color Parchment = new Color(0.955f, 0.930f, 0.875f, 0.99f);
        private static readonly Color ParchmentDeep = new Color(0.905f, 0.865f, 0.790f, 1f);
        private static readonly Color Border = new Color(0.62f, 0.52f, 0.38f, 1f);
        private static readonly Color Wine = new Color(0.388f, 0.122f, 0.173f, 1f);
        private static readonly Color Gold = new Color(0.80f, 0.63f, 0.28f, 1f);
        private static readonly Color Ink = new Color(0.12f, 0.09f, 0.10f, 1f);
        private static readonly Color InkMuted = new Color(0.40f, 0.33f, 0.31f, 1f);

        public static DayEndReportScreen Instance { get; private set; }

        private Canvas canvas;
        private RectTransform root;
        private CanvasGroup rootGroup;
        private RawImage background;
        private RectTransform backgroundRect;
        private RectTransform cardRect;
        private CanvasGroup cardGroup;
        private RectTransform tvRect;
        private CanvasGroup tvGroup;
        private RectTransform body;
        private Font uiFont;
        private Font headingFont;
        private Sprite rounded;
        private bool fastForward;
        private float kenBurnsT;
        private int choice;

        public bool IsShowing => canvas != null && canvas.gameObject.activeSelf;

        public static DayEndReportScreen GetOrCreate()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("DayEndReportScreen");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<DayEndReportScreen>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance == null) Instance = this;
        }

        /// <summary>Shows the report and waits for a button. onPrimary/onSecondary run after the card fades out (the background stays until Hide).</summary>
        public void Show(DayReportData data, Action onPrimary, Action onSecondary = null, bool hideWhenDone = true)
        {
            if (canvas == null) Build();
            StopAllCoroutines();
            StartCoroutine(PlayRoutine(data, onPrimary, onSecondary, hideWhenDone));
        }

        public IEnumerator PlayAndWait(DayReportData data)
        {
            bool done = false;
            Show(data, () => done = true, null, false);
            while (!done) yield return null;
        }

        public IEnumerator HideRoutine(float duration)
        {
            if (rootGroup == null) yield break;
            yield return Fade(rootGroup, rootGroup.alpha, 0f, duration);
            canvas.gameObject.SetActive(false);
        }

        private IEnumerator PlayRoutine(DayReportData d, Action onPrimary, Action onSecondary, bool hideWhenDone)
        {
            fastForward = false;
            choice = 0;
            canvas.gameObject.SetActive(true);
            Texture2D bgTex = Resources.Load<Texture2D>("Backgrounds/day0_evening_exit");
            background.texture = bgTex;
            background.color = bgTex != null ? Color.white : new Color(0.10f, 0.08f, 0.12f, 1f);
            if (bgTex != null) background.GetComponent<AspectRatioFitter>().aspectRatio = (float)bgTex.width / Mathf.Max(1, bgTex.height);
            kenBurnsT = 0f;

            var sections = Populate(d, out List<RectTransform> stampRects, out List<Text> statTexts, out List<CanvasGroup> badgeGroups,
                out Image[] profileFills, out RectTransform seal, out CanvasGroup buttonsGroup, out Button[] buttons);
            foreach (CanvasGroup g in sections) g.alpha = 0f;
            foreach (RectTransform s in stampRects) s.gameObject.SetActive(false);
            cardGroup.alpha = 0f;
            tvGroup.alpha = 0f;
            seal.gameObject.SetActive(false);
            buttonsGroup.alpha = 0.35f;
            foreach (Button b in buttons) b.interactable = false;
            rootGroup.alpha = 0f;

            yield return Fade(rootGroup, 0f, 1f, 0.8f);
            yield return Tween(0.45f, t =>
            {
                cardGroup.alpha = t;
                tvGroup.alpha = t;
                cardRect.anchoredPosition = new Vector2(cardRect.anchoredPosition.x, Mathf.Lerp(-40f, 0f, Case01Palette.OutCubic(t)));
                tvRect.anchoredPosition = new Vector2(tvRect.anchoredPosition.x, Mathf.Lerp(-60f, 0f, Case01Palette.OutCubic(t)));
            });

            // Sections one after another; cards slam their stamps, numbers count up, badges pop
            int stampIdx = 0;
            for (int s = 0; s < sections.Count; s++)
            {
                CanvasGroup g = sections[s];
                string kind = g.gameObject.name;
                yield return Tween(0.22f, t => g.alpha = t);
                if (kind == "Cards")
                {
                    for (int c = 0; c < d.cards.Count && stampIdx < stampRects.Count; c++, stampIdx++)
                    {
                        RectTransform st = stampRects[stampIdx];
                        st.gameObject.SetActive(true);
                        SoundManager.Instance?.Play("paper_rustle", 0.4f);
                        Case01AudioSynth.Instance?.PlayStampSuccess(false);
                        yield return Tween(0.18f, t => st.localScale = Vector3.one * Mathf.Lerp(1.9f, 1f, Case01Palette.OutCubic(t)));
                        yield return Wait(0.08f);
                    }
                }
                else if (kind == "Stats")
                {
                    for (int i = 0; i < statTexts.Count && i < d.stats.Count; i++)
                    {
                        int idx = i;
                        Case01AudioSynth.Instance?.PlayVerifyTick();
                        yield return Tween(0.34f, t => statTexts[idx].text = Mathf.RoundToInt(Mathf.Lerp(0, d.stats[idx].value, t)) + d.stats[idx].suffix);
                    }
                }
                else if (kind == "Badges")
                {
                    for (int i = 0; i < badgeGroups.Count; i++)
                    {
                        CanvasGroup bg = badgeGroups[i];
                        if (i < d.badgeEarned.Count && d.badgeEarned[i]) Case01AudioSynth.Instance?.PlayVerifyTick();
                        yield return Tween(0.14f, t => { bg.alpha = t; bg.transform.localScale = Vector3.one * Mathf.Lerp(0.8f, 1f, Case01Palette.OutCubic(t)); });
                    }
                }
                else if (kind == "Footer")
                {
                    var pm = PersonalizationManager.Instance;
                    int[] vals = { pm != null ? pm.reliabilityScore : 55, pm != null ? pm.privacyScore : 55, pm != null ? pm.navigationScore : 55 };
                    yield return Tween(0.6f, t =>
                    {
                        for (int i = 0; i < 3; i++)
                            if (profileFills[i] != null) profileFills[i].rectTransform.anchorMax = new Vector2(Mathf.Clamp01(vals[i] / 100f) * Case01Palette.OutCubic(t), 1f);
                    });
                }
            }

            // Seal last
            seal.gameObject.SetActive(true);
            CanvasGroup sealGroup = seal.GetComponent<CanvasGroup>();
            Case01AudioSynth.Instance?.PlayStampThud();
            Case01AudioSynth.Instance?.PlayFocusBoost();
            yield return Tween(0.24f, t =>
            {
                sealGroup.alpha = t;
                seal.localScale = Vector3.one * Mathf.Lerp(2.2f, 1f, Case01Palette.OutCubic(t));
            });

            buttonsGroup.alpha = 1f;
            foreach (Button b in buttons) b.interactable = true;
            while (choice == 0) yield return null;

            yield return Tween(0.35f, t => { cardGroup.alpha = 1f - t; tvGroup.alpha = 1f - t; });
            if (hideWhenDone) yield return HideRoutine(0.45f);
            if (choice == 2) onSecondary?.Invoke(); else onPrimary?.Invoke();
        }

        private void Update()
        {
            if (!IsShowing || backgroundRect == null) return;
            kenBurnsT += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(kenBurnsT / 26f);
            backgroundRect.localScale = Vector3.one * Mathf.Lerp(1.0f, 1.07f, u);
            backgroundRect.anchoredPosition = new Vector2(Mathf.Lerp(0f, -18f, u), 0f);
        }

        // =========================================================================
        // BUILD (static frame) + POPULATE (per-day content)
        // =========================================================================

        private void Build()
        {
            Font fallback = Case01Palette.LoadCrispFont();
            uiFont = LoadFont(new[] { "Segoe UI", "Calibri", "Arial" }, 16, fallback);
            headingFont = LoadFont(new[] { "Georgia", "Cambria", "Times New Roman" }, 22, uiFont);
            rounded = Case01IconLibrary.CrispCardSprite;

            GameObject cGo = new GameObject("DayEndReportCanvas");
            cGo.transform.SetParent(transform, false);
            canvas = cGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 46;
            CanvasScaler scaler = cGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            cGo.AddComponent<GraphicRaycaster>();

            GameObject r = new GameObject("Root");
            r.transform.SetParent(cGo.transform, false);
            root = r.AddComponent<RectTransform>();
            Fill(root);
            rootGroup = r.AddComponent<CanvasGroup>();
            Image blocker = r.AddComponent<Image>();
            blocker.color = Color.black;

            GameObject bgMask = new GameObject("BgMask");
            bgMask.transform.SetParent(root, false);
            RectTransform bmRt = bgMask.AddComponent<RectTransform>();
            Fill(bmRt);
            bgMask.AddComponent<RectMask2D>();
            GameObject bg = new GameObject("Background");
            bg.transform.SetParent(bmRt, false);
            backgroundRect = bg.AddComponent<RectTransform>();
            Fill(backgroundRect);
            background = bg.AddComponent<RawImage>();
            background.raycastTarget = false;
            AspectRatioFitter arf = bg.AddComponent<AspectRatioFitter>();
            arf.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            arf.aspectRatio = 16f / 9f;

            GameObject vig = new GameObject("Vignette");
            vig.transform.SetParent(root, false);
            RectTransform vRt = vig.AddComponent<RectTransform>();
            Fill(vRt);
            RawImage vImg = vig.AddComponent<RawImage>();
            vImg.texture = BuildVignette(128);
            vImg.raycastTarget = false;

            GameObject hit = new GameObject("FastForwardHit");
            hit.transform.SetParent(root, false);
            RectTransform hRt = hit.AddComponent<RectTransform>();
            Fill(hRt);
            Image hImg = hit.AddComponent<Image>();
            hImg.color = new Color(0f, 0f, 0f, 0.001f);
            Button hBtn = hit.AddComponent<Button>();
            hBtn.transition = Selectable.Transition.None;
            hBtn.onClick.AddListener(() => fastForward = true);

            // Left dossier card
            GameObject c = new GameObject("ReportCard");
            c.transform.SetParent(root, false);
            cardRect = c.AddComponent<RectTransform>();
            cardRect.anchorMin = cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.sizeDelta = new Vector2(1090f, 900f);
            cardRect.anchoredPosition = new Vector2(-262f, 0f);
            cardGroup = c.AddComponent<CanvasGroup>();
            Image cBg = c.AddComponent<Image>();
            if (rounded != null) { cBg.sprite = rounded; cBg.type = Image.Type.Sliced; }
            cBg.color = Parchment;
            c.AddComponent<Outline>().effectColor = Gold;
            Shadow sh = c.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.55f); sh.effectDistance = new Vector2(0f, -10f);

            GameObject b = new GameObject("Body");
            b.transform.SetParent(cardRect, false);
            body = b.AddComponent<RectTransform>();
            Fill(body);
            VerticalLayoutGroup v = b.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(44, 44, 30, 26); v.spacing = 12;
            v.childControlWidth = true; v.childForceExpandWidth = true;
            v.childControlHeight = true; v.childForceExpandHeight = false;

            // Right TV panel
            GameObject tv = new GameObject("TvPanel");
            tv.transform.SetParent(root, false);
            tvRect = tv.AddComponent<RectTransform>();
            tvRect.anchorMin = tvRect.anchorMax = new Vector2(0.5f, 0.5f);
            tvRect.sizeDelta = new Vector2(500f, 900f);
            tvRect.anchoredPosition = new Vector2(565f, 0f);
            tvGroup = tv.AddComponent<CanvasGroup>();
            Image tvBg = tv.AddComponent<Image>();
            if (rounded != null) { tvBg.sprite = rounded; tvBg.type = Image.Type.Sliced; }
            tvBg.color = new Color(0.07f, 0.08f, 0.10f, 0.96f);
            tv.AddComponent<Outline>().effectColor = new Color(0.30f, 0.32f, 0.36f, 1f);
            Shadow tsh = tv.AddComponent<Shadow>();
            tsh.effectColor = new Color(0f, 0f, 0f, 0.55f); tsh.effectDistance = new Vector2(0f, -10f);

            canvas.gameObject.SetActive(false);
        }

        private List<CanvasGroup> Populate(DayReportData d, out List<RectTransform> stamps, out List<Text> statTexts, out List<CanvasGroup> badgeGroups,
            out Image[] profileFills, out RectTransform seal, out CanvasGroup buttonsGroup, out Button[] buttons)
        {
            for (int i = body.childCount - 1; i >= 0; i--) Destroy(body.GetChild(i).gameObject);
            for (int i = tvRect.childCount - 1; i >= 0; i--) Destroy(tvRect.GetChild(i).gameObject);
            Transform oldSeal = cardRect.Find("Seal");
            if (oldSeal != null) Destroy(oldSeal.gameObject);

            var sections = new List<CanvasGroup>();
            stamps = new List<RectTransform>();
            statTexts = new List<Text>();
            badgeGroups = new List<CanvasGroup>();
            profileFills = new Image[3];

            // Header
            RectTransform header = Section("Header", 104f, sections);
            Text eyebrow = MakeText(header, uiFont, 14, FontStyle.Bold, Wine, TextAnchor.UpperLeft);
            eyebrow.text = d.eyebrow;
            Place(eyebrow.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -22f), new Vector2(-230f, 0f));
            Text title = MakeText(header, headingFont, 38, FontStyle.Bold, Ink, TextAnchor.UpperLeft);
            title.text = d.title;
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -70f), new Vector2(-230f, -22f));
            Text sub = MakeText(header, headingFont, 18, FontStyle.Italic, InkMuted, TextAnchor.UpperLeft);
            sub.text = d.subtitle;
            Place(sub.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(2f, -100f), new Vector2(-230f, -72f));
            Rule(body);

            // Cards (up to 3)
            if (d.cards.Count > 0)
            {
                RectTransform cardsSec = Section("Cards", 150f, sections);
                HorizontalLayoutGroup h = cardsSec.gameObject.AddComponent<HorizontalLayoutGroup>();
                h.spacing = 18; h.childControlWidth = true; h.childForceExpandWidth = true; h.childControlHeight = true; h.childForceExpandHeight = true;
                foreach (var card in d.cards) stamps.Add(BuildCaseCard(cardsSec, card));
            }

            // Numbers
            if (d.stats.Count > 0)
            {
                Label(body, "TODAY IN NUMBERS");
                RectTransform statSec = Section("Stats", 64f, sections);
                HorizontalLayoutGroup h = statSec.gameObject.AddComponent<HorizontalLayoutGroup>();
                h.spacing = 14; h.childControlWidth = true; h.childForceExpandWidth = true; h.childControlHeight = true; h.childForceExpandHeight = true;
                foreach (var st in d.stats) statTexts.Add(BuildStat(statSec, st));
            }

            // Goals (expected vs done)
            CampaignStateManager cs = CampaignStateManager.Instance;
            if (d.showGoals && cs != null && cs.Objectives.Count > 0)
            {
                var (done, total) = cs.GetObjectiveCounts();
                Label(body, $"TODAY'S GOALS   <color=#7A6A5A>{done} of {total} done</color>");
                int rows = Mathf.CeilToInt(cs.Objectives.Count / 2f);
                RectTransform goals = Section("Goals", rows * 26f + 4f, sections);
                GridLayoutGroup grid = goals.gameObject.AddComponent<GridLayoutGroup>();
                grid.cellSize = new Vector2(495f, 24f);
                grid.spacing = new Vector2(12f, 2f);
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = 2;
                foreach (var o in cs.Objectives)
                {
                    Text t = MakeText(goals, uiFont, 14, FontStyle.Normal, Ink, TextAnchor.MiddleLeft);
                    Fit(t, 10, 14);
                    t.text = (o.Completed ? "<color=#1F5E48><b>✓</b></color>   " : "<color=#8C1D24><b>✕</b></color>   ") +
                             (o.Completed ? o.Label : $"<color=#7A6A5A>{o.Label}</color>");
                }
            }

            // Badges
            if (d.badges.Count > 0)
            {
                Label(body, "SKILLS LEARNED");
                RectTransform badgeSec = Section("Badges", 36f, sections);
                HorizontalLayoutGroup h = badgeSec.gameObject.AddComponent<HorizontalLayoutGroup>();
                h.spacing = 10; h.childControlWidth = true; h.childForceExpandWidth = true; h.childControlHeight = true; h.childForceExpandHeight = true;
                for (int i = 0; i < d.badges.Count; i++)
                {
                    bool earned = i < d.badgeEarned.Count && d.badgeEarned[i];
                    GameObject bgo = new GameObject("Badge" + i);
                    bgo.transform.SetParent(badgeSec, false);
                    bgo.AddComponent<RectTransform>();
                    Image img = bgo.AddComponent<Image>();
                    if (rounded != null) { img.sprite = rounded; img.type = Image.Type.Sliced; }
                    img.color = earned ? DayReportData.Green : new Color(0.70f, 0.66f, 0.60f, 1f);
                    CanvasGroup g = bgo.AddComponent<CanvasGroup>();
                    g.alpha = 0f;
                    badgeGroups.Add(g);
                    Text t = MakeText(bgo.GetComponent<RectTransform>(), uiFont, 14, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
                    t.text = (earned ? "✓  " : "") + d.badges[i];
                    Fill(t.rectTransform);
                }
            }

            // Security summary
            if (!string.IsNullOrEmpty(d.securityLine))
            {
                Label(body, "SECURITY");
                RectTransform secSec = Section("Security", 24f, sections);
                Text st = MakeText(secSec, uiFont, 14, FontStyle.Normal, Ink, TextAnchor.MiddleLeft);
                st.text = d.securityLine;
                Fill(st.rectTransform);
                Fit(st, 10, 14);
            }

            // Spacer pushes the footer to the bottom
            GameObject spacer = new GameObject("Spacer");
            spacer.transform.SetParent(body, false);
            spacer.AddComponent<RectTransform>();
            spacer.AddComponent<LayoutElement>().flexibleHeight = 1f;

            // Footer: profile (left) + Ferretti (right) + buttons
            Rule(body);
            RectTransform footer = Section("Footer", 168f, sections);
            var pm = PersonalizationManager.Instance;
            Text mode = MakeText(footer, uiFont, 14, FontStyle.Bold, Ink, TextAnchor.MiddleLeft);
            mode.text = "YOUR PROFILE   <color=#631F2C>" + (pm != null ? pm.GetAssignedModeLabel() : "Balanced Investigator") + "</color>";
            Place(mode.rectTransform, new Vector2(0f, 1f), new Vector2(0.48f, 1f), new Vector2(0f, -24f), new Vector2(0f, 0f));
            string[] pNames = { "Reliability", "Privacy", "Navigation" };
            int[] pVals = { pm != null ? pm.reliabilityScore : 55, pm != null ? pm.privacyScore : 55, pm != null ? pm.navigationScore : 55 };
            Color[] pCols = { DayReportData.Amber, Wine, DayReportData.Green };
            for (int i = 0; i < 3; i++)
            {
                float y = -36f - i * 26f;
                Text l = MakeText(footer, uiFont, 13, FontStyle.Normal, InkMuted, TextAnchor.MiddleLeft);
                l.text = pNames[i];
                Place(l.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, y - 20f), new Vector2(100f, y));
                GameObject track = new GameObject("Track" + i);
                track.transform.SetParent(footer, false);
                RectTransform tRt = track.AddComponent<RectTransform>();
                Place(tRt, new Vector2(0f, 1f), new Vector2(0.34f, 1f), new Vector2(104f, y - 15f), new Vector2(0f, y - 5f));
                track.AddComponent<Image>().color = new Color(0.80f, 0.74f, 0.64f, 1f);
                GameObject fill = new GameObject("Fill");
                fill.transform.SetParent(tRt, false);
                RectTransform flRt = fill.AddComponent<RectTransform>();
                flRt.anchorMin = Vector2.zero; flRt.anchorMax = new Vector2(0f, 1f);
                flRt.offsetMin = Vector2.zero; flRt.offsetMax = Vector2.zero;
                profileFills[i] = fill.AddComponent<Image>();
                profileFills[i].color = pCols[i];
                Text lvl = MakeText(footer, uiFont, 12, FontStyle.Italic, InkMuted, TextAnchor.MiddleLeft);
                lvl.text = PersonalizationManager.GetLevelLabel(pVals[i]);
                Place(lvl.rectTransform, new Vector2(0.34f, 1f), new Vector2(0.48f, 1f), new Vector2(8f, y - 20f), new Vector2(0f, y));
            }
            Text focus = MakeText(footer, uiFont, 13, FontStyle.Normal, Ink, TextAnchor.MiddleLeft);
            focus.text = (string.IsNullOrEmpty(d.bonusLine) ? "" : $"<color=#94631F><b>★ Bonus {d.bonusLine}</b></color>\n") +
                         (pm != null ? $"Work on next: <b>{pm.GetWeakestDomain()}</b>" : "") +
                         (string.IsNullOrEmpty(d.difficultyLine) ? "" : $"\n<color=#631F2C>{d.difficultyLine}</color>");
            Place(focus.rectTransform, new Vector2(0f, 0f), new Vector2(0.48f, 0f), new Vector2(0f, 0f), new Vector2(0f, 50f));
            Fit(focus, 10, 13);

            // Ferretti comment
            GameObject portraitGo = new GameObject("FerrettiPortrait");
            portraitGo.transform.SetParent(footer, false);
            RectTransform pRt = portraitGo.AddComponent<RectTransform>();
            Place(pRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(76f, -6f));
            RawImage portrait = portraitGo.AddComponent<RawImage>();
            portrait.texture = Resources.Load<Texture2D>("Portraits/supervisor");
            portrait.raycastTarget = false;
            portraitGo.AddComponent<Outline>().effectColor = Wine;
            Text fName = MakeText(footer, uiFont, 12, FontStyle.Bold, Wine, TextAnchor.UpperLeft);
            fName.text = "ELENA FERRETTI";
            Place(fName.rectTransform, new Vector2(0.5f, 1f), new Vector2(1f, 1f), new Vector2(90f, -24f), new Vector2(0f, -6f));
            Text fLine = MakeText(footer, headingFont, 16, FontStyle.Italic, Ink, TextAnchor.UpperLeft);
            fLine.text = "\"" + d.ferrettiLine + "\"";
            Fit(fLine, 11, 16);
            Place(fLine.rectTransform, new Vector2(0.5f, 1f), new Vector2(1f, 1f), new Vector2(90f, -92f), new Vector2(0f, -26f));

            // Buttons
            GameObject btnRow = new GameObject("Buttons");
            btnRow.transform.SetParent(footer, false);
            RectTransform brRt = btnRow.AddComponent<RectTransform>();
            Place(brRt, new Vector2(0.5f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 50f));
            buttonsGroup = btnRow.AddComponent<CanvasGroup>();
            HorizontalLayoutGroup bh = btnRow.AddComponent<HorizontalLayoutGroup>();
            bh.spacing = 12; bh.childAlignment = TextAnchor.MiddleRight;
            bh.childControlWidth = true; bh.childForceExpandWidth = false; bh.childControlHeight = true; bh.childForceExpandHeight = true;
            var btnList = new List<Button>();
            if (!string.IsNullOrEmpty(d.secondaryLabel))
                btnList.Add(MakeButton(brRt, d.secondaryLabel, new Color(0.86f, 0.82f, 0.74f, 1f), Ink, 210f, () => choice = 2));
            btnList.Add(MakeButton(brRt, d.primaryLabel, Wine, Color.white, 250f, () => choice = 1));
            buttons = btnList.ToArray();

            // Seal (top-right of the card)
            GameObject sealGo = new GameObject("Seal");
            sealGo.transform.SetParent(cardRect, false);
            seal = sealGo.AddComponent<RectTransform>();
            seal.anchorMin = seal.anchorMax = new Vector2(1f, 1f);
            seal.sizeDelta = new Vector2(196f, 84f);
            seal.anchoredPosition = new Vector2(-138f, -78f);
            seal.localRotation = Quaternion.Euler(0f, 0f, -8f);
            CanvasGroup sg = sealGo.AddComponent<CanvasGroup>();
            sg.alpha = 0f;
            Image sBg = sealGo.AddComponent<Image>();
            sBg.color = new Color(Wine.r, Wine.g, Wine.b, 0.08f);
            Outline sOl = sealGo.AddComponent<Outline>();
            sOl.effectColor = Wine; sOl.effectDistance = new Vector2(3f, -3f);
            Text sTxt = MakeText(seal, headingFont, d.sealText.Length > 9 ? 22 : 28, FontStyle.Bold, Wine, TextAnchor.MiddleCenter);
            sTxt.text = d.sealText;
            Fill(sTxt.rectTransform);

            BuildTv(d);
            return sections;
        }

        private void BuildTv(DayReportData d)
        {
            VerticalLayoutGroup v = tvRect.GetComponent<VerticalLayoutGroup>();
            if (v == null)
            {
                v = tvRect.gameObject.AddComponent<VerticalLayoutGroup>();
                v.padding = new RectOffset(22, 22, 22, 22); v.spacing = 12;
                v.childControlWidth = true; v.childForceExpandWidth = true; v.childControlHeight = true; v.childForceExpandHeight = false;
            }

            GameObject top = new GameObject("TvTop");
            top.transform.SetParent(tvRect, false);
            top.AddComponent<RectTransform>();
            top.AddComponent<LayoutElement>().preferredHeight = 30f;
            Text live = MakeText(top.GetComponent<RectTransform>(), uiFont, 13, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            live.text = "<color=#EF4444>●</color>  " + (d.tvChannel ?? "MEDORA LIVE").ToUpperInvariant() + "   <color=#94A3B8>TONIGHT</color>";
            Fill(live.rectTransform);

            GameObject screen = new GameObject("TvScreen");
            screen.transform.SetParent(tvRect, false);
            RectTransform scRt = screen.AddComponent<RectTransform>();
            screen.AddComponent<LayoutElement>().preferredHeight = 250f;
            screen.AddComponent<RectMask2D>();
            Image scBg = screen.AddComponent<Image>();
            scBg.color = Color.black;
            GameObject img = new GameObject("Img");
            img.transform.SetParent(scRt, false);
            RectTransform iRt = img.AddComponent<RectTransform>();
            Fill(iRt);
            RawImage ri = img.AddComponent<RawImage>();
            ri.texture = d.tvImage;
            ri.color = d.tvImage != null ? Color.white : new Color(0.15f, 0.17f, 0.20f, 1f);
            ri.raycastTarget = false;
            AspectRatioFitter f = img.AddComponent<AspectRatioFitter>();
            f.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            f.aspectRatio = d.tvImage != null ? (float)d.tvImage.width / Mathf.Max(1, d.tvImage.height) : 1.6f;
            // lower third
            GameObject lower = new GameObject("LowerThird");
            lower.transform.SetParent(scRt, false);
            RectTransform lRt = lower.AddComponent<RectTransform>();
            Place(lRt, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 34f));
            lower.AddComponent<Image>().color = new Color(0.55f, 0.10f, 0.12f, 0.92f);
            Text lt = MakeText(lRt, uiFont, 13, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            lt.text = "BREAKING";
            Place(lt.rectTransform, Vector2.zero, Vector2.one, new Vector2(12f, 0f), new Vector2(-8f, 0f));

            // the TV pictures change slowly, like a real broadcast (Ken Burns + cross-fade).
            TvSlideshow slides = img.AddComponent<TvSlideshow>();
            slides.Init(ri, d.tvImage, d.day);

            Text head = MakeText(tvRect, headingFont, 24, FontStyle.Bold, Color.white, TextAnchor.UpperLeft);
            head.text = d.tvHeadline;
            Fit(head, 16, 24);
            head.gameObject.AddComponent<LayoutElement>().preferredHeight = 92f;

            Text bodyTxt = MakeText(tvRect, uiFont, 15, FontStyle.Normal, new Color(0.80f, 0.84f, 0.90f, 1f), TextAnchor.UpperLeft);
            bodyTxt.text = d.tvBody;
            bodyTxt.lineSpacing = 1.15f;
            Fit(bodyTxt, 11, 15);
            LayoutElement ble = bodyTxt.gameObject.AddComponent<LayoutElement>();
            ble.preferredHeight = 140f; ble.flexibleHeight = 1f;

            if (!string.IsNullOrEmpty(d.tomorrow))
            {
                GameObject tom = new GameObject("Tomorrow");
                tom.transform.SetParent(tvRect, false);
                RectTransform tRt = tom.AddComponent<RectTransform>();
                tom.AddComponent<LayoutElement>().preferredHeight = 112f;
                Image tImg = tom.AddComponent<Image>();
                if (rounded != null) { tImg.sprite = rounded; tImg.type = Image.Type.Sliced; }
                tImg.color = new Color(0.96f, 0.88f, 0.66f, 1f);
                Outline tOl = tom.AddComponent<Outline>();
                tOl.effectColor = new Color(0.86f, 0.70f, 0.36f, 1f); tOl.effectDistance = new Vector2(2f, -2f);
                Text tl = MakeText(tRt, uiFont, 12, FontStyle.Bold, new Color(0.55f, 0.16f, 0.12f, 1f), TextAnchor.UpperLeft);
                tl.text = "TOMORROW";
                Place(tl.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -28f), new Vector2(-12f, -8f));
                Text tt = MakeText(tRt, headingFont, 17, FontStyle.Bold, new Color(0.14f, 0.08f, 0.04f, 1f), TextAnchor.UpperLeft);
                tt.text = d.tomorrow;
                Fit(tt, 12, 17);
                Place(tt.rectTransform, Vector2.zero, Vector2.one, new Vector2(16f, 10f), new Vector2(-14f, -30f));
            }
        }

        /// <summary>shrink a text to fit its box (never spill out of cards).</summary>
        private static void Fit(Text t, int min, int max)
        {
            if (t == null) return;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = min;
            t.resizeTextMaxSize = max;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
        }

        /// <summary>Slow zoom and cross-fade between the day's picture and a few news pictures.</summary>
        private class TvSlideshow : MonoBehaviour
        {
            private RawImage img;
            private readonly List<Texture2D> pics = new List<Texture2D>();
            private float t;
            private int index;

            public void Init(RawImage target, Texture2D first, int day)
            {
                img = target;
                if (first != null) pics.Add(first);
                string[] extra = day <= 1 ? new[] { "news_studio", "news_phone" }
                               : day == 2 ? new[] { "news_studio", "news_phone", "news_city_calm" }
                               : new[] { "news_studio", "news_hospital", "news_crowd" };
                foreach (string k in extra)
                {
                    Texture2D tex = Resources.Load<Texture2D>("News/" + k);
                    if (tex != null) pics.Add(tex);
                }
            }

            private void Update()
            {
                if (img == null || pics.Count == 0) return;
                t += Time.unscaledDeltaTime;
                const float Slide = 4f;
                float k = t / Slide;
                img.rectTransform.localScale = Vector3.one * (1.03f + 0.08f * k);
                if (t >= Slide && pics.Count > 1)
                {
                    t = 0f;
                    index = (index + 1) % pics.Count;
                    img.texture = pics[index];
                    AspectRatioFitter f = img.GetComponent<AspectRatioFitter>();
                    if (f != null) f.aspectRatio = (float)pics[index].width / Mathf.Max(1, pics[index].height);
                }
                float fade = Mathf.Clamp01(t / 0.5f) * Mathf.Clamp01((Slide - t) / 0.5f);
                img.color = new Color(1f, 1f, 1f, pics.Count > 1 ? Mathf.Lerp(0.35f, 1f, fade) : 1f);
            }
        }

        private RectTransform BuildCaseCard(RectTransform parent, DayReportData.Card card)
        {
            GameObject cc = new GameObject("Case");
            cc.transform.SetParent(parent, false);
            RectTransform rt = cc.AddComponent<RectTransform>();
            Image bg = cc.AddComponent<Image>();
            if (rounded != null) { bg.sprite = rounded; bg.type = Image.Type.Sliced; }
            bg.color = ParchmentDeep;
            Outline ol = cc.AddComponent<Outline>();
            ol.effectColor = Border; ol.effectDistance = new Vector2(1.5f, -1.5f);

            GameObject tab = new GameObject("Tab");
            tab.transform.SetParent(rt, false);
            RectTransform tRt = tab.AddComponent<RectTransform>();
            Place(tRt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -4f), new Vector2(140f, 18f));
            tab.AddComponent<Image>().color = new Color(0.86f, 0.78f, 0.60f, 1f);
            Text tTxt = MakeText(tRt, uiFont, 11, FontStyle.Bold, InkMuted, TextAnchor.MiddleCenter);
            tTxt.text = card.tab;
            Fill(tTxt.rectTransform);

            Text name = MakeText(rt, headingFont, 18, FontStyle.Bold, Ink, TextAnchor.UpperLeft);
            name.text = card.title;
            Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -54f), new Vector2(-12f, -22f));
            Fit(name, 12, 18);

            GameObject st = new GameObject("Stamp");
            st.transform.SetParent(rt, false);
            RectTransform sRt = st.AddComponent<RectTransform>();
            sRt.anchorMin = sRt.anchorMax = new Vector2(0.5f, 0.5f);
            sRt.sizeDelta = new Vector2(220f, 42f);
            sRt.anchoredPosition = new Vector2(0f, -12f);
            sRt.localRotation = Quaternion.Euler(0f, 0f, -6f);
            Image sImg = st.AddComponent<Image>();
            sImg.color = new Color(card.color.r, card.color.g, card.color.b, 0.92f);
            Outline sOl = st.AddComponent<Outline>();
            sOl.effectColor = new Color(card.color.r * 0.7f, card.color.g * 0.7f, card.color.b * 0.7f, 1f);
            sOl.effectDistance = new Vector2(2.5f, -2.5f);
            Text sTxt = MakeText(sRt, uiFont, 17, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            sTxt.text = card.stamp;
            Fill(sTxt.rectTransform);
            Fit(sTxt, 11, 17);

            Text note = MakeText(rt, uiFont, 13, FontStyle.Italic, InkMuted, TextAnchor.LowerLeft);
            note.text = card.note;
            Place(note.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(16f, 8f), new Vector2(-12f, 28f));
            Fit(note, 10, 13);
            return sRt;
        }

        private Text BuildStat(RectTransform parent, DayReportData.Stat stat)
        {
            GameObject s = new GameObject("Stat");
            s.transform.SetParent(parent, false);
            RectTransform rt = s.AddComponent<RectTransform>();
            Image bg = s.AddComponent<Image>();
            if (rounded != null) { bg.sprite = rounded; bg.type = Image.Type.Sliced; }
            bg.color = new Color(1f, 1f, 1f, 0.45f);
            Outline ol = s.AddComponent<Outline>();
            ol.effectColor = new Color(Border.r, Border.g, Border.b, 0.6f); ol.effectDistance = new Vector2(1f, -1f);
            Text val = MakeText(rt, headingFont, 30, FontStyle.Bold, Wine, TextAnchor.MiddleLeft);
            val.text = "0";
            Place(val.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(14f, 0f), new Vector2(104f, 0f));
            Text l = MakeText(rt, uiFont, 13, FontStyle.Normal, InkMuted, TextAnchor.MiddleLeft);
            l.text = stat.label;
            Place(l.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(104f, 0f), new Vector2(-6f, 0f));
            Fit(l, 10, 13);
            return val;
        }

        private RectTransform Section(string name, float height, List<CanvasGroup> sections)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(body, false);
            RectTransform rt = g.AddComponent<RectTransform>();
            LayoutElement le = g.AddComponent<LayoutElement>();
            le.preferredHeight = height; le.minHeight = height; le.flexibleHeight = 0f;
            sections.Add(g.AddComponent<CanvasGroup>());
            return rt;
        }

        private void Label(RectTransform parent, string text)
        {
            Text t = MakeText(parent, uiFont, 13, FontStyle.Bold, Wine, TextAnchor.MiddleLeft);
            t.text = text;
            LayoutElement le = t.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 18f; le.minHeight = 18f;
        }

        private static void Rule(RectTransform parent)
        {
            GameObject g = new GameObject("Rule");
            g.transform.SetParent(parent, false);
            g.AddComponent<RectTransform>();
            LayoutElement le = g.AddComponent<LayoutElement>();
            le.preferredHeight = 2f; le.minHeight = 2f;
            Image img = g.AddComponent<Image>();
            img.color = Border;
            img.raycastTarget = false;
        }

        // =========================================================================
        // HELPERS
        // =========================================================================

        private IEnumerator Tween(float dur, Action<float> step)
        {
            float t = 0f;
            while (t < dur && !fastForward)
            {
                t += Time.unscaledDeltaTime;
                step(Mathf.Clamp01(t / dur));
                yield return null;
            }
            step(1f);
        }

        private IEnumerator Wait(float dur)
        {
            float t = 0f;
            while (t < dur && !fastForward)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        private static IEnumerator Fade(CanvasGroup g, float from, float to, float dur)
        {
            if (g == null) yield break;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                g.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / dur));
                yield return null;
            }
            g.alpha = to;
        }

        private static Texture2D BuildVignette(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float ny = (y / (float)(size - 1)) * 2f - 1f;
                    float edge = Mathf.Clamp01(Mathf.Sqrt(nx * nx * 0.8f + ny * ny * 0.9f) - 0.35f) * 1.2f;
                    float bottom = Mathf.Pow(1f - y / (float)(size - 1), 2.2f) * 0.55f;
                    px[y * size + x] = new Color(0.03f, 0.02f, 0.04f, Mathf.Clamp01(0.30f + edge * 0.6f + bottom));
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Font LoadFont(string[] names, int size, Font fallback)
        {
            try
            {
                Font f = Font.CreateDynamicFontFromOSFont(names, size);
                if (f != null) return f;
            }
            catch { }
            return fallback;
        }

        private static void Fill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        private static void Place(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 offMin, Vector2 offMax)
        {
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = offMin; rt.offsetMax = offMax;
        }

        private static Text MakeText(RectTransform parent, Font font, int size, FontStyle style, Color col, TextAnchor align)
        {
            GameObject g = new GameObject("Text");
            g.transform.SetParent(parent, false);
            g.AddComponent<RectTransform>();
            Text t = g.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.fontStyle = style; t.color = col; t.alignment = align;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        private Button MakeButton(RectTransform parent, string label, Color bg, Color txt, float width, Action onClick)
        {
            GameObject g = new GameObject("Btn_" + label);
            g.transform.SetParent(parent, false);
            g.AddComponent<RectTransform>();
            LayoutElement le = g.AddComponent<LayoutElement>();
            le.preferredWidth = width; le.minWidth = width;
            Image img = g.AddComponent<Image>();
            if (rounded != null) { img.sprite = rounded; img.type = Image.Type.Sliced; }
            img.color = bg;
            Outline ol = g.AddComponent<Outline>();
            ol.effectColor = Gold; ol.effectDistance = new Vector2(1.5f, -1.5f);
            Button b = g.AddComponent<Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(() => { SoundManager.Instance?.Play("ui_click", 0.6f); onClick?.Invoke(); });
            g.AddComponent<UIHoverFX>().Configure(1.03f);
            Text t = MakeText(g.GetComponent<RectTransform>(), uiFont, 16, FontStyle.Bold, txt, TextAnchor.MiddleCenter);
            t.text = label;
            Fill(t.rectTransform);
            return b;
        }
    }
}
