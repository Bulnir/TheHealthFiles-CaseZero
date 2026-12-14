using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles.WP4
{
    /// <summary>
    /// WP4, Day 2 lunch at Caffè Aurora (Gameplay Spec, Day 2, step 7). Luca Ferri (22, built on the Alex persona:
    /// same confirmation bias, opposite belief) is scared by his VitaPulse sleep score "82, high". The player looks at
    /// his search results and marks the 2 paid ads (VitaPulse Premium Heart Check, NovaSleep SAFE20) -> "search_ads".
    /// The barista hands over a takeaway cup: one extra Caffeine Focus (CampaignStateManager, Day 2+).
    ///
    /// Luca's lines come from WP1 (Resources/Data/luca_lines.json) through DialogueManager (mode + evidence_id).
    /// The controller decides what a mistake costs; nothing here fails the case.
    /// </summary>
    public class LucaCafePanel : MonoBehaviour
    {
        public const string Npc = "luca";

        public bool IsOpen => gameObject.activeSelf;
        public int Mistakes { get; private set; }

        private Action onSolved;
        private Action onWrongPick;
        private Action onLeave;

        private Text lucaText;
        private Text statusText;
        private Text hintText;
        private RectTransform resultsList;
        private GameObject leaveButton;
        private int adsFound;
        private bool solved;

        private static readonly Color CafeBrown = new Color(0.36f, 0.23f, 0.16f, 1f);
        private static readonly Color CafeCream = new Color(0.97f, 0.93f, 0.86f, 1f);
        private static readonly Color AdTint = new Color(1f, 0.90f, 0.62f, 1f);

        private struct Result
        {
            public string title;
            public string url;
            public string snippet;
            public bool isAd;
            public string whyNot; // feedback when a non-ad is marked
        }

        private static readonly Result[] Results =
        {
            new Result { title = "VitaPulse Premium Heart Check: know your risk today", url = "vitapulse.app/premium  ·  Sponsored",
                         snippet = "Your sleep score is a warning sign. Unlock heart risk tracking for 4.99/month.", isAd = true },
            new Result { title = "Heart failure: 10 signs you can't ignore", url = "scaryhealthfacts.net",
                         snippet = "Tired? Can't sleep? It could be your heart. Read before it's too late.", isAd = false,
                         whyNot = "Not an ad, but not a reliable source either: no author, no doctor, just fear. Look for the paid results." },
            new Result { title = "Worried about your privacy? Switch to NovaSleep (code SAFE20)", url = "go.clickora.net/novasleep  ·  Sponsored by Clickora Media",
                         snippet = "20% off with code SAFE20. The sleep app that respects you.", isAd = true },
            new Result { title = "Sleep apps are not diagnostic tools", url = "www.mdha.medora.gov.it  ·  Medora Digital Health Authority",
                         snippet = "A sleep score cannot tell you if you are ill. Talk to your GP if you are worried.", isAd = false,
                         whyNot = "That one is the health authority itself, and it's the result Luca should have read first." },
            new Result { title = "When to see your GP about poor sleep", url = "www.medora-general.medora-health.it",
                         snippet = "Exam stress and late nights are the most common causes of poor sleep in students.", isAd = false,
                         whyNot = "That's a hospital information page, not an ad." },
            new Result { title = "\"My score was 90 and I'm fine\" (forum)", url = "forum.sleeptalk.example",
                         snippet = "Don't panic, these apps flag everyone. Mine said high risk during exams.", isAd = false,
                         whyNot = "That's a forum post: an opinion, not an ad." }
        };

        // ------------------------------------------------------------------ build

        public static LucaCafePanel Create(Transform canvasRoot)
        {
            RectTransform dim = WP4UI.MakePanel(canvasRoot, "LucaCafePanel", new Color(0f, 0f, 0f, 0.2f));
            WP4UI.Fill(dim);
            LucaCafePanel panel = dim.gameObject.AddComponent<LucaCafePanel>();
            panel.Build(dim);
            dim.gameObject.SetActive(false);
            return panel;
        }

        private void Build(RectTransform root)
        {
            RectTransform window = WP4UI.MakePanel(root, "Window", CafeCream);
            WP4UI.Center(window, new Vector2(1100f, 640f));

            RectTransform header = WP4UI.MakePanel(window, "Header", CafeBrown, false);
            WP4UI.TopBand(header, 48f);
            Text h = WP4UI.MakeText(header, "<b>CAFFÈ AURORA</b>  ·  reopened today  ·  lunch break", 16, WP4UI.PaperWhite, TextAnchor.MiddleLeft);
            WP4UI.Fill(h.rectTransform, 14f);

            // Left: Luca
            RectTransform left = WP4UI.MakeCard(window, WP4UI.PaperWhite, 10, 16);
            left.anchorMin = new Vector2(0f, 0f);
            left.anchorMax = new Vector2(0.38f, 1f);
            left.offsetMin = new Vector2(16f, 16f);
            left.offsetMax = new Vector2(-8f, -64f);

            RectTransform portraitRow = WP4UI.MakeEmpty(left, "PortraitRow");
            WP4UI.AddHorizontal(portraitRow.gameObject, 12);
            WP4UI.SetLayout(portraitRow.gameObject, 96f);
            RawImage portrait = new GameObject("Portrait", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            portrait.transform.SetParent(portraitRow, false);
            WP4UI.SetLayout(portrait.gameObject, 96f, 96f);
            Texture2D tex = Resources.Load<Texture2D>("Portraits/luca");
            if (tex != null) portrait.texture = tex;
            else portrait.color = new Color(0.55f, 0.62f, 0.70f, 1f);
            Text name = WP4UI.MakeText(portraitRow, "<b>Luca Ferri</b>, 22\nEngineering student\n<i>at the next table</i>", 15, WP4UI.InkPrimary);
            WP4UI.SetLayout(name.gameObject, 96f, 0f, 1f);

            lucaText = WP4UI.MakeText(left, "", 15, WP4UI.InkPrimary);
            WP4UI.SetLayout(lucaText.gameObject, 230f);

            hintText = WP4UI.MakeText(left, "", 13, WP4UI.AccentOchre);
            WP4UI.SetLayout(hintText.gameObject, 70f);

            WP4UI.MakeButton(left, "Ask Luca what he clicked", WP4UI.PaperBtn, WP4UI.InkPrimary, () =>
                hintText.text = "<b>Luca:</b> \"" + Line("hint", "search_ads",
                    "Sorry, I just clicked the first results I found without reading them.") + "\"", 34f);

            // Right: Luca's phone with the search results
            RectTransform right = WP4UI.MakeEmpty(window, "Results");
            right.anchorMin = new Vector2(0.38f, 0f);
            right.anchorMax = new Vector2(1f, 1f);
            right.offsetMin = new Vector2(8f, 70f);
            right.offsetMax = new Vector2(-16f, -64f);
            // His actual phone, turned towards you: the results are on its screen.
            RectTransform phoneScreen = WP4UI.MakePhone(right, new Vector2(330f, 500f), "12:04");
            resultsList = WP4UI.MakeScrollArea(phoneScreen, Color.white, 6, 8);

            statusText = WP4UI.MakeText(window, "", 15, WP4UI.InkPrimary, TextAnchor.MiddleLeft);
            RectTransform st = statusText.rectTransform;
            st.anchorMin = new Vector2(0.38f, 0f);
            st.anchorMax = new Vector2(1f, 0f);
            st.pivot = new Vector2(0.5f, 0f);
            st.sizeDelta = new Vector2(-24f, 56f);
            st.anchoredPosition = new Vector2(-8f, 10f);

            Button leave = WP4UI.MakeButton(window, "Take the coffee and go back to Room 504", WP4UI.AccentSage, Color.white, Leave, 44f);
            RectTransform lr = leave.GetComponent<RectTransform>();
            lr.anchorMin = lr.anchorMax = new Vector2(1f, 0f);
            lr.pivot = new Vector2(1f, 0f);
            lr.sizeDelta = new Vector2(380f, 44f);
            lr.anchoredPosition = new Vector2(-16f, 16f);
            leaveButton = leave.gameObject;
        }

        // ------------------------------------------------------------------ open

        /// <param name="solvedCallback">Both ads found ("search_ads").</param>
        /// <param name="wrongPick">A result that is not an ad was marked.</param>
        /// <param name="leaveCallback">The player leaves the café.</param>
        public void Open(Action solvedCallback, Action wrongPick, Action leaveCallback)
        {
            onSolved = solvedCallback;
            onWrongPick = wrongPick;
            onLeave = leaveCallback;
            adsFound = 0;
            Mistakes = 0;
            solved = false;
            hintText.text = "";
            leaveButton.SetActive(false);

            lucaText.text = "<i>The barista: \"Welcome back! Sit anywhere.\"</i>\n\n" +
                            "<b>Luca:</b> \"" + Line("intro", null,
                                "My VitaPulse app said my sleep risk is 82, high. I looked it up and now I'm really scared.") + "\"\n\n" +
                            "<i>He turns his phone to you: the results of his search.</i>";

            BuildResults();
            statusText.text = "<b>Paid ads found: 0/2</b>   Mark every result that is a paid ad, not health information.";
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            WP4Audio.Play("ui_click", 0.6f);
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        private void BuildResults()
        {
            WP4UI.Clear(resultsList);
            Text q = WP4UI.MakeText(resultsList, "<b>HealthFind</b>   <color=#55606A>sleep risk 82 high meaning</color>", 15, WP4UI.SocialInk);
            WP4UI.SetLayout(q.gameObject, 26f);

            foreach (Result r in Results)
            {
                Result result = r;
                Button b = WP4UI.MakeButton(resultsList, "", new Color(0.98f, 0.98f, 0.98f, 1f), WP4UI.SocialInk, null, 104f, 12);
                Text label = b.GetComponentInChildren<Text>();
                label.text = $"<b><color=#1A4F9C>{result.title}</color></b>\n<size=11><color=#1E7A4C>{result.url}</color></size>\n{result.snippet}";
                label.alignment = TextAnchor.MiddleLeft;
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                label.verticalOverflow = VerticalWrapMode.Overflow;
                Image img = b.GetComponent<Image>();
                bool marked = false;
                b.onClick.AddListener(() =>
                {
                    if (solved || marked) return;
                    if (result.isAd)
                    {
                        marked = true;
                        img.color = AdTint;
                        label.text = "<b>[PAID AD]</b>  " + label.text;
                        adsFound++;
                        WP4Audio.Play("evidence_unlock", 0.5f);
                        if (adsFound >= 2) Solve();
                        else statusText.text = "<b>Paid ads found: 1/2</b>   One more. Look at the small grey line under each title.";
                    }
                    else
                    {
                        Mistakes++;
                        WP4Audio.Play("wrong_buzz", 0.6f);
                        statusText.text = "<b>Paid ads found: " + adsFound + "/2</b>   " + result.whyNot;
                        lucaText.text = "<b>Luca:</b> \"" + Line("wrong_answer", null, "Sorry, I'm still worried about my score.") + "\"";
                        onWrongPick?.Invoke();
                    }
                });
            }
        }

        private void Solve()
        {
            solved = true;
            statusText.text = "<b>Paid ads found: 2/2</b>   <color=#1E7A4C>The two top results were paid ads, one for VitaPulse and one for NovaSleep (code SAFE20).</color>";
            lucaText.text =
                "<b>Luca:</b> \"" + Line("correct_answer", "search_ads", "I'm relieved. I never checked who paid for those results.") + "\"\n\n" +
                "<b>Luca:</b> \"" + Line("clue", null, "Wait, is VitaPulse even approved to detect disease? Nobody ever told me that.") + "\"\n\n" +
                "<i>SAFE20... the same code as the banner on Alex's blog. The barista hands you a coffee to go.</i>";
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
    }
}
