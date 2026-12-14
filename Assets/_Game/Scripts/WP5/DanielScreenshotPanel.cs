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
            GameObject go = new GameObject("DanielScreenshotPanel", typeof(RectTransform));
            go.transform.SetParent(canvasRoot, false);
            WP4UI.Fill(go.GetComponent<RectTransform>());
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
            RectTransform dim = WP4UI.MakePanel(transform, "DanielScreenshot", new Color(0f, 0f, 0f, 0.58f));
            WP4UI.Fill(dim);
            root = dim.gameObject;

            RectTransform window = WP4UI.MakePanel(dim, "Window", new Color(0.957f, 0.961f, 0.969f, 1f));
            WP4UI.Center(window, new Vector2(1140f, 640f));

            // Unified HealthWire Navy + Gold Sub-Header (matches DanielPortalPanel!)
            RectTransform header = WP4UI.MakePanel(window, "Header", new Color(0.137f, 0.196f, 0.271f, 1f), false);
            WP4UI.TopBand(header, 46f);
            RectTransform goldRule = WP4UI.MakePanel(header, "GoldRule", new Color(0.761f, 0.600f, 0.278f, 1f), false);
            goldRule.anchorMin = new Vector2(0f, 0f); goldRule.anchorMax = new Vector2(1f, 0f);
            goldRule.pivot = new Vector2(0.5f, 0f); goldRule.sizeDelta = new Vector2(0f, 2f);

            Text h = WP4UI.MakeText(header,
                "<b>SPOT THE DIFFERENCE</b>   <color=#E6D4B8>·  Click the 3 alterations on Daniel's screenshot (left)</color>",
                14, WP4UI.PaperWhite, TextAnchor.MiddleLeft);
            h.rectTransform.anchorMin = Vector2.zero; h.rectTransform.anchorMax = Vector2.one;
            h.rectTransform.offsetMin = new Vector2(18f, 2f); h.rectTransform.offsetMax = new Vector2(-112f, 0f);

            Button close = WP4UI.MakeButton(header, "✕ Close", new Color(0.388f, 0.122f, 0.173f, 1f), Color.white, Close, 30f, 13);
            Place(close.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(-54f, 1f), new Vector2(86f, 30f));

            // Responsive Side-by-Side Comparison Area
            RectTransform compareArea = WP4UI.MakeEmpty(window, "CompareArea");
            compareArea.anchorMin = Vector2.zero; compareArea.anchorMax = Vector2.one;
            compareArea.offsetMin = new Vector2(22f, 88f); compareArea.offsetMax = new Vector2(-22f, -60f);

            BuildPage(compareArea, 0f, 0.488f, "DANIEL'S SCREENSHOT  ·  SHARED 40,000 TIMES", true);
            BuildPage(compareArea, 0.512f, 1f, "OFFICIAL PAGE  ·  portal.sanrocco-hospital.it", false);

            // Bottom Unified Wine/Parchment Forensic Status Bar
            RectTransform footer = WP4UI.MakePanel(window, "FooterBorder", new Color(0.788f, 0.725f, 0.624f, 1f), false);
            footer.anchorMin = new Vector2(0f, 0f); footer.anchorMax = new Vector2(1f, 0f);
            footer.pivot = new Vector2(0.5f, 0f);
            footer.offsetMin = new Vector2(22f, 16f); footer.offsetMax = new Vector2(-22f, 74f);

            RectTransform footInner = WP4UI.MakePanel(footer, "FooterInner", new Color(0.961f, 0.941f, 0.902f, 1f), false);
            WP4UI.Fill(footInner, 1.5f);

            RectTransform accentStripe = WP4UI.MakePanel(footInner, "Stripe", new Color(0.388f, 0.122f, 0.173f, 1f), false);
            accentStripe.anchorMin = new Vector2(0f, 0f); accentStripe.anchorMax = new Vector2(0f, 1f);
            accentStripe.pivot = new Vector2(0f, 0.5f); accentStripe.sizeDelta = new Vector2(4f, 0f);

            status = WP4UI.MakeText(footInner,
                "<color=#631F2C><b>Changes found: 0/3</b></color>   Compare line by line: publication date, approval claims, and footer disclaimer.",
                14, WP4UI.InkPrimary, TextAnchor.MiddleLeft);
            status.rectTransform.anchorMin = Vector2.zero; status.rectTransform.anchorMax = Vector2.one;
            status.rectTransform.offsetMin = new Vector2(18f, 6f); status.rectTransform.offsetMax = new Vector2(-248f, -6f);

            doneButton = WP4UI.MakeButton(footInner, "Done: Call Daniel  →", new Color(0.122f, 0.353f, 0.271f, 1f), Color.white, () =>
            {
                Close();
                onSolved?.Invoke();
            }, 40f, 14);
            Place(doneButton.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(-118f, 0f), new Vector2(216f, 40f));
            doneButton.gameObject.SetActive(false);

            root.SetActive(false);
        }

        /// <summary>One mock web page. On the screenshot copy the changed parts are clickable.</summary>
        private void BuildPage(RectTransform parent, float xMin, float xMax, string caption, bool screenshot)
        {
            RectTransform col = WP4UI.MakeEmpty(parent, screenshot ? "ScreenshotCol" : "OfficialCol");
            col.anchorMin = new Vector2(xMin, 0f); col.anchorMax = new Vector2(xMax, 1f);
            col.offsetMin = Vector2.zero; col.offsetMax = Vector2.zero;

            // Clean Eyebrow Tag Bar above the page
            Color tagBg = screenshot ? new Color(0.388f, 0.122f, 0.173f, 1f) : new Color(0.110f, 0.333f, 0.533f, 1f);
            RectTransform tagBar = WP4UI.MakePanel(col, "TagBar", tagBg, false);
            WP4UI.TopBand(tagBar, 30f);
            Text cap = WP4UI.MakeText(tagBar, "<b>" + caption + "</b>", 11, Color.white, TextAnchor.MiddleLeft);
            cap.rectTransform.anchorMin = Vector2.zero; cap.rectTransform.anchorMax = Vector2.one;
            cap.rectTransform.offsetMin = new Vector2(12f, 0f); cap.rectTransform.offsetMax = new Vector2(-12f, 0f);

            // Outer Border Frame + Crisp White Document Sheet
            RectTransform border = WP4UI.MakePanel(col, "Frame", new Color(0.808f, 0.843f, 0.886f, 1f), false);
            border.anchorMin = Vector2.zero; border.anchorMax = Vector2.one;
            border.offsetMin = Vector2.zero; border.offsetMax = new Vector2(0f, -30f);

            RectTransform page = WP4UI.MakePanel(border, screenshot ? "Screenshot" : "Official", Color.white, false);
            WP4UI.Fill(page, 1.5f);

            // Hospital Banner (matches Ospedale San Rocco portal!)
            RectTransform banner = WP4UI.MakePanel(page, "Banner", new Color(0.110f, 0.333f, 0.533f, 1f), false);
            WP4UI.TopBand(banner, 52f);
            RectTransform crest = WP4UI.MakePanel(banner, "Crest", new Color(1f, 1f, 1f, 0.18f), false);
            Place(crest, new Vector2(0f, 0.5f), new Vector2(30f, 0f), new Vector2(32f, 32f));
            Text crestTxt = WP4UI.MakeText(crest, "<b>SR</b>", 14, Color.white, TextAnchor.MiddleCenter);
            WP4UI.Fill(crestTxt.rectTransform);
            Text bt = WP4UI.MakeText(banner, "<b>OSPEDALE SAN ROCCO</b>   <size=11><color=#CFE2F5>·  Patient Portal</color></size>", 14, Color.white, TextAnchor.MiddleLeft);
            bt.rectTransform.anchorMin = Vector2.zero; bt.rectTransform.anchorMax = Vector2.one;
            bt.rectTransform.offsetMin = new Vector2(56f, 0f); bt.rectTransform.offsetMax = new Vector2(-12f, 0f);
            if (screenshot) MakeHotspot(banner, Vector2.zero, Vector2.zero, true, () => ClickSame("the hospital header"));

            // Advisory Eyebrow + Title
            Text title = WP4UI.MakeText(page,
                "<size=10><color=#1C5588><b>OFFICIAL CLINICAL ADVISORY</b></color></size>\n<size=17><b>Digital health apps: our guidance</b></size>",
                16, new Color(0.078f, 0.153f, 0.231f, 1f), TextAnchor.MiddleLeft);
            title.rectTransform.anchorMin = new Vector2(0f, 1f); title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.offsetMin = new Vector2(22f, -110f); title.rectTransform.offsetMax = new Vector2(-22f, -64f);
            if (screenshot) MakeHotspot(title.rectTransform, Vector2.zero, Vector2.zero, true, () => ClickSame("the article title"));

            // Change 1: Publication Date (present on official page, scrubbed on screenshot)
            RectTransform dateBox = WP4UI.MakePanel(page, "DateRow", screenshot ? new Color(0.985f, 0.985f, 0.985f, 1f) : new Color(0.941f, 0.961f, 0.980f, 1f), false);
            dateBox.anchorMin = new Vector2(0f, 1f); dateBox.anchorMax = new Vector2(1f, 1f);
            dateBox.pivot = new Vector2(0.5f, 1f);
            dateBox.offsetMin = new Vector2(22f, -140f); dateBox.offsetMax = new Vector2(-22f, -114f);
            Text date = WP4UI.MakeText(dateBox, screenshot ? "" : "<b>Published / Updated:</b>  14 Nov 2026", 12, new Color(0.32f, 0.40f, 0.48f, 1f), TextAnchor.MiddleLeft);
            date.rectTransform.anchorMin = Vector2.zero; date.rectTransform.anchorMax = Vector2.one;
            date.rectTransform.offsetMin = new Vector2(10f, 0f); date.rectTransform.offsetMax = new Vector2(-10f, 0f);
            if (screenshot) marks[0] = MakeHotspot(dateBox, Vector2.zero, Vector2.zero, false, () => ClickChange(0));

            // Change 2: Fake Approval Stamp (added on screenshot only)
            if (screenshot)
            {
                RectTransform stamp = WP4UI.MakePanel(page, "Stamp", new Color(0.118f, 0.541f, 0.298f, 1f), false);
                stamp.anchorMin = new Vector2(0f, 1f); stamp.anchorMax = new Vector2(1f, 1f);
                stamp.pivot = new Vector2(0.5f, 1f);
                stamp.offsetMin = new Vector2(22f, -196f); stamp.offsetMax = new Vector2(-22f, -150f);
                Text st = WP4UI.MakeText(stamp, "<b>✓  APPROVED for early disease detection</b>", 15, Color.white, TextAnchor.MiddleCenter);
                WP4UI.Fill(st.rectTransform);
                marks[1] = MakeHotspot(stamp, Vector2.zero, Vector2.zero, false, () => ClickChange(1));
            }

            // Body Text
            Text body = WP4UI.MakeText(page,
                "Apps that claim to detect or diagnose disease are medical devices and need suitable scientific evidence " +
                "and a CE mark before they can make that claim. San Rocco Hospital has not approved or endorsed any sleep " +
                "or wellness app. A sleep score is not a diagnosis: if you are worried, talk to your GP.",
                screenshot ? 11 : 14,
                screenshot ? new Color(0.56f, 0.58f, 0.61f, 1f) : new Color(0.15f, 0.19f, 0.23f, 1f),
                TextAnchor.UpperLeft);
            body.lineSpacing = 1.25f;
            body.rectTransform.anchorMin = new Vector2(0f, 1f); body.rectTransform.anchorMax = new Vector2(1f, 1f);
            body.rectTransform.pivot = new Vector2(0.5f, 1f);
            body.rectTransform.offsetMin = new Vector2(22f, screenshot ? -335f : -300f);
            body.rectTransform.offsetMax = new Vector2(-22f, screenshot ? -210f : -156f);
            if (screenshot) MakeHotspot(body.rectTransform, Vector2.zero, Vector2.zero, true, () => ClickSame("the small print"));

            // Change 3: Footer Disclaimer (present on official page, cropped off on screenshot)
            RectTransform footer = WP4UI.MakePanel(page, "Footer",
                screenshot ? new Color(0.945f, 0.945f, 0.950f, 1f) : new Color(0.992f, 0.965f, 0.906f, 1f), false);
            footer.anchorMin = new Vector2(0f, 0f); footer.anchorMax = new Vector2(1f, 0f);
            footer.pivot = new Vector2(0.5f, 0f);
            footer.offsetMin = new Vector2(0f, 0f); footer.offsetMax = new Vector2(0f, screenshot ? 46f : 62f);

            if (!screenshot)
            {
                RectTransform fStripe = WP4UI.MakePanel(footer, "Stripe", new Color(0.761f, 0.600f, 0.278f, 1f), false);
                fStripe.anchorMin = new Vector2(0f, 0f); fStripe.anchorMax = new Vector2(0f, 1f);
                fStripe.pivot = new Vector2(0f, 0.5f); fStripe.sizeDelta = new Vector2(4f, 0f);
            }
            else
            {
                RectTransform cropLine = WP4UI.MakePanel(footer, "CropLine", new Color(0.78f, 0.78f, 0.80f, 1f), false);
                cropLine.anchorMin = new Vector2(0f, 1f); cropLine.anchorMax = new Vector2(1f, 1f);
                cropLine.pivot = new Vector2(0.5f, 1f); cropLine.sizeDelta = new Vector2(0f, 1.5f);
            }

            Text ft = WP4UI.MakeText(footer,
                screenshot ? "<i>—  image cropped here  —</i>"
                           : "<b>Official Note:</b> VitaPulse is a wellness app, not a medical device.",
                13, screenshot ? WP4UI.InkMuted : new Color(0.231f, 0.173f, 0.071f, 1f), TextAnchor.MiddleCenter);
            WP4UI.Fill(ft.rectTransform, 10f);
            if (screenshot) marks[2] = MakeHotspot(footer, Vector2.zero, Vector2.zero, false, () => ClickChange(2));
        }

        /// <summary>
        /// Invisible clickable area over a part of the screenshot. For a change it returns the red mark
        /// (hidden until found); for an unchanged part it returns null.
        /// </summary>
        private Image MakeHotspot(RectTransform over, Vector2 pad, Vector2 _, bool same, Action onClick)
        {
            RectTransform hs = WP4UI.MakePanel(over, "Hotspot", new Color(1f, 1f, 1f, 0.001f));
            hs.anchorMin = Vector2.zero;
            hs.anchorMax = Vector2.one;
            hs.offsetMin = new Vector2(-2f, -2f) - pad;
            hs.offsetMax = new Vector2(2f, 2f) + pad;
            Button b = hs.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => onClick());
            if (same) return null;

            // Crisp forensic highlight frame that appears when the alteration is spotted.
            RectTransform mark = WP4UI.MakeEmpty(hs, "FoundMark");
            mark.anchorMin = Vector2.zero;
            mark.anchorMax = Vector2.one;
            mark.offsetMin = mark.offsetMax = Vector2.zero;
            Image img = mark.gameObject.AddComponent<Image>();
            img.color = new Color(0.82f, 0.14f, 0.16f, 0.18f);
            img.raycastTarget = false;
            Outline o = mark.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.76f, 0.12f, 0.15f, 1f);
            o.effectDistance = new Vector2(2f, -2f);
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
