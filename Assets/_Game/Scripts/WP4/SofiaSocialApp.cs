using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace HealthFiles.WP4
{
    /// <summary>
    /// WP4: "HealthGram", the fictional social network Sofia's viral video lives on.
    ///
    /// Investigation (Scenario Case 02, Step 2 + v2 design):
    ///   1. The viral video "Doctors Missed It, But VitaPulse Saved My Life!" with a live view counter.
    ///   2. The influencer's profile: the player scrolls back through older posts.
    ///   3. An older post hides "#ad" at the end of its caption behind "see more", plus a campaign link.
    ///   4. The campaign link opens the VitaPulse Promotional Agreement -> evidence "promo_agreement".
    /// Second look (Step 5):
    ///   5. Re-inspecting the video shows a hospital logo with an endorsement claim -> evidence "hospital_claim".
    ///
    /// The reel is a real video: Resources/Video/sofia_reel (first look) and sofia_reel_secondlook (same reel, with the
    /// "San Rocco Hospital · ENDORSED" badge in the top-right corner from 6.5 s to 8.5 s). An invisible button sits on
    /// the badge only during that window, so the player has to catch it or pause on it. If the clips are missing,
    /// the old caption reel is used.
    /// </summary>
    public class SofiaSocialApp : MonoBehaviour
    {
        public enum AppMode
        {
            ReadOnly,     // browsing only, nothing can be collected
            Investigate,  // promo agreement can be collected
            SecondLook    // hospital logo can be inspected and collected
        }

        private const string Handle = "@giulia.glows";
        private const string VideoTitle = "Doctors Missed It, But VitaPulse Saved My Life!";

        private RectTransform contentArea;
        private RectTransform scrollContent;
        private Text topBarViews;
        private Text topBarTimer;
        private Text videoViewsText;

        private AppMode mode = AppMode.ReadOnly;
        private bool oldPostExpanded;
        private bool sharedUnchecked;
        private bool viewsRunning = true;
        private double views = 1204330;
        private float viewsPerSecond = 2300f;

        // Animated "reel": the viral video plays as captions over changing colours (no video file needed)
        private static readonly string[] ReelCaptions =
        {
            "POV: three doctors told me I was \"totally fine\"",
            "Then my VitaPulse app sent me an alert...",
            "I got checked. They found it EARLY.",
            "VitaPulse literally saved my life.",
            "Not sponsored! Just my story.",
            "Link in bio. Download it NOW!"
        };
        private static readonly Color[] ReelColors =
        {
            new Color(0.20f, 0.12f, 0.30f, 1f),
            new Color(0.35f, 0.16f, 0.45f, 1f),
            new Color(0.55f, 0.20f, 0.38f, 1f),
            new Color(0.80f, 0.33f, 0.36f, 1f),
            new Color(0.45f, 0.27f, 0.75f, 1f),
            new Color(0.93f, 0.40f, 0.38f, 1f)
        };
        private const float ReelStepSeconds = 2.6f;
        private Image reelBackground;
        private Text reelCaption;
        private RectTransform reelProgress;
        private GameObject reelPlayOverlay;
        private bool reelPlaying;
        private float reelTime;

        // Investigation notes (checklist on the right): tells the player what to do next
        private Text notesText;
        private bool watchedReel;
        private bool openedProfile;

        private GameObject reelLogo;   // second look: hospital logo, visible only in two frames of the reel

        // Video reel (generated clips in Resources/Video). Times and badge rectangle match the generated second-look clip.
        private const string ReelClipPath = "Video/sofia_reel";
        private const string SecondLookClipPath = "Video/sofia_reel_secondlook";
        private const double LogoStartSeconds = 6.5;
        private const double LogoEndSeconds = 8.5;
        // Badge rectangle in the video, normalized with (0,0) = bottom-left: x 0.750-0.975, y 0.870-0.959
        private static readonly Vector2 LogoAnchorMin = new Vector2(0.745f, 0.862f);
        private static readonly Vector2 LogoAnchorMax = new Vector2(0.980f, 0.966f);
        private VideoPlayer videoPlayer;
        private bool scrubPending;   // jumped on the progress bar while paused: pause again on the next frame
        private RenderTexture videoTexture;
        private RawImage videoImage;
        private bool usingVideo;
        private bool posterPending;   // show the first frame as a poster before the player presses PLAY

        // Vito's trap pop-ups (v2 rival). Clicking the trap button = citation; 3 open pop-ups = citation.
        private class PopupDef
        {
            public string Title, Body, TrapLabel, TrapReason;
            public PopupDef(string t, string b, string trap, string reason) { Title = t; Body = b; TrapLabel = trap; TrapReason = reason; }
        }
        private static readonly PopupDef[] Popups =
        {
            new PopupDef("Vito  ·  VitaPulse", "Your friends are already on VitaPulse! Sync your contacts to find them!", "Sync contacts",
                         "You synced the office contacts with VitaPulse."),
            new PopupDef("HEALTH ALERT", "Your heart rate looks unusual! Tap to fix it with VitaPulse Premium.", "Fix now",
                         "You fell for a scareware health alert."),
            new PopupDef("Sponsored  ·  @giulia.glows", "Giulia's favourite app: 50% off VitaPulse Premium with code GLOW50!", "Get offer",
                         "You clicked a hidden ad while investigating hidden ads."),
            new PopupDef("Vito  ·  VitaPulse", "Stop investigating and claim your FREE full-body scan instead! :)", "Claim free scan",
                         "You gave your email to a 'free scan' pop-up.")
        };
        private const int MaxOpenPopups = 3;
        private RectTransform popupLayer;
        private int openPopups;
        private int popupCursor;
        private float popupTimer;
        private bool popupsEnabled;
        private bool popupsPaused;
        private float popupInterval = 18f;
        private Action<string> onTrapClicked;
        private Action onPopupOverflow;

        private Action onPromoCollected;
        private Action onHospitalCollected;
        private Action onIrrelevantClick;

        public bool IsOpen => gameObject.activeSelf;

        /// <summary>Current view count of the viral video (for the shift slip).</summary>
        public long CurrentViews => (long)views;

        public static SofiaSocialApp Create(Transform canvasRoot)
        {
            RectTransform dim = WP4UI.MakePanel(canvasRoot, "SofiaSocialApp", new Color(0f, 0f, 0f, 0.55f));
            WP4UI.Fill(dim);
            SofiaSocialApp app = dim.gameObject.AddComponent<SofiaSocialApp>();
            app.Build(dim);
            dim.gameObject.SetActive(false);
            return app;
        }

        /// <summary>Opens the app in a mode. Callbacks fire when evidence is collected.</summary>
        public void Open(AppMode openMode, Action promoCollected, Action hospitalCollected, Action irrelevantClick)
        {
            if (openMode == AppMode.SecondLook && mode != AppMode.SecondLook) watchedReel = false; // "play it again"
            mode = openMode;
            onPromoCollected = promoCollected;
            onHospitalCollected = hospitalCollected;
            onIrrelevantClick = irrelevantClick;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            ShowVideo();
            RefreshNotes();
        }

        public void Close()
        {
            if (usingVideo && videoPlayer != null && reelPlaying) PauseReel();
            gameObject.SetActive(false);
        }

        /// <summary>Stops the view counter (after Sofia's objection the video stops spreading).</summary>
        public void StopViews()
        {
            viewsRunning = false;
        }

        /// <summary>Makes the video spread faster (for example when the soft timer runs out).</summary>
        public void BoostViews(double extraViews, float newRate)
        {
            views += extraViews;
            viewsPerSecond = newRate;
        }

        /// <summary>
        /// Turns Vito's pop-ups on or off (only during the investigation). trap = a trap button was clicked (reason);
        /// overflow = the player let 3 pop-ups pile up.
        /// </summary>
        public void ConfigurePopups(bool enabled, float intervalSeconds, Action<string> trap, Action overflow)
        {
            popupsEnabled = enabled;
            popupInterval = Mathf.Max(6f, intervalSeconds);
            onTrapClicked = trap;
            onPopupOverflow = overflow;
            popupTimer = popupInterval * 0.5f; // first pop-up comes a bit sooner
            if (!enabled) ClearPopups();
        }

        /// <summary>Caffeine Focus pauses pop-ups.</summary>
        public void PausePopups(bool paused)
        {
            popupsPaused = paused;
        }

        public void ClearPopups()
        {
            if (popupLayer != null) WP4UI.Clear(popupLayer);
            openPopups = 0;
        }

        /// <summary>The case controller writes the soft-timer text here ("" hides it).</summary>
        public void SetTimerText(string text)
        {
            if (topBarTimer != null) topBarTimer.text = text;
        }

        private void Update()
        {
            UpdateReel();
            UpdatePopups();
            if (!viewsRunning) return;
            views += viewsPerSecond * Time.deltaTime;
            string v = ((long)views).ToString("N0");
            if (topBarViews != null) topBarViews.text = $"Viral video: <b>{v}</b> views";
            if (videoViewsText != null) videoViewsText.text = $"{v} views  ·  shared 214,880 times";
        }

        // ------------------------------------------------------------------ building

        private static readonly Color SocialPlum  = new Color(0.231f, 0.122f, 0.341f, 1f);
        private static readonly Color WineHeader  = new Color(0.388f, 0.122f, 0.173f, 1f);
        private static readonly Color GoldAccent  = new Color(0.761f, 0.600f, 0.278f, 1f);
        private static readonly Color ParchmentBg = new Color(0.961f, 0.941f, 0.902f, 1f);
        private static readonly Color PaperBorder = new Color(0.75f, 0.68f, 0.58f, 1f);

        private void Build(RectTransform root)
        {
            Sprite rounded = Case01IconLibrary.CrispCardSprite;
            RectTransform window = WP4UI.MakePanel(root, "Window", WP4UI.SocialBg);
            WP4UI.Center(window, new Vector2(980f, 640f));

            // Top bar: Alex-aligned matte dark-plum Social Reel bar + gold hairline
            RectTransform bar = WP4UI.MakePanel(window, "TopBar", SocialPlum, false);
            WP4UI.TopBand(bar, 50f);
            RectTransform barGold = WP4UI.MakePanel(bar, "GoldLine", GoldAccent, false);
            barGold.anchorMin = new Vector2(0f, 0f);
            barGold.anchorMax = new Vector2(1f, 0f);
            barGold.pivot = new Vector2(0.5f, 0f);
            barGold.sizeDelta = new Vector2(0f, 2f);
            barGold.anchoredPosition = Vector2.zero;

            Text logo = WP4UI.MakeText(bar, "<b>HealthGram</b>   <size=11><color=#D9CBE8>SOCIAL REEL</color></size>", 20, Color.white, TextAnchor.MiddleLeft);
            logo.rectTransform.anchorMin = new Vector2(0f, 0f);
            logo.rectTransform.anchorMax = new Vector2(0.32f, 1f);
            logo.rectTransform.offsetMin = new Vector2(16f, 0f);
            logo.rectTransform.offsetMax = Vector2.zero;

            topBarViews = WP4UI.MakeText(bar, "", 14, new Color(0.96f, 0.94f, 0.89f, 1f), TextAnchor.MiddleCenter);
            topBarViews.rectTransform.anchorMin = new Vector2(0.32f, 0f);
            topBarViews.rectTransform.anchorMax = new Vector2(0.62f, 1f);
            topBarViews.rectTransform.offsetMin = topBarViews.rectTransform.offsetMax = Vector2.zero;

            topBarTimer = WP4UI.MakeText(bar, "", 14, new Color(0.99f, 0.92f, 0.76f, 1f), TextAnchor.MiddleCenter);
            topBarTimer.rectTransform.anchorMin = new Vector2(0.62f, 0f);
            topBarTimer.rectTransform.anchorMax = new Vector2(0.86f, 1f);
            topBarTimer.rectTransform.offsetMin = topBarTimer.rectTransform.offsetMax = Vector2.zero;

            Button close = WP4UI.MakeButton(bar, "✕  Close", WineHeader, Color.white, Close, 32f);
            if (rounded != null) { Image ci = close.GetComponent<Image>(); ci.sprite = rounded; ci.type = Image.Type.Sliced; }
            close.GetComponentInChildren<Text>().fontStyle = FontStyle.Bold;
            close.gameObject.AddComponent<UIHoverFX>().Configure(1.03f);
            RectTransform cr = close.GetComponent<RectTransform>();
            cr.anchorMin = cr.anchorMax = new Vector2(1f, 0.5f);
            cr.pivot = new Vector2(1f, 0.5f);
            cr.sizeDelta = new Vector2(108f, 32f);
            cr.anchoredPosition = new Vector2(-12f, 1f);

            const float NotesWidth = 290f;
            contentArea = WP4UI.MakeEmpty(window, "ContentArea");
            contentArea.anchorMin = Vector2.zero;
            contentArea.anchorMax = Vector2.one;
            contentArea.offsetMin = new Vector2(0f, 0f);
            contentArea.offsetMax = new Vector2(-NotesWidth, -50f);

            // Right Dossier Panel — matches Alex's DHIO AUDIT DOSSIER (Wine/Gold header + Parchment)
            RectTransform notes = WP4UI.MakePanel(window, "InvestigationNotes", ParchmentBg);
            notes.anchorMin = new Vector2(1f, 0f);
            notes.anchorMax = new Vector2(1f, 1f);
            notes.pivot = new Vector2(1f, 0.5f);
            notes.sizeDelta = new Vector2(NotesWidth, -50f);
            notes.anchoredPosition = new Vector2(0f, -25f);

            RectTransform leftDiv = WP4UI.MakePanel(notes, "LeftDivider", PaperBorder, false);
            leftDiv.anchorMin = new Vector2(0f, 0f);
            leftDiv.anchorMax = new Vector2(0f, 1f);
            leftDiv.pivot = new Vector2(0f, 0.5f);
            leftDiv.sizeDelta = new Vector2(1.5f, 0f);
            leftDiv.anchoredPosition = Vector2.zero;

            RectTransform notesHdr = WP4UI.MakePanel(notes, "DossierHeader", WineHeader, false);
            WP4UI.TopBand(notesHdr, 56f);
            RectTransform hdrGold = WP4UI.MakePanel(notesHdr, "GoldRule", GoldAccent, false);
            hdrGold.anchorMin = new Vector2(0f, 0f);
            hdrGold.anchorMax = new Vector2(1f, 0f);
            hdrGold.pivot = new Vector2(0.5f, 0f);
            hdrGold.sizeDelta = new Vector2(0f, 2f);
            hdrGold.anchoredPosition = Vector2.zero;
            Text notesHdrTxt = WP4UI.MakeText(notesHdr,
                "<b>DHIO INVESTIGATION NOTES</b>\n<size=11><color=#E6D4B8>Case 02  ·  Sofia Romano</color></size>",
                13, new Color(0.98f, 0.96f, 0.92f, 1f), TextAnchor.MiddleLeft);
            notesHdrTxt.lineSpacing = 1.15f;
            WP4UI.Fill(notesHdrTxt.rectTransform, 14f);

            notesText = WP4UI.MakeText(notes, "", 14, WP4UI.InkPrimary);
            notesText.lineSpacing = 1.32f;
            RectTransform ntRt = notesText.rectTransform;
            ntRt.anchorMin = Vector2.zero;
            ntRt.anchorMax = Vector2.one;
            ntRt.offsetMin = new Vector2(16f, 16f);
            ntRt.offsetMax = new Vector2(-16f, -68f);

            scrollContent = WP4UI.MakeScrollArea(contentArea, WP4UI.SocialBg, 8, 16);

            // Pop-ups float above the feed
            popupLayer = WP4UI.MakeEmpty(window, "PopupLayer");
            WP4UI.Fill(popupLayer);
        }

        // ------------------------------------------------------------------ Vito's pop-ups

        private void UpdatePopups()
        {
            if (!popupsEnabled || popupsPaused || mode != AppMode.Investigate || popupLayer == null) return;
            popupTimer -= Time.deltaTime;
            if (popupTimer > 0f) return;
            popupTimer = popupInterval;
            SpawnPopup();
        }

        private void SpawnPopup()
        {
            PopupDef def = Popups[popupCursor % Popups.Length];
            int slot = popupCursor % 3;
            popupCursor++;

            RectTransform card = WP4UI.MakePanel(popupLayer, "Popup", new Color(1f, 1f, 1f, 0.98f));
            card.anchorMin = card.anchorMax = new Vector2(1f, 0f);
            card.pivot = new Vector2(1f, 0f);
            card.sizeDelta = new Vector2(330f, 150f);
            card.anchoredPosition = new Vector2(-290f - slot * 26f, 20f + slot * 70f);
            card.gameObject.AddComponent<Outline>().effectColor = new Color(0.231f, 0.122f, 0.341f, 0.85f);

            Text t = WP4UI.MakeText(card, $"<b>{def.Title}</b>\n{def.Body}", 14, WP4UI.SocialInk);
            RectTransform tr = t.rectTransform;
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = new Vector2(14f, 52f);
            tr.offsetMax = new Vector2(-40f, -10f);

            GameObject cardGo = card.gameObject;
            Button x = WP4UI.MakeButton(card, "x", WP4UI.PaperCard, WP4UI.SocialInk, () =>
            {
                // Correct reaction: close it without clicking the offer
                WP4Audio.Play("ui_click", 0.4f);
                cardGo.SetActive(false);
                Destroy(cardGo);
                openPopups = Mathf.Max(0, openPopups - 1);
            }, 26f);
            RectTransform xr = x.GetComponent<RectTransform>();
            xr.anchorMin = xr.anchorMax = new Vector2(1f, 1f);
            xr.pivot = new Vector2(1f, 1f);
            xr.sizeDelta = new Vector2(26f, 26f);
            xr.anchoredPosition = new Vector2(-8f, -8f);

            string reason = def.TrapReason;
            Button trap = WP4UI.MakeButton(card, def.TrapLabel, SocialPlum, Color.white, () =>
            {
                cardGo.SetActive(false);
                Destroy(cardGo);
                openPopups = Mathf.Max(0, openPopups - 1);
                onTrapClicked?.Invoke(reason);
            }, 34f);
            RectTransform trr = trap.GetComponent<RectTransform>();
            trr.anchorMin = new Vector2(0f, 0f);
            trr.anchorMax = new Vector2(1f, 0f);
            trr.pivot = new Vector2(0.5f, 0f);
            trr.offsetMin = new Vector2(14f, 12f);
            trr.offsetMax = new Vector2(-14f, 46f);

            openPopups++;
            WP4Audio.Play("ui_click", 0.6f);
            if (openPopups >= MaxOpenPopups)
            {
                ClearPopups();
                onPopupOverflow?.Invoke();
            }
        }

        private void ResetScroll()
        {
            WP4UI.Clear(scrollContent);
            scrollContent.anchoredPosition = Vector2.zero;
            videoViewsText = null;
            reelCaption = null;
            reelLogo = null;
            reelPlaying = false;
            videoPlayer = null;   // destroyed with the frame
            videoImage = null;
            posterPending = false;
        }

        // ------------------------------------------------------------------ investigation notes

        private void RefreshNotes()
        {
            if (notesText == null) return;
            // How much the notes say depends on the player's level (Day 0 interview + daily grades):
            // Guided = step by step, Balanced = a direction, Independent = only the question.
            PersonalizationManager pm = PersonalizationManager.Instance;
            bool guided = pm != null && pm.IsGuidedMode(DhliDomain.Reliability);
            bool independent = pm != null && !guided && pm.Tier == PersonalizationManager.DifficultyTier.Independent;
            bool promo = EvidenceManager.Instance != null && EvidenceManager.Instance.HasEvidence("promo_agreement");
            bool hospital = EvidenceManager.Instance != null && EvidenceManager.Instance.HasEvidence("hospital_claim");

            string title = "<size=11><b><color=#631F2C>ACTIVE CHECKLIST</color></b></size>\n\n";
            string body;
            string hint = "";

            if (mode == AppMode.SecondLook && independent)
            {
                body = "<i>Something in this video claims an official approval.</i>\n\n" +
                       Task(hospital, "Find it and collect it as evidence");
            }
            else if (mode == AppMode.SecondLook && !guided)
            {
                body = Task(watchedReel, "Watch the video again, closely") +
                       Task(hospital, "Collect what you spot");
                if (!hospital && watchedReel) hint = "Watch every part of the frame, not just Giulia.";
            }
            else if (mode == AppMode.Investigate && independent)
            {
                body = "<i>\"Not sponsored, just my story!\"  Is that true?</i>\n\n" +
                       Task(promo, "Find evidence of who paid for the video");
            }
            else if (mode == AppMode.Investigate && !guided)
            {
                body = Task(watchedReel, "Watch the viral video") +
                       Task(promo, "Find out who is behind it");
                if (watchedReel && !promo) hint = "Who is @giulia.glows, and what did she post before this video?";
            }
            else if (mode == AppMode.SecondLook)
            {
                body = Task(watchedReel, "Play the viral video again") +
                       Task(hospital, "Spot what appears in the corner and click it") +
                       Task(hospital, "Collect it as evidence");
                if (!hospital) hint = "It only shows up for a few seconds in the middle of the video.";
            }
            else if (mode == AppMode.Investigate)
            {
                body = Task(watchedReel, "Watch the viral video") +
                       Task(openedProfile, "Open the creator's profile") +
                       Task(oldPostExpanded, "Scroll back to her older posts") +
                       Task(promo, "Find out who paid for the video");
                if (!watchedReel) hint = "Press PLAY on the video.";
                else if (!openedProfile) hint = "Who is @giulia.glows? Open her profile under the video.";
                else if (!oldPostExpanded) hint = "Scroll down. An older post about working with a \"health-tech team\" is cut off: press \"see more\".";
                else if (!promo) hint = "The full caption has a campaign link. Open it.";
                else hint = "Done here. Call Sofia back with your evidence.";
            }
            else
            {
                body = "Nothing to collect here right now.";
            }

            // Guided players always see the hint; others only once they are past the first step
            bool showHint = !string.IsNullOrEmpty(hint) && !independent && (guided || mode == AppMode.SecondLook || watchedReel);
            notesText.text = title + body + (showHint ? $"\n<color=#7D2629><b>Next:</b> {hint}</color>" : "") +
                             "\n\n<size=12><i>Close the pop-ups with x. Never click their offers!</i></size>";
        }

        private static string Task(bool done, string text)
        {
            return done ? $"<color=#2B5E4C>[x]  <i>{text}</i></color>\n" : $"[  ]  {text}\n";
        }

        // ------------------------------------------------------------------ the reel

        private void UpdateReel()
        {
            if (usingVideo)
            {
                UpdateVideoReel();
                return;
            }
            if (!reelPlaying || reelCaption == null) return;

            reelTime += Time.deltaTime;
            float total = ReelStepSeconds * ReelCaptions.Length;
            if (reelTime >= total)
            {
                // End of the reel: back to the first frame with the PLAY button
                reelPlaying = false;
                reelTime = 0f;
                SetReelFrame(0);
                reelProgress.anchorMax = new Vector2(0f, 1f);
                reelPlayOverlay.SetActive(true);
                return;
            }

            SetReelFrame(Mathf.Min((int)(reelTime / ReelStepSeconds), ReelCaptions.Length - 1));
            reelProgress.anchorMax = new Vector2(reelTime / total, 1f);
        }

        private void SetReelFrame(int index)
        {
            reelCaption.text = ReelCaptions[index];
            reelBackground.color = ReelColors[index % ReelColors.Length];
            // Second look: the hospital logo appears only in frames 3 and 4 (index 2 and 3). Click it while it's there!
            if (reelLogo != null) reelLogo.SetActive(index == 2 || index == 3); // pause on it to read it calmly
        }

        private void StartReel()
        {
            WP4Audio.Play("ui_click", 0.5f);
            if (usingVideo)
            {
                if (videoPlayer == null) return;
                posterPending = false;
                videoPlayer.sendFrameReadyEvents = false;
                videoPlayer.Play();
            }
            reelPlaying = true;
            reelPlayOverlay.SetActive(false);
            watchedReel = true;
            RefreshNotes();
        }

        private void PauseReel()
        {
            if (!reelPlaying) return;
            reelPlaying = false;
            if (usingVideo && videoPlayer != null) videoPlayer.Pause();
            reelPlayOverlay.SetActive(true);
        }

        // ------------------------------------------------------------------ the video reel

        /// <summary>RawImage + VideoPlayer filling the frame (16:9, letterboxed). Placed first so the labels draw on top.</summary>
        private void BuildVideoSurface(RectTransform frame, VideoClip clip)
        {
            reelBackground.color = new Color(0.08f, 0.06f, 0.10f, 1f);

            GameObject go = new GameObject("ReelVideo", typeof(RectTransform));
            go.transform.SetParent(frame, false);
            go.transform.SetAsFirstSibling();
            videoImage = go.AddComponent<RawImage>();
            videoImage.raycastTarget = false;
            WP4UI.Fill(videoImage.rectTransform);
            AspectRatioFitter fit = go.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = clip.height > 0 ? clip.width / (float)clip.height : 16f / 9f;

            if (videoTexture == null)
            {
                videoTexture = new RenderTexture((int)Mathf.Max(16, clip.width), (int)Mathf.Max(16, clip.height), 0);
                videoTexture.Create();
            }
            videoImage.texture = videoTexture;

            videoPlayer = go.AddComponent<VideoPlayer>();
            videoPlayer.playOnAwake = false;
            videoPlayer.isLooping = false;
            videoPlayer.source = VideoSource.VideoClip;
            videoPlayer.clip = clip;
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            videoPlayer.targetTexture = videoTexture;
            videoPlayer.audioOutputMode = VideoAudioOutputMode.None;
            videoPlayer.skipOnDrop = true;
            videoPlayer.loopPointReached += OnVideoFinished;
            videoPlayer.frameReady += OnVideoFrameReady;
            videoPlayer.prepareCompleted += OnVideoPrepared;
            videoPlayer.Prepare();
        }

        private void OnVideoPrepared(VideoPlayer vp)
        {
            if (reelPlaying || vp != videoPlayer) return;
            // Poster: play until the first frame is decoded, then pause on it
            posterPending = true;
            vp.sendFrameReadyEvents = true;
            vp.Play();
        }

        private void OnVideoFrameReady(VideoPlayer vp, long frameIndex)
        {
            if (vp != videoPlayer) return;
            if (scrubPending)
            {
                // A jump on the bar while paused: show that frame, then stay paused there.
                scrubPending = false;
                vp.sendFrameReadyEvents = false;
                if (!reelPlaying) vp.Pause();
                return;
            }
            if (!posterPending) return;
            posterPending = false;
            vp.sendFrameReadyEvents = false;
            if (!reelPlaying)
            {
                vp.Pause();
                vp.time = 0;
            }
        }

        private void OnVideoFinished(VideoPlayer vp)
        {
            if (vp != videoPlayer) return;
            reelPlaying = false;
            vp.Pause();
            vp.time = 0;
            if (reelProgress != null) reelProgress.anchorMax = new Vector2(0f, 1f);
            if (reelPlayOverlay != null) reelPlayOverlay.SetActive(true);
            if (reelLogo != null) reelLogo.SetActive(false);
        }

        private Text reelTimeText;

        /// <summary>Length of the reel in seconds (video clip or caption reel).</summary>
        private float ReelLength()
        {
            if (usingVideo) return videoPlayer != null && videoPlayer.length > 0.1 ? (float)videoPlayer.length : 18f;
            return ReelStepSeconds * ReelCaptions.Length;
        }

        /// <summary>Current position of the reel in seconds.</summary>
        private float ReelPosition()
        {
            if (usingVideo) return videoPlayer != null ? (float)videoPlayer.time : 0f;
            return reelTime;
        }

        /// <summary>Back or forward by a few seconds (the ◀◀ / ▶▶ buttons under the video).</summary>
        private void SeekRelative(float seconds)
        {
            WP4Audio.Play("ui_click", 0.4f);
            float length = Mathf.Max(0.1f, ReelLength());
            SeekReel(Mathf.Clamp01((ReelPosition() + seconds) / length));
        }

        private void TogglePlayPause()
        {
            if (reelPlaying) PauseReel();
            else StartReel();
        }

        private static string FormatTime(float seconds)
        {
            int s = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return $"{s / 60}:{s % 60:00}";
        }

        private void LateUpdate()
        {
            if (reelTimeText != null && reelTimeText.gameObject.activeInHierarchy)
                reelTimeText.text = $"{FormatTime(ReelPosition())} / {FormatTime(ReelLength())}";
        }

        /// <summary>
        /// Jumps to a point of the reel (0 = start, 1 = end) from the progress bar. Works while playing or paused,
        /// so a missed moment (like the hospital badge) can be found again without waiting for the end.
        /// </summary>
        private void SeekReel(float t01)
        {
            t01 = Mathf.Clamp01(t01);
            if (usingVideo)
            {
                if (videoPlayer == null || !videoPlayer.isPrepared) return;
                double length = videoPlayer.length > 0.1 ? videoPlayer.length : 18.0;
                posterPending = false;
                videoPlayer.time = Mathf.Min((float)(t01 * length), (float)length - 0.1f);
                if (!reelPlaying)
                {
                    // A paused VideoPlayer does not redraw after a jump: play one frame, then pause on it.
                    scrubPending = true;
                    videoPlayer.sendFrameReadyEvents = true;
                    videoPlayer.Play();
                }
            }
            else if (reelCaption != null)
            {
                float total = ReelStepSeconds * ReelCaptions.Length;
                reelTime = Mathf.Min(t01 * total, total - 0.01f);
                SetReelFrame(Mathf.Min((int)(reelTime / ReelStepSeconds), ReelCaptions.Length - 1));
            }
            if (reelProgress != null) reelProgress.anchorMax = new Vector2(t01, 1f);
        }

        private void UpdateVideoReel()
        {
            if (videoPlayer == null || !videoPlayer.isPrepared) return;
            double length = videoPlayer.length > 0.1 ? videoPlayer.length : 18.0;
            double time = videoPlayer.time;
            if (reelPlaying || time > 0.05)
                reelProgress.anchorMax = new Vector2(Mathf.Clamp01((float)(time / length)), 1f);
            // Second look: the badge can only be clicked while it is on screen (playing or paused on it)
            if (reelLogo != null)
                reelLogo.SetActive(!posterPending && time >= LogoStartSeconds && time < LogoEndSeconds);
        }

        /// <summary>Invisible button exactly on the badge in the video. It glows faintly on hover.</summary>
        private void BuildVideoLogoButton()
        {
            if (videoImage == null) return;
            GameObject go = new GameObject("HospitalLogoHotspot", typeof(RectTransform));
            go.transform.SetParent(videoImage.transform, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = LogoAnchorMin;
            rt.anchorMax = LogoAnchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image img = go.AddComponent<Image>();
            img.color = new Color(1f, 0.92f, 0.35f, 1f);
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.normalColor = new Color(1f, 1f, 1f, 0f);
            cb.highlightedColor = new Color(1f, 1f, 1f, 0.35f);
            cb.pressedColor = new Color(1f, 1f, 1f, 0.55f);
            cb.selectedColor = new Color(1f, 1f, 1f, 0f);
            cb.fadeDuration = 0.05f;
            btn.colors = cb;
            btn.onClick.AddListener(() =>
            {
                if (reelPlaying) PauseReel();
                ShowHospitalDetail();
            });
            reelLogo = go;
            reelLogo.SetActive(false);
        }

        /// <summary>Builds the reel player inside the video frame (video clip, or the caption reel as fallback).</summary>
        private void BuildReel(RectTransform frame, VideoClip clip)
        {
            reelBackground = frame.GetComponent<Image>();
            reelBackground.color = ReelColors[0];
            reelTime = 0f;
            reelPlaying = false;

            // Clicking the playing video pauses it
            Button pause = frame.gameObject.AddComponent<Button>();
            pause.transition = Selectable.Transition.None;
            pause.onClick.AddListener(PauseReel);

            if (usingVideo) BuildVideoSurface(frame, clip);

            Text creator = WP4UI.MakeText(frame, "<b>@giulia.glows</b>   ·   Reel", 13, new Color(1f, 1f, 1f, 0.85f));
            RectTransform cr = creator.rectTransform;
            cr.anchorMin = new Vector2(0f, 1f);
            cr.anchorMax = new Vector2(1f, 1f);
            cr.pivot = new Vector2(0f, 1f);
            cr.offsetMin = new Vector2(14f, -34f);
            cr.offsetMax = new Vector2(-280f, -10f);

            if (!usingVideo)
            {
                reelCaption = WP4UI.MakeText(frame, ReelCaptions[0], 28, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                WP4UI.Fill(reelCaption.rectTransform, 40f);
                Shadow shadow = reelCaption.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
                shadow.effectDistance = new Vector2(2f, -2f);
            }

            RectTransform track = WP4UI.MakePanel(frame, "ProgressTrack", new Color(1f, 1f, 1f, 0.25f), false);
            WP4UI.BottomBand(track, 8f, 10f);
            track.offsetMin = new Vector2(14f, track.offsetMin.y);
            track.offsetMax = new Vector2(-14f, track.offsetMax.y);
            reelProgress = WP4UI.MakePanel(track, "ProgressFill", Color.white, false);
            reelProgress.anchorMin = new Vector2(0f, 0f);
            reelProgress.anchorMax = new Vector2(0f, 1f);
            reelProgress.offsetMin = Vector2.zero;
            reelProgress.offsetMax = Vector2.zero;

            // Knob at the end of the progress line, so the bar reads as something you can drag.
            RectTransform knob = WP4UI.MakePanel(reelProgress, "ScrubKnob", Color.white, false);
            knob.anchorMin = knob.anchorMax = new Vector2(1f, 0.5f);
            knob.pivot = new Vector2(0.5f, 0.5f);
            knob.sizeDelta = new Vector2(14f, 14f);
            knob.anchoredPosition = Vector2.zero;

            // Click or drag along the bar to go back or forward in the video (a taller, invisible hit area over it).
            RectTransform hit = WP4UI.MakePanel(frame, "ScrubHitArea", new Color(1f, 1f, 1f, 0f), true);
            WP4UI.BottomBand(hit, 28f, 0f);
            hit.offsetMin = new Vector2(14f, hit.offsetMin.y);
            hit.offsetMax = new Vector2(-14f, hit.offsetMax.y);
            ReelScrubBar scrub = hit.gameObject.AddComponent<ReelScrubBar>();
            scrub.OnScrub = SeekReel;

            if (usingVideo)
            {
                // A small centred PLAY button, so the poster frame stays visible and the corners stay clickable
                Button play = WP4UI.MakeButton(frame, "►  PLAY", new Color(0f, 0f, 0f, 0.62f), Color.white, StartReel, 54f, 22);
                WP4UI.Center(play.GetComponent<RectTransform>(), new Vector2(180f, 54f));
                reelPlayOverlay = play.gameObject;
            }
            else
            {
                Button play = WP4UI.MakeButton(frame, "PLAY", new Color(0f, 0f, 0f, 0.45f), Color.white, StartReel, 250f, 44);
                WP4UI.Fill(play.GetComponent<RectTransform>());
                reelPlayOverlay = play.gameObject;
            }
        }

        private Text AddText(Transform parent, string text, int size, Color color, float height = -1f)
        {
            Text t = WP4UI.MakeText(parent, text, size, color);
            if (height > 0f) WP4UI.SetLayout(t.gameObject, height);
            return t;
        }

        private RectTransform AddRow(Transform parent, float height, bool forceExpandWidth = true)
        {
            RectTransform row = WP4UI.MakeEmpty(parent, "Row");
            HorizontalLayoutGroup h = WP4UI.AddHorizontal(row.gameObject, 10);
            h.childForceExpandWidth = forceExpandWidth;
            WP4UI.SetLayout(row.gameObject, height);
            return row;
        }

        // ------------------------------------------------------------------ views

        private void ShowVideo()
        {
            ResetScroll();

            if (mode == AppMode.SecondLook)
            {
                AddText(scrollContent, "<i>Second look: play the video again and watch every corner. Something appears for just a moment. Click it!</i>",
                        14, WP4UI.AccentOchre, 22f);
            }

            // Video frame: balanced height so title, caption and action buttons never clip at bottom
            VideoClip clip = Resources.Load<VideoClip>(mode == AppMode.SecondLook ? SecondLookClipPath : ReelClipPath);
            usingVideo = clip != null;
            RectTransform frame = WP4UI.MakePanel(scrollContent, "VideoFrame", ReelColors[0]);
            WP4UI.SetLayout(frame.gameObject, usingVideo ? 305f : 225f);
            BuildReel(frame, clip);

            if (mode == AppMode.SecondLook && usingVideo)
            {
                BuildVideoLogoButton();
            }
            else if (mode == AppMode.SecondLook)
            {
                // The hospital logo in the corner of the frame (only noticed on the second look)
                Button logo = WP4UI.MakeButton(frame, "[+]  San Rocco Hospital  ·  ENDORSED", new Color(1f, 1f, 1f, 0.92f),
                                               new Color(0.10f, 0.35f, 0.55f, 1f), ShowHospitalDetail, 30f, 12);
                RectTransform lr = logo.GetComponent<RectTransform>();
                lr.anchorMin = lr.anchorMax = new Vector2(1f, 1f);
                lr.pivot = new Vector2(1f, 1f);
                lr.sizeDelta = new Vector2(250f, 30f);
                lr.anchoredPosition = new Vector2(-10f, -10f);
                reelLogo = logo.gameObject;
                reelLogo.SetActive(false);
            }

            // Player controls under the video: back 5 s, play/pause, forward 5 s, and the time.
            // (The progress bar on the video can also be clicked or dragged.)
            RectTransform controls = AddRow(scrollContent, 34f);
            WP4UI.MakeButton(controls, "◀◀  5 s", WP4UI.PaperCard, WP4UI.SocialInk, () => SeekRelative(-5f), 34f);
            WP4UI.MakeButton(controls, "►  /  ❚❚", SocialPlum, Color.white, TogglePlayPause, 34f);
            WP4UI.MakeButton(controls, "5 s  ▶▶", WP4UI.PaperCard, WP4UI.SocialInk, () => SeekRelative(5f), 34f);
            reelTimeText = WP4UI.MakeText(controls, "0:00 / 0:00", 13, WP4UI.SocialMuted, TextAnchor.MiddleCenter);

            AddText(scrollContent, $"<b>{VideoTitle}</b>", 19, WP4UI.SocialInk, 26f);
            AddText(scrollContent, $"{Handle}  ·  1.8M followers  ·  posted today", 13, WP4UI.SocialMuted, 18f);
            videoViewsText = AddText(scrollContent, "", 13, SocialPlum, 18f);

            RectTransform desc = WP4UI.MakeCard(scrollContent, WP4UI.SocialCard, 4, 12);
            desc.gameObject.AddComponent<Outline>().effectColor = new Color(0.86f, 0.83f, 0.90f, 1f);
            AddText(desc, "Doctors told me I was fine. VitaPulse told me to get checked. Not sponsored, just my story! " +
                          "Download link in bio. #health #wellness #lifesaver", 14, WP4UI.SocialInk);

            Sprite rounded = Case01IconLibrary.CrispCardSprite;
            RectTransform row = AddRow(scrollContent, 38f);
            Button profBtn = WP4UI.MakeButton(row, $"Open {Handle} profile", SocialPlum, Color.white, ShowProfile, 38f);
            Button shareBtn = WP4UI.MakeButton(row, "Share", WP4UI.PaperCard, WP4UI.SocialInk, ShareUncheckedVideo, 38f);
            if (rounded != null)
            {
                Image pi = profBtn.GetComponent<Image>(); pi.sprite = rounded; pi.type = Image.Type.Sliced;
                Image si = shareBtn.GetComponent<Image>(); si.sprite = rounded; si.type = Image.Type.Sliced;
            }
            profBtn.GetComponentInChildren<Text>().fontStyle = FontStyle.Bold;
            profBtn.gameObject.AddComponent<UIHoverFX>().Configure(1.02f);
            shareBtn.gameObject.AddComponent<UIHoverFX>().Configure(1.02f);

            AddText(scrollContent, "<b>Top comments</b>", 15, WP4UI.SocialInk, 22f);
            AddComment("@marta_runs", "OMG downloading right now");
            AddComment("@luca.b", "my aunt says doctors hate this app lol");
            AddComment("@fitwithfede", "1M+ views can't be wrong!!");
        }

        /// <summary>
        /// Sharing the reel before checking it is a real mistake: the player spreads a claim nobody has verified.
        /// The first share costs Rumor and a mistake (it counts in Sofia's grade) and lowers Reliability.
        /// </summary>
        private void ShareUncheckedVideo()
        {
            if (sharedUnchecked)
            {
                Toast("You already shared it once. Check first, share later.");
                return;
            }
            sharedUnchecked = true;
            WP4Audio.Play("wrong_buzz", 0.6f);
            PersonalizationManager.Instance?.RecordMistake(DhliDomain.Reliability, 6);
            SofiaShift shift = SofiaShift.Instance;
            if (shift != null && shift.IsRunning)
                shift.RegisterMistake("You shared a video nobody has checked yet.", 8f);
            else
                CampaignStateManager.Instance?.AddRumor(8f, "Shared an unchecked video");
            Toast("Shared. One more person spreading a claim nobody has checked. (+8% Rumor)");
        }

        private void AddComment(string user, string text)
        {
            RectTransform c = WP4UI.MakeCard(scrollContent, WP4UI.SocialCard, 2, 10);
            AddText(c, $"<b>{user}</b>  {text}", 14, WP4UI.SocialInk);
        }

        private static readonly Color CardBorder = new Color(0.84f, 0.81f, 0.89f, 1f);
        private static readonly Color SoftPlumBg = new Color(0.93f, 0.91f, 0.96f, 1f);

        private static void StyleCard(RectTransform card, Color? border = null)
        {
            if (card == null) return;
            Sprite rounded = Case01IconLibrary.CrispCardSprite;
            Image img = card.GetComponent<Image>();
            if (img != null && rounded != null) { img.sprite = rounded; img.type = Image.Type.Sliced; }
            Outline o = card.GetComponent<Outline>() ?? card.gameObject.AddComponent<Outline>();
            o.effectColor = border ?? CardBorder;
            o.effectDistance = new Vector2(1f, -1f);
        }

        private static void StyleBtn(Button b, bool bold = false)
        {
            if (b == null) return;
            Sprite rounded = Case01IconLibrary.CrispCardSprite;
            Image img = b.GetComponent<Image>();
            if (img != null && rounded != null) { img.sprite = rounded; img.type = Image.Type.Sliced; }
            Text t = b.GetComponentInChildren<Text>();
            if (t != null && bold) t.fontStyle = FontStyle.Bold;
            if (b.GetComponent<UIHoverFX>() == null) b.gameObject.AddComponent<UIHoverFX>().Configure(1.02f);
        }

        private void ShowProfile()
        {
            ResetScroll();
            openedProfile = true;
            RefreshNotes();

            RectTransform top = AddRow(scrollContent, 34f, false);
            Button backBtn = WP4UI.MakeButton(top, "‹  Back to video", WP4UI.PaperCard, WP4UI.SocialInk, ShowVideo, 34f);
            StyleBtn(backBtn, true);
            LayoutElement backLe = backBtn.GetComponent<LayoutElement>() ?? backBtn.gameObject.AddComponent<LayoutElement>();
            backLe.minWidth = 156f; backLe.preferredWidth = 164f; backLe.flexibleWidth = 0f;

            Text urlBadge = WP4UI.MakeText(top, $"healthgram.app/{Handle}", 12, WP4UI.SocialMuted, TextAnchor.MiddleRight);
            urlBadge.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            // Real Social Profile Header Card (Crisp 60x60 Avatar + Name + Stats + Bio)
            RectTransform head = WP4UI.MakeCard(scrollContent, WP4UI.SocialCard, 8, 16);
            StyleCard(head);
            RectTransform headRow = AddRow(head, 66f, false);

            RectTransform avatar = WP4UI.MakePanel(headRow, "Avatar", SocialPlum, false);
            StyleCard(avatar, GoldAccent);
            LayoutElement avLe = avatar.gameObject.AddComponent<LayoutElement>();
            avLe.minWidth = 62f; avLe.preferredWidth = 62f; avLe.minHeight = 62f; avLe.preferredHeight = 62f; avLe.flexibleWidth = 0f;
            Text avTxt = WP4UI.MakeText(avatar, "<b>GV</b>", 20, Color.white, TextAnchor.MiddleCenter);
            WP4UI.Fill(avTxt.rectTransform);

            RectTransform infoCol = WP4UI.MakeEmpty(headRow, "ProfileInfo");
            infoCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            WP4UI.AddVertical(infoCol.gameObject, 3, 2);
            AddText(infoCol, $"<b>Giulia Vale</b>   <color=#6E667A>{Handle}</color>", 19, WP4UI.SocialInk);
            AddText(infoCol, "<b>1.8M</b> followers   ·   <b>312</b> posts   ·   <b>418</b> following", 13, WP4UI.SocialMuted);
            AddText(infoCol, "Wellness  |  real talk  |  no filters  |  not an ad account", 13, WP4UI.SocialInk);

            AddText(scrollContent, "<b>Posts</b>   <size=12><color=#6E667A>(newest first — scroll down for older posts)</color></size>",
                    15, WP4UI.SocialInk, 22f);

            AddPost("Today", $"VIDEO: {VideoTitle}", "▶  Watch Reel", ShowVideo, "1.2M views  ·  214K shares");
            AddPost("3 days ago", "My 6am smoothie routine. Spinach, mango and a lot of optimism.", null, null, "48.2K likes  ·  612 comments");
            AddPost("2 weeks ago", "Big things coming... can't tell you yet!", null, null, "63.9K likes  ·  1,405 comments");
            AddOldPartnerPost();
            AddPost("6 weeks ago", "Leg day. Send help.", null, null, "39.4K likes  ·  428 comments");
            AddPost("2 months ago", "Reading labels at the supermarket like it's a thriller novel.", null, null, "51.0K likes  ·  789 comments");
        }

        private void AddPost(string when, string caption, string buttonLabel, Action buttonAction, string stats = null)
        {
            RectTransform card = WP4UI.MakeCard(scrollContent, WP4UI.SocialCard, 6, 14);
            StyleCard(card);
            AddText(card, $"<b>{Handle}</b>   <color=#73737F>·  {when}</color>", 12, WP4UI.SocialInk);
            AddText(card, caption, 15, WP4UI.SocialInk);
            if (buttonLabel != null)
            {
                Button b = WP4UI.MakeButton(card, buttonLabel, SocialPlum, Color.white, buttonAction, 34f);
                StyleBtn(b, true);
                WP4UI.SetLayout(b.gameObject, 34f);
            }
            if (!string.IsNullOrEmpty(stats))
            {
                AddText(card, stats, 11, WP4UI.SocialMuted);
            }
        }

        /// <summary>The older post that hides "#ad" behind "see more" and links to the campaign.</summary>
        private void AddOldPartnerPost()
        {
            RectTransform card = WP4UI.MakeCard(scrollContent, WP4UI.SocialCard, 6, 14);
            StyleCard(card);
            AddText(card, $"<b>{Handle}</b>   <color=#73737F>·  5 weeks ago</color>", 12, WP4UI.SocialInk);

            if (!oldPostExpanded)
            {
                AddText(card, "So excited to start working with an amazing health-tech team! They really care about...", 15, WP4UI.SocialInk);
                Button more = WP4UI.MakeButton(card, "see more  ▾", SoftPlumBg, SocialPlum, () =>
                {
                    oldPostExpanded = true;
                    RefreshNotes();
                    WP4Audio.Play("ui_click", 0.5f);
                    ShowProfile();
                }, 32f);
                StyleBtn(more, true);
                AddText(card, "74.5K likes  ·  1,820 comments", 11, WP4UI.SocialMuted);
                return;
            }

            AddText(card, "So excited to start working with an amazing health-tech team! They really care about " +
                          "your health and about creators like me. More soon!", 15, WP4UI.SocialInk);
            AddText(card, "#wellness #health #selfcare #morningroutine #glow #techlife #motivation #VitaPulsePartner <b>#ad</b>",
                    13, SocialPlum);
            Button linkBtn = WP4UI.MakeButton(card, "Campaign link:  vitapulse.med/partners/giulia", SocialPlum, Color.white, ShowAgreement, 34f);
            StyleBtn(linkBtn, true);
            AddText(card, "74.5K likes  ·  1,820 comments", 11, WP4UI.SocialMuted);
        }

        private static readonly Color VitaGreen   = new Color(0.110f, 0.369f, 0.290f, 1f);
        private static readonly Color ContractBg  = new Color(0.984f, 0.976f, 0.957f, 1f);
        private static readonly Color MetaBoxBg   = new Color(0.953f, 0.933f, 0.890f, 1f);
        private static readonly Color NoteCardBg  = new Color(0.969f, 0.945f, 0.882f, 1f);

        private void ShowAgreement()
        {
            ResetScroll();
            RectTransform top = AddRow(scrollContent, 34f, false);
            Button backBtn = WP4UI.MakeButton(top, "‹  Back to profile", WP4UI.PaperCard, WP4UI.SocialInk, ShowProfile, 34f);
            StyleBtn(backBtn, true);
            LayoutElement backLe = backBtn.GetComponent<LayoutElement>() ?? backBtn.gameObject.AddComponent<LayoutElement>();
            backLe.minWidth = 156f; backLe.preferredWidth = 164f; backLe.flexibleWidth = 0f;

            Text urlBadge = WP4UI.MakeText(top, "https://vitapulse.med/partners/giulia", 12, WP4UI.SocialMuted, TextAnchor.MiddleRight);
            urlBadge.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            // Official Contract Document Container
            RectTransform doc = WP4UI.MakeCard(scrollContent, ContractBg, 0, 0);
            StyleCard(doc, PaperBorder);

            // VitaPulse Corporate Letterhead (Forest Green + Gold rule)
            RectTransform letterhead = WP4UI.MakePanel(doc, "Letterhead", VitaGreen, false);
            WP4UI.SetLayout(letterhead.gameObject, 64f);
            RectTransform lhGold = WP4UI.MakePanel(letterhead, "GoldRule", GoldAccent, false);
            lhGold.anchorMin = new Vector2(0f, 0f); lhGold.anchorMax = new Vector2(1f, 0f); lhGold.pivot = new Vector2(0.5f, 0f);
            lhGold.sizeDelta = new Vector2(0f, 2f); lhGold.anchoredPosition = Vector2.zero;

            Text lhLeft = WP4UI.MakeText(letterhead,
                "<size=11><color=#D8E9DF>VITAPULSE S.r.l.  ·  PARTNER PORTAL</color></size>\n<b>CREATOR PARTNERSHIP AGREEMENT</b>",
                16, Color.white, TextAnchor.MiddleLeft);
            lhLeft.lineSpacing = 1.15f;
            RectTransform lhlRt = lhLeft.rectTransform;
            lhlRt.anchorMin = Vector2.zero; lhlRt.anchorMax = new Vector2(0.72f, 1f);
            lhlRt.offsetMin = new Vector2(18f, 4f); lhlRt.offsetMax = new Vector2(-8f, -2f);

            Text lhRight = WP4UI.MakeText(letterhead,
                "REF: VP-2026-GV\nSTATUS: ACTIVE",
                11, new Color(0.91f, 0.87f, 0.76f, 1f), TextAnchor.MiddleRight, FontStyle.Bold);
            lhRight.lineSpacing = 1.2f;
            RectTransform lhrRt = lhRight.rectTransform;
            lhrRt.anchorMin = new Vector2(0.72f, 0f); lhrRt.anchorMax = Vector2.one;
            lhrRt.offsetMin = new Vector2(8f, 4f); lhrRt.offsetMax = new Vector2(-18f, -2f);

            // Inner Contract Body
            RectTransform bodyPad = WP4UI.MakeEmpty(doc, "ContractBody");
            WP4UI.AddVertical(bodyPad.gameObject, 12, 18);

            // 2-Column Metadata Grid (Partner + Term)
            RectTransform metaRow = AddRow(bodyPad, 56f);
            RectTransform partnerBox = WP4UI.MakeCard(metaRow, MetaBoxBg, 2, 10);
            StyleCard(partnerBox, PaperBorder);
            AddText(partnerBox, "<size=10><color=#631F2C><b>PARTNER / CREATOR</b></color></size>", 10, WineHeader);
            AddText(partnerBox, "<b>Giulia Vale</b>  <color=#665E54>(@giulia.glows)</color>", 14, WP4UI.InkPrimary);

            RectTransform termBox = WP4UI.MakeCard(metaRow, MetaBoxBg, 2, 10);
            StyleCard(termBox, PaperBorder);
            AddText(termBox, "<size=10><color=#631F2C><b>AGREEMENT TERM</b></color></size>", 10, WineHeader);
            AddText(termBox, "<b>3 months</b>  <color=#665E54>·  Sponsored Campaign</color>", 14, WP4UI.InkPrimary);

            // Numbered Clauses
            Text clauses = AddText(bodyPad,
                "<color=#1C5E4A><b>1. Deliverables:</b></color>  3 short videos about the creator's personal experience with VitaPulse; app link in bio.\n\n" +
                "<color=#1C5E4A><b>2. Payment:</b></color>  <b>EUR 12,000</b> flat fee, plus <b>EUR 500</b> for every 100,000 views.\n\n" +
                "<color=#1C5E4A><b>3. Messaging:</b></color>  Videos should present VitaPulse as a <i>personal story</i>.",
                14, WP4UI.InkPrimary);
            clauses.lineSpacing = 1.25f;

            // Subtle divider above signature
            RectTransform sigDiv = WP4UI.MakePanel(bodyPad, "SigDivider", PaperBorder, false);
            WP4UI.SetLayout(sigDiv.gameObject, 1.5f);

            // Official Signature Row
            RectTransform sigRow = AddRow(bodyPad, 46f);
            Text sigLeft = WP4UI.MakeText(sigRow,
                "<size=10><color=#7A6F62>AUTHORIZED REPRESENTATIVE</color></size>\n<i>Clickora Media</i>  <size=12><color=#5C5349>— Signed on behalf of <b>VitaPulse S.r.l.</b></color></size>",
                14, WP4UI.InkPrimary, TextAnchor.MiddleLeft);
            sigLeft.lineSpacing = 1.15f;
            sigLeft.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            RectTransform seal = WP4UI.MakePanel(sigRow, "Seal", new Color(0.110f, 0.369f, 0.290f, 0.12f), false);
            StyleCard(seal, new Color(0.110f, 0.369f, 0.290f, 0.55f));
            LayoutElement sealLe = seal.gameObject.AddComponent<LayoutElement>();
            sealLe.minWidth = 190f; sealLe.preferredWidth = 196f; sealLe.flexibleWidth = 0f;
            Text sealTxt = WP4UI.MakeText(seal, "<b>DIGITAL RECORD · EXECUTED</b>", 10, VitaGreen, TextAnchor.MiddleCenter);
            WP4UI.Fill(sealTxt.rectTransform, 6f);

            // Investigator Note Card
            RectTransform noteCard = WP4UI.MakeCard(scrollContent, NoteCardBg, 4, 12);
            StyleCard(noteCard, GoldAccent);
            AddText(noteCard,
                "<color=#631F2C><b>Investigator note:</b></color>  <i>A paid partnership matters when you judge how independent the video is. " +
                "It does not prove that every claim in the video is false.</i>",
                13, new Color(0.29f, 0.23f, 0.13f, 1f));

            bool collected = EvidenceManager.Instance != null && EvidenceManager.Instance.HasEvidence("promo_agreement");
            if (mode == AppMode.Investigate && !collected)
            {
                Button b = WP4UI.MakeButton(scrollContent, "✓   Collect evidence:  VitaPulse Promotional Agreement",
                                            WP4UI.AccentSage, Color.white, () =>
                                            {
                                                onPromoCollected?.Invoke();
                                                ShowAgreement();
                                                RefreshNotes();
                                            }, 42f);
                StyleBtn(b, true);
                WP4UI.SetLayout(b.gameObject, 42f);
            }
            else if (collected)
            {
                AddText(scrollContent, "<b>✓  In your evidence inventory.</b>", 14, WP4UI.AccentSage, 24f);
            }
        }

        private void ShowHospitalDetail()
        {
            ResetScroll();
            RectTransform top = AddRow(scrollContent, 34f, false);
            Button backBtn = WP4UI.MakeButton(top, "‹  Back to video", WP4UI.PaperCard, WP4UI.SocialInk, ShowVideo, 34f);
            StyleBtn(backBtn, true);
            LayoutElement backLe = backBtn.GetComponent<LayoutElement>() ?? backBtn.gameObject.AddComponent<LayoutElement>();
            backLe.minWidth = 156f; backLe.preferredWidth = 164f; backLe.flexibleWidth = 0f;

            Text metaRight = WP4UI.MakeText(top, "FRAME CAPTURE  ·  00:07.2 / 00:18.0", 12, WP4UI.SocialMuted, TextAnchor.MiddleRight);
            metaRight.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            // Forensic Frame Capture Container (Option A)
            RectTransform zoom = WP4UI.MakeCard(scrollContent, WP4UI.SocialBg, 0, 0);
            StyleCard(zoom, CardBorder);

            // Dark Slate Forensic Header + Gold Rule
            RectTransform fHdr = WP4UI.MakePanel(zoom, "ForensicHeader", new Color(0.10f, 0.13f, 0.19f, 1f), false);
            WP4UI.SetLayout(fHdr.gameObject, 42f);
            RectTransform fGold = WP4UI.MakePanel(fHdr, "GoldRule", GoldAccent, false);
            fGold.anchorMin = new Vector2(0f, 0f); fGold.anchorMax = new Vector2(1f, 0f); fGold.pivot = new Vector2(0.5f, 0f);
            fGold.sizeDelta = new Vector2(0f, 2f); fGold.anchoredPosition = Vector2.zero;
            Text fhTxt = WP4UI.MakeText(fHdr,
                "<color=#E6C77E><b>FRAME ZOOM  ·  TOP-RIGHT CORNER</b></color>    <size=11><color=#94A3B8>2.0s overlaid graphic</color></size>",
                13, Color.white, TextAnchor.MiddleLeft);
            WP4UI.Fill(fhTxt.rectTransform, 14f);

            // Zoomed Dark Video Crop with Red Target Frame around the Hospital Badge
            RectTransform crop = WP4UI.MakePanel(zoom, "VideoCrop", new Color(0.07f, 0.08f, 0.11f, 1f), false);
            WP4UI.SetLayout(crop.gameObject, 156f);

            RectTransform targetBox = WP4UI.MakePanel(crop, "TargetBox", new Color(0.11f, 0.14f, 0.19f, 0.92f), false);
            StyleCard(targetBox, new Color(0.85f, 0.32f, 0.31f, 1f));
            targetBox.anchorMin = targetBox.anchorMax = new Vector2(0.5f, 0.56f);
            targetBox.pivot = new Vector2(0.5f, 0.5f);
            targetBox.sizeDelta = new Vector2(390f, 66f);
            targetBox.anchoredPosition = Vector2.zero;

            RectTransform badge = WP4UI.MakePanel(targetBox, "HospitalBadge", Color.white, false);
            StyleCard(badge, new Color(0.10f, 0.27f, 0.40f, 0.35f));
            WP4UI.Fill(badge, 12f);
            Text badgeTxt = WP4UI.MakeText(badge,
                "<color=#1A4566><b>[+]   San Rocco Hospital  ·  ENDORSED</b></color>",
                16, new Color(0.10f, 0.27f, 0.40f, 1f), TextAnchor.MiddleCenter);
            WP4UI.Fill(badgeTxt.rectTransform, 8f);

            Text cropSub = WP4UI.MakeText(crop, "VISIBLE FOR 2.0s  ·  UNVERIFIED OVERLAY GRAPHIC", 11, new Color(0.58f, 0.64f, 0.72f, 1f), TextAnchor.LowerCenter);
            RectTransform csRt = cropSub.rectTransform;
            csRt.anchorMin = Vector2.zero; csRt.anchorMax = Vector2.one;
            csRt.offsetMin = new Vector2(10f, 12f); csRt.offsetMax = new Vector2(-10f, -10f);

            // 3 Side-by-Side Verification Fact Boxes
            RectTransform factsPad = WP4UI.MakeEmpty(zoom, "FactsPad");
            WP4UI.AddVertical(factsPad.gameObject, 10, 14);
            RectTransform factsRow = AddRow(factsPad, 58f, true);
            AddFactBox(factsRow, "OFFICIAL LINK", "None");
            AddFactBox(factsRow, "HOSPITAL STATEMENT", "Missing");
            AddFactBox(factsRow, "DATE / CAPTION REF", "Not mentioned");

            // Investigator Note Card
            RectTransform noteCard = WP4UI.MakeCard(scrollContent, NoteCardBg, 4, 12);
            StyleCard(noteCard, GoldAccent);
            AddText(noteCard,
                "<color=#631F2C><b>Investigator note:</b></color>  <i>A logo and the word \"endorsed\" are not proof that the hospital was involved. " +
                "The claim has to be checked against official sources.</i>",
                13, new Color(0.29f, 0.23f, 0.13f, 1f));

            bool collected = EvidenceManager.Instance != null && EvidenceManager.Instance.HasEvidence("hospital_claim");
            if (mode == AppMode.SecondLook && !collected)
            {
                Button b = WP4UI.MakeButton(scrollContent, "✓   Collect evidence:  Viral Video - Hospital Endorsement Claim",
                                            WP4UI.AccentSage, Color.white, () =>
                                            {
                                                onHospitalCollected?.Invoke();
                                                ShowHospitalDetail();
                                                RefreshNotes();
                                            }, 42f);
                StyleBtn(b, true);
                WP4UI.SetLayout(b.gameObject, 42f);
            }
            else if (collected)
            {
                AddText(scrollContent, "<b>✓  In your evidence inventory.</b>", 14, WP4UI.AccentSage, 24f);
            }
        }

        private void AddFactBox(RectTransform parent, string label, string value)
        {
            RectTransform box = WP4UI.MakeCard(parent, Color.white, 2, 8);
            StyleCard(box, CardBorder);
            AddText(box, $"<size=10><color=#6E667A><b>{label}</b></color></size>", 10, WP4UI.SocialMuted).alignment = TextAnchor.MiddleCenter;
            AddText(box, $"<b>{value}</b>", 14, WineHeader).alignment = TextAnchor.MiddleCenter;
        }

        private void Toast(string message)
        {
            AddText(scrollContent, $"<i>{message}</i>", 13, WP4UI.AccentOchre, 20f);
        }
    }
}
