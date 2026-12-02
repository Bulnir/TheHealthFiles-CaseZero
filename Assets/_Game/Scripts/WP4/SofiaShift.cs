using System;
using UnityEngine;

namespace HealthFiles.WP4
{
    /// <summary>
    /// WP4: the pressure rules of Sofia's case (agreed flow, 29 Nov). The game never ends early:
    ///
    ///   Shift clock   Day 2 shift, same rhythm as Alex's Day 1: starts at 09:05 (after the Director's call and the
    ///                 manual) and ends at 17:00, when Medora Live airs the viral video. The clock speed fits the shift
    ///                 into a DHLI-based budget (Guided 10 min, Balanced 7.5 min, Independent 6 min).
    ///                 Passing 17:00 = overtime: Rumor Meter +15 and a lower grade, but the case can be finished.
    ///   Rumor Meter   "#VitaPulse trending", 0-100. Rises slowly over time and with every mistake,
    ///                 drops with correct moves.
    ///   Caffeine      Desk coffee: clock and all WP4 timers at 0.4x for 20 s, 45 s cooldown (as in Alex's case).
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

        [Tooltip("Rumor Meter points added per second while the case runs.")]
        public float RumorRisePerSecond = 0.15f;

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

        /// <summary>0.4 during Caffeine Focus, otherwise 1. Used by SoftTimer and the patience bar.</summary>
        public static float CurrentTimeScale => Instance != null && Instance.IsFocusActive ? FocusClockMultiplier : 1f;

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

        /// <summary>Starts the Day 2 clock at 09:05.</summary>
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

            Rumor = 20f;
            Mistakes = 0;
            InOvertime = false;
            FocusTimeRemaining = 0f;
            FocusCooldownRemaining = 0f;
            IsRunning = true;
        }

        public void SetRunning(bool running)
        {
            IsRunning = running;
        }

        /// <summary>Positive = the rumor spreads, negative = contained. Clamped to 0-100.</summary>
        public void AddRumor(float amount)
        {
            Rumor = Mathf.Clamp(Rumor + amount, 0f, 100f);
        }

        /// <summary>A mistake: counts for the grade and pushes the Rumor Meter up. Never ends the case.</summary>
        public void RegisterMistake(string reason, float rumor)
        {
            Mistakes++;
            AddRumor(rumor);
            OnMistake?.Invoke(reason, rumor);
        }

        /// <summary>Desk coffee. Returns whether focus started, plus a status message.</summary>
        public (bool activated, string message) ActivateCoffeeFocus()
        {
            if (!IsRunning) return (false, "Fresh espresso! Save it for when Sofia's case is running.");
            if (IsFocusActive) return (false, $"Caffeine Focus already active ({Mathf.CeilToInt(FocusTimeRemaining)}s left)!");
            if (FocusCooldownRemaining > 0.5f)
                return (false, $"Espresso machine reheating. Focus ready in {Mathf.CeilToInt(FocusCooldownRemaining)}s.");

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

            if (!IsRunning) return;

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
