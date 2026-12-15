using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles.WP4
{
    /// <summary>
    /// Shared phone-call / desk-conversation modal for Days 2–4 (Sofia, Daniel, Final Day).
    /// Styled to match CaseZeroHUD's Alex PhoneModal (rounded parchment dossier card, burgundy speaker header,
    /// live call status pill, framed portrait, clickable white speech box, dynamic choice height).
    /// </summary>
    public class SofiaCallPanel : MonoBehaviour
    {
        private static readonly Color PaperBorder = new Color(0.68f, 0.62f, 0.52f, 1f);

        private RectTransform window;
        private RawImage portraitImage;
        private GameObject portraitFrame;
        public const string PhoneHeader = "●  LIVE CALL  ·  LINE 2";
        public const string DeskHeader = "●  AT YOUR DESK  ·  ROOM 504";
        public const string VitoHeader = "●  VITAPULSE APP  ·  ON YOUR PC";

        /// <summary>Vito (VitaPulse's chatbot) always talks from the PC: this host puts the window on the HealthOS desktop.</summary>
        private PcScreenHost pcHost;
        private string headerBeforeVito;

        private Image livePillImage;
        private Text headerText;
        private Text speakerText;
        private Text bodyText;
        private Text skipHintText;
        private GameObject feedbackObj;
        private Text feedbackText;
        private RectTransform choicesContent;
        private LayoutElement choicesAreaLe;
        private GameObject patienceRoot;
        private RectTransform patienceFill;
        private Image patienceFillImage;
        private int choiceItemCount;

        private Coroutine typing;
        private string fullBody = "";
        private string voiceKey = "";

        public bool IsOpen => gameObject.activeSelf;

        /// <summary>True while the typewriter is still writing the current line.</summary>
        public bool IsTyping => typing != null;

        /// <summary>Builds the window inside the given parent (the WP4/WP5/Day4 canvas). Starts hidden.</summary>
        public static SofiaCallPanel Create(Transform canvasRoot)
        {
            RectTransform dim = WP4UI.MakePanel(canvasRoot, "SofiaCallPanel", new Color(0.03f, 0.02f, 0.03f, 0.58f));
            WP4UI.Fill(dim);
            SofiaCallPanel panel = dim.gameObject.AddComponent<SofiaCallPanel>();
            panel.Build(dim);
            dim.gameObject.SetActive(false);
            // Off for calls and desk talks; Show() switches it on only while Vito is speaking.
            panel.pcHost = PcScreenHost.Attach(dim.gameObject, "VitaPulse  —  Vito, sponsored assistant", "chat", false);
            if (panel.pcHost != null) panel.pcHost.enabled = false;
            return panel;
        }

        /// <summary>Status pill text: PhoneHeader for calls, DeskHeader when the person is in the office.</summary>
        public void SetHeader(string text)
        {
            if (headerText == null) return;
            string clean = string.IsNullOrEmpty(text) ? PhoneHeader : text;
            bool isDesk = clean.IndexOf("DESK", StringComparison.OrdinalIgnoreCase) >= 0;
            headerText.text = clean;
            if (livePillImage != null)
            {
                livePillImage.color = isDesk ? WP4UI.AccentBurgundy : WP4UI.AccentSage;
            }
        }

        private void Build(RectTransform root)
        {
            Sprite rounded = Case01IconLibrary.CrispCardSprite;

            window = WP4UI.MakePanel(root, "Window", WP4UI.PaperBase);
            window.anchorMin = window.anchorMax = new Vector2(0.5f, 0.5f);
            window.pivot = new Vector2(0.5f, 0.5f);
            window.sizeDelta = new Vector2(860f, 440f);
            window.anchoredPosition = Vector2.zero;
            ApplyRounded(window.gameObject, rounded);
            AddBorder(window.gameObject, PaperBorder, 1.5f);
            Shadow winShadow = window.gameObject.AddComponent<Shadow>();
            winShadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
            winShadow.effectDistance = new Vector2(0f, -8f);

            VerticalLayoutGroup lay = window.gameObject.AddComponent<VerticalLayoutGroup>();
            lay.padding = new RectOffset(24, 24, 18, 16);
            lay.spacing = 10;
            lay.childControlWidth = true;
            lay.childForceExpandWidth = true;
            lay.childControlHeight = true;
            lay.childForceExpandHeight = false;

            ContentSizeFitter winFit = window.gameObject.AddComponent<ContentSizeFitter>();
            winFit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            winFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Top Header Row: Burgundy Speaker Name (left) + Live Call Pill (right) — matches Alex's PhoneModal
            GameObject hdrRow = new GameObject("PhoneHdrRow");
            hdrRow.transform.SetParent(window, false);
            hdrRow.AddComponent<RectTransform>();
            LayoutElement hdrLe = hdrRow.AddComponent<LayoutElement>();
            hdrLe.minHeight = 32f;
            hdrLe.preferredHeight = 32f;
            HorizontalLayoutGroup hdrLay = hdrRow.AddComponent<HorizontalLayoutGroup>();
            hdrLay.spacing = 12;
            hdrLay.childControlWidth = true;
            hdrLay.childForceExpandWidth = false;
            hdrLay.childControlHeight = true;
            hdrLay.childForceExpandHeight = true;

            speakerText = WP4UI.MakeText(hdrRow.transform, "TELEPHONE", 20, WP4UI.AccentBurgundy, TextAnchor.MiddleLeft, FontStyle.Bold);
            speakerText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            RectTransform livePill = WP4UI.MakePanel(hdrRow.transform, "LiveCallPill", WP4UI.AccentSage, false);
            ApplyRounded(livePill.gameObject, rounded);
            livePillImage = livePill.GetComponent<Image>();
            LayoutElement lpLe = livePill.gameObject.AddComponent<LayoutElement>();
            lpLe.minWidth = 200f;
            lpLe.preferredWidth = 216f;
            lpLe.flexibleWidth = 0f;
            headerText = WP4UI.MakeText(livePill, PhoneHeader, 11, WP4UI.PaperWhite, TextAnchor.MiddleCenter, FontStyle.Bold);
            WP4UI.Fill(headerText.rectTransform, 8f);

            // Timed Interrogation Patience Bar (hidden on normal calls) — matches Alex's PhoneModal
            RectTransform patBar = WP4UI.MakePanel(window, "PatienceBar", WP4UI.PaperCard, false);
            ApplyRounded(patBar.gameObject, rounded);
            AddBorder(patBar.gameObject, PaperBorder, 1f);
            LayoutElement patLe = patBar.gameObject.AddComponent<LayoutElement>();
            patLe.minHeight = 22f;
            patLe.preferredHeight = 22f;
            patienceRoot = patBar.gameObject;

            patienceFill = WP4UI.MakePanel(patBar, "PatienceFill", WP4UI.AccentSage, false);
            patienceFill.anchorMin = Vector2.zero;
            patienceFill.anchorMax = Vector2.one;
            patienceFill.offsetMin = new Vector2(2f, 2f);
            patienceFill.offsetMax = new Vector2(-2f, -2f);
            patienceFillImage = patienceFill.GetComponent<Image>();

            Text pl = WP4UI.MakeText(patBar, "PATIENCE", 11, WP4UI.PaperWhite, TextAnchor.MiddleCenter, FontStyle.Bold);
            WP4UI.Fill(pl.rectTransform, 2f);
            patienceRoot.SetActive(false);

            // Divider line
            RectTransform div = WP4UI.MakePanel(window, "Divider", PaperBorder, false);
            LayoutElement divLe = div.gameObject.AddComponent<LayoutElement>();
            divLe.minHeight = 1.5f;
            divLe.preferredHeight = 1.5f;

            // Middle Row: Framed Portrait (left) + White Speech Box (right)
            GameObject row = new GameObject("Row");
            row.transform.SetParent(window, false);
            row.AddComponent<RectTransform>();
            LayoutElement rowLe = row.AddComponent<LayoutElement>();
            rowLe.minHeight = 190f;
            rowLe.preferredHeight = 196f;
            HorizontalLayoutGroup rLay = row.AddComponent<HorizontalLayoutGroup>();
            rLay.spacing = 18;
            rLay.childAlignment = TextAnchor.UpperLeft;
            rLay.childControlWidth = true;
            rLay.childForceExpandWidth = false;
            rLay.childControlHeight = false;
            rLay.childForceExpandHeight = false;

            RectTransform frame = WP4UI.MakePanel(row.transform, "PortraitFrame", WP4UI.PaperWhite, false);
            ApplyRounded(frame.gameObject, rounded);
            AddBorder(frame.gameObject, PaperBorder, 1f);
            frame.sizeDelta = new Vector2(142f, 142f);
            LayoutElement fLe = frame.gameObject.AddComponent<LayoutElement>();
            fLe.minWidth = 142f;
            fLe.preferredWidth = 142f;
            fLe.minHeight = 142f;
            fLe.preferredHeight = 142f;
            fLe.flexibleWidth = 0f;
            portraitFrame = frame.gameObject;

            GameObject imgGo = new GameObject("Portrait", typeof(RectTransform));
            imgGo.transform.SetParent(frame, false);
            portraitImage = imgGo.AddComponent<RawImage>();
            portraitImage.raycastTarget = false;
            WP4UI.Fill(imgGo.GetComponent<RectTransform>(), 4f);

            RectTransform bodyBox = WP4UI.MakePanel(row.transform, "DialogueClickBox", WP4UI.PaperWhite, true);
            ApplyRounded(bodyBox.gameObject, rounded);
            AddBorder(bodyBox.gameObject, PaperBorder, 1f);
            bodyBox.sizeDelta = new Vector2(0f, 196f);
            LayoutElement bLe = bodyBox.gameObject.AddComponent<LayoutElement>();
            bLe.minWidth = 260f;
            bLe.flexibleWidth = 1f;
            bLe.minHeight = 190f;
            bLe.preferredHeight = 196f;
            Button skip = bodyBox.gameObject.AddComponent<Button>();
            skip.targetGraphic = bodyBox.GetComponent<Image>();
            skip.transition = Selectable.Transition.None;
            skip.onClick.AddListener(CompleteTyping);

            bodyText = WP4UI.MakeText(bodyBox, "", 15, WP4UI.InkPrimary, TextAnchor.UpperLeft);
            bodyText.lineSpacing = 1.24f;
            RectTransform btRt = bodyText.rectTransform;
            btRt.anchorMin = Vector2.zero;
            btRt.anchorMax = Vector2.one;
            btRt.offsetMin = new Vector2(16f, 22f);
            btRt.offsetMax = new Vector2(-16f, -14f);

            skipHintText = WP4UI.MakeText(bodyBox, "Click to reveal »", 11, WP4UI.InkMuted, TextAnchor.LowerRight, FontStyle.Italic);
            RectTransform shRt = skipHintText.rectTransform;
            shRt.anchorMin = Vector2.zero;
            shRt.anchorMax = Vector2.one;
            shRt.offsetMin = new Vector2(12f, 6f);
            shRt.offsetMax = new Vector2(-12f, -6f);
            skipHintText.gameObject.SetActive(false);

            // Feedback line (auto-collapsed when empty so no wasted space)
            feedbackObj = new GameObject("Feedback");
            feedbackObj.transform.SetParent(window, false);
            feedbackObj.AddComponent<RectTransform>();
            feedbackText = feedbackObj.AddComponent<Text>();
            feedbackText.font = WP4UI.UIFont;
            feedbackText.fontSize = 13;
            feedbackText.color = WP4UI.AccentSage;
            feedbackText.alignment = TextAnchor.UpperLeft;
            feedbackText.supportRichText = true;
            feedbackText.horizontalOverflow = HorizontalWrapMode.Wrap;
            feedbackText.verticalOverflow = VerticalWrapMode.Overflow;
            feedbackText.raycastTarget = false;
            feedbackObj.SetActive(false);

            // Choices / Evidence Area (dynamic height up to 220px, scrolls if many evidence items)
            RectTransform choicesArea = WP4UI.MakeEmpty(window, "ChoicesArea");
            choicesAreaLe = choicesArea.gameObject.AddComponent<LayoutElement>();
            choicesAreaLe.minHeight = 40f;
            choicesAreaLe.preferredHeight = 44f;
            choicesContent = WP4UI.MakeScrollArea(choicesArea, new Color(0f, 0f, 0f, 0f), 6, 0);

            // Subtle footer hint — matches Alex's PhoneModal
            Text tip = WP4UI.MakeText(window, "Tip: Click the speech box to reveal full text immediately.", 12, WP4UI.InkMuted, TextAnchor.MiddleLeft, FontStyle.Italic);
            LayoutElement tipLe = tip.gameObject.AddComponent<LayoutElement>();
            tipLe.minHeight = 18f;
            tipLe.preferredHeight = 18f;
        }

        /// <summary>Opens the call and types the line. portraitKey loads Resources/Portraits/{key}.png.</summary>
        public void Show(string speaker, string portraitKey, string body)
        {
            SetVitoOnPc(IsVito(speaker, portraitKey));
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            speakerText.text = speaker;
            SetFeedback("", WP4UI.AccentSage);
            ClearChoices();

            Texture2D tex = string.IsNullOrEmpty(portraitKey) ? null : Resources.Load<Texture2D>("Portraits/" + portraitKey);
            portraitFrame.SetActive(tex != null);
            if (tex != null) portraitImage.texture = tex;

            Say(body, portraitKey);
            RebuildWindow();
        }

        /// <summary>Replaces the spoken text without closing the window.</summary>
        public void Say(string body, string voice)
        {
            fullBody = StripLeadingStageDirection(body);
            voiceKey = voice ?? "";
            if (typing != null) StopCoroutine(typing);
            typing = StartCoroutine(TypeRoutine());
        }

        public void ShowPatience(bool show)
        {
            patienceRoot.SetActive(show);
            RebuildWindow();
        }

        /// <summary>0..1. The bar turns orange below 50% and red below 25%.</summary>
        public void SetPatience(float value01)
        {
            float v = Mathf.Clamp01(value01);
            patienceFill.anchorMax = new Vector2(v, 1f);
            patienceFillImage.color = v < 0.25f ? new Color(0.86f, 0.15f, 0.15f, 1f)
                                    : (v < 0.5f ? new Color(0.90f, 0.55f, 0.10f, 1f) : WP4UI.AccentSage);
        }

        public void SetFeedback(string text, Color color)
        {
            bool has = !string.IsNullOrEmpty(text);
            feedbackObj.SetActive(has);
            if (has)
            {
                feedbackText.color = color;
                feedbackText.text = text;
            }
            RebuildWindow();
        }

        public void ClearChoices()
        {
            WP4UI.Clear(choicesContent);
            choiceItemCount = 0;
            UpdateChoicesHeight();
        }

        /// <summary>Adds a plain answer button (for example "Continue" or "Hang up").</summary>
        public void AddChoice(string label, Action onClick, Color? background = null, Color? textColor = null)
        {
            bool isHangUp = background == null && !string.IsNullOrEmpty(label) &&
                            label.IndexOf("Hang up", StringComparison.OrdinalIgnoreCase) >= 0;
            Color bg = background ?? (isHangUp ? WP4UI.AccentBurgundy : WP4UI.PaperBtn);
            Color fg = textColor ?? (isHangUp ? WP4UI.PaperWhite : WP4UI.InkPrimary);
            Button btn = WP4UI.MakeButton(choicesContent, label, bg, fg, onClick, 38f);
            StyleButton(btn, isHangUp);
            choiceItemCount++;
            UpdateChoicesHeight();
        }

        /// <summary>
        /// Adds one "OBJECTION!" button per relevant evidence card in the shared inventory.
        /// Pass filterIds to show only the current case's evidence so single-column choices fit cleanly on screen.
        /// </summary>
        public void AddEvidenceChoices(Action<string> onPresent, System.Collections.Generic.ICollection<string> filterIds = null)
        {
            Text hdr = WP4UI.MakeText(choicesContent, "<b>PRESENT EVIDENCE:</b>", 13, WP4UI.AccentBurgundy);
            WP4UI.SetLayout(hdr.gameObject, 22f);
            choiceItemCount++;

            if (EvidenceManager.Instance == null || EvidenceManager.Instance.CollectedEvidence.Count == 0)
            {
                Text none = WP4UI.MakeText(choicesContent, "Your evidence inventory is empty.", 13, WP4UI.InkMuted);
                WP4UI.SetLayout(none.gameObject, 22f);
                choiceItemCount++;
                UpdateChoicesHeight();
                return;
            }

            int shown = 0;
            foreach (EvidenceItem item in EvidenceManager.Instance.CollectedEvidence)
            {
                if (filterIds != null && !filterIds.Contains(item.id)) continue;
                string id = item.id;
                Button btn = WP4UI.MakeButton(choicesContent, "OBJECTION!   " + item.title, WP4UI.AccentBurgundy, WP4UI.PaperWhite,
                                              () => onPresent(id), 36f);
                StyleButton(btn, true);
                choiceItemCount++;
                shown++;
            }

            // Fallback: if filter matched nothing, show all collected evidence so player is never soft-locked
            if (shown == 0 && filterIds != null)
            {
                foreach (EvidenceItem item in EvidenceManager.Instance.CollectedEvidence)
                {
                    string id = item.id;
                    Button btn = WP4UI.MakeButton(choicesContent, "OBJECTION!   " + item.title, WP4UI.AccentBurgundy, WP4UI.PaperWhite,
                                                  () => onPresent(id), 36f);
                    StyleButton(btn, true);
                    choiceItemCount++;
                }
            }
            UpdateChoicesHeight();
        }

        /// <summary>True when the speaker is Vito, VitaPulse's chatbot.</summary>
        private static bool IsVito(string speaker, string portraitKey)
        {
            if (!string.IsNullOrEmpty(portraitKey) && portraitKey.EndsWith("vito", StringComparison.OrdinalIgnoreCase)) return true;
            return !string.IsNullOrEmpty(speaker) && speaker.TrimStart().StartsWith("Vito", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Vito never calls or walks in: he is an app. While he speaks, the window opens on the PC (HealthOS desktop,
        /// zoom on the monitor). When a person speaks again, the window goes back to a normal call / desk talk.
        /// </summary>
        private void SetVitoOnPc(bool vito)
        {
            if (pcHost != null && pcHost.enabled != vito) pcHost.enabled = vito; // OnEnable/OnDisable open/close the PC
            if (headerText == null) return;
            if (vito)
            {
                if (headerBeforeVito == null) headerBeforeVito = headerText.text;
                if (headerText.text == PhoneHeader || headerText.text == DeskHeader) SetHeader(VitoHeader);
            }
            else if (headerBeforeVito != null)
            {
                if (headerText.text == VitoHeader) SetHeader(headerBeforeVito);
                headerBeforeVito = null;
            }
        }

        public void Hide()
        {
            if (typing != null) StopCoroutine(typing);
            typing = null;
            if (skipHintText != null) skipHintText.gameObject.SetActive(false);
            SoundManager.Instance?.StopVoice();
            ShowPatience(false);
            gameObject.SetActive(false);
            SetVitoOnPc(false);
        }

        private void CompleteTyping()
        {
            if (typing == null) return;
            StopCoroutine(typing);
            typing = null;
            bodyText.text = fullBody;
            if (skipHintText != null) skipHintText.gameObject.SetActive(false);
        }

        private IEnumerator TypeRoutine()
        {
            bodyText.text = "";
            if (skipHintText != null) skipHintText.gameObject.SetActive(true);
            int letters = 0;
            for (int i = 0; i < fullBody.Length; i++)
            {
                char ch = fullBody[i];
                bodyText.text += ch;
                if (!char.IsWhiteSpace(ch) && ++letters % 2 == 1 && !string.IsNullOrEmpty(voiceKey))
                {
                    WP4Audio.KeyClick();
                }
                float wait = (ch == '.' || ch == '!' || ch == '?') ? 0.14f : (ch == ',' ? 0.07f : 0.03f);
                yield return new WaitForSeconds(wait);
            }
            typing = null;
            if (skipHintText != null) skipHintText.gameObject.SetActive(false);
        }

        private void UpdateChoicesHeight()
        {
            if (choicesAreaLe == null) return;
            float h = choiceItemCount <= 0 ? 0f : Mathf.Clamp(choiceItemCount * 44f, 44f, 220f);
            choicesAreaLe.minHeight = h;
            choicesAreaLe.preferredHeight = h;
            RebuildWindow();
        }

        private void RebuildWindow()
        {
            if (window != null && gameObject.activeInHierarchy)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(window);
            }
        }

        /// <summary>
        /// Strips leading parenthetical stage directions like "(About Giulia's reel)\n\n"
        /// or "(Clinking glasses)\n\n" across all calls in the game.
        /// </summary>
        private static string StripLeadingStageDirection(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string s = text.TrimStart();
            while (s.StartsWith("("))
            {
                int close = s.IndexOf(')');
                if (close <= 0) break;
                string rest = s.Substring(close + 1);
                if (rest.Length == 0) break;
                int i = 0;
                while (i < rest.Length && (rest[i] == ' ' || rest[i] == '\t')) i++;
                if (i < rest.Length && (rest[i] == '\n' || rest[i] == '\r'))
                {
                    s = rest.Substring(i).TrimStart('\r', '\n', ' ', '\t');
                }
                else break;
            }
            return s;
        }

        private static void StyleButton(Button btn, bool bold)
        {
            if (btn == null) return;
            ApplyRounded(btn.gameObject, Case01IconLibrary.CrispCardSprite);
            Text txt = btn.GetComponentInChildren<Text>();
            if (txt != null && bold) txt.fontStyle = FontStyle.Bold;
            if (btn.GetComponent<UIHoverFX>() == null) btn.gameObject.AddComponent<UIHoverFX>().Configure(1.02f);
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
