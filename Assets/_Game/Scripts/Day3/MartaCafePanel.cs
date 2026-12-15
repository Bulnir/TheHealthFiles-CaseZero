using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using HealthFiles.Day2;

namespace HealthFiles.Day3
{
    /// <summary>
    /// Day 3, Day 3 (Screenplay 3.10): Marta Bianchi (71) at Caffè Aurora, 15:00. Opens on top of the 3D café.
    ///
    /// Unified with LucaCafePanel's Wine/Gold/Parchment aesthetic:
    /// - Locked 90x90 square framed portrait (zero aspect distortion)
    /// - Scrollable conversation bubbles (zero narrator stage directions)
    /// - Sleek smartphone frame (330x480) on the right with "Famiglia · 23 members" forward-chain trace
    /// - Non-overlapping bottom Rule #11 + "Take coffee & return →" footer bar
    /// </summary>
    public class MartaCafePanel : MonoBehaviour
    {
        public bool IsOpen => gameObject.activeSelf;

        /// <summary>'A', 'B' or 'C' once Marta has answered her family, '-' before.</summary>
        public char Outcome { get; private set; } = '-';

        private static readonly Color HeaderWine  = new Color(0.34f, 0.14f, 0.16f, 1f);
        private static readonly Color GoldAccent  = new Color(0.761f, 0.600f, 0.278f, 1f);
        private static readonly Color PaperBorder = new Color(0.68f, 0.62f, 0.52f, 1f);
        private static readonly Color CafeSurface = new Color(0.955f, 0.925f, 0.870f, 1f);
        private static readonly Color MartaCardBg = new Color(0.980f, 0.960f, 0.925f, 1f);
        private static readonly Color YouBubbleBg = new Color(0.895f, 0.940f, 0.920f, 1f);
        private static readonly Color ChatGreen   = new Color(0.855f, 0.961f, 0.839f, 1f);
        private static readonly Color WaHeader    = new Color(0.067f, 0.369f, 0.329f, 1f);
        private static readonly Color WaBg        = new Color(0.925f, 0.898f, 0.855f, 1f);

        private SofiaShift shift;
        private Action<string> toast;
        private Action onLeave;

        private RectTransform chatContent;
        private ScrollRect chatScroll;
        private RectTransform leftButtons;
        private RectTransform chain;
        private ScrollRect chainScroll;
        private Text statusText;
        private GameObject leaveButton;
        private int traceStep;
        private bool traced;

        private static readonly string[] ChainSteps =
        {
            "<b>Cousin Rita</b>  ·  forwarded to Famiglia at 07:12\n<size=11><i>\"From the mums' group! Share it!\"</i></size>",
            "<b>Group \"Medora Mums\"</b>  ·  1,204 members\n<size=11><i>Forwarded many times · first posted at 06:40</i></size>",
            "<b>VP Ambassador #114</b>  ·  account created 9 days ago\n<size=11><i>\"Join the VitaPulse Ambassador programme by <b>Clickora Media</b>. Earn rewards for every share!\"</i></size>"
        };

        public static MartaCafePanel Create(Transform canvasRoot, SofiaShift shift, Action<string> toast, Action onLeave)
        {
            RectTransform dim = CaseUI.MakePanel(canvasRoot, "MartaCafePanel", new Color(0.03f, 0.02f, 0.03f, 0.45f));
            CaseUI.Fill(dim);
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
            ScrollChatToBottom();
            CaseAudio.Play("ui_click", 0.6f);
        }

        // ------------------------------------------------------------------ flow

        private void ShowIntro()
        {
            CaseUI.Clear(chatContent);
            AddSpeakerBubble("Marta",
                "You're from the health office, aren't you? Then you'll be pleased. Look what my cousin sent! " +
                "San Rocco confirms it: the app finds heart disease! " +
                Line("intro", null, "I've already sent it to all twenty-three of us."), false);

            statusText.text = "<b>Rule 11 · Check before you forward:</b> Tap <b>Forwarded from</b> on Marta's phone to trace the source.";
            leaveButton.SetActive(false);

            CaseUI.Clear(leftButtons);
            AddLeftButton("Ask why she forwarded it", () =>
            {
                AddSpeakerBubble("You", "Why did you forward it to the whole family?", true);
                AddSpeakerBubble("Marta", Line("hint", "forward_chain",
                    "I forwarded it because if it helps one person, it's worth it."), false);
            }, CaseUI.PaperBtn);

            AddLeftButton("\"It's from your cousin, so it's fine\"", () =>
            {
                shift.RegisterMistake("a cousin is not a source: the message was never traced", 3f);
                PersonalizationManager.Instance?.RecordMistake(DhliDomain.Reliability, 4);
                AddSpeakerBubble("You", "It's from your cousin, so it's fine.", true);
                AddSpeakerBubble("Marta", Line("wrong_answer", null, "Cousin sent it. It's fine."), false);
                statusText.text = "<color=#7A2E2E><b>Rule 11:</b> A cousin is not a source. Tap <b>Forwarded from</b> on Marta's phone.</color>";
            }, CaseUI.PaperBtn);
        }

        private void TraceNext()
        {
            if (traced) return;
            CaseAudio.Play("ui_click", 0.6f);
            if (traceStep < ChainSteps.Length)
            {
                AddChainCard(ChainSteps[traceStep], traceStep == ChainSteps.Length - 1);
                traceStep++;
                if (traceStep < ChainSteps.Length) AddTraceButton();
                else AddCollectButton();
                ScrollChainToBottom();
            }
        }

        private void CollectChain()
        {
            if (traced) return;
            traced = true;
            EvidenceManager.Instance?.AddEvidence("forward_chain");
            PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Reliability, 8);
            shift.AddRumor(-6f);
            CaseAudio.Play("objection_sting", 0.6f);
            toast("Evidence: Marta's Forwarded Message - Chain Traced. It began with a Clickora ambassador, not a hospital.");

            // Remove the collect button inside the phone cleanly
            if (chain.childCount > 0)
            {
                Transform last = chain.GetChild(chain.childCount - 1);
                if (last.GetComponent<Button>() != null) Destroy(last.gameObject);
            }

            AddSpeakerBubble("Marta",
                Line("correct_answer", "forward_chain", "The message came from VP Ambassador #114, not the hospital.") +
                " I never looked at who sent it first.", false);

            statusText.text = "<b>Chain traced!</b> Advise Marta on how to reply to her family group.";

            // Uniform non-spoiler styling on all 3 choices (A, B, C)
            CaseUI.Clear(leftButtons);
            AddLeftButton("Delete it quietly", () => Answer('A'), CaseUI.PaperBtn);
            AddLeftButton("Reply kindly with the hospital's guidance link", () => Answer('B'), CaseUI.PaperBtn);
            AddLeftButton("Tell her she should have known better", () => Answer('C'), CaseUI.PaperBtn);
        }

        private void Answer(char choice)
        {
            if (Outcome != '-') return;
            Outcome = choice;
            CampaignStateManager campaign = CampaignStateManager.Instance;
            switch (choice)
            {
                case 'A':
                    AddSpeakerBubble("You", "Just delete it quietly so nobody makes a fuss.", true);
                    AddSpeakerBubble("Marta", Line("outcome_a", null,
                        "I'll delete it, but my family will still think it's true."), false);
                    statusText.text = "The family still believes the message. Rumor Meter unchanged.";
                    campaign?.SetNpcOutcome("marta", false);
                    break;
                case 'B':
                    AddSpeakerBubble("You", "Reply kindly in the group and share San Rocco's official guidance link.", true);
                    AddSpeakerBubble("Marta",
                        "\"I checked, it's not true, here's the hospital's page.\" " +
                        Line("outcome_b", null, "Two of my relatives really appreciated it.") +
                        " I taught children to check their answers for thirty years — thank you, dear.", false);
                    shift.AddRumor(-10f);
                    PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Reliability, 5);
                    campaign?.SetNpcOutcome("marta", true);
                    statusText.text = "<color=#1F5A45><b>Well handled!</b></color> Marta corrected the family group kindly (Rumor −10%).";
                    CaseAudio.Play("evidence_unlock", 0.6f);
                    break;
                default:
                    AddSpeakerBubble("You", "You really should have known better before sharing that.", true);
                    AddSpeakerBubble("Marta", Line("outcome_c", null,
                        "I don't feel like I'm being taken seriously right now. I'll just go home now."), false);
                    shift.RegisterMistake("Marta felt mocked and left: nobody will correct the message in her family", 4f);
                    campaign?.SetNpcOutcome("marta", false);
                    statusText.text = "<color=#7A2E2E><b>Marta left upset.</b></color> Nobody will correct the rumor in her family group.";
                    break;
            }
            campaign?.CompleteObjective("d3_marta");

            CaseUI.Clear(leftButtons);
            leaveButton.SetActive(true);
        }

        public bool IsFinished => leaveButton != null && leaveButton.activeSelf;

        private void Leave()
        {
            // the takeaway cup comes from the barista now (order it at the counter).
            gameObject.SetActive(false);
            onLeave?.Invoke();
        }

        private string Line(string type, string evidenceId, string fallback)
        {
            DialogueManager dm = DialogueManager.Instance;
            return dm != null ? dm.GetLineOrFallback("marta", type, fallback, true, evidenceId) : fallback;
        }

        // ------------------------------------------------------------------ UI (matches LucaCafePanel)

        private void Build(RectTransform root)
        {
            Sprite rounded = Case01IconLibrary.CrispCardSprite;

            RectTransform window = CaseUI.MakePanel(root, "Window", CafeSurface);
            CaseUI.Center(window, new Vector2(1080f, 628f));
            ApplyRounded(window.gameObject, rounded);
            AddBorder(window.gameObject, PaperBorder, 1.5f);
            Shadow sh = window.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.45f);
            sh.effectDistance = new Vector2(0f, -10f);

            // Top Wine/Espresso Header + Gold Hairline
            RectTransform header = CaseUI.MakePanel(window, "Header", HeaderWine, false);
            CaseUI.TopBand(header, 48f);
            RectTransform goldLine = CaseUI.MakePanel(header, "GoldLine", GoldAccent, false);
            goldLine.anchorMin = new Vector2(0f, 0f); goldLine.anchorMax = new Vector2(1f, 0f); goldLine.pivot = new Vector2(0.5f, 0f);
            goldLine.sizeDelta = new Vector2(0f, 2f); goldLine.anchoredPosition = Vector2.zero;

            Text h = CaseUI.MakeText(header,
                "<b>CAFFÈ AURORA</b>   <size=12><color=#E6D4B8>·  15:00  ·  coffee break</color></size>",
                16, CaseUI.PaperWhite, TextAnchor.MiddleLeft);
            CaseUI.Fill(h.rectTransform, 16f);

            // LEFT COLUMN: Marta Profile + Unified Scrollable Conversation Feed + Choices
            RectTransform left = CaseUI.MakePanel(window, "LeftColumn", CaseUI.PaperWhite, false);
            ApplyRounded(left.gameObject, rounded);
            AddBorder(left.gameObject, PaperBorder, 1f);
            left.anchorMin = new Vector2(0f, 0f);
            left.anchorMax = new Vector2(0.47f, 1f);
            left.offsetMin = new Vector2(16f, 16f);
            left.offsetMax = new Vector2(-8f, -62f);

            VerticalLayoutGroup leftLay = left.gameObject.AddComponent<VerticalLayoutGroup>();
            leftLay.padding = new RectOffset(16, 16, 14, 14);
            leftLay.spacing = 10;
            leftLay.childControlWidth = true; leftLay.childForceExpandWidth = true;
            leftLay.childControlHeight = true; leftLay.childForceExpandHeight = false;

            // Portrait + Bio Row (locked 90x90 square portrait — zero stretching!)
            RectTransform portraitRow = CaseUI.MakeEmpty(left, "PortraitRow");
            HorizontalLayoutGroup prLay = portraitRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            prLay.spacing = 14;
            prLay.childAlignment = TextAnchor.MiddleLeft;
            prLay.childControlWidth = true; prLay.childForceExpandWidth = false;
            prLay.childControlHeight = false; prLay.childForceExpandHeight = false;
            LayoutElement prLe = portraitRow.gameObject.AddComponent<LayoutElement>();
            prLe.minHeight = 94f; prLe.preferredHeight = 94f; prLe.flexibleHeight = 0f;

            // same themed portrait frame as the dialogue box (burgundy mat, gold hairline)
            RectTransform pFrame = CaseUI.MakePanel(portraitRow, "PortraitFrame", CaseUI.PaperCard, false);
            AddBorder(pFrame.gameObject, PaperBorder, 1.5f);
            pFrame.sizeDelta = new Vector2(90f, 90f);
            LayoutElement pfLe = pFrame.gameObject.AddComponent<LayoutElement>();
            pfLe.minWidth = 90f; pfLe.preferredWidth = 90f; pfLe.minHeight = 90f; pfLe.preferredHeight = 90f;
            pfLe.flexibleWidth = 0f; pfLe.flexibleHeight = 0f;

            RawImage portrait = new GameObject("Portrait", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            portrait.transform.SetParent(pFrame, false);
            portrait.raycastTarget = false;
            CaseUI.Fill(portrait.rectTransform, 4f);
            Texture2D tex = Resources.Load<Texture2D>("Portraits/marta");
            if (tex != null)
            {
                portrait.texture = tex;
                AspectRatioFitter arf = portrait.gameObject.AddComponent<AspectRatioFitter>();
                arf.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                arf.aspectRatio = tex.height > 0 ? tex.width / (float)tex.height : 1f;
            }
            else portrait.color = new Color(0.70f, 0.62f, 0.72f, 1f);

            Text nameTxt = CaseUI.MakeText(portraitRow,
                "<color=#631F2C><b>Marta Bianchi</b></color>, 71\n<size=13>Retired primary-school teacher</size>\n<size=12><color=#5E554C><i>at the window table</i></color></size>",
                16, CaseUI.InkPrimary, TextAnchor.MiddleLeft);
            nameTxt.lineSpacing = 1.18f;
            nameTxt.rectTransform.sizeDelta = new Vector2(0f, 84f);
            LayoutElement nameLe = nameTxt.gameObject.AddComponent<LayoutElement>();
            nameLe.flexibleWidth = 1f; nameLe.minHeight = 84f; nameLe.preferredHeight = 84f;

            RectTransform leftDiv = CaseUI.MakePanel(left, "Divider", PaperBorder, false);
            CaseUI.SetLayout(leftDiv.gameObject, 1.5f);

            // Unified Scrollable Conversation Feed
            RectTransform chatContainer = CaseUI.MakeEmpty(left, "ChatScrollContainer");
            LayoutElement ccLe = chatContainer.gameObject.AddComponent<LayoutElement>();
            ccLe.minHeight = 170f; ccLe.flexibleHeight = 1f;
            chatContent = CaseUI.MakeScrollArea(chatContainer, new Color(0f, 0f, 0f, 0f), 8, 2);
            chatScroll = chatContainer.GetComponentInChildren<ScrollRect>();

            // Choices container (grows cleanly to fit 2 or 3 buttons)
            leftButtons = CaseUI.MakeEmpty(left, "Buttons");
            VerticalLayoutGroup v = CaseUI.AddVertical(leftButtons.gameObject, 6, 0);
            v.childControlWidth = true; v.childForceExpandWidth = true;
            v.childControlHeight = true; v.childForceExpandHeight = false;
            ContentSizeFitter lbFit = leftButtons.gameObject.AddComponent<ContentSizeFitter>();
            lbFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // RIGHT COLUMN: Sleek Smartphone Frame (330x480 — phone, NOT tablet!) + Footer Bar
            RectTransform right = CaseUI.MakeEmpty(window, "RightColumn");
            right.anchorMin = new Vector2(0.47f, 0f);
            right.anchorMax = new Vector2(1f, 1f);
            right.offsetMin = new Vector2(8f, 76f);
            right.offsetMax = new Vector2(-16f, -62f);

            RectTransform phoneScreen = CaseUI.MakePhone(right, new Vector2(336f, 476f), "15:04");

            // WhatsApp-style group chat top bar inside the smartphone
            RectTransform waBar = CaseUI.MakePanel(phoneScreen, "ChatHeader", WaHeader, false);
            CaseUI.TopBand(waBar, 40f);
            Text chatHeader = CaseUI.MakeText(waBar, "<b>Famiglia</b>  <size=11><color=#CFECE6>·  23 members</color></size>",
                                             14, Color.white, TextAnchor.MiddleLeft);
            CaseUI.Fill(chatHeader.rectTransform, 12f);

            // Scrollable Chat Chain inside the smartphone
            RectTransform chainHost = CaseUI.MakeEmpty(phoneScreen, "ChainHost");
            chainHost.anchorMin = Vector2.zero; chainHost.anchorMax = Vector2.one;
            chainHost.offsetMin = Vector2.zero; chainHost.offsetMax = new Vector2(0f, -40f);
            chain = CaseUI.MakeScrollArea(chainHost, WaBg, 8, 10);
            chainScroll = chainHost.GetComponentInChildren<ScrollRect>();

            AddChainCard("<size=10><color=#4B6358>» Forwarded many times</color></size>\n" +
                         "<b>SAN ROCCO CONFIRMS: the VitaPulse app finds heart disease!</b> Share with everyone you love!\n" +
                         "<size=11><i>[Image: San Rocco screenshot, \"APPROVED for early disease detection\"]</i></size>\n" +
                         "<size=10><color=#5A6962>Marta · forwarded to Famiglia at 08:05</color></size>", false, ChatGreen);
            AddTraceButton();

            // Non-overlapping Bottom Footer Bar (Rule #11 / Status on left + Take Coffee CTA on right)
            RectTransform footer = CaseUI.MakePanel(window, "FooterBar", CaseUI.PaperWhite, false);
            ApplyRounded(footer.gameObject, rounded);
            AddBorder(footer.gameObject, PaperBorder, 1f);
            footer.anchorMin = new Vector2(0.47f, 0f);
            footer.anchorMax = new Vector2(1f, 0f);
            footer.pivot = new Vector2(0.5f, 0f);
            footer.offsetMin = new Vector2(8f, 16f);
            footer.offsetMax = new Vector2(-16f, 68f);

            HorizontalLayoutGroup footLay = footer.gameObject.AddComponent<HorizontalLayoutGroup>();
            footLay.padding = new RectOffset(14, 10, 6, 6);
            footLay.spacing = 12;
            footLay.childAlignment = TextAnchor.MiddleLeft;
            footLay.childControlWidth = true; footLay.childForceExpandWidth = false;
            footLay.childControlHeight = true; footLay.childForceExpandHeight = true;

            statusText = CaseUI.MakeText(footer, "", 12, CaseUI.InkPrimary, TextAnchor.MiddleLeft);
            statusText.lineSpacing = 1.15f;
            statusText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            Button leave = CaseUI.MakeButton(footer, "Done  ✓", CaseUI.AccentSage, Color.white, Leave, 38f, 13);
            ApplyRounded(leave.gameObject, rounded);
            leave.GetComponentInChildren<Text>().fontStyle = FontStyle.Bold;
            leave.gameObject.AddComponent<UIHoverFX>().Configure(1.02f);
            LayoutElement lLe = leave.GetComponent<LayoutElement>() ?? leave.gameObject.AddComponent<LayoutElement>();
            lLe.minWidth = 205f; lLe.preferredWidth = 216f; lLe.flexibleWidth = 0f;
            leaveButton = leave.gameObject;
            leaveButton.SetActive(false);
        }

        private void AddSpeakerBubble(string speaker, string body, bool isPlayer)
        {
            Sprite rounded = Case01IconLibrary.CrispCardSprite;

            RectTransform row = CaseUI.MakeEmpty(chatContent, "BubbleRow_" + speaker);
            HorizontalLayoutGroup hl = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.padding = isPlayer ? new RectOffset(36, 0, 0, 0) : new RectOffset(0, 20, 0, 0);
            hl.childControlWidth = true; hl.childForceExpandWidth = true;
            hl.childControlHeight = true; hl.childForceExpandHeight = false;

            Color bg = isPlayer ? YouBubbleBg : MartaCardBg;
            RectTransform bubble = CaseUI.MakeCard(row, bg, 4, 10);
            ApplyRounded(bubble.gameObject, rounded);
            AddBorder(bubble.gameObject, isPlayer ? new Color(0.60f, 0.72f, 0.66f, 1f) : PaperBorder, 1f);

            string tag = isPlayer
                ? "<size=11><color=#1F5A45><b>YOU</b></color></size>"
                : $"<size=11><color=#631F2C><b>{speaker.ToUpperInvariant()}</b></color></size>";
            Text t = CaseUI.MakeText(bubble, $"{tag}\n\"{body}\"", 13, CaseUI.InkPrimary, TextAnchor.UpperLeft);
            t.lineSpacing = 1.22f;
            ScrollChatToBottom();
        }

        private void AddChainCard(string text, bool isSource, Color? color = null)
        {
            if (chain.childCount > 0)
            {
                Transform last = chain.GetChild(chain.childCount - 1);
                if (last.GetComponent<Button>() != null) Destroy(last.gameObject);
            }
            Color bg = color ?? (isSource ? new Color(1f, 0.89f, 0.88f, 1f) : Color.white);
            RectTransform card = CaseUI.MakeCard(chain, bg, 2, 10);
            ApplyRounded(card.gameObject, Case01IconLibrary.CrispCardSprite);
            AddBorder(card.gameObject, isSource ? new Color(0.75f, 0.30f, 0.30f, 1f) : new Color(0.78f, 0.76f, 0.72f, 1f), 1f);
            Text t = CaseUI.MakeText(card, text, 12, CaseUI.InkPrimary, TextAnchor.UpperLeft);
            t.lineSpacing = 1.2f;
        }

        private void AddTraceButton()
        {
            Button b = CaseUI.MakeButton(chain, "↑  Forwarded from: tap to trace", CaseUI.SocialViolet, Color.white, TraceNext, 36f, 12);
            ApplyRounded(b.gameObject, Case01IconLibrary.CrispCardSprite);
            b.GetComponentInChildren<Text>().fontStyle = FontStyle.Bold;
            CaseUI.SetLayout(b.gameObject, 36f);
        }

        private void AddCollectButton()
        {
            Button b = CaseUI.MakeButton(chain, "✓  Collect Evidence: Chain Traced", CaseUI.AccentSage, Color.white, CollectChain, 38f, 12);
            ApplyRounded(b.gameObject, Case01IconLibrary.CrispCardSprite);
            b.GetComponentInChildren<Text>().fontStyle = FontStyle.Bold;
            CaseUI.SetLayout(b.gameObject, 38f);
        }

        private void AddLeftButton(string label, Action onClick, Color color)
        {
            Color text = color == CaseUI.PaperBtn ? CaseUI.InkPrimary : Color.white;
            Button b = CaseUI.MakeButton(leftButtons, label, color, text, () => onClick(), 38f, 13);
            ApplyRounded(b.gameObject, Case01IconLibrary.CrispCardSprite);
            b.GetComponentInChildren<Text>().fontStyle = FontStyle.Bold;
            b.gameObject.AddComponent<UIHoverFX>().Configure(1.02f);
            CaseUI.SetLayout(b.gameObject, 38f);
        }

        private void ScrollChatToBottom()
        {
            if (isActiveAndEnabled && chatScroll != null) StartCoroutine(ScrollSoon(chatScroll));
        }

        private void ScrollChainToBottom()
        {
            if (isActiveAndEnabled && chainScroll != null) StartCoroutine(ScrollSoon(chainScroll));
        }

        private static IEnumerator ScrollSoon(ScrollRect sr)
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            if (sr != null) sr.verticalNormalizedPosition = 0f;
        }

        private static void ApplyRounded(GameObject go, Sprite rounded)
        {
            if (go == null || rounded == null) return;
            Image img = go.GetComponent<Image>();
            if (img != null) { img.sprite = rounded; img.type = Image.Type.Sliced; }
        }

        private static void AddBorder(GameObject go, Color color, float px)
        {
            if (go == null) return;
            Outline o = go.GetComponent<Outline>() ?? go.AddComponent<Outline>();
            o.effectColor = color;
            o.effectDistance = new Vector2(px, -px);
        }
    }
}
