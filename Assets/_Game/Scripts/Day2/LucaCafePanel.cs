using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles.Day2
{
    /// <summary>
    /// Day 2, Day 2 lunch at Caffè Aurora (Gameplay Spec, Day 2, step 7). Luca Ferri (22, built on the Alex persona:
    /// same confirmation bias, opposite belief) is scared by his VitaPulse sleep score "82, high". The player looks at
    /// his search results and marks the 2 paid ads (VitaPulse Premium Heart Check, NovaSleep SAFE20) -> "search_ads".
    /// The barista hands over a takeaway cup: one extra Caffeine Focus (CampaignStateManager, Day 2+).
    ///
    /// Styled to match the unified Wine/Gold/Parchment aesthetic with a single scrollable conversation feed
    /// (zero duplicate text boxes) and a clean non-overlapping bottom action bar.
    /// </summary>
    public class LucaCafePanel : MonoBehaviour
    {
        public const string Npc = "luca";

        public bool IsOpen => gameObject.activeSelf;
        public bool IsSolved => solved;
        public int Mistakes { get; private set; }

        private Action onSolved;
        private Action onWrongPick;
        private Action onLeave;

        private RectTransform chatContent;
        private ScrollRect chatScroll;
        private GameObject askButtonObj;
        private Text statusText;
        private RectTransform resultsList;
        private GameObject leaveButton;
        private int adsFound;
        private bool solved;
        private bool askedHint;

        private static readonly Color HeaderWine  = new Color(0.34f, 0.14f, 0.16f, 1f);
        private static readonly Color GoldAccent  = new Color(0.761f, 0.600f, 0.278f, 1f);
        private static readonly Color PaperBorder = new Color(0.68f, 0.62f, 0.52f, 1f);
        private static readonly Color CafeSurface = new Color(0.955f, 0.925f, 0.870f, 1f);
        private static readonly Color NarratorBg  = new Color(0.985f, 0.955f, 0.855f, 1f);
        private static readonly Color LucaCardBg  = new Color(0.980f, 0.960f, 0.925f, 1f);
        private static readonly Color YouBubbleBg = new Color(0.895f, 0.940f, 0.920f, 1f);
        private static readonly Color AdTint      = new Color(1.00f, 0.91f, 0.64f, 1f);

        private struct Result
        {
            public string title;
            public string url;
            public string snippet;
            public bool isAd;
            public string whyNot;
        }

        private static readonly Result[] Results =
        {
            new Result { title = "VitaPulse Premium Heart Check: know your risk today", url = "vitapulse.app/premium  ·  Sponsored",
                         snippet = "Your sleep score is a warning sign. Unlock heart risk tracking for 4.99/month.", isAd = true },
            new Result { title = "Heart failure: 10 signs you can't ignore", url = "scaryhealthfacts.net",
                         snippet = "Tired? Can't sleep? It could be your heart. Read before it's too late.", isAd = false,
                         whyNot = "Not an ad, though unreliable (fear-based, no doctor). Keep looking for paid ads." },
            new Result { title = "Worried about your privacy? Switch to NovaSleep (code SAFE20)", url = "go.clickora.net/novasleep  ·  Sponsored by Clickora Media",
                         snippet = "20% off with code SAFE20. The sleep app that respects you.", isAd = true },
            new Result { title = "Sleep apps are not diagnostic tools", url = "www.mdha.medora.gov.it  ·  Medora Digital Health Authority",
                         snippet = "A sleep score cannot tell you if you are ill. Talk to your GP if you are worried.", isAd = false,
                         whyNot = "That is the official health authority page — the result Luca should have read first." },
            new Result { title = "When to see your GP about poor sleep", url = "www.medora-general.medora-health.it",
                         snippet = "Exam stress and late nights are the most common causes of poor sleep in students.", isAd = false,
                         whyNot = "That is a hospital information page, not a paid ad." },
            new Result { title = "\"My score was 90 and I'm fine\" (forum)", url = "forum.sleeptalk.example",
                         snippet = "Don't panic, these apps flag everyone. Mine said high risk during exams.", isAd = false,
                         whyNot = "That is a forum post — an opinion, not a paid ad." }
        };

        // ------------------------------------------------------------------ build

        public static LucaCafePanel Create(Transform canvasRoot)
        {
            RectTransform dim = CaseUI.MakePanel(canvasRoot, "LucaCafePanel", new Color(0.03f, 0.02f, 0.03f, 0.45f));
            CaseUI.Fill(dim);
            LucaCafePanel panel = dim.gameObject.AddComponent<LucaCafePanel>();
            panel.Build(dim);
            dim.gameObject.SetActive(false);
            return panel;
        }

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
                "<b>CAFFÈ AURORA</b>   <size=12><color=#E6D4B8>·  reopened today  ·  lunch break</color></size>",
                16, CaseUI.PaperWhite, TextAnchor.MiddleLeft);
            CaseUI.Fill(h.rectTransform, 16f);

            // LEFT COLUMN: Luca Profile + Unified Scrollable Conversation Feed + Ask Button
            RectTransform left = CaseUI.MakePanel(window, "LeftColumn", CaseUI.PaperWhite, false);
            ApplyRounded(left.gameObject, rounded);
            AddBorder(left.gameObject, PaperBorder, 1f);
            left.anchorMin = new Vector2(0f, 0f);
            left.anchorMax = new Vector2(0.45f, 1f);
            left.offsetMin = new Vector2(16f, 16f);
            left.offsetMax = new Vector2(-8f, -62f);

            VerticalLayoutGroup leftLay = left.gameObject.AddComponent<VerticalLayoutGroup>();
            leftLay.padding = new RectOffset(16, 16, 14, 14);
            leftLay.spacing = 10;
            leftLay.childControlWidth = true; leftLay.childForceExpandWidth = true;
            leftLay.childControlHeight = true; leftLay.childForceExpandHeight = false;

            // Portrait + Bio Row (locked 92x92 square portrait — zero vertical/horizontal distortion!)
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
            Texture2D tex = Resources.Load<Texture2D>("Portraits/luca");
            if (tex != null)
            {
                portrait.texture = tex;
                AspectRatioFitter arf = portrait.gameObject.AddComponent<AspectRatioFitter>();
                arf.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                arf.aspectRatio = tex.height > 0 ? tex.width / (float)tex.height : 1f;
            }
            else portrait.color = new Color(0.55f, 0.62f, 0.70f, 1f);

            Text nameTxt = CaseUI.MakeText(portraitRow,
                "<color=#631F2C><b>Luca Ferri</b></color>, 22\n<size=13>Engineering student</size>\n<size=12><color=#5E554C><i>at the next table</i></color></size>",
                16, CaseUI.InkPrimary, TextAnchor.MiddleLeft);
            nameTxt.lineSpacing = 1.18f;
            nameTxt.rectTransform.sizeDelta = new Vector2(0f, 84f);
            LayoutElement nameLe = nameTxt.gameObject.AddComponent<LayoutElement>();
            nameLe.flexibleWidth = 1f; nameLe.minHeight = 84f; nameLe.preferredHeight = 84f;

            RectTransform leftDiv = CaseUI.MakePanel(left, "Divider", PaperBorder, false);
            CaseUI.SetLayout(leftDiv.gameObject, 1.5f);

            // Unified Scrollable Conversation Feed (replaces competing lucaText + yellow hintText!)
            RectTransform chatContainer = CaseUI.MakeEmpty(left, "ChatScrollContainer");
            LayoutElement ccLe = chatContainer.gameObject.AddComponent<LayoutElement>();
            ccLe.minHeight = 200f; ccLe.flexibleHeight = 1f;
            chatContent = CaseUI.MakeScrollArea(chatContainer, new Color(0f, 0f, 0f, 0f), 8, 2);
            chatScroll = chatContainer.GetComponentInChildren<ScrollRect>();

            // Ask Luca button (appends into the conversation feed, then hides cleanly)
            Button askBtn = CaseUI.MakeButton(left, "Ask Luca what he clicked", CaseUI.PaperBtn, CaseUI.InkPrimary, OnAskLuca, 38f);
            ApplyRounded(askBtn.gameObject, rounded);
            askBtn.GetComponentInChildren<Text>().fontStyle = FontStyle.Bold;
            askBtn.gameObject.AddComponent<UIHoverFX>().Configure(1.02f);
            LayoutElement askLe = askBtn.GetComponent<LayoutElement>() ?? askBtn.gameObject.AddComponent<LayoutElement>();
            askLe.minHeight = 38f; askLe.preferredHeight = 38f;
            askButtonObj = askBtn.gameObject;

            // RIGHT COLUMN: Luca's Phone (top) + Non-Overlapping Footer Bar (bottom)
            RectTransform right = CaseUI.MakeEmpty(window, "RightColumn");
            right.anchorMin = new Vector2(0.45f, 0f);
            right.anchorMax = new Vector2(1f, 1f);
            right.offsetMin = new Vector2(8f, 76f);
            right.offsetMax = new Vector2(-16f, -62f);

            // Sleek smartphone proportions (320x490 — phone, not tablet!)
            RectTransform phoneScreen = CaseUI.MakePhone(right, new Vector2(320f, 490f), "12:04");
            resultsList = CaseUI.MakeScrollArea(phoneScreen, new Color(0.96f, 0.96f, 0.97f, 1f), 6, 8);

            // Non-overlapping Bottom Footer Bar (Status Banner on left + Take Coffee CTA on right)
            RectTransform footer = CaseUI.MakePanel(window, "FooterBar", CaseUI.PaperWhite, false);
            ApplyRounded(footer.gameObject, rounded);
            AddBorder(footer.gameObject, PaperBorder, 1f);
            footer.anchorMin = new Vector2(0.45f, 0f);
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

            statusText = CaseUI.MakeText(footer, "", 13, CaseUI.InkPrimary, TextAnchor.MiddleLeft);
            statusText.lineSpacing = 1.15f;
            statusText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            Button leave = CaseUI.MakeButton(footer, "Done  ✓", CaseUI.AccentSage, Color.white, Leave, 38f);
            ApplyRounded(leave.gameObject, rounded);
            leave.GetComponentInChildren<Text>().fontStyle = FontStyle.Bold;
            leave.gameObject.AddComponent<UIHoverFX>().Configure(1.02f);
            LayoutElement lLe = leave.GetComponent<LayoutElement>() ?? leave.gameObject.AddComponent<LayoutElement>();
            lLe.minWidth = 210f; lLe.preferredWidth = 224f; lLe.flexibleWidth = 0f;
            leaveButton = leave.gameObject;
        }

        // ------------------------------------------------------------------ open

        public void Open(Action solvedCallback, Action wrongPick, Action leaveCallback)
        {
            onSolved = solvedCallback;
            onWrongPick = wrongPick;
            onLeave = leaveCallback;
            adsFound = 0;
            Mistakes = 0;
            solved = false;
            askedHint = false;
            leaveButton.SetActive(false);
            askButtonObj.SetActive(true);

            CaseUI.Clear(chatContent);
            AddSpeakerBubble("Luca", Line("intro", null,
                "My VitaPulse app said my sleep risk is 82, high. I looked it up and now I'm really scared."), false);

            BuildResults();
            statusText.text = "<b>Paid ads found: 0/2</b>  ·  Tap the 2 paid ads on Luca's phone.";
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            ScrollChatToBottom();
            CaseAudio.Play("ui_click", 0.6f);
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        private void OnAskLuca()
        {
            if (askedHint || solved) return;
            askedHint = true;
            askButtonObj.SetActive(false);
            CaseAudio.Play("ui_click", 0.5f);
            AddSpeakerBubble("You", "Which results did you tap first?", true);
            AddSpeakerBubble("Luca", Line("hint", "search_ads",
                "Sorry, I just clicked the first results I found without checking who paid for them."), false);
            ScrollChatToBottom();
        }

        private void AddNarratorLine(string text)
        {
            RectTransform card = CaseUI.MakeCard(chatContent, NarratorBg, 2, 10);
            ApplyRounded(card.gameObject, Case01IconLibrary.CrispCardSprite);
            AddBorder(card.gameObject, GoldAccent, 1f);
            Text t = CaseUI.MakeText(card, $"<i>{text}</i>", 13, new Color(0.32f, 0.24f, 0.10f, 1f));
            t.lineSpacing = 1.22f;
        }

        private void AddSpeakerBubble(string speaker, string message, bool isPlayer)
        {
            RectTransform row = CaseUI.MakeEmpty(chatContent, isPlayer ? "YouBubbleRow" : "LucaBubbleRow");
            VerticalLayoutGroup rowLay = row.gameObject.AddComponent<VerticalLayoutGroup>();
            rowLay.padding = isPlayer ? new RectOffset(28, 2, 0, 0) : new RectOffset(2, 18, 0, 0);
            rowLay.childControlWidth = true; rowLay.childForceExpandWidth = true;
            rowLay.childControlHeight = true; rowLay.childForceExpandHeight = false;

            RectTransform card = CaseUI.MakeCard(row, isPlayer ? YouBubbleBg : LucaCardBg, 2, 11);
            ApplyRounded(card.gameObject, Case01IconLibrary.CrispCardSprite);
            Color accent = isPlayer ? CaseUI.AccentSage : HeaderWine;
            RectTransform bar = CaseUI.MakePanel(card, "AccentBar", accent, false);
            bar.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            bar.anchorMin = isPlayer ? new Vector2(1f, 0f) : new Vector2(0f, 0f);
            bar.anchorMax = isPlayer ? new Vector2(1f, 1f) : new Vector2(0f, 1f);
            bar.pivot = new Vector2(isPlayer ? 1f : 0f, 0.5f);
            bar.sizeDelta = new Vector2(3.5f, 0f);
            bar.anchoredPosition = Vector2.zero;

            string tagColor = isPlayer ? "#1C5E4A" : "#631F2C";
            Text t = CaseUI.MakeText(card, $"<color={tagColor}><b>{speaker}</b></color>\n{message}", 14, CaseUI.InkPrimary);
            t.lineSpacing = 1.22f;
        }

        private void ScrollChatToBottom()
        {
            if (gameObject.activeInHierarchy) StartCoroutine(ScrollBottomNextFrame());
        }

        private IEnumerator ScrollBottomNextFrame()
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            if (chatContent != null) LayoutRebuilder.ForceRebuildLayoutImmediate(chatContent);
            if (chatScroll != null) chatScroll.verticalNormalizedPosition = 0f;
        }

        private void BuildResults()
        {
            CaseUI.Clear(resultsList);
            Sprite rounded = Case01IconLibrary.CrispCardSprite;

            RectTransform searchBar = CaseUI.MakePanel(resultsList, "SearchBar", Color.white, false);
            ApplyRounded(searchBar.gameObject, rounded);
            AddBorder(searchBar.gameObject, new Color(0.82f, 0.84f, 0.88f, 1f), 1f);
            CaseUI.SetLayout(searchBar.gameObject, 34f);
            Text q = CaseUI.MakeText(searchBar, "<b>HealthFind</b>   <color=#55606A>sleep risk 82 high meaning</color>", 13, CaseUI.SocialInk, TextAnchor.MiddleLeft);
            CaseUI.Fill(q.rectTransform, 10f);

            foreach (Result r in Results)
            {
                Result result = r;
                Button b = CaseUI.MakeButton(resultsList, "", Color.white, CaseUI.SocialInk, null, 98f, 12);
                ApplyRounded(b.gameObject, rounded);
                AddBorder(b.gameObject, new Color(0.86f, 0.87f, 0.90f, 1f), 1f);
                Text label = b.GetComponentInChildren<Text>();
                label.text = $"<b><color=#1A4F9C>{result.title}</color></b>\n<size=11><color=#1E7A4C>{result.url}</color></size>\n<size=12>{result.snippet}</size>";
                label.alignment = TextAnchor.MiddleLeft;
                label.lineSpacing = 1.15f;
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                label.verticalOverflow = VerticalWrapMode.Overflow;
                RectTransform lRt = label.rectTransform;
                lRt.offsetMin = new Vector2(10f, 6f);
                lRt.offsetMax = new Vector2(-10f, -6f);

                Image img = b.GetComponent<Image>();
                bool marked = false;
                b.onClick.AddListener(() =>
                {
                    if (solved || marked) return;
                    if (result.isAd)
                    {
                        marked = true;
                        img.color = AdTint;
                        label.text = "<color=#631F2C><b>[PAID AD]</b></color>  " + label.text;
                        adsFound++;
                        CaseAudio.Play("evidence_unlock", 0.5f);
                        if (adsFound >= 2) Solve();
                        else statusText.text = "<b>Paid ads found: 1/2</b>  ·  One more — check the small label under each title.";
                    }
                    else
                    {
                        Mistakes++;
                        CaseAudio.Play("wrong_buzz", 0.6f);
                        statusText.text = $"<b>Paid ads found: {adsFound}/2</b>  ·  {result.whyNot}";
                        AddSpeakerBubble("Luca", Line("wrong_answer", null, "Wait, is that really an ad? I'm still worried about my score."), false);
                        ScrollChatToBottom();
                        onWrongPick?.Invoke();
                    }
                });
            }
        }

        private void Solve()
        {
            solved = true;
            askButtonObj.SetActive(false);
            statusText.text = "<b>Paid ads found: 2/2</b>  ·  <color=#1E7A4C>Both paid ads marked (code SAFE20).</color>";
            AddSpeakerBubble("Luca", Line("correct_answer", "search_ads",
                "I'm relieved. I never checked who paid for those results."), false);
            AddSpeakerBubble("Luca", Line("clue", null,
                "Wait, is VitaPulse even approved to detect disease? Nobody ever told me that."), false);
            AddNarratorLine("SAFE20... the same code as the banner on Alex's blog. The barista hands you a coffee to go.");
            ScrollChatToBottom();
            leaveButton.SetActive(true);
            onSolved?.Invoke();
        }

        private void Leave()
        {
            Close();
            onLeave?.Invoke();
        }

        private static string Line(string lineType, string evidenceId, string fallback)
        {
            DialogueManager dm = DialogueManager.Instance;
            return dm != null ? dm.GetLineOrFallback(Npc, lineType, fallback, true, evidenceId) : fallback;
        }

        private static void ApplyRounded(GameObject go, Sprite rounded)
        {
            if (go == null || rounded == null) return;
            Image img = go.GetComponent<Image>();
            if (img != null) { img.sprite = rounded; img.type = Image.Type.Sliced; }
        }

        private static void AddBorder(GameObject go, Color color, float dist)
        {
            if (go == null) return;
            Outline o = go.AddComponent<Outline>();
            o.effectColor = color;
            o.effectDistance = new Vector2(dist, -dist);
        }
    }
}
