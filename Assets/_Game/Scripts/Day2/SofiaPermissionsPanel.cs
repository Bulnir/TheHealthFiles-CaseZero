using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles.Day2
{
    /// <summary>
    /// the privacy permission puzzle: Sofia's VitaPulse account settings, opened on the investigator's PC.
    ///
    /// Story: Sofia pressed "Allow All". VitaPulse's stated feature is a personal health diary that uses
    /// manually entered or user-selected health records. The player keeps only what that feature needs
    /// (Selected health data) and turns off Contacts, continuous precise Location and Microphone.
    ///
    /// Each row shows VitaPulse's own justification and a plea from Vito, VitaPulse's chatbot (v2 design).
    /// Feedback is personalised: Guided players are told exactly which setting is wrong,
    /// Independent/Balanced players only get the number of wrong settings.
    /// </summary>
    public class SofiaPermissionsPanel : MonoBehaviour
    {
        private class PermissionRow
        {
            public string Name;
            public string VitaPulseReason;
            public string VitoPlea;
            public string WhyAnswer;   // explanation shown when this row is wrong
            public bool Needed;        // the correct final state
            public bool IsOn = true;   // Sofia pressed "Allow All"
            public Image SwitchImage;
            public Text SwitchLabel;
            public Text RowText;
        }

        /// <summary>Vito's plea when a permission is switched off (the Companion app shows it on the PC).</summary>
        public event Action<string> OnVitoPlea;

        /// <summary>When true, the pleas are not printed in the rows (Vito says them in his own app).</summary>
        public bool PleasInCompanion { get; set; }

        public bool IsSolved => solved;

        private RectTransform phoneWindow;
        private Text headerTitle;

        /// <summary>Sofia's own phone (narrow phone frame, phone settings header) instead of a web page.</summary>
        public void SetPhoneLook(bool phone)
        {
            if (phoneWindow != null)
            {
                phoneWindow.sizeDelta = phone ? new Vector2(470f, 640f) : new Vector2(640f, 600f);
                Outline o = phoneWindow.GetComponent<Outline>() ?? phoneWindow.gameObject.AddComponent<Outline>();
                o.effectColor = phone ? new Color(0.08f, 0.08f, 0.10f, 1f) : new Color(0f, 0f, 0f, 0f);
                o.effectDistance = phone ? new Vector2(9f, -9f) : Vector2.zero;
            }
            if (headerTitle != null)
                headerTitle.text = phone
                    ? "<b>Settings  ›  Apps  ›  VitaPulse</b>\n<size=13>Sofia's phone  ·  App permissions</size>"
                    : "<b>VitaPulse  ·  Account settings  ·  Permissions</b>\n<size=13>Sofia Romano</size>";
        }

        private readonly List<PermissionRow> rows = new List<PermissionRow>();
        private Text feedbackText;
        private Action onSolved;
        private Action onMistake;
        private bool solved;
        private Text leakText;
        private float leakedItems;

        /// <summary>How many data points leaked before the permissions were fixed (for the shift slip).</summary>
        public int LeakedDataPoints => (int)leakedItems;

        public static SofiaPermissionsPanel Create(Transform canvasRoot)
        {
            RectTransform dim = CaseUI.MakePanel(canvasRoot, "SofiaPermissionsPanel", new Color(0f, 0f, 0f, 0.6f));
            CaseUI.Fill(dim);
            SofiaPermissionsPanel panel = dim.gameObject.AddComponent<SofiaPermissionsPanel>();
            panel.Build(dim);
            dim.gameObject.SetActive(false);
            return panel;
        }

        /// <param name="solvedCallback">Called once when only the needed permission is left on.</param>
        /// <param name="mistakeCallback">Called each time the player saves a wrong combination.</param>
        public void Open(Action solvedCallback, Action mistakeCallback)
        {
            onSolved = solvedCallback;
            onMistake = mistakeCallback;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            foreach (PermissionRow r in rows) RefreshRowText(r);
            if (!solved)
            {
                feedbackText.color = CaseUI.PaperWhite;
                feedbackText.text = "VitaPulse's feature: a personal health diary. You type in or choose the health records you want to track.";
            }
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        private void Build(RectTransform root)
        {
            rows.Add(new PermissionRow
            {
                Name = "Selected health data",
                VitaPulseReason = "Read the health records you choose to add to your diary.",
                VitoPlea = "Vito: \"This one is my favourite! It's literally what I'm for!\"",
                WhyAnswer = "The diary cannot work without the health records you choose to add. Keep this one on.",
                Needed = true
            });
            rows.Add(new PermissionRow
            {
                Name = "Contacts",
                VitaPulseReason = "Find friends who also use VitaPulse.",
                VitoPlea = "Vito: \"Health is better with friends! Pleeease?\"",
                WhyAnswer = "A personal diary does not need your friends' names and numbers.",
                Needed = false
            });
            rows.Add(new PermissionRow
            {
                Name = "Precise location (always)",
                VitaPulseReason = "Personalise tips to where you are, all day.",
                VitoPlea = "Vito: \"I just like knowing where you are! For your health! :)\"",
                WhyAnswer = "Writing a diary entry does not need your exact location around the clock.",
                Needed = false
            });
            rows.Add(new PermissionRow
            {
                Name = "Microphone",
                VitaPulseReason = "Improve our services with audio analysis.",
                VitoPlea = "Vito: \"Microphone helps me hear your heartbeat! Probably!\"",
                WhyAnswer = "Nothing in a typed health diary needs to listen to you.",
                Needed = false
            });

            // VitaPulse's web account settings, opened on your PC (Sofia sits next to you). Named "Window" so
            // PcScreenHost can put it on the HealthOS desktop.
            RectTransform phone = CaseUI.MakePanel(root, "Window", CaseUI.PhoneBg);
            CaseUI.Center(phone, new Vector2(640f, 600f)); // fits the HealthOS desktop above the taskbar

            RectTransform header = CaseUI.MakeEmpty(phone, "Header");
            CaseUI.TopBand(header, 76f);
            Text title = CaseUI.MakeText(header, "<b>Settings  ›  Apps  ›  VitaPulse</b>\n<size=13>Sofia's phone  ·  App permissions</size>",
                                        18, CaseUI.PaperWhite, TextAnchor.MiddleLeft);
            headerTitle = title;
            phoneWindow = phone;
            CaseUI.Fill(title.rectTransform, 18f);

            // Vito, VitaPulse's chatbot, watching from the corner while he pleads on each row
            Texture2D vitoTex = Resources.Load<Texture2D>("Portraits/Avatars/vito");
            if (vitoTex != null)
            {
                GameObject vitoGo = new GameObject("Vito", typeof(RectTransform));
                vitoGo.transform.SetParent(header, false);
                RawImage vito = vitoGo.AddComponent<RawImage>();
                vito.texture = vitoTex;
                vito.raycastTarget = false;
                RectTransform vr = vito.rectTransform;
                vr.anchorMin = vr.anchorMax = new Vector2(1f, 0.5f);
                vr.pivot = new Vector2(1f, 0.5f);
                vr.sizeDelta = new Vector2(54f, 54f);
                vr.anchoredPosition = new Vector2(-14f, 0f);
            }

            // Rows
            RectTransform list = CaseUI.MakeEmpty(phone, "List");
            list.anchorMin = new Vector2(0f, 0f);
            list.anchorMax = new Vector2(1f, 1f);
            list.offsetMin = new Vector2(14f, 170f);
            list.offsetMax = new Vector2(-14f, -106f);
            CaseUI.AddVertical(list.gameObject, 8, 0);

            foreach (PermissionRow row in rows)
            {
                BuildRow(list, row);
            }

            // Live "data leak" counter: grows while unnecessary permissions are on (urgency)
            leakText = CaseUI.MakeText(phone, "", 13, new Color(1f, 0.55f, 0.5f, 1f), TextAnchor.MiddleLeft);
            RectTransform lt = leakText.rectTransform;
            lt.anchorMin = new Vector2(0f, 1f);
            lt.anchorMax = new Vector2(1f, 1f);
            lt.pivot = new Vector2(0.5f, 1f);
            lt.offsetMin = new Vector2(18f, -100f);
            lt.offsetMax = new Vector2(-18f, -76f);

            // Feedback + save
            feedbackText = CaseUI.MakeText(phone, "", 13, CaseUI.PaperWhite);
            RectTransform fb = feedbackText.rectTransform;
            fb.anchorMin = new Vector2(0f, 0f);
            fb.anchorMax = new Vector2(1f, 0f);
            fb.pivot = new Vector2(0.5f, 0f);
            fb.offsetMin = new Vector2(18f, 66f);
            fb.offsetMax = new Vector2(-18f, 164f);

            RectTransform buttons = CaseUI.MakeEmpty(phone, "Buttons");
            CaseUI.BottomBand(buttons, 40f, 16f);
            buttons.offsetMin = new Vector2(18f, buttons.offsetMin.y);
            buttons.offsetMax = new Vector2(-18f, buttons.offsetMax.y);
            CaseUI.AddHorizontal(buttons.gameObject, 10);
            CaseUI.MakeButton(buttons, "Close", CaseUI.PhoneCard, CaseUI.PaperWhite, Close, 40f);
            CaseUI.MakeButton(buttons, "Save settings", CaseUI.SwitchOn, Color.white, CheckAnswer, 40f);

            // Small print at the very bottom: a hidden Clickora clue for curious players.
            Text footer = CaseUI.MakeText(phone, "© 2026 VitaPulse Health S.r.l.  ·  Partner data programme managed by Clickora Media Ltd  ·  Terms",
                                         10, new Color(0.70f, 0.72f, 0.78f, 1f), TextAnchor.MiddleCenter);
            RectTransform ft = footer.rectTransform;
            ft.anchorMin = new Vector2(0f, 0f); ft.anchorMax = new Vector2(1f, 0f); ft.pivot = new Vector2(0.5f, 0f);
            ft.offsetMin = new Vector2(18f, 1f); ft.offsetMax = new Vector2(-18f, 15f);
            HealthFiles.PC.ClueHotspot.Attach(footer.gameObject, HealthFiles.PC.ClickoraClues.D2AccountFooter);
        }

        private void RefreshRowText(PermissionRow row)
        {
            if (row.RowText == null) return;
            row.RowText.text = PleasInCompanion
                ? $"<b>{row.Name}</b>\n<size=12>VitaPulse says: {row.VitaPulseReason}</size>"
                : $"<b>{row.Name}</b>\n<size=12>VitaPulse: {row.VitaPulseReason}</size>\n<size=12><i>{row.VitoPlea}</i></size>";
        }

        private void BuildRow(Transform parent, PermissionRow row)
        {
            RectTransform card = CaseUI.MakePanel(parent, "Row_" + row.Name, CaseUI.PhoneCard);
            CaseUI.SetLayout(card.gameObject, 74f);

            Text texts = CaseUI.MakeText(card,
                $"<b>{row.Name}</b>\n<size=12>VitaPulse: {row.VitaPulseReason}</size>\n<size=12><i>{row.VitoPlea}</i></size>",
                15, CaseUI.PaperWhite);
            row.RowText = texts;
            RectTransform tr = texts.rectTransform;
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = new Vector2(12f, 6f);
            tr.offsetMax = new Vector2(-96f, -6f);

            // The switch is a button that flips ON / OFF.
            Button sw = CaseUI.MakeButton(card, "ON", CaseUI.SwitchOn, Color.white, null, 34f, 14);
            RectTransform swRt = sw.GetComponent<RectTransform>();
            swRt.anchorMin = swRt.anchorMax = new Vector2(1f, 0.5f);
            swRt.pivot = new Vector2(1f, 0.5f);
            swRt.sizeDelta = new Vector2(72f, 34f);
            swRt.anchoredPosition = new Vector2(-12f, 0f);
            row.SwitchImage = sw.GetComponent<Image>();
            row.SwitchLabel = sw.GetComponentInChildren<Text>();
            sw.onClick.AddListener(() =>
            {
                if (solved) return;
                row.IsOn = !row.IsOn;
                RefreshSwitch(row);
                CaseAudio.Play("ui_click", 0.5f);
                if (!row.IsOn && !string.IsNullOrEmpty(row.VitoPlea))
                    OnVitoPlea?.Invoke(row.VitoPlea.Replace("Vito: ", "").Trim('"'));
            });
            RefreshSwitch(row);
        }

        private void Update()
        {
            if (solved || leakText == null) return;
            int extra = rows.FindAll(r => r.IsOn && !r.Needed).Count;
            leakedItems += extra * 1.7f * Time.deltaTime * SofiaShift.CurrentTimeScale;
            leakText.text = extra > 0
                ? $"Shared with \"partners\" so far: {(int)leakedItems} data points  (+{extra} sources active)"
                : $"Shared with \"partners\" so far: {(int)leakedItems} data points  (no extra sources)";
        }

        private static void RefreshSwitch(PermissionRow row)
        {
            row.SwitchImage.color = row.IsOn ? CaseUI.SwitchOn : CaseUI.SwitchOff;
            row.SwitchLabel.text = row.IsOn ? "ON" : "OFF";
        }

        private void CheckAnswer()
        {
            if (solved) { Close(); return; }

            List<PermissionRow> wrong = rows.FindAll(r => r.IsOn != r.Needed);
            if (wrong.Count == 0)
            {
                solved = true;
                feedbackText.color = CaseUI.SwitchOn;
                feedbackText.text = "<b>Saved.</b> VitaPulse now only gets the health records Sofia chooses to add. " +
                                    "Grant permissions because a feature needs them, not because an app asks.";
                CaseAudio.Play("evidence_unlock", 0.8f);
                onSolved?.Invoke();
                return;
            }

            CaseAudio.Play("wrong_buzz", 0.6f);
            onMistake?.Invoke();

            bool guided = PersonalizationManager.Instance != null &&
                          PersonalizationManager.Instance.IsGuidedMode(DhliDomain.Privacy);
            feedbackText.color = new Color(1f, 0.75f, 0.45f, 1f);
            if (guided)
            {
                // Guided: name the first wrong setting and explain why.
                feedbackText.text = $"<b>Not yet.</b> Look at \"{wrong[0].Name}\": {wrong[0].WhyAnswer}";
            }
            else
            {
                // Balanced / Independent: only say how many settings are still wrong.
                string s = wrong.Count == 1 ? "setting doesn't" : "settings don't";
                feedbackText.text = $"<b>Not yet.</b> {wrong.Count} {s} match what a personal health diary needs.";
            }
        }
    }
}
