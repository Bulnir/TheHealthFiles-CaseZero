using System.Collections.Generic;
using UnityEngine;

namespace HealthFiles
{
    /// <summary>
    /// Loads pre-generated Hugging Face LLM persona dialogues produced by dialogue pipeline
    /// from Resources/Data/{npc}_lines.json (alex_lines.json, sofia_lines.json, daniel_lines.json).
    /// </summary>
    public class DialogueManager : MonoBehaviour
    {
        public static DialogueManager Instance { get; private set; }

        private readonly Dictionary<string, List<NpcDialogueLine>> linesByNpc =
            new Dictionary<string, List<NpcDialogueLine>>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            LoadNpcFile("alex", "Data/alex_lines", optional: false);
            LoadNpcFile("sofia", "Data/sofia_lines", optional: false);
            LoadNpcFile("daniel", "Data/daniel_lines", optional: false);
            LoadNpcFile("luca", "Data/luca_lines", optional: true);
            LoadNpcFile("marta", "Data/marta_lines", optional: true);
        }

        private void LoadNpcFile(string npcKey, string resourcePath, bool optional)
        {
            TextAsset asset = Resources.Load<TextAsset>(resourcePath);
            if (asset == null)
            {
                if (!optional)
                    Debug.LogWarning($"[HealthFiles] Dialogue JSON not found at Resources/{resourcePath}.json");
                return;
            }

            NpcDialogueLine[] parsed = JsonArrayHelper.FromJson<NpcDialogueLine>(asset.text);
            linesByNpc[npcKey.ToLowerInvariant()] = new List<NpcDialogueLine>(parsed);
            Debug.Log($"[HealthFiles] Loaded {parsed.Length} LLM persona lines for '{npcKey}'.");
        }

        public bool HasNpc(string npc)
        {
            return !string.IsNullOrEmpty(npc) && linesByNpc.ContainsKey(npc.ToLowerInvariant());
        }

        /// <summary>
        /// Returns a curated LLM line matching the NPC name and line_type
        /// ("intro", "hint", "wrong_answer", "correct_answer", "clue", "reaction_correct", "callback_good", ...).
        /// evidenceId is optional: when given, only lines for that evidence are used.
        /// The player's DHLI mode (guided / independent) picks the line when the file has modes:
        /// matching mode -> lines without a mode -> any line of that type.
        /// </summary>
        public string GetLine(string npc, string lineType, bool randomize = false, string evidenceId = null)
        {
            string key = npc.ToLowerInvariant();
            if (!linesByNpc.TryGetValue(key, out List<NpcDialogueLine> npcLines))
            {
                return $"[Missing dialogue file for {npc}]";
            }

            List<NpcDialogueLine> matches = npcLines.FindAll(l => l.line_type == lineType &&
                (string.IsNullOrEmpty(evidenceId) || (l.evidence_id ?? "") == evidenceId));
            if (matches.Count == 0 && !string.IsNullOrEmpty(evidenceId))
            {
                // Graceful fallback if specific evidenceId is not tagged
                matches = npcLines.FindAll(l => l.line_type == lineType);
            }
            if (matches.Count == 0)
            {
                return $"[Missing '{lineType}' line for {npc}]";
            }

            string wanted = PreferredMode(lineType);
            List<NpcDialogueLine> pick = matches.FindAll(l => (l.mode ?? "") == wanted);
            if (pick.Count == 0) pick = matches.FindAll(l => string.IsNullOrEmpty(l.mode));
            if (pick.Count == 0) pick = matches;

            int idx = randomize ? Random.Range(0, pick.Count) : 0;
            return pick[idx].text;
        }

        /// <summary>Returns a curated line or the provided fallback if missing.</summary>
        public string GetLineOrFallback(string npc, string lineType, string fallback, bool randomize = true, string evidenceId = null)
        {
            string res = GetLine(npc, lineType, randomize, evidenceId);
            return (string.IsNullOrEmpty(res) || res.StartsWith("[Missing")) ? fallback : res;
        }

        /// <summary>"guided" or "independent": same rule as SofiaLines.PreferredMode.</summary>
        private static string PreferredMode(string lineType)
        {
            PersonalizationManager pm = PersonalizationManager.Instance;
            if (pm == null) return "";
            string label = pm.GetAssignedModeLabel();
            if (label.StartsWith("Guided")) return "guided";
            if (label.StartsWith("Independent")) return "independent";
            return (lineType == "hint" || lineType == "wrong_answer") ? "guided" : "independent";
        }
    }
}
