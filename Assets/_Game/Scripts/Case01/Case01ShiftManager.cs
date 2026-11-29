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
        public const float FocusDurationSec = 20f;
        public const float FocusCooldownSec = 45f;
        public const float HydrationDurationSec = 30f;
        public const float HydrationCooldownSec = 60f;
        public const float ClearSightDurationSec = 25f;
        public const float ClearSightCooldownSec = 60f;

        public ShiftPhase Phase { get; private set; } = ShiftPhase.LockedPreShift;
        public int CurrentFileIndex { get; private set; }
        public int Citations { get; private set; }
        public float ShiftElapsedSeconds { get; private set; }
        public float ShiftTotalSeconds { get; private set; } = 510f;
        public float PopupIntervalSeconds { get; private set; } = 18f;
        public bool ShowGuidedTabHints { get; private set; }

        public bool IsInfected { get; private set; }
        public bool IsC2NetworkLocked { get; private set; }
        public int ActiveBreachTier { get; private set; } = 1;
        public bool IsLanConnected { get; private set; } = true;
        public bool IsCryptoKeyPlugged { get; private set; } = true;
        public bool IsDisplayCableConnected { get; private set; } = true;
        public bool IsRogueUsbPresent { get; private set; }
        public bool IsRogueUsbRemoved { get; private set; }

        public bool HasAdShieldModule { get; private set; }
        public bool HasWhoisLensModule { get; private set; }
        public bool HasCertGuardModule { get; private set; }
        public bool HasBreachCheatCard { get; private set; }
        public bool HasSpareEspressoPod { get; private set; }
        public int InstalledModuleCount => (HasAdShieldModule ? 1 : 0) + (HasWhoisLensModule ? 1 : 0) + (HasCertGuardModule ? 1 : 0);
        public int TyposquatsCaughtCount { get; private set; }

        public bool IsFocusActive => FocusTimeRemaining > 0.01f;
        public float FocusTimeRemaining { get; private set; }
        public float FocusCooldownRemaining { get; private set; }

        public bool IsHydrationActive => HydrationTimeRemaining > 0.01f;
        public float HydrationTimeRemaining { get; private set; }
        public float HydrationCooldownRemaining { get; private set; }

        public bool IsClearSightActive => ClearSightTimeRemaining > 0.01f;
        public float ClearSightTimeRemaining { get; private set; }
        public float ClearSightCooldownRemaining { get; private set; }

        private bool claimedWaterBonus;
        private bool claimedWindowBonus;

        public int MalwareBlockedCount { get; private set; }
        public int MalwarePurgedCount { get; private set; }
        public int FilesAuditedCount { get; private set; }
        public int TotalCitationsIssued { get; private set; }
        public int DiscrepanciesLoggedTotal { get; private set; }
        public string FailReason { get; private set; } = "";

        private readonly HashSet<int> matchedDiscrepancyIds = new HashSet<int>();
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
                // Maps 0.0 -> 1.0 smoothly onto 09:00 -> 17:00 (8 office hours = 480 minutes)
                int totalMins = Mathf.Clamp(Mathf.FloorToInt(NormalizedShiftProgress * 480f), 0, 480);
                int hour = 9 + (totalMins / 60);
                int min = totalMins % 60;
                return $"{hour:00}:{min:00}";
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

            if (FocusCooldownRemaining > 0f)
            {
                FocusCooldownRemaining = Mathf.Max(0f, FocusCooldownRemaining - Time.deltaTime);
            }
            if (HydrationCooldownRemaining > 0f)
            {
                HydrationCooldownRemaining = Mathf.Max(0f, HydrationCooldownRemaining - Time.deltaTime);
            }
            if (ClearSightCooldownRemaining > 0f)
            {
                ClearSightCooldownRemaining = Mathf.Max(0f, ClearSightCooldownRemaining - Time.deltaTime);
            }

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

            float mult = IsInfected ? 2.0f : (IsFocusActive ? 0.4f : (IsClearSightActive ? 0.85f : 1.0f));
            ShiftElapsedSeconds += Time.deltaTime * mult;

            if (TimeRemainingSeconds <= 60f && TimeRemainingSeconds > 0f)
            {
                urgentTickAccumulator += Time.deltaTime;
                if (urgentTickAccumulator >= 1.0f)
                {
                    urgentTickAccumulator = 0f;
                    Case01AudioSynth.Instance?.PlayUrgentTick();
                }
            }

            if (ShiftElapsedSeconds >= ShiftTotalSeconds)
            {
                ShiftElapsedSeconds = ShiftTotalSeconds;
                TriggerShiftFail("17:00 SHIFT ENDED — Backlogged VitaPulse rumors went viral before audit completion.");
            }
        }

        public void ApplyDhliPacing()
        {
            int relScore = PersonalizationManager.Instance != null ? PersonalizationManager.Instance.reliabilityScore : 55;
            if (relScore < 45)
            {
                ShiftTotalSeconds = 660f; // 11m Guided
                PopupIntervalSeconds = 26f;
                ShowGuidedTabHints = true;
            }
            else if (relScore >= 70)
            {
                ShiftTotalSeconds = 405f; // 6m45s Independent
                PopupIntervalSeconds = 13f;
                ShowGuidedTabHints = false;
            }
            else
            {
                ShiftTotalSeconds = 510f; // 8m30s Balanced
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
            CurrentFileIndex = 0;
            Citations = 0;
            TotalCitationsIssued = 0;
            ShiftElapsedSeconds = 0f;
            waveCheckpointElapsed = 0f;
            waveCheckpointFileIndex = 0;
            IsInfected = false;
            IsC2NetworkLocked = false;
            ActiveBreachTier = 1;
            IsLanConnected = true;
            IsCryptoKeyPlugged = true;
            IsDisplayCableConnected = true;
            IsRogueUsbPresent = false;
            IsRogueUsbRemoved = false;
            HasAdShieldModule = false;
            HasWhoisLensModule = false;
            HasCertGuardModule = false;
            HasBreachCheatCard = false;
            HasSpareEspressoPod = false;
            TyposquatsCaughtCount = 0;
            FocusTimeRemaining = 0f;
            FocusCooldownRemaining = 0f;
            HydrationTimeRemaining = 0f;
            HydrationCooldownRemaining = 0f;
            ClearSightTimeRemaining = 0f;
            ClearSightCooldownRemaining = 0f;
            claimedWaterBonus = false;
            claimedWindowBonus = false;
            MalwareBlockedCount = 0;
            MalwarePurgedCount = 0;
            FilesAuditedCount = 0;
            DiscrepanciesLoggedTotal = 0;
            FailReason = "";
            shiftElapsedAtInfectionStart = 0f;
            breachesPurgedThisWave = 0;
            Phase = ShiftPhase.Wave1;

            Case01ThreatController.Instance?.ResetForNewShift();
            Case01DesktopApps.Instance?.ResetForNewShift();
            Case01BreachMinigame.Instance?.ResetForNewShift();
            Case01WorkstationUI.Instance?.ResetForNewShift();
            OfficeWorldEnricher.Instance?.ResetDrawerItemsForShiftRestart();

            OnInfectionChanged?.Invoke(false);
            OnFocusChanged?.Invoke(false);
            OnHardwareStateChanged?.Invoke();
            OnShiftStateChanged?.Invoke();
            OnFileChanged?.Invoke(CurrentFile);
        }

        public void RetryCurrentWave()
        {
            // Clear discrepancies belonging to the retried wave onward
            int waveStart = waveCheckpointFileIndex;
            for (int f = waveStart; f < Case01AuditData.Files.Length; f++)
            {
                foreach (int reqId in Case01AuditData.Files[f].requiredDiscrepancyIds)
                {
                    matchedDiscrepancyIds.Remove(reqId);
                }
            }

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
            IsRogueUsbPresent = (waveCheckpointFileIndex >= 6 && !IsRogueUsbRemoved);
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

        public bool HasMatchedDiscrepancy(int id) => id >= 0 && matchedDiscrepancyIds.Contains(id);

        public int CountMatchedForCurrentFile()
        {
            int count = 0;
            foreach (int id in CurrentFile.requiredDiscrepancyIds)
            {
                if (matchedDiscrepancyIds.Contains(id)) count++;
            }
            return count;
        }

        public bool RecordDiscrepancyMatched(int discrepancyId)
        {
            if (discrepancyId < 0 || matchedDiscrepancyIds.Contains(discrepancyId)) return false;
            matchedDiscrepancyIds.Add(discrepancyId);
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
                int reqCount = file.requiredDiscrepancyIds.Length;
                int matchedCount = CountMatchedForCurrentFile();
                // Award full +6 Reliability for clean VERIFIED files too, or when all contradictions are caught
                int dhliBonus = (reqCount == 0 || matchedCount >= reqCount) ? 6 : 4;
                PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Reliability, dhliBonus);

                if (CurrentFileIndex == 2)
                {
                    Phase = ShiftPhase.WaitingSupervisorCall1;
                    Case01ThreatController.Instance?.ClearPopupsOnly();
                    feedback = "WAVE 1 COMPLETE ✓  Supervisor calling on your desk phone (Rules #3 & #4 Update)!";
                    OnShiftStateChanged?.Invoke();
                    return true;
                }

                if (CurrentFileIndex == 5)
                {
                    Phase = ShiftPhase.WaitingSupervisorCall2;
                    Case01ThreatController.Instance?.ClearPopupsOnly();
                    feedback = "WAVE 2 COMPLETE ✓  Urgent Supervisor call on your desk phone!";
                    OnShiftStateChanged?.Invoke();
                    return true;
                }

                if (CurrentFileIndex >= Case01AuditData.Files.Length - 1)
                {
                    Phase = ShiftPhase.ShiftCompleted;
                    Case01ThreatController.Instance?.ClearAllThreats();
                    feedback = "ALL 9 FILES AUDITED! Step back and confront Alex on the Desk Phone!";
                    OnShiftStateChanged?.Invoke();
                    OnShiftCompleted?.Invoke();
                    MissionManager.Instance?.CompleteAlexBlogInspection();
                    return true;
                }

                CurrentFileIndex++;
                feedback = $"[{FormatVerdict(verdict)}] ACCEPTED ✓ (+{dhliBonus} Reliability) — Loading {CurrentFile.code}...";
                Case01DesktopApps.Instance?.OnShiftBeat(CurrentFileIndex, CurrentWave);
                OnShiftStateChanged?.Invoke();
                OnFileChanged?.Invoke(CurrentFile);
                return true;
            }
            else
            {
                Citations++;
                TotalCitationsIssued++;
                PersonalizationManager.Instance?.RecordMistake(DhliDomain.Reliability, 8);
                Case01AudioSynth.Instance?.PlayCitationPrint();
                OnCitationIssued?.Invoke(Citations, MaxCitations, file.citationReason);

                if (Citations >= MaxCitations)
                {
                    TriggerShiftFail("3 CITATIONS ISSUED — Shift Suspended for Protocol Violations.");
                    feedback = "CITATION #3/3 — SHIFT SUSPENDED!";
                    return false;
                }

                feedback = $"CITATION {Citations}/{MaxCitations}: {file.citationReason}";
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
                    // Falling for a trap hurts Privacy DHLI so self-infection cannot be farmed
                    PersonalizationManager.Instance?.RecordMistake(DhliDomain.Privacy, 6);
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

        public bool RemoveRogueUsb()
        {
            if (!IsRogueUsbPresent || IsRogueUsbRemoved) return false;
            IsRogueUsbPresent = false;
            IsRogueUsbRemoved = true;
            PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Privacy, 8);
            Case01DesktopApps.Instance?.AppendCaseNote("HARDWARE: Confiscated unauthorized Rogue BadUSB dongle from PC Tower!");
            Case01DesktopApps.Instance?.PushCustomChatLine("<color=#67E8F9><b>[IT · Marco]:</b></color> Nice catch on that physical BadUSB dongle! Someone must have slipped it into Tower 12 during lunch.");
            OnHardwareStateChanged?.Invoke();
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
                return (false, "Investigator: \"Fresh espresso! Start the Case 01 Monitor audit to use Caffeine Focus.\"");
            }
            if (IsFocusActive)
            {
                return (false, $"Caffeine Focus already active ({Mathf.CeilToInt(FocusTimeRemaining)}s left)!");
            }
            if (FocusCooldownRemaining > 0.5f)
            {
                if (HasSpareEspressoPod)
                {
                    HasSpareEspressoPod = false;
                    FocusCooldownRemaining = 0f;
                    MissionManager.Instance?.NotifyStatus("Used Spare Espresso Pod from Drawer B-03 — instant Caffeine Focus!");
                }
                else
                {
                    return (false, $"Espresso machine reheating — Focus ready in {Mathf.CeilToInt(FocusCooldownRemaining)}s.");
                }
            }

            FocusTimeRemaining = FocusDurationSec;
            FocusCooldownRemaining = FocusCooldownSec;
            Case01AudioSynth.Instance?.PlayFocusBoost();
            OnFocusChanged?.Invoke(true);
            OnShiftStateChanged?.Invoke();
            return (true, "☕ CAFFEINE FOCUS ACTIVE (20s): Shift clock slowed 0.4x & pop-ups paused!");
        }

        public (bool activated, string message) ActivateWaterHydration()
        {
            if (!IsShiftRunning && !HasPendingSupervisorCall)
            {
                return (false, "Investigator: \"Stay hydrated — actual medical advice, 100% peer-reviewed.\"");
            }
            if (IsHydrationActive)
            {
                return (false, $"Hydration Clarity already active ({Mathf.CeilToInt(HydrationTimeRemaining)}s left)!");
            }
            if (HydrationCooldownRemaining > 0.5f)
            {
                return (false, $"Water cooler refilling — ready in {Mathf.CeilToInt(HydrationCooldownRemaining)}s.");
            }

            HydrationTimeRemaining = HydrationDurationSec;
            HydrationCooldownRemaining = HydrationCooldownSec;
            string bonusNote = "";
            if (!claimedWaterBonus)
            {
                claimedWaterBonus = true;
                PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Navigation, 3);
                bonusNote = " (+3 Nav DHLI)";
            }
            Case01AudioSynth.Instance?.PlayDiscrepancyMatch();
            OnShiftStateChanged?.Invoke();
            return (true, $"💧 HYDRATION CLARITY (30s): Pop-ups -30% & +4s Breach time{bonusNote}!");
        }

        public (bool activated, string message) ActivateWindowEyeBreak()
        {
            if (!IsShiftRunning && !HasPendingSupervisorCall)
            {
                return (false, "Investigator: \"Five floors up, sunshine and drifting clouds — good way to rest your eyes.\"");
            }
            if (IsClearSightActive)
            {
                return (false, $"20-20-20 Eye Break already active ({Mathf.CeilToInt(ClearSightTimeRemaining)}s left)!");
            }
            if (ClearSightCooldownRemaining > 0.5f)
            {
                return (false, $"Eyes already rested — next 20-20-20 break in {Mathf.CeilToInt(ClearSightCooldownRemaining)}s.");
            }

            ClearSightTimeRemaining = ClearSightDurationSec;
            ClearSightCooldownRemaining = ClearSightCooldownSec;
            string bonusNote = "";
            if (!claimedWindowBonus)
            {
                claimedWindowBonus = true;
                PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Reliability, 3);
                bonusNote = " (+3 Reliability DHLI)";
            }
            Case01AudioSynth.Instance?.PlayFocusBoost();
            OnShiftStateChanged?.Invoke();
            return (true, $"👁 20-20-20 EYE BREAK (25s): Clear Sight Binder Hints & calmer clock{bonusNote}!");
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
            if (HasSpareEspressoPod) return;
            HasSpareEspressoPod = true;
            if (FocusCooldownRemaining > 0.5f && !IsFocusActive && (IsShiftRunning || HasPendingSupervisorCall))
            {
                FocusCooldownRemaining = 0f;
            }
            Case01DesktopApps.Instance?.AppendCaseNote("DRAWER B-03: Found Spare Espresso Pod (bypasses 1 Caffeine Focus cooldown!).");
            OnShiftStateChanged?.Invoke();
        }

        public string ComputeGrade()
        {
            if (TotalCitationsIssued == 0 && TimeRemainingSeconds >= 60f) return "S";
            if (TotalCitationsIssued <= 1) return "A";
            if (TotalCitationsIssued <= 2) return "B";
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
