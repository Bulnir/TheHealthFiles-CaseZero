using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles
{
    /// <summary>
    /// Day 0 end-of-day summary: evening background (slow Ken Burns) + parchment card that "builds itself"
    /// (case files with stamps, count-up stats, skill badges, profile bars, CERTIFIED seal).
    /// Hosted inside DayTransitionController's overlay canvas.
    /// </summary>
    public class Day0SummaryScreen : MonoBehaviour
    {
        private static readonly Color Parchment = new Color(0.955f, 0.930f, 0.875f, 0.99f);
        private static readonly Color ParchmentDeep = new Color(0.905f, 0.865f, 0.790f, 1f);
        private static readonly Color Border = new Color(0.62f, 0.52f, 0.38f, 1f);
        private static readonly Color Wine = new Color(0.388f, 0.122f, 0.173f, 1f);
        private static readonly Color Gold = new Color(0.80f, 0.63f, 0.28f, 1f);
        private static readonly Color Ink = new Color(0.12f, 0.09f, 0.10f, 1f);
        private static readonly Color InkMuted = new Color(0.40f, 0.33f, 0.31f, 1f);
        private static readonly Color StampGreen = new Color(0.11f, 0.45f, 0.31f, 1f);
        private static readonly Color StampAmber = new Color(0.72f, 0.45f, 0.10f, 1f);
        private static readonly Color StampRed = new Color(0.62f, 0.16f, 0.18f, 1f);

        private RectTransform root;
        private RawImage background;
        private RectTransform backgroundRect;
        private CanvasGroup rootGroup;
        private RectTransform cardRect;
        private CanvasGroup cardGroup;

        private Text subtitleText;
        private readonly RectTransform[] caseCards = new RectTransform[3];
        private readonly CanvasGroup[] caseGroups = new CanvasGroup[3];
        private readonly RectTransform[] caseStamps = new RectTransform[3];
        private readonly Text[] caseStampTexts = new Text[3];
        private readonly Image[] caseStampBgs = new Image[3];
        private readonly Text[] caseNoteTexts = new Text[3];
        private readonly Text[] statValues = new Text[4];
        private readonly CanvasGroup[] statGroups = new CanvasGroup[4];
        private readonly Image[] badgeBgs = new Image[5];
        private readonly Text[] badgeTexts = new Text[5];
        private readonly CanvasGroup[] badgeGroups = new CanvasGroup[5];
        private readonly Image[] profileFills = new Image[3];
        private readonly Text[] profileLabels = new Text[3];
        private Text profileModeText;
        private CanvasGroup footerGroup;
        private RectTransform sealRect;
        private CanvasGroup sealGroup;
        private Button continueBtn;
        private CanvasGroup continueGroup;

        private Font uiFont;
        private Font headingFont;
        private bool fastForward;
        private bool continueClicked;
        private float kenBurnsT;

        public bool IsShowing => root != null && root.gameObject.activeSelf;

        public void Build(Transform parent)
        {
            if (root != null) return;
            Font fallback = Case01Palette.LoadCrispFont();
            uiFont = LoadFont(new[] { "Segoe UI", "Calibri", "Arial" }, 16, fallback);
            headingFont = LoadFont(new[] { "Georgia", "Cambria", "Times New Roman" }, 22, uiFont);
            Sprite rounded = Case01IconLibrary.CrispCardSprite;

            GameObject r = new GameObject("Day0SummaryScreen");
            r.transform.SetParent(parent, false);
            root = r.AddComponent<RectTransform>();
            Fill(root);
            rootGroup = r.AddComponent<CanvasGroup>();

            // Background image (slow Ken Burns zoom)
            GameObject bgMask = new GameObject("BgMask");
            bgMask.transform.SetParent(root, false);
            RectTransform bmRt = bgMask.AddComponent<RectTransform>();
            Fill(bmRt);
            bgMask.AddComponent<RectMask2D>();
            GameObject bg = new GameObject("Background");
            bg.transform.SetParent(bmRt, false);
            backgroundRect = bg.AddComponent<RectTransform>();
            Fill(backgroundRect);
            background = bg.AddComponent<RawImage>();
            background.raycastTarget = false;
            AspectRatioFitter arf = bg.AddComponent<AspectRatioFitter>();
            arf.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            arf.aspectRatio = 16f / 9f;

            // Dark vignette + bottom gradient for readability
            GameObject vig = new GameObject("Vignette");
            vig.transform.SetParent(root, false);
            RectTransform vRt = vig.AddComponent<RectTransform>();
            Fill(vRt);
            RawImage vImg = vig.AddComponent<RawImage>();
            vImg.texture = BuildVignette(128);
            vImg.raycastTarget = false;

            // Click-anywhere = fast forward
            GameObject hit = new GameObject("FastForwardHit");
            hit.transform.SetParent(root, false);
            RectTransform hRt = hit.AddComponent<RectTransform>();
            Fill(hRt);
            Image hImg = hit.AddComponent<Image>();
            hImg.color = new Color(0f, 0f, 0f, 0.001f);
            Button hBtn = hit.AddComponent<Button>();
            hBtn.transition = Selectable.Transition.None;
            hBtn.onClick.AddListener(() => fastForward = true);

            BuildCard(rounded);
            r.SetActive(false);
        }

        private void BuildCard(Sprite rounded)
        {
            GameObject c = new GameObject("SummaryCard");
            c.transform.SetParent(root, false);
            cardRect = c.AddComponent<RectTransform>();
            cardRect.anchorMin = cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.sizeDelta = new Vector2(1120f, 700f);
            cardGroup = c.AddComponent<CanvasGroup>();
            Image cBg = c.AddComponent<Image>();
            if (rounded != null) { cBg.sprite = rounded; cBg.type = Image.Type.Sliced; }
            cBg.color = Parchment;
            Outline ol = c.AddComponent<Outline>();
            ol.effectColor = Gold; ol.effectDistance = new Vector2(2.5f, -2.5f);
            Shadow sh = c.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.55f); sh.effectDistance = new Vector2(0f, -10f);

            // Header
            Text eyebrow = MakeText(cardRect, uiFont, 14, FontStyle.Bold, Wine, TextAnchor.UpperLeft);
            eyebrow.text = "MONDAY  ·  DAY 0";
            Place(eyebrow.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(44f, -52f), new Vector2(-260f, -28f));
            Text title = MakeText(cardRect, headingFont, 38, FontStyle.Bold, Ink, TextAnchor.UpperLeft);
            title.text = "First Day Complete";
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(44f, -100f), new Vector2(-260f, -50f));
            subtitleText = MakeText(cardRect, headingFont, 19, FontStyle.Italic, InkMuted, TextAnchor.UpperLeft);
            Place(subtitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(46f, -132f), new Vector2(-260f, -102f));
            MakeRule(cardRect, new Vector2(44f, -146f), new Vector2(-44f, -144f), Border);

            // Seal (top-right)
            GameObject seal = new GameObject("CertifiedSeal");
            seal.transform.SetParent(cardRect, false);
            sealRect = seal.AddComponent<RectTransform>();
            sealRect.anchorMin = sealRect.anchorMax = new Vector2(1f, 1f);
            sealRect.sizeDelta = new Vector2(196f, 84f);
            sealRect.anchoredPosition = new Vector2(-138f, -78f);
            sealRect.localRotation = Quaternion.Euler(0f, 0f, -8f);
            sealGroup = seal.AddComponent<CanvasGroup>();
            Image sBg = seal.AddComponent<Image>();
            sBg.color = new Color(Wine.r, Wine.g, Wine.b, 0.08f);
            Outline sOl = seal.AddComponent<Outline>();
            sOl.effectColor = Wine; sOl.effectDistance = new Vector2(3f, -3f);
            Text sTxt = MakeText(sealRect, headingFont, 28, FontStyle.Bold, Wine, TextAnchor.MiddleCenter);
            sTxt.text = "CERTIFIED";
            Fill(sTxt.rectTransform);

            // Practice cases
            Text casesHdr = MakeText(cardRect, uiFont, 13, FontStyle.Bold, Wine, TextAnchor.MiddleLeft);
            casesHdr.text = "YOUR PRACTICE CASES";
            Place(casesHdr.rectTransform, new Vector2(0f, 1f), new Vector2(0.6f, 1f), new Vector2(44f, -176f), new Vector2(0f, -154f));
            for (int i = 0; i < 3; i++) BuildCaseCard(i, rounded);

            // Stats row (right column)
            Text statsHdr = MakeText(cardRect, uiFont, 13, FontStyle.Bold, Wine, TextAnchor.MiddleLeft);
            statsHdr.text = "TODAY IN NUMBERS";
            Place(statsHdr.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(44f, -380f), new Vector2(-44f, -356f));
            string[] statNames = { "cases solved", "claims checked", "red flags found", "pop-ups dodged" };
            for (int i = 0; i < 4; i++) BuildStat(i, statNames[i], rounded);

            // Skill badges
            Text skillHdr = MakeText(cardRect, uiFont, 13, FontStyle.Bold, Wine, TextAnchor.MiddleLeft);
            skillHdr.text = "SKILLS LEARNED";
            Place(skillHdr.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(44f, -488f), new Vector2(-44f, -464f));
            string[] skills = { "Spot fake addresses", "Check claims", "Stamp verdicts", "Dodge pop-ups", "Verify updates" };
            for (int i = 0; i < 5; i++) BuildBadge(i, skills[i], rounded);

            // Footer: profile + tonight/tomorrow + continue
            GameObject foot = new GameObject("Footer");
            foot.transform.SetParent(cardRect, false);
            RectTransform fRt = foot.AddComponent<RectTransform>();
            Place(fRt, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(44f, 24f), new Vector2(-44f, 150f));
            footerGroup = foot.AddComponent<CanvasGroup>();
            MakeRule(fRt, new Vector2(0f, 124f), new Vector2(0f, 126f), Border, true);

            profileModeText = MakeText(fRt, uiFont, 14, FontStyle.Bold, Ink, TextAnchor.MiddleLeft);
            Place(profileModeText.rectTransform, new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 88f), new Vector2(0f, 116f));
            string[] pNames = { "Reliability", "Privacy", "Navigation" };
            for (int i = 0; i < 3; i++)
            {
                float y = 62f - i * 26f;
                profileLabels[i] = MakeText(fRt, uiFont, 13, FontStyle.Normal, InkMuted, TextAnchor.MiddleLeft);
                profileLabels[i].text = pNames[i];
                Place(profileLabels[i].rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, y), new Vector2(110f, y + 20f));
                GameObject track = new GameObject("Track" + i);
                track.transform.SetParent(fRt, false);
                RectTransform tRt = track.AddComponent<RectTransform>();
                Place(tRt, new Vector2(0f, 0f), new Vector2(0.42f, 0f), new Vector2(116f, y + 5f), new Vector2(0f, y + 15f));
                track.AddComponent<Image>().color = new Color(0.80f, 0.74f, 0.64f, 1f);
                GameObject fill = new GameObject("Fill");
                fill.transform.SetParent(tRt, false);
                RectTransform flRt = fill.AddComponent<RectTransform>();
                flRt.anchorMin = Vector2.zero; flRt.anchorMax = new Vector2(0f, 1f);
                flRt.offsetMin = Vector2.zero; flRt.offsetMax = Vector2.zero;
                profileFills[i] = fill.AddComponent<Image>();
                profileFills[i].color = i == 0 ? StampAmber : (i == 1 ? Wine : StampGreen);
            }

            Text tonight = MakeText(fRt, uiFont, 15, FontStyle.Normal, Ink, TextAnchor.UpperLeft);
            tonight.text = "<b><color=#631F2C>TONIGHT</color></b>   VitaPulse passes a million downloads\n" +
                           "<b><color=#631F2C>TOMORROW</color></b>   Alex Moretti, your first real case";
            tonight.lineSpacing = 1.35f;
            Place(tonight.rectTransform, new Vector2(0.48f, 0f), new Vector2(1f, 0f), new Vector2(0f, 62f), new Vector2(0f, 116f));

            continueBtn = MakeButton(fRt, "START DAY 1", Wine, Color.white, rounded, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.6f);
                continueClicked = true;
            });
            RectTransform cbRt = continueBtn.GetComponent<RectTransform>();
            Place(cbRt, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-250f, 0f), new Vector2(0f, 50f));
            continueGroup = continueBtn.gameObject.AddComponent<CanvasGroup>();
        }

        private void BuildCaseCard(int i, Sprite rounded)
        {
            GameObject cc = new GameObject("Case" + i);
            cc.transform.SetParent(cardRect, false);
            RectTransform rt = cc.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(330f, 156f);
            rt.anchoredPosition = new Vector2(44f + i * 350f, -202f);
            caseCards[i] = rt;
            caseGroups[i] = cc.AddComponent<CanvasGroup>();
            Image bg = cc.AddComponent<Image>();
            if (rounded != null) { bg.sprite = rounded; bg.type = Image.Type.Sliced; }
            bg.color = ParchmentDeep;
            Outline ol = cc.AddComponent<Outline>();
            ol.effectColor = Border; ol.effectDistance = new Vector2(1.5f, -1.5f);

            // manila tab
            GameObject tab = new GameObject("Tab");
            tab.transform.SetParent(rt, false);
            RectTransform tRt = tab.AddComponent<RectTransform>();
            Place(tRt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -4f), new Vector2(130f, 18f));
            tab.AddComponent<Image>().color = new Color(0.86f, 0.78f, 0.60f, 1f);
            Text tTxt = MakeText(tRt, uiFont, 11, FontStyle.Bold, InkMuted, TextAnchor.MiddleCenter);
            tTxt.text = "PRACTICE " + (i + 1);
            Fill(tTxt.rectTransform);

            Text name = MakeText(rt, headingFont, 19, FontStyle.Bold, Ink, TextAnchor.UpperLeft);
            name.text = i < Day0TrainingData.Files.Length ? Day0TrainingData.Files[i].siteHeader : "Practice " + (i + 1);
            Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -56f), new Vector2(-12f, -24f));

            // stamp
            GameObject st = new GameObject("Stamp");
            st.transform.SetParent(rt, false);
            caseStamps[i] = st.AddComponent<RectTransform>();
            caseStamps[i].anchorMin = caseStamps[i].anchorMax = new Vector2(0.5f, 0.5f);
            caseStamps[i].sizeDelta = new Vector2(230f, 44f);
            caseStamps[i].anchoredPosition = new Vector2(0f, -14f);
            caseStamps[i].localRotation = Quaternion.Euler(0f, 0f, -6f);
            caseStampBgs[i] = st.AddComponent<Image>();
            Outline sOl = st.AddComponent<Outline>();
            sOl.effectDistance = new Vector2(2.5f, -2.5f);
            caseStampTexts[i] = MakeText(caseStamps[i], uiFont, 18, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            Fill(caseStampTexts[i].rectTransform);

            caseNoteTexts[i] = MakeText(rt, uiFont, 13, FontStyle.Italic, InkMuted, TextAnchor.LowerLeft);
            Place(caseNoteTexts[i].rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(16f, 8f), new Vector2(-12f, 30f));
        }

        private void BuildStat(int i, string label, Sprite rounded)
        {
            GameObject s = new GameObject("Stat" + i);
            s.transform.SetParent(cardRect, false);
            RectTransform rt = s.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(246f, 70f);
            rt.anchoredPosition = new Vector2(44f + i * 262f, -390f);
            statGroups[i] = s.AddComponent<CanvasGroup>();
            Image bg = s.AddComponent<Image>();
            if (rounded != null) { bg.sprite = rounded; bg.type = Image.Type.Sliced; }
            bg.color = new Color(1f, 1f, 1f, 0.45f);
            Outline ol = s.AddComponent<Outline>();
            ol.effectColor = new Color(Border.r, Border.g, Border.b, 0.6f); ol.effectDistance = new Vector2(1f, -1f);
            statValues[i] = MakeText(rt, headingFont, 34, FontStyle.Bold, Wine, TextAnchor.MiddleLeft);
            Place(statValues[i].rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(16f, 0f), new Vector2(96f, 0f));
            Text l = MakeText(rt, uiFont, 14, FontStyle.Normal, InkMuted, TextAnchor.MiddleLeft);
            l.text = label;
            Place(l.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(98f, 0f), new Vector2(-8f, 0f));
        }

        private void BuildBadge(int i, string label, Sprite rounded)
        {
            GameObject b = new GameObject("Badge" + i);
            b.transform.SetParent(cardRect, false);
            RectTransform rt = b.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(196f, 38f);
            rt.anchoredPosition = new Vector2(44f + i * 208f, -498f);
            badgeGroups[i] = b.AddComponent<CanvasGroup>();
            badgeBgs[i] = b.AddComponent<Image>();
            if (rounded != null) { badgeBgs[i].sprite = rounded; badgeBgs[i].type = Image.Type.Sliced; }
            badgeTexts[i] = MakeText(rt, uiFont, 14, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            badgeTexts[i].text = label;
            Fill(badgeTexts[i].rectTransform);
        }

        // =========================================================================
        // PLAY
        // =========================================================================

        public IEnumerator Play(Day0Summary s, Action onContinue)
        {
            if (s == null) s = new Day0Summary();
            fastForward = false;
            continueClicked = false;
            root.gameObject.SetActive(true);
            root.SetAsLastSibling();

            Texture2D tex = Resources.Load<Texture2D>("Backgrounds/day0_evening_exit");
            if (tex == null) tex = Resources.Load<Texture2D>("Intro/slide_5");
            background.texture = tex;
            background.color = tex != null ? Color.white : new Color(0.10f, 0.08f, 0.12f, 1f);
            if (tex != null)
            {
                AspectRatioFitter arf = background.GetComponent<AspectRatioFitter>();
                if (arf != null) arf.aspectRatio = (float)tex.width / Mathf.Max(1, tex.height);
            }
            kenBurnsT = 0f;

            Populate(s);
            HideAllForIntro();

            // Background fades in
            yield return Fade(rootGroup, 0f, 1f, 0.9f);

            // Card slides up
            cardGroup.alpha = 0f;
            yield return Tween(0.45f, t =>
            {
                cardGroup.alpha = t;
                cardRect.anchoredPosition = new Vector2(0f, Mathf.Lerp(-40f, 0f, Case01Palette.OutCubic(t)));
            });

            // 3 case files + stamp slams
            for (int i = 0; i < 3; i++)
            {
                SoundManager.Instance?.Play("paper_rustle", 0.45f);
                yield return Tween(0.22f, t => { caseGroups[i].alpha = t; caseCards[i].localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, t); });
                caseStamps[i].gameObject.SetActive(true);
                if (s.solved[i]) Case01AudioSynth.Instance?.PlayStampSuccess(false); else Case01AudioSynth.Instance?.PlayStampThud();
                int idx = i;
                yield return Tween(0.18f, t => caseStamps[idx].localScale = Vector3.one * Mathf.Lerp(1.9f, 1f, Case01Palette.OutCubic(t)));
                caseNoteTexts[i].gameObject.SetActive(true);
                yield return Wait(0.12f);
            }

            // Count-up stats
            int[] targets = { s.CasesSolved, s.claimsVerified + s.redFlags, s.redFlags, s.popupsDodged };
            string[] suffix = { "/3", "", "", "" };
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                Case01AudioSynth.Instance?.PlayVerifyTick();
                yield return Tween(0.38f, t =>
                {
                    statGroups[idx].alpha = Mathf.Clamp01(t * 2f);
                    statValues[idx].text = Mathf.RoundToInt(Mathf.Lerp(0, targets[idx], t)) + suffix[idx];
                });
            }

            // Skill badges light up one by one
            bool[] earned =
            {
                !s.skipped,
                s.claimsVerified + s.redFlags > 0,
                s.CasesSolved > 0,
                s.popupsDodged > 0,
                s.defenderInstalled
            };
            for (int i = 0; i < 5; i++)
            {
                badgeBgs[i].color = earned[i] ? StampGreen : new Color(0.70f, 0.66f, 0.60f, 1f);
                badgeTexts[i].text = (earned[i] ? "✓  " : "") + badgeTexts[i].text.Replace("✓  ", "");
                if (earned[i]) Case01AudioSynth.Instance?.PlayVerifyTick();
                int idx = i;
                yield return Tween(0.16f, t => { badgeGroups[idx].alpha = t; badgeGroups[idx].transform.localScale = Vector3.one * Mathf.Lerp(0.8f, 1f, Case01Palette.OutCubic(t)); });
            }

            // Footer + profile bars
            var pm = PersonalizationManager.Instance;
            int[] vals = { pm != null ? pm.reliabilityScore : 55, pm != null ? pm.privacyScore : 55, pm != null ? pm.navigationScore : 55 };
            yield return Fade(footerGroup, 0f, 1f, 0.3f);
            yield return Tween(0.6f, t =>
            {
                for (int i = 0; i < 3; i++)
                    profileFills[i].rectTransform.anchorMax = new Vector2(Mathf.Clamp01(vals[i] / 100f) * Case01Palette.OutCubic(t), 1f);
            });

            // Seal last
            Case01AudioSynth.Instance?.PlayStampThud();
            Case01AudioSynth.Instance?.PlayFocusBoost();
            yield return Tween(0.24f, t =>
            {
                sealGroup.alpha = t;
                sealRect.localScale = Vector3.one * Mathf.Lerp(2.2f, 1f, Case01Palette.OutCubic(t));
            });

            continueGroup.alpha = 1f;
            continueBtn.interactable = true;
            while (!continueClicked) yield return null;

            yield return Fade(cardGroup, 1f, 0f, 0.35f);
            onContinue?.Invoke();
        }

        public IEnumerator HideBackground(float duration)
        {
            yield return Fade(rootGroup, rootGroup.alpha, 0f, duration);
            root.gameObject.SetActive(false);
        }

        private void Populate(Day0Summary s)
        {
            int retries = s.TotalRetries;
            subtitleText.text = s.skipped
                ? "Tutorial skipped. You know the drill."
                : (retries == 0 && s.CasesSolved == 3
                    ? "Clean work. You're ready for real cases."
                    : (retries <= 2 ? "A few retries. That's what practice is for." : "You got there. Tomorrow, take your time."));

            for (int i = 0; i < 3; i++)
            {
                AuditVerdict v = i < Day0TrainingData.Files.Length ? Day0TrainingData.Files[i].correctVerdict : AuditVerdict.Verified;
                bool solved = s.solved[i];
                Color col = !solved ? new Color(0.55f, 0.52f, 0.48f, 1f)
                    : (v == AuditVerdict.Verified ? StampGreen : (v == AuditVerdict.Unverified ? StampAmber : StampRed));
                caseStampBgs[i].color = new Color(col.r, col.g, col.b, 0.92f);
                caseStamps[i].GetComponent<Outline>().effectColor = new Color(col.r * 0.7f, col.g * 0.7f, col.b * 0.7f, 1f);
                caseStampTexts[i].text = solved ? Case01ShiftManager.FormatVerdict(v) : "SKIPPED";
                caseNoteTexts[i].text = !solved ? "" : (s.attempts[i] <= 1 ? "First try ★" : (s.attempts[i] == 2 ? "1 retry" : $"{s.attempts[i] - 1} retries"));
            }

            var pm = PersonalizationManager.Instance;
            profileModeText.text = "YOUR PROFILE   <color=#631F2C>" + (pm != null ? pm.GetAssignedModeLabel() : "Balanced Investigator") + "</color>";
            for (int i = 0; i < 3; i++) profileFills[i].rectTransform.anchorMax = new Vector2(0f, 1f);
            for (int i = 0; i < 5; i++) badgeTexts[i].text = badgeTexts[i].text.Replace("✓  ", "");
        }

        private void HideAllForIntro()
        {
            cardGroup.alpha = 0f;
            for (int i = 0; i < 3; i++)
            {
                caseGroups[i].alpha = 0f;
                caseStamps[i].gameObject.SetActive(false);
                caseNoteTexts[i].gameObject.SetActive(false);
            }
            for (int i = 0; i < 4; i++) { statGroups[i].alpha = 0f; statValues[i].text = "0"; }
            for (int i = 0; i < 5; i++) badgeGroups[i].alpha = 0f;
            footerGroup.alpha = 0f;
            sealGroup.alpha = 0f;
            continueGroup.alpha = 0.35f;
            continueBtn.interactable = false;
            rootGroup.alpha = 0f;
        }

        private void Update()
        {
            if (!IsShowing || backgroundRect == null) return;
            kenBurnsT += Time.unscaledDeltaTime;
            float s = Mathf.Lerp(1.0f, 1.07f, Mathf.Clamp01(kenBurnsT / 24f));
            backgroundRect.localScale = new Vector3(s, s, 1f);
            backgroundRect.anchoredPosition = new Vector2(Mathf.Lerp(0f, -18f, Mathf.Clamp01(kenBurnsT / 24f)), 0f);
        }

        // =========================================================================
        // HELPERS
        // =========================================================================

        private IEnumerator Tween(float dur, Action<float> step)
        {
            float t = 0f;
            while (t < dur && !fastForward)
            {
                t += Time.unscaledDeltaTime;
                step(Mathf.Clamp01(t / dur));
                yield return null;
            }
            step(1f);
        }

        private IEnumerator Wait(float dur)
        {
            float t = 0f;
            while (t < dur && !fastForward)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        private IEnumerator Fade(CanvasGroup g, float from, float to, float dur)
        {
            if (g == null) yield break;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                g.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / dur));
                yield return null;
            }
            g.alpha = to;
        }

        private static Texture2D BuildVignette(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float ny = (y / (float)(size - 1)) * 2f - 1f;
                    float edge = Mathf.Clamp01(Mathf.Sqrt(nx * nx * 0.8f + ny * ny * 0.9f) - 0.35f) * 1.2f;
                    float bottom = Mathf.Pow(1f - y / (float)(size - 1), 2.2f) * 0.55f;
                    float a = Mathf.Clamp01(0.30f + edge * 0.6f + bottom);
                    px[y * size + x] = new Color(0.03f, 0.02f, 0.04f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Font LoadFont(string[] names, int size, Font fallback)
        {
            try
            {
                Font f = Font.CreateDynamicFontFromOSFont(names, size);
                if (f != null) return f;
            }
            catch { }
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

        private static void MakeRule(RectTransform parent, Vector2 offMin, Vector2 offMax, Color col, bool bottomAnchored = false)
        {
            GameObject g = new GameObject("Rule");
            g.transform.SetParent(parent, false);
            RectTransform rt = g.AddComponent<RectTransform>();
            if (bottomAnchored) Place(rt, new Vector2(0f, 0f), new Vector2(1f, 0f), offMin, offMax);
            else Place(rt, new Vector2(0f, 1f), new Vector2(1f, 1f), offMin, offMax);
            Image img = g.AddComponent<Image>();
            img.color = col;
            img.raycastTarget = false;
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

        private Button MakeButton(RectTransform parent, string label, Color bg, Color txt, Sprite rounded, Action onClick)
        {
            GameObject g = new GameObject("Btn_" + label);
            g.transform.SetParent(parent, false);
            g.AddComponent<RectTransform>();
            Image img = g.AddComponent<Image>();
            if (rounded != null) { img.sprite = rounded; img.type = Image.Type.Sliced; }
            img.color = bg;
            Outline ol = g.AddComponent<Outline>();
            ol.effectColor = Gold; ol.effectDistance = new Vector2(1.5f, -1.5f);
            Button b = g.AddComponent<Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(() => onClick?.Invoke());
            Text t = MakeText(g.GetComponent<RectTransform>(), uiFont, 18, FontStyle.Bold, txt, TextAnchor.MiddleCenter);
            t.text = label;
            Fill(t.rectTransform);
            return b;
        }
    }
}
