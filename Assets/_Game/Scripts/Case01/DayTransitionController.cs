using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles
{
    /// <summary>
    /// Handles the cinematic End-of-Day-1 exit through the Glass Office Door ('office_door'),
    /// displays the net Day 1 Case 01 Summary & Commute Home screen, and transitions cleanly
    /// into Day 2 Morning sunlight.
    /// </summary>
    public class DayTransitionController : MonoBehaviour
    {
        public static DayTransitionController Instance { get; private set; }

        public bool IsPlaying { get; private set; }

        private Canvas overlayCanvas;
        private CanvasGroup fadeGroup;
        private Image fadeBg;
        private GameObject summaryCardObj;
        private RawImage summaryPortrait;
        private Text summaryStatsText;
        private Text morningBannerText;
        private GameObject morningBannerObj;

        private bool proceedClicked;
        private bool replayClicked;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            BuildTransitionCanvas();
        }

        public void PlayEndOfDay1Sequence()
        {
            if (IsPlaying) return;
            StartCoroutine(EndOfDayRoutine());
        }

        private IEnumerator EndOfDayRoutine()
        {
            IsPlaying = true;
            proceedClicked = false;
            replayClicked = false;

            var camCtrl = CameraViewpointController.Instance;
            if (camCtrl != null)
            {
                camCtrl.IsCameraLockedByModal = true;
                Vector3 doorCamPos = new Vector3(-1.75f, 1.48f, 2.08f);
                Vector3 doorLookAt = new Vector3(-1.75f, 1.32f, 3.65f);
                camCtrl.SetTemporaryOverridePose(doorCamPos, Quaternion.LookRotation(doorLookAt - doorCamPos));
            }

            SoundManager.Instance?.Play("drawer_slide", 0.45f);
            OfficeWorldEnricher.Instance?.SetDoorBeaconActive(false);

            // Swing glass door open ~28 deg & glide camera closer for 1.05s
            Transform pivot = OfficeWorldEnricher.Instance != null ? OfficeWorldEnricher.Instance.DoorSwingPivot : null;
            overlayCanvas.gameObject.SetActive(true);
            summaryCardObj.SetActive(false);
            morningBannerObj.SetActive(false);
            fadeBg.color = new Color(0.04f, 0.06f, 0.11f, 1f);
            fadeGroup.alpha = 0f;

            float t = 0f;
            while (t < 1.15f)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / 1.15f);
                if (pivot != null)
                {
                    pivot.localRotation = Quaternion.Euler(0f, Mathf.SmoothStep(0f, -28f, Mathf.Clamp01(u * 1.4f)), 0f);
                }
                if (u > 0.35f)
                {
                    fadeGroup.alpha = Mathf.Clamp01((u - 0.35f) / 0.65f);
                }
                yield return null;
            }
            fadeGroup.alpha = 1f;

            // Day 1 Continuity Story Piece: Show Evening Report (Expected vs Done) + Hallway TV Teaser ("#VitaPulseSavedMe is trending")
            if (DayBriefingAndTvOverlay.Instance != null)
            {
                var sm = Case01ShiftManager.Instance;
                var pm = PersonalizationManager.Instance;
                string clockTxt = sm != null ? sm.ShiftClockFormatted : "17:00";
                bool overtime = sm != null && sm.IsInOvertime;
                string grade = sm != null ? sm.ComputeGrade() : "A";
                string expectedDone = CampaignStateManager.Instance != null
                    ? CampaignStateManager.Instance.BuildEveningReportRichText(1, clockTxt, overtime)
                    : "<b>DAY 1 EVENING REPORT</b>";
                string shiftExtra = sm != null
                    ? $"\nShift Grade: <b>{grade}</b>  •  Files: {sm.FilesAuditedCount}/9  •  Citations: {sm.Citations}  •  Breaches Purged: {sm.MalwarePurgedCount}"
                    : "";
                string dhliLine = pm != null
                    ? $"\nDHLI ({pm.GetAssignedModeLabel()}): Rel <b>{pm.reliabilityScore}</b> · Priv <b>{pm.privacyScore}</b> · Nav <b>{pm.navigationScore}</b>"
                    : "";

                bool choiceMade = false;
                DayBriefingAndTvOverlay.Instance.ShowHallwayTvTeaser(
                    1,
                    expectedDone + shiftExtra + dhliLine,
                    "MEDORA SOCIAL WATCH",
                    "\"#VitaPulseSavedMe is trending\"",
                    "A glossy influencer reel praising VitaPulse just passed 2 million views tonight as citizens flood the comments...\n\nTomorrow (Day 2 · Wednesday): Sofia Romano & Caffè Aurora.",
                    "CONTINUE TO DAY 2 (SOFIA)  →",
                    () => { proceedClicked = true; choiceMade = true; },
                    "REPLAY DAY 1 SHIFT",
                    () => { replayClicked = true; choiceMade = true; });

                while (!choiceMade)
                {
                    yield return null;
                }
            }
            else
            {
                // Fallback to legacy summary card if overlay is absent
                PopulateSummaryCard();
                summaryCardObj.SetActive(true);
                while (!proceedClicked && !replayClicked)
                {
                    yield return null;
                }
                summaryCardObj.SetActive(false);
            }

            if (replayClicked)
            {
                if (pivot != null) pivot.localRotation = Quaternion.identity;
                if (camCtrl != null)
                {
                    camCtrl.ClearTemporaryOverridePose();
                    camCtrl.IsCameraLockedByModal = false;
                    camCtrl.JumpToViewpointImmediate("Desk");
                }
                MissionManager.Instance?.ResetForCase01Replay();
                yield return FadeOutOverlay(0.45f);
                IsPlaying = false;
                yield break;
            }

            // Phase 3: Commute Home -> Sleep -> Day 2 Morning Arrival!
            morningBannerObj.SetActive(true);
            morningBannerText.text =
                "<size=16><color=#94A3B8>18:15  •  HEADING HOME THROUGH MILAN</color></size>\n\n" +
                "<b>Rested & Recharged for Tomorrow's Caseload...</b>";
            yield return new WaitForSecondsRealtime(1.35f);

            // Reset office to fresh Day 2 Morning
            if (pivot != null) pivot.localRotation = Quaternion.identity;
            MissionManager.Instance?.CompleteDay1CommuteToDay2();
            OfficeAtmosphereController.Instance?.SetMorningDaylightImmediate();
            if (camCtrl != null)
            {
                camCtrl.ClearTemporaryOverridePose();
                camCtrl.JumpToViewpointImmediate("Desk");
            }

            morningBannerText.text =
                "<size=16><color=#FDE047>DAY 2  •  08:55 AM</color></size>\n\n" +
                "<b>DHIO Investigation Office — Room 504</b>";
            Case01AudioSynth.Instance?.PlayFocusBoost();
            yield return new WaitForSecondsRealtime(1.25f);

            morningBannerObj.SetActive(false);
            yield return FadeOutOverlay(0.65f);

            if (camCtrl != null)
            {
                camCtrl.IsCameraLockedByModal = false;
            }
            IsPlaying = false;

            yield return new WaitForSecondsRealtime(0.25f);
            MissionManager.Instance?.HandleInteractableClicked("desk_phone");
        }

        private IEnumerator FadeOutOverlay(float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                fadeGroup.alpha = 1f - Mathf.Clamp01(elapsed / duration);
                yield return null;
            }
            fadeGroup.alpha = 0f;
            overlayCanvas.gameObject.SetActive(false);
        }

        private void PopulateSummaryCard()
        {
            Texture2D alexTex = Resources.Load<Texture2D>("Portraits/alex");
            if (summaryPortrait != null && alexTex != null) summaryPortrait.texture = alexTex;

            var pm = PersonalizationManager.Instance;
            var sm = Case01ShiftManager.Instance;
            string grade = sm != null ? sm.ComputeGrade() : "A";
            string shiftStats = sm != null
                ? $"<b>Shift Grade: {grade}</b>   •   Files Cleared: {sm.FilesAuditedCount}/9   •   Citations: {sm.Citations}/{Case01ShiftManager.MaxCitations}\n" +
                  $"Typosquats Flagged: {sm.TyposquatsCaughtCount}   •   Pop-ups Blocked: {sm.MalwareBlockedCount}   •   Breaches Purged: {sm.MalwarePurgedCount}"
                : "Case 01 Completed";

            string rank = pm != null
                ? pm.GetInvestigatorRank(EvidenceManager.Instance != null ? EvidenceManager.Instance.CollectedEvidence.Count : 4)
                : "Investigator";
            string dhli = pm != null
                ? $"<b>DHLI Profile ({pm.GetAssignedModeLabel()} • {rank}):</b>\n" +
                  $"Reliability: <b>{pm.reliabilityScore}</b> ({PersonalizationManager.GetLevelLabel(pm.reliabilityScore)})   •   " +
                  $"Privacy: <b>{pm.privacyScore}</b>   •   Navigation: <b>{pm.navigationScore}</b>\n" +
                  $"<color=#FCD34D>Focus Next: {pm.GetWeakestDomain()}</color>"
                : "";

            summaryStatsText.text =
                "<b><color=#FDE047>CASE 01 RESOLVED — ALEX MORETTI</color></b>\n" +
                "<color=#CBD5E1>Unverified blog claim refuted using VitaPulse Privacy Policy v4.2 (Section 4.2) and pinned to the Evidence Board.</color>\n\n" +
                shiftStats + "\n\n" + dhli + "\n\n" +
                "<color=#94A3B8><i>18:15 · Locking Room 504 for the night. Next morning: Case 02 (Sofia Romano).</i></color>";
        }

        private void BuildTransitionCanvas()
        {
            GameObject cGo = new GameObject("DayTransitionCanvas");
            cGo.transform.SetParent(transform, false);
            overlayCanvas = cGo.AddComponent<Canvas>();
            overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            overlayCanvas.sortingOrder = 40;

            CanvasScaler scaler = cGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            cGo.AddComponent<GraphicRaycaster>();
            fadeGroup = cGo.AddComponent<CanvasGroup>();

            GameObject bgGo = new GameObject("FadeBackdrop");
            bgGo.transform.SetParent(cGo.transform, false);
            RectTransform bgRt = bgGo.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
            fadeBg = bgGo.AddComponent<Image>();
            fadeBg.color = new Color(0.04f, 0.06f, 0.11f, 1f);

            Font uiFont = Case01Palette.LoadCrispFont();
            Sprite rounded = Case01IconLibrary.CrispCardSprite;

            // Morning / Night Interstitial Text Banner
            GameObject mGo = new GameObject("MorningBanner");
            mGo.transform.SetParent(cGo.transform, false);
            RectTransform mRt = mGo.AddComponent<RectTransform>();
            mRt.anchorMin = new Vector2(0.15f, 0.35f); mRt.anchorMax = new Vector2(0.85f, 0.65f);
            mRt.offsetMin = Vector2.zero; mRt.offsetMax = Vector2.zero;
            morningBannerText = mGo.AddComponent<Text>();
            morningBannerText.font = uiFont;
            morningBannerText.fontSize = 32;
            morningBannerText.color = Color.white;
            morningBannerText.alignment = TextAnchor.MiddleCenter;
            morningBannerText.supportRichText = true;
            morningBannerObj = mGo;
            morningBannerObj.SetActive(false);

            // End of Day 1 Summary Card
            GameObject card = new GameObject("Day1SummaryCard");
            card.transform.SetParent(cGo.transform, false);
            RectTransform cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f); cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(860f, 540f);
            Image cardBg = card.AddComponent<Image>();
            if (rounded != null) { cardBg.sprite = rounded; cardBg.type = Image.Type.Sliced; }
            cardBg.color = Case01Palette.GlassDark;
            Outline ol = card.AddComponent<Outline>();
            ol.effectColor = Case01Palette.HighlightGold; ol.effectDistance = new Vector2(2f, -2f);

            VerticalLayoutGroup v = card.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(34, 34, 28, 26); v.spacing = 18;
            v.childControlWidth = true; v.childForceExpandWidth = true;
            v.childControlHeight = true; v.childForceExpandHeight = false;

            GameObject hdrGo = new GameObject("Header");
            hdrGo.transform.SetParent(card.transform, false);
            hdrGo.AddComponent<RectTransform>();
            LayoutElement hLe = hdrGo.AddComponent<LayoutElement>();
            hLe.preferredHeight = 42f; hLe.minHeight = 38f; hLe.flexibleHeight = 0f;
            Text hdrTxt = hdrGo.AddComponent<Text>();
            hdrTxt.font = uiFont; hdrTxt.fontSize = 26; hdrTxt.fontStyle = FontStyle.Bold;
            hdrTxt.color = Case01Palette.HighlightGold; hdrTxt.alignment = TextAnchor.MiddleLeft;
            hdrTxt.text = "DAY 1 COMPLETE  •  END OF SHIFT DEBRIEF";

            GameObject midRow = new GameObject("MidRow");
            midRow.transform.SetParent(card.transform, false);
            midRow.AddComponent<RectTransform>();
            LayoutElement mrLe = midRow.AddComponent<LayoutElement>();
            mrLe.flexibleHeight = 1f; mrLe.minHeight = 280f; mrLe.preferredHeight = 0f;
            HorizontalLayoutGroup h = midRow.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 24; h.childControlWidth = true; h.childForceExpandWidth = false;
            h.childControlHeight = true; h.childForceExpandHeight = true;

            GameObject pGo = new GameObject("Portrait");
            pGo.transform.SetParent(midRow.transform, false);
            pGo.AddComponent<RectTransform>();
            LayoutElement pLe = pGo.AddComponent<LayoutElement>();
            pLe.minWidth = 210f; pLe.preferredWidth = 210f; pLe.flexibleWidth = 0f;
            summaryPortrait = pGo.AddComponent<RawImage>();
            summaryPortrait.color = Color.white;

            GameObject txtGo = new GameObject("StatsText");
            txtGo.transform.SetParent(midRow.transform, false);
            txtGo.AddComponent<RectTransform>();
            LayoutElement tLe = txtGo.AddComponent<LayoutElement>();
            tLe.minWidth = 0f; tLe.preferredWidth = 0f; tLe.flexibleWidth = 1f;
            summaryStatsText = txtGo.AddComponent<Text>();
            summaryStatsText.font = uiFont; summaryStatsText.fontSize = 18;
            summaryStatsText.color = Case01Palette.TextLight; summaryStatsText.alignment = TextAnchor.UpperLeft;
            summaryStatsText.supportRichText = true;

            GameObject btnRow = new GameObject("BtnRow");
            btnRow.transform.SetParent(card.transform, false);
            btnRow.AddComponent<RectTransform>();
            LayoutElement brLe = btnRow.AddComponent<LayoutElement>();
            brLe.preferredHeight = 56f; brLe.minHeight = 50f; brLe.flexibleHeight = 0f;
            HorizontalLayoutGroup bLay = btnRow.AddComponent<HorizontalLayoutGroup>();
            bLay.spacing = 16; bLay.childControlWidth = true; bLay.childForceExpandWidth = true;
            bLay.childControlHeight = true; bLay.childForceExpandHeight = true;

            CreateBtn(btnRow.transform, "GoDay2Btn", "Head Home & Start Day 2 →", Case01Palette.VerifiedPine, uiFont, rounded, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.55f);
                proceedClicked = true;
            });
            CreateBtn(btnRow.transform, "ReplayDay1Btn", "Replay Day 1 (Case 01)", new Color(0.22f, 0.27f, 0.36f, 1f), uiFont, rounded, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.55f);
                replayClicked = true;
            });

            summaryCardObj = card;
            summaryCardObj.SetActive(false);
            overlayCanvas.gameObject.SetActive(false);
        }

        private static void CreateBtn(Transform parent, string name, string label, Color bgCol, Font font, Sprite rounded, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            Image img = go.AddComponent<Image>();
            if (rounded != null) { img.sprite = rounded; img.type = Image.Type.Sliced; }
            img.color = bgCol;
            Button b = go.AddComponent<Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(onClick);
            go.AddComponent<UIHoverFX>().Configure(1.02f);

            GameObject lGo = new GameObject("Lbl");
            lGo.transform.SetParent(go.transform, false);
            RectTransform rt = lGo.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(10f, 4f); rt.offsetMax = new Vector2(-10f, -4f);
            Text t = lGo.AddComponent<Text>();
            t.font = font; t.fontSize = 18; t.fontStyle = FontStyle.Bold;
            t.color = Color.white; t.alignment = TextAnchor.MiddleCenter;
            t.text = label;
        }
    }
}
