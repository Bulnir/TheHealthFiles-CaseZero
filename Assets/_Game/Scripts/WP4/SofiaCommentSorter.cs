using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles.WP4
{
    /// <summary>
    /// WP4, Act 2 ("Popularity"): the comment-sorting mini-game.
    ///
    /// Sofia's argument is "Millions of people watched it, so it must be true". The player audits a sample
    /// of 10 comments under the video and labels each one Real or Bot, using visible cues: account age,
    /// no profile photo, copy-paste text, hashtag spam. Finding the bots gives the evidence "fake_engagement":
    /// part of the popularity was bought, and popularity is not evidence anyway (MDHA Rule #7).
    ///
    /// Timed (soft): when time runs out the Rumor Meter jumps, but the player can still finish.
    /// Feedback is personalised: Guided players see why a label is wrong, others only see which rows.
    /// </summary>
    public class SofiaCommentSorter : MonoBehaviour
    {
        private class CommentRow
        {
            public string User;
            public bool HasPhoto;
            public string AccountAge;
            public string Text;
            public bool IsBot;
            public string Why;      // explanation shown to Guided players when the label is wrong
            public int Label;       // 0 = not labelled, 1 = real, 2 = bot
            public Image Background;
            public Image RealButton;
            public Image BotButton;
        }

        private static readonly Color Unselected = new Color(0.86f, 0.86f, 0.89f, 1f);
        private static readonly Color RealColor = new Color(0.17f, 0.55f, 0.40f, 1f);
        private static readonly Color BotColor = new Color(0.75f, 0.30f, 0.30f, 1f);
        private static readonly Color WrongRow = new Color(1f, 0.88f, 0.86f, 1f);

        private readonly List<CommentRow> rows = new List<CommentRow>();
        private Text timerText;
        private Text feedbackText;
        private SoftTimer timer;
        private bool solved;

        private Action onSolved;
        private Action<int> onWrongSubmit;   // number of wrong labels
        private Action onTimeUp;

        public bool IsSolved => solved;

        public static SofiaCommentSorter Create(Transform canvasRoot)
        {
            RectTransform dim = WP4UI.MakePanel(canvasRoot, "SofiaCommentSorter", new Color(0f, 0f, 0f, 0.6f));
            WP4UI.Fill(dim);
            SofiaCommentSorter sorter = dim.gameObject.AddComponent<SofiaCommentSorter>();
            sorter.timer = SoftTimer.Attach(dim.gameObject);
            sorter.Build(dim);
            dim.gameObject.SetActive(false);
            return sorter;
        }

        /// <summary>Opens the audit. The timer starts the first time it is opened.</summary>
        public void Open(float baseSeconds, Action solvedCallback, Action<int> wrongSubmitCallback, Action timeUpCallback)
        {
            onSolved = solvedCallback;
            onWrongSubmit = wrongSubmitCallback;
            onTimeUp = timeUpCallback;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();

            if (!solved && !timer.IsRunning && !timer.HasExpired)
            {
                timer.Begin(baseSeconds, DhliDomain.Reliability,
                    r => timerText.text = "Time left:  " + WP4UI.FormatTime(r),
                    () =>
                    {
                        timerText.text = "Time's up! The video keeps spreading. Finish the audit anyway.";
                        onTimeUp?.Invoke();
                    });
            }
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        private void Build(RectTransform root)
        {
            AddRow("@user84721930", false, "created 2 days ago", "Amazing app!!! Download now!!!", true,
                   "No photo, a 2-day-old account and a number-only name: typical bot signs.");
            AddRow("@marta_runs", true, "member for 6 years", "OMG downloading right now", false,
                   "An old account with a photo and a personal tone. Excited, but a real person.");
            AddRow("@health_fan_0293", false, "created 3 days ago", "Amazing app!!! Download now!!!", true,
                   "Word-for-word the same as another comment: copy-paste text is a bot sign.");
            AddRow("@dr.elena.v", true, "member for 8 years", "Glad you're ok! But one story isn't a study. Has anyone seen the evidence?", false,
                   "A long-standing account asking a critical question. Real people disagree too.");
            AddRow("@vita.lover.881", false, "created 1 day ago", "This app saved my life too!!! Link in bio", true,
                   "Brand-new account, no photo, and it pushes a link. Check the next comments.");
            AddRow("@luca.b", true, "member for 4 years", "my aunt says doctors hate this app lol", false,
                   "Casual, personal and specific: a real (if uncritical) user.");
            AddRow("@best.deals.4u", false, "created 5 days ago", "This app saved my life too!!! Link in bio", true,
                   "Same text as @vita.lover.881 from a 5-day-old account: a bot network.");
            AddRow("@x_q_772910", false, "created 1 day ago", "OMG must download #VitaPulse #VitaPulse #VitaPulse", true,
                   "Random name, 1 day old, hashtag spam: bot.");
            AddRow("@pietro_cooks", true, "member for 3 years", "Does the app actually work offline? Asking for my mum.", false,
                   "A specific, practical question from an established account: real.");
            AddRow("@trend_boost_44", false, "created 4 days ago", "1M+ views can't be wrong!!", true,
                   "New account named 'trend boost', no photo: it exists to push numbers.");

            RectTransform window = WP4UI.MakePanel(root, "Window", WP4UI.SocialBg);
            WP4UI.Center(window, new Vector2(1000f, 660f));

            RectTransform bar = WP4UI.MakePanel(window, "TopBar", WP4UI.SocialViolet, false);
            WP4UI.TopBand(bar, 52f);
            Text title = WP4UI.MakeText(bar, "<b>HealthGram</b>  ·  Comment audit  ·  2,481 comments, random sample of 10",
                                        16, Color.white, TextAnchor.MiddleLeft);
            title.rectTransform.anchorMin = Vector2.zero;
            title.rectTransform.anchorMax = new Vector2(0.68f, 1f);
            title.rectTransform.offsetMin = new Vector2(16f, 0f);
            title.rectTransform.offsetMax = Vector2.zero;
            timerText = WP4UI.MakeText(bar, "", 14, new Color(1f, 0.85f, 0.6f, 1f), TextAnchor.MiddleRight);
            timerText.rectTransform.anchorMin = new Vector2(0.62f, 0f);
            timerText.rectTransform.anchorMax = new Vector2(1f, 1f);
            timerText.rectTransform.offsetMin = Vector2.zero;
            timerText.rectTransform.offsetMax = new Vector2(-16f, 0f);

            Text intro = WP4UI.MakeText(window,
                "Sofia will say: <i>\"Millions of people watched it, it must be true!\"</i>  Are the people behind the numbers real?  " +
                "Label each comment <b>Real</b> or <b>Bot</b>. Look at the account age, the profile photo and repeated text.",
                14, WP4UI.SocialInk);
            RectTransform ir = intro.rectTransform;
            ir.anchorMin = new Vector2(0f, 1f);
            ir.anchorMax = new Vector2(1f, 1f);
            ir.pivot = new Vector2(0.5f, 1f);
            ir.offsetMin = new Vector2(18f, -110f);
            ir.offsetMax = new Vector2(-18f, -60f);

            RectTransform listArea = WP4UI.MakeEmpty(window, "ListArea");
            listArea.anchorMin = Vector2.zero;
            listArea.anchorMax = Vector2.one;
            listArea.offsetMin = new Vector2(0f, 110f);
            listArea.offsetMax = new Vector2(0f, -112f);
            RectTransform content = WP4UI.MakeScrollArea(listArea, WP4UI.SocialBg, 6, 14);
            foreach (CommentRow row in rows) BuildRow(content, row);

            feedbackText = WP4UI.MakeText(window, "", 14, WP4UI.AccentBurgundy);
            RectTransform fb = feedbackText.rectTransform;
            fb.anchorMin = new Vector2(0f, 0f);
            fb.anchorMax = new Vector2(1f, 0f);
            fb.pivot = new Vector2(0.5f, 0f);
            fb.offsetMin = new Vector2(18f, 62f);
            fb.offsetMax = new Vector2(-18f, 106f);

            RectTransform buttons = WP4UI.MakeEmpty(window, "Buttons");
            WP4UI.BottomBand(buttons, 40f, 14f);
            buttons.offsetMin = new Vector2(18f, buttons.offsetMin.y);
            buttons.offsetMax = new Vector2(-18f, buttons.offsetMax.y);
            WP4UI.AddHorizontal(buttons.gameObject, 12);
            WP4UI.MakeButton(buttons, "Close (keep my labels)", WP4UI.PaperCard, WP4UI.SocialInk, Close, 40f);
            WP4UI.MakeButton(buttons, "Submit audit", WP4UI.SocialViolet, Color.white, Submit, 40f);
        }

        private void AddRow(string user, bool photo, string age, string text, bool bot, string why)
        {
            rows.Add(new CommentRow { User = user, HasPhoto = photo, AccountAge = age, Text = text, IsBot = bot, Why = why });
        }

        private void BuildRow(Transform parent, CommentRow row)
        {
            RectTransform card = WP4UI.MakePanel(parent, "Comment_" + row.User, WP4UI.SocialCard);
            WP4UI.SetLayout(card.gameObject, 58f);
            row.Background = card.GetComponent<Image>();

            // Profile picture: Resources/Portraits/Avatars/{user}.png, or the default grey "no photo" avatar
            GameObject avatarGo = new GameObject("Avatar", typeof(RectTransform));
            avatarGo.transform.SetParent(card, false);
            RawImage avatar = avatarGo.AddComponent<RawImage>();
            avatar.raycastTarget = false;
            avatar.texture = LoadAvatar(row);
            RectTransform ar = avatar.rectTransform;
            ar.anchorMin = ar.anchorMax = new Vector2(0f, 0.5f);
            ar.pivot = new Vector2(0f, 0.5f);
            ar.sizeDelta = new Vector2(46f, 46f);
            ar.anchoredPosition = new Vector2(10f, 0f);

            Text t = WP4UI.MakeText(card,
                $"<b>{row.User}</b>   <color=#73737F>{row.AccountAge}</color>\n{row.Text}",
                14, WP4UI.SocialInk);
            RectTransform tr = t.rectTransform;
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = new Vector2(68f, 4f);
            tr.offsetMax = new Vector2(-200f, -4f);

            Button real = WP4UI.MakeButton(card, "Real", Unselected, WP4UI.SocialInk, () => SetLabel(row, 1), 34f);
            Button bot = WP4UI.MakeButton(card, "Bot", Unselected, WP4UI.SocialInk, () => SetLabel(row, 2), 34f);
            PlaceButton(real.GetComponent<RectTransform>(), -100f);
            PlaceButton(bot.GetComponent<RectTransform>(), -12f);
            row.RealButton = real.GetComponent<Image>();
            row.BotButton = bot.GetComponent<Image>();
        }

        private static Texture2D LoadAvatar(CommentRow row)
        {
            Texture2D tex = null;
            if (row.HasPhoto)
            {
                string key = row.User.TrimStart('@').Replace('.', '_');
                tex = Resources.Load<Texture2D>("Portraits/Avatars/" + key);
            }
            return tex != null ? tex : Resources.Load<Texture2D>("Portraits/Avatars/no_photo");
        }

        private static void PlaceButton(RectTransform rt, float x)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.sizeDelta = new Vector2(80f, 34f);
            rt.anchoredPosition = new Vector2(x, 0f);
        }

        private void SetLabel(CommentRow row, int label)
        {
            if (solved) return;
            row.Label = label;
            row.RealButton.color = label == 1 ? RealColor : Unselected;
            row.BotButton.color = label == 2 ? BotColor : Unselected;
            row.Background.color = WP4UI.SocialCard;
            WP4Audio.Play("ui_click", 0.4f);
        }

        private void Submit()
        {
            if (solved) { Close(); return; }

            int unlabelled = rows.FindAll(r => r.Label == 0).Count;
            if (unlabelled > 0)
            {
                feedbackText.color = WP4UI.AccentOchre;
                feedbackText.text = $"Label every comment first ({unlabelled} left).";
                return;
            }

            List<CommentRow> wrong = rows.FindAll(r => (r.Label == 2) != r.IsBot);
            if (wrong.Count == 0)
            {
                solved = true;
                timer.Stop();
                feedbackText.color = WP4UI.AccentSage;
                feedbackText.text = "<b>Audit complete.</b> 6 of the 10 sampled comments come from bot accounts: new, no photo, copy-paste text. " +
                                    "Part of the video's popularity was bought, and views are attention, not evidence.";
                WP4Audio.Play("evidence_unlock", 0.8f);
                onSolved?.Invoke();
                return;
            }

            foreach (CommentRow r in wrong) r.Background.color = WrongRow;
            WP4Audio.Play("wrong_buzz", 0.6f);
            onWrongSubmit?.Invoke(wrong.Count);

            bool guided = PersonalizationManager.Instance != null &&
                          PersonalizationManager.Instance.IsGuidedMode(DhliDomain.Reliability);
            feedbackText.color = WP4UI.AccentBurgundy;
            feedbackText.text = guided
                ? $"<b>{wrong.Count} label(s) wrong</b> (highlighted). {wrong[0].User}: {wrong[0].Why}"
                : $"<b>{wrong.Count} label(s) wrong</b> (highlighted). Look again at age, photo and repeated text.";
        }
    }
}
