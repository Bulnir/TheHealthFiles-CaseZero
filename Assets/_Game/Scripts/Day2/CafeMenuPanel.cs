using System;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles.Day2
{
    /// <summary>
    /// small café cards for Caffè Aurora (Day 2 and Day 3): order at the counter, pick a pastry,
    /// read today's paper. One coffee and one pastry per visit.
    /// </summary>
    public class CafeMenuPanel : MonoBehaviour
    {
        private Text titleText;
        private Text bodyText;
        private RectTransform choices;
        private bool hadCoffee;
        private bool hadPastry;
        private SofiaShift shift;
        private Action<string> toast;

        public bool IsOpen => gameObject.activeSelf;

        public static CafeMenuPanel Create(Transform canvasRoot, SofiaShift shift, Action<string> toast)
        {
            RectTransform dim = CaseUI.MakePanel(canvasRoot, "CafeMenuPanel", new Color(0.03f, 0.02f, 0.03f, 0.35f));
            CaseUI.Fill(dim);
            CafeMenuPanel p = dim.gameObject.AddComponent<CafeMenuPanel>();
            p.shift = shift;
            p.toast = toast;
            p.Build(dim);
            dim.gameObject.SetActive(false);
            return p;
        }

        /// <summary>A new visit to the café: one coffee and one pastry again.</summary>
        public void BeginVisit()
        {
            hadCoffee = false;
            hadPastry = false;
        }

        private void Build(RectTransform root)
        {
            Button close = root.gameObject.AddComponent<Button>();
            close.transition = Selectable.Transition.None;
            close.onClick.AddListener(Close);

            RectTransform card = CaseUI.MakePanel(root, "Card", new Color(0.98f, 0.95f, 0.89f, 1f));
            CaseUI.Center(card, new Vector2(560f, 380f));
            Sprite rounded = Case01IconLibrary.CrispCardSprite;
            if (rounded != null) { Image ci = card.GetComponent<Image>(); ci.sprite = rounded; ci.type = Image.Type.Sliced; }
            Outline ol = card.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0.79f, 0.65f, 0.29f, 1f); ol.effectDistance = new Vector2(2f, -2f);

            RectTransform head = CaseUI.MakePanel(card, "Head", new Color(0.35f, 0.12f, 0.11f, 1f), false);
            CaseUI.TopBand(head, 58f);
            titleText = CaseUI.MakeText(head, "", 20, new Color(0.97f, 0.87f, 0.70f, 1f), TextAnchor.MiddleLeft);
            titleText.fontStyle = FontStyle.Bold;
            CaseUI.Fill(titleText.rectTransform, 20f);

            bodyText = CaseUI.MakeText(card, "", 16, CaseUI.InkPrimary, TextAnchor.UpperLeft);
            RectTransform br = bodyText.rectTransform;
            br.anchorMin = new Vector2(0f, 0f); br.anchorMax = new Vector2(1f, 1f);
            br.offsetMin = new Vector2(24f, 150f); br.offsetMax = new Vector2(-24f, -74f);

            choices = CaseUI.MakeEmpty(card, "Choices");
            choices.anchorMin = new Vector2(0f, 0f); choices.anchorMax = new Vector2(1f, 0f);
            choices.pivot = new Vector2(0.5f, 0f);
            choices.offsetMin = new Vector2(24f, 18f); choices.offsetMax = new Vector2(-24f, 140f);
            VerticalLayoutGroup v = CaseUI.AddVertical(choices.gameObject, 8, 0);
            v.childAlignment = TextAnchor.LowerCenter;
            v.childControlHeight = true; v.childForceExpandHeight = false;
        }

        private void Show(string title, string body)
        {
            titleText.text = title;
            bodyText.text = body;
            CaseUI.Clear(choices);
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            CafeAuroraScene.HideBackButtonWhilePanel(true);
            CaseAudio.Play("ui_click", 0.5f);
        }

        private void AddChoice(string label, Action onClick, bool primary = false)
        {
            Button b = CaseUI.MakeButton(choices, label, primary ? new Color(0.35f, 0.12f, 0.11f, 1f) : CaseUI.PaperBtn,
                                        primary ? Color.white : CaseUI.InkPrimary, () => onClick?.Invoke(), 40f, 15);
            Sprite rounded = Case01IconLibrary.CrispCardSprite;
            if (rounded != null) { Image bi = b.GetComponent<Image>(); bi.sprite = rounded; bi.type = Image.Type.Sliced; }
            CaseUI.SetLayout(b.gameObject, 40f);
        }

        public void Close()
        {
            gameObject.SetActive(false);
            CafeAuroraScene.HideBackButtonWhilePanel(false);
        }

        // ------------------------------------------------------------------ the counter

        public void OpenBarista(int day)
        {
            if (hadCoffee)
            {
                Show("THE COUNTER", "Barista: \"Another one? Come back tomorrow, I'll have the good beans.\"");
                AddChoice("Close", Close, true);
                return;
            }
            Show("THE COUNTER", day == 3
                ? "Barista: \"Back again! The usual, or something to take upstairs?\""
                : "Barista: \"Welcome back! We just reopened. What can I get you?\"");
            AddChoice("Espresso   ·   € 1.20", () => Order("Espresso. Short, strong, gone in two sips."));
            AddChoice("Cappuccino   ·   € 1.60", () => Order("Cappuccino. The foam has a little heart on it."));
            AddChoice("Takeaway coffee for later   ·   € 1.80", () =>
            {
                CampaignStateManager.Instance?.GrantCafeTakeawayCup();
                Order("A takeaway cup for later: one extra Caffeine Focus at your desk.");
            }, true);
        }

        private void Order(string result)
        {
            hadCoffee = true;
            SoundManager.Instance?.Play("evidence_unlock", 0.35f);
            Show("THE COUNTER", result);
            AddChoice("Thanks", Close, true);
        }

        // ------------------------------------------------------------------ the pastry case

        public void OpenPastry(int day)
        {
            if (hadPastry)
            {
                Show("PASTRY CASE", "You already had something sweet. Maybe tomorrow.");
                AddChoice("Close", Close, true);
                return;
            }
            Show("PASTRY CASE", "Warm cornetti, a tray of tiramisù and today's cake behind the glass.");
            AddChoice("Cornetto   ·   € 1.30", () => Eat("A warm cornetto. Flaky, buttery, a little too big."));
            AddChoice(day == 3 ? "Torta del giorno   ·   € 3.20" : "Tiramisù   ·   € 3.00", () => Eat(day == 3
                ? "A slice of today's cake. Marta was right, it's very good."
                : "Tiramisù. Coffee, cocoa, and a moment of calm."));
        }

        private void Eat(string result)
        {
            hadPastry = true;
            shift?.GrantSweetBreak();
            SoundManager.Instance?.Play("paper_rustle", 0.4f);
            Show("PASTRY CASE", result + "\n\n<b>Sweet break:</b> for the next hour, mistakes spread the rumor only half as much.");
            AddChoice("Back to my table", Close, true);
        }

        // ------------------------------------------------------------------ the paper

        public void OpenPaper(int day)
        {
            string body = day == 3
                ? "<b>MEDORA GAZETTE</b>\n\n<b>\"San Rocco approved VitaPulse\": a screenshot in every family chat</b>\n\n" +
                  "The hospital says it will clarify. Readers are asked not to forward images they cannot check."
                : "<b>MEDORA GAZETTE</b>\n\n<b>Caffè Aurora reopens after six months</b>\n\n" +
                  "Page 4: a wellness reel passes two million views. Experts say popularity is not proof.";
            Show("TODAY'S PAPER", body);
            AddChoice("Fold it back", Close, true);
        }
    }
}
