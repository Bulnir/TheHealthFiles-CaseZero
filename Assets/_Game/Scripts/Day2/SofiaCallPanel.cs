using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles.Day2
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

        /// <summary>Builds the window inside the given parent (the Day 2/Day 3/Day4 canvas). Starts hidden.</summary>
        public static SofiaCallPanel Create(Transform canvasRoot)
        {
            RectTransform dim = CaseUI.MakePanel(canvasRoot, "SofiaCallPanel", new Color(0.03f, 0.02f, 0.03f, 0.18f));
            CaseUI.Fill(dim);
            SofiaCallPanel panel = dim.gameObject.AddComponent<SofiaCallPanel>();
            panel.Build(dim);
            dim.gameObject.SetActive(false);
            // Vito talks in his Companion app on the PC now; this window never opens HealthOS
            // (the old PcScreenHost here kept ExternalAppCount above 0 and swallowed Esc).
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
                livePillImage.color = isDesk ? CaseUI.AccentBurgundy : CaseUI.AccentSage;
            }
        }

        private void Build(RectTransform root)
        {
            Sprite rounded = Case01IconLibrary.CrispCardSprite;

            window = CaseUI.MakePanel(root, "Window", CaseUI.PaperBase);
            // a compact dialogue box at the bottom of the screen, so the person you talk to stays visible.
            window.anchorMin = window.anchorMax = new Vector2(0.5f, 0f);
            window.pivot = new Vector2(0.5f, 0f);
            window.sizeDelta = new Vector2(780f, 300f);
            window.anchoredPosition = new Vector2(0f, 28f);
            ApplyRounded(window.gameObject, rounded);
            AddBorder(window.gameObject, PaperBorder, 1.5f);
            Shadow winShadow = window.gameObject.AddComponent<Shadow>();
            winShadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
            winShadow.effectDistance = new Vector2(0f, -8f);

            VerticalLayoutGroup lay = window.gameObject.AddComponent<VerticalLayoutGroup>();
            lay.padding = new RectOffset(18, 18, 12, 12);
            lay.spacing = 7;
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

            speakerText = CaseUI.MakeText(hdrRow.transform, "TELEPHONE", 20, CaseUI.AccentBurgundy, TextAnchor.MiddleLeft, FontStyle.Bold);
            speakerText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            RectTransform livePill = CaseUI.MakePanel(hdrRow.transform, "LiveCallPill", CaseUI.AccentSage, false);
            ApplyRounded(livePill.gameObject, rounded);
            livePillImage = livePill.GetComponent<Image>();
            LayoutElement lpLe = livePill.gameObject.AddComponent<LayoutElement>();
            lpLe.minWidth = 200f;
            lpLe.preferredWidth = 216f;
            lpLe.flexibleWidth = 0f;
            headerText = CaseUI.MakeText(livePill, PhoneHeader, 11, CaseUI.PaperWhite, TextAnchor.MiddleCenter, FontStyle.Bold);
            CaseUI.Fill(headerText.rectTransform, 8f);

            // Timed Interrogation Patience Bar (hidden on normal calls) — matches Alex's PhoneModal
            RectTransform patBar = CaseUI.MakePanel(window, "PatienceBar", CaseUI.PaperCard, false);
            ApplyRounded(patBar.gameObject, rounded);
            AddBorder(patBar.gameObject, PaperBorder, 1f);
            LayoutElement patLe = patBar.gameObject.AddComponent<LayoutElement>();
            patLe.minHeight = 22f;
            patLe.preferredHeight = 22f;
            patienceRoot = patBar.gameObject;

            patienceFill = CaseUI.MakePanel(patBar, "PatienceFill", CaseUI.AccentSage, false);
            patienceFill.anchorMin = Vector2.zero;
            patienceFill.anchorMax = Vector2.one;
            patienceFill.offsetMin = new Vector2(2f, 2f);
            patienceFill.offsetMax = new Vector2(-2f, -2f);
            patienceFillImage = patienceFill.GetComponent<Image>();

            Text pl = CaseUI.MakeText(patBar, "PATIENCE", 11, CaseUI.PaperWhite, TextAnchor.MiddleCenter, FontStyle.Bold);
            CaseUI.Fill(pl.rectTransform, 2f);
            patienceRoot.SetActive(false);

            // Divider line
            RectTransform div = CaseUI.MakePanel(window, "Divider", PaperBorder, false);
            LayoutElement divLe = div.gameObject.AddComponent<LayoutElement>();
            divLe.minHeight = 1.5f;
            divLe.preferredHeight = 1.5f;

            // Middle Row: Framed Portrait (left) + White Speech Box (right)
            GameObject row = new GameObject("Row");
            row.transform.SetParent(window, false);
            row.AddComponent<RectTransform>();
            LayoutElement rowLe = row.AddComponent<LayoutElement>();
            rowLe.minHeight = 112f;
            rowLe.preferredHeight = 116f;
            HorizontalLayoutGroup rLay = row.AddComponent<HorizontalLayoutGroup>();
            rLay.spacing = 18;
            rLay.childAlignment = TextAnchor.UpperLeft;
            rLay.childControlWidth = true;
            rLay.childForceExpandWidth = false;
            rLay.childControlHeight = false;
            rLay.childForceExpandHeight = false;

            // themed portrait frame (burgundy mat + gold hairline); the photo is masked and cover-cropped inside it.
            RectTransform frame = CaseUI.MakePanel(row.transform, "PortraitFrame", CaseUI.PaperCard, false);
            AddBorder(frame.gameObject, PaperBorder, 1.5f);
            frame.sizeDelta = new Vector2(112f, 112f);
            LayoutElement fLe = frame.gameObject.AddComponent<LayoutElement>();
            fLe.minWidth = 112f;
            fLe.preferredWidth = 112f;
            fLe.minHeight = 112f;
            fLe.preferredHeight = 112f;
            fLe.flexibleWidth = 0f;
            portraitFrame = frame.gameObject;

            GameObject maskGo = new GameObject("PhotoMask", typeof(RectTransform));
            maskGo.transform.SetParent(frame, false);
            CaseUI.Fill(maskGo.GetComponent<RectTransform>(), 5f);
            maskGo.AddComponent<RectMask2D>();
            GameObject imgGo = new GameObject("Portrait", typeof(RectTransform));
            imgGo.transform.SetParent(maskGo.transform, false);
            portraitImage = imgGo.AddComponent<RawImage>();
            portraitImage.raycastTarget = false;
            CaseUI.Fill(imgGo.GetComponent<RectTransform>());
            imgGo.AddComponent<UvCoverFit>().focusY = 0.62f;

            RectTransform bodyBox = CaseUI.MakePanel(row.transform, "DialogueClickBox", CaseUI.PaperWhite, true);
            ApplyRounded(bodyBox.gameObject, rounded);
            AddBorder(bodyBox.gameObject, PaperBorder, 1f);
            bodyBox.sizeDelta = new Vector2(0f, 116f);
            LayoutElement bLe = bodyBox.gameObject.AddComponent<LayoutElement>();
            bLe.minWidth = 260f;
            bLe.flexibleWidth = 1f;
            bLe.minHeight = 112f;
            bLe.preferredHeight = 116f;
            Button skip = bodyBox.gameObject.AddComponent<Button>();
            skip.targetGraphic = bodyBox.GetComponent<Image>();
            skip.transition = Selectable.Transition.None;
            skip.onClick.AddListener(CompleteTyping);

            // long lines scroll (mouse wheel or the bar on the right) instead of spilling out of the box.
            BuildScrollingBody(bodyBox);

            skipHintText = CaseUI.MakeText(bodyBox, "Click to reveal »", 11, CaseUI.InkMuted, TextAnchor.LowerRight, FontStyle.Italic);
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
            feedbackText.font = CaseUI.UIFont;
            feedbackText.fontSize = 13;
            feedbackText.color = CaseUI.AccentSage;
            feedbackText.alignment = TextAnchor.UpperLeft;
            feedbackText.supportRichText = true;
            feedbackText.horizontalOverflow = HorizontalWrapMode.Wrap;
            feedbackText.verticalOverflow = VerticalWrapMode.Overflow;
            feedbackText.raycastTarget = false;
            feedbackObj.SetActive(false);

            // Choices / Evidence Area (dynamic height up to 220px, scrolls if many evidence items)
            RectTransform choicesArea = CaseUI.MakeEmpty(window, "ChoicesArea");
            choicesAreaLe = choicesArea.gameObject.AddComponent<LayoutElement>();
            choicesAreaLe.minHeight = 40f;
            choicesAreaLe.preferredHeight = 44f;
            choicesContent = CaseUI.MakeScrollArea(choicesArea, new Color(0f, 0f, 0f, 0f), 6, 0);

            // Subtle footer hint — matches Alex's PhoneModal
            // (no footer tip line; the "Click to reveal" hint inside the box is enough.)
        }

        /// <summary>Opens the call and types the line. portraitKey loads Resources/Portraits/{key}.png.</summary>
        public void Show(string speaker, string portraitKey, string body)
        {
            SetVitoOnPc(IsVito(speaker, portraitKey));
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            speakerText.text = speaker;
            SetFeedback("", CaseUI.AccentSage);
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
            // no empty line between paragraphs in this small box (a plain line break is enough).
            while (fullBody.Contains("\n\n")) fullBody = fullBody.Replace("\n\n", "\n");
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
                                    : (v < 0.5f ? new Color(0.90f, 0.55f, 0.10f, 1f) : CaseUI.AccentSage);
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
            CaseUI.Clear(choicesContent);
            choiceItemCount = 0;
            UpdateChoicesHeight();
        }

        /// <summary>Adds a plain answer button (for example "Continue" or "Hang up").</summary>
        public void AddChoice(string label, Action onClick, Color? background = null, Color? textColor = null)
        {
            bool isHangUp = background == null && !string.IsNullOrEmpty(label) &&
                            label.IndexOf("Hang up", StringComparison.OrdinalIgnoreCase) >= 0;
            Color bg = background ?? (isHangUp ? CaseUI.AccentBurgundy : CaseUI.PaperBtn);
            Color fg = textColor ?? (isHangUp ? CaseUI.PaperWhite : CaseUI.InkPrimary);
            Button btn = CaseUI.MakeButton(choicesContent, label, bg, fg, onClick, 38f);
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
            Text hdr = CaseUI.MakeText(choicesContent, "<b>PRESENT EVIDENCE:</b>", 13, CaseUI.AccentBurgundy);
            CaseUI.SetLayout(hdr.gameObject, 22f);
            choiceItemCount++;

            if (EvidenceManager.Instance == null || EvidenceManager.Instance.CollectedEvidence.Count == 0)
            {
                Text none = CaseUI.MakeText(choicesContent, "Your evidence inventory is empty.", 13, CaseUI.InkMuted);
                CaseUI.SetLayout(none.gameObject, 22f);
                choiceItemCount++;
                UpdateChoicesHeight();
                return;
            }

            int shown = 0;
            foreach (EvidenceItem item in EvidenceManager.Instance.CollectedEvidence)
            {
                if (filterIds != null && !filterIds.Contains(item.id)) continue;
                string id = item.id;
                Button btn = CaseUI.MakeButton(choicesContent, "OBJECTION!   " + item.title, CaseUI.AccentBurgundy, CaseUI.PaperWhite,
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
                    Button btn = CaseUI.MakeButton(choicesContent, "OBJECTION!   " + item.title, CaseUI.AccentBurgundy, CaseUI.PaperWhite,
                                                  () => onPresent(id), 36f);
                    StyleButton(btn, true);
                    choiceItemCount++;
                }
            }
            UpdateChoicesHeight();
        }

        /// <summary>
        /// Speaker key → voice clip (voice_supervisor / alex / sofia / daniel). Luca and Marta have no clip yet: the
        /// closest voice is used. Vito is an app: a soft key click (""). null = silent (narration).
        /// </summary>
        private static string VoiceFor(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            string k = key.ToLowerInvariant();
            if (k.Contains("vito")) return "";
            if (k.Contains("supervisor") || k.Contains("ferretti")) return "supervisor";
            if (k.Contains("sofia")) return "sofia";
            if (k.Contains("daniel")) return "daniel";
            if (k.Contains("alex") || k.Contains("luca")) return "alex";
            if (k.Contains("marta")) return "supervisor";
            return "supervisor";
        }

        // ------------------------------------------------------------------ scrolling dialogue text

        private ScrollRect bodyScroll;
        private Scrollbar bodyBar;

        private void BuildScrollingBody(RectTransform bodyBox)
        {
            GameObject sv = new GameObject("BodyScroll", typeof(RectTransform));
            sv.transform.SetParent(bodyBox, false);
            RectTransform svRt = sv.GetComponent<RectTransform>();
            svRt.anchorMin = Vector2.zero; svRt.anchorMax = Vector2.one;
            svRt.offsetMin = new Vector2(14f, 14f); svRt.offsetMax = new Vector2(-22f, -10f);
            sv.AddComponent<RectMask2D>();
            Image wheelCatcher = sv.AddComponent<Image>();
            wheelCatcher.color = new Color(1f, 1f, 1f, 0f); // invisible, but catches the mouse wheel
            bodyScroll = sv.AddComponent<ScrollRect>();
            bodyScroll.horizontal = false;
            bodyScroll.movementType = ScrollRect.MovementType.Clamped;
            bodyScroll.scrollSensitivity = 22f;

            GameObject content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(sv.transform, false);
            RectTransform cRt = content.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 1f); cRt.anchorMax = new Vector2(1f, 1f); cRt.pivot = new Vector2(0.5f, 1f);
            cRt.offsetMin = Vector2.zero; cRt.offsetMax = Vector2.zero;
            VerticalLayoutGroup v = content.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(0, 4, 0, 14); // room under the last line so it scrolls fully into view
            v.childControlWidth = true; v.childForceExpandWidth = true; v.childControlHeight = true; v.childForceExpandHeight = false;
            ContentSizeFitter fit = content.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            bodyScroll.content = cRt;
            bodyScroll.viewport = svRt;

            bodyText = CaseUI.MakeText(content.transform, "", 15, CaseUI.InkPrimary, TextAnchor.UpperLeft);
            bodyText.lineSpacing = 1.12f;
            bodyText.verticalOverflow = VerticalWrapMode.Overflow;

            // Thin themed scrollbar on the right edge (only visible when the text is longer than the box)
            GameObject barGo = new GameObject("Scrollbar", typeof(RectTransform));
            barGo.transform.SetParent(bodyBox, false);
            RectTransform bRt = barGo.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(1f, 0f); bRt.anchorMax = new Vector2(1f, 1f); bRt.pivot = new Vector2(1f, 0.5f);
            bRt.sizeDelta = new Vector2(6f, -20f); bRt.anchoredPosition = new Vector2(-8f, 0f);
            Image track = barGo.AddComponent<Image>();
            track.color = new Color(PaperBorder.r, PaperBorder.g, PaperBorder.b, 0.45f);
            GameObject handle = new GameObject("Handle", typeof(RectTransform));
            handle.transform.SetParent(barGo.transform, false);
            RectTransform hRt = handle.GetComponent<RectTransform>();
            hRt.anchorMin = Vector2.zero; hRt.anchorMax = Vector2.one; hRt.offsetMin = Vector2.zero; hRt.offsetMax = Vector2.zero;
            Image hImg = handle.AddComponent<Image>();
            hImg.color = CaseUI.AccentBurgundy;
            bodyBar = barGo.AddComponent<Scrollbar>();
            bodyBar.handleRect = hRt;
            bodyBar.targetGraphic = hImg;
            bodyBar.direction = Scrollbar.Direction.BottomToTop;
            bodyScroll.verticalScrollbar = bodyBar;
            bodyScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        }

        /// <summary>While typing, keep the newest line in view.</summary>
        private void FollowTyping()
        {
            if (bodyScroll == null) return;
            Canvas.ForceUpdateCanvases();
            bodyScroll.verticalNormalizedPosition = 0f;
        }

        /// <summary>A new line starts at the top.</summary>
        private void ScrollBodyToTop()
        {
            if (bodyScroll == null) return;
            Canvas.ForceUpdateCanvases();
            bodyScroll.verticalNormalizedPosition = 1f;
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
            ScrollBodyToTop();
            if (skipHintText != null) skipHintText.gameObject.SetActive(true);
            // Same voice and pace as Day 0/1 (CaseZeroHUD.TypeTextWithVoiceRoutine).
            string blipVoice = VoiceFor(voiceKey);
            int letters = 0;
            for (int i = 0; i < fullBody.Length; i++)
            {
                char ch = fullBody[i];
                bodyText.text += ch;
                if (ch == '\n' || (i % 24 == 0)) FollowTyping();
                if (!char.IsWhiteSpace(ch) && ch != '.' && ch != ',' && ch != '"' && ch != '!' && ch != '?' && blipVoice != null)
                {
                    letters++;
                    if (letters % 3 == 1)
                    {
                        if (blipVoice.Length == 0) CaseAudio.KeyClick();
                        else SoundManager.Instance?.PlayVoiceBlip(blipVoice, 0.34f);
                    }
                }
                float wait = (ch == '.' || ch == '!' || ch == '?') ? 0.15f : ((ch == ',' || ch == ';') ? 0.08f : 0.036f);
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
