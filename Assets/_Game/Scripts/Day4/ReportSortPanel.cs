using System;
using System.Collections.Generic;
using HealthFiles.WP4;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles.Day4
{
    /// <summary>
    /// Day 4, scene 4.4: the report. Eight statement cards, each filed into one of three piles:
    /// Verified fact / Unsupported claim / Still open. The player files all eight, then presses "Check the report".
    /// There is no retry: the result feeds the ending. After checking, every card shows why it belongs where it does.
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
        private readonly List<Text> rowResult = new List<Text>();
        private readonly List<Image> rowBackground = new List<Image>();
        private Button submitButton;
        private Text submitLabel;
        private Text headerInfo;
        private Text scoreText;
        private bool guided;

        private static readonly Color[] PileColors =
        {
            new Color(0.17f, 0.42f, 0.30f, 1f), // verified: green
            new Color(0.55f, 0.15f, 0.16f, 1f), // unsupported: burgundy
            new Color(0.58f, 0.39f, 0.12f, 1f)  // still open: ochre
        };

        public static ReportSortPanel Create(Transform canvasRoot)
        {
            RectTransform dim = WP4UI.MakePanel(canvasRoot, "Day4_ReportPanel", new Color(0.03f, 0.03f, 0.04f, 0.80f));
            WP4UI.Fill(dim);
            ReportSortPanel panel = dim.gameObject.AddComponent<ReportSortPanel>();
            panel.Build(dim);
            dim.gameObject.SetActive(false);
            return panel;
        }

        private void Build(RectTransform root)
        {
            Choices = new FinalDayData.Pile[FinalDayData.Statements.Length];
            for (int i = 0; i < Choices.Length; i++) Choices[i] = FinalDayData.Pile.None;

            RectTransform window = WP4UI.MakePanel(root, "Window", WP4UI.PaperBase);
            WP4UI.Center(window, new Vector2(1160f, 680f));

            RectTransform header = WP4UI.MakePanel(window, "Header", WP4UI.AccentBurgundy, false);
            WP4UI.TopBand(header, 42f);
            Text title = WP4UI.MakeText(header,
                "<b>MEETING ROOM  ·  THE CASE ZERO REPORT  ·  DRAFT</b>   ·   File every statement into one pile.",
                15, WP4UI.PaperWhite, TextAnchor.MiddleLeft);
            WP4UI.Fill(title.rectTransform, 12f);

            Button close = WP4UI.MakeButton(header, "Close  ✕", new Color(0f, 0f, 0f, 0.25f), WP4UI.PaperWhite, Hide, 30f, 12);
            RectTransform crt = close.GetComponent<RectTransform>();
            crt.anchorMin = crt.anchorMax = new Vector2(1f, 0.5f);
            crt.pivot = new Vector2(1f, 0.5f);
            crt.sizeDelta = new Vector2(100f, 30f);
            crt.anchoredPosition = new Vector2(-8f, 0f);

            headerInfo = WP4UI.MakeText(window,
                "<b><color=#1F5E48>Verified fact</color></b> = the evidence on the board proves it.     " +
                "<b><color=#8C1D24>Unsupported claim</color></b> = people say it, but the evidence does not back it.     " +
                "<b><color=#94631F>Still open</color></b> = a fair question nobody can answer yet.",
                13, WP4UI.InkPrimary);
            RectTransform hi = headerInfo.rectTransform;
            hi.anchorMin = new Vector2(0f, 1f);
            hi.anchorMax = new Vector2(1f, 1f);
            hi.pivot = new Vector2(0.5f, 1f);
            hi.offsetMin = new Vector2(18f, -96f);
            hi.offsetMax = new Vector2(-18f, -50f);

            RectTransform listArea = WP4UI.MakeEmpty(window, "List");
            listArea.anchorMin = new Vector2(0f, 0f);
            listArea.anchorMax = new Vector2(1f, 1f);
            listArea.offsetMin = new Vector2(14f, 70f);
            listArea.offsetMax = new Vector2(-14f, -100f);
            RectTransform content = WP4UI.MakeScrollArea(listArea, new Color(0f, 0f, 0f, 0.04f), 6, 6);

            for (int i = 0; i < FinalDayData.Statements.Length; i++)
            {
                BuildRow(content, i);
            }

            RectTransform footer = WP4UI.MakeEmpty(window, "Footer");
            WP4UI.BottomBand(footer, 56f, 8f);
            footer.offsetMin = new Vector2(18f, footer.offsetMin.y);
            footer.offsetMax = new Vector2(-18f, footer.offsetMax.y);

            scoreText = WP4UI.MakeText(footer, "", 15, WP4UI.InkPrimary, TextAnchor.MiddleLeft);
            RectTransform st = scoreText.rectTransform;
            st.anchorMin = new Vector2(0f, 0f);
            st.anchorMax = new Vector2(0.62f, 1f);
            st.offsetMin = st.offsetMax = Vector2.zero;

            submitButton = WP4UI.MakeButton(footer, "Check the report  →", WP4UI.AccentSage, Color.white, PressSubmit, 46f, 16);
            RectTransform sb = submitButton.GetComponent<RectTransform>();
            sb.anchorMin = new Vector2(0.64f, 0f);
            sb.anchorMax = new Vector2(1f, 1f);
            sb.offsetMin = sb.offsetMax = Vector2.zero;
            submitLabel = submitButton.GetComponentInChildren<Text>();
        }

        private void BuildRow(RectTransform content, int index)
        {
            FinalDayData.Statement s = FinalDayData.Statements[index];

            RectTransform row = WP4UI.MakePanel(content, "Statement_" + index, WP4UI.PaperWhite);
            WP4UI.SetLayout(row.gameObject, 72f);
            rowBackground.Add(row.GetComponent<Image>());

            Text txt = WP4UI.MakeText(row, $"<b>{index + 1}.</b>  {s.Text}", 15, WP4UI.InkPrimary, TextAnchor.MiddleLeft);
            RectTransform tr = txt.rectTransform;
            tr.anchorMin = new Vector2(0f, 0.45f);
            tr.anchorMax = new Vector2(0.44f, 1f);
            tr.offsetMin = new Vector2(12f, 2f);
            tr.offsetMax = new Vector2(0f, -2f);

            // Result / hint line (under the statement, right of it after checking)
            Text result = WP4UI.MakeText(row, "", 11, WP4UI.InkMuted, TextAnchor.LowerLeft);
            RectTransform rr = result.rectTransform;
            rr.anchorMin = new Vector2(0f, 0f);
            rr.anchorMax = new Vector2(1f, 0.45f);
            rr.offsetMin = new Vector2(34f, 3f);
            rr.offsetMax = new Vector2(-12f, 0f);
            rowResult.Add(result);

            RectTransform buttons = WP4UI.MakeEmpty(row, "Piles");
            buttons.anchorMin = new Vector2(0.45f, 0.45f);
            buttons.anchorMax = new Vector2(1f, 1f);
            buttons.offsetMin = new Vector2(0f, 2f);
            buttons.offsetMax = new Vector2(-10f, -4f);
            WP4UI.AddHorizontal(buttons.gameObject, 8);

            Button[] bs = new Button[3];
            for (int p = 0; p < 3; p++)
            {
                int pile = p;
                bs[p] = WP4UI.MakeButton(buttons, FinalDayData.PileNames[p], WP4UI.PaperBtn, WP4UI.InkPrimary,
                    () => Choose(index, (FinalDayData.Pile)pile), 30f, 13);
            }
            rowButtons.Add(bs);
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
                    rowResult[i].text = guided ? "<i>Look at: " + FinalDayData.Statements[i].HintCards + "</i>" : "";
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
            for (int p = 0; p < bs.Length; p++)
            {
                bool on = p == (int)pile;
                bs[p].GetComponent<Image>().color = on ? PileColors[p] : WP4UI.PaperBtn;
                bs[p].GetComponentInChildren<Text>().color = on ? Color.white : WP4UI.InkPrimary;
            }
            SoundManager.Instance?.Play("ui_click", 0.45f);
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
                return;
            }
            int filed = FiledCount();
            scoreText.text = $"Filed: <b>{filed} / {Choices.Length}</b>" +
                             (filed < Choices.Length ? "   ·   Every statement needs a pile." : "   ·   Ready to check. There is no second draft.");
            submitButton.interactable = filed == Choices.Length;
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

                rowBackground[i].color = ok ? new Color(0.86f, 0.94f, 0.86f, 1f) : new Color(0.98f, 0.86f, 0.84f, 1f);
                rowResult[i].text = ok
                    ? $"<color=#1F5E48><b>✓</b></color> {s.Why}"
                    : $"<color=#8C1D24><b>✕ {FinalDayData.PileNames[(int)s.Correct]}.</b></color> {s.Why}";
                rowResult[i].color = WP4UI.InkPrimary;
                foreach (Button b in rowButtons[i]) b.interactable = false;
                Button right = rowButtons[i][(int)s.Correct];
                right.interactable = true; // keep the correct pile readable
                right.GetComponent<Image>().color = ok ? PileColors[(int)s.Correct] : new Color(PileColors[(int)s.Correct].r, PileColors[(int)s.Correct].g, PileColors[(int)s.Correct].b, 0.55f);
                right.GetComponentInChildren<Text>().color = Color.white;
                right.onClick.RemoveAllListeners();
            }

            string tone = PanicTone && AdvertTone ? "  <color=#8C1D24><b>The draft reads like panic AND like an advert.</b></color>"
                        : PanicTone ? "  <color=#8C1D24><b>The draft reads like panic.</b></color>"
                        : AdvertTone ? "  <color=#8C1D24><b>The draft reads like an advert.</b></color>"
                        : "  <color=#1F5E48><b>Balanced: no fear, no hype.</b></color>";
            scoreText.text = $"Report: <b>{CorrectCount} / {Choices.Length}</b> in the right pile." + tone;
            submitButton.interactable = true;
            RefreshFooter();
            SoundManager.Instance?.Play(CorrectCount >= 6 ? "evidence_unlock" : "wrong_buzz", 0.7f);
            OnSubmitted?.Invoke();
        }
    }
}
