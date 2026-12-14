using System;
using UnityEngine;
using UnityEngine.UI;
using HealthFiles.WP4;

namespace HealthFiles.WP5
{
    /// <summary>
    /// WP5, Day 3 (Screenplay 3.10): Marta Bianchi (71) at Caffè Aurora, 15:00. Opens on top of the 3D café.
    ///
    /// Left: Marta (portrait, her lines from marta_lines.json). Right: her phone, family group "Famiglia" (23),
    /// a message "Forwarded many times" with Daniel's altered screenshot, and Rule #11 (check before you forward).
    /// Trace the forward: tap "Forwarded from" four times: Marta - cousin Rita - group "Medora Mums" -
    /// "VP Ambassador #114" (VitaPulse Ambassador programme by Clickora Media) -> evidence forward_chain.
    /// Then Marta answers her family: A delete quietly (Rumor stays), B reply kindly with the hospital's guidance
    /// (Rumor -10, she will call tomorrow), C tell her she should have known better (she leaves, mistake).
    /// Barista: takeaway cup (one extra Caffeine Focus). Leave -> back to Room 504.
    /// </summary>
    public class MartaCafePanel : MonoBehaviour
    {
        public bool IsOpen => gameObject.activeSelf;

        /// <summary>'A', 'B' or 'C' once Marta has answered her family, '-' before.</summary>
        public char Outcome { get; private set; } = '-';

        private static readonly Color CafeBrown = new Color(0.36f, 0.22f, 0.15f, 1f);
        private static readonly Color CafeCream = new Color(0.96f, 0.93f, 0.87f, 0.98f);
        private static readonly Color ChatGreen = new Color(0.86f, 0.97f, 0.84f, 1f);

        private SofiaShift shift;
        private Action<string> toast;
        private Action onLeave;

        private Text martaText;
        private Text noteText;
        private RectTransform leftButtons;
        private RectTransform chain;
        private int traceStep;
        private bool traced;

        private static readonly string[] ChainSteps =
        {
            "<b>Cousin Rita</b>  ·  forwarded it to Famiglia at 07:12\n<size=12><i>\"From the mums' group! Share it!\"</i></size>",
            "<b>Group \"Medora Mums\"</b>  ·  1,204 members  ·  forwarded many times\n<size=12><i>first posted here at 06:40</i></size>",
            "<b>VP Ambassador #114</b>  ·  account created 9 days ago\n<size=12><i>Profile: \"Join the VitaPulse Ambassador programme by <b>Clickora Media</b>. " +
                "Earn rewards for every share!\"</i></size>"
        };

        public static MartaCafePanel Create(Transform canvasRoot, SofiaShift shift, Action<string> toast, Action onLeave)
        {
            RectTransform dim = WP4UI.MakePanel(canvasRoot, "MartaCafePanel", new Color(0f, 0f, 0f, 0.2f));
            WP4UI.Fill(dim);
            MartaCafePanel p = dim.gameObject.AddComponent<MartaCafePanel>();
            p.shift = shift;
            p.toast = toast;
            p.onLeave = onLeave;
            p.Build(dim);
            dim.gameObject.SetActive(false);
            return p;
        }

        public void Open()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            if (traceStep == 0 && !traced) ShowIntro();
        }

        // ------------------------------------------------------------------ flow

        private void ShowIntro()
        {
            martaText.text = "<i>(Marta waves her phone from the window table, next to a slice of cake.)</i>\n\n" +
                             "<b>Marta:</b> \"You're from the health office, aren't you? Then you'll be pleased. Look what my " +
                             "cousin sent! San Rocco confirms it: the app finds heart disease! " +
                             Line("intro", null, "I've already sent it to all twenty-three of us.") + "\"";
            noteText.text = "<b>RULE #11 · CHECK BEFORE YOU FORWARD</b>\nBefore you share, ask: who wrote this first? " +
                            "\"Forwarded many times\" means nobody in the chain checked.\n" +
                            "<size=11><i>Pennycook et al., 2020: a short accuracy prompt makes people share fewer false headlines.</i></size>";
            WP4UI.Clear(leftButtons);
            AddLeftButton("Ask why she forwarded it", () =>
                martaText.text = "<b>Marta:</b> \"" + Line("hint", "forward_chain",
                    "I forwarded it because if it helps one person, it's worth it.") + "\"", WP4UI.PaperBtn);
            AddLeftButton("\"It's from your cousin, so it's fine\"", () =>
            {
                shift.RegisterMistake("a cousin is not a source: the message was never traced", 3f);
                PersonalizationManager.Instance?.RecordMistake(DhliDomain.Reliability, 4);
                martaText.text = "<b>Marta:</b> \"" + Line("wrong_answer", null, "Cousin sent it. It's fine.") + "\"\n\n" +
                                 "<color=#7A2E2E>Rule #11: look at who sent it <b>first</b>. Tap \"Forwarded from\" on her phone.</color>";
            }, WP4UI.PaperBtn);
        }

        private void TraceNext()
        {
            if (traced) return;
            WP4Audio.Play("ui_click", 0.6f);
            if (traceStep < ChainSteps.Length)
            {
                AddChainCard(ChainSteps[traceStep], traceStep == ChainSteps.Length - 1);
                traceStep++;
                if (traceStep < ChainSteps.Length) AddTraceButton();
                else AddCollectButton();
            }
        }

        private void CollectChain()
        {
            if (traced) return;
            traced = true;
            EvidenceManager.Instance?.AddEvidence("forward_chain");
            PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Reliability, 8);
            shift.AddRumor(-6f);
            WP4Audio.Play("objection_sting", 0.6f);
            toast("Evidence: Marta's Forwarded Message - Chain Traced. It began with a Clickora ambassador, not a hospital.");

            martaText.text = "<b>Marta:</b> \"" + Line("correct_answer", "forward_chain",
                                 "The message came from VP Ambassador #114, not the hospital.") + "\"\n\n" +
                             "\"So it started with someone called VP Ambassador, not the hospital. I never looked at who sent it first.\"\n\n" +
                             "<b>How should Marta answer her family?</b>";
            WP4UI.Clear(leftButtons);
            AddLeftButton("A · Delete it quietly", () => Answer('A'), WP4UI.PaperBtn);
            AddLeftButton("B · Reply kindly with the hospital's guidance link", () => Answer('B'), WP4UI.AccentSage);
            AddLeftButton("C · Tell her she should have known better", () => Answer('C'), WP4UI.PaperBtn);
        }

        private void Answer(char choice)
        {
            if (Outcome != '-') return;
            Outcome = choice;
            CampaignStateManager campaign = CampaignStateManager.Instance;
            switch (choice)
            {
                case 'A':
                    martaText.text = "<b>Marta:</b> \"" + Line("outcome_a", null,
                        "I'll delete it, but my family will still think it's true.") + "\"\n\n<i>The family still believes it. The Rumor Meter stays the same.</i>";
                    campaign?.SetNpcOutcome("marta", false);
                    break;
                case 'B':
                    martaText.text = "<b>Marta:</b> \"I checked, it's not true, here's the hospital's page.\"  <i>(she types it in Famiglia)</i>\n\n\"" +
                        Line("outcome_b", null, "Two of my relatives really appreciated it.") + "\"\n\n" +
                        "\"I taught children to check their answers for thirty years. I should have checked mine. Thank you, dear.\"";
                    shift.AddRumor(-10f);
                    PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Reliability, 5);
                    campaign?.SetNpcOutcome("marta", true);
                    WP4Audio.Play("evidence_unlock", 0.6f);
                    break;
                default:
                    martaText.text = "<b>Marta:</b> \"" + Line("outcome_c", null,
                        "I don't feel like I'm being taken seriously right now. I'll just go home now.") + "\"\n\n" +
                        "<i>Marta goes quiet, takes her coat and leaves. She will not call back tomorrow.</i>";
                    shift.RegisterMistake("Marta felt mocked and left: nobody will correct the message in her family", 4f);
                    campaign?.SetNpcOutcome("marta", false);
                    break;
            }
            campaign?.CompleteObjective("d3_marta");

            WP4UI.Clear(leftButtons);
            AddLeftButton("BARISTA: \"Takeaway?\"  →  Take the coffee and go back to Room 504", () =>
            {
                CampaignStateManager.Instance?.GrantCafeTakeawayCup();
                gameObject.SetActive(false);
                onLeave?.Invoke();
            }, WP4UI.AccentSage);
        }

        private string Line(string type, string evidenceId, string fallback)
        {
            DialogueManager dm = DialogueManager.Instance;
            return dm != null ? dm.GetLineOrFallback("marta", type, fallback, true, evidenceId) : fallback;
        }

        // ------------------------------------------------------------------ UI

        private void Build(RectTransform root)
        {
            RectTransform window = WP4UI.MakePanel(root, "Window", CafeCream);
            WP4UI.Center(window, new Vector2(1120f, 640f));

            RectTransform header = WP4UI.MakePanel(window, "Header", CafeBrown, false);
            WP4UI.TopBand(header, 48f);
            Text h = WP4UI.MakeText(header, "<b>CAFFÈ AURORA</b>  ·  15:00  ·  coffee break", 16, WP4UI.PaperWhite, TextAnchor.MiddleLeft);
            WP4UI.Fill(h.rectTransform, 14f);

            // Left: Marta
            RectTransform left = WP4UI.MakeCard(window, WP4UI.PaperWhite, 10, 16);
            left.anchorMin = new Vector2(0f, 0f);
            left.anchorMax = new Vector2(0.5f, 1f);
            left.offsetMin = new Vector2(16f, 16f);
            left.offsetMax = new Vector2(-8f, -64f);

            RectTransform portraitRow = WP4UI.MakeEmpty(left, "PortraitRow");
            WP4UI.AddHorizontal(portraitRow.gameObject, 12);
            WP4UI.SetLayout(portraitRow.gameObject, 96f);
            RawImage portrait = new GameObject("Portrait", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            portrait.transform.SetParent(portraitRow, false);
            WP4UI.SetLayout(portrait.gameObject, 96f, 96f);
            Texture2D tex = Resources.Load<Texture2D>("Portraits/marta");
            if (tex != null) portrait.texture = tex;
            else portrait.color = new Color(0.70f, 0.62f, 0.72f, 1f);
            Text name = WP4UI.MakeText(portraitRow, "<b>Marta Bianchi</b>, 71\nRetired primary-school teacher\n<i>at the window table</i>", 15, WP4UI.InkPrimary);
            WP4UI.SetLayout(name.gameObject, 96f, 0f, 1f);

            martaText = WP4UI.MakeText(left, "", 15, WP4UI.InkPrimary);
            WP4UI.SetLayout(martaText.gameObject, 250f);

            leftButtons = WP4UI.MakeEmpty(left, "Buttons");
            VerticalLayoutGroup v = WP4UI.AddVertical(leftButtons.gameObject, 8, 0);
            v.childControlHeight = true; v.childForceExpandHeight = false;
            WP4UI.SetLayout(leftButtons.gameObject, 160f);

            // Right: Marta's phone
            RectTransform phone = WP4UI.MakePanel(window, "Phone", WP4UI.PhoneBg, false);
            phone.anchorMin = new Vector2(0.5f, 0f);
            phone.anchorMax = new Vector2(1f, 1f);
            phone.offsetMin = new Vector2(8f, 16f);
            phone.offsetMax = new Vector2(-16f, -64f);

            Text chatHeader = WP4UI.MakeText(phone, "<b>Famiglia</b>  ·  23 members", 15, WP4UI.PaperWhite, TextAnchor.MiddleLeft);
            RectTransform chr = chatHeader.rectTransform;
            chr.anchorMin = new Vector2(0f, 1f); chr.anchorMax = new Vector2(1f, 1f); chr.pivot = new Vector2(0.5f, 1f);
            chr.sizeDelta = new Vector2(-28f, 36f); chr.anchoredPosition = new Vector2(0f, -6f);

            chain = WP4UI.MakeEmpty(phone, "Chain");
            chain.anchorMin = Vector2.zero; chain.anchorMax = Vector2.one;
            chain.offsetMin = new Vector2(14f, 110f); chain.offsetMax = new Vector2(-14f, -46f);
            VerticalLayoutGroup cv = WP4UI.AddVertical(chain.gameObject, 8, 0);
            cv.childControlHeight = true; cv.childForceExpandHeight = false;

            AddChainCard("<size=11><color=#5A5A5A>» Forwarded many times</color></size>\n" +
                         "<b>SAN ROCCO CONFIRMS: the VitaPulse app finds heart disease!</b> Share with everyone you love!\n" +
                         "<size=12><i>[image: San Rocco screenshot, \"APPROVED for early disease detection\"]</i></size>\n" +
                         "<size=11><color=#5A5A5A>Marta · forwarded to Famiglia at 08:05</color></size>", false, ChatGreen);

            RectTransform noteBox = WP4UI.MakePanel(phone, "Rule11", new Color(0.98f, 0.95f, 0.80f, 1f), false);
            noteBox.anchorMin = new Vector2(0f, 0f); noteBox.anchorMax = new Vector2(1f, 0f); noteBox.pivot = new Vector2(0.5f, 0f);
            noteBox.sizeDelta = new Vector2(-28f, 92f); noteBox.anchoredPosition = new Vector2(0f, 12f);
            noteText = WP4UI.MakeText(noteBox, "", 12, WP4UI.InkPrimary, TextAnchor.MiddleLeft);
            WP4UI.Fill(noteText.rectTransform, 8f);

            AddTraceButton();
        }

        private void AddChainCard(string text, bool isSource, Color? color = null)
        {
            // Remove the trace button (always the last child) before adding the next card.
            if (chain.childCount > 0)
            {
                Transform last = chain.GetChild(chain.childCount - 1);
                if (last.GetComponent<Button>() != null) Destroy(last.gameObject);
            }
            Color bg = color ?? (isSource ? new Color(1f, 0.86f, 0.84f, 1f) : Color.white);
            RectTransform card = WP4UI.MakeCard(chain, bg, 2, 10);
            Text t = WP4UI.MakeText(card, text, 13, WP4UI.InkPrimary);
            WP4UI.SetLayout(t.gameObject, isSource ? 70f : 56f);
        }

        private void AddTraceButton()
        {
            Button b = WP4UI.MakeButton(chain, "↑  Forwarded from: tap to see who sent it", WP4UI.SocialViolet, Color.white, TraceNext, 38f, 13);
            WP4UI.SetLayout(b.gameObject, 38f);
        }

        private void AddCollectButton()
        {
            Button b = WP4UI.MakeButton(chain, "Collect evidence: the chain is traced", WP4UI.AccentSage, Color.white, CollectChain, 38f, 13);
            WP4UI.SetLayout(b.gameObject, 38f);
        }

        private void AddLeftButton(string label, Action onClick, Color color)
        {
            Color text = color == WP4UI.PaperBtn ? WP4UI.InkPrimary : Color.white;
            Button b = WP4UI.MakeButton(leftButtons, label, color, text, () => onClick(), 40f, 14);
            WP4UI.SetLayout(b.gameObject, 40f);
        }
    }
}
