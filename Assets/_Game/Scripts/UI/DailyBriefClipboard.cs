using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HealthFiles
{
    /// <summary>
    /// The clipboard on the desk ("desk_mail_log") is the Daily Brief: a parchment page with the Director's
    /// short note, today's goals (ticked live as you complete them), an optional "New today" sticky note and
    /// the shift hours. At the start of Days 1-4 the brief is "pending": the clipboard pulses, the objective
    /// says "Read today's brief", and closing the brief starts the day.
    /// </summary>
    public class DailyBriefClipboard : MonoBehaviour
    {
        public static DailyBriefClipboard Instance { get; private set; }

        private static readonly string[] WeekDays = { "MONDAY", "TUESDAY", "WEDNESDAY", "THURSDAY", "FRIDAY" };
        private static readonly Color Parchment = new Color(0.965f, 0.940f, 0.880f, 1f);
        private static readonly Color Board = new Color(0.46f, 0.32f, 0.20f, 1f);
        private static readonly Color Ink = new Color(0.14f, 0.10f, 0.10f, 1f);
        private static readonly Color InkMuted = new Color(0.40f, 0.33f, 0.31f, 1f);
        private static readonly Color Wine = new Color(0.388f, 0.122f, 0.173f, 1f);
        private static readonly Color Rule = new Color(0.72f, 0.62f, 0.48f, 1f);

        /// <summary>True between the walk-in and the first time the player reads the brief.</summary>
        public static bool IsPending => Instance != null && Instance.pendingStart != null;
        public static bool HasBrief => Instance != null && Instance.day >= 1;
        public bool IsOpen => canvas != null && canvas.gameObject.activeSelf;

        public const string PendingObjectiveTitle = "Read today's brief";
        public const string PendingObjectiveHint = "The clipboard on your desk";

        private int day = -1;
        private string note = "";
        private string newToday = "";
        private Action pendingStart;

        private Canvas canvas;
        private RectTransform page;
        private RectTransform paper;
        private Text dayText, noteText, goalsText, newTodayText, footerText;
        private GameObject newTodayObj, newTodayGap;
        private Font uiFont, headingFont, handFont;
        private InteractableObject cachedClipboard;
        private float pulseTimer;
        private bool pulseOn;

        public static DailyBriefClipboard GetOrCreate()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("DailyBriefClipboard");
            Instance = go.AddComponent<DailyBriefClipboard>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        /// <summary>Sets today's brief. If onStart is given, the brief is pending until the player reads it.</summary>
        public void Arm(int dayNumber, string directorNote, string newTodayNote, Action onStart)
        {
            day = dayNumber;
            note = directorNote ?? "";
            newToday = newTodayNote ?? "";
            pendingStart = onStart;
            pulseTimer = 0f;
            CaseZeroHUD.Instance?.RefreshObjectiveDisplay();
            if (onStart != null) MissionManager.Instance?.NotifyStatus("Your brief for today is on the desk.");
        }

        /// <summary>Replaces the "New today" sticky note (e.g. after a Director call adds a rule).</summary>
        public void SetNewToday(string text)
        {
            newToday = text ?? "";
            if (IsOpen) Refresh();
        }

        /// <summary>Clears everything (Day 0, replays).</summary>
        public void Clear()
        {
            day = -1;
            pendingStart = null;
            StopPulse();
            if (canvas != null) canvas.gameObject.SetActive(false);
        }

        public void Open()
        {
            if (day < 1) return;
            if (canvas == null) Build();
            Refresh();
            canvas.gameObject.SetActive(true);
            StopPulse();
            SoundManager.Instance?.Play("paper_rustle", 0.7f);
            if (CameraViewpointController.Instance != null) CameraViewpointController.Instance.IsCameraLockedByModal = true;
            StopAllCoroutines();
            StartCoroutine(LiftIn());
        }

        public void Close()
        {
            if (!IsOpen) return;
            canvas.gameObject.SetActive(false);
            SoundManager.Instance?.Play("paper_rustle", 0.45f);
            if (CameraViewpointController.Instance != null &&
                (CaseZeroHUD.Instance == null || !CaseZeroHUD.Instance.HasAnyModalOpen) &&
                (Case01DesktopOS.Instance == null || !Case01DesktopOS.Instance.IsOpen))
            {
                CameraViewpointController.Instance.IsCameraLockedByModal = false;
            }
            Action start = pendingStart;
            pendingStart = null;
            CaseZeroHUD.Instance?.RefreshObjectiveDisplay();
            start?.Invoke();
        }

        private void Update()
        {
            if (IsOpen)
            {
#if ENABLE_INPUT_SYSTEM
                if (Keyboard.current != null && (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame)) Close();
#endif
                return;
            }
            if (!IsPending) return;
            // Pulse the clipboard on the desk until the player reads the brief
            if (cachedClipboard == null)
            {
                foreach (var io in FindObjectsByType<InteractableObject>(FindObjectsSortMode.None))
                    if (io.interactableId == "desk_mail_log") { cachedClipboard = io; break; }
                if (cachedClipboard == null) return;
            }
            pulseTimer -= Time.unscaledDeltaTime;
            if (pulseTimer <= 0f)
            {
                pulseTimer = 0.55f;
                pulseOn = !pulseOn;
                cachedClipboard.SetHighlighted(pulseOn);
            }
        }

        private void StopPulse()
        {
            if (pulseOn && cachedClipboard != null) cachedClipboard.SetHighlighted(false);
            pulseOn = false;
        }

        private void Refresh()
        {
            int d = Mathf.Clamp(day, 0, 4);
            dayText.text = $"{WeekDays[d]}  ·  DAY {day}";
            noteText.text = "\"" + note.Trim('"', ' ') + "\"\n<size=17><color=#631F2C>— E. Ferretti</color></size>";

            var sb = new StringBuilder();
            CampaignStateManager cs = CampaignStateManager.Instance;
            if (cs != null)
            {
                foreach (var o in cs.Objectives)
                {
                    sb.Append(o.Completed
                        ? $"<color=#1F5E48>☑</color>  <color=#8A7E72>{o.Label}</color>\n"
                        : $"☐  {o.Label}\n");
                }
            }
            goalsText.text = sb.ToString().TrimEnd();
            bool hasNewToday = !string.IsNullOrEmpty(newToday);
            if (newTodayGap != null) newTodayGap.SetActive(hasNewToday);
            newTodayObj.SetActive(hasNewToday);
            newTodayText.text = "<b>NEW TODAY</b>\n" + newToday;
            footerText.text = day == 1 ? "Shift 09:00 – 17:00   ·   Three wrong stamps and the shift fails"
                : (day == 4 ? "Medora Live goes on air at 12:00" : "Shift 09:00 – 17:00");
            if (paper != null) LayoutRebuilder.ForceRebuildLayoutImmediate(paper);
        }

        private IEnumerator LiftIn()
        {
            float t = 0f;
            Vector2 from = new Vector2(0f, -560f), to = Vector2.zero;
            while (t < 0.26f)
            {
                t += Time.unscaledDeltaTime;
                float u = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.26f), 3f);
                page.anchoredPosition = Vector2.Lerp(from, to, u);
                page.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-6f, -1f, u));
                yield return null;
            }
            page.anchoredPosition = to;
            page.localRotation = Quaternion.Euler(0f, 0f, -1f);
        }

        // =========================================================================
        // UI
        // =========================================================================

        private void Build()
        {
            Font fallback = Case01Palette.LoadCrispFont();
            uiFont = LoadFont(new[] { "Segoe UI", "Calibri", "Arial" }, 16, fallback);
            headingFont = LoadFont(new[] { "Georgia", "Cambria", "Times New Roman" }, 22, uiFont);
            handFont = LoadFont(new[] { "Segoe Print", "Ink Free", "Georgia" }, 20, headingFont);
            Sprite rounded = Case01IconLibrary.CrispCardSprite;

            GameObject cGo = new GameObject("DailyBriefCanvas");
            cGo.transform.SetParent(transform, false);
            canvas = cGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            canvas.sortingOrder = 28;
            CanvasScaler scaler = cGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            cGo.AddComponent<GraphicRaycaster>();
            RectTransform root = cGo.GetComponent<RectTransform>();

            // Dim backdrop
            GameObject dim = new GameObject("Dim");
            dim.transform.SetParent(root, false);
            RectTransform dRt = dim.AddComponent<RectTransform>();
            Fill(dRt);
            dim.AddComponent<Image>().color = new Color(0.03f, 0.02f, 0.03f, 0.62f);

            // Clipboard board
            GameObject boardGo = new GameObject("Clipboard");
            boardGo.transform.SetParent(root, false);
            page = boardGo.AddComponent<RectTransform>();
            page.anchorMin = page.anchorMax = new Vector2(0.5f, 0.5f);
            page.sizeDelta = new Vector2(840f, 920f);
            Image bImg = boardGo.AddComponent<Image>();
            if (rounded != null) { bImg.sprite = rounded; bImg.type = Image.Type.Sliced; }
            bImg.color = Board;
            Shadow bsh = boardGo.AddComponent<Shadow>();
            bsh.effectColor = new Color(0f, 0f, 0f, 0.6f); bsh.effectDistance = new Vector2(0f, -12f);

            // Paper
            GameObject paperGo = new GameObject("Paper");
            paperGo.transform.SetParent(page, false);
            paper = paperGo.AddComponent<RectTransform>();
            Place(paper, Vector2.zero, Vector2.one, new Vector2(34f, 30f), new Vector2(-34f, -70f));
            Image pImg = paperGo.AddComponent<Image>();
            pImg.color = Parchment;
            VerticalLayoutGroup v = paperGo.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(48, 48, 42, 26); v.spacing = 10;
            v.childControlWidth = true; v.childForceExpandWidth = true; v.childControlHeight = true; v.childForceExpandHeight = false;

            // Metal clip
            GameObject clip = new GameObject("Clip");
            clip.transform.SetParent(page, false);
            RectTransform cRt = clip.AddComponent<RectTransform>();
            Place(cRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-120f, -98f), new Vector2(120f, -22f));
            Image cImg = clip.AddComponent<Image>();
            if (rounded != null) { cImg.sprite = rounded; cImg.type = Image.Type.Sliced; }
            cImg.color = new Color(0.62f, 0.64f, 0.68f, 1f);
            clip.AddComponent<Outline>().effectColor = new Color(0.32f, 0.33f, 0.36f, 1f);

            // Header row
            GameObject hdr = Row(paper, 40f);
            Text title = MakeText(hdr.GetComponent<RectTransform>(), headingFont, 32, FontStyle.Bold, Ink, TextAnchor.MiddleLeft);
            title.text = "DAILY BRIEF";
            Fill(title.rectTransform);
            dayText = MakeText(hdr.GetComponent<RectTransform>(), uiFont, 15, FontStyle.Bold, Wine, TextAnchor.MiddleRight);
            Fill(dayText.rectTransform);
            Divider(paper);

            Label(paper, "FROM THE DIRECTOR");
            noteText = MakeText(paper, handFont, 20, FontStyle.Normal, Ink, TextAnchor.UpperLeft);
            noteText.lineSpacing = 1.08f;
            LayoutElement noteLe = noteText.gameObject.AddComponent<LayoutElement>();
            noteLe.minHeight = 110f;
            Divider(paper);

            Label(paper, "TODAY");
            goalsText = MakeText(paper, uiFont, 18, FontStyle.Normal, Ink, TextAnchor.UpperLeft);
            goalsText.lineSpacing = 1.26f;
            LayoutElement goalsLe = goalsText.gameObject.AddComponent<LayoutElement>();
            goalsLe.minHeight = 140f;

            // Breathing room between checklist and yellow sticky note
            newTodayGap = new GameObject("NewTodayGap");
            newTodayGap.transform.SetParent(paper, false);
            newTodayGap.AddComponent<RectTransform>();
            LayoutElement gapLe = newTodayGap.AddComponent<LayoutElement>();
            gapLe.minHeight = 10f;
            gapLe.preferredHeight = 10f;

            // New today sticky note
            newTodayObj = new GameObject("NewToday");
            newTodayObj.transform.SetParent(paper, false);
            RectTransform nRt = newTodayObj.AddComponent<RectTransform>();
            LayoutElement newTodayLe = newTodayObj.AddComponent<LayoutElement>();
            newTodayLe.minHeight = 76f;
            newTodayLe.preferredHeight = 82f;
            Image nImg = newTodayObj.AddComponent<Image>();
            nImg.color = new Color(0.99f, 0.90f, 0.52f, 1f);
            Shadow nsh = newTodayObj.AddComponent<Shadow>();
            nsh.effectColor = new Color(0f, 0f, 0f, 0.18f); nsh.effectDistance = new Vector2(2f, -3f);
            newTodayText = MakeText(nRt, uiFont, 16, FontStyle.Normal, new Color(0.28f, 0.20f, 0.06f, 1f), TextAnchor.MiddleLeft);
            Place(newTodayText.rectTransform, Vector2.zero, Vector2.one, new Vector2(18f, 6f), new Vector2(-14f, -6f));

            GameObject spacer = new GameObject("Spacer");
            spacer.transform.SetParent(paper, false);
            spacer.AddComponent<RectTransform>();
            spacer.AddComponent<LayoutElement>().flexibleHeight = 1f;

            Divider(paper);
            GameObject foot = Row(paper, 52f);
            RectTransform fRt = foot.GetComponent<RectTransform>();
            footerText = MakeText(fRt, uiFont, 14, FontStyle.Italic, InkMuted, TextAnchor.MiddleLeft);
            Place(footerText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-190f, 0f));
            GameObject btn = new GameObject("GotIt");
            btn.transform.SetParent(fRt, false);
            RectTransform btnRt = btn.AddComponent<RectTransform>();
            Place(btnRt, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-170f, 4f), new Vector2(0f, -4f));
            Image btnImg = btn.AddComponent<Image>();
            if (rounded != null) { btnImg.sprite = rounded; btnImg.type = Image.Type.Sliced; }
            btnImg.color = Wine;
            Button b = btn.AddComponent<Button>();
            b.targetGraphic = btnImg;
            b.onClick.AddListener(Close);
            btn.AddComponent<UIHoverFX>().Configure(1.04f);
            Text bt = MakeText(btnRt, uiFont, 17, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            bt.text = "GOT IT";
            Fill(bt.rectTransform);

            cGo.SetActive(false);
        }

        private GameObject Row(RectTransform parent, float h)
        {
            GameObject g = new GameObject("Row");
            g.transform.SetParent(parent, false);
            g.AddComponent<RectTransform>();
            LayoutElement le = g.AddComponent<LayoutElement>();
            le.preferredHeight = h; le.minHeight = h;
            return g;
        }

        private void Label(RectTransform parent, string text)
        {
            Text t = MakeText(parent, uiFont, 13, FontStyle.Bold, Wine, TextAnchor.MiddleLeft);
            t.text = text;
            t.gameObject.AddComponent<LayoutElement>().preferredHeight = 18f;
        }

        private static void Divider(RectTransform parent)
        {
            GameObject g = new GameObject("Divider");
            g.transform.SetParent(parent, false);
            g.AddComponent<RectTransform>();
            LayoutElement le = g.AddComponent<LayoutElement>();
            le.preferredHeight = 2f; le.minHeight = 2f;
            g.AddComponent<Image>().color = Rule;
        }

        private static Font LoadFont(string[] names, int size, Font fallback)
        {
            try { Font f = Font.CreateDynamicFontFromOSFont(names, size); if (f != null) return f; } catch { }
            return fallback;
        }

        private static void Fill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        private static void Place(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 offMin, Vector2 offMax)
        {
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = offMin; rt.offsetMax = offMax;
        }

        private static Text MakeText(RectTransform parent, Font font, int size, FontStyle style, Color col, TextAnchor align)
        {
            GameObject g = new GameObject("Text");
            g.transform.SetParent(parent, false);
            g.AddComponent<RectTransform>();
            Text t = g.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.fontStyle = style; t.color = col; t.alignment = align;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }
    }
}
