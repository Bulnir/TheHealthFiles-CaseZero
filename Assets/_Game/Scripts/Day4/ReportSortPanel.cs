using System;
using System.Collections.Generic;
using HealthFiles.Day2;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles.Day4
{
    /// <summary>
    /// Day 4, scene 4.4: the report. Eight statement cards, each filed into one of three piles:
    /// Verified fact / Unsupported claim / Still open.
    /// Styled as an official MDHA single-view draft sheet (all 8 rows visible simultaneously with zero scrolling,
    /// burgundy/brass editorial header, subtle left status stripes, and crisp bordered stamp buttons).
    /// </summary>
    public class ReportSortPanel : MonoBehaviour
    {
        public bool IsOpen => gameObject.activeSelf;
        public bool Submitted { get; private set; }
        public int CorrectCount { get; private set; }
        public bool PanicTone { get; private set; }    // an unsupported scary claim was filed as a fact
        public bool AdvertTone { get; private set; }   // an unsupported advertising claim was filed as a fact

        /// <summary>Player's pile per statement (same order as FinalDayData.Statements).</summary>
        public FinalDayData.Pile[] Choices { get; private set; }

        public event Action OnSubmitted;
        public event Action OnContinue;

        private readonly List<Button[]> rowButtons = new List<Button[]>();
        private readonly List<Outline[]> rowBtnOutlines = new List<Outline[]>();
        private readonly List<Text> rowResult = new List<Text>();
        private readonly List<Image> rowBackground = new List<Image>();
        private readonly List<Image> rowStripe = new List<Image>();
        private Button submitButton;
        private Text submitLabel;
        private Text scoreText;
        private bool guided;

        private Texture2D circleTex;
        private Sprite circleSprite;

        // Case Zero locked editorial palette
        private static readonly Color Burgundy       = new Color(0.388f, 0.122f, 0.173f, 1f); // #631F2C
        private static readonly Color GoldBrass      = new Color(0.761f, 0.600f, 0.278f, 1f); // #C29947
        private static readonly Color ForestEmerald  = new Color(0.110f, 0.369f, 0.290f, 1f); // #1C5E4A
        private static readonly Color SheetBg        = new Color(0.969f, 0.945f, 0.902f, 1f); // #F7F1E6
        private static readonly Color BandBg         = new Color(0.937f, 0.906f, 0.847f, 1f); // #EFE7D8
        private static readonly Color RowBg          = new Color(0.996f, 0.984f, 0.961f, 1f); // #FEFBF5
        private static readonly Color RowOkBg        = new Color(0.953f, 0.980f, 0.965f, 1f); // subtle archival sage tint
        private static readonly Color RowWrongBg     = new Color(0.992f, 0.953f, 0.949f, 1f); // subtle archival rose tint
        private static readonly Color BtnIdleBg      = new Color(0.953f, 0.925f, 0.878f, 1f); // #F3ECE0
        private static readonly Color BtnIdleBorder  = new Color(0.808f, 0.753f, 0.667f, 1f); // #CEC0AA
        private static readonly Color InkDark        = new Color(0.118f, 0.075f, 0.082f, 1f);
        private static readonly Color InkMuted       = new Color(0.320f, 0.270f, 0.245f, 1f);
        private static readonly Color WrongCrimson   = new Color(0.549f, 0.114f, 0.141f, 1f); // #8C1D24

        private static readonly Color[] PileColors =
        {
            new Color(0.110f, 0.369f, 0.290f, 1f), // verified: forest emerald #1C5E4A
            new Color(0.490f, 0.118f, 0.169f, 1f), // unsupported: deep wine crimson #7D1E2B
            new Color(0.604f, 0.396f, 0.094f, 1f)  // still open: warm amber ochre #9A6518
        };

        public static ReportSortPanel Create(Transform canvasRoot)
        {
            RectTransform dim = CaseUI.MakePanel(canvasRoot, "Day4_ReportPanel", new Color(0.04f, 0.03f, 0.035f, 0.84f));
            CaseUI.Fill(dim);
            ReportSortPanel panel = dim.gameObject.AddComponent<ReportSortPanel>();
            panel.CreateAssets();
            panel.Build(dim);
            dim.gameObject.SetActive(false);
            return panel;
        }

        private void OnDestroy()
        {
            if (circleTex != null) Destroy(circleTex);
            if (circleSprite != null) Destroy(circleSprite);
        }

        private void CreateAssets()
        {
            const int size = 32;
            circleTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            circleTex.filterMode = FilterMode.Bilinear;
            float half = size * 0.5f;
            float r = half - 1.2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half + 0.5f;
                    float dy = y - half + 0.5f;
                    float a = Mathf.Clamp01(r + 0.75f - Mathf.Sqrt(dx * dx + dy * dy));
                    circleTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            circleTex.Apply();
            circleSprite = Sprite.Create(circleTex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private void Build(RectTransform root)
        {
            Choices = new FinalDayData.Pile[FinalDayData.Statements.Length];
            for (int i = 0; i < Choices.Length; i++) Choices[i] = FinalDayData.Pile.None;

            // Main Parchment Sheet with Brass Gold Border
            RectTransform window = CaseUI.MakePanel(root, "Window", SheetBg);
            CaseUI.Center(window, new Vector2(1168f, 680f));
            Outline winOl = window.gameObject.AddComponent<Outline>();
            winOl.effectColor = GoldBrass;
            winOl.effectDistance = new Vector2(2.5f, -2.5f);

            // 1) Official Burgundy & Brass Header (46px)
            RectTransform header = CaseUI.MakePanel(window, "Header", Burgundy, false);
            CaseUI.TopBand(header, 46f);

            RectTransform headerTrim = CaseUI.MakePanel(header, "HeaderGoldTrim", GoldBrass, false);
            CaseUI.BottomBand(headerTrim, 2.5f);

            RectTransform draftBadge = CaseUI.MakePanel(header, "DraftBadge", GoldBrass, false);
            draftBadge.anchorMin = draftBadge.anchorMax = new Vector2(0f, 0.5f);
            draftBadge.pivot = new Vector2(0f, 0.5f);
            draftBadge.sizeDelta = new Vector2(96f, 22f);
            draftBadge.anchoredPosition = new Vector2(16f, 1f);
            Text badgeTxt = CaseUI.MakeText(draftBadge, "<b>MDHA DRAFT</b>", 10, new Color(0.14f, 0.08f, 0.04f, 1f), TextAnchor.MiddleCenter);
            CaseUI.Fill(badgeTxt.rectTransform);

            Text title = CaseUI.MakeText(header,
                "<b>THE CASE ZERO REPORT</b>   <color=#C29947>·</color>   <color=#EAD8BE><size=13>Classify all 8 statements before Medora Live.</size></color>",
                16, new Color(0.985f, 0.949f, 0.894f, 1f), TextAnchor.MiddleLeft);
            RectTransform trt = title.rectTransform;
            trt.anchorMin = new Vector2(0f, 0f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.offsetMin = new Vector2(124f, 2f);
            trt.offsetMax = new Vector2(-120f, 0f);

            Button close = CaseUI.MakeButton(header, "Close  ✕", new Color(0f, 0f, 0f, 0.26f), new Color(0.95f, 0.91f, 0.85f, 1f), Hide, 30f, 12);
            RectTransform crt = close.GetComponent<RectTransform>();
            crt.anchorMin = crt.anchorMax = new Vector2(1f, 0.5f);
            crt.pivot = new Vector2(1f, 0.5f);
            crt.sizeDelta = new Vector2(94f, 30f);
            crt.anchoredPosition = new Vector2(-12f, 1f);

            // 2) Compact Legend Ribbon (30px)
            RectTransform legendBar = CaseUI.MakePanel(window, "LegendBar", BandBg, false);
            CaseUI.TopBand(legendBar, 30f, 46f);
            RectTransform legendLine = CaseUI.MakePanel(legendBar, "LegendDivider", new Color(0.84f, 0.79f, 0.71f, 1f), false);
            CaseUI.BottomBand(legendLine, 1f);

            Text legendTxt = CaseUI.MakeText(legendBar,
                "On each card press <b><color=#1C5E4A>Fact</color></b>, <b><color=#7D1E2B>Unsupported</color></b> or <b><color=#9A6518>Open</color></b>.   " +
                "The line under each card says which evidence to think about.   Changed your mind?  <b>↺</b> puts it back.",
                12, InkMuted, TextAnchor.MiddleCenter);
            CaseUI.Fill(legendTxt.rectTransform, 4f);

            // 3) a board with four columns. Statements start in "To sort"; each card has three small pile
            //    buttons and moves into that column. Every column scrolls on its own, so everything always fits.
            RectTransform listArea = CaseUI.MakeEmpty(window, "Columns");
            listArea.anchorMin = new Vector2(0f, 0f);
            listArea.anchorMax = new Vector2(1f, 1f);
            listArea.offsetMin = new Vector2(12f, 66f);
            listArea.offsetMax = new Vector2(-12f, -82f);
            HorizontalLayoutGroup cols = CaseUI.AddHorizontal(listArea.gameObject, 10);
            cols.childControlWidth = true; cols.childForceExpandWidth = true;
            cols.childControlHeight = true; cols.childForceExpandHeight = true;

            string[] colTitles = { "TO SORT", "VERIFIED FACT", "UNSUPPORTED CLAIM", "STILL OPEN" };
            string[] colDefs = { "Pick a pile on each card", "The board proves it", "Evidence does not back it", "Nobody can answer it yet" };
            Color[] colColors = { InkMuted, PileColors[0], PileColors[1], PileColors[2] };
            for (int c = 0; c < 4; c++) columnContent[c] = BuildColumn(listArea, colTitles[c], colDefs[c], colColors[c]);

            for (int i = 0; i < FinalDayData.Statements.Length; i++)
            {
                BuildRow(columnContent[0], i);
            }

            // 4) Editorial Footer (56px)
            RectTransform footer = CaseUI.MakePanel(window, "Footer", BandBg, false);
            CaseUI.BottomBand(footer, 56f);

            RectTransform footerTrim = CaseUI.MakePanel(footer, "FooterGoldTrim", GoldBrass, false);
            CaseUI.TopBand(footerTrim, 2.5f);

            scoreText = CaseUI.MakeText(footer, "", 14, InkDark, TextAnchor.MiddleLeft);
            RectTransform st = scoreText.rectTransform;
            st.anchorMin = new Vector2(0f, 0f);
            st.anchorMax = new Vector2(0.72f, 1f);
            st.offsetMin = new Vector2(18f, 2f);
            st.offsetMax = new Vector2(-10f, -2f);

            submitButton = CaseUI.MakeButton(footer, "Check the report  →", ForestEmerald, Color.white, PressSubmit, 40f, 15);
            RectTransform sb = submitButton.GetComponent<RectTransform>();
            sb.anchorMin = sb.anchorMax = new Vector2(1f, 0.5f);
            sb.pivot = new Vector2(1f, 0.5f);
            sb.sizeDelta = new Vector2(246f, 38f);
            sb.anchoredPosition = new Vector2(-16f, -1f);
            Outline subOl = submitButton.gameObject.AddComponent<Outline>();
            subOl.effectColor = new Color(0.55f, 0.82f, 0.71f, 0.45f);
            subOl.effectDistance = new Vector2(1f, -1f);
            submitLabel = submitButton.GetComponentInChildren<Text>();
        }

        private void BuildRow(RectTransform parent, int index)
        {
            FinalDayData.Statement s = FinalDayData.Statements[index];

            RectTransform row = CaseUI.MakePanel(parent, "Statement_" + index, RowBg, false);
            LayoutElement rowLe = CaseUI.SetLayout(row.gameObject, CardHeight);
            rowLe.flexibleHeight = 0f;
            cardRects.Add(row);
            cardLayouts.Add(rowLe);
            Outline rowOl = row.gameObject.AddComponent<Outline>();
            rowOl.effectColor = new Color(0.867f, 0.820f, 0.745f, 1f); // #DDD1BE
            rowOl.effectDistance = new Vector2(1f, -1f);
            rowBackground.Add(row.GetComponent<Image>());

            // Subtle 4.5px left accent stripe (Gold Brass in draft -> Emerald / Crimson after checking)
            RectTransform stripe = CaseUI.MakePanel(row, "LeftStripe", GoldBrass, false);
            stripe.anchorMin = new Vector2(0f, 0f);
            stripe.anchorMax = new Vector2(0f, 1f);
            stripe.pivot = new Vector2(0f, 0.5f);
            stripe.sizeDelta = new Vector2(4.5f, 0f);
            stripe.anchoredPosition = Vector2.zero;
            rowStripe.Add(stripe.GetComponent<Image>());

            // Circular Burgundy Number Badge (1..8)
            GameObject numGo = new GameObject("NumBadge", typeof(RectTransform));
            numGo.transform.SetParent(row, false);
            RectTransform nrt = numGo.GetComponent<RectTransform>();
            nrt.anchorMin = nrt.anchorMax = new Vector2(0f, 1f);
            nrt.sizeDelta = new Vector2(22f, 22f);
            nrt.anchoredPosition = new Vector2(20f, -18f);
            Image nImg = numGo.AddComponent<Image>();
            nImg.sprite = circleSprite;
            nImg.color = Burgundy;
            nImg.raycastTarget = false;

            Text numTxt = CaseUI.MakeText(numGo.transform, $"<b>{index + 1}</b>", 11, new Color(0.985f, 0.949f, 0.894f, 1f), TextAnchor.MiddleCenter);
            CaseUI.Fill(numTxt.rectTransform);

            // Bold Statement Text
            Text txt = CaseUI.MakeText(row, $"<b>{s.Text}</b>", 14, InkDark, TextAnchor.UpperLeft);
            RectTransform tr = txt.rectTransform;
            tr.anchorMin = new Vector2(0f, 1f);
            tr.anchorMax = new Vector2(1f, 1f);
            tr.pivot = new Vector2(0.5f, 1f);
            tr.offsetMin = new Vector2(38f, -54f);
            tr.offsetMax = new Vector2(-10f, -8f);
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = 11;
            txt.resizeTextMaxSize = 14;

            // Evidence hint (Show evidence) / explanation after checking, under the statement
            Text result = CaseUI.MakeText(row, "", 11, InkMuted, TextAnchor.UpperLeft);
            RectTransform rr = result.rectTransform;
            rr.anchorMin = new Vector2(0f, 0f);
            rr.anchorMax = new Vector2(1f, 1f);
            rr.offsetMin = new Vector2(12f, 64f);
            rr.offsetMax = new Vector2(-10f, -56f);
            result.resizeTextForBestFit = true;
            result.resizeTextMinSize = 9;
            result.resizeTextMaxSize = 11;
            rowResult.Add(result);

            // Small tool: put the card back (the hint text above is always visible)
            rr.offsetMin = new Vector2(12f, 40f);
            rr.offsetMax = new Vector2(-44f, -56f);
            Button back= CaseUI.MakeButton(row, "↺", new Color(0.93f, 0.89f, 0.80f, 1f), Burgundy, () => PutBack(index), 22f, 13);
            RectTransform bkr = back.GetComponent<RectTransform>();
            bkr.anchorMin = bkr.anchorMax = new Vector2(1f, 0f); bkr.pivot = new Vector2(1f, 0f);
            bkr.sizeDelta = new Vector2(30f, 22f); bkr.anchoredPosition = new Vector2(-10f, 40f);
            backButtons.Add(back.gameObject);
            back.gameObject.SetActive(false);

            // Three pile buttons along the bottom of the card
            RectTransform buttons = CaseUI.MakeEmpty(row, "Piles");
            buttons.anchorMin = new Vector2(0f, 0f);
            buttons.anchorMax = new Vector2(1f, 0f);
            buttons.pivot = new Vector2(0.5f, 0f);
            buttons.offsetMin = new Vector2(10f, 8f);
            buttons.offsetMax = new Vector2(-10f, 36f);
            HorizontalLayoutGroup hlg = CaseUI.AddHorizontal(buttons.gameObject, 6);
            hlg.childControlHeight = true;
            hlg.childForceExpandHeight = true;

            Button[] bs = new Button[3];
            Outline[] ols = new Outline[3];
            string[] shortNames = { "Fact", "Unsupported", "Open" };
            for (int p = 0; p < 3; p++)
            {
                int pile = p;
                Button b = CaseUI.MakeButton(buttons, shortNames[p], BtnIdleBg, PileColors[p],
                    () => Choose(index, (FinalDayData.Pile)pile), 28f, 12);
                Outline bol = b.gameObject.AddComponent<Outline>();
                bol.effectColor = BtnIdleBorder;
                bol.effectDistance = new Vector2(1f, -1f);
                Text bTxt = b.GetComponentInChildren<Text>();
                if (bTxt != null) bTxt.fontStyle = FontStyle.Bold;
                bs[p] = b;
                ols[p] = bol;
            }
            rowButtons.Add(bs);
            rowBtnOutlines.Add(ols);
        }

        // ------------------------------------------------------------------ columns

        private const float CardHeight = 128f;
        private readonly RectTransform[] columnContent = new RectTransform[4];
        private readonly Text[] columnCounts = new Text[4];
        private readonly List<RectTransform> cardRects = new List<RectTransform>();
        private readonly List<LayoutElement> cardLayouts = new List<LayoutElement>();
        private readonly List<GameObject> evidenceButtons = new List<GameObject>();
        private readonly List<GameObject> backButtons = new List<GameObject>();
        private readonly HashSet<int> evidenceShown = new HashSet<int>();

        private RectTransform BuildColumn(RectTransform parent, string title, string definition, Color accent)
        {
            RectTransform col = CaseUI.MakePanel(parent, "Col_" + title, new Color(0.93f, 0.90f, 0.84f, 1f), false);
            Outline o = col.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(accent.r, accent.g, accent.b, 0.55f); o.effectDistance = new Vector2(1f, -1f);

            RectTransform head = CaseUI.MakePanel(col, "Head", accent, false);
            CaseUI.TopBand(head, 46f);
            Text ht = CaseUI.MakeText(head, $"<b>{title}</b>\n<size=11>{definition}</size>", 13, Color.white, TextAnchor.MiddleLeft);
            CaseUI.Fill(ht.rectTransform, 10f);
            int idx = System.Array.IndexOf(columnContent, null);
            Text count = CaseUI.MakeText(head, "", 13, Color.white, TextAnchor.MiddleRight);
            CaseUI.Fill(count.rectTransform, 10f);
            if (idx >= 0) columnCounts[idx] = count;

            RectTransform area = CaseUI.MakeEmpty(col, "Area");
            area.anchorMin = Vector2.zero; area.anchorMax = Vector2.one;
            area.offsetMin = new Vector2(6f, 6f); area.offsetMax = new Vector2(-6f, -52f);
            RectTransform content = CaseUI.MakeScrollArea(area, new Color(0f, 0f, 0f, 0f), 8, 2);
            return content;
        }

        private void RefreshColumnCounts()
        {
            int[] n = new int[4];
            foreach (FinalDayData.Pile p in Choices) n[p == FinalDayData.Pile.None ? 0 : (int)p + 1]++;
            for (int c = 0; c < 4; c++) if (columnCounts[c] != null) columnCounts[c].text = $"<b>{n[c]}</b>";
        }

        private void MoveCard(int index, int column)
        {
            if (index < 0 || index >= cardRects.Count || columnContent[column] == null) return;
            cardRects[index].SetParent(columnContent[column], false);
            backButtons[index].SetActive(column != 0 && !Submitted);
            RefreshColumnCounts();
            LayoutRebuilder.ForceRebuildLayoutImmediate(columnContent[column]);
        }

        private void PutBack(int index)
        {
            if (Submitted) return;
            Choices[index] = FinalDayData.Pile.None;
            for (int p = 0; p < 3; p++)
            {
                rowButtons[index][p].GetComponent<Image>().color = BtnIdleBg;
                rowButtons[index][p].GetComponentInChildren<Text>().color = PileColors[p];
                rowBtnOutlines[index][p].effectColor = BtnIdleBorder;
            }
            rowStripe[index].color = GoldBrass;
            MoveCard(index, 0);
            SoundManager.Instance?.Play("ui_click", 0.4f);
            RefreshFooter();
        }

        private void ToggleEvidence(int index)
        {
            if (Submitted) return;
            if (!evidenceShown.Add(index)) evidenceShown.Remove(index);
            rowResult[index].text = evidenceShown.Contains(index)
                ? "<color=#631F2C><b>Look at:</b></color> " + FinalDayData.Statements[index].HintCards
                : "";
            SoundManager.Instance?.Play("paper_rustle", 0.35f);
        }

        // ------------------------------------------------------------------ flow

        public void Show(bool guidedMode)
        {
            guided = guidedMode;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            if (!Submitted)
            {
                for (int i = 0; i < rowResult.Count; i++)
                {
                    // a short hint is always under the card (no extra button to press).
                    rowResult[i].text = "<color=#631F2C><b>Look at:</b></color> <i>" + FinalDayData.Statements[i].HintCards + "</i>";
                }
            }
            RefreshFooter();
            SoundManager.Instance?.Play("paper_rustle", 0.7f);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private void Choose(int index, FinalDayData.Pile pile)
        {
            if (Submitted) return;
            Choices[index] = pile;
            Button[] bs = rowButtons[index];
            Outline[] ols = rowBtnOutlines[index];
            for (int p = 0; p < bs.Length; p++)
            {
                bool on = p == (int)pile;
                bs[p].GetComponent<Image>().color = on ? PileColors[p] : BtnIdleBg;
                bs[p].GetComponentInChildren<Text>().color = on ? Color.white : PileColors[p];
                ols[p].effectColor = on ? PileColors[p] : BtnIdleBorder;
            }
            rowStripe[index].color = PileColors[(int)pile];
            MoveCard(index, (int)pile + 1);
            SoundManager.Instance?.Play("paper_rustle", 0.45f);
            RefreshFooter();
        }

        private int FiledCount()
        {
            int n = 0;
            foreach (FinalDayData.Pile p in Choices) if (p != FinalDayData.Pile.None) n++;
            return n;
        }

        private void RefreshFooter()
        {
            if (Submitted)
            {
                submitLabel.text = "Continue  →";
                submitButton.GetComponent<Image>().color = ForestEmerald;
                return;
            }
            int filed = FiledCount();
            bool ready = filed == Choices.Length;
            RefreshColumnCounts();
            scoreText.text = $"Filed: <b>{filed} / {Choices.Length}</b>" +
                             (ready ? "   <color=#1C5E4A>·   Ready to check. There is no second draft.</color>"
                                    : "   ·   Every statement needs a pile.");
            submitButton.interactable = ready;
            submitButton.GetComponent<Image>().color = ready ? ForestEmerald : new Color(0.55f, 0.53f, 0.49f, 0.75f);
            submitLabel.text = "Check the report  →";
        }

        private void PressSubmit()
        {
            if (Submitted)
            {
                Hide();
                OnContinue?.Invoke();
                return;
            }
            if (FiledCount() < Choices.Length) return;

            Submitted = true;
            CorrectCount = 0;
            PanicTone = false;
            AdvertTone = false;

            for (int i = 0; i < FinalDayData.Statements.Length; i++)
            {
                FinalDayData.Statement s = FinalDayData.Statements[i];
                bool ok = Choices[i] == s.Correct;
                if (ok) CorrectCount++;
                if (Choices[i] == FinalDayData.Pile.VerifiedFact && s.PanicIfVerified) PanicTone = true;
                if (Choices[i] == FinalDayData.Pile.VerifiedFact && s.AdvertIfVerified) AdvertTone = true;

                // Subtle editorial tint + crisp left status stripe (no harsh full-row neon highlight!)
                rowBackground[i].color = ok ? RowOkBg : RowWrongBg;
                rowStripe[i].color = ok ? ForestEmerald : WrongCrimson;

                rowResult[i].text = ok
                    ? $"<color=#1C5E4A><b>✓</b> {s.Why}</color>"
                    : $"<color=#8C1D24><b>✕ {FinalDayData.PileNames[(int)s.Correct]}:</b> {s.Why}</color>";
                rowResult[i].color = InkDark;
                if (i < cardLayouts.Count) cardLayouts[i].preferredHeight = CardHeight + 40f;
                if (i < evidenceButtons.Count) evidenceButtons[i].SetActive(false);
                if (i < backButtons.Count) backButtons[i].SetActive(false);
                if (i < rowResult.Count) rowResult[i].rectTransform.offsetMin = new Vector2(12f, 40f);

                int correctIdx = (int)s.Correct;
                int pickedIdx = (int)Choices[i];
                for (int p = 0; p < 3; p++)
                {
                    Button b = rowButtons[i][p];
                    Outline bol = rowBtnOutlines[i][p];
                    b.onClick.RemoveAllListeners();

                    if (p == correctIdx)
                    {
                        b.interactable = true; // keep crisp non-faded rendering
                        b.GetComponent<Image>().color = PileColors[p];
                        b.GetComponentInChildren<Text>().color = Color.white;
                        bol.effectColor = PileColors[p];
                    }
                    else if (!ok && p == pickedIdx)
                    {
                        b.interactable = true;
                        b.GetComponent<Image>().color = new Color(0.965f, 0.843f, 0.855f, 1f); // soft blush for wrong pick
                        b.GetComponentInChildren<Text>().color = WrongCrimson;
                        bol.effectColor = WrongCrimson;
                    }
                    else
                    {
                        b.interactable = false;
                        b.GetComponent<Image>().color = new Color(0.94f, 0.91f, 0.87f, 0.55f);
                        b.GetComponentInChildren<Text>().color = new Color(0.45f, 0.40f, 0.37f, 0.65f);
                        bol.effectColor = new Color(0.80f, 0.75f, 0.68f, 0.5f);
                    }
                }
            }

            string tone = PanicTone && AdvertTone ? "   <color=#8C1D24><b>The draft reads like panic AND like an advert.</b></color>"
                        : PanicTone ? "   <color=#8C1D24><b>The draft reads like panic.</b></color>"
                        : AdvertTone ? "   <color=#8C1D24><b>The draft reads like an advert.</b></color>"
                        : "   <color=#1C5E4A><b>Balanced: no fear, no hype.</b></color>";
            scoreText.text = $"Report: <b>{CorrectCount} / {Choices.Length}</b> in the right pile." + tone;
            submitButton.interactable = true;
            RefreshFooter();
            SoundManager.Instance?.Play(CorrectCount >= 6 ? "evidence_unlock" : "wrong_buzz", 0.7f);
            OnSubmitted?.Invoke();
        }
    }
}
