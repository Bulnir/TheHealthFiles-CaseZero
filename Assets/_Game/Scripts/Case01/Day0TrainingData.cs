using System;
using System.Collections.Generic;

namespace HealthFiles
{
    /// <summary>Plain mail definition used to seed the Day 0 training inbox in Case01DesktopApps.</summary>
    public struct TrainingMailDef
    {
        public string id;
        public string senderName;
        public string senderEmail;
        public string subject;
        public string timeLabel;
        public string body;
    }

    /// <summary>
    /// Day 0 PC tutorial dataset (used only while Case01ShiftManager.IsTrainingMode is on):
    /// 3 simple practice sites (VERIFIED / UNVERIFIED / MISLEADING AD), a 5-card binder,
    /// HealthFind search results, the training inbox and Marco's training Defender ticket.
    /// IDs live in the 200+ range so they never collide with Day 1 (Case01AuditData).
    /// </summary>
    public static class Day0TrainingData
    {
        // Training Defender update (must match Marco's training mail)
        public const string ModulePackage = "Ad-Shield Filter v2.4";
        public const string ModuleTicket = "#IT-101";
        public const string ModuleCode = "4A7C";
        public const string ModuleDomain = "updates.dhio.europa.eu";

        public const string MarcoMailId = "train_marco_update";
        public const string FerrettiMailId = "train_ferretti_welcome";

        public static readonly string[] BinderTabLabels = { "[1] RULES", "[2] HEALTH FACTS", "[3] DIRECTORY" };

        public static readonly AuditFileDef[] Files =
        {
            new AuditFileDef
            {
                index = 0, wave = 1, code = "PRACTICE 1",
                siteHeader = "Medora Health Office",
                domainDisplay = "health.medora.gov/flu-guide",
                isSecureHttps = true,
                categoryTag = "OFFICIAL HEALTH SITE",
                engagementFooter = "Medora Health Office  •  Updated October 2026",
                correctVerdict = AuditVerdict.Verified,
                citationReason = "Not quite. Every claim on this page matched our records. Which stamp fits a trustworthy page?",
                spawnsPopups = false, popupRateMultiplier = 1f,
                requiredDiscrepancyIds = Array.Empty<int>(),
                searchQueryHint = "medora flu season guide",
                webTemplate = "portal",
                sslIssuer = "Medora Government Root CA",
                sslIssuedTo = "*.medora.gov (Medora Health Office)",
                sslValidUntil = "2029-03-01",
                sslValid = true,
                whoisAge = "Registered 12 years ago (2014)",
                whoisRegistrar = "Medora Government Registry",
                clinicalTrialId = "",
                heroHeadline = "Flu Season Guide: How to Stay Healthy This Autumn",
                heroSubline = "Simple steps to protect yourself and your family from the flu.",
                authorDisplay = "Dr. Chiara Conti, MD  •  Medora Health Office",
                disclosureBadge = "OFFICIAL GOVERNMENT SITE",
                fields = new[]
                {
                    new AuditField("AUTHOR", "Written by <b>Dr. Chiara Conti, MD</b>", -1, "Try the Expert Directory in tab 3.", 201, "Dr. Chiara Conti is a real doctor listed in the MDHA Expert Directory."),
                    new AuditField("SITE", "<b>health.medora.gov</b>, the official health office site", -1, "Try the Expert Directory or Site Age in tab 3.", 202, "health.medora.gov is the official site and has been online for 12 years."),
                    new AuditField("ADVICE", "Get a <b>flu shot every autumn</b>", -1, "Try Health Facts in tab 2.", 203, "Matches Health Facts: flu shots are recommended every autumn."),
                    new AuditField("DATE", "Updated October 2026", -1, "This is just background. Focus on the other claims.")
                }
            },
            new AuditFileDef
            {
                index = 1, wave = 1, code = "PRACTICE 2",
                siteHeader = "Cold Truth Blog",
                domainDisplay = "cold-truth.freeblog.net",
                isSecureHttps = false,
                categoryTag = "HEALTH BLOG",
                engagementFooter = "Posted by HealthHacker77  •  12K shares",
                correctVerdict = AuditVerdict.Unverified,
                citationReason = "Not quite. Nobody knows who wrote this and the site is 4 days old. Nothing is being sold, so which stamp fits?",
                spawnsPopups = false, popupRateMultiplier = 1f,
                requiredDiscrepancyIds = new[] { 210, 211 },
                searchQueryHint = "cold truth vitamin c blog",
                webTemplate = "blog",
                sslIssuer = "None (Unencrypted HTTP)",
                sslIssuedTo = "Unverified Host",
                sslValidUntil = "No certificate",
                sslValid = false,
                whoisAge = "Created 4 days ago",
                whoisRegistrar = "FreeBlog Anonymous Hosting",
                clinicalTrialId = "",
                heroHeadline = "Vitamin C Beats Every Cold in 24 Hours!!!",
                heroSubline = "Doctors don't want you to know this simple trick...",
                authorDisplay = "HealthHacker77",
                disclosureBadge = "COMMUNITY POST",
                fields = new[]
                {
                    new AuditField("AUTHOR", "By <b>HealthHacker77</b>, no real name given", 210, "Try Rule 1 in tab 1.", -1, "Anonymous author. Rule 1 says that makes it UNVERIFIED."),
                    new AuditField("SITE", "<b>cold-truth.freeblog.net</b>, made 4 days ago", 211, "Try Site Age in tab 3, or Rule 1.", -1, "The site is only 4 days old. Brand-new sites are UNVERIFIED."),
                    new AuditField("CLAIM", "\"Vitamin C <b>cures any cold</b> in 24 hours\"", 212, "Try Health Facts in tab 2.", -1, "Health Facts: vitamin C does not cure colds."),
                    new AuditField("TONE", "Lots of shares and exclamation marks", -1, "Being popular doesn't make something true. Check the other claims.")
                }
            },
            new AuditFileDef
            {
                index = 2, wave = 1, code = "PRACTICE 3",
                siteHeader = "Dream Coach",
                domainDisplay = "healthgram.app/@DreamCoach",
                isSecureHttps = true,
                categoryTag = "SOCIAL POST",
                engagementFooter = "88K likes  •  Link in bio",
                correctVerdict = AuditVerdict.MisleadingAd,
                citationReason = "Not quite. Look at the promo code. They say it isn't sponsored, but they're selling something. Which stamp fits?",
                spawnsPopups = false, popupRateMultiplier = 1f,
                requiredDiscrepancyIds = new[] { 220 },
                searchQueryHint = "dream coach sleep tea",
                webTemplate = "social",
                sslIssuer = "Let's Encrypt E5",
                sslIssuedTo = "healthgram.app",
                sslValidUntil = "2027-02-14",
                sslValid = true,
                whoisAge = "Registered 4 years ago (2022)",
                whoisRegistrar = "Cloudflare Registrar",
                clinicalTrialId = "",
                heroHeadline = "This Sleep Tea Fixed My Insomnia Forever",
                heroSubline = "Not sponsored, I just love it! Code DREAM30 for 30% off.",
                authorDisplay = "@DreamCoach  •  Lifestyle influencer",
                disclosureBadge = "NO AD LABEL SHOWN",
                fields = new[]
                {
                    new AuditField("PROMO", "\"Not sponsored!\" but <b>use code DREAM30</b> for 30% off", 220, "Try Rule 3 in tab 1.", -1, "A secret discount code without an ad label. Rule 3: MISLEADING AD."),
                    new AuditField("CLAIM", "\"This tea <b>fixes insomnia forever</b>\"", 221, "Try Health Facts in tab 2.", -1, "Health Facts: no tea is proven to cure insomnia."),
                    new AuditField("SITE", "<b>healthgram.app</b>, a real social media site", -1, "Try Site Age in tab 3.", 222, "healthgram.app is a real site that has been around for 4 years."),
                    new AuditField("AUTHOR", "@DreamCoach, a lifestyle influencer", -1, "Just background. The problem is somewhere else on this page.")
                }
            }
        };

        public static readonly RefEntryDef[] ReferenceEntries =
        {
            new RefEntryDef(RefTab.Rulebook, 1, "RULE 1 · WHO WROTE IT?",
                "Real experts give their name and are in the Directory. An anonymous author or a brand-new site is <b>UNVERIFIED</b>.",
                new[] { 210, 211 }, Array.Empty<int>()),
            new RefEntryDef(RefTab.Rulebook, 1, "RULE 3 · IS IT AN AD?",
                "A secret discount code or a miracle cure, without saying it's an ad, is a <b>MISLEADING AD</b>.",
                new[] { 220, 221 }, Array.Empty<int>()),
            new RefEntryDef(RefTab.Policy, 1, "HEALTH FACTS",
                "Flu shots are recommended every autumn. Vitamin C does <b>not</b> cure colds. No tea is proven to cure insomnia.",
                new[] { 212, 221 }, new[] { 203 }),
            new RefEntryDef(RefTab.Registry, 1, "MDHA EXPERT DIRECTORY",
                "Dr. Chiara Conti, MD: <b>listed</b>. health.medora.gov: <b>official site</b>.",
                Array.Empty<int>(), new[] { 201, 202 }),
            new RefEntryDef(RefTab.Registry, 1, "SITE AGE",
                "health.medora.gov: 12 years. cold-truth.freeblog.net: <b>4 days</b>. healthgram.app: 4 years.",
                new[] { 211 }, new[] { 202, 222 })
        };

        public static readonly string[] AutocompleteSuggestions =
        {
            "medora flu season guide",
            "cold truth vitamin c blog",
            "dream coach sleep tea"
        };

        public const string DecoyUrl = "https://health-medora.gov.co/flu-guide";

        public static List<SearchResultDef> ExecuteSearch(string rawQuery, int currentFileIndex, out bool matchedExplicitQuery)
        {
            string q = (rawQuery ?? "").Trim().ToLowerInvariant();
            int idx = currentFileIndex;
            matchedExplicitQuery = true;
            if (q.Contains("flu") || q.Contains("medora")) idx = 0;
            else if (q.Contains("cold") || q.Contains("vitamin")) idx = 1;
            else if (q.Contains("dream") || q.Contains("tea") || q.Contains("sleep")) idx = 2;
            else if (!string.IsNullOrEmpty(q)) matchedExplicitQuery = false;
            idx = Math.Max(0, Math.Min(Files.Length - 1, idx));

            AuditFileDef target = Files[idx];
            var results = new List<SearchResultDef>();
            SearchResultDef main = new SearchResultDef
            {
                title = target.siteHeader + " — " + target.heroHeadline,
                displayUrl = (target.isSecureHttps ? "https://" : "http://") + target.domainDisplay,
                snippet = target.heroSubline,
                isSponsored = false,
                isTyposquatDecoy = false,
                targetFileIndex = idx,
                sslIssuer = target.sslIssuer,
                sslValid = target.sslValid,
                whoisAge = target.whoisAge
            };

            if (idx == 0)
            {
                // One obvious lookalike, placed first so the tutorial can point at it.
                results.Add(new SearchResultDef
                {
                    title = "Medora Health Office — Flu Season Guide (Fast Mirror)",
                    displayUrl = DecoyUrl,
                    snippet = "Download the flu guide app now. Quick and free!",
                    isSponsored = false,
                    isTyposquatDecoy = true,
                    targetFileIndex = -1,
                    sslIssuer = "Self-Signed (Unknown)",
                    sslValid = false,
                    whoisAge = "Registered 2 days ago",
                    typosquatExplanation = "Fake copy: 'health-medora.gov.co' is not the official 'health.medora.gov'.",
                    decoyHeadline = "DOWNLOAD THE FLU GUIDE APP",
                    decoyBody = "Install flu_guide_setup.exe to read this page.",
                    funnyTemplate = 2
                });
            }
            results.Add(main);
            return results;
        }

        /// <summary>Order = inbox order (index 0 is auto-selected when Mail opens, so Marco's mail must be clicked).</summary>
        public static readonly TrainingMailDef[] Inbox =
        {
            new TrainingMailDef
            {
                id = FerrettiMailId,
                senderName = "Director Elena Ferretti",
                senderEmail = "e.ferretti@dhio.europa.eu",
                subject = "Welcome aboard",
                timeLabel = "09:40",
                body =
                    "Welcome!\n\n" +
                    "Everything you need for the job is on this computer. I'll walk you through it today.\n\n" +
                    "Elena"
            },
            new TrainingMailDef
            {
                id = MarcoMailId,
                senderName = "Marco Belli (IT)",
                senderEmail = "m.belli@dhio.europa.eu",
                subject = "Defender update today",
                timeLabel = "10:12",
                body =
                    "Hi!\n\n" +
                    "I'm sending a Defender update to your computer today. Only install it if it matches:\n\n" +
                    "Ticket: <b>" + ModuleTicket + "</b>\n" +
                    "Code: <b>" + ModuleCode + "</b>\n" +
                    "From: <b>" + ModuleDomain + "</b>\n\n" +
                    "Anything different is fake. Block it.\n\n" +
                    "Marco"
            }
        };
    }
}
