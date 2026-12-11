using System;
using System.Collections;
using HealthFiles.WP4;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles.Day4
{
    /// <summary>
    /// Day 4: a low dialogue bar for the 3D scenes (Ferretti in the meeting room and at the doorway, Vito on the
    /// meeting-room screen). Unlike the big call window it covers only the bottom of the screen, so the 3D room,
    /// Ferretti and the meeting-room screen stay visible while people talk.
    /// The text is typed out; a click on the text shows it at once.
    /// </summary>
    public class FinalDayDialogBar : MonoBehaviour
    {
        public bool IsOpen => gameObject.activeSelf;

        private const float NormalHeight = 208f;
        private const float EvidenceHeight = 304f;

        private RectTransform root;
        private RawImage portrait;
        private GameObject portraitFrame;
        private Text speakerText;
        private Text bodyText;
        private Text feedbackText;
        private RectTransform textBlock;
        private RectTransform choiceRow;
        private RectTransform evidenceArea;
        private RectTransform evidenceContent;
        private ScrollRect evidenceScroll;

        private string fullBody = "";
        private Coroutine typing;

        public static FinalDayDialogBar Create(Transform canvasRoot)
        {
            RectTransform r = WP4UI.MakePanel(canvasRoot, "Day4_DialogBar", new Color(0.10f, 0.09f, 0.09f, 0.94f));
            r.anchorMin = new Vector2(0.5f, 0f);
            r.anchorMax = new Vector2(0.5f, 0f);
            r.pivot = new Vector2(0.5f, 0f);
            r.sizeDelta = new Vector2(1200f, NormalHeight);
            r.anchoredPosition = new Vector2(0f, 10f);
            FinalDayDialogBar bar = r.gameObject.AddComponent<FinalDayDialogBar>();
            bar.root = r;
            bar.Build();
            r.gameObject.SetActive(false);
            return bar;
        }

        private void Build()
        {
            // thin burgundy accent on top
            RectTransform accent = WP4UI.MakePanel(root, "Accent", WP4UI.AccentBurgundy, false);
            WP4UI.TopBand(accent, 4f);

            RectTransform frame = WP4UI.MakePanel(root, "PortraitFrame", WP4UI.PaperCard, false);
            frame.anchorMin = frame.anchorMax = new Vector2(0f, 1f);
            frame.pivot = new Vector2(0f, 1f);
            frame.sizeDelta = new Vector2(96f, 96f);
            frame.anchoredPosition = new Vector2(16f, -18f);
            portraitFrame = frame.gameObject;
            GameObject img = new GameObject("Portrait", typeof(RectTransform));
            img.transform.SetParent(frame, false);
            portrait = img.AddComponent<RawImage>();
            portrait.raycastTarget = false;
            WP4UI.Fill(img.GetComponent<RectTransform>(), 4f);

            textBlock = WP4UI.MakeEmpty(root, "TextBlock");
            textBlock.anchorMin = new Vector2(0f, 1f);
            textBlock.anchorMax = new Vector2(1f, 1f);
            textBlock.pivot = new Vector2(0f, 1f);

            speakerText = WP4UI.MakeText(textBlock, "", 17, new Color(1f, 0.84f, 0.45f, 1f), TextAnchor.UpperLeft, FontStyle.Bold);
            RectTransform sp = speakerText.rectTransform;
            sp.anchorMin = new Vector2(0f, 1f);
            sp.anchorMax = new Vector2(1f, 1f);
            sp.pivot = new Vector2(0f, 1f);
            sp.offsetMin = new Vector2(0f, -26f);
            sp.offsetMax = Vector2.zero;

            RectTransform bodyHit = WP4UI.MakePanel(textBlock, "BodyHit", new Color(0f, 0f, 0f, 0f));
            bodyHit.anchorMin = new Vector2(0f, 1f);
            bodyHit.anchorMax = new Vector2(1f, 1f);
            bodyHit.pivot = new Vector2(0f, 1f);
            bodyHit.offsetMin = new Vector2(0f, -100f);
            bodyHit.offsetMax = new Vector2(0f, -28f);
            Button skip = bodyHit.gameObject.AddComponent<Button>();
            skip.transition = Selectable.Transition.None;
            skip.onClick.AddListener(CompleteTyping);
            bodyText = WP4UI.MakeText(bodyHit, "", 16, new Color(0.96f, 0.94f, 0.90f, 1f));
            WP4UI.Fill(bodyText.rectTransform);

            feedbackText = WP4UI.MakeText(textBlock, "", 13, new Color(1f, 0.75f, 0.45f, 1f));
            RectTransform fb = feedbackText.rectTransform;
            fb.anchorMin = new Vector2(0f, 1f);
            fb.anchorMax = new Vector2(1f, 1f);
            fb.pivot = new Vector2(0f, 1f);
            fb.offsetMin = new Vector2(0f, -140f);
            fb.offsetMax = new Vector2(0f, -102f);

            // Plain choices: one row at the bottom right.
            choiceRow = WP4UI.MakeEmpty(root, "Choices");
            choiceRow.anchorMin = new Vector2(0f, 0f);
            choiceRow.anchorMax = new Vector2(1f, 0f);
            choiceRow.pivot = new Vector2(0.5f, 0f);
            choiceRow.offsetMin = new Vector2(128f, 12f);
            choiceRow.offsetMax = new Vector2(-16f, 52f);
            HorizontalLayoutGroup h = WP4UI.AddHorizontal(choiceRow.gameObject, 10);
            h.childAlignment = TextAnchor.MiddleRight;
            h.childForceExpandWidth = false;
            h.childControlWidth = true;

            // Evidence cards: a scrolling 3-column grid.
            evidenceArea = WP4UI.MakePanel(root, "EvidenceArea", new Color(0f, 0f, 0f, 0.25f));
            evidenceArea.anchorMin = new Vector2(0f, 0f);
            evidenceArea.anchorMax = new Vector2(1f, 0f);
            evidenceArea.pivot = new Vector2(0.5f, 0f);
            evidenceArea.offsetMin = new Vector2(16f, 10f);
            evidenceArea.offsetMax = new Vector2(-16f, 146f);
            evidenceScroll = evidenceArea.gameObject.AddComponent<ScrollRect>();
            evidenceScroll.horizontal = false;
            evidenceScroll.vertical = true;
            evidenceScroll.movementType = ScrollRect.MovementType.Clamped;
            evidenceScroll.scrollSensitivity = 30f;
            RectTransform viewport = WP4UI.MakeEmpty(evidenceArea, "Viewport");
            WP4UI.Fill(viewport, 4f);
            viewport.gameObject.AddComponent<RectMask2D>();
            evidenceContent = WP4UI.MakeEmpty(viewport, "Content");
            evidenceContent.anchorMin = new Vector2(0f, 1f);
            evidenceContent.anchorMax = new Vector2(1f, 1f);
            evidenceContent.pivot = new Vector2(0.5f, 1f);
            evidenceContent.sizeDelta = Vector2.zero;
            GridLayoutGroup grid = evidenceContent.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(380f, 30f);
            grid.spacing = new Vector2(8f, 6f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            ContentSizeFitter fit = evidenceContent.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            evidenceScroll.viewport = viewport;
            evidenceScroll.content = evidenceContent;
            evidenceArea.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ API

        /// <summary>Opens the bar with a speaker and a line. portraitKey loads Resources/Portraits/{key} (empty = none).</summary>
        public void Show(string speaker, string portraitKey, string body)
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            speakerText.text = speaker ?? "";
            feedbackText.text = "";
            ClearChoices();

            Texture2D tex = string.IsNullOrEmpty(portraitKey) ? null : Resources.Load<Texture2D>("Portraits/" + portraitKey);
            portraitFrame.SetActive(tex != null);
            if (tex != null) portrait.texture = tex;
            float left = tex != null ? 128f : 20f;
            textBlock.offsetMin = new Vector2(left, -150f);
            textBlock.offsetMax = new Vector2(-20f, -14f);
            choiceRow.offsetMin = new Vector2(left, 12f);

            Say(body);
        }

        /// <summary>Replaces the line without closing the bar.</summary>
        public void Say(string body)
        {
            fullBody = body ?? "";
            if (typing != null) StopCoroutine(typing);
            if (!gameObject.activeInHierarchy)
            {
                bodyText.text = fullBody;
                return;
            }
            typing = StartCoroutine(TypeRoutine());
        }

        public void SetFeedback(string text, Color color)
        {
            feedbackText.color = color;
            feedbackText.text = text ?? "";
        }

        public void ClearChoices()
        {
            WP4UI.Clear(choiceRow);
            WP4UI.Clear(evidenceContent);
            evidenceArea.gameObject.SetActive(false);
            choiceRow.gameObject.SetActive(true);
            root.sizeDelta = new Vector2(root.sizeDelta.x, NormalHeight);
        }

        public void AddChoice(string label, Action onClick, Color? background = null, Color? textColor = null)
        {
            evidenceArea.gameObject.SetActive(false);
            choiceRow.gameObject.SetActive(true);
            Button b = WP4UI.MakeButton(choiceRow, label, background ?? WP4UI.AccentSage, textColor ?? Color.white, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.5f);
                onClick?.Invoke();
            }, 38f, 15);
            LayoutElement le = b.GetComponent<LayoutElement>();
            le.preferredWidth = Mathf.Clamp(label.Length * 9f + 40f, 180f, 460f);
        }

        /// <summary>One "OBJECTION!" button per evidence card in the inventory, in a 3-column grid.</summary>
        public void AddEvidenceChoices(Action<string> onPresent)
        {
            WP4UI.Clear(evidenceContent);
            choiceRow.gameObject.SetActive(false);
            evidenceArea.gameObject.SetActive(true);
            root.sizeDelta = new Vector2(root.sizeDelta.x, EvidenceHeight);
            // the text sits above the grid
            textBlock.offsetMin = new Vector2(textBlock.offsetMin.x, -150f);

            if (EvidenceManager.Instance == null || EvidenceManager.Instance.CollectedEvidence.Count == 0)
            {
                Text none = WP4UI.MakeText(evidenceContent, "Your evidence inventory is empty.", 13, WP4UI.PaperWhite);
                none.alignment = TextAnchor.MiddleLeft;
                return;
            }
            foreach (EvidenceItem item in EvidenceManager.Instance.CollectedEvidence)
            {
                string id = item.id;
                WP4UI.MakeButton(evidenceContent, "OBJECTION!  " + item.title, WP4UI.AccentBurgundy, WP4UI.PaperWhite,
                                 () => onPresent(id), 30f, 13);
            }
            evidenceContent.anchoredPosition = Vector2.zero; // always start at the top: every card can be found
            evidenceScroll.StopMovement();
        }

        public void Hide()
        {
            if (typing != null) StopCoroutine(typing);
            typing = null;
            gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ typewriter

        private IEnumerator TypeRoutine()
        {
            // Typed as plain text (a half-typed rich-text tag would show as raw text); styled once complete.
            string plain = System.Text.RegularExpressions.Regex.Replace(fullBody, "<.*?>", "");
            bodyText.text = "";
            float shown = 0f;
            while (shown < plain.Length)
            {
                shown += Time.unscaledDeltaTime * 70f;
                bodyText.text = plain.Substring(0, Mathf.Min(plain.Length, Mathf.FloorToInt(shown)));
                yield return null;
            }
            bodyText.text = fullBody;
            typing = null;
        }

        private void CompleteTyping()
        {
            if (typing == null) return;
            StopCoroutine(typing);
            typing = null;
            bodyText.text = fullBody;
        }
    }
}
