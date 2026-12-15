using System;
using UnityEngine;

namespace HealthFiles.Day2
{
    /// <summary>
    /// the pressure rules of Sofia's case (agreed flow, 29 Nov). The game never ends early:
    ///
    ///   Shift clock   Day 2 shift, same rhythm as Alex's Day 1: starts at 09:05 (after the Director's call and the
    ///                 manual) and ends at 17:00, when Medora Live airs the viral video. The clock speed fits the shift
    ///                 into a DHLI-based budget (Guided 10 min, Balanced 7.5 min, Independent 6 min).
    ///                 Passing 17:00 = overtime: Rumor Meter +15 and a lower grade, but the case can be finished.
    ///   Rumor Meter   "#VitaPulse trending", 0-100. Rises slowly over time and with every mistake,
    ///                 drops with correct moves.
    ///   Caffeine      Desk coffee: clock and all Day 2 timers at 0.4x for 20 s, 45 s cooldown (as in Alex's case).
    ///   Grade         S / A / B / C from mistakes, final Rumor Meter and overtime (shift slip).
    /// SofiaCaseController decides what counts as a mistake.
    /// </summary>
    public class SofiaShift : MonoBehaviour
    {
        public const float FocusDurationSec = 20f;
        public const float FocusCooldownSec = 45f;
        public const float FocusClockMultiplier = 0.4f;
        public const int StartMinutes = 9 * 60 + 5;
        public const int DeadlineMinutes = 17 * 60;
        public const string DeadlineText = "17:00";

        public static SofiaShift Instance { get; private set; }

        [Tooltip("Test only: fixed real-time length in seconds for the whole case (0 = DHLI-adaptive).")]
        public float OverrideTotalSeconds;

        [Tooltip("Name used in the coffee messages (Day 3 reuses this shift for Daniel's case).")]
        public string CaseLabel = "Sofia's case";

        /// <summary>
        /// True while a conversation, call or document is open: the shift clock and the passive rumor rise wait
        /// (Gameplay Spec: the clock pauses in conversations). The shared CampaignStateManager pause counts too.
        /// </summary>
        public Func<bool> IsClockHeld;

        public bool IsClockPaused =>
            (IsClockHeld != null && IsClockHeld()) ||
            (CampaignStateManager.Instance != null && CampaignStateManager.Instance.IsClockPaused);

        [Tooltip("Rumor Meter points added per second while the case runs.")]
        public float RumorRisePerSecond = 0.05f;

        public bool IsRunning { get; private set; }
        public float ClockMinutes { get; private set; } = StartMinutes;
        public bool InOvertime { get; private set; }
        public float Rumor { get; private set; } = 20f;
        public int Mistakes { get; private set; }
        public float FocusTimeRemaining { get; private set; }
        public float FocusCooldownRemaining { get; private set; }
        public bool IsFocusActive => FocusTimeRemaining > 0.01f;

        public float MinutesLeft => Mathf.Max(0f, DeadlineMinutes - ClockMinutes);

        public string ClockText
        {
            get
            {
                int total = Mathf.FloorToInt(ClockMinutes);
                return $"{(total / 60) % 24:00}:{total % 60:00}";
            }
        }

        /// <summary>0.4 during Caffeine Focus, 0.85 during an eye break, otherwise 1. Used by SoftTimer and the patience bar.</summary>
        public static float CurrentTimeScale =>
            Instance == null ? 1f : (Instance.IsFocusActive ? FocusClockMultiplier : (Instance.IsEyeBreakActive ? EyeBreakClockMultiplier : 1f));

        // ---- Office break buffs (water cooler + window), once per day each ----
        public const float BreakBuffRealSeconds = 60f;
        public const float EyeBreakClockMultiplier = 0.85f;
        public float WaterTimeRemaining { get; private set; }
        public float EyeBreakTimeRemaining { get; private set; }
        public bool IsWaterActive => WaterTimeRemaining > 0.01f;
        public bool IsEyeBreakActive => EyeBreakTimeRemaining > 0.01f;
        public bool HasUsedWater { get; private set; }
        public bool HasUsedWindow { get; private set; }

        /// <summary>Water cooler: for the next minute, mistakes only push the rumor half as much.</summary>
        public (bool activated, string message) ActivateWater()
        {
            if (!IsRunning) return (false, "Fresh water. Save it for when the shift is running.");
            if (HasUsedWater) return (false, "You already had a water break today.");
            HasUsedWater = true;
            WaterTimeRemaining = BreakBuffRealSeconds;
            return (true, "Water break: for the next hour, mistakes spread the rumor only half as much.");
        }

        /// <summary>café pastry. Same effect as the water break, without using up the water cooler.</summary>
        public void GrantSweetBreak()
        {
            WaterTimeRemaining = Mathf.Max(WaterTimeRemaining, BreakBuffRealSeconds);
        }

        /// <summary>Window: for the next minute, the clock and timers run at 0.85x.</summary>
        public (bool activated, string message) ActivateWindow()
        {
            if (!IsRunning) return (false, "Nice view. Save the break for when the shift is running.");
            if (HasUsedWindow) return (false, "You already took an eye break today.");
            HasUsedWindow = true;
            EyeBreakTimeRemaining = BreakBuffRealSeconds;
            return (true, "Eye break: the clock and timers run a bit slower for the next hour.");
        }

        public event Action<string, float> OnMistake;    // (reason, rumor added)
        public event Action OnOvertimeStarted;
        public event Action<bool> OnFocusChanged;        // true = started, false = ended

        private float minutesPerSecond = 1f;

        private void Awake()
        {
            Instance = this;
            SoftTimer.TimeScaleProvider = () => CurrentTimeScale;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Makes this shift the one that drives SoftTimer and Caffeine Focus. The office scene holds both Sofia's
        /// and Daniel's shift; each case calls this when it begins.
        /// </summary>
        public void MakeCurrent()
        {
            Instance = this;
            SoftTimer.TimeScaleProvider = () => CurrentTimeScale;
        }

        /// <summary>Starts the shift clock at 09:05.</summary>
        public void Begin()
        {
            ClockMinutes = StartMinutes;

            float budget = 450f;
            PersonalizationManager pm = PersonalizationManager.Instance;
            if (pm != null)
            {
                string label = pm.GetAssignedModeLabel();
                if (label.StartsWith("Guided")) budget = 600f;
                else if (label.StartsWith("Independent")) budget = 360f;
            }
            if (OverrideTotalSeconds > 0f) budget = OverrideTotalSeconds;
            minutesPerSecond = (DeadlineMinutes - ClockMinutes) / budget;

            // One shared Rumor Meter for the whole week (CampaignStateManager, Days 1-4); 20 in test scenes.
            CampaignStateManager campaign = CampaignStateManager.Instance;
            Rumor = campaign != null && campaign.IsRumorMeterEnabled ? campaign.RumorMeter : 20f;
            Mistakes = 0;
            InOvertime = false;
            FocusTimeRemaining = 0f;
            FocusCooldownRemaining = 0f;
            WaterTimeRemaining = 0f;
            EyeBreakTimeRemaining = 0f;
            HasUsedWater = false;
            HasUsedWindow = false;
            IsRunning = true;
        }

        public void SetRunning(bool running)
        {
            IsRunning = running;
        }

        /// <summary>
        /// Jumps the shift clock forward to a story time (Screenplay Day 2: lunch 12:00, back 13:00, Sofia 15:00).
        /// The player keeps the same real time until 17:00: only the clock face moves, the pace adapts.
        /// Never moves the clock back.
        /// </summary>
        public void JumpClockTo(int targetMinutes)
        {
            if (targetMinutes <= ClockMinutes || targetMinutes >= DeadlineMinutes) return;
            float realSecondsLeft = (DeadlineMinutes - ClockMinutes) / Mathf.Max(0.0001f, minutesPerSecond);
            ClockMinutes = targetMinutes;
            minutesPerSecond = (DeadlineMinutes - ClockMinutes) / Mathf.Max(1f, realSecondsLeft);
        }

        /// <summary>A rumor never dies in one day: the meter does not go below this on Sofia's day.</summary>
        public const float RumorFloor = 20f;

        public void AddRumor(float amount)
        {            // One meter for the whole week: start from the shared value, because evidence and briefings move it too.
            CampaignStateManager campaign = CampaignStateManager.Instance;
            bool shared = campaign != null && campaign.IsRumorMeterEnabled;
            float current = shared ? campaign.RumorMeter : Rumor;
            Rumor = Mathf.Clamp(current + amount, RumorFloor, 100f);
            if (shared) campaign.SetRumor(Rumor);}

    
        /// <summary>A mistake: counts for the grade and pushes the Rumor Meter up. Never ends the case.</summary>
        public void RegisterMistake(string reason, float rumor)
        {
            Mistakes++;
            if (IsWaterActive) rumor *= 0.5f;
            AddRumor(rumor);
            OnMistake?.Invoke(reason, rumor);
        }

        /// <summary>Desk coffee. Returns whether focus started, plus a status message.</summary>
        public (bool activated, string message) ActivateCoffeeFocus()
        {
            if (!IsRunning) return (false, $"Fresh espresso! Save it for when {CaseLabel} is running.");
            if (IsFocusActive) return (false, $"Caffeine Focus already active ({Mathf.CeilToInt(FocusTimeRemaining)}s left)!");
            if (FocusCooldownRemaining > 0.5f)
            {
                // Caffè Aurora takeaway cup (Day 2+): one extra Focus while the espresso machine reheats.
                CampaignStateManager campaign = CampaignStateManager.Instance;
                if (campaign != null && campaign.ConsumeCafeTakeawayCup())
                {
                    FocusTimeRemaining = FocusDurationSec;
                    OnFocusChanged?.Invoke(true);
                    return (true, "Caffè Aurora takeaway cup: CAFFEINE FOCUS (20 s), the clock and every timer slow down to 0.4x.");
                }
                return (false, $"Espresso machine reheating. Focus ready in {Mathf.CeilToInt(FocusCooldownRemaining)}s.");
            }

            FocusTimeRemaining = FocusDurationSec;
            FocusCooldownRemaining = FocusCooldownSec;
            OnFocusChanged?.Invoke(true);
            return (true, "CAFFEINE FOCUS (20 s): the clock and every timer slow down to 0.4x.");
        }

        /// <summary>S: no mistakes, rumor contained, on time. Then A / B / C.</summary>
        public string ComputeGrade()
        {
            if (Mistakes == 0 && Rumor < 35f && !InOvertime) return "S";
            if (Mistakes <= 2 && Rumor < 55f && !InOvertime) return "A";
            if (Mistakes <= 5 && Rumor < 80f) return "B";
            return "C";
        }

        private void Update()
        {
            float realDt = Time.deltaTime;
            if (FocusCooldownRemaining > 0f) FocusCooldownRemaining = Mathf.Max(0f, FocusCooldownRemaining - realDt);
            if (IsFocusActive)
            {
                FocusTimeRemaining = Mathf.Max(0f, FocusTimeRemaining - realDt);
                if (FocusTimeRemaining <= 0.001f) OnFocusChanged?.Invoke(false);
            }
            if (WaterTimeRemaining > 0f) WaterTimeRemaining = Mathf.Max(0f, WaterTimeRemaining - realDt);
            if (EyeBreakTimeRemaining > 0f) EyeBreakTimeRemaining = Mathf.Max(0f, EyeBreakTimeRemaining - realDt);

            if (!IsRunning || IsClockPaused) return;

            float dt = realDt * CurrentTimeScale;
            ClockMinutes += minutesPerSecond * dt;
            AddRumor(RumorRisePerSecond * dt);

            if (!InOvertime && ClockMinutes >= DeadlineMinutes)
            {
                InOvertime = true;
                AddRumor(15f);
                OnOvertimeStarted?.Invoke();
            }
        }
    }
}
