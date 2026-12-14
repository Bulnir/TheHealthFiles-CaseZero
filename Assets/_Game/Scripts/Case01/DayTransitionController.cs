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

        // =========================================================================
        // DAY 0: WALK OUT OF ROOM 504 -> FADE -> ANIMATED SUMMARY -> DAY 1
        // =========================================================================

        private Day0SummaryScreen day0Summary;

        public void PlayEndOfDay0Sequence(Day0Summary summary, System.Action onStartDay1)
        {
            if (IsPlaying) return;
            StartCoroutine(EndOfDay0Routine(summary, onStartDay1));
        }

        private IEnumerator EndOfDay0Routine(Day0Summary summary, System.Action onStartDay1)
        {
            IsPlaying = true;
            var camCtrl = CameraViewpointController.Instance;
            if (camCtrl != null) camCtrl.IsCameraLockedByModal = true;

            overlayCanvas.gameObject.SetActive(true);
            summaryCardObj.SetActive(false);
            morningBannerObj.SetActive(false);
            fadeBg.color = new Color(0.02f, 0.02f, 0.03f, 1f);
            fadeGroup.alpha = 0f;
            fadeGroup.blocksRaycasts = true;

            yield return WalkOutCore();

            // Report (shared screen for Days 0-3)
            DayEndReportScreen report = DayEndReportScreen.GetOrCreate();
            yield return report.PlayAndWait(BuildDay0Report(summary));
            yield return report.HideRoutine(0.5f);

            if (camCtrl != null)
            {
                camCtrl.ClearTemporaryOverridePose();
                camCtrl.JumpToViewpointImmediate("Desk");
            }

            // Day 1's own arrival screen + walk-in takes over from the black screen
            onStartDay1?.Invoke();
            yield return new WaitForSecondsRealtime(0.2f);
            yield return FadeOutOverlay(0.6f);
            if (camCtrl != null && (DayBriefingAndTvOverlay.Instance == null || !DayBriefingAndTvOverlay.Instance.IsOpen))
            {
                camCtrl.IsCameraLockedByModal = false;
            }
            IsPlaying = false;
        }

        /// <summary>Day 0 report content: practice cases, numbers, goals, skills, Ferretti's comment and tonight's news.</summary>
        public static DayReportData BuildDay0Report(Day0Summary s)
        {
            if (s == null) s = new Day0Summary();
            var d = new DayReportData
            {
                day = 0,
                eyebrow = "MONDAY  ·  DAY 0",
                title = "First Day Complete",
                sealText = s.skipped ? "READY" : "CERTIFIED",
                primaryLabel = "START DAY 1",
                tvChannel = "Medora Live",
                tvHeadline = "VitaPulse passes a million downloads",
                tvBody = "The new health app is everywhere tonight. Some people say it changed their lives. Others say it sells your data.\n\nSo far, nobody has checked the facts.",
                tomorrow = "Alex Moretti, your first real case",
                tvImage = Resources.Load<Texture2D>("Sites/site_f0")
            };
            int retries = s.TotalRetries;
            d.subtitle = s.skipped ? "Tutorial skipped. You know the drill."
                : (retries == 0 && s.CasesSolved == 3 ? "Clean work. You're ready for real cases."
                : (retries <= 2 ? "A few retries. That's what practice is for." : "You got there. Tomorrow, take your time."));
            d.ferrettiLine = s.skipped ? "You already know the job. See you tomorrow."
                : (retries == 0 ? "Clean work today. I think you're ready."
                : (retries <= 2 ? "A few retries, and that's exactly what practice is for."
                : "You got there. Tomorrow, take it slow and check every claim."));

            for (int i = 0; i < 3; i++)
            {
                AuditFileDef f = i < Day0TrainingData.Files.Length ? Day0TrainingData.Files[i] : null;
                bool solved = s.solved[i];
                d.cards.Add(new DayReportData.Card
                {
                    tab = "PRACTICE " + (i + 1),
                    title = f != null ? f.siteHeader : "Practice " + (i + 1),
                    stamp = solved && f != null ? Case01ShiftManager.FormatVerdict(f.correctVerdict) : "SKIPPED",
                    color = solved && f != null ? DayReportData.VerdictColor(f.correctVerdict) : DayReportData.Grey,
                    note = !solved ? "" : (s.attempts[i] <= 1 ? "First try ★" : (s.attempts[i] == 2 ? "1 retry" : $"{s.attempts[i] - 1} retries"))
                });
            }
            d.stats.Add(new DayReportData.Stat { value = s.CasesSolved, suffix = "/3", label = "cases solved" });
            d.stats.Add(new DayReportData.Stat { value = s.claimsVerified + s.redFlags, suffix = "", label = "claims checked" });
            d.stats.Add(new DayReportData.Stat { value = s.redFlags, suffix = "", label = "red flags found" });
            d.stats.Add(new DayReportData.Stat { value = s.popupsDodged, suffix = "", label = "pop-ups dodged" });
            if (s.fakeSitesReported > 0)
                d.bonusLine = $"+{s.fakeSitesReported}  ({(s.fakeSitesReported == 1 ? "1 fake site reported" : s.fakeSitesReported + " fake sites reported")})";
            string[] skills = { "Spot fake addresses", "Check claims", "Stamp verdicts", "Dodge pop-ups", "Verify updates", "Clean a virus" };
            bool[] earned = { !s.skipped, s.claimsVerified + s.redFlags > 0, s.CasesSolved > 0, s.popupsDodged > 0, s.defenderInstalled, s.infectionCleaned };
            for (int i = 0; i < skills.Length; i++) { d.badges.Add(skills[i]); d.badgeEarned.Add(earned[i]); }
            return d;
        }

        // =========================================================================
        // SHARED WALK CINEMATICS (every day): walk out of Room 504 / walk in from the corridor
        // =========================================================================

        /// <summary>True while the screen is held black after a walk-out (waiting for ReleaseBlack).</summary>
        public bool IsHoldingBlack { get; private set; }

        /// <summary>Stand up, walk out through the door into the corridor and fade to black, then call onBlack. The screen stays black until ReleaseBlack().</summary>
        public void PlayWalkOutThen(System.Action onBlack)
        {
            if (IsPlaying || IsHoldingBlack)
            {
                onBlack?.Invoke();
                return;
            }
            StartCoroutine(WalkOutThenRoutine(onBlack));
        }

        private IEnumerator WalkOutThenRoutine(System.Action onBlack)
        {
            IsPlaying = true;
            var camCtrl = CameraViewpointController.Instance;
            if (camCtrl != null) camCtrl.IsCameraLockedByModal = true;
            overlayCanvas.gameObject.SetActive(true);
            summaryCardObj.SetActive(false);
            morningBannerObj.SetActive(false);
            fadeBg.color = new Color(0.02f, 0.02f, 0.03f, 1f);
            fadeGroup.alpha = 0f;
            fadeGroup.blocksRaycasts = true;
            yield return WalkOutCore();
            IsHoldingBlack = true;
            IsPlaying = false;
            onBlack?.Invoke();
        }

        /// <summary>Fades the black screen away after a walk-out (camera goes back to the desk).</summary>
        public void ReleaseBlack(float duration = 0.6f, bool returnToDesk = true, float delay = 0f)
        {
            if (!IsHoldingBlack) return;
            StartCoroutine(ReleaseBlackRoutine(duration, returnToDesk, delay));
        }

        private IEnumerator ReleaseBlackRoutine(float duration, bool returnToDesk, float delay)
        {
            IsHoldingBlack = false;
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            var camCtrl = CameraViewpointController.Instance;
            if (camCtrl != null && returnToDesk)
            {
                camCtrl.ClearTemporaryOverridePose();
                camCtrl.JumpToViewpointImmediate("Desk");
            }
            OfficePropInteractions.Instance?.SetDeskLampOn(true, playSound: false);
            yield return FadeOutOverlay(duration);
            if (camCtrl != null && (DayBriefingAndTvOverlay.Instance == null || !DayBriefingAndTvOverlay.Instance.IsOpen) &&
                (CaseZeroHUD.Instance == null || !CaseZeroHUD.Instance.HasAnyModalOpen))
            {
                camCtrl.IsCameraLockedByModal = false;
            }
        }

        /// <summary>Walk in from the corridor: the door opens, you walk to the desk and sit down, then onDone.</summary>
        public void PlayWalkIn(System.Action onDone)
        {
            if (IsPlaying)
            {
                onDone?.Invoke();
                return;
            }
            StartCoroutine(WalkInRoutine(onDone));
        }

        private IEnumerator WalkInRoutine(System.Action onDone)
        {
            IsPlaying = true;
            IsHoldingBlack = false;
            var camCtrl = CameraViewpointController.Instance;
            if (camCtrl != null) camCtrl.IsCameraLockedByModal = true;
            overlayCanvas.gameObject.SetActive(true);
            summaryCardObj.SetActive(false);
            morningBannerObj.SetActive(false);
            fadeBg.color = new Color(0.02f, 0.02f, 0.03f, 1f);
            fadeGroup.blocksRaycasts = true;

            // Cover the screen at once: the day always starts from the black arrival screen, so any fade-in here
            // would let the desk show through for a moment before the corridor shot.
            float e = 0f;
            fadeGroup.alpha = 1f;

            Vector3 deskPos = new Vector3(0f, 1.44f, 0.36f);
            Quaternion deskRot = Quaternion.LookRotation(new Vector3(0f, 1.05f, 1.45f) - deskPos);
            if (camCtrl != null)
            {
                foreach (CameraViewpoint vp in camCtrl.Viewpoints)
                {
                    if (vp != null && vp.viewpointId == "Desk") { deskPos = vp.transform.position; deskRot = vp.transform.rotation; break; }
                }
            }
            Vector3[] path =
            {
                new Vector3(-3.00f, 1.62f, 5.05f),   // corridor
                new Vector3(-1.95f, 1.62f, 4.90f),
                new Vector3(-1.72f, 1.62f, 3.95f),   // threshold
                new Vector3(-1.72f, 1.61f, 2.70f),
                new Vector3(-1.45f, 1.61f, 1.30f),
                new Vector3(deskPos.x - 0.52f, deskPos.y + 0.14f, deskPos.z)   // beside the chair
            };
            camCtrl?.SetTemporaryOverridePose(path[0], LookAlong(path, 0f));
            // The controller eases towards the pose; snap the camera there while the screen is black,
            // otherwise the desk shows for a moment and the camera glides out to the corridor.
            if (Camera.main != null) Camera.main.transform.SetPositionAndRotation(path[0], LookAlong(path, 0f));
            OfficePropInteractions.Instance?.SetDeskLampOn(true, playSound: false);
            yield return new WaitForSecondsRealtime(0.2f);
            if (Camera.main != null) Camera.main.transform.SetPositionAndRotation(path[0], LookAlong(path, 0f));

            Transform pivot = OfficeWorldEnricher.Instance != null ? OfficeWorldEnricher.Instance.DoorSwingPivot : null;
            const float walkDur = 4.6f;
            e = 0f;
            int lastStep = -1;
            bool doorSound = false;
            while (e < walkDur)
            {
                e += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(e / walkDur);
                float walkU = Mathf.SmoothStep(0f, 1f, u) * 0.6f + u * 0.4f;
                fadeGroup.alpha = 1f - Mathf.Clamp01(u / 0.12f);

                if (pivot != null)
                {
                    if (u >= 0.10f && u < 0.34f)
                    {
                        if (!doorSound) { doorSound = true; SoundManager.Instance?.Play("drawer_slide", 0.4f); }
                        pivot.localRotation = Quaternion.Euler(0f, Mathf.SmoothStep(0f, 62f, Mathf.Clamp01((u - 0.10f) / 0.18f)), 0f);
                    }
                    else if (u >= 0.52f)
                    {
                        pivot.localRotation = Quaternion.Euler(0f, Mathf.SmoothStep(62f, 0f, Mathf.Clamp01((u - 0.52f) / 0.22f)), 0f);
                    }
                }

                float stepPhase = u * 7.4f;
                int stepIdx = Mathf.FloorToInt(stepPhase);
                if (stepIdx > lastStep && u < 0.92f)
                {
                    lastStep = stepIdx;
                    Case01AudioSynth.Instance?.PlayFootstep(stepIdx % 2 == 1);
                }
                float weight = 1f - Mathf.SmoothStep(0.85f, 1f, u);
                float bob = Mathf.Abs(Mathf.Sin(stepPhase * Mathf.PI)) * 0.024f * weight;
                float sway = Mathf.Sin(stepPhase * Mathf.PI) * 0.010f * weight;
                camCtrl?.SetTemporaryOverridePose(CatmullChain(path, walkU) + new Vector3(sway, bob, 0f), LookAlong(path, walkU));
                yield return null;
            }
            fadeGroup.alpha = 0f;
            if (pivot != null) pivot.localRotation = Quaternion.identity;

            // Sit down and turn to the monitor
            Vector3 standPos = path[path.Length - 1];
            Quaternion standRot = LookAlong(path, 1f);
            e = 0f;
            SoundManager.Instance?.Play("drawer_slide", 0.22f);
            while (e < 0.9f)
            {
                e += Time.unscaledDeltaTime;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(e / 0.9f));
                camCtrl?.SetTemporaryOverridePose(Vector3.Lerp(standPos, deskPos, u) + new Vector3(0f, -0.02f * Mathf.Sin(u * Mathf.PI), 0f), Quaternion.Slerp(standRot, deskRot, u));
                yield return null;
            }

            if (camCtrl != null)
            {
                camCtrl.ClearTemporaryOverridePose();
                camCtrl.JumpToViewpointImmediate("Desk");
                camCtrl.IsCameraLockedByModal = false;
            }
            overlayCanvas.gameObject.SetActive(false);
            IsPlaying = false;
            onDone?.Invoke();
        }

        /// <summary>Stand up from the desk, walk through the door into the corridor; ends with the overlay fully black.</summary>
        private IEnumerator WalkOutCore()
        {
            var camCtrl = CameraViewpointController.Instance;
            Camera cam = Camera.main;
            Vector3 startPos = cam != null ? cam.transform.position : new Vector3(0f, 1.44f, 0.36f);
            Quaternion startRot = cam != null ? cam.transform.rotation : Quaternion.identity;

            Vector3[] path =
            {
                startPos,
                new Vector3(-0.45f, 1.60f, 0.72f),   // stand up beside the desk
                new Vector3(-1.45f, 1.61f, 1.30f),
                new Vector3(-1.72f, 1.61f, 2.70f),   // in front of the glass door
                new Vector3(-1.72f, 1.62f, 3.95f),   // threshold
                new Vector3(-1.95f, 1.62f, 4.95f),   // into the corridor
                new Vector3(-3.00f, 1.62f, 5.05f)    // walking down the corridor
            };

            // Lamp off, push chair back
            OfficePropInteractions.Instance?.SetDeskLampOn(false, playSound: true);
            SoundManager.Instance?.Play("drawer_slide", 0.28f);

            // Stand up & turn toward the door
            Quaternion firstLook = LookAlong(path, 0.04f);
            float e = 0f;
            const float standDur = 0.8f;
            while (e < standDur)
            {
                e += Time.unscaledDeltaTime;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(e / standDur));
                Vector3 pos = Vector3.Lerp(startPos, path[1], u * 0.35f) + new Vector3(0f, Mathf.Lerp(0f, 0.12f, u), 0f);
                camCtrl?.SetTemporaryOverridePose(pos, Quaternion.Slerp(startRot, firstLook, u));
                yield return null;
            }
            Vector3 standPos = Vector3.Lerp(startPos, path[1], 0.35f) + new Vector3(0f, 0.12f, 0f);
            path[0] = standPos;

            // Walk to the door, open it, step into the corridor, fade out
            Transform pivot = OfficeWorldEnricher.Instance != null ? OfficeWorldEnricher.Instance.DoorSwingPivot : null;
            const float walkDur = 5.2f;
            e = 0f;
            int lastStep = -1;
            bool doorSound = false;
            while (e < walkDur)
            {
                e += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(e / walkDur);
                float walkU = Mathf.SmoothStep(0f, 1f, u) * 0.6f + u * 0.4f;

                if (pivot != null)
                {
                    if (u >= 0.34f && u < 0.60f)
                    {
                        if (!doorSound) { doorSound = true; SoundManager.Instance?.Play("drawer_slide", 0.4f); }
                        pivot.localRotation = Quaternion.Euler(0f, Mathf.SmoothStep(0f, 62f, Mathf.Clamp01((u - 0.34f) / 0.18f)), 0f);
                    }
                    else if (u >= 0.74f)
                    {
                        pivot.localRotation = Quaternion.Euler(0f, Mathf.SmoothStep(62f, 0f, Mathf.Clamp01((u - 0.74f) / 0.22f)), 0f);
                    }
                }

                float stepPhase = u * 8.2f;
                int stepIdx = Mathf.FloorToInt(stepPhase);
                if (stepIdx > lastStep && u < 0.95f)
                {
                    lastStep = stepIdx;
                    Case01AudioSynth.Instance?.PlayFootstep(stepIdx % 2 == 1);
                }
                float bob = Mathf.Abs(Mathf.Sin(stepPhase * Mathf.PI)) * 0.024f;
                float sway = Mathf.Sin(stepPhase * Mathf.PI) * 0.010f;

                Vector3 basePos = CatmullChain(path, walkU);
                camCtrl?.SetTemporaryOverridePose(basePos + new Vector3(sway, bob, 0f), LookAlong(path, walkU));

                if (u > 0.70f) fadeGroup.alpha = Mathf.Clamp01((u - 0.70f) / 0.24f);
                yield return null;
            }
            fadeGroup.alpha = 1f;
            if (pivot != null) pivot.localRotation = Quaternion.identity;
        }

        private static Vector3 CatmullChain(Vector3[] pts, float t)
        {
            int segs = pts.Length - 1;
            float scaled = Mathf.Clamp01(t) * segs;
            int i = Mathf.Min(Mathf.FloorToInt(scaled), segs - 1);
            float lt = scaled - i;
            Vector3 p1 = pts[i], p2 = pts[i + 1];
            Vector3 p0 = i > 0 ? pts[i - 1] : p1 + (p1 - p2) * 0.5f;
            Vector3 p3 = i + 2 < pts.Length ? pts[i + 2] : p2 + (p2 - p1) * 0.5f;
            float t2 = lt * lt, t3 = t2 * lt;
            return 0.5f * ((2f * p1) + (-p0 + p2) * lt + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        private static Quaternion LookAlong(Vector3[] pts, float t)
        {
            Vector3 ahead = CatmullChain(pts, Mathf.Min(1f, t + 0.05f));
            Vector3 behind = CatmullChain(pts, Mathf.Max(0f, t - 0.01f));
            Vector3 dir = ahead - behind;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector3.forward;
            return Quaternion.LookRotation((dir.normalized + Vector3.down * 0.06f).normalized, Vector3.up);
        }

        private IEnumerator EndOfDayRoutine()
        {
            IsPlaying = true;
            proceedClicked = false;
            replayClicked = false;

            var camCtrl = CameraViewpointController.Instance;
            if (camCtrl != null) camCtrl.IsCameraLockedByModal = true;
            OfficeWorldEnricher.Instance?.SetDoorBeaconActive(false);
            Transform pivot = OfficeWorldEnricher.Instance != null ? OfficeWorldEnricher.Instance.DoorSwingPivot : null;
            overlayCanvas.gameObject.SetActive(true);
            summaryCardObj.SetActive(false);
            morningBannerObj.SetActive(false);
            fadeBg.color = new Color(0.02f, 0.02f, 0.03f, 1f);
            fadeGroup.alpha = 0f;
            fadeGroup.blocksRaycasts = true;

            // Same walk-out as every other day: stand up, walk through the door, fade in the corridor
            yield return WalkOutCore();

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
                    () => { proceedClicked = true; choiceMade = true; });
                // No "Replay Day 1" here: a replay kept the week's Rumor and DHLI changes and only made them worse.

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
