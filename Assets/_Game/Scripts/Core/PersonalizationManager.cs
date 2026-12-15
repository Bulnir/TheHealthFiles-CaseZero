using System;
using UnityEngine;

namespace HealthFiles
{
    /// <summary>
    /// Case 01 Personalization System (Directly addresses Project Requirements Section II: Personalization Techniques).
    /// Tracks player accuracy across the 3 Digital Health Literacy Instrument (DHLI) dimensions
    /// represented by the personas: Reliability (Alex), Privacy (Sofia), Navigation (Daniel).
    /// Automatically activates adaptive scaffolding hints when a player makes mistakes in a specific domain.
    /// </summary>
    public class PersonalizationManager : MonoBehaviour
    {
        public static PersonalizationManager Instance { get; private set; }

        [Header("DHLI Skill Scores (0 - 100, starts at 50)")]
        public int reliabilityScore = 50;
        public int privacyScore = 50;
        public int navigationScore = 50;

        [Header("Mistake Counters (triggers adaptive hints)")]
        public int reliabilityMistakes;
        public int privacyMistakes;
        public int navigationMistakes;

        [Header("Onboarding Self-Check State")]
        public bool onboardingCompleted;
        public string onboardingSummary = "Default Baseline (50/50/50)";

        public event Action OnProfileUpdated;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        /// <summary>
        /// Seeds initial DHLI scores from the optional 3-question Quick Investigator Onboarding check.
        /// Confidence values: 1 = Low (38), 2 = Medium (55), 3 = High (72).
        /// </summary>
        public void ApplyOnboardingSelfCheck(int reliabilityConfidence, int privacyConfidence, int navigationConfidence)
        {
            reliabilityScore = ConfidenceToInitialScore(reliabilityConfidence);
            privacyScore = ConfidenceToInitialScore(privacyConfidence);
            navigationScore = ConfidenceToInitialScore(navigationConfidence);
            SetDifficultyFromAnswers(reliabilityConfidence, privacyConfidence, navigationConfidence);

            onboardingCompleted = true;
            onboardingSummary = $"Calibrated via Self-Check (Focus: {GetWeakestDomain()})";
            OnProfileUpdated?.Invoke();
        }

        // ================= DIFFICULTY (one stable source for the whole game) =================

        public enum DifficultyTier { Guided = 0, Balanced = 1, Independent = 2 }

        /// <summary>Set once by the 3 interview answers; only changes at the end of a day (AdjustTierAtDayEnd). Never during a shift.</summary>
        public DifficultyTier Tier { get; private set; } = DifficultyTier.Balanced;

        /// <summary>Domains where the player picked the first (least confident) answer get extra time on their timers.</summary>
        private readonly bool[] domainAssist = new bool[3];

        /// <summary>Answers are 1..3 per question (Reliability, Privacy, Navigation). Sum 3-4 Guided, 5-7 Balanced, 8-9 Independent.</summary>
        public void SetDifficultyFromAnswers(int reliability, int privacy, int navigation)
        {
            int r = Mathf.Clamp(reliability, 1, 3), p = Mathf.Clamp(privacy, 1, 3), n = Mathf.Clamp(navigation, 1, 3);
            int sum = r + p + n;
            Tier = sum <= 4 ? DifficultyTier.Guided : (sum >= 8 ? DifficultyTier.Independent : DifficultyTier.Balanced);
            domainAssist[(int)DhliDomain.Reliability] = r == 1;
            domainAssist[(int)DhliDomain.Privacy] = p == 1;
            domainAssist[(int)DhliDomain.Navigation] = n == 1;
        }

        public bool IsDomainAssisted(DhliDomain domain)
        {
            int i = (int)domain;
            return i >= 0 && i < domainAssist.Length && domainAssist[i];
        }

        /// <summary>One short line for the player, e.g. on the interview's last screen.</summary>
        public string GetTierDescription()
        {
            switch (Tier)
            {
                case DifficultyTier.Guided: return "Guided: more time and extra hints";
                case DifficultyTier.Independent: return "Independent: faster pace, fewer hints";
                default: return "Balanced: standard pace";
            }
        }

        /// <summary>
        /// Fair end-of-day review: a C grade makes tomorrow one step easier, an S grade one step harder.
        /// Returns a line to show on the day report (empty when nothing changes).
        /// </summary>
        public string AdjustTierAtDayEnd(string grade)
        {
            string g = (grade ?? "").ToUpperInvariant();
            if (g == "C" && Tier > DifficultyTier.Guided)
            {
                Tier = Tier - 1;
                OnProfileUpdated?.Invoke();
                return "Tomorrow: a bit more time and extra hints.";
            }
            if (g == "S" && Tier < DifficultyTier.Independent)
            {
                Tier = Tier + 1;
                OnProfileUpdated?.Invoke();
                return "Tomorrow: a faster pace. You've earned it.";
            }
            return "";
        }

        private static int ConfidenceToInitialScore(int level)
        {
            switch (level)
            {
                case 1: return 38; // Low -> triggers concrete adaptive scaffolding earlier
                case 3: return 72; // High -> confident baseline
                default: return 55; // Medium -> balanced baseline
            }
        }

        public static string GetLevelLabel(int score)
        {
            if (score < 45) return "Low";
            if (score < 70) return "Intermediate";
            return "High";
        }

        public int GetScore(DhliDomain domain)
        {
            switch (domain)
            {
                case DhliDomain.Reliability: return reliabilityScore;
                case DhliDomain.Privacy: return privacyScore;
                case DhliDomain.Navigation: return navigationScore;
                default: return 50;
            }
        }

        /// <summary>Extra help in this domain: the whole game is Guided, or the player rated themselves lowest here.</summary>
        public bool IsGuidedMode(DhliDomain domain)
        {
            return Tier == DifficultyTier.Guided || IsDomainAssisted(domain);
        }

        public string GetAssignedModeLabel()
        {
            switch (Tier)
            {
                case DifficultyTier.Guided: return "Guided Investigator";
                case DifficultyTier.Independent: return "Independent Analyst";
                default: return "Balanced Investigator";
            }
        }

        public string GetInvestigatorRank(int collectedEvidenceCount)
        {
            int avg = (reliabilityScore + privacyScore + navigationScore) / 3;
            if (collectedEvidenceCount >= 4 || avg >= 74) return "Lead Evidence Analyst";
            if (collectedEvidenceCount >= 3 || avg >= 62) return "Health Literacy Detective";
            if (collectedEvidenceCount >= 1 || avg >= 54) return "Junior Fact-Checker";
            return "Rookie Investigator";
        }

        public DhliDomain GetWeakestDomain()
        {
            DhliDomain weakest = DhliDomain.Reliability;
            int minVal = reliabilityScore;
            if (privacyScore < minVal) { minVal = privacyScore; weakest = DhliDomain.Privacy; }
            if (navigationScore < minVal) { weakest = DhliDomain.Navigation; }
            return weakest;
        }

        /// <summary>While true (Day 0 PC training), DHLI scores never change so the meeting calibration stays intact.</summary>
        public bool IsScoringSuppressed { get; set; }

        /// <summary>Last few score changes (newest first), e.g. "+6 Reliability".</summary>
        public readonly System.Collections.Generic.List<string> RecentChanges = new System.Collections.Generic.List<string>();

        private void PushRecent(DhliDomain domain, int delta)
        {
            if (delta == 0) return;
            RecentChanges.Insert(0, (delta > 0 ? "+" : "−") + Mathf.Abs(delta) + " " + domain);
            if (RecentChanges.Count > 3) RecentChanges.RemoveAt(RecentChanges.Count - 1);
        }

        public static string GetDomainQuestion(DhliDomain d)
        {
            switch (d)
            {
                case DhliDomain.Reliability: return "Can you tell good sources from bad ones?";
                case DhliDomain.Privacy: return "Do you protect your data and your devices?";
                default: return "Can you find the right information?";
            }
        }

        public static string GetDomainTip(DhliDomain d)
        {
            switch (d)
            {
                case DhliDomain.Reliability: return "Check claims against the Binder. Catch fake authors and old policies.";
                case DhliDomain.Privacy: return "Check updates against IT's mail, skip pop-up traps, remove unknown devices.";
                default: return "Find the real site, report fake ones, spot copycat addresses.";
            }
        }

        public void RecordCorrectAction(DhliDomain domain, int bonus = 15)
        {
            if (IsScoringSuppressed) return;
            int before = GetScore(domain);
            AdjustScore(domain, bonus);
            PushRecent(domain, GetScore(domain) - before);
            OnProfileUpdated?.Invoke();
        }

        public void RecordMistake(DhliDomain domain, int penalty = 10)
        {
            if (IsScoringSuppressed) return;
            int before = GetScore(domain);
            AdjustScore(domain, -penalty);
            PushRecent(domain, GetScore(domain) - before);
            switch (domain)
            {
                case DhliDomain.Reliability: reliabilityMistakes++; break;
                case DhliDomain.Privacy: privacyMistakes++; break;
                case DhliDomain.Navigation: navigationMistakes++; break;
            }
            OnProfileUpdated?.Invoke();
        }

        /// <summary>
        /// Returns an adaptive hint tailored to the player's struggling DHLI domain.
        /// Concrete scaffolding activates after 2+ mistakes, OR after 1 mistake if the player's
        /// score in that domain is Low (< 45, e.g. from onboarding self-check).
        /// </summary>
        public string GetAdaptiveHint(DhliDomain domain)
        {
            switch (domain)
            {
                case DhliDomain.Reliability:
                    bool concreteRel = reliabilityMistakes >= 2 || (reliabilityScore < 45 && reliabilityMistakes >= 1);
                    return concreteRel
                        ? "Tip: Which card shows the blog has no author and no sources?"
                        : "Tip (Source - Evidence - Context): Check who wrote the claim and whether solid evidence backs it up.";
                case DhliDomain.Privacy:
                    bool concretePriv = privacyMistakes >= 2 || (privacyScore < 45 && privacyMistakes >= 1);
                    return concretePriv
                        ? "Adaptive Tip (Data Minimization): A personal health diary only needs health data—turn off Contacts, Location, and Microphone."
                        : "Tip (Privacy): Review what data each permission collects and whether the app's stated purpose actually requires it.";
                case DhliDomain.Navigation:
                    bool concreteNav = navigationMistakes >= 2 || (navigationScore < 45 && navigationMistakes >= 1);
                    return concreteNav
                        ? "Adaptive Tip (Official Sources): Match the portal URL against the verified directory, then open Health Resources."
                        : "Tip (Navigation): Always verify a portal link before trusting screenshots or medical approval claims.";
                default:
                    return "Review your collected evidence carefully.";
            }
        }

        public string GetPersonalizedReportSummary()
        {
            DhliDomain weakest = GetWeakestDomain();
            return $"Investigator DHLI Profile -> Reliability: {reliabilityScore}/100 ({GetLevelLabel(reliabilityScore)}) | " +
                   $"Privacy: {privacyScore}/100 ({GetLevelLabel(privacyScore)}) | " +
                   $"Navigation: {navigationScore}/100 ({GetLevelLabel(navigationScore)}). " +
                   $"Recommended focus area: {weakest}.";
        }

        private void AdjustScore(DhliDomain domain, int delta)
        {
            switch (domain)
            {
                case DhliDomain.Reliability:
                    reliabilityScore = Mathf.Clamp(reliabilityScore + delta, 0, 100);
                    break;
                case DhliDomain.Privacy:
                    privacyScore = Mathf.Clamp(privacyScore + delta, 0, 100);
                    break;
                case DhliDomain.Navigation:
                    navigationScore = Mathf.Clamp(navigationScore + delta, 0, 100);
                    break;
            }
        }
    }
}
