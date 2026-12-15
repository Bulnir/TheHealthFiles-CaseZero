using System;
using System.Collections.Generic;
using UnityEngine;

namespace HealthFiles.Day2
{
    /// <summary>
    /// reads Sofia's LLM-generated lines (dialogue pipeline, Resources/Data/sofia_lines.json) with the v2 fields.
    ///
    /// the dialogue pipeline's final file tags each line with:
    ///   line_type   intro, hint, wrong_answer, correct_answer, clue
    ///   mode        "guided", "independent" or "" (same for everyone)
    ///   evidence_id which evidence the line is about (Sofia's hints are about promo_agreement OR permissions_corrected)
    ///
    /// Selection rule agreed with ///   Guided player       -> guided lines
    ///   Independent player  -> independent lines
    ///   Balanced player     -> guided for hint and wrong_answer, independent for correct_answer
    ///   No line for that mode -> lines without a mode -> any line of that type -> the fallback text.
    ///
    /// The shared DialogueManager.GetLine() cannot filter by evidence yet, so Day 2 reads the same file here.
    /// It never edits the file.
    /// </summary>
    public static class SofiaLines
    {
        [Serializable]
        private class Line
        {
            public string npc;
            public string line_type;
            public string mode;
            public string text;
            public string evidence_id;
        }

        private const string ResourcePath = "Data/sofia_lines";
        private static List<Line> lines;

        private static void EnsureLoaded()
        {
            if (lines != null) return;
            lines = new List<Line>();
            TextAsset asset = Resources.Load<TextAsset>(ResourcePath);
            if (asset == null)
            {
                Debug.LogWarning("[Day2] Resources/" + ResourcePath + ".json not found. Using fallback lines.");
                return;
            }
            Line[] parsed = JsonArrayHelper.FromJson<Line>(asset.text);
            foreach (Line l in parsed)
            {
                if (l != null && !string.IsNullOrEmpty(l.text)) lines.Add(l);
            }
            Debug.Log($"[Day2] Loaded {lines.Count} Sofia lines from {ResourcePath}.json");
        }

        /// <summary>
        /// Returns a random line of this type (and evidence, if given) that matches the player's DHLI mode.
        /// evidenceId = null means "any evidence".
        /// </summary>
        public static string Get(string lineType, string evidenceId, string fallback)
        {
            EnsureLoaded();

            List<Line> ofType = lines.FindAll(l => l.line_type == lineType &&
                                                   (evidenceId == null || (l.evidence_id ?? "") == evidenceId));
            if (ofType.Count == 0) return fallback;

            string wanted = PreferredMode(lineType);
            List<Line> pick = ofType.FindAll(l => (l.mode ?? "") == wanted);
            if (pick.Count == 0) pick = ofType.FindAll(l => string.IsNullOrEmpty(l.mode));
            if (pick.Count == 0) pick = ofType;

            return pick[UnityEngine.Random.Range(0, pick.Count)].text;
        }

        /// <summary>"guided" or "independent", following the rule agreed with dialogue pipeline.</summary>
        public static string PreferredMode(string lineType)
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
