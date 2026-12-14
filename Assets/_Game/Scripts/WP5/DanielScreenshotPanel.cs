using System;
using UnityEngine;
using UnityEngine.UI;
using HealthFiles.WP4;

namespace HealthFiles.WP5
{
    /// <summary>
    /// WP5, Day 3 (Screenplay 3.7): spot the difference.
    /// Daniel's screenshot (left) beside the official San Rocco page (right). The player clicks the three changes on
    /// the screenshot: the date removed, "APPROVED for early disease detection" added, and the footer
    /// "VitaPulse is a wellness app, not a medical device" cropped off -> evidence screenshot_altered.
    /// Clicking a part that matches the official page only gives a short note (no penalty: looking is good).
    /// </summary>
    public class DanielScreenshotPanel : MonoBehaviour
    {
        public bool IsOpen => root != null && root.activeSelf;
        public bool Solved { get; private set; }

        private SofiaShift shift;
        private Action<string> toast;
        private Action onSolved;

        private GameObject root;
        private Text status;
        private Button doneButton;
        private readonly bool[] found = new bool[3];
        private readonly Image[] marks = new Image[3];

        private static readonly string[] ChangeNames =
        {
            "The date is gone (the official page says \"updated 14 Nov 2026\").",
            "\"APPROVED for early disease detection\" was added: it is not on the official page.",
            "The footer was cropped off: \"VitaPulse is a wellness app, not a medical device\"."
        };

        public static DanielScreenshotPanel Create(Transform canvasRoot, SofiaShift shift, Action<string> toast, Action onSolved)
        {
            GameObject go = new GameObject("DanielScreenshotPanel");
            go.transform.SetParent(canvasRoot, false);
            DanielScreenshotPanel p = go.AddComponent<DanielScreenshotPanel>();
            p.shift = shift;
            p.toast = toast;
            p.onSolved = onSolved;
            p.Build();
            return p;
        }

        public void Open()
        {
            root.SetActive(true);
            root.transform.SetAsLastSibling();
            WP4Audio.Play("paper_rustle", 0.5f);
        }

        public void Close()
        {
            root.SetActive(false);
        }

        private void ClickChange(int index)
        {
            if (Solved || found[index]) return;
            found[index] = true;
            marks[index].gameObject.SetActive(true);
            WP4Audio.Play("evidence_unlock", 0.5f);
            shift.AddRumor(-2f);
            int count = (found[0] ? 1 : 0) + (found[1] ? 1 : 0) + (found[2] ? 1 : 0);
            status.text = $"<b>Changes found: {count}/3</b>   " + ChangeNames[index];
            if (count == 3) Solve();
        }

        private void ClickSame(string what)
        {
            if (Solved) return;
            status.text = "That part matches the official page: " + what + ". Keep comparing.";
            WP4Audio.Play("ui_click", 0.4f);
        }

        private void Solve()
        {
            Solved = true;
            EvidenceManager.Instance?.AddEvidence("screenshot_altered");
            PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Reliability, 10);
            CampaignStateManager.Instance?.CompleteObjective("d3_difference");
            shift.AddRumor(-6f);
            WP4Audio.Play("objection_sting", 0.7f);
            toast("Evidence: Altered Approval Screenshot. Date removed, approval added, footer cropped.");
            doneButton.gameObject.SetActive(true);
        }

        // ------------------------------------------------------------------ UI

        private void Build()
        {
            RectTransform dim = WP4UI.MakePanel(transform, "DanielScreenshot", new Color(0f, 0f, 0f, 0.6f));
            WP4UI.Fill(dim);
            root = dim.gameObject;

            RectTransform window = WP4UI.MakePanel(dim, "Window", WP4UI.PaperBase);
            WP4UI.Center(window, new Vector2(1100f, 640f));
            RectTransform header = WP4UI.MakePanel(window, "Header", new Color(0.30f, 0.27f, 0.45f, 1f), false);
            WP4UI.TopBand(header, 44f);
            Text h = WP4UI.MakeText(header, "<b>SPOT THE DIFFERENCE</b>  ·  Click the three changes on Daniel's screenshot (left)",
                                    15, WP4UI.PaperWhite, TextAnchor.MiddleLeft);
            WP4UI.Fill(h.rectTransform, 14f);
            Button close = WP4UI.MakeButton(header, "✕", WP4UI.AccentBurgundy, Color.white, Close, 32f);
            Place(close.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(-26f, 0f), new Vector2(38f, 32f));

            BuildPage(window, -270f, "DANIEL'S SCREENSHOT  ·  shared 40,000 times", true);
            BuildPage(window, 270f, "OFFICIAL PAGE  ·  portal.sanrocco-hospital.it", false);

            RectTransform statusBox = WP4UI.MakePanel(window, "Status", new Color(0.90f, 0.87f, 0.80f, 1f), false);
            Place(statusBox, new Vector2(0.5f, 0f), new Vector2(-110f, 42f), new Vector2(840f, 56f));
            status = WP4UI.MakeText(statusBox, "<b>Changes found: 0/3</b>   Compare line by line: date, wording, what is missing.",
                                    14, WP4UI.InkPrimary, TextAnchor.MiddleLeft);
            WP4UI.Fill(status.rectTransform, 12f);

            doneButton = WP4UI.MakeButton(window, "Done: call Daniel", WP4UI.AccentSage, Color.white, () =>
            {
                Close();
                onSolved?.Invoke();
            }, 50f);
            Place(doneButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(430f, 42f), new Vector2(210f, 50f));
            doneButton.gameObject.SetActive(false);

            root.SetActive(false);
        }

        /// <summary>One mock web page. On the screenshot copy the changed parts are clickable.</summary>
        private void BuildPage(RectTransform window, float x, string caption, bool screenshot)
        {
            Text cap = WP4UI.MakeText(window, "<b>" + caption + "</b>", 13, WP4UI.InkMuted, TextAnchor.MiddleCenter);
            Place(cap.rectTransform, new Vector2(0.5f, 1f), new Vector2(x, -64f), new Vector2(520f, 24f));

            RectTransform page = WP4UI.MakePanel(window, screenshot ? "Screenshot" : "Official", Color.white, false);
            Place(page, new Vector2(0.5f, 1f), new Vector2(x, -300f), new Vector2(500f, 440f));

            RectTransform banner = WP4UI.MakePanel(page, "Banner", new Color(0.12f, 0.36f, 0.55f, 1f), false);
            WP4UI.TopBand(banner, 50f);
            Text bt = WP4UI.MakeText(banner, "<b>SR  SAN ROCCO HOSPITAL</b>", 16, Color.white, TextAnchor.MiddleLeft);
            WP4UI.Fill(bt.rectTransform, 14f);
            if (screenshot) MakeHotspot(banner, Vector2.zero, Vector2.zero, true, () => ClickSame("the hospital logo"));

            Text title = WP4UI.MakeText(page, "<b>Digital health apps: our guidance</b>", 17, WP4UI.InkPrimary, TextAnchor.MiddleLeft);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -78f), new Vector2(460f, 30f));
            if (screenshot) MakeHotspot(title.rectTransform, Vector2.zero, Vector2.zero, true, () => ClickSame("the title"));

            // Change 1: the date (on the official page only).
            Text date = WP4UI.MakeText(page, screenshot ? "" : "Updated 14 Nov 2026", 13, WP4UI.InkMuted, TextAnchor.MiddleLeft);
            Place(date.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -104f), new Vector2(460f, 20f));
            if (screenshot) marks[0] = MakeHotspot(date.rectTransform, Vector2.zero, Vector2.zero, false, () => ClickChange(0));

            // Change 2: the approval stamp (on the screenshot only).
            if (screenshot)
            {
                RectTransform stamp = WP4UI.MakePanel(page, "Stamp", new Color(0.12f, 0.55f, 0.30f, 1f), false);
                Place(stamp, new Vector2(0.5f, 1f), new Vector2(0f, -145f), new Vector2(440f, 42f));
                Text st = WP4UI.MakeText(stamp, "<b>✓ APPROVED for early disease detection</b>", 16, Color.white, TextAnchor.MiddleCenter);
                WP4UI.Fill(st.rectTransform);
                marks[1] = MakeHotspot(stamp, Vector2.zero, Vector2.zero, false, () => ClickChange(1));
            }

            Text body = WP4UI.MakeText(page,
                "Apps that claim to detect or diagnose disease are medical devices and need suitable scientific evidence " +
                "and a CE mark before they can make that claim. San Rocco Hospital has not approved or endorsed any sleep " +
                "or wellness app. A sleep score is not a diagnosis.",
                13, WP4UI.InkPrimary, TextAnchor.UpperLeft);
            Place(body.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, screenshot ? -245f : -200f), new Vector2(460f, 130f));
            if (screenshot)
            {
                // The screenshot keeps the text but in small grey print under the stamp: nobody reads it.
                body.color = new Color(0.55f, 0.55f, 0.55f, 1f);
                body.fontSize = 11;
                MakeHotspot(body.rectTransform, Vector2.zero, Vector2.zero, true, () => ClickSame("the small print"));
            }

            // Change 3: the footer (official page) / cropped edge (screenshot).
            RectTransform footer = WP4UI.MakePanel(page, "Footer", screenshot ? new Color(0.93f, 0.93f, 0.93f, 1f)
                                                                              : new Color(0.95f, 0.91f, 0.80f, 1f), false);
            Place(footer, new Vector2(0.5f, 0f), new Vector2(0f, screenshot ? 18f : 30f), new Vector2(500f, screenshot ? 36f : 60f));
            Text ft = WP4UI.MakeText(footer,
                screenshot ? "<i>(the image ends here)</i>"
                           : "<b>Note:</b> VitaPulse is a wellness app, not a medical device.",
                13, screenshot ? WP4UI.InkMuted : WP4UI.InkPrimary, TextAnchor.MiddleCenter);
            WP4UI.Fill(ft.rectTransform, 6f);
            if (screenshot) marks[2] = MakeHotspot(footer, Vector2.zero, Vector2.zero, false, () => ClickChange(2));
        }

        /// <summary>
        /// Invisible clickable area over a part of the screenshot. For a change it returns the red circle mark
        /// (hidden until found); for an unchanged part it returns null.
        /// </summary>
        private Image MakeHotspot(RectTransform over, Vector2 pad, Vector2 _, bool same, Action onClick)
        {
            RectTransform hs = WP4UI.MakePanel(over, "Hotspot", new Color(1f, 1f, 1f, 0.001f));
            hs.anchorMin = Vector2.zero;
            hs.anchorMax = Vector2.one;
            hs.offsetMin = new Vector2(-4f, -4f) - pad;
            hs.offsetMax = new Vector2(4f, 4f) + pad;
            Button b = hs.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => onClick());
            if (same) return null;

            // Red outline that appears when the change is found.
            RectTransform mark = WP4UI.MakeEmpty(hs, "FoundMark");
            mark.anchorMin = Vector2.zero;
            mark.anchorMax = Vector2.one;
            mark.offsetMin = mark.offsetMax = Vector2.zero;
            Image img = mark.gameObject.AddComponent<Image>();
            img.color = new Color(0.86f, 0.15f, 0.15f, 0.22f);
            img.raycastTarget = false;
            Outline o = mark.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.86f, 0.15f, 0.15f, 1f);
            o.effectDistance = new Vector2(3f, -3f);
            mark.gameObject.SetActive(false);
            return img;
        }

        private static void Place(RectTransform rt, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = offset;
        }
    }
}
