using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles.Day2
{
    /// <summary>
    /// Day 2, Act 2 ("Popularity"): the comment-sorting mini-game.
    ///
    /// Sofia's argument is "Millions of people watched it, so it must be true". The player audits a sample
    /// of 10 comments under the video and labels each one Real or Bot. The photo alone is not enough (two bots use stock
    /// photos, two real people have none), so the player combines cues: account age,
    /// copy-paste or sales text, hashtag spam. Finding the bots gives the evidence "fake_engagement":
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
            // profile card (account age is only shown here now)
            public string DisplayName;
            public string Followers;
            public string Following;
            public int Posts;
            public int Likes;
            public string[] Recent;
            public bool Reported;
        }

        /// <summary>the player reported a real person's account (user name).</summary>
        public Action<string> OnReportedRealPerson;
        /// <summary>the player reported a bot account (user name). Bonus.</summary>
        public Action<string> OnReportedBot;

        private RectTransform profileCard;
        private Text profileText;
        private Text profileFeedback;
        private RawImage profileAvatar;
        private Image profileRealBtn;
        private Image profileBotBtn;
        private Button profileReportBtn;
        private CommentRow profileRow;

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
            RectTransform dim = CaseUI.MakePanel(canvasRoot, "SofiaCommentSorter", new Color(0f, 0f, 0f, 0.6f));
            CaseUI.Fill(dim);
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
                    r => timerText.text = "Time left:  " + CaseUI.FormatTime(r),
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
            // 5 bots, 5 real people. A photo alone decides nothing: two bots hide behind stock photos and two real
            // people never uploaded one. The player has to read the text and check the account age too.
            AddRow("@vita.lover.881", false, "created 1 day ago", "This app saved my life too!!! Link in bio", true,
                   "A 1-day-old account pushing a link. Compare its text with the other comments.");
            Profile("vita.lover.881", "4", "1,982", 37, 3, "This app saved my life too!!! Link in bio", "This app saved my life too!!! Link in bio", "Download VitaPulse NOW, link in bio");
            AddRow("@nonna.rosa", false, "member for 9 years", "My grandson made me this account. I don't trust apps, but I'm glad you're well, cara.", false,
                   "No photo, but a 9-year-old account and a personal, specific message. Many real people never upload a photo.");
            Profile("Rosa B.", "61", "18", 22, 41, "Sunday lunch for 14 people. Never again. (Until next Sunday.)", "My tomatoes finally grew!", "Happy birthday to my grandson Matteo");
            AddRow("@sara.wellness.life", true, "created 3 days ago", "This app saved my life too!!! Link in bio!!", true,
                   "A nice photo doesn't make an account real: it is 3 days old and copies @vita.lover.881 word for word. Bots often use stock photos.");
            Profile("Sara | Wellness Life", "12", "2,410", 41, 6, "This app saved my life too!!! Link in bio!!", "Use code GLOW50 for 50% off!", "This app saved my life too!!! Link in bio!!");
            AddRow("@dr.elena.v", true, "member for 8 years", "Glad you're ok! But one story isn't a study. Has anyone seen the evidence?", false,
                   "A long-standing account asking a critical question. Real people disagree too.");
            Profile("Elena V., GP", "3,204", "512", 418, 88, "Reminder: flu shots are open at the community clinic.", "One patient's story is not a clinical trial.", "Night shift coffee, round three.");
            AddRow("@x_q_772910", false, "created 1 day ago", "OMG must download #VitaPulse #VitaPulse #VitaPulse", true,
                   "Random name, 1 day old, the same hashtag three times: bot.");
            Profile("x_q_772910", "0", "3,005", 64, 2, "#VitaPulse #VitaPulse #VitaPulse", "OMG must download #VitaPulse", "#VitaPulse #health #VitaPulse");
            AddRow("@marco_t", false, "member for 2 years", "Which test did they do? My doctor also said I was fine and I'm still waiting for my results.", false,
                   "He asks a specific question about his own situation, something a script would not write. No photo is not enough to call it a bot.");
            Profile("Marco T.", "143", "201", 57, 19, "Back pain update: still back, still pain.", "Anyone know a good physio in Medora?", "Waiting room selfie, hour two.");
            AddRow("@jess.m.official", true, "created 2 days ago", "So inspiring!! Doctors don't want you to know this. Get VitaPulse now with code GLOW50", true,
                   "A 2-day-old account selling a discount code and repeating the ad's slogan. The polished photo is part of the disguise.");
            Profile("Jess M. (official)", "28", "4,870", 29, 9, "Doctors don't want you to know this! Code GLOW50", "So inspiring!! Get VitaPulse now", "Doctors don't want you to know this! Code GLOW50");
            AddRow("@luca.b", true, "member for 4 years", "my aunt says doctors hate this app lol", false,
                   "Casual, personal and specific: a real (if uncritical) user. A real person can still be wrong.");
            Profile("Luca B.", "389", "402", 133, 54, "exam season again, send coffee", "my aunt forwards me everything lol", "pizza review: 7/10, too much basil");
            AddRow("@trend_boost_44", false, "created 4 days ago", "1M+ views can't be wrong!!", true,
                   "A new account called 'trend boost' that only repeats the popularity argument: it exists to push numbers.");
            Profile("Trend Boost 44", "7", "5,002", 88, 4, "1M+ views can't be wrong!!", "Going viral! Boost your reach today", "1M+ views can't be wrong!!");
            AddRow("@pietro_cooks", true, "member for 3 years", "Does the app actually work offline? Asking for my mum.", false,
                   "A specific, practical question from an established account: real.");
            Profile("Pietro Cooks", "1,120", "310", 240, 23, "Risotto, the slow way. Thread below.", "My mum asked me to fix her phone again", "Market haul: artichokes are back!");

            RectTransform window = CaseUI.MakePanel(root, "Window", CaseUI.SocialBg);
            CaseUI.Center(window, new Vector2(1000f, 660f));

            RectTransform bar = CaseUI.MakePanel(window, "TopBar", Color.white, false);
            CaseUI.TopBand(bar, 52f);
            RectTransform line = CaseUI.MakePanel(bar, "Hairline", new Color(0.86f, 0.86f, 0.90f, 1f), false);
            line.anchorMin = new Vector2(0f, 0f); line.anchorMax = new Vector2(1f, 0f); line.pivot = new Vector2(0.5f, 0f);
            line.sizeDelta = new Vector2(0f, 1f);
            Text title = CaseUI.MakeText(bar, "<b><color=#C13584>Health</color><color=#F56040>Gram</color></b>   <color=#3A3A44>Comments  ·  2,481  ·  you are auditing a random sample of 10</color>",
                                        16, CaseUI.SocialInk, TextAnchor.MiddleLeft);
            title.rectTransform.anchorMin = Vector2.zero;
            title.rectTransform.anchorMax = new Vector2(0.68f, 1f);
            title.rectTransform.offsetMin = new Vector2(16f, 0f);
            title.rectTransform.offsetMax = Vector2.zero;
            timerText = CaseUI.MakeText(bar, "", 14, new Color(0.78f, 0.22f, 0.22f, 1f), TextAnchor.MiddleRight);
            timerText.rectTransform.anchorMin = new Vector2(0.62f, 0f);
            timerText.rectTransform.anchorMax = new Vector2(1f, 1f);
            timerText.rectTransform.offsetMin = Vector2.zero;
            timerText.rectTransform.offsetMax = new Vector2(-16f, 0f);

            Text intro = CaseUI.MakeText(window,
                "Sofia will say: <i>\"Millions of people watched it, it must be true!\"</i>  Are the people behind the numbers real?  " +
                "Label each comment <b>Real</b> or <b>Bot</b>. <b>Click a name</b> to see the account: when it was made, who follows it, what else it posts. A photo proves nothing.",
                14, CaseUI.SocialInk);
            RectTransform ir = intro.rectTransform;
            ir.anchorMin = new Vector2(0f, 1f);
            ir.anchorMax = new Vector2(1f, 1f);
            ir.pivot = new Vector2(0.5f, 1f);
            ir.offsetMin = new Vector2(18f, -110f);
            ir.offsetMax = new Vector2(-18f, -60f);

            RectTransform listArea = CaseUI.MakeEmpty(window, "ListArea");
            listArea.anchorMin = Vector2.zero;
            listArea.anchorMax = Vector2.one;
            listArea.offsetMin = new Vector2(0f, 110f);
            listArea.offsetMax = new Vector2(0f, -112f);
            RectTransform content = CaseUI.MakeScrollArea(listArea, CaseUI.SocialBg, 6, 14);
            foreach (CommentRow row in rows) BuildRow(content, row);

            feedbackText = CaseUI.MakeText(window, "", 14, CaseUI.AccentBurgundy);
            RectTransform fb = feedbackText.rectTransform;
            fb.anchorMin = new Vector2(0f, 0f);
            fb.anchorMax = new Vector2(1f, 0f);
            fb.pivot = new Vector2(0.5f, 0f);
            fb.offsetMin = new Vector2(18f, 62f);
            fb.offsetMax = new Vector2(-18f, 106f);

            RectTransform buttons = CaseUI.MakeEmpty(window, "Buttons");
            CaseUI.BottomBand(buttons, 40f, 14f);
            buttons.offsetMin = new Vector2(18f, buttons.offsetMin.y);
            buttons.offsetMax = new Vector2(-18f, buttons.offsetMax.y);
            CaseUI.AddHorizontal(buttons.gameObject, 12);
            CaseUI.MakeButton(buttons, "Close (keep my labels)", CaseUI.PaperCard, CaseUI.SocialInk, Close, 40f);
            CaseUI.MakeButton(buttons, "Submit audit", CaseUI.SocialViolet, Color.white, Submit, 40f);

            BuildProfileCard(window);
        }

        private void AddRow(string user, bool photo, string age, string text, bool bot, string why)
        {
            rows.Add(new CommentRow { User = user, HasPhoto = photo, AccountAge = age, Text = text, IsBot = bot, Why = why });
        }

        /// <summary>Adds profile data to the row added last.</summary>
        private void Profile(string displayName, string followers, string following, int posts, int likes, params string[] recent)
        {
            CommentRow r = rows[rows.Count - 1];
            r.DisplayName = displayName; r.Followers = followers; r.Following = following;
            r.Posts = posts; r.Likes = likes; r.Recent = recent;
        }

        // ------------------------------------------------------------------ profile card

        private void BuildProfileCard(RectTransform window)
        {
            RectTransform dim = CaseUI.MakePanel(window, "ProfileDim", new Color(0f, 0f, 0f, 0.45f));
            CaseUI.Fill(dim);
            Button dimBtn = dim.gameObject.AddComponent<Button>();
            dimBtn.targetGraphic = dim.GetComponent<Image>();
            dimBtn.onClick.AddListener(CloseProfileCard);
            profileCard = dim;

            RectTransform card = CaseUI.MakePanel(dim, "ProfileCard", CaseUI.SocialCard);
            CaseUI.Center(card, new Vector2(560f, 430f));
            Sprite rounded = Case01IconLibrary.CrispCardSprite;
            if (rounded != null) { Image ci = card.GetComponent<Image>(); ci.sprite = rounded; ci.type = Image.Type.Sliced; }
            Outline ol = card.gameObject.AddComponent<Outline>();
            ol.effectColor = CaseUI.SocialViolet; ol.effectDistance = new Vector2(2f, -2f);

            GameObject av = new GameObject("Avatar", typeof(RectTransform));
            av.transform.SetParent(card, false);
            profileAvatar = av.AddComponent<RawImage>();
            profileAvatar.raycastTarget = false;
            RectTransform ar = profileAvatar.rectTransform;
            ar.anchorMin = ar.anchorMax = new Vector2(0f, 1f); ar.pivot = new Vector2(0f, 1f);
            ar.sizeDelta = new Vector2(72f, 72f); ar.anchoredPosition = new Vector2(20f, -18f);

            profileText = CaseUI.MakeText(card, "", 14, CaseUI.SocialInk);
            RectTransform pt = profileText.rectTransform;
            pt.anchorMin = Vector2.zero; pt.anchorMax = Vector2.one;
            pt.offsetMin = new Vector2(20f, 96f); pt.offsetMax = new Vector2(-20f, -18f);

            profileFeedback = CaseUI.MakeText(card, "", 13, CaseUI.AccentBurgundy);
            RectTransform pf = profileFeedback.rectTransform;
            pf.anchorMin = new Vector2(0f, 0f); pf.anchorMax = new Vector2(1f, 0f); pf.pivot = new Vector2(0.5f, 0f);
            pf.offsetMin = new Vector2(20f, 62f); pf.offsetMax = new Vector2(-20f, 92f);

            RectTransform btns = CaseUI.MakeEmpty(card, "Buttons");
            CaseUI.BottomBand(btns, 38f, 14f);
            btns.offsetMin = new Vector2(20f, btns.offsetMin.y);
            btns.offsetMax = new Vector2(-20f, btns.offsetMax.y);
            CaseUI.AddHorizontal(btns.gameObject, 8);
            Button real = CaseUI.MakeButton(btns, "Real", Unselected, CaseUI.SocialInk, () => { if (profileRow != null) { SetLabel(profileRow, 1); RefreshProfileButtons(); } }, 38f);
            Button bot = CaseUI.MakeButton(btns, "Bot", Unselected, CaseUI.SocialInk, () => { if (profileRow != null) { SetLabel(profileRow, 2); RefreshProfileButtons(); } }, 38f);
            profileReportBtn = CaseUI.MakeButton(btns, "Report account", CaseUI.AccentBurgundy, Color.white, ReportProfile, 38f);
            CaseUI.MakeButton(btns, "Back", CaseUI.PaperCard, CaseUI.SocialInk, CloseProfileCard, 38f);
            profileRealBtn = real.GetComponent<Image>();
            profileBotBtn = bot.GetComponent<Image>();

            dim.gameObject.SetActive(false);
        }

        private void OpenProfile(CommentRow row)
        {
            profileRow = row;
            profileAvatar.texture = LoadAvatar(row);
            var sb = new System.Text.StringBuilder();
            sb.Append($"<size=18><b>{row.DisplayName}</b></size>   <color=#73737F>{row.User}</color>\n");
            sb.Append($"<color=#5B4A72>{Capitalize(row.AccountAge)}   ·   <b>{row.Followers}</b> followers   ·   <b>{row.Following}</b> following   ·   <b>{row.Posts}</b> posts</color>\n\n");
            sb.Append("<b>RECENT POSTS</b>\n");
            if (row.Recent != null) foreach (string p in row.Recent) sb.Append($"  \"{p}\"\n");
            profileText.text = sb.ToString();
            profileText.rectTransform.offsetMin = new Vector2(20f, 96f);
            profileText.rectTransform.offsetMax = new Vector2(-20f, -18f);
            // leave room for the avatar on the first lines
            profileText.text = "<size=1> </size>\n" + profileText.text;
            profileText.rectTransform.offsetMin = new Vector2(108f, 96f);

            bool guided = PersonalizationManager.Instance != null && PersonalizationManager.Instance.IsGuidedMode(DhliDomain.Reliability);
            profileFeedback.color = CaseUI.SocialMuted;
            profileFeedback.text = row.Reported ? "<b>Account reported.</b>" : (guided ? "Look at when the account was made and at its recent posts." : "");
            profileReportBtn.interactable = !row.Reported && !solved;
            RefreshProfileButtons();
            profileCard.gameObject.SetActive(true);
            profileCard.SetAsLastSibling();
            CaseAudio.Play("ui_click", 0.45f);
        }

        private static string Capitalize(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        private void RefreshProfileButtons()
        {
            if (profileRow == null) return;
            profileRealBtn.color = profileRow.Label == 1 ? RealColor : Unselected;
            profileBotBtn.color = profileRow.Label == 2 ? BotColor : Unselected;
        }

        private void ReportProfile()
        {
            if (profileRow == null || profileRow.Reported || solved) return;
            profileRow.Reported = true;
            profileReportBtn.interactable = false;
            if (profileRow.IsBot)
            {
                CaseAudio.Play("evidence_unlock", 0.6f);
                profileFeedback.color = CaseUI.AccentSage;
                profileFeedback.text = "<b>Account reported.</b> HealthGram will review it.  +1 BONUS";
                if (profileRow.Label == 0) SetLabel(profileRow, 2);
                RefreshProfileButtons();
                OnReportedBot?.Invoke(profileRow.User);
            }
            else
            {
                CaseAudio.Play("wrong_buzz", 0.6f);
                profileFeedback.color = CaseUI.AccentBurgundy;
                profileFeedback.text = "<b>That's a real person.</b> Reporting them doesn't stop the bots.";
                OnReportedRealPerson?.Invoke(profileRow.User);
            }
        }

        private void CloseProfileCard()
        {
            if (profileCard != null) profileCard.gameObject.SetActive(false);
            profileRow = null;
        }

        /// <summary>Esc: closes the profile card first. Returns true when it was open.</summary>
        public bool TryCloseProfileCard()
        {
            if (profileCard == null || !profileCard.gameObject.activeInHierarchy) return false;
            CloseProfileCard();
            return true;
        }

        private void BuildRow(Transform parent, CommentRow row)
        {
            RectTransform card = CaseUI.MakePanel(parent, "Comment_" + row.User, CaseUI.SocialCard);
            CaseUI.SetLayout(card.gameObject, 58f);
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

            Text t = CaseUI.MakeText(card,
                $"<color=#3B1F57><b>{row.User}</b></color>   <color=#73737F>♥ {row.Likes}</color>\n{row.Text}",
                14, CaseUI.SocialInk);
            RectTransform tr = t.rectTransform;
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = new Vector2(68f, 4f);
            tr.offsetMax = new Vector2(-200f, -4f);

            // click the avatar or the name to open the account's profile card.
            RectTransform hit = CaseUI.MakePanel(card, "OpenProfile", new Color(0f, 0f, 0f, 0f));
            hit.anchorMin = Vector2.zero; hit.anchorMax = Vector2.one;
            hit.offsetMin = new Vector2(4f, 2f); hit.offsetMax = new Vector2(-200f, -2f);
            Button hb = hit.gameObject.AddComponent<Button>();
            hb.targetGraphic = hit.GetComponent<Image>();
            hb.onClick.AddListener(() => OpenProfile(row));
            hit.SetSiblingIndex(1);

            Button real = CaseUI.MakeButton(card, "Real", Unselected, CaseUI.SocialInk, () => SetLabel(row, 1), 34f);
            Button bot = CaseUI.MakeButton(card, "Bot", Unselected, CaseUI.SocialInk, () => SetLabel(row, 2), 34f);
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
            row.Background.color = CaseUI.SocialCard;
            CaseAudio.Play("ui_click", 0.4f);
        }

        private void Submit()
        {
            if (solved) { Close(); return; }

            int unlabelled = rows.FindAll(r => r.Label == 0).Count;
            if (unlabelled > 0)
            {
                feedbackText.color = CaseUI.AccentOchre;
                feedbackText.text = $"Label every comment first ({unlabelled} left).";
                return;
            }

            List<CommentRow> wrong = rows.FindAll(r => (r.Label == 2) != r.IsBot);
            if (wrong.Count == 0)
            {
                solved = true;
                timer.Stop();
                feedbackText.color = CaseUI.AccentSage;
                feedbackText.text = "<b>Audit complete.</b> 5 of the 10 sampled comments come from bot accounts: brand-new, copy-paste or sales text, two of them behind stock photos. " +
                                    "Part of the video's popularity was bought, and views are attention, not evidence.";
                CaseAudio.Play("evidence_unlock", 0.8f);
                onSolved?.Invoke();
                return;
            }

            foreach (CommentRow r in wrong) r.Background.color = WrongRow;
            CaseAudio.Play("wrong_buzz", 0.6f);
            onWrongSubmit?.Invoke(wrong.Count);

            bool guided = PersonalizationManager.Instance != null &&
                          PersonalizationManager.Instance.IsGuidedMode(DhliDomain.Reliability);
            feedbackText.color = CaseUI.AccentBurgundy;
            feedbackText.text = guided
                ? $"<b>{wrong.Count} label(s) wrong</b> (highlighted). {wrong[0].User}: {wrong[0].Why}"
                : $"<b>{wrong.Count} label(s) wrong</b> (highlighted). Look again at account age, what the comment says and repeated text. A photo alone proves nothing.";
        }
    }
}
