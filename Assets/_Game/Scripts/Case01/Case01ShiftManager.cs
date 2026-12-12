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
                int idx = Mathf.Clamp(CurrentFileIndex, 0, Case01AuditData.Files.Length - 1);
                return Case01AuditData.Files[idx];
            }
        }

        public float NormalizedShiftProgress =>
            ShiftTotalSeconds > 0.01f ? Mathf.Clamp01(ShiftElapsedSeconds / ShiftTotalSeconds) : 0f;

        public float TimeRemainingSeconds => Mathf.Max(0f, ShiftTotalSeconds - ShiftElapsedSeconds);

        public string ShiftClockFormatted
        {
            get
            {
                // Days 2-3 (WP4 Sofia, WP5 Daniel): their own shift clock drives the monitor and the phone display.
                HealthFiles.WP4.SofiaShift dayShift = HealthFiles.WP4.SofiaShift.Instance;
                if (dayShift != null && dayShift.IsRunning) return dayShift.ClockText;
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
            int relScore = PersonalizationManager.Instance != null ? PersonalizationManager.Instance.reliabilityScore : 55;
            if (relScore < 45)
            {
                ShiftTotalSeconds = 630f; // 10m30s Guided (1h = 70s)
                PopupIntervalSeconds = 26f;
                ShowGuidedTabHints = true;
            }
            else if (relScore >= 70)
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

        public void RetryCurrentWave()
        {
            // Clear discrepancies & verified checks belonging to the retried wave onward
            int waveStart = waveCheckpointFileIndex;
            for (int f = waveStart; f < Case01AuditData.Files.Length; f++)
            {
                AuditFileDef fDef = Case01AuditData.Files[f];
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
            IsRogueUsbPresent = !IsRogueUsbRemoved;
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

                string bonusTag = fullAuditBonus ? " ★ FULL AUDIT!" : "";
                string streakTag = CleanAuditStreak >= 3 ? $"  •  {CleanAuditStreak}x STREAK" : "";

                if (CurrentFileIndex == 2)
                {
                    Phase = ShiftPhase.WaitingSupervisorCall1;
                    Case01ThreatController.Instance?.ClearPopupsOnly();
                    feedback = $"WAVE 1 COMPLETE ✓ (+{dhliBonus} DHLI{bonusTag})  Supervisor calling on your desk phone!";
                    OnShiftStateChanged?.Invoke();
                    return true;
                }

                if (CurrentFileIndex == 5)
                {
                    CampaignStateManager.Instance?.AddRumor(-2f, "Accurate audit");
                    Phase = ShiftPhase.WaitingSupervisorCall2;
                    Case01ThreatController.Instance?.ClearPopupsOnly();
                    feedback = $"WAVE 2 COMPLETE ✓ (+{dhliBonus} DHLI{bonusTag})  Urgent Supervisor call on your desk phone!";
                    OnShiftStateChanged?.Invoke();
                    return true;
                }

                if (CurrentFileIndex >= Case01AuditData.Files.Length - 1)
                {
                    CampaignStateManager.Instance?.AddRumor(-3f, "Completed Case 01 audit queue");
                    Phase = ShiftPhase.ShiftCompleted;
                    Case01ThreatController.Instance?.ClearAllThreats();
                    feedback = $"ALL 9 FILES AUDITED! (+{dhliBonus} DHLI{bonusTag})  Step back and confront Alex on the Desk Phone!";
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

                // Spec rule: Mistakes never end the game — wrong citation raises Rumor Meter & lets player retry.
                feedback = $"CITATION #{Citations} (+8% Rumor Meter — Retry): {file.citationReason}";
                OnShiftStateChanged?.Invoke();
                return false;
            }
        }

        public void ResolvePendingSupervisorCall()
        {
            if (Phase == ShiftPhase.WaitingSupervisorCall1)
            {
                CurrentFileIndex = 3;
                waveCheckpointFileIndex = 3;
                waveCheckpointElapsed = ShiftElapsedSeconds;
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
                ActiveBreachTier = CurrentWave >= 3 ? 3 : (CurrentWave == 2 ? 2 : 1);
                IsC2NetworkLocked = c2NetworkLocked && IsLanConnected;
                if (newlyInfected)
                {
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
            PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Privacy, 10);
            Case01DesktopApps.Instance?.AppendCaseNote("HARDWARE: Removed unauthorized Unknown USB Device from USB-2 — Adware pop-up rate cut by 50%!");
            Case01DesktopApps.Instance?.PushCustomChatLine("<color=#67E8F9><b>[IT · Marco]:</b></color> Wait — someone planted an unauthorized USB dongle in Tower 12?! Nice eyes catching that! Adware traffic just dropped by 50%.");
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
            PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Navigation, 5);
            OnShiftStateChanged?.Invoke();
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
                return (false, "Investigator: \"Fresh Italian espresso! Start the Case 01 Monitor audit to use Caffeine Focus.\"");
            }

            float dur = OneInGameHourSeconds;
            int durSec = Mathf.RoundToInt(dur);

            if (!HasUsedCoffeeMug)
            {
                if (IsFocusActive)
                {
                    return (false, $"Caffeine Focus already active ({Mathf.CeilToInt(FocusTimeRemaining)}s left)!");
                }
                HasUsedCoffeeMug = true;
                FocusTimeRemaining = dur;
                Case01AudioSynth.Instance?.PlayFocusBoost();
                OnFocusChanged?.Invoke(true);
                OnShiftStateChanged?.Invoke();
                return (true, $"☕ CAFFEINE FOCUS ACTIVE ({durSec}s = 1h): Clock slowed 0.4× & pop-ups paused! (Mug emptied)");
            }

            if (HasPocketCoffeeInInventory && !HasUsedPocketCoffee)
            {
                if (IsFocusActive)
                {
                    return (false, $"Caffeine Focus already active ({Mathf.CeilToInt(FocusTimeRemaining)}s left) — save your Pocket Coffee for after!");
                }
                HasPocketCoffeeInInventory = false;
                HasUsedPocketCoffee = true;
                FocusTimeRemaining = dur;
                Case01AudioSynth.Instance?.PlayFocusBoost();
                OnFocusChanged?.Invoke(true);
                OnShiftStateChanged?.Invoke();
                return (true, $"🍫 POCKET COFFEE FOCUS ({durSec}s = 1h): Liquid espresso boost! Clock 0.4× & pop-ups paused!");
            }

            return (false, "Coffee mug is empty! (One-time Caffeine Focus already used this shift.)");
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
                return (true, $"🍫 ATE POCKET COFFEE ({durSec}s = 1h): 2nd Caffeine Focus active — clock 0.4× & pop-ups paused!");
            }

            HasPocketCoffeeInInventory = true;
            Case01DesktopApps.Instance?.AppendCaseNote("DRAWER B-03: Stashed Pocket Coffee (click Coffee Mug once empty for a 2nd 1h Caffeine Focus!).");
            OnShiftStateChanged?.Invoke();
            return (true, "🍫 Found Pocket Coffee (liquid espresso chocolates)! Click your Desk Coffee Mug when empty for a 2nd 1h Caffeine Focus.");
        }

        public (bool activated, string message) ActivateWaterHydration()
        {
            if (!IsShiftRunning && !HasPendingSupervisorCall)
            {
                return (false, "Investigator: \"Stay hydrated — actual medical advice, 100% peer-reviewed.\"");
            }
            if (HasUsedWaterBuff)
            {
                return (false, "Hydration Clarity already used this shift (1× per shift).");
            }

            float dur = OneInGameHourSeconds;
            int durSec = Mathf.RoundToInt(dur);
            HasUsedWaterBuff = true;
            HydrationTimeRemaining = dur;
            PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Navigation, 3);
            Case01AudioSynth.Instance?.PlayDiscrepancyMatch();
            OnShiftStateChanged?.Invoke();
            return (true, $"💧 HYDRATION CLARITY ({durSec}s = 1h): Pop-ups -30% & +4s Breach time (+3 Nav DHLI)!");
        }

        public (bool activated, string message) ActivateWindowEyeBreak()
        {
            if (HasUsedWindowBuff)
            {
                return (false, "You already took your 20-20-20 scenic eye break this shift.");
            }

            HasUsedWindowBuff = true;
            PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Reliability, 3);
            Case01AudioSynth.Instance?.PlayFocusBoost();

            if (!IsShiftRunning && !HasPendingSupervisorCall)
            {
                OnShiftStateChanged?.Invoke();
                return (true, "👁 Enjoyed the Milan skyline! (+3 Reliability DHLI — one-time eye break used)");
            }

            float dur = OneInGameHourSeconds;
            int durSec = Mathf.RoundToInt(dur);
            ClearSightTimeRemaining = Mathf.Max(ClearSightTimeRemaining, dur);
            OnShiftStateChanged?.Invoke();
            return (true, $"👁 20-20-20 EYE BREAK ({durSec}s = 1h): Clear Sight Binder Hints & calmer clock (+3 Reliability DHLI)!");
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
