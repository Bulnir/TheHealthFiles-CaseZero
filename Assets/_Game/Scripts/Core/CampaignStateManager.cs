using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace HealthFiles
{
    /// <summary>
    /// Shared cross-day campaign state (Days 0-4) aligned with Case Zero Gameplay Spec:
    /// - Single shared Rumor Meter across Days 1-4 (disabled during Day 0 tutorial)
    /// - Shared Shift Clock pause stack (pauses clock whenever a conversation, phone call, briefing, or document is open)
    /// - Per-NPC callback outcomes (good/bad) + Marta's Day 3 A/B/C reply choice
    /// - Cafe takeaway Focus charge (Day 2+)
    /// - Daily Objective List & 17:00 Evening Report (Expected vs Done)
    /// </summary>
    public class CampaignStateManager : MonoBehaviour
    {
        public static CampaignStateManager Instance { get; private set; }

        [Serializable]
        public sealed class DayObjectiveEntry
        {
            public string Id;
            public string Label;
            public bool Completed;
        }

        public int ActiveDay { get; private set; } = 0;
        public bool Day0Completed { get; private set; }

        /// <summary>Single shared Rumor Meter across Days 1-4 (0..100). Off during Day 0 tutorial.</summary>
        public float RumorMeter { get; private set; } = 12f;
        public bool IsRumorMeterEnabled => ActiveDay >= 1;

        /// <summary>Day 2+ Cafe Aurora takeaway cup pocket Focus charges.</summary>
        public int CafeTakeawayCharges { get; private set; }
        public bool HasCafeTakeawayCup => CafeTakeawayCharges > 0;

        /// <summary>Marta's Day 3 reply choice ("A", "B", or "C").</summary>
        public string MartaReplyChoice { get; private set; } = "";

        private readonly Dictionary<string, bool> npcGoodOutcome = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> clockPauseReasons = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly List<DayObjectiveEntry> objectives = new List<DayObjectiveEntry>();

        public bool IsClockPaused => clockPauseReasons.Count > 0;
        public IReadOnlyList<DayObjectiveEntry> Objectives => objectives;

        public event Action<float, float, string> OnRumorChanged;   // (newValue, delta, reason)
        public event Action<bool> OnClockPauseChanged;              // (isPaused)
        public event Action<int> OnCafeCupChanged;                  // (remainingCharges)
        public event Action OnObjectivesChanged;
        public event Action<int> OnActiveDayChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void SetActiveDay(int day)
        {
            ActiveDay = Mathf.Clamp(day, 0, 4);
            OnActiveDayChanged?.Invoke(ActiveDay);
        }

        public void MarkDay0Completed()
        {
            Day0Completed = true;
            if (ActiveDay < 1) SetActiveDay(1);
        }

        public void AddRumor(float delta, string reason = null)
        {
            if (!IsRumorMeterEnabled || Mathf.Approximately(delta, 0f)) return;
            float prev = RumorMeter;
            RumorMeter = Mathf.Clamp(RumorMeter + delta, 0f, 100f);
            if (!Mathf.Approximately(prev, RumorMeter))
            {
                OnRumorChanged?.Invoke(RumorMeter, RumorMeter - prev, reason ?? "");
            }
        }

        public void SetRumor(float value)
        {
            float clamped = Mathf.Clamp(value, 0f, 100f);
            float delta = clamped - RumorMeter;
            RumorMeter = clamped;
            OnRumorChanged?.Invoke(RumorMeter, delta, "");
        }

        public void PushClockPause(string reason)
        {
            if (string.IsNullOrEmpty(reason)) reason = "modal";
            bool wasPaused = IsClockPaused;
            clockPauseReasons.Add(reason);
            if (!wasPaused && IsClockPaused)
            {
                OnClockPauseChanged?.Invoke(true);
            }
        }

        public void PopClockPause(string reason)
        {
            if (string.IsNullOrEmpty(reason)) reason = "modal";
            bool wasPaused = IsClockPaused;
            clockPauseReasons.Remove(reason);
            if (wasPaused && !IsClockPaused)
            {
                OnClockPauseChanged?.Invoke(false);
            }
        }

        public void ClearClockPauses()
        {
            bool wasPaused = IsClockPaused;
            clockPauseReasons.Clear();
            if (wasPaused) OnClockPauseChanged?.Invoke(false);
        }

        public void SetNpcOutcome(string npcId, bool good)
        {
            if (string.IsNullOrEmpty(npcId)) return;
            npcGoodOutcome[npcId.Trim().ToLowerInvariant()] = good;
        }

        public bool HasNpcOutcome(string npcId)
        {
            if (string.IsNullOrEmpty(npcId)) return false;
            return npcGoodOutcome.ContainsKey(npcId.Trim().ToLowerInvariant());
        }

        public bool GetNpcOutcome(string npcId, bool defaultGood = true)
        {
            if (string.IsNullOrEmpty(npcId)) return defaultGood;
            return npcGoodOutcome.TryGetValue(npcId.Trim().ToLowerInvariant(), out bool good) ? good : defaultGood;
        }

        public void SetMartaReplyChoice(string choice)
        {
            MartaReplyChoice = string.IsNullOrEmpty(choice) ? "" : choice.Trim().ToUpperInvariant();
            // Per dialogue pipeline line_map_all.md: outcome_a = delete quietly, outcome_b = kind reply (callback_good), outcome_c = scold.
            SetNpcOutcome("marta", MartaReplyChoice == "B");
        }

        public bool GrantCafeTakeawayCup()
        {
            if (ActiveDay < 2) return false;
            CafeTakeawayCharges = Mathf.Min(CafeTakeawayCharges + 1, 2);
            OnCafeCupChanged?.Invoke(CafeTakeawayCharges);
            return true;
        }

        public bool ConsumeCafeTakeawayCup()
        {
            if (CafeTakeawayCharges <= 0) return false;
            CafeTakeawayCharges--;
            OnCafeCupChanged?.Invoke(CafeTakeawayCharges);
            return true;
        }

        public void SetDayObjectives(int day, params (string id, string label)[] items)
        {
            ActiveDay = Mathf.Clamp(day, 0, 4);
            objectives.Clear();
            if (items != null)
            {
                foreach (var (id, label) in items)
                {
                    objectives.Add(new DayObjectiveEntry
                    {
                        Id = id,
                        Label = label,
                        Completed = false
                    });
                }
            }
            OnObjectivesChanged?.Invoke();
        }

        public void CompleteObjective(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            bool changed = false;
            for (int i = 0; i < objectives.Count; i++)
            {
                if (string.Equals(objectives[i].Id, id, StringComparison.OrdinalIgnoreCase) && !objectives[i].Completed)
                {
                    objectives[i].Completed = true;
                    changed = true;
                }
            }
            if (changed) OnObjectivesChanged?.Invoke();
        }

        public bool IsObjectiveCompleted(string id)
        {
            for (int i = 0; i < objectives.Count; i++)
            {
                if (string.Equals(objectives[i].Id, id, StringComparison.OrdinalIgnoreCase))
                    return objectives[i].Completed;
            }
            return false;
        }

        public (int done, int total) GetObjectiveCounts()
        {
            int done = 0;
            for (int i = 0; i < objectives.Count; i++)
            {
                if (objectives[i].Completed) done++;
            }
            return (done, objectives.Count);
        }

        public string BuildObjectivesCompactRichText()
        {
            if (objectives.Count == 0) return "";
            var sb = new StringBuilder();
            for (int i = 0; i < objectives.Count; i++)
            {
                var o = objectives[i];
                if (i > 0) sb.Append('\n');
                sb.Append(o.Completed
                    ? $"<color=#6EE7B7>[✓] {o.Label}</color>"
                    : $"<color=#E2E8F0>[ ] {o.Label}</color>");
            }
            return sb.ToString();
        }

        public string BuildEveningReportRichText(int day, string closingClock, bool inOvertime)
        {
            var (done, total) = GetObjectiveCounts();
            var sb = new StringBuilder();
            sb.AppendLine($"<b><color=#7D2629>DAY {day} SHIFT REPORT  ·  EXPECTED vs. DONE ({done}/{total})</color></b>");
            for (int i = 0; i < objectives.Count; i++)
            {
                var o = objectives[i];
                string mark = o.Completed ? "<color=#1F5E48><b>✓ DONE</b></color>" : "<color=#8C1D24><b>✕ MISSED</b></color>";
                sb.AppendLine($"  {mark}  —  {o.Label}");
            }
            sb.AppendLine();
            string timeLine = inOvertime
                ? $"<color=#94631F><b>Closing Time: {closingClock} (OVERTIME — past 17:00)</b></color>"
                : $"<color=#1F5E48><b>Closing Time: {closingClock} (On Schedule)</b></color>";
            sb.AppendLine(timeLine);
            if (day >= 1)
            {
                string rumorCol = RumorMeter >= 65f ? "#8C1D24" : (RumorMeter >= 35f ? "#94631F" : "#1F5E48");
                sb.AppendLine($"Shared Rumor Meter: <color={rumorCol}><b>{Mathf.RoundToInt(RumorMeter)}%</b></color>");
            }
            else
            {
                sb.AppendLine("<color=#4D4A45>Shared Rumor Meter: OFF (Day 0 Tutorial)</color>");
            }
            return sb.ToString().TrimEnd();
        }

        // ------------------------------------------------------------------ bonus ledger, Clickora trail, Companion

        private readonly Dictionary<int, int> bonusByDay = new Dictionary<int, int>();
        private readonly Dictionary<int, List<string>> bonusReasonsByDay = new Dictionary<int, List<string>>();
        private readonly HashSet<string> clickoraClues = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Fires on every bonus award (day, points, reason).</summary>
        public event Action<int, int, string> OnBonusAwarded;
        /// <summary>Fires when a new Clickora clue is pinned (clueId, total found).</summary>
        public event Action<string, int> OnClueFound;

        public const int ClickoraClueTotal = 5;
        public int ClueCount => clickoraClues.Count;

        /// <summary>VitaPulse Companion (Vito) state on the investigator's PC (Days 2-4).</summary>
        public bool CompanionInstalled { get; set; }
        public bool CompanionRemoved { get; set; }

        /// <summary>Optional curiosity points for Days 2-4 (Day 1 keeps its own counter in Case01ShiftManager).</summary>
        public void AddBonus(int day, int points, string reason)
        {
            if (points <= 0) return;
            bonusByDay.TryGetValue(day, out int cur);
            bonusByDay[day] = cur + points;
            if (!bonusReasonsByDay.TryGetValue(day, out List<string> list))
            {
                list = new List<string>();
                bonusReasonsByDay[day] = list;
            }
            if (!string.IsNullOrEmpty(reason)) list.Add(reason);
            OnBonusAwarded?.Invoke(day, points, reason ?? "");
        }

        public int BonusForDay(int day) => bonusByDay.TryGetValue(day, out int v) ? v : 0;

        /// <summary>"+3 (2 bot accounts reported, 1 clue pinned)" or "" when there is no bonus.</summary>
        public string BuildBonusSummary(int day)
        {
            int pts = BonusForDay(day);
            if (pts <= 0) return "";
            if (!bonusReasonsByDay.TryGetValue(day, out List<string> reasons) || reasons.Count == 0) return $"+{pts}";
            var counts = new Dictionary<string, int>();
            var order = new List<string>();
            foreach (string r in reasons)
            {
                if (!counts.ContainsKey(r)) { counts[r] = 0; order.Add(r); }
                counts[r]++;
            }
            var parts = new List<string>();
            foreach (string r in order) parts.Add(counts[r] > 1 ? $"{counts[r]}x {r}" : r);
            return $"+{pts}  ({string.Join(", ", parts)})";
        }

        public bool HasClue(string clueId) => !string.IsNullOrEmpty(clueId) && clickoraClues.Contains(clueId);

        /// <summary>Pins a Clickora clue once. Returns true the first time.</summary>
        public bool FoundClue(string clueId)
        {
            if (string.IsNullOrEmpty(clueId) || !clickoraClues.Add(clueId)) return false;
            OnClueFound?.Invoke(clueId, clickoraClues.Count);
            return true;
        }

        public IEnumerable<string> FoundClues => clickoraClues;

        /// <summary>Returns the callback line_type ("callback_good" or "callback_bad") for a given NPC.</summary>
        public string GetCallbackLineType(string npcId)
        {
            return GetNpcOutcome(npcId, defaultGood: true) ? "callback_good" : "callback_bad";
        }

        /// <summary>Returns the epilogue line_type ("epilogue_good" or "epilogue_bad") for a given NPC.</summary>
        public string GetEpilogueLineType(string npcId)
        {
            return GetNpcOutcome(npcId, defaultGood: true) ? "epilogue_good" : "epilogue_bad";
        }
    }
}
