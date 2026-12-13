using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HealthFiles
{
    /// <summary>Everything the Day 0 summary card needs to show what the player achieved.</summary>
    [Serializable]
    public class Day0Summary
    {
        public readonly int[] attempts = new int[3];
        public readonly bool[] solved = new bool[3];
        public int claimsVerified;
        public int redFlags;
        public int popupsDodged;
        public int popupTraps;
        public bool defenderInstalled;
        public bool skipped;
        public int fakeSitesReported;
        public bool infectionCleaned;

        public int CasesSolved
        {
            get { int c = 0; foreach (bool s in solved) if (s) c++; return c; }
        }

        public int TotalRetries
        {
            get { int r = 0; for (int i = 0; i < 3; i++) if (solved[i]) r += Mathf.Max(0, attempts[i] - 1); return r; }
        }
    }

    /// <summary>
    /// Day 0 PC tutorial coach. Runs on top of HealthOS (Case01DesktopOS) while Case01ShiftManager is in training mode:
    /// - Spotlight mask (4 dark panels + pulsing gold frame) that only lets the highlighted element be clicked
    /// - Director Ferretti coach balloon with typewriter text, step counter, NEXT button and Skip tutorial
    /// - A linear 13-step script that advances when the player actually does each thing
    /// </summary>
    public class Day0PcTutorialCoach : MonoBehaviour
    {
        public static Day0PcTutorialCoach Instance { get; private set; }

        public bool IsRunning { get; private set; }
        public Day0Summary Summary { get; private set; } = new Day0Summary();

        private const int TotalSteps = 13;
        private const string Day0DonePrefKey = "HF_Day0Completed";

        private enum MaskMode { None, Info, Action, Free }

        private static readonly Color Wine = new Color(0.388f, 0.122f, 0.173f, 1f);
        private static readonly Color WineBtn = new Color(0.502f, 0.169f, 0.231f, 1f);
        private static readonly Color Ivory = new Color(0.969f, 0.945f, 0.894f, 0.99f);
        private static readonly Color Gold = new Color(0.86f, 0.68f, 0.30f, 1f);
        private static readonly Color Ink = new Color(0.11f, 0.08f, 0.09f, 1f);
        private static readonly Color InkMuted = new Color(0.36f, 0.28f, 0.29f, 1f);

        private Action onFinished;
        private Coroutine runRoutine;

        // UI
        private Canvas canvas;
        private RectTransform rootRect;
        private readonly Image[] maskPanels = new Image[4];
        private Image holeBlocker;
        private RectTransform frameRect;
        private readonly Image[] frameBars = new Image[4];
        private RectTransform balloonRect;
        private Text stepText;
        private Text speechText;
        private Text doItText;
        private Button nextBtn;
        private Text nextBtnLabel;
        private Button skipBtn;
        private GameObject confirmRow;
        private RawImage portrait;

        // Step state
        private MaskMode mode = MaskMode.None;
        private string anchorKey;
        private bool nextPressed;
        private string fullSpeech = "";
        private Coroutine typeRoutine;
        private bool typing;
        private bool trapFlag;
        private bool safeFlag;
        private bool moduleInstalled;
        private bool moduleBlocked;
        private float transientUntil;
        private string transientText;

        private Font uiFont;
        private Font headingFont;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            UnsubscribeShift();
        }

        // =========================================================================
        // PUBLIC API
        // =========================================================================

        public static bool HasCompletedDay0Before => PlayerPrefs.GetInt(Day0DonePrefKey, 0) == 1;

        public static void MarkDay0CompletedForever()
        {
            PlayerPrefs.SetInt(Day0DonePrefKey, 1);
            PlayerPrefs.Save();
        }

        /// <summary>Starts the guided PC tutorial. HealthOS must already be open in training mode.</summary>
        public void Begin(Action finishedCallback)
        {
            if (IsRunning) return;
            onFinished = finishedCallback;
            Summary = new Day0Summary();
            if (canvas == null) BuildUI();
            canvas.gameObject.SetActive(true);
            skipBtn.gameObject.SetActive(HasCompletedDay0Before);
            confirmRow.SetActive(false);
            IsRunning = true;
            SubscribeShift();
            runRoutine = StartCoroutine(RunTutorial());
        }

        /// <summary>Hard stop (used by ForceSkipDay0). Does not fire the finished callback.</summary>
        public void StopImmediately()
        {
            if (runRoutine != null) StopCoroutine(runRoutine);
            runRoutine = null;
            if (typeRoutine != null) StopCoroutine(typeRoutine);
            typing = false;
            IsRunning = false;
            UnsubscribeShift();
            Case01ThreatController.Instance?.ClearTrainingObjects();
            if (canvas != null) canvas.gameObject.SetActive(false);
        }

        // =========================================================================
        // SHIFT EVENTS (stats)
        // =========================================================================

        private void SubscribeShift()
        {
            var sm = Case01ShiftManager.Instance;
            if (sm == null) return;
            sm.OnTrainingStamp -= HandleTrainingStamp;
            sm.OnTrainingStamp += HandleTrainingStamp;
        }

        private void UnsubscribeShift()
        {
            var sm = Case01ShiftManager.Instance;
            if (sm != null) sm.OnTrainingStamp -= HandleTrainingStamp;
        }

        private void HandleTrainingStamp(int fileIdx, bool correct)
        {
            if (fileIdx < 0 || fileIdx >= 3) return;
            Summary.attempts[fileIdx]++;
            if (correct)
            {
                Summary.solved[fileIdx] = true;
            }
            else
            {
                var sm = Case01ShiftManager.Instance;
                string hint = sm != null ? sm.CurrentFile.citationReason : "Not quite. Look at the claims again.";
                ShowTransient(hint, 6f);
            }
        }

        private void CaptureFinalStats()
        {
            var sm = Case01ShiftManager.Instance;
            if (sm == null) return;
            Summary.claimsVerified = sm.VerifiedFieldsTotal;
            Summary.redFlags = sm.DiscrepanciesLoggedTotal;
        }

        // =========================================================================
        // THE SCRIPT
        // =========================================================================

        private IEnumerator RunTutorial()
        {
            var os = Case01DesktopOS.Instance;
            var apps = Case01DesktopApps.Instance;
            var web = Case01WorkstationUI.Instance;
            var sm = Case01ShiftManager.Instance;
            var threat = Case01ThreatController.Instance;

            yield return new WaitForSecondsRealtime(0.45f);

            // 1. Welcome
            yield return Info(1, "This is your computer. Everything you need for the job is in here. I'll show you around. It only takes a few minutes.", null);

            // 2. Apps
            yield return Info(2, "These are your apps. Browser is for checking websites, Mail is for messages, and Defender keeps the computer safe.", "os:taskbar");

            // 3. Open Mail
            yield return Act(3, "Let's start with Mail. Open it.", "Click the Mail icon on the taskbar.", "os:taskbar:mail",
                () => os != null && os.ActiveAppId == "mail");

            // 4. Read Marco's mail
            yield return Act(4, "Marco from IT sent you something. Open his email.", "Click Marco's email in the list.", "apps:mail_item:" + Day0TrainingData.MarcoMailId,
                () => apps != null && apps.SelectedMailId == Day0TrainingData.MarcoMailId);
            yield return Info(4, "Check your mail every day. IT sends the real details for security updates here. Remember this code, you'll need it soon.\n\nSome emails are fakes too. If the sender looks odd, don't click anything in it.", "apps:mail_body");

            // 5. Open Browser
            yield return Act(5, "Now the main job. Open the Browser.", "Click the Browser icon on the taskbar.", "os:taskbar:browser",
                () => os != null && os.ActiveAppId == "browser");

            // 6. Search the ticket
            yield return Free(6, "Every case starts as a ticket. It tells you which site to look up. Search for it.", "Type it in the search box, or click the blue suggestion.", "web:search_input",
                () => web != null && web.HasSearched && web.IsOnSearchHome);

            // 7. Real vs fake
            yield return Act(7, "Careful, fake sites copy real names. Look at the addresses: health.medora.gov is real, health-medora.gov.co is not. Open the real one.", "Click the result from health.medora.gov.", "web:result:target",
                () => web != null && web.IsOnActiveAuditSite);

            yield return Info(7, "Tip: if you ever land on a fake site, there's a REPORT button at the bottom of the page. Every fake you report earns you bonus points.", null);

            // 8. Page vs binder
            yield return Info(8, "On the left is the website. Each line is a claim.", "web:web_page");
            yield return Info(8, "On the right are our rules and official records. We use them to check every claim.", "web:binder");

            // 9. First cross-check
            yield return Act(9, "Let's check who wrote this. Click the AUTHOR claim.", "Click the first claim on the page.", "web:web_field:0",
                () => web != null && (web.SelectedFieldIndex == 0 || (sm != null && sm.HasVerifiedField(0, 0))));
            if (sm != null && !sm.HasVerifiedField(0, 0))
            {
                yield return Act(9, "Real doctors are listed in our Directory. Open tab 3.", "Click the DIRECTORY tab.", "web:ref_tab:2",
                    () => web != null && (web.ActiveRefTab == RefTab.Registry || (sm != null && sm.HasVerifiedField(0, 0))));
                yield return Act(9, "Now click the Expert Directory record to compare.", "Click MDHA EXPERT DIRECTORY.", "web:ref_card:MDHA EXPERT DIRECTORY",
                    () => sm != null && sm.HasVerifiedField(0, 0));
            }
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Info(9, "Green means the claim checks out. Red means something is wrong with it.\n\nTip: check every claim before you stamp. On real shifts that earns you a bonus point (★ ALL CHECKED).", "web:web_field:0");

            // 10. Finish & stamp
            yield return Free(10, "Check the other two claims yourself. The address is in the Directory too, and the advice is in Health Facts.", "Click a claim, then the record that matches it.", null,
                () => sm != null && (sm.FilesAuditedCount >= 1 || sm.IsFullAuditReadyForCurrentFile()));
            yield return Act(10, "Everything checks out, so stamp it VERIFIED.", "Click the green VERIFIED stamp.", "web:stamp:Verified",
                () => sm != null && sm.FilesAuditedCount >= 1);
            yield return WaitStampDone(web);

            // 11. Practice 2 + pop-up
            yield return Free(11, "Next one. Search the new ticket and open the site.", "The ticket is at the top of HealthFind.", null,
                () => sm != null && (sm.FilesAuditedCount >= 2 || (web != null && web.IsOnActiveAuditSite && sm.CurrentFileIndex == 1)));
            yield return new WaitForSecondsRealtime(1.4f);
            yield return PopupLesson(threat);
            yield return Free(11, "Now check the claims. This time, look for what's wrong.", "Pair each claim with a rule or record. Red means you found a problem.", null,
                () => sm != null && (sm.FilesAuditedCount >= 2 ||
                      (sm.CurrentFileIndex == 1 && sm.CountMatchedForCurrentFile() >= sm.CurrentFile.requiredDiscrepancyIds.Length)));
            yield return Free(11, "Anonymous author, brand-new site, and a false claim. That makes it UNVERIFIED. Stamp it.", "Pick the stamp that fits.", "web:stamp:Unverified",
                () => sm != null && sm.FilesAuditedCount >= 2);
            yield return WaitStampDone(web);

            // 12. Defender update
            yield return DefenderLesson(os, apps, threat, sm);

            // 13. Practice 3 on your own
            yield return Act(13, "Last one. You're on your own this time. Watch for hidden ads.", "Open the Browser.", "os:taskbar:browser",
                () => os != null && os.ActiveAppId == "browser");
            yield return Free(13, "Last one. You're on your own this time. Watch for hidden ads.", "Search the ticket, check the claims, and stamp it.", null,
                () => sm != null && sm.Phase == ShiftPhase.ShiftCompleted);
            yield return WaitStampDone(web);

            CaptureFinalStats();
            yield return Info(13, "That's it, you're ready. Tomorrow the clock is real and mistakes cost time. Go home and get some rest.", null, "LOG OFF");

            Finish();
        }

        private IEnumerator PopupLesson(Case01ThreatController threat)
        {
            if (threat == null) yield break;
            safeFlag = false;
            bool firstTry = true;
            while (!safeFlag)
            {
                trapFlag = false;
                threat.SpawnTrainingPopup(() => { safeFlag = true; Summary.popupsDodged++; }, () => { trapFlag = true; Summary.popupTraps++; });
                string text = firstTry
                    ? "Pop-ups like this are traps. Don't trust the big buttons. Hover first to see where they lead, then use the small Dismiss."
                    : "That was the trap. On a real shift it infects your computer and the clock runs twice as fast. Try again.";
                yield return Act(11, text, "Hover the buttons, then click Dismiss.", "threat:training_popup",
                    () => safeFlag || trapFlag);
                firstTry = false;
                if (trapFlag) yield return new WaitForSecondsRealtime(0.9f);
            }
            yield return Info(11, "Good. Always close pop-ups the safe way.", null);
        }

        private IEnumerator DefenderLesson(Case01DesktopOS os, Case01DesktopApps apps, Case01ThreatController threat, Case01ShiftManager sm)
        {
            if (threat == null) yield break;
            moduleInstalled = false;
            bool firstTry = true;
            while (!moduleInstalled)
            {
                moduleBlocked = false;
                threat.SpawnTrainingModuleOffer(() => { moduleInstalled = true; Summary.defenderInstalled = true; }, () => moduleBlocked = true);
                yield return Info(12, firstTry
                        ? "A Defender update. Real updates make your protection stronger, but fake ones are a common trick. Before you install it, check it against Marco's email."
                        : "That one matched Marco's email, so it was safe. Here it is again. Check it and install it.",
                    "threat:training_module");

                if (firstTry)
                {
                    threat.SetTrainingModuleVisible(false);
                    yield return Act(12, "Open Mail.", "Click the Mail icon on the taskbar.", "os:taskbar:mail",
                        () => os != null && os.ActiveAppId == "mail");
                    yield return Act(12, "Open Marco's email.", "Click Marco's email in the list.", "apps:mail_item:" + Day0TrainingData.MarcoMailId,
                        () => apps != null && apps.SelectedMailId == Day0TrainingData.MarcoMailId);
                    yield return Info(12, $"Ticket {Day0TrainingData.ModuleTicket}, code {Day0TrainingData.ModuleCode}, from {Day0TrainingData.ModuleDomain}. Now let's compare it with the update.", "apps:mail_body");
                    threat.SetTrainingModuleVisible(true);
                }

                yield return Act(12, "Same ticket, same code, same address. It's real, so install it.", "Click INSTALL UPDATE.", "threat:training_module",
                    () => moduleInstalled || moduleBlocked);
                firstTry = false;
            }

            yield return new WaitForSecondsRealtime(0.5f);
            yield return HackLesson(os, threat, sm);
        }

        /// <summary>One practice infection: the screen goes red, the player opens Defender and solves an easy code grid. No penalties.</summary>
        private IEnumerator HackLesson(Case01DesktopOS os, Case01ThreatController threat, Case01ShiftManager sm)
        {
            if (threat == null || sm == null) yield break;
            yield return Info(12, "One more thing. Let's see what a virus looks like, so it doesn't scare you on a real day.", null);
            threat.TriggerInfection("Practice virus from Director Ferretti", forceC2Lock: false);
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Act(12, "That's an infection. The screen turns red, and on a real shift the clock runs twice as fast. Open Defender.",
                "Click the Defender icon on the taskbar.", "os:taskbar:defender",
                () => os != null && os.ActiveAppId == "defender");
            yield return Free(12, "Clean it: pick codes in the grid to build the sequence shown at the top. Each pick has to follow the glowing row or column. Take your time, this one is practice.",
                "Pick the glowing cells that match the sequence.", "os:window",
                () => !sm.IsInfected);
            Summary.infectionCleaned = true;
            yield return Info(12, "Clean. On a real shift every second infected costs you time, so come here fast.", null);
        }

        private IEnumerator WaitStampDone(Case01WorkstationUI web)
        {
            float t = 0f;
            while (web != null && web.IsStampAnimating && t < 4f)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return new WaitForSecondsRealtime(0.35f);
        }

        private void Finish()
        {
            IsRunning = false;
            UnsubscribeShift();
            SetMask(MaskMode.None, null);
            if (canvas != null) canvas.gameObject.SetActive(false);
            runRoutine = null;
            Action cb = onFinished;
            onFinished = null;
            cb?.Invoke();
        }

        private void SkipTutorial()
        {
            if (runRoutine != null) StopCoroutine(runRoutine);
            runRoutine = null;
            Summary.skipped = true;
            CaptureFinalStats();
            Case01ThreatController.Instance?.ClearTrainingObjects();
            Finish();
        }

        // =========================================================================
        // STEP PRIMITIVES
        // =========================================================================

        private IEnumerator Info(int step, string text, string anchor, string buttonLabel = "NEXT")
        {
            BeginStep(step, text, null, anchor, MaskMode.Info);
            nextBtn.gameObject.SetActive(true);
            nextBtnLabel.text = buttonLabel;
            nextPressed = false;
            while (!nextPressed) yield return null;
            SoundManager.Instance?.Play("ui_click", 0.45f);
        }

        private IEnumerator Act(int step, string text, string doIt, string anchor, Func<bool> done)
        {
            BeginStep(step, text, doIt, anchor, MaskMode.Action);
            nextBtn.gameObject.SetActive(false);
            while (done != null && !done()) yield return null;
            SetMask(MaskMode.None, null);
            Case01AudioSynth.Instance?.PlayVerifyTick();
        }

        private IEnumerator Free(int step, string text, string doIt, string anchor, Func<bool> done)
        {
            BeginStep(step, text, doIt, anchor, MaskMode.Free);
            nextBtn.gameObject.SetActive(false);
            while (done != null && !done()) yield return null;
            SetMask(MaskMode.None, null);
        }

        private void BeginStep(int step, string text, string doIt, string anchor, MaskMode m)
        {
            stepText.text = $"STEP {step} OF {TotalSteps}";
            doItText.gameObject.SetActive(!string.IsNullOrEmpty(doIt));
            doItText.text = string.IsNullOrEmpty(doIt) ? "" : "<b>Do it:</b>  " + doIt;
            transientUntil = 0f;
            SetMask(m, anchor);
            StartTypewriter(text);
        }

        private void ShowTransient(string text, float seconds)
        {
            transientText = text;
            transientUntil = Time.unscaledTime + seconds;
            if (doItText != null)
            {
                doItText.gameObject.SetActive(true);
                doItText.text = $"<color=#8C1D24><b>Not quite.</b></color>  {text.Replace("Not quite. ", "")}";
            }
        }

        // =========================================================================
        // FRAME UPDATE: mask tracking, input
        // =========================================================================

        private void Update()
        {
            if (!IsRunning || canvas == null) return;

            UpdateMaskGeometry();

            float pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 4.2f);
            for (int i = 0; i < 4; i++)
            {
                if (frameBars[i] != null) frameBars[i].color = new Color(Gold.r, Gold.g, Gold.b, pulse);
            }

            bool enter = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
                enter = Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame;
#else
            enter = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#endif
            if (enter && nextBtn.gameObject.activeSelf) OnNextClicked();
        }

        private RectTransform ResolveAnchor(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            int colon = key.IndexOf(':');
            if (colon < 0) return null;
            string src = key.Substring(0, colon);
            string sub = key.Substring(colon + 1);
            switch (src)
            {
                case "os": return Case01DesktopOS.Instance != null ? Case01DesktopOS.Instance.GetTutorialAnchor(sub) : null;
                case "apps": return Case01DesktopApps.Instance != null ? Case01DesktopApps.Instance.GetTutorialAnchor(sub) : null;
                case "web": return Case01WorkstationUI.Instance != null ? Case01WorkstationUI.Instance.GetTutorialAnchor(sub) : null;
                case "threat": return Case01ThreatController.Instance != null ? Case01ThreatController.Instance.GetTutorialAnchor(sub) : null;
            }
            return null;
        }

        private void SetMask(MaskMode m, string anchor)
        {
            mode = m;
            anchorKey = anchor;
            UpdateMaskGeometry();
        }

        private readonly Vector3[] corners = new Vector3[4];

        private void UpdateMaskGeometry()
        {
            if (rootRect == null) return;
            RectTransform target = ResolveAnchor(anchorKey);
            bool hasTarget = false;
            Vector2 minN = Vector2.zero, maxN = Vector2.zero;

            if (target != null && target.gameObject.activeInHierarchy)
            {
                target.GetWorldCorners(corners);
                float sw = Mathf.Max(1f, Screen.width), sh = Mathf.Max(1f, Screen.height);
                float pad = 8f;
                minN = new Vector2((corners[0].x - pad) / sw, (corners[0].y - pad) / sh);
                maxN = new Vector2((corners[2].x + pad) / sw, (corners[2].y + pad) / sh);
                minN = Vector2.Max(Vector2.zero, minN);
                maxN = Vector2.Min(Vector2.one, maxN);
                hasTarget = maxN.x - minN.x > 0.005f && maxN.y - minN.y > 0.005f;
            }

            bool showMask = mode == MaskMode.Info || mode == MaskMode.Action;
            float alpha = mode == MaskMode.Info ? 0.50f : 0.58f;
            bool block = mode == MaskMode.Info || (mode == MaskMode.Action && hasTarget);

            if (!hasTarget)
            {
                // Whole-screen veil (or nothing for Free steps)
                SetPanel(0, showMask, new Vector2(0f, 0f), new Vector2(1f, 1f), alpha * 0.7f, block);
                for (int i = 1; i < 4; i++) SetPanel(i, false, Vector2.zero, Vector2.zero, 0f, false);
                frameRect.gameObject.SetActive(false);
                holeBlocker.gameObject.SetActive(false);
            }
            else
            {
                SetPanel(0, showMask, new Vector2(0f, maxN.y), new Vector2(1f, 1f), alpha, block);           // top
                SetPanel(1, showMask, new Vector2(0f, 0f), new Vector2(1f, minN.y), alpha, block);           // bottom
                SetPanel(2, showMask, new Vector2(0f, minN.y), new Vector2(minN.x, maxN.y), alpha, block);   // left
                SetPanel(3, showMask, new Vector2(maxN.x, minN.y), new Vector2(1f, maxN.y), alpha, block);   // right
                frameRect.gameObject.SetActive(true);
                frameRect.anchorMin = minN; frameRect.anchorMax = maxN;
                frameRect.offsetMin = Vector2.zero; frameRect.offsetMax = Vector2.zero;
                holeBlocker.gameObject.SetActive(mode == MaskMode.Info);
            }

            // Balloon goes to whichever half the target is NOT in
            float targetCenterY = hasTarget ? (minN.y + maxN.y) * 0.5f : 0f;
            bool placeTop = hasTarget && targetCenterY < 0.5f;
            // On a website the claims fill the middle/bottom: keep the balloon at the top, over the browser bars
            bool onSitePage = Case01WorkstationUI.Instance != null && Case01WorkstationUI.Instance.IsOnActiveAuditSite &&
                              Case01DesktopOS.Instance != null && Case01DesktopOS.Instance.ActiveAppId == "browser";
            if (onSitePage && (string.IsNullOrEmpty(anchorKey) || anchorKey.StartsWith("web:")) &&
                anchorKey != "web:search_input" && anchorKey != "web:result:target")
            {
                placeTop = true;
                hasTarget = false; // skip the whole-window corner rule below
            }
            if (placeTop)
            {
                balloonRect.anchorMin = new Vector2(0.5f, 1f); balloonRect.anchorMax = new Vector2(0.5f, 1f);
                balloonRect.pivot = new Vector2(0.5f, 1f);
                balloonRect.anchoredPosition = new Vector2(0f, -22f);
            }
            else if (hasTarget && (maxN.y - minN.y) > 0.6f)
            {
                // Whole-window target (e.g. the virus grid): keep the left side free
                balloonRect.anchorMin = new Vector2(1f, 0f); balloonRect.anchorMax = new Vector2(1f, 0f);
                balloonRect.pivot = new Vector2(1f, 0f);
                balloonRect.anchoredPosition = new Vector2(-24f, 82f);
            }
            else
            {
                balloonRect.anchorMin = new Vector2(0.5f, 0f); balloonRect.anchorMax = new Vector2(0.5f, 0f);
                balloonRect.pivot = new Vector2(0.5f, 0f);
                balloonRect.anchoredPosition = new Vector2(0f, 82f);
            }

            if (transientUntil > 0f && Time.unscaledTime > transientUntil)
            {
                transientUntil = 0f;
                if (doItText != null) doItText.gameObject.SetActive(false);
            }
        }

        private void SetPanel(int i, bool visible, Vector2 aMin, Vector2 aMax, float alpha, bool block)
        {
            Image p = maskPanels[i];
            if (p == null) return;
            bool show = visible && aMax.x - aMin.x > 0.0001f && aMax.y - aMin.y > 0.0001f;
            if (p.gameObject.activeSelf != show) p.gameObject.SetActive(show);
            if (!show) return;
            RectTransform rt = p.rectTransform;
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            p.color = new Color(0.03f, 0.03f, 0.05f, alpha);
            p.raycastTarget = block;
        }

        // =========================================================================
        // TYPEWRITER
        // =========================================================================

        private void StartTypewriter(string text)
        {
            if (typeRoutine != null) StopCoroutine(typeRoutine);
            fullSpeech = text ?? "";
            typeRoutine = StartCoroutine(TypeRoutine());
        }

        private IEnumerator TypeRoutine()
        {
            typing = true;
            var sb = new StringBuilder(fullSpeech.Length);
            int visible = 0;
            for (int i = 0; i < fullSpeech.Length; i++)
            {
                char c = fullSpeech[i];
                if (c == '<')
                {
                    int close = fullSpeech.IndexOf('>', i);
                    if (close > i) { sb.Append(fullSpeech, i, close - i + 1); i = close; continue; }
                }
                sb.Append(c);
                visible++;
                speechText.text = sb.ToString();
                if (!char.IsWhiteSpace(c) && visible % 3 == 0) SoundManager.Instance?.PlayVoiceBlip("supervisor", 0.25f);
                yield return new WaitForSecondsRealtime(c == '.' || c == '\n' ? 0.035f : 0.012f);
            }
            speechText.text = fullSpeech;
            typing = false;
            typeRoutine = null;
        }

        private void RevealText()
        {
            if (!typing) return;
            if (typeRoutine != null) StopCoroutine(typeRoutine);
            typeRoutine = null;
            typing = false;
            speechText.text = fullSpeech;
        }

        private void OnNextClicked()
        {
            if (typing) { RevealText(); return; }
            nextPressed = true;
        }

        // =========================================================================
        // UI BUILD
        // =========================================================================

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

        private void BuildUI()
        {
            Font fallback = Case01Palette.LoadCrispFont();
            uiFont = LoadFont(new[] { "Segoe UI", "Calibri", "Arial" }, 16, fallback);
            headingFont = LoadFont(new[] { "Georgia", "Cambria", "Times New Roman" }, 18, uiFont);
            Sprite rounded = Case01IconLibrary.CrispCardSprite;

            GameObject cGo = new GameObject("Day0PcTutorialCanvas");
            cGo.transform.SetParent(transform, false);
            canvas = cGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30;
            CanvasScaler scaler = cGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            cGo.AddComponent<GraphicRaycaster>();
            rootRect = cGo.GetComponent<RectTransform>();

            for (int i = 0; i < 4; i++)
            {
                GameObject p = new GameObject("Mask_" + i);
                p.transform.SetParent(cGo.transform, false);
                p.AddComponent<RectTransform>();
                maskPanels[i] = p.AddComponent<Image>();
                maskPanels[i].color = new Color(0f, 0f, 0f, 0.55f);
                p.SetActive(false);
            }

            GameObject hb = new GameObject("HoleBlocker");
            hb.transform.SetParent(cGo.transform, false);
            GameObject frame = new GameObject("SpotFrame");
            frame.transform.SetParent(cGo.transform, false);
            frameRect = frame.AddComponent<RectTransform>();
            hb.transform.SetParent(frame.transform, false);
            RectTransform hbRt = hb.AddComponent<RectTransform>();
            hbRt.anchorMin = Vector2.zero; hbRt.anchorMax = Vector2.one;
            hbRt.offsetMin = Vector2.zero; hbRt.offsetMax = Vector2.zero;
            holeBlocker = hb.AddComponent<Image>();
            holeBlocker.color = new Color(0f, 0f, 0f, 0.001f);

            const float t = 4f;
            Vector2[,] bars =
            {
                { new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(-t, 0f), new Vector2(t, t) },
                { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(-t, -t), new Vector2(t, 0f) },
                { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(-t, 0f), new Vector2(0f, 0f) },
                { new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(t, 0f) }
            };
            for (int i = 0; i < 4; i++)
            {
                GameObject b = new GameObject("Bar_" + i);
                b.transform.SetParent(frame.transform, false);
                RectTransform br = b.AddComponent<RectTransform>();
                br.anchorMin = bars[i, 0]; br.anchorMax = bars[i, 1];
                br.offsetMin = bars[i, 2]; br.offsetMax = bars[i, 3];
                frameBars[i] = b.AddComponent<Image>();
                frameBars[i].color = Gold;
                frameBars[i].raycastTarget = false;
            }
            frame.SetActive(false);

            BuildBalloon(cGo.transform, rounded);
            cGo.SetActive(false);
        }

        private void BuildBalloon(Transform parent, Sprite rounded)
        {
            GameObject b = new GameObject("CoachBalloon");
            b.transform.SetParent(parent, false);
            balloonRect = b.AddComponent<RectTransform>();
            balloonRect.sizeDelta = new Vector2(1040f, 182f);
            Image bg = b.AddComponent<Image>();
            if (rounded != null) { bg.sprite = rounded; bg.type = Image.Type.Sliced; }
            bg.color = Ivory;
            Outline ol = b.AddComponent<Outline>();
            ol.effectColor = Gold; ol.effectDistance = new Vector2(2f, -2f);
            Shadow sh = b.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.45f); sh.effectDistance = new Vector2(0f, -6f);

            // Portrait
            GameObject pw = new GameObject("PortraitFrame");
            pw.transform.SetParent(b.transform, false);
            RectTransform pwRt = pw.AddComponent<RectTransform>();
            pwRt.anchorMin = new Vector2(0f, 0.5f); pwRt.anchorMax = new Vector2(0f, 0.5f); pwRt.pivot = new Vector2(0f, 0.5f);
            pwRt.sizeDelta = new Vector2(140f, 140f); pwRt.anchoredPosition = new Vector2(20f, 0f);
            Image pwImg = pw.AddComponent<Image>();
            if (rounded != null) { pwImg.sprite = rounded; pwImg.type = Image.Type.Sliced; }
            pwImg.color = Wine;
            GameObject p = new GameObject("Portrait");
            p.transform.SetParent(pw.transform, false);
            RectTransform pRt = p.AddComponent<RectTransform>();
            pRt.anchorMin = Vector2.zero; pRt.anchorMax = Vector2.one;
            pRt.offsetMin = new Vector2(4f, 4f); pRt.offsetMax = new Vector2(-4f, -4f);
            portrait = p.AddComponent<RawImage>();
            Texture2D sup = Resources.Load<Texture2D>("Portraits/supervisor");
            if (sup != null) portrait.texture = sup; else portrait.color = new Color(0.3f, 0.2f, 0.2f, 1f);

            // Name tab
            Text name = MakeText(b.transform, headingFont, 16, FontStyle.Bold, Wine, TextAnchor.MiddleLeft);
            name.text = "ELENA FERRETTI  <size=12><color=#7A6A60>DIRECTOR</color></size>";
            Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(178f, -40f), new Vector2(-340f, -12f));

            stepText = MakeText(b.transform, uiFont, 13, FontStyle.Bold, InkMuted, TextAnchor.MiddleRight);
            Place(stepText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-330f, -40f), new Vector2(-24f, -12f));

            // Speech (click to reveal)
            GameObject sp = new GameObject("SpeechHit");
            sp.transform.SetParent(b.transform, false);
            RectTransform spRt = sp.AddComponent<RectTransform>();
            Place(spRt, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(178f, 46f), new Vector2(-24f, -44f));
            Image spImg = sp.AddComponent<Image>();
            spImg.color = new Color(0f, 0f, 0f, 0.001f);
            Button spBtn = sp.AddComponent<Button>();
            spBtn.transition = Selectable.Transition.None;
            spBtn.onClick.AddListener(RevealText);
            speechText = MakeText(sp.transform, uiFont, 19, FontStyle.Normal, Ink, TextAnchor.UpperLeft);
            speechText.lineSpacing = 1.15f;
            Place(speechText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Do-it line
            doItText = MakeText(b.transform, uiFont, 15, FontStyle.Italic, new Color(0.30f, 0.20f, 0.12f, 1f), TextAnchor.MiddleLeft);
            Place(doItText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(178f, 10f), new Vector2(-250f, 42f));

            // Next button
            nextBtn = MakeButton(b.transform, "NEXT", WineBtn, Color.white, rounded, OnNextClicked);
            Place(nextBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-224f, 10f), new Vector2(-20f, 48f));
            nextBtnLabel = nextBtn.GetComponentInChildren<Text>();

            // Skip tutorial (only for players who already finished Day 0 once)
            skipBtn = MakeButton(b.transform, "Skip tutorial", new Color(0f, 0f, 0f, 0f), InkMuted, null, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.4f);
                confirmRow.SetActive(true);
            });
            Text skipLbl = skipBtn.GetComponentInChildren<Text>();
            skipLbl.fontSize = 13; skipLbl.fontStyle = FontStyle.Italic;
            Place(skipBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-150f, 2f), new Vector2(-14f, 30f));

            confirmRow = new GameObject("SkipConfirm");
            confirmRow.transform.SetParent(b.transform, false);
            RectTransform crRt = confirmRow.AddComponent<RectTransform>();
            Place(crRt, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-470f, 32f), new Vector2(-14f, 78f));
            Image crBg = confirmRow.AddComponent<Image>();
            if (rounded != null) { crBg.sprite = rounded; crBg.type = Image.Type.Sliced; }
            crBg.color = Wine;
            Text crTxt = MakeText(confirmRow.transform, uiFont, 14, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            crTxt.text = "Skip the computer tutorial?";
            Place(crTxt.rectTransform, Vector2.zero, Vector2.one, new Vector2(14f, 0f), new Vector2(-180f, 0f));
            Button yes = MakeButton(confirmRow.transform, "Yes", Gold, Ink, rounded, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.5f);
                confirmRow.SetActive(false);
                SkipTutorial();
            });
            Place(yes.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-170f, 7f), new Vector2(-92f, -7f));
            Button no = MakeButton(confirmRow.transform, "No", new Color(1f, 1f, 1f, 0.18f), Color.white, rounded, () =>
            {
                SoundManager.Instance?.Play("ui_click", 0.4f);
                confirmRow.SetActive(false);
            });
            Place(no.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-84f, 7f), new Vector2(-8f, -7f));
            confirmRow.SetActive(false);
        }

        private static void Place(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 offMin, Vector2 offMax)
        {
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = offMin; rt.offsetMax = offMax;
        }

        private static Text MakeText(Transform parent, Font font, int size, FontStyle style, Color color, TextAnchor align)
        {
            GameObject go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            Text t = go.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.fontStyle = style; t.color = color; t.alignment = align;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        private Button MakeButton(Transform parent, string label, Color bgCol, Color txtCol, Sprite rounded, Action onClick)
        {
            GameObject go = new GameObject("Btn_" + label);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            Image img = go.AddComponent<Image>();
            if (rounded != null) { img.sprite = rounded; img.type = Image.Type.Sliced; }
            img.color = bgCol;
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());
            Text t = MakeText(go.transform, uiFont, 16, FontStyle.Bold, txtCol, TextAnchor.MiddleCenter);
            t.text = label;
            Place(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(6f, 2f), new Vector2(-6f, -2f));
            return btn;
        }
    }
}
