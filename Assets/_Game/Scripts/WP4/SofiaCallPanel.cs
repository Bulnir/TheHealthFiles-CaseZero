using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles.WP4
{
    /// <summary>
    /// WP4: phone-call window for Sofia's case (portrait, typewriter text, answer/evidence buttons).
    /// Uses the shared EvidenceManager inventory for "Present evidence", the shared DialogueManager lines
    /// and the shared SoundManager voice blips, so no case-specific inventory is duplicated.
    /// </summary>
    public class SofiaCallPanel : MonoBehaviour
    {
        private RectTransform window;
        private RawImage portraitImage;
        private GameObject portraitFrame;
        public const string PhoneHeader = "<b>INCOMING CALL</b>  ·  Office line 2";
        public const string DeskHeader = "<b>AT YOUR DESK</b>  ·  Room 504";

        private Text headerText;
        private Text speakerText;
        private Text bodyText;
        private Text feedbackText;
        private RectTransform choicesContent;
        private GameObject patienceRoot;
        private RectTransform patienceFill;
        private Image patienceFillImage;

        private Coroutine typing;
        private string fullBody = "";
        private string voiceKey = "";

        public bool IsOpen => gameObject.activeSelf;

        /// <summary>True while the typewriter is still writing the current line.</summary>
        public bool IsTyping => typing != null;

        /// <summary>Builds the window inside the given parent (the WP4 canvas). Starts hidden.</summary>
        public static SofiaCallPanel Create(Transform canvasRoot)
        {
            RectTransform dim = WP4UI.MakePanel(canvasRoot, "SofiaCallPanel", new Color(0f, 0f, 0f, 0.55f));
            WP4UI.Fill(dim);
            SofiaCallPanel panel = dim.gameObject.AddComponent<SofiaCallPanel>();
            panel.Build(dim);
            dim.gameObject.SetActive(false);
            return panel;
        }

        /// <summary>Header band text: PhoneHeader for calls, DeskHeader when the person is in the office.</summary>
        public void SetHeader(string text)
        {
            if (headerText != null) headerText.text = text;
        }

        private void Build(RectTransform root)
        {
            window = WP4UI.MakePanel(root, "Window", WP4UI.PaperBase);
            WP4UI.Center(window, new Vector2(820f, 580f));

            // Header band
            RectTransform header = WP4UI.MakePanel(window, "Header", WP4UI.AccentBurgundy, false);
            WP4UI.TopBand(header, 40f);
            headerText = WP4UI.MakeText(header, PhoneHeader, 15, WP4UI.PaperWhite, TextAnchor.MiddleLeft);
            WP4UI.Fill(headerText.rectTransform, 12f);

            // Patience bar (timed interrogation): hidden unless ShowPatience(true)
            RectTransform pr = WP4UI.MakeEmpty(header, "Patience");
            pr.anchorMin = new Vector2(1f, 0f);
            pr.anchorMax = new Vector2(1f, 1f);
            pr.pivot = new Vector2(1f, 0.5f);
            pr.sizeDelta = new Vector2(330f, 0f);
            pr.anchoredPosition = new Vector2(-12f, 0f);
            patienceRoot = pr.gameObject;
            Text pl = WP4UI.MakeText(pr, "<b>PATIENCE</b>", 13, WP4UI.PaperWhite, TextAnchor.MiddleLeft);
            pl.rectTransform.anchorMin = new Vector2(0f, 0f);
            pl.rectTransform.anchorMax = new Vector2(0f, 1f);
            pl.rectTransform.pivot = new Vector2(0f, 0.5f);
            pl.rectTransform.sizeDelta = new Vector2(90f, 0f);
            pl.rectTransform.anchoredPosition = Vector2.zero;
            RectTransform track = WP4UI.MakePanel(pr, "Track", new Color(0f, 0f, 0f, 0.35f), false);
            track.anchorMin = new Vector2(0f, 0.5f);
            track.anchorMax = new Vector2(1f, 0.5f);
            track.offsetMin = new Vector2(92f, -8f);
            track.offsetMax = new Vector2(0f, 8f);
            patienceFill = WP4UI.MakePanel(track, "Fill", WP4UI.SwitchOn, false);
            patienceFill.anchorMin = Vector2.zero;
            patienceFill.anchorMax = Vector2.one;
            patienceFill.offsetMin = patienceFill.offsetMax = Vector2.zero;
            patienceFillImage = patienceFill.GetComponent<Image>();
            patienceRoot.SetActive(false);

            // Portrait (left)
            RectTransform frame = WP4UI.MakePanel(window, "PortraitFrame", WP4UI.PaperCard, false);
            frame.anchorMin = frame.anchorMax = new Vector2(0f, 1f);
            frame.pivot = new Vector2(0f, 1f);
            frame.sizeDelta = new Vector2(150f, 150f);
            frame.anchoredPosition = new Vector2(20f, -60f);
            portraitFrame = frame.gameObject;
            GameObject imgGo = new GameObject("Portrait", typeof(RectTransform));
            imgGo.transform.SetParent(frame, false);
            portraitImage = imgGo.AddComponent<RawImage>();
            portraitImage.raycastTarget = false;
            WP4UI.Fill(imgGo.GetComponent<RectTransform>(), 6f);

            // Speaker name
            speakerText = WP4UI.MakeText(window, "", 20, WP4UI.InkPrimary, TextAnchor.UpperLeft, FontStyle.Bold);
            RectTransform sp = speakerText.rectTransform;
            sp.anchorMin = new Vector2(0f, 1f);
            sp.anchorMax = new Vector2(1f, 1f);
            sp.pivot = new Vector2(0f, 1f);
            sp.offsetMin = new Vector2(190f, -92f);
            sp.offsetMax = new Vector2(-20f, -58f);

            // Spoken text (click to skip the typewriter)
            RectTransform bodyBox = WP4UI.MakePanel(window, "BodyBox", WP4UI.PaperWhite);
            bodyBox.anchorMin = new Vector2(0f, 1f);
            bodyBox.anchorMax = new Vector2(1f, 1f);
            bodyBox.pivot = new Vector2(0f, 1f);
            bodyBox.offsetMin = new Vector2(190f, -250f);
            bodyBox.offsetMax = new Vector2(-20f, -98f);
            Button skip = bodyBox.gameObject.AddComponent<Button>();
            skip.transition = Selectable.Transition.None;
            skip.onClick.AddListener(CompleteTyping);
            bodyText = WP4UI.MakeText(bodyBox, "", 16, WP4UI.InkPrimary);
            WP4UI.Fill(bodyText.rectTransform, 12f);

            // Feedback line (investigator notes, hints)
            feedbackText = WP4UI.MakeText(window, "", 13, WP4UI.AccentOchre);
            RectTransform fb = feedbackText.rectTransform;
            fb.anchorMin = new Vector2(0f, 1f);
            fb.anchorMax = new Vector2(1f, 1f);
            fb.pivot = new Vector2(0f, 1f);
            fb.offsetMin = new Vector2(20f, -322f);
            fb.offsetMax = new Vector2(-20f, -258f);

            // Choices (answer buttons or evidence cards)
            RectTransform choicesArea = WP4UI.MakeEmpty(window, "ChoicesArea");
            choicesArea.anchorMin = new Vector2(0f, 0f);
            choicesArea.anchorMax = new Vector2(1f, 1f);
            choicesArea.offsetMin = new Vector2(20f, 16f);
            choicesArea.offsetMax = new Vector2(-20f, -330f);
            choicesContent = WP4UI.MakeScrollArea(choicesArea, new Color(0f, 0f, 0f, 0f), 6, 0);
        }

        /// <summary>Opens the call and types the line. portraitKey loads Resources/Portraits/{key}.png.</summary>
        public void Show(string speaker, string portraitKey, string body)
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            speakerText.text = speaker;
            feedbackText.text = "";
            ClearChoices();

            Texture2D tex = string.IsNullOrEmpty(portraitKey) ? null : Resources.Load<Texture2D>("Portraits/" + portraitKey);
            portraitFrame.SetActive(tex != null);
            if (tex != null) portraitImage.texture = tex;

            Say(body, portraitKey);
        }

        /// <summary>Replaces the spoken text without closing the window.</summary>
        public void Say(string body, string voice)
        {
            fullBody = body ?? "";
            voiceKey = voice ?? "";
            if (typing != null) StopCoroutine(typing);
            typing = StartCoroutine(TypeRoutine());
        }

        public void ShowPatience(bool show)
        {
            patienceRoot.SetActive(show);
        }

        /// <summary>0..1. The bar turns orange below 50% and red below 25%.</summary>
        public void SetPatience(float value01)
        {
            float v = Mathf.Clamp01(value01);
            patienceFill.anchorMax = new Vector2(v, 1f);
            patienceFillImage.color = v < 0.25f ? new Color(0.86f, 0.15f, 0.15f, 1f)
                                    : (v < 0.5f ? new Color(0.90f, 0.55f, 0.10f, 1f) : WP4UI.SwitchOn);
        }

        public void SetFeedback(string text, Color color)
        {
            feedbackText.color = color;
            feedbackText.text = text;
        }

        public void ClearChoices()
        {
            WP4UI.Clear(choicesContent);
        }

        /// <summary>Adds a plain answer button (for example "Continue" or "Hang up").</summary>
        public void AddChoice(string label, Action onClick, Color? background = null, Color? textColor = null)
        {
            WP4UI.MakeButton(choicesContent, label, background ?? WP4UI.PaperBtn, textColor ?? WP4UI.InkPrimary, onClick, 34f);
        }

        /// <summary>
        /// Adds one "OBJECTION!" button per evidence card in the shared inventory.
        /// The chosen evidence ID is passed to onPresent; the case controller decides if it is correct.
        /// </summary>
        public void AddEvidenceChoices(Action<string> onPresent)
        {
            Text hdr = WP4UI.MakeText(choicesContent, "<b>PRESENT EVIDENCE:</b>", 13, WP4UI.AccentBurgundy);
            WP4UI.SetLayout(hdr.gameObject, 20f);

            if (EvidenceManager.Instance == null || EvidenceManager.Instance.CollectedEvidence.Count == 0)
            {
                Text none = WP4UI.MakeText(choicesContent, "Your evidence inventory is empty.", 13, WP4UI.InkMuted);
                WP4UI.SetLayout(none.gameObject, 20f);
                return;
            }

            foreach (EvidenceItem item in EvidenceManager.Instance.CollectedEvidence)
            {
                string id = item.id;
                WP4UI.MakeButton(choicesContent, "OBJECTION!   " + item.title, WP4UI.AccentBurgundy, WP4UI.PaperWhite,
                                 () => onPresent(id), 34f);
            }

            // The list is taller than the window: always start at the top so every card can be found.
            choicesContent.anchoredPosition = Vector2.zero;
            ScrollRect sr = choicesContent.GetComponentInParent<ScrollRect>();
            if (sr != null) sr.StopMovement();
        }

        public void Hide()
        {
            if (typing != null) StopCoroutine(typing);
            typing = null;
            SoundManager.Instance?.StopVoice();
            ShowPatience(false);
            gameObject.SetActive(false);
        }

        private void CompleteTyping()
        {
            if (typing == null) return;
            StopCoroutine(typing);
            typing = null;
            bodyText.text = fullBody;
        }

        private IEnumerator TypeRoutine()
        {
            bodyText.text = "";
            int letters = 0;
            for (int i = 0; i < fullBody.Length; i++)
            {
                char ch = fullBody[i];
                bodyText.text += ch;
                // Soft keyboard clicks while the message is typed (instead of the old voice blips)
                if (!char.IsWhiteSpace(ch) && ++letters % 2 == 1 && !string.IsNullOrEmpty(voiceKey))
                {
                    WP4Audio.KeyClick();
                }
                float wait = (ch == '.' || ch == '!' || ch == '?') ? 0.14f : (ch == ',' ? 0.07f : 0.03f);
                yield return new WaitForSeconds(wait);
            }
            typing = null;
        }
    }
}
