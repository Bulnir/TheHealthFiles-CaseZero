using System;
using UnityEngine;

namespace HealthFiles.Day2
{
    /// <summary>
    /// Shared "soft" timer (written by Day 2, reused by Day 3 for Daniel's portal session and the finale).
    ///
    /// Soft means: when time runs out NOTHING fails. The owner only gets an OnExpired callback,
    /// and decides what happens (lower case grade, Rumor Meter bump, a line of dialogue...).
    ///
    /// Personalization: the duration is scaled by the player's DHLI profile.
    /// Players in Guided mode for the given DHLI domain get 1.5x the time.
    ///
    /// Usage:
    ///   SoftTimer timer = SoftTimer.Attach(gameObject);
    ///   timer.Begin(150f, DhliDomain.Reliability, onTick: r => label.text = CaseUI.FormatTime(r), onExpired: () => {...});
    ///   timer.Stop();
    /// </summary>
    public class SoftTimer : MonoBehaviour
    {
        public const float GuidedMultiplier = 1.5f;

        /// <summary>
        /// Optional global time multiplier (Day 2 sets it to 0.4 during Caffeine Focus). Null = always 1.
        /// </summary>
        public static Func<float> TimeScaleProvider;

        public float Duration { get; private set; }
        public float Remaining { get; private set; }
        public bool IsRunning { get; private set; }
        public bool HasExpired { get; private set; }

        private Action<float> tickCallback;
        private Action expiredCallback;

        /// <summary>Adds a new SoftTimer component to a GameObject.</summary>
        public static SoftTimer Attach(GameObject host)
        {
            return host.AddComponent<SoftTimer>();
        }

        /// <summary>Returns the duration adjusted to the player's DHLI mode for this domain.</summary>
        public static float ScaledDuration(float baseSeconds, DhliDomain domain)
        {
            PersonalizationManager pm = PersonalizationManager.Instance;
            if (pm != null && pm.IsGuidedMode(domain))
                return baseSeconds * GuidedMultiplier;
            return baseSeconds;
        }

        /// <summary>Starts (or restarts) the timer.</summary>
        public void Begin(float baseSeconds, DhliDomain domain, Action<float> onTick = null, Action onExpired = null)
        {
            Duration = ScaledDuration(baseSeconds, domain);
            Remaining = Duration;
            tickCallback = onTick;
            expiredCallback = onExpired;
            HasExpired = false;
            IsRunning = true;
            tickCallback?.Invoke(Remaining);
        }

        /// <summary>Stops the timer without calling OnExpired.</summary>
        public void Stop()
        {
            IsRunning = false;
        }

        /// <summary>Removes time (a penalty). The timer still ends through Update, so OnExpired fires normally.</summary>
        public void Penalize(float seconds)
        {
            if (!IsRunning) return;
            Remaining = Mathf.Max(0.01f, Remaining - seconds);
            tickCallback?.Invoke(Remaining);
        }

        /// <summary>0-1 share of time left (for bars).</summary>
        public float Fraction => Duration > 0f ? Mathf.Clamp01(Remaining / Duration) : 0f;

        private void Update()
        {
            if (!IsRunning) return;

            float scale = TimeScaleProvider != null ? TimeScaleProvider() : 1f;
            Remaining -= Time.deltaTime * scale;
            if (Remaining <= 0f)
            {
                Remaining = 0f;
                IsRunning = false;
                HasExpired = true;
                tickCallback?.Invoke(0f);
                expiredCallback?.Invoke();
                return;
            }
            tickCallback?.Invoke(Remaining);
        }
    }
}
