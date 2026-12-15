using System;
using System.Collections.Generic;
using UnityEngine;

namespace HealthFiles
{
    public enum ShiftPhase
    {
        LockedPreShift,
        Wave1,
        WaitingSupervisorCall1,
        Wave2,
        WaitingSupervisorCall2,
        Wave3,
        ShiftCompleted,
        ShiftFailed
    }

    /// <summary>
    /// Single owner of Case 01's 3-Wave, 9-File Papers-Please shift state:
    /// - 09:00 -> 17:00 Shift Clock with DHLI-adaptive pacing
    /// - 3-Citation limit & Dot-Matrix Citation events
    /// - Coffee Focus slowdown (0.4x clock, pauses pop-ups)
    /// - Malware infection clock pressure (2.0x clock)
    /// - Wave Checkpoint Retry & Full Shift Restart
    /// </summary>
    public class Case01ShiftManager : MonoBehaviour
    {
        public static Case01ShiftManager Instance { get; private set; }

        public const int MaxCitations = 3;

        /// <summary>Day 0 PC tutorial: no clock, no citations, no Rumor Meter, training dataset active.</summary>
        public bool IsTrainingMode { get; private set; }
        public static bool IsTrainingActive => Instance != null && Instance.IsTrainingMode;
        public event Action<int, bool> OnTrainingStamp;   // fileIndex, correct
        public event Action OnTrainingCompleted;

        public ShiftPhase Phase { get; private set; } = ShiftPhase.LockedPreShift;
        public int CurrentFileIndex { get; private set; }
        public int Citations { get; private set; }
        public float ShiftElapsedSeconds { get; private set; }
        public float ShiftTotalSeconds { get; private set; } = 540f;
        public float OneInGameHourSeconds => ShiftTotalSeconds / 8f;
        public bool IsInOvertime { get; private set; }
        public bool IsClockPaused => CampaignStateManager.Instance != null && CampaignStateManager.Instance.IsClockPaused;
        public float PopupIntervalSeconds { get; private set; } = 18f;
        public bool ShowGuidedTabHints { get; private set; }

        public bool IsInfected { get; private set; }
        public bool IsC2NetworkLocked { get; private set; }
        public int ActiveBreachTier { get; private set; } = 1;
        public bool IsLanConnected { get; private set; } = true;
        public bool IsCryptoKeyPlugged { get; private set; } = true;
        public bool IsDisplayCableConnected { get; private set; } = true;
        public bool IsPcPoweredOn { get; private set; } = true;
        public bool IsPcBooting { get; private set; }
        public bool IsRogueUsbPresent { get; private set; } = true;
        public bool IsRogueUsbRemoved { get; private set; }

        public bool HasAdShieldModule { get; private set; }
        public bool HasWhoisLensModule { get; private set; }
        public bool HasCertGuardModule { get; private set; }
        public bool HasBreachCheatCard { get; private set; }
        public bool HasPocketCoffeeInInventory { get; private set; }
        public bool HasSpareEspressoPod => HasPocketCoffeeInInventory;
        public bool HasUsedCoffeeMug { get; private set; }
        public bool HasUsedPocketCoffee { get; private set; }
        public bool HasUsedWaterBuff { get; private set; }
        public bool HasUsedWindowBuff { get; private set; }
        public bool HasUsedWellLitBuff { get; private set; }
        public int InstalledModuleCount => (HasAdShieldModule ? 1 : 0) + (HasWhoisLensModule ? 1 : 0) + (HasCertGuardModule ? 1 : 0);
        public int TyposquatsCaughtCount { get; private set; }

        public bool IsFocusActive => FocusTimeRemaining > 0.01f;
        public float FocusTimeRemaining { get; private set; }

        public bool IsHydrationActive => HydrationTimeRemaining > 0.01f;
        public float HydrationTimeRemaining { get; private set; }

        public bool IsClearSightActive => ClearSightTimeRemaining > 0.01f;
        public float ClearSightTimeRemaining { get; private set; }

        public int MalwareBlockedCount { get; private set; }
        public int MalwarePurgedCount { get; private set; }
        public int FilesAuditedCount { get; private set; }
        public int TotalCitationsIssued { get; private set; }
        public int DiscrepanciesLoggedTotal { get; private set; }
        public int VerifiedFieldsTotal { get; private set; }
        public int CleanAuditStreak { get; private set; }
        public bool LastStampHadFullAuditBonus { get; private set; }
        public int LastStampDhliAwarded { get; private set; }
        public string FailReason { get; private set; } = "";

        private readonly HashSet<int> matchedDiscrepancyIds = new HashSet<int>();
        private readonly HashSet<int> verifiedFieldKeys = new HashSet<int>();
        private readonly Dictionary<int, string> fieldProofLabels = new Dictionary<int, string>();
        private readonly HashSet<int> inspectedSslFiles = new HashSet<int>();
        private float urgentTickAccumulator;
        private float waveCheckpointElapsed;
        private int waveCheckpointFileIndex;
        private float shiftElapsedAtInfectionStart;
        private int breachesPurgedThisWave;

        public bool IsShiftRunning =>
            Phase == ShiftPhase.Wave1 || Phase == ShiftPhase.Wave2 || Phase == ShiftPhase.Wave3;

        public bool HasPendingSupervisorCall =>
            Phase == ShiftPhase.WaitingSupervisorCall1 || Phase == ShiftPhase.WaitingSupervisorCall2;

        public int CurrentWave
        {
            get
            {
                if (Phase == ShiftPhase.Wave1 || Phase == ShiftPhase.WaitingSupervisorCall1) return 1;
                if (Phase == ShiftPhase.Wave2 || Phase == ShiftPhase.WaitingSupervisorCall2) return 2;
                if (Phase == ShiftPhase.Wave3 || Phase == ShiftPhase.ShiftCompleted) return 3;
                return CurrentFileIndex < 3 ? 1 : (CurrentFileIndex < 6 ? 2 : 3);
            }
        }

        public AuditFileDef CurrentFile
        {
            get
            {
                AuditFileDef[] files = Case01AuditData.ActiveFiles;
                int idx = Mathf.Clamp(CurrentFileIndex, 0, files.Length - 1);
                return files[idx];
            }
        }

        public float NormalizedShiftProgress =>
            ShiftTotalSeconds > 0.01f ? Mathf.Clamp01(ShiftElapsedSeconds / ShiftTotalSeconds) : 0f;

        public float TimeRemainingSeconds => Mathf.Max(0f, ShiftTotalSeconds - ShiftElapsedSeconds);

        public string ShiftClockFormatted
        {
            get
            {
                // Days 2-3 (Day 2 Sofia, Day 3 Daniel): their own shift clock drives the monitor and the phone display.
                HealthFiles.Day2.SofiaShift dayShift = HealthFiles.Day2.SofiaShift.Instance;
                if (dayShift != null && dayShift.IsRunning) return dayShift.ClockText;
                if (IsTrainingMode) return "TRAINING";
                // Days 2-4 before (or after) that day's shift: show the day's own time, never Day 1's frozen clock.
                CampaignStateManager campaign = CampaignStateManager.Instance;
                if (campaign != null && campaign.ActiveDay >= 4 && HealthFiles.Day4.FinalDayController.Instance != null)
                    return HealthFiles.Day4.FinalDayController.Instance.ClockText;
                if (campaign != null && campaign.ActiveDay >= 2)
                {
                    bool dayStarted = dayShift != null && dayShift.ClockMinutes > HealthFiles.Day2.SofiaShift.StartMinutes + 0.5f;
                    return dayStarted ? dayShift.ClockText : "08:55";
                }
                // Maps 0.0 -> 1.0 smoothly onto 09:00 -> 17:00 (8 office hours = 480 minutes), then continues into Overtime
                float rawRatio = ShiftTotalSeconds > 0.01f ? (ShiftElapsedSeconds / ShiftTotalSeconds) : 0f;
                int totalMins = Mathf.Clamp(Mathf.FloorToInt(rawRatio * 480f), 0, 779);
                int hour = 9 + (totalMins / 60);
                int min = totalMins % 60;
                return IsInOvertime ? $"{hour:00}:{min:00} OT" : $"{hour:00}:{min:00}";
            }
        }

        public event Action OnShiftStateChanged;
        public event Action<AuditFileDef> OnFileChanged;
        public event Action<int, int, string> OnCitationIssued;
        public event Action<int> OnDiscrepancyMatched;
        public event Action<bool> OnInfectionChanged;
        public event Action<bool> OnFocusChanged;
        public event Action OnHardwareStateChanged;
        public event Action<string> OnShiftFailed;
        public event Action OnShiftCompleted;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Update()
        {
            if (MainMenuOverlay.IsActive) return;

            // Pause shift clock if Pause menu or a non-workstation modal is open?
            // Keep ticking during office walking (coffee/phone urgency!) except when Pause menu is open
            if (Time.timeScale <= 0.001f) return;

            if (IsFocusActive)
            {
                FocusTimeRemaining = Mathf.Max(0f, FocusTimeRemaining - Time.deltaTime);
                if (FocusTimeRemaining <= 0.001f)
                {
                    FocusTimeRemaining = 0f;
                    OnFocusChanged?.Invoke(false);
                    OnShiftStateChanged?.Invoke();
                }
            }

            if (IsHydrationActive)
            {
                HydrationTimeRemaining = Mathf.Max(0f, HydrationTimeRemaining - Time.deltaTime);
                if (HydrationTimeRemaining <= 0.001f)
                {
                    HydrationTimeRemaining = 0f;
                    OnShiftStateChanged?.Invoke();
                }
            }

            if (IsClearSightActive)
            {
                ClearSightTimeRemaining = Mathf.Max(0f, ClearSightTimeRemaining - Time.deltaTime);
                if (ClearSightTimeRemaining <= 0.001f)
                {
                    ClearSightTimeRemaining = 0f;
                    OnShiftStateChanged?.Invoke();
                }
            }

            if (!IsShiftRunning) return;

            // Day 0 training: the clock never moves.
            if (IsTrainingMode) return;

            // Spec rule: Shift clock pauses whenever a conversation, phone call, briefing, or document is open.
            if (IsClockPaused) return;

            float mult = IsInfected ? 2.0f : (IsFocusActive ? 0.4f : (IsClearSightActive ? 0.85f : 1.0f));
            ShiftElapsedSeconds += Time.deltaTime * mult;

            if (!IsInOvertime && TimeRemainingSeconds <= 60f && TimeRemainingSeconds > 0f)
            {
                urgentTickAccumulator += Time.deltaTime;
                if (urgentTickAccumulator >= 1.0f)
                {
                    urgentTickAccumulator = 0f;
                    Case01AudioSynth.Instance?.PlayUrgentTick();
                }
            }

            if (!IsInOvertime && ShiftElapsedSeconds >= ShiftTotalSeconds)
            {
                // Spec rule: Running past 17:00 triggers Overtime (+Rumor Meter), NOT game over.
                IsInOvertime = true;
                CampaignStateManager.Instance?.AddRumor(12f, "Overtime past 17:00");
                SoundManager.Instance?.Play("wrong_buzz", 0.55f);
                MissionManager.Instance?.NotifyStatus("17:00 PASSED — OVERTIME! Shift continues, but overtime raises the Rumor Meter (+12%).");
                OnShiftStateChanged?.Invoke();
            }
        }

        public void ApplyDhliPacing()
        {
            var tier = PersonalizationManager.Instance != null ? PersonalizationManager.Instance.Tier : PersonalizationManager.DifficultyTier.Balanced;
            if (tier == PersonalizationManager.DifficultyTier.Guided)
            {
                ShiftTotalSeconds = 630f; // 10m30s Guided (1h = 70s)
                PopupIntervalSeconds = 26f;
                ShowGuidedTabHints = true;
            }
            else if (tier == PersonalizationManager.DifficultyTier.Independent)
            {
                ShiftTotalSeconds = 450f; // 7m30s Independent (1h = 50s)
                PopupIntervalSeconds = 13f;
                ShowGuidedTabHints = false;
            }
            else
            {
                ShiftTotalSeconds = 540f; // 9m00s Balanced (1 real sec = 1 game min, 1h = 60s)
                PopupIntervalSeconds = 18f;
                ShowGuidedTabHints = false;
            }
        }

        public void UnlockPreShiftReady()
        {
            if (Phase != ShiftPhase.LockedPreShift) return;
            RestartFullShift();
        }

        public void StartShiftIfReady()
        {
            if (Phase == ShiftPhase.LockedPreShift &&
                (MissionManager.Instance == null || MissionManager.Instance.CurrentState >= MissionState.Alex_InspectBlogAndPolicy))
            {
                RestartFullShift();
            }
        }

        public void RestartFullShift()
        {
            ApplyDhliPacing();
            ResetBonus();
            Case01SearchEngineData.RerollOrder();
            matchedDiscrepancyIds.Clear();
            verifiedFieldKeys.Clear();
            fieldProofLabels.Clear();
            inspectedSslFiles.Clear();
            CurrentFileIndex = 0;
            Citations = 0;
            TotalCitationsIssued = 0;
            ShiftElapsedSeconds = 0f;
            IsInOvertime = false;
            waveCheckpointElapsed = 0f;
            waveCheckpointFileIndex = 0;
            IsInfected = false;
            IsC2NetworkLocked = false;
            ActiveBreachTier = 1;
            IsLanConnected = true;
            IsCryptoKeyPlugged = true;
            IsDisplayCableConnected = true;
            IsPcPoweredOn = true;
            IsPcBooting = false;
            IsRogueUsbPresent = true;
            IsRogueUsbRemoved = false;
            HasAdShieldModule = false;
            HasWhoisLensModule = false;
            HasCertGuardModule = false;
            HasBreachCheatCard = false;
            HasPocketCoffeeInInventory = false;
            HasUsedCoffeeMug = false;
            HasUsedPocketCoffee = false;
            HasUsedWaterBuff = false;
            HasUsedWindowBuff = false;
            HasUsedWellLitBuff = false;
            TyposquatsCaughtCount = 0;
            FocusTimeRemaining = 0f;
            HydrationTimeRemaining = 0f;
            ClearSightTimeRemaining = 0f;
            MalwareBlockedCount = 0;
            MalwarePurgedCount = 0;
            InfectionsCount = 0;
            CompletedAtMinutes = -1;
            FilesAuditedCount = 0;
            DiscrepanciesLoggedTotal = 0;
            VerifiedFieldsTotal = 0;
            CleanAuditStreak = 0;
            LastStampHadFullAuditBonus = false;
            LastStampDhliAwarded = 0;
            FailReason = "";
            shiftElapsedAtInfectionStart = 0f;
            breachesPurgedThisWave = 0;
            Phase = ShiftPhase.Wave1;

            Case01ThreatController.Instance?.ResetForNewShift();
            Case01DesktopApps.Instance?.ResetForNewShift();
            Case01BreachMinigame.Instance?.ResetForNewShift();
            Case01WorkstationUI.Instance?.ResetForNewShift();
            OfficeWorldEnricher.Instance?.ResetDrawerItemsForShiftRestart();
            OfficePropInteractions.Instance?.ResetPropsForNewShift();

            OnInfectionChanged?.Invoke(false);
            OnFocusChanged?.Invoke(false);
            OnHardwareStateChanged?.Invoke();
            OnShiftStateChanged?.Invoke();
            OnFileChanged?.Invoke(CurrentFile);
        }

        /// <summary>Day 0: starts the 3-site practice shift (no clock, no penalties, training dataset).</summary>
        public void BeginTrainingShift()
        {
            IsTrainingMode = true;
            RestartFullShift();
        }

        /// <summary>Day 0: leaves training and puts the workstation back into a clean pre-shift state for Day 1.</summary>
        public void EndTrainingShift()
        {
            if (!IsTrainingMode) return;
            IsTrainingMode = false;
            RestartFullShift();
            Phase = ShiftPhase.LockedPreShift;
            OnShiftStateChanged?.Invoke();
        }

        public void RetryCurrentWave()
        {
            // Clear discrepancies & verified checks belonging to the retried wave onward
            int waveStart = waveCheckpointFileIndex;
            AuditFileDef[] activeFiles = Case01AuditData.ActiveFiles;
            for (int f = waveStart; f < activeFiles.Length; f++)
            {
                AuditFileDef fDef = activeFiles[f];
                foreach (int reqId in fDef.requiredDiscrepancyIds)
                {
                    matchedDiscrepancyIds.Remove(reqId);
                }
                for (int fi = 0; fi < fDef.fields.Length; fi++)
                {
                    if (fDef.fields[fi].discrepancyId >= 0) matchedDiscrepancyIds.Remove(fDef.fields[fi].discrepancyId);
                    int key = MakeFieldKey(f, fi);
                    verifiedFieldKeys.Remove(key);
                    fieldProofLabels.Remove(key);
                }
                inspectedSslFiles.Remove(f);
            }
            CleanAuditStreak = 0;

            CurrentFileIndex = waveCheckpointFileIndex;
            FilesAuditedCount = waveCheckpointFileIndex;
            Citations = 0;
            // Guarantee at least 120s left on the shift clock so retrying a wave after timeout is never an unwinnable soft-lock
            ShiftElapsedSeconds = Mathf.Min(waveCheckpointElapsed, Mathf.Max(0f, ShiftTotalSeconds - 120f));
            IsInfected = false;
            IsC2NetworkLocked = false;
            IsLanConnected = true;
            IsCryptoKeyPlugged = true;
            IsDisplayCableConnected = true;
            IsRogueUsbPresent = !IsRogueUsbRemoved && waveCheckpointFileIndex >= 6;
            FocusTimeRemaining = 0f;
            HydrationTimeRemaining = 0f;
            ClearSightTimeRemaining = 0f;
            breachesPurgedThisWave = 0;
            FailReason = "";
            Phase = waveCheckpointFileIndex == 0 ? ShiftPhase.Wave1
                  : (waveCheckpointFileIndex == 3 ? ShiftPhase.Wave2 : ShiftPhase.Wave3);

            Case01ThreatController.Instance?.ClearAllThreats();
            OnInfectionChanged?.Invoke(false);
            OnFocusChanged?.Invoke(false);
            OnHardwareStateChanged?.Invoke();
            OnShiftStateChanged?.Invoke();
            OnFileChanged?.Invoke(CurrentFile);
        }

        private static int MakeFieldKey(int fileIndex, int fieldIndex) => fileIndex * 16 + fieldIndex;

        public bool HasMatchedDiscrepancy(int id) => id >= 0 && matchedDiscrepancyIds.Contains(id);

        public bool HasVerifiedField(int fileIndex, int fieldIndex) =>
            verifiedFieldKeys.Contains(MakeFieldKey(fileIndex, fieldIndex));

        public string GetFieldProofLabel(int fileIndex, int fieldIndex)
        {
            return fieldProofLabels.TryGetValue(MakeFieldKey(fileIndex, fieldIndex), out string lbl) ? lbl : "";
        }

        public bool HasInspectedSsl(int fileIndex) => inspectedSslFiles.Contains(fileIndex);

        public void RecordSslInspected(int fileIndex)
        {
            if (fileIndex < 0) return;
            if (inspectedSslFiles.Add(fileIndex))
            {
                OnShiftStateChanged?.Invoke();
            }
        }

        public int CountMatchedForCurrentFile()
        {
            int count = 0;
            foreach (int id in CurrentFile.requiredDiscrepancyIds)
            {
                if (matchedDiscrepancyIds.Contains(id)) count++;
            }
            return count;
        }

        public int CountCaughtDiscrepanciesForCurrentFile()
        {
            int count = 0;
            AuditFileDef f = CurrentFile;
            for (int i = 0; i < f.fields.Length; i++)
            {
                if (f.fields[i].discrepancyId >= 0 && matchedDiscrepancyIds.Contains(f.fields[i].discrepancyId))
                    count++;
            }
            return count;
        }

        public int CountVerifiedForCurrentFile()
        {
            int count = 0;
            AuditFileDef f = CurrentFile;
            for (int i = 0; i < f.fields.Length; i++)
            {
                if (HasVerifiedField(f.index, i)) count++;
            }
            return count;
        }

        public int CountCheckableForCurrentFile()
        {
            int count = 0;
            AuditFileDef f = CurrentFile;
            for (int i = 0; i < f.fields.Length; i++)
            {
                if (f.fields[i].IsCheckable) count++;
            }
            return count;
        }

        public int CountCheckedForCurrentFile()
        {
            return CountCaughtDiscrepanciesForCurrentFile() + CountVerifiedForCurrentFile();
        }

        public bool IsFullAuditReadyForCurrentFile()
        {
            int checkable = CountCheckableForCurrentFile();
            return checkable > 0 && CountCheckedForCurrentFile() >= checkable;
        }

        public bool RecordFieldVerified(int fileIndex, int fieldIndex, string refBadge = null)
        {
            if (fileIndex < 0 || fieldIndex < 0) return false;
            int key = MakeFieldKey(fileIndex, fieldIndex);
            if (!verifiedFieldKeys.Add(key)) return false;
            if (!string.IsNullOrEmpty(refBadge)) fieldProofLabels[key] = refBadge;
            VerifiedFieldsTotal++;
            Case01AudioSynth.Instance?.PlayVerifyTick();
            OnShiftStateChanged?.Invoke();
            return true;
        }

        public bool RecordDiscrepancyMatched(int discrepancyId, int fileIndex = -1, int fieldIndex = -1, string refBadge = null)
        {
            if (discrepancyId < 0 || matchedDiscrepancyIds.Contains(discrepancyId)) return false;
            matchedDiscrepancyIds.Add(discrepancyId);
            if (fileIndex >= 0 && fieldIndex >= 0 && !string.IsNullOrEmpty(refBadge))
            {
                fieldProofLabels[MakeFieldKey(fileIndex, fieldIndex)] = refBadge;
            }
            DiscrepanciesLoggedTotal++;
            Case01AudioSynth.Instance?.PlayDiscrepancyMatch();
            OnDiscrepancyMatched?.Invoke(discrepancyId);
            OnShiftStateChanged?.Invoke();
            return true;
        }

        public bool EvaluateStamp(AuditVerdict verdict, out string feedback)
        {
            if (!IsShiftRunning)
            {
                feedback = HasPendingSupervisorCall
                    ? "Answer the ringing Supervisor telephone on your desk first!"
                    : "Shift is not active.";
                return false;
            }

            AuditFileDef file = CurrentFile;
            Case01AudioSynth.Instance?.PlayStampThud();

            if (IsTrainingMode)
            {
                return EvaluateTrainingStamp(verdict, file, out feedback);
            }

            if (verdict == file.correctVerdict)
            {
                FilesAuditedCount++;
                CleanAuditStreak++;
                int reqCount = file.requiredDiscrepancyIds.Length;
                int matchedCount = CountMatchedForCurrentFile();
                bool fullAuditBonus = IsFullAuditReadyForCurrentFile() && (reqCount == 0 || matchedCount >= reqCount);
                // Base +6 when all required contradictions caught (or clean VERIFIED file), +4 otherwise, plus optional +2 Full Audit Bonus!
                int dhliBonus = ((reqCount == 0 || matchedCount >= reqCount) ? 6 : 4) + (fullAuditBonus ? 2 : 0);
                LastStampHadFullAuditBonus = fullAuditBonus;
                LastStampDhliAwarded = dhliBonus;
                PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Reliability, dhliBonus);
                Case01AudioSynth.Instance?.PlayStampSuccess(CleanAuditStreak >= 3 || fullAuditBonus);
                if (fullAuditBonus) AddBonus(1, "all claims checked");

                string bonusTag = fullAuditBonus ? " ★ ALL CHECKED +1 BONUS" : "";
                string streakTag = CleanAuditStreak >= 3 ? $"  •  {CleanAuditStreak}x STREAK" : "";

                if (CurrentFileIndex == 2)
                {
                    Phase = ShiftPhase.WaitingSupervisorCall1;
                    Case01ThreatController.Instance?.ClearPopupsOnly();
                    feedback = "First batch done. Your desk phone is ringing.";
                    OnShiftStateChanged?.Invoke();
                    return true;
                }

                if (CurrentFileIndex == 5)
                {
                    CampaignStateManager.Instance?.AddRumor(-2f, "Accurate audit");
                    Phase = ShiftPhase.WaitingSupervisorCall2;
                    Case01ThreatController.Instance?.ClearPopupsOnly();
                    feedback = "Second batch done. Your desk phone is ringing.";
                    OnShiftStateChanged?.Invoke();
                    return true;
                }

                if (CurrentFileIndex >= Case01AuditData.ActiveFiles.Length - 1)
                {
                    CampaignStateManager.Instance?.AddRumor(-3f, "Completed Case 01 audit queue");
                    CompletedAtMinutes = IsInOvertime ? 480 : Mathf.Clamp(Mathf.FloorToInt(NormalizedShiftProgress * 480f), 0, 480);
                    Phase = ShiftPhase.ShiftCompleted;
                    Case01ThreatController.Instance?.ClearAllThreats();
                    feedback = (FinishedFast ? $"All 9 websites checked by {CompletedClockText}. That was fast! " : "All 9 websites checked! ") + $"(+{dhliBonus} DHLI{bonusTag})  Now call Alex back on your desk phone.";
                    OnShiftStateChanged?.Invoke();
                    OnShiftCompleted?.Invoke();
                    MissionManager.Instance?.CompleteAlexBlogInspection();
                    return true;
                }

                CampaignStateManager.Instance?.AddRumor(-2f, "Accurate audit");
                CurrentFileIndex++;
                feedback = $"[{FormatVerdict(verdict)}] ACCEPTED ✓ (+{dhliBonus} DHLI{bonusTag}{streakTag}) — Loading {CurrentFile.code}...";
                Case01DesktopApps.Instance?.OnShiftBeat(CurrentFileIndex, CurrentWave);
                OnShiftStateChanged?.Invoke();
                OnFileChanged?.Invoke(CurrentFile);
                return true;
            }
            else
            {
                CleanAuditStreak = 0;
                LastStampHadFullAuditBonus = false;
                LastStampDhliAwarded = 0;
                Citations++;
                TotalCitationsIssued++;
                PersonalizationManager.Instance?.RecordMistake(DhliDomain.Reliability, 8);
                CampaignStateManager.Instance?.AddRumor(8f, "Wrong audit citation");
                Case01AudioSynth.Instance?.PlayCitationPrint();
                OnCitationIssued?.Invoke(Citations, MaxCitations, file.citationReason);

                if (Citations >= MaxCitations)
                {
                    // Three wrong stamps: the shift fails. The player retries from the start of this batch (wave checkpoint).
                    feedback = "Third wrong stamp. Shift failed.";
                    TriggerShiftFail("Three wrong stamps in one batch. Director Ferretti takes you off this batch.\n\n\"Take a breath. Start this batch again, and check every claim before you stamp.\"");
                    return false;
                }

                feedback = $"Wrong stamp ({Citations} of {MaxCitations}). {file.citationReason}";
                OnShiftStateChanged?.Invoke();
                return false;
            }
        }

        private bool EvaluateTrainingStamp(AuditVerdict verdict, AuditFileDef file, out string feedback)
        {
            int fileIdx = CurrentFileIndex;
            if (CountCheckedForCurrentFile() == 0)
            {
                SoundManager.Instance?.Play("wrong_buzz", 0.4f);
                feedback = "Check the claims first: click a claim, then the record that matches it.";
                return false;
            }
            if (verdict != file.correctVerdict)
            {
                // Practice: no citation, no Rumor Meter, no DHLI change. Just a gentle hint.
                LastStampHadFullAuditBonus = false;
                LastStampDhliAwarded = 0;
                SoundManager.Instance?.Play("wrong_buzz", 0.5f);
                feedback = file.citationReason;
                OnTrainingStamp?.Invoke(fileIdx, false);
                OnShiftStateChanged?.Invoke();
                return false;
            }

            FilesAuditedCount++;
            CleanAuditStreak++;
            LastStampHadFullAuditBonus = false;
            LastStampDhliAwarded = 0;
            Case01AudioSynth.Instance?.PlayStampSuccess(false);
            OnTrainingStamp?.Invoke(fileIdx, true);

            if (CurrentFileIndex >= Day0TrainingData.Files.Length - 1)
            {
                Phase = ShiftPhase.ShiftCompleted;
                Case01ThreatController.Instance?.ClearAllThreats();
                feedback = $"[{FormatVerdict(verdict)}] Correct! All 3 practice cases done.";
                OnShiftStateChanged?.Invoke();
                OnTrainingCompleted?.Invoke();
                return true;
            }

            CurrentFileIndex++;
            feedback = $"[{FormatVerdict(verdict)}] Correct! Loading the next practice case...";
            OnShiftStateChanged?.Invoke();
            OnFileChanged?.Invoke(CurrentFile);
            return true;
        }

        public void ResolvePendingSupervisorCall()
        {
            if (Phase == ShiftPhase.WaitingSupervisorCall1)
            {
                CurrentFileIndex = 3;
                waveCheckpointFileIndex = 3;
                waveCheckpointElapsed = ShiftElapsedSeconds;
                Citations = 0;
                breachesPurgedThisWave = 0;
                Phase = ShiftPhase.Wave2;
                Case01DesktopApps.Instance?.OnShiftBeat(CurrentFileIndex, 2);
                OnShiftStateChanged?.Invoke();
                OnFileChanged?.Invoke(CurrentFile);
            }
            else if (Phase == ShiftPhase.WaitingSupervisorCall2)
            {
                CurrentFileIndex = 6;
                waveCheckpointFileIndex = 6;
                waveCheckpointElapsed = ShiftElapsedSeconds;
                Citations = 0;
                breachesPurgedThisWave = 0;
                Phase = ShiftPhase.Wave3;
                if (!IsRogueUsbRemoved) IsRogueUsbPresent = true;
                Case01DesktopApps.Instance?.OnShiftBeat(CurrentFileIndex, 3);
                OnHardwareStateChanged?.Invoke();
                OnShiftStateChanged?.Invoke();
                OnFileChanged?.Invoke(CurrentFile);
            }
        }

        public void SetInfected(bool infected, bool c2NetworkLocked = false)
        {
            bool newlyInfected = infected && !IsInfected;
            if (infected)
            {
                // Day 0 practice: always the easy grid and never the network lock (training file 3 counts as "wave 3")
                ActiveBreachTier = IsTrainingMode ? 1 : (CurrentWave >= 3 ? 3 : (CurrentWave == 2 ? 2 : 1));
                IsC2NetworkLocked = !IsTrainingMode && c2NetworkLocked && IsLanConnected;
                if (newlyInfected && !IsTrainingMode)
                {
                    InfectionsCount++;
                    shiftElapsedAtInfectionStart = ShiftElapsedSeconds;
                    // Falling for a trap hurts Privacy DHLI & raises shared Rumor Meter
                    PersonalizationManager.Instance?.RecordMistake(DhliDomain.Privacy, 6);
                    CampaignStateManager.Instance?.AddRumor(6f, "Workstation security breach");
                }
            }
            else
            {
                IsC2NetworkLocked = false;
            }
            if (IsInfected == infected && !infected)
            {
                OnHardwareStateChanged?.Invoke();
                OnShiftStateChanged?.Invoke();
                return;
            }
            IsInfected = infected;
            OnInfectionChanged?.Invoke(infected);
            OnHardwareStateChanged?.Invoke();
            OnShiftStateChanged?.Invoke();
        }

        public void SetLanConnected(bool connected)
        {
            if (IsLanConnected == connected) return;
            IsLanConnected = connected;
            if (!connected && IsC2NetworkLocked)
            {
                IsC2NetworkLocked = false;
                Case01AudioSynth.Instance?.PlayFirewallPurge();
                Case01BreachMinigame.Instance?.AddThreatLog("AIR-GAP CONFIRMED: Ethernet unplugged — C2 persistence severed!");
                Case01DesktopApps.Instance?.AppendCaseNote("HARDWARE: Unplugged LAN cable at PC Tower to break C2 lock.");
            }
            OnHardwareStateChanged?.Invoke();
            OnShiftStateChanged?.Invoke();
        }

        public void SetCryptoKeyPlugged(bool plugged)
        {
            if (IsCryptoKeyPlugged == plugged) return;
            IsCryptoKeyPlugged = plugged;
            OnHardwareStateChanged?.Invoke();
            OnShiftStateChanged?.Invoke();
        }

        public void SetDisplayCableConnected(bool connected)
        {
            if (IsDisplayCableConnected == connected) return;
            IsDisplayCableConnected = connected;
            OnHardwareStateChanged?.Invoke();
            OnShiftStateChanged?.Invoke();
        }

        public void SetInitialPoweredOffState()
        {
            IsPcPoweredOn = false;
            IsPcBooting = false;
            OnHardwareStateChanged?.Invoke();
            OnShiftStateChanged?.Invoke();
        }

        public void SetPcPoweredOn(bool poweredOn)
        {
            if (IsPcPoweredOn == poweredOn) return;
            IsPcPoweredOn = poweredOn;
            OnHardwareStateChanged?.Invoke();
            OnShiftStateChanged?.Invoke();
        }

        public void SetPcBooting(bool booting)
        {
            if (IsPcBooting == booting) return;
            IsPcBooting = booting;
            OnHardwareStateChanged?.Invoke();
            OnShiftStateChanged?.Invoke();
        }

        public void ForcePcOnline()
        {
            IsPcPoweredOn = true;
            IsPcBooting = false;
            OnHardwareStateChanged?.Invoke();
            OnShiftStateChanged?.Invoke();
        }

        public bool RemoveRogueUsb()
        {
            if (!IsRogueUsbPresent || IsRogueUsbRemoved) return false;
            IsRogueUsbPresent = false;
            IsRogueUsbRemoved = true;
            PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Privacy, 5);
            AddBonus(2, "hidden USB found");
            Case01DesktopApps.Instance?.AppendCaseNote("Removed a USB stick that wasn't ours from the back of the PC. Fewer pop-ups now.");
            Case01DesktopApps.Instance?.PushCustomChatLine("<color=#67E8F9><b>[IT · Marco]:</b></color> Wait, someone plugged a strange USB stick into your PC? Good eyes. That thing was spying on you and pushing pop-ups.");
            OnHardwareStateChanged?.Invoke();
            OnShiftStateChanged?.Invoke();
            return true;
        }

        public bool ActivateWellLitOfficeBonus()
        {
            if (HasUsedWellLitBuff) return false;
            HasUsedWellLitBuff = true;
            ClearSightTimeRemaining = Mathf.Max(ClearSightTimeRemaining, OneInGameHourSeconds);
            PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Navigation, 3);
            OnShiftStateChanged?.Invoke();
            return true;
        }

        public bool InstallDefenderModule(string moduleId)
        {
            bool changed = false;
            switch (moduleId)
            {
                case "adshield":
                    if (!HasAdShieldModule) { HasAdShieldModule = true; changed = true; }
                    break;
                case "whoislens":
                    if (!HasWhoisLensModule) { HasWhoisLensModule = true; changed = true; }
                    break;
                case "certguard":
                    if (!HasCertGuardModule) { HasCertGuardModule = true; changed = true; }
                    break;
            }
            if (!changed) return false;
            Case01AudioSynth.Instance?.PlayModuleInstall();
            PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Navigation, 8);
            Case01DesktopApps.Instance?.AppendCaseNote($"DEFENDER UPGRADE: Installed signed module '{moduleId}'.");
            Case01BreachMinigame.Instance?.AddThreatLog($"MODULE INSTALLED: {moduleId} verified via updates.dhio.europa.eu.");
            OnShiftStateChanged?.Invoke();
            return true;
        }

        public void RecordTyposquatCaught()
        {
            TyposquatsCaughtCount++;
            AddBonus(1, "fake site reported");
            PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Navigation, 3);
            OnShiftStateChanged?.Invoke();
        }

        // ================= INVESTIGATOR BONUS (optional curiosity rewards) =================

        /// <summary>Bonus points for optional curiosity: reporting fake sites, finding the hidden USB stick.</summary>
        public int BonusPoints { get; private set; }
        public int BonusFakeSitesReported { get; private set; }
        public bool BonusHiddenUsbFound { get; private set; }
        public int BonusFullChecks { get; private set; }

        /// <summary>Real-shift infections (traps that got through).</summary>
        public int InfectionsCount { get; private set; }
        /// <summary>Shift minutes after 09:00 when the last website was stamped (-1 = not finished).</summary>
        public int CompletedAtMinutes { get; private set; } = -1;
        /// <summary>Finished all websites by 13:00 without overtime.</summary>
        public bool FinishedFast => CompletedAtMinutes >= 0 && CompletedAtMinutes <= 240;
        public string CompletedClockText => CompletedAtMinutes < 0 ? "" : $"{9 + CompletedAtMinutes / 60:00}:{CompletedAtMinutes % 60:00}";

        /// <summary>Fired with (points added, reason) so the PC can show a small "+1 BONUS" tag.</summary>
        public event Action<int, string> OnBonusAwarded;

        public void AddBonus(int points, string reason)
        {
            if (points <= 0) return;
            BonusPoints += points;
            if (reason == "fake site reported") BonusFakeSitesReported++;
            if (reason == "hidden USB found") BonusHiddenUsbFound = true;
            if (reason == "all claims checked") BonusFullChecks++;
            OnBonusAwarded?.Invoke(points, reason);
        }

        /// <summary>One line for the end-of-day report, e.g. "+3 (2 fake sites reported, hidden USB found)".</summary>
        public string BuildBonusSummary()
        {
            if (BonusPoints <= 0) return "";
            var parts = new System.Collections.Generic.List<string>();
            if (BonusFakeSitesReported > 0) parts.Add(BonusFakeSitesReported == 1 ? "1 fake site reported" : $"{BonusFakeSitesReported} fake sites reported");
            if (BonusFullChecks > 0) parts.Add(BonusFullChecks == 1 ? "1 site fully checked" : $"{BonusFullChecks} sites fully checked");
            if (BonusHiddenUsbFound) parts.Add("hidden USB found");
            return $"+{BonusPoints}" + (parts.Count > 0 ? $"  ({string.Join(", ", parts)})" : "");
        }

        public void ResetBonus()
        {
            BonusPoints = 0;
            BonusFakeSitesReported = 0;
            BonusHiddenUsbFound = false;
            BonusFullChecks = 0;
        }

        public float RecoverClockSeconds(float seconds)
        {
            if (!IsShiftRunning) return 0f;
            // Prevent infinite time-rewind farming: never rewind earlier than when this breach began
            float floorTime = Mathf.Max(0f, shiftElapsedAtInfectionStart);
            float before = ShiftElapsedSeconds;
            ShiftElapsedSeconds = Mathf.Max(floorTime, ShiftElapsedSeconds - seconds);
            OnShiftStateChanged?.Invoke();
            return Mathf.Max(0f, before - ShiftElapsedSeconds);
        }

        public void RecordPopupBlocked()
        {
            MalwareBlockedCount++;
            PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Navigation, 3);
            OnShiftStateChanged?.Invoke();
        }

        public bool RecordFirewallPurged(bool gotBonus = false)
        {
            MalwarePurgedCount++;
            breachesPurgedThisWave++;
            SetInfected(false);
            // Cap DHLI rewards per wave to prevent self-infection farming
            bool rewarded = breachesPurgedThisWave <= 2;
            if (rewarded)
            {
                PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Navigation, 4);
                if (gotBonus) PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Privacy, 4);
            }
            OnShiftStateChanged?.Invoke();
            return rewarded;
        }

        public void AddClockPenaltySeconds(float seconds)
        {
            if (!IsShiftRunning) return;
            ShiftElapsedSeconds = Mathf.Min(ShiftTotalSeconds - 1f, ShiftElapsedSeconds + seconds);
            OnShiftStateChanged?.Invoke();
        }

        public (bool activated, string message) ActivateCoffeeFocus()
        {
            if (!IsShiftRunning && !HasPendingSupervisorCall)
            {
                return (false, "Fresh espresso. Save it for when the shift is running.");
            }

            float dur = OneInGameHourSeconds;
            int durSec = Mathf.RoundToInt(dur);

            if (!HasUsedCoffeeMug)
            {
                if (IsFocusActive)
                {
                    return (false, $"Coffee is still working ({Mathf.CeilToInt(FocusTimeRemaining)}s left).");
                }
                HasUsedCoffeeMug = true;
                FocusTimeRemaining = dur;
                Case01AudioSynth.Instance?.PlayFocusBoost();
                OnFocusChanged?.Invoke(true);
                OnShiftStateChanged?.Invoke();
                return (true, "Coffee break: the clock slows down and pop-ups pause for the next hour.");
            }

            if (HasPocketCoffeeInInventory && !HasUsedPocketCoffee)
            {
                if (IsFocusActive)
                {
                    return (false, $"Coffee is still working ({Mathf.CeilToInt(FocusTimeRemaining)}s left). Save the Pocket Coffee for later.");
                }
                HasPocketCoffeeInInventory = false;
                HasUsedPocketCoffee = true;
                FocusTimeRemaining = dur;
                Case01AudioSynth.Instance?.PlayFocusBoost();
                OnFocusChanged?.Invoke(true);
                OnShiftStateChanged?.Invoke();
                return (true, "Pocket Coffee: the clock slows down and pop-ups pause for the next hour.");
            }

            return (false, "The mug is empty. One coffee per day.");
        }

        public (bool activated, string message) ActivateOrPocketCoffeeFromDrawer()
        {
            if (HasUsedPocketCoffee || HasPocketCoffeeInInventory)
            {
                return (false, "Pocket Coffee already taken from Drawer B-03.");
            }

            float dur = OneInGameHourSeconds;
            int durSec = Mathf.RoundToInt(dur);

            if ((IsShiftRunning || HasPendingSupervisorCall) && !IsFocusActive)
            {
                HasUsedPocketCoffee = true;
                FocusTimeRemaining = dur;
                Case01AudioSynth.Instance?.PlayFocusBoost();
                Case01DesktopApps.Instance?.AppendCaseNote($"DRAWER B-03: Ate Pocket Coffee — 2nd Caffeine Focus ({durSec}s = 1h) activated!");
                OnFocusChanged?.Invoke(true);
                OnShiftStateChanged?.Invoke();
                return (true, "Pocket Coffee: the clock slows down and pop-ups pause for the next hour.");
            }

            HasPocketCoffeeInInventory = true;
            Case01DesktopApps.Instance?.AppendCaseNote("Drawer B-03: found Pocket Coffee. Click the empty mug later for a second coffee break.");
            OnShiftStateChanged?.Invoke();
            return (true, "Found Pocket Coffee. Click your empty mug later for a second coffee break.");
        }

        public (bool activated, string message) ActivateWaterHydration()
        {
            if (!IsShiftRunning && !HasPendingSupervisorCall)
            {
                return (false, "Fresh water. Save it for when the shift is running.");
            }
            if (HasUsedWaterBuff)
            {
                return (false, "You already had a water break today.");
            }

            float dur = OneInGameHourSeconds;
            HasUsedWaterBuff = true;
            HydrationTimeRemaining = dur;
            Case01AudioSynth.Instance?.PlayDiscrepancyMatch();
            OnShiftStateChanged?.Invoke();
            return (true, "Water break: fewer pop-ups and more time against hackers for the next hour.");
        }

        public (bool activated, string message) ActivateWindowEyeBreak()
        {
            if (!IsShiftRunning && !HasPendingSupervisorCall)
            {
                return (false, "Nice view. Save the break for when the shift is running.");
            }
            if (HasUsedWindowBuff)
            {
                return (false, "You already took an eye break today.");
            }

            HasUsedWindowBuff = true;
            Case01AudioSynth.Instance?.PlayFocusBoost();
            float dur = OneInGameHourSeconds;
            ClearSightTimeRemaining = Mathf.Max(ClearSightTimeRemaining, dur);
            OnShiftStateChanged?.Invoke();
            return (true, "Eye break: the clock runs a bit slower and the Binder points to the right record for the next hour.");
        }

        public void GrantBreachCheatCard()
        {
            if (HasBreachCheatCard) return;
            HasBreachCheatCard = true;
            PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Navigation, 4);
            Case01DesktopApps.Instance?.AppendCaseNote("DRAWER B-01: Found Marco's Hex Breach Cheat-Sheet (+4s permanent Breach trace time!).");
            OnShiftStateChanged?.Invoke();
        }

        public void GrantSpareEspressoPod()
        {
            ActivateOrPocketCoffeeFromDrawer();
        }

        public string ComputeGrade()
        {
            if (TotalCitationsIssued == 0 && !IsInOvertime && TimeRemainingSeconds >= 45f) return "S";
            if (TotalCitationsIssued <= 1 && !IsInOvertime) return "A";
            if (TotalCitationsIssued <= 3) return "B";
            return "C";
        }

        public static string FormatVerdict(AuditVerdict v)
        {
            switch (v)
            {
                case AuditVerdict.Verified: return "VERIFIED";
                case AuditVerdict.MisleadingAd: return "MISLEADING AD";
                default: return "UNVERIFIED";
            }
        }

        private void TriggerShiftFail(string reason)
        {
            FailReason = reason;
            IsInfected = false;
            FocusTimeRemaining = 0f;
            Phase = ShiftPhase.ShiftFailed;
            SoundManager.Instance?.Play("wrong_buzz", 0.85f);
            OnInfectionChanged?.Invoke(false);
            OnShiftStateChanged?.Invoke();
            OnShiftFailed?.Invoke(reason);
        }
    }
}
