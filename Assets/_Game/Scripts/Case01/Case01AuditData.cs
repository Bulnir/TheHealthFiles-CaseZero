using System;

namespace HealthFiles
{
    public enum AuditVerdict
    {
        Verified,
        MisleadingAd,
        Unverified
    }

    public enum RefTab
    {
        Rulebook = 0,
        Policy = 1,
        Registry = 2
    }

    [Serializable]
    public class AuditField
    {
        public string badge;
        public string value;
        public int discrepancyId; // -1 = not a contradiction, >= 0 = contradiction pair ID
        public string hintOnWrong;
        public int verificationId; // -1 = context-only, >= 100 = verifiable true-claim pair ID
        public string diffNote;    // concise comparison takeaway shown in Cross-Check Diff Spotlight

        public bool IsCheckable => discrepancyId >= 0 || verificationId >= 0;

        public AuditField(
            string badge,
            string value,
            int discrepancyId = -1,
            string hintOnWrong = "",
            int verificationId = -1,
            string diffNote = "")
        {
            this.badge = badge;
            this.value = value;
            this.discrepancyId = discrepancyId;
            this.hintOnWrong = hintOnWrong;
            this.verificationId = verificationId;
            this.diffNote = diffNote;
        }
    }

    [Serializable]
    public class AuditFileDef
    {
        public int index;
        public int wave; // 1, 2, or 3
        public string code;
        public string siteHeader;
        public string domainDisplay;
        public bool isSecureHttps;
        public string categoryTag;
        public string engagementFooter;
        public AuditVerdict correctVerdict;
        public string citationReason;
        public bool spawnsPopups;
        public float popupRateMultiplier;
        public AuditField[] fields;
        public int[] requiredDiscrepancyIds;

        // Extended Realistic Web & Security Metadata
        public string searchQueryHint;
        public string webTemplate; // "portal", "social", "blog", "forum", "brief"
        public string sslIssuer;
        public string sslIssuedTo;
        public string sslValidUntil;
        public bool sslValid;
        public string whoisAge;
        public string whoisRegistrar;
        public string clinicalTrialId;
        public int sslDiscrepancyId = -1;
        public string heroHeadline;
        public string heroSubline;
        public string authorDisplay;
        public string disclosureBadge;
    }

    [Serializable]
    public class RefEntryDef
    {
        public RefTab tab;
        public int minWaveUnlocked; // 1 = from start, 2 = Wave 2, 3 = Wave 3
        public string badge;
        public string text;
        public int[] matchingDiscrepancyIds;
        public int[] confirmingVerificationIds;

        public RefEntryDef(RefTab tab, int minWaveUnlocked, string badge, string text, params int[] matchingIds)
            : this(tab, minWaveUnlocked, badge, text, matchingIds, null)
        {
        }

        public RefEntryDef(RefTab tab, int minWaveUnlocked, string badge, string text, int[] matchingIds, int[] confirmingIds)
        {
            this.tab = tab;
            this.minWaveUnlocked = minWaveUnlocked;
            this.badge = badge;
            this.text = text;
            this.matchingDiscrepancyIds = matchingIds ?? Array.Empty<int>();
            this.confirmingVerificationIds = confirmingIds ?? Array.Empty<int>();
        }
    }

    public struct PopupTemplate
    {
        public string title;
        public string headline;
        public string subline;
        public string trapButtonText;
        public bool isScareware;

        public PopupTemplate(string title, string headline, string subline, string trapButtonText, bool isScareware)
        {
            this.title = title;
            this.headline = headline;
            this.subline = subline;
            this.trapButtonText = trapButtonText;
            this.isScareware = isScareware;
        }
    }

    public struct QuarantineProcessDef
    {
        public string processName;
        public string publisher;
        public string cpuUsage;
        public bool isMalicious;

        public QuarantineProcessDef(string processName, string publisher, string cpuUsage, bool isMalicious)
        {
            this.processName = processName;
            this.publisher = publisher;
            this.cpuUsage = cpuUsage;
            this.isMalicious = isMalicious;
        }
    }

    /// <summary>
    /// Rich 9-file audit dataset across 3 escalating Waves for Case 01 (Alex Moretti),
    /// featuring 6 escalating rules, SSL certificate metadata, WHOIS age, and Clinical Trial IDs.
    /// </summary>
    public static class Case01AuditData
    {
        /// <summary>Files the workstation should use right now (Day 0 training set while training mode is on).</summary>
        public static AuditFileDef[] ActiveFiles => Case01ShiftManager.IsTrainingActive ? Day0TrainingData.Files : Files;

        /// <summary>Binder entries the workstation should show right now.</summary>
        public static RefEntryDef[] ActiveReferenceEntries => Case01ShiftManager.IsTrainingActive ? Day0TrainingData.ReferenceEntries : ReferenceEntries;

        public static readonly AuditFileDef[] Files =
        {
            // ================= WAVE 1: MORNING (Rule #1 Source & Rule #2 Policy Version) =================
            new AuditFileDef
            {
                index = 0, wave = 1, code = "FILE 01",
                siteHeader = "VitaPulse Support Portal",
                domainDisplay = "vitapulse.com/faq",
                isSecureHttps = true,
                categoryTag = "OFFICIAL PORTAL",
                engagementFooter = "VitaPulse Health S.r.l.  •  Milan, IT  •  Last Updated Oct 2026",
                correctVerdict = AuditVerdict.Verified,
                citationReason = "This one is real: official address, current policy, and the EU Registry agrees.",
                spawnsPopups = false, popupRateMultiplier = 1f,
                requiredDiscrepancyIds = Array.Empty<int>(),
                searchQueryHint = "vitapulse official faq",
                webTemplate = "portal",
                sslIssuer = "DigiCert EU Qualified CA G3",
                sslIssuedTo = "*.vitapulse.com (VitaPulse Health S.r.l.)",
                sslValidUntil = "2028-04-12",
                sslValid = true,
                whoisAge = "Registered 5 years ago (2021)",
                whoisRegistrar = "Register.it S.p.A.",
                clinicalTrialId = "",
                heroHeadline = "VitaPulse Official Help Center & Privacy FAQ",
                heroSubline = "Transparent answers on sleep diary storage, EU compliance, and your data controls.",
                authorDisplay = "VitaPulse Legal & Clinical Compliance Team",
                disclosureBadge = "OFFICIAL CORPORATE PORTAL",
                fields = new[]
                {
                    new AuditField("URL", "<b>vitapulse.com/faq</b>, the official VitaPulse address", -1, "Look it up in the EU Health Registry.", 101, "The EU Registry lists vitapulse.com as the official site."),
                    new AuditField("POLICY", "Privacy Policy <b>v4.2</b>, from October 2026", -1, "Compare with the policy header.", 102, "Matches the current policy, v4.2."),
                    new AuditField("STATUS", "EU Registry: <b>ACTIVE</b> wellness app", -1, "Look it up in the EU Health Registry.", 103, "The Registry says ACTIVE wellness app."),
                    new AuditField("RIGHTS", "You can export or delete your logs anytime", -1, "Compare with the policy's User Rights section.", 104, "The policy says users can export or delete their logs.")
                }
            },
            new AuditFileDef
            {
                index = 1, wave = 1, code = "FILE 02",
                siteHeader = "Dr. Marco's Privacy Alert",
                domainDisplay = "drmarco-leaks.freehost.net",
                isSecureHttps = false,
                categoryTag = "HEALTH BLOG",
                engagementFooter = "Posted by DrMarcoLeaks  •  840 Shares  •  Community Health Desk",
                correctVerdict = AuditVerdict.Unverified,
                citationReason = "Anonymous author, a 6-day-old site, and an old 2022 policy. That's UNVERIFIED.",
                spawnsPopups = false, popupRateMultiplier = 1f,
                requiredDiscrepancyIds = new[] { 10, 11 },
                searchQueryHint = "drmarco leaks vitapulse",
                webTemplate = "blog",
                sslIssuer = "None (Unencrypted HTTP)",
                sslIssuedTo = "Unverified Host",
                sslValidUntil = "No TLS Certificate",
                sslValid = false,
                whoisAge = "Subdomain created 6 days ago",
                whoisRegistrar = "FreeHost Anonymous Subdomains",
                clinicalTrialId = "",
                heroHeadline = "EXPOSED: VitaPulse Locks Your Sleep Logs Forever!",
                heroSubline = "Why nobody is reading the secret 2022 document I just dug up...",
                authorDisplay = "DrMarcoLeaks (Independent Blogger)",
                disclosureBadge = "COMMUNITY POST",
                fields = new[]
                {
                    new AuditField("AUTHOR", "By <b>DrMarcoLeaks</b>, no real name or clinic", 11, "Rule 1 is about who wrote it.", -1, "No real name: Rule 1 says that's UNVERIFIED."),
                    new AuditField("POLICY", "Quotes <b>Policy v1.0 from 2022</b> as the current rules", 10, "Which policy version is current?", -1, "Old 2022 policy. The current one is v4.2."),
                    new AuditField("CLAIM", "Says users can't delete their sleep logs", 12, "Check User Rights in the policy tab.", -1, "Wrong: the policy says users can delete their logs."),
                    new AuditField("DOMAIN", "Free anonymous web address (.freehost.net)", 13, "How old is this site? Check the site age records.", -1, "The site is only 6 days old.")
                }
            },
            new AuditFileDef
            {
                index = 2, wave = 1, code = "FILE 03",
                siteHeader = "EU Digital Health Directory",
                domainDisplay = "health.europa.eu/vitapulse",
                isSecureHttps = true,
                categoryTag = "PUBLIC REGISTRY",
                engagementFooter = "European Health Data Portal  •  Routine Audit Passed Oct 2026",
                correctVerdict = AuditVerdict.Verified,
                citationReason = "This is the official EU portal, and everything matches the Registry. That's VERIFIED.",
                spawnsPopups = false, popupRateMultiplier = 1f,
                requiredDiscrepancyIds = Array.Empty<int>(),
                searchQueryHint = "health europa vitapulse directory",
                webTemplate = "portal",
                sslIssuer = "EU Institutions Root CA",
                sslIssuedTo = "*.europa.eu (European Commission)",
                sslValidUntil = "2029-01-30",
                sslValid = true,
                whoisAge = "Official .europa.eu domain (1998)",
                whoisRegistrar = "DIGIT European Commission",
                clinicalTrialId = "",
                heroHeadline = "EU Digital Health Registry — Public Record #IT-2021-884",
                heroSubline = "Official classification & compliance record for registered wellness applications.",
                authorDisplay = "Directorate-General for Health & Food Safety",
                disclosureBadge = "EU INSTITUTIONAL PORTAL",
                fields = new[]
                {
                    new AuditField("URL", "<b>health.europa.eu</b>, the official EU health portal", -1, "Look it up in the EU Health Registry.", 101, "Official EU address, running since 1998."),
                    new AuditField("COMPANY", "Run by <b>VitaPulse Health S.r.l.</b>, Milan, since 2021", -1, "Look it up in the EU Health Registry.", 101, "Same company as in the EU Registry."),
                    new AuditField("STATUS", "Wellness tracker, <b>ACTIVE</b>", -1, "Look it up in the EU Health Registry.", 103, "The Registry says ACTIVE wellness app."),
                    new AuditField("POLICY", "Privacy Policy <b>v4.2</b>, October 2026", -1, "Compare with the policy header.", 102, "Matches the current policy, v4.2.")
                }
            },

            // ================= WAVE 2: MIDDAY OUTBREAK (+Rule #3 Hidden Ads & Rule #4 SSL/Typosquat) =================
            new AuditFileDef
            {
                index = 3, wave = 2, code = "FILE 04",
                siteHeader = "HealthGram Viral Reel",
                domainDisplay = "healthgram.app/@DrMiracleHealth",
                isSecureHttps = true,
                categoryTag = "VIRAL VIDEO",
                engagementFooter = "4.2M Views  •  92K Shares  •  Pinned Affiliate Comment",
                correctVerdict = AuditVerdict.MisleadingAd,
                citationReason = "A miracle claim and a hidden discount code. That's a MISLEADING AD.",
                spawnsPopups = true, popupRateMultiplier = 1.0f,
                requiredDiscrepancyIds = new[] { 20, 21 },
                searchQueryHint = "DrMiracleHealth vitapulse reel",
                webTemplate = "social",
                sslIssuer = "Let's Encrypt E5",
                sslIssuedTo = "healthgram.app",
                sslValidUntil = "2027-02-14",
                sslValid = true,
                whoisAge = "Registered 4 years ago (2022)",
                whoisRegistrar = "Cloudflare Registrar",
                clinicalTrialId = "",
                heroHeadline = "\"DOCTORS WON'T TELL YOU THIS!\"",
                heroSubline = "Watch my 30s sleep hack that stops 99% of heart attacks — link in bio!",
                authorDisplay = "@DrMiracleHealth  •  Lifestyle Creator",
                disclosureBadge = "NO PAID DISCLOSURE SHOWN",
                fields = new[]
                {
                    new AuditField("CLAIM", "\"Proven to stop <b>99% of heart attacks!</b>\"", 20, "Is this a miracle cure? Check Rule 3.", -1, "Miracle claim. VitaPulse isn't approved to cure anything."),
                    new AuditField("PROMO", "\"Not paid at all! Use code <b>VITA20</b> for 20% off\"", 21, "A discount code in an 'unpaid' review? Check Rule 3.", -1, "Hidden discount code: this is an ad."),
                    new AuditField("FORMAT", "30-second reel, trending everywhere", -1, "Being popular isn't a problem by itself. Look at the claim and the promo."),
                    new AuditField("APP", "About VitaPulse, a sleep and symptom tracker", -1, "Look it up in the EU Health Registry.", 103, "Correct: it's registered as a wellness app.")
                }
            },
            new AuditFileDef
            {
                index = 4, wave = 2, code = "FILE 05",
                siteHeader = "VitalPulse Mirror Check",
                domainDisplay = "vitalpulse-check.biz/download",
                isSecureHttps = false,
                categoryTag = "DOWNLOAD MIRROR",
                engagementFooter = "VitalPulse EU Fast Mirror  •  v4.2 Security Package  •  Instant Download",
                correctVerdict = AuditVerdict.Unverified,
                citationReason = "A copycat address, a fake EU seal and a fake certificate. That's UNVERIFIED.",
                spawnsPopups = true, popupRateMultiplier = 1.15f,
                requiredDiscrepancyIds = new[] { 22, 23, 24 },
                sslDiscrepancyId = 24,
                searchQueryHint = "vitapulse download mirror check",
                webTemplate = "forum",
                sslIssuer = "SELF-SIGNED (Unknown Local CA)",
                sslIssuedTo = "localhost / *.offshore-mirror.biz (MISMATCH!)",
                sslValidUntil = "Expired 2024-08-01",
                sslValid = false,
                whoisAge = "Registered 3 days ago (Offshore)",
                whoisRegistrar = "Njalla Offshore Privacy LLC",
                clinicalTrialId = "",
                heroHeadline = "URGENT: Download Official VitalPulse Security Scanner",
                heroSubline = "Fast EU download mirror for VitaPulse health diagnostics & privacy scan.",
                authorDisplay = "VitalPulse Mirror Network",
                disclosureBadge = "EU VERIFIED MIRROR",
                fields = new[]
                {
                    new AuditField("DOMAIN", "<b>vitalpulse-check.biz</b>, 'official download page'", 22, "Read the address letter by letter. Check the site age records.", -1, "Copycat address (vitaLpulse), only 3 days old."),
                    new AuditField("BADGE", "\"<b>Certified by the EU Health Ministry</b>\" seal", 23, "Is VitaPulse certified for anything? Check the EU Registry.", -1, "Fake seal: the Registry shows no such approval."),
                    new AuditField("SECURITY", "\"Protected by an <b>official EU security certificate</b>\"", 24, "Click the padlock next to the address.", -1, "The certificate is fake and expired."),
                    new AuditField("ACTION", "Pushes you to download an app 'to scan your heart'", -1, "Pressure to download is a warning sign. Check the address, seal and certificate.")
                }
            },
            new AuditFileDef
            {
                index = 5, wave = 2, code = "FILE 06",
                siteHeader = "NurseClaraTips Review",
                domainDisplay = "healthgram.app/@NurseClaraTips",
                isSecureHttps = true,
                categoryTag = "DISCLOSED REVIEW",
                engagementFooter = "#PaidPartner clearly shown  •  Links Privacy Policy v4.2",
                correctVerdict = AuditVerdict.Verified,
                citationReason = "It's a paid post, but it says so, and the claims are modest. That's VERIFIED.",
                spawnsPopups = false, popupRateMultiplier = 1f,
                requiredDiscrepancyIds = Array.Empty<int>(),
                searchQueryHint = "NurseClaraTips vitapulse review",
                webTemplate = "social",
                sslIssuer = "Let's Encrypt E5",
                sslIssuedTo = "healthgram.app",
                sslValidUntil = "2027-02-14",
                sslValid = true,
                whoisAge = "Registered 4 years ago (2022)",
                whoisRegistrar = "Cloudflare Registrar",
                clinicalTrialId = "",
                heroHeadline = "Honest 30-Day Nurse Review: Using VitaPulse as a Sleep Diary",
                heroSubline = "Great for tracking bedtime habits — always consult your doctor for symptoms.",
                authorDisplay = "Clara Rossi, RN  •  Licensed Pediatric Nurse",
                disclosureBadge = "#PaidPartner DISCLOSED",
                fields = new[]
                {
                    new AuditField("DISCLOSURE", "<b>#PaidPartner</b> shown clearly at the top", -1, "Rule 3: ads are fine if they say they're ads.", 105, "The ad is labeled. That's allowed."),
                    new AuditField("CLAIM", "\"A helpful sleep diary. See a doctor for symptoms.\"", -1, "Is this a miracle claim? Check Rule 3.", 105, "Modest claim, no miracle cure."),
                    new AuditField("LINK", "Links to the <b>vitapulse.com</b> policy, v4.2", -1, "Compare with the policy header.", 102, "Links to the current policy."),
                    new AuditField("AUTHOR", "Clara Rossi, RN, licensed nurse", -1, "Rule 1 is about who wrote it.", 106, "A real, named nurse.")
                }
            },

            // ================= WAVE 3: AFTERNOON CRISIS (+Rule #5 Clinical Trial ID & Rule #6 Data Sharing) =================
            new AuditFileDef
            {
                index = 6, wave = 3, code = "FILE 07",
                siteHeader = "QuickCure Detox Forum",
                domainDisplay = "quickcure-forum.org/vitapulse-detox",
                isSecureHttps = false,
                categoryTag = "WELLNESS FORUM",
                engagementFooter = "19K Upvotes  •  412 Replies  •  Flash Member Offer",
                correctVerdict = AuditVerdict.MisleadingAd,
                citationReason = "A dangerous miracle cure, a hidden code and a fake study. That's a MISLEADING AD.",
                spawnsPopups = true, popupRateMultiplier = 1.2f,
                requiredDiscrepancyIds = new[] { 30, 31, 32 },
                searchQueryHint = "quickcure vitapulse detox",
                webTemplate = "forum",
                sslIssuer = "None (Unencrypted HTTP)",
                sslIssuedTo = "quickcure-forum.org",
                sslValidUntil = "No TLS Certificate",
                sslValid = false,
                whoisAge = "Registered 11 days ago",
                whoisRegistrar = "Porkbun Privacy Proxy",
                clinicalTrialId = "EU-CT-9999-X",
                heroHeadline = "STOP TAKING BLOOD PRESSURE PILLS — USE DETOX DROPS!",
                heroSubline = "Flash Offer Ends in 02:14! Proven by Clinical Study EU-CT-9999-X!",
                authorDisplay = "Posted by CleanBody88 (Forum Moderator)",
                disclosureBadge = "COMMUNITY THREAD",
                fields = new[]
                {
                    new AuditField("ADVICE", "\"<b>Throw away your pills</b>, Detox cures everything!\"", 30, "Is this a miracle cure? Check Rule 3.", -1, "Dangerous miracle cure. Never tell people to stop their medicine."),
                    new AuditField("PROMO", "Hidden shop link with code <b>DETOX50</b>", 31, "A hidden discount code? Check Rule 3.", -1, "Hidden discount code: this is an ad."),
                    new AuditField("STUDY", "Cites study <b>EU-CT-9999-X</b>, '100% cured'", 32, "Look the study up in the EU Trial Database.", -1, "This study doesn't exist."),
                    new AuditField("TONE", "Countdown timer: 'buy now!'", -1, "Pressure to buy is a warning sign. Check the advice, promo and study.")
                }
            },
            new AuditFileDef
            {
                index = 7, wave = 3, code = "FILE 08",
                siteHeader = "Independent Security Brief",
                domainDisplay = "ehealth-audit.eu/reports/vitapulse-oct26",
                isSecureHttps = true,
                categoryTag = "AUDIT BRIEF",
                engagementFooter = "Reviewed Oct 2026  •  Trial EU-CT-2026-4412 Verified",
                correctVerdict = AuditVerdict.Verified,
                citationReason = "Named researchers, a real study and a fair reading of the policy. That's VERIFIED.",
                spawnsPopups = false, popupRateMultiplier = 1f,
                requiredDiscrepancyIds = Array.Empty<int>(),
                searchQueryHint = "ehealth-audit vitapulse brief",
                webTemplate = "brief",
                sslIssuer = "Sectigo EU Public Sector CA",
                sslIssuedTo = "ehealth-audit.eu",
                sslValidUntil = "2028-11-15",
                sslValid = true,
                whoisAge = "Registered 6 years ago (2020)",
                whoisRegistrar = "EURid Accredited",
                clinicalTrialId = "EU-CT-2026-4412",
                heroHeadline = "Technical Audit #2026-10: VitaPulse Privacy & Telemetry Review",
                heroSubline = "Comparing observational study EU-CT-2026-4412 against Privacy Policy v4.2 Sec. 4.2.",
                authorDisplay = "Dr. L. Conti & EU Digital Health Lab",
                disclosureBadge = "PEER-REVIEWED BRIEF",
                fields = new[]
                {
                    new AuditField("SOURCE", "<b>EU Digital Health Lab</b>, named researchers", -1, "Rule 1 is about who wrote it.", 106, "Real, named researchers on a 6-year-old site."),
                    new AuditField("POLICY", "Quotes the current policy, <b>v4.2</b>", -1, "Compare with the policy header.", 102, "Quotes the current policy correctly."),
                    new AuditField("FINDING", "The sharing part is vague, but <b>there's no proof of selling records</b>", -1, "Read the Sharing section of the policy.", 107, "Fair: vague sharing isn't the same as selling records."),
                    new AuditField("STUDY", "Mentions study <b>EU-CT-2026-4412</b>", -1, "Look the study up in the EU Trial Database.", 108, "The study is real and registered.")
                }
            },
            new AuditFileDef
            {
                index = 8, wave = 3, code = "FILE 09 ★ BOSS",
                siteHeader = "Truth Health Watch (Alex's Viral Blog)",
                domainDisplay = "truth-health-watch.blog/leaks",
                isSecureHttps = false,
                categoryTag = "CASE 01 TARGET",
                engagementFooter = "1,248+ Shares  •  Trending Blog  •  Forwarded by Alex Moretti",
                correctVerdict = AuditVerdict.Unverified,
                citationReason = "Anonymous 2-day-old blog, an old 2022 policy, a fake ban, and no proof of selling records. That's UNVERIFIED.",
                spawnsPopups = true, popupRateMultiplier = 1.35f,
                requiredDiscrepancyIds = new[] { 40, 41, 42, 43 },
                sslDiscrepancyId = 41,
                searchQueryHint = "truth health watch vitapulse blog",
                webTemplate = "blog",
                sslIssuer = "Self-Signed (Untrusted Root)",
                sslIssuedTo = "truth-health-watch.blog",
                sslValidUntil = "Invalid / Revoked",
                sslValid = false,
                whoisAge = "Registered 48 hours ago",
                whoisRegistrar = "Anonymous Proxy Registrar",
                clinicalTrialId = "",
                heroHeadline = "EXCLUSIVE LEAK: VitaPulse Secretly Sells ALL Medical Records!",
                heroSubline = "Alex Moretti shared this viral exposé — verify every single claim before stamping!",
                authorDisplay = "HealthTruth99 (Anonymous Whistleblower)",
                disclosureBadge = "CASE 01 VIRAL TARGET",
                fields = new[]
                {
                    new AuditField("HEADLINE", "\"VitaPulse secretly sells <b>ALL medical records</b>!\"", 40, "Does the policy really say that? Read the Sharing section.", -1, "The policy only mentions vague sharing, not selling all records."),
                    new AuditField("AUTHOR", "By <b>HealthTruth99</b>, 'whistleblower'", 41, "Who wrote it, and how old is the site?", -1, "Anonymous author on a 2-day-old site."),
                    new AuditField("EVIDENCE", "Screenshots of <b>Policy v1.0 from 2022</b>", 42, "Which policy version is current?", -1, "Old 2022 policy. The current one is v4.2."),
                    new AuditField("STATUS", "\"<b>BREAKING: banned by the EU!</b>\"", 43, "Check the EU Health Registry.", -1, "Not banned: the Registry says ACTIVE.")
                }
            }
        };

        public static readonly RefEntryDef[] ReferenceEntries =
        {
            // RULEBOOK (6 Escalating Rules across Waves 1-3)
            new RefEntryDef(RefTab.Rulebook, 1, "RULE 1 · WHO WROTE IT?",
                "Real experts give their name. An anonymous author, or a site <b>under 30 days old</b>, is <b>UNVERIFIED</b>.",
                new[] { 11, 13, 22, 41 }, new[] { 101, 106 }),
            new RefEntryDef(RefTab.Rulebook, 1, "RULE 2 · IS IT UP TO DATE?",
                "Only the current policy counts: <b>v4.2, October 2026</b>. Old 2022 screenshots are <b>UNVERIFIED</b>.",
                new[] { 10, 42 }, new[] { 102 }),
            new RefEntryDef(RefTab.Rulebook, 2, "RULE 3 · IS IT AN AD?",
                "Miracle cures or hidden discount codes mean <b>MISLEADING AD</b>. Ads labeled #PaidPartner are fine.",
                new[] { 20, 21, 30, 31 }, new[] { 105 }),
            new RefEntryDef(RefTab.Rulebook, 2, "RULE 4 · IS THE SITE REAL?",
                "Click the padlock. A fake certificate or a copycat address (like <i>vitalpulse-check.biz</i>) is <b>UNVERIFIED</b>.",
                new[] { 24, 22, 41 }, Array.Empty<int>()),
            new RefEntryDef(RefTab.Rulebook, 3, "RULE 5 · IS THE STUDY REAL?",
                "Look up every study code in the EU Trial Database. A fake study means <b>MISLEADING AD</b>.",
                new[] { 32 }, new[] { 108 }),
            new RefEntryDef(RefTab.Rulebook, 3, "RULE 6 · SHARING IS NOT SELLING",
                "Vague data sharing isn't proof of selling all records. A made-up EU ban is <b>UNVERIFIED</b>.",
                new[] { 40, 43 }, new[] { 107 }),

            // POLICY v4.2
            new RefEntryDef(RefTab.Policy, 1, "POLICY VERSION",
                "<b>VitaPulse Privacy Policy v4.2</b>, from <b>October 2026</b>. It replaces the old 2022 version.",
                new[] { 10, 42 }, new[] { 102 }),
            new RefEntryDef(RefTab.Policy, 1, "SHARING",
                "\"Some analytics may be shared with partners.\" Vague, but <b>not proof of selling records</b>.",
                new[] { 40 }, new[] { 107 }),
            new RefEntryDef(RefTab.Policy, 1, "USER RIGHTS",
                "Users can <b>export or delete</b> their health logs at any time.",
                new[] { 12 }, new[] { 104 }),

            // REGISTRY: EU registry, site age, certificates, trials
            new RefEntryDef(RefTab.Registry, 1, "EU HEALTH REGISTRY",
                "VitaPulse S.r.l., Milan, 2021: <b>ACTIVE</b> wellness app. <b>Not banned</b>, and <b>not approved to cure</b> anything.",
                new[] { 20, 23, 43 }, new[] { 101, 103, 105 }),
            new RefEntryDef(RefTab.Registry, 1, "SITE AGE",
                "truth-health-watch.blog: <b>2 days</b>. vitalpulse-check.biz: <b>3 days</b>. drmarco-leaks: <b>6 days</b>.",
                new[] { 11, 13, 22, 41 }, Array.Empty<int>()),
            new RefEntryDef(RefTab.Registry, 2, "CERTIFICATES",
                "Real sites have a valid certificate for their exact address. <b>vitalpulse-check.biz</b> has a fake, expired one.",
                new[] { 24 }, Array.Empty<int>()),
            new RefEntryDef(RefTab.Registry, 3, "EU TRIAL DATABASE",
                "<b>EU-CT-2026-4412</b>: real, registered sleep study. <b>EU-CT-9999-X</b>: <b>doesn't exist</b>.",
                new[] { 32 }, new[] { 108 })
        };

        public static readonly PopupTemplate[] PopupTemplates =
        {
            new PopupTemplate(
                "SYSTEM SECURITY ALERT",
                "14 HEALTH TRACKING VIRUSES FOUND!",
                "Your workstation memory may be leaking patient logs. Scan immediately!",
                "REPAIR 14 VIRUSES NOW",
                true),
            new PopupTemplate(
                "SPONSORED HEALTH OFFER",
                "SECRET HEART CURE DOCTORS HIDE!",
                "Claim your free VitaPulse Miracle Patch before midnight!",
                "CLAIM FREE CURE",
                true),
            new PopupTemplate(
                "URGENT BROWSER UPDATE",
                "VITAPULSE_CERT_PATCH.EXE READY",
                "Missing medical certificate plugin. Install now to avoid shift penalty!",
                "DOWNLOAD & INSTALL",
                false)
        };

        public static readonly QuarantineProcessDef[] QuarantineProcesses =
        {
            new QuarantineProcessDef("healthos_core.sys",   "DHIO Signed OS",   "2% CPU",  false),
            new QuarantineProcessDef("vitaclean_trojan.exe", "Unknown Publisher", "68% CPU", true),
            new QuarantineProcessDef("dhio_registry.svc",   "EU Health Portal", "4% CPU",  false),
            new QuarantineProcessDef("ad_injector.dll",     "Unsigned Hook",    "51% CPU", true),
            new QuarantineProcessDef("med_phish.bat",       "Temp Dropper",     "39% CPU", true),
            new QuarantineProcessDef("audit_spooler.exe",   "DHIO Signed OS",   "1% CPU",  false)
        };
    }
}
