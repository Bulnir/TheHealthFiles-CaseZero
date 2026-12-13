using System;
using UnityEngine;

namespace HealthFiles
{
    /// <summary>
    /// WP2: Animates real-time 3D Hour, Minute, and Red Second hands on the Office Wall Clock
    /// synced to the player's actual local system clock!
    /// </summary>
    public class RealTimeWallClock : MonoBehaviour
    {
        [SerializeField] private Transform hourHand;
        [SerializeField] private Transform minuteHand;
        [SerializeField] private Transform secondHand;

        public void Configure(Transform hour, Transform minute, Transform second)
        {
            hourHand = hour;
            minuteHand = minute;
            secondHand = second;
        }

        // Story time when no shift clock is running: starts at 08:50 each day and drifts slowly forward.
        private float storyMinutes = 8 * 60 + 50;
        private int lastDay = -1;
        private const float StoryMinutesPerSecond = 1f / 6f;

        /// <summary>Minutes since midnight shown on the office wall clock.</summary>
        private float GameMinutes()
        {
            var sofia = HealthFiles.WP4.SofiaShift.Instance;
            if (sofia != null && sofia.IsRunning) return sofia.ClockMinutes;

            var sm = Case01ShiftManager.Instance;
            if (sm != null && sm.IsShiftRunning && !sm.IsTrainingMode && sm.ShiftTotalSeconds > 0.01f)
                return 9 * 60 + Mathf.Clamp(sm.ShiftElapsedSeconds / sm.ShiftTotalSeconds, 0f, 1.6f) * 480f;

            int day = CampaignStateManager.Instance != null ? CampaignStateManager.Instance.ActiveDay : 0;
            if (day != lastDay)
            {
                lastDay = day;
                storyMinutes = 8 * 60 + 50;
            }
            if (sm != null && sm.Phase == ShiftPhase.ShiftCompleted && storyMinutes < 17 * 60) storyMinutes = 17 * 60;
            storyMinutes += Time.deltaTime * StoryMinutesPerSecond;
            return storyMinutes;
        }

        private void Update()
        {
            float gm = Application.isPlaying ? GameMinutes() : (float)DateTime.Now.TimeOfDay.TotalMinutes;
            int hours = Mathf.FloorToInt(gm / 60f);
            float minutes = gm - hours * 60f;
            float secAngle = (minutes - Mathf.Floor(minutes)) * 360f;
            float minAngle = minutes * 6f;
            float hourAngle = ((hours % 12) + minutes / 60f) * 30f;

            // Clock face points along local +X, so hands rotate clockwise around +X!
            if (hourHand != null) hourHand.localRotation = Quaternion.Euler(hourAngle, 0f, 0f);
            if (minuteHand != null) minuteHand.localRotation = Quaternion.Euler(minAngle, 0f, 0f);
            if (secondHand != null) secondHand.localRotation = Quaternion.Euler(secAngle, 0f, 0f);
        }
    }
}
