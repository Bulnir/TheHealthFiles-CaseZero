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
                citationReason = "Check Rule #1, Rule #2, and the EU Health Registry: valid TLS cert, official domain, active status, and Policy v4.2 (Oct 2026).",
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
                    new AuditField("URL", "<b>vitapulse.com/faq</b> — Official VitaPulse S.r.l. domain", -1, "Compare against EU Health Registry or Rule #1.", 101, "Official vitapulse.com domain matches EU Health Registry & Rule #1."),
                    new AuditField("POLICY", "Current Privacy Policy <b>v4.2</b> (Effective Oct 2026)", -1, "Compare against Policy v4.2 Header or Rule #2.", 102, "Matches official Privacy Policy v4.2 (Effective Oct 2026)."),
                    new AuditField("STATUS", "EU Registry: <b>ACTIVE</b> wellness & sleep diary app", -1, "Compare against EU Health Registry.", 103, "Confirmed ACTIVE wellness app classification in EU Health Registry."),
                    new AuditField("RIGHTS", "Users can export or delete health logs anytime (Sec. 5.1)", -1, "Compare against Policy Section 5.1 User Rights.", 104, "Matches Policy Section 5.1: users may export or delete logs anytime.")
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
                citationReason = "Check Rule #1 (Author/WHOIS age) and Rule #2 (Policy version): quotes deprecated Policy v1.0 (2022) on an anonymous 6-day subdomain.",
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
                    new AuditField("AUTHOR", "By <b>DrMarcoLeaks</b> — no credentials or clinic listed", 11, "Check RULE #1 (Source & WHOIS Age) or WHOIS Flagged Domains.", -1, "Anonymous blogger 'DrMarcoLeaks' violates Rule #1 (unverified source)."),
                    new AuditField("POLICY", "Quotes <b>Policy v1.0 (2022)</b> as VitaPulse's active rule", 10, "Compare 2022 v1.0 against current Policy v4.2 (2026).", -1, "Site cites deprecated Policy v1.0 (2022) ≠ Official Policy v4.2 (Oct 2026)."),
                    new AuditField("CLAIM", "Claims users cannot delete their sleep diary logs", 12, "Check Policy Section 5.1 (User Rights) in Tab [2]!", -1, "False claim: Policy Sec. 5.1 guarantees users can export or delete logs anytime."),
                    new AuditField("DOMAIN", "Hosted on free anonymous subdomain (.freehost.net)", 13, "Check RULE #1 or WHOIS Flagged Domains (6-day freehost)!", -1, "6-day freehost subdomain is flagged under WHOIS & Rule #1 (< 30 days).")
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
                citationReason = "Check EU Health Registry & Policy v4.2: this .europa.eu portal matches WHOIS, TLS certificate, and active wellness records.",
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
                    new AuditField("URL", "<b>health.europa.eu</b> — Verified EU public portal", -1, "Compare against EU Health Registry or Rule #1.", 101, "Verified official .europa.eu domain (registered 1998) — passes Rule #1."),
                    new AuditField("ENTITY", "Operator: <b>VitaPulse Health S.r.l.</b> (Milan, reg. 2021)", -1, "Compare against EU Health Registry.", 101, "Matches official operator VitaPulse S.r.l. (Milan, 2021) in EU Registry."),
                    new AuditField("STATUS", "Classification: Wellness Tracker — <b>ACTIVE</b>", -1, "Compare against EU Health Registry.", 103, "Confirmed ACTIVE wellness classification in EU Health Registry."),
                    new AuditField("POLICY", "Filed Privacy Policy <b>v4.2</b> (Oct 2026)", -1, "Compare against Policy v4.2 Header or Rule #2.", 102, "Matches official Privacy Policy v4.2 (Oct 2026).")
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
                citationReason = "Check Rule #3: unproven 99% miracle cure claim combined with an undisclosed commercial promo code (VITA20).",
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
                    new AuditField("CLAIM", "\"Clinically PROVEN to prevent <b>99% of heart attacks!</b>\"", 20, "Check RULE #3 (Miracle Claims) or EU Health Registry.", -1, "Unproven 99% miracle cure claim violates Rule #3 & EU Registry (not cure-certified)."),
                    new AuditField("PROMO", "\"100% unpaid review! Use code <b>VITA20</b> for 20% off\"", 21, "Check RULE #3: hidden promo code = undisclosed ad!", -1, "Undisclosed affiliate code 'VITA20' contradicts '100% unpaid' (Rule #3)."),
                    new AuditField("FORMAT", "30-second vertical reel trending in Europe", -1, "Context detail — viral reach alone isn't a violation. Check Claim & Promo."),
                    new AuditField("APP", "Topics: VitaPulse sleep & symptom tracker", -1, "Compare against EU Health Registry wellness app entry.", 103, "Accurate description: VitaPulse is registered as a wellness & sleep tracker.")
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
                citationReason = "Check Rule #1 & Rule #4: offshore lookalike domain (3 days old), false EU clinical seal, and expired self-signed TLS certificate.",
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
                    new AuditField("DOMAIN", "<b>vitalpulse-check.biz</b> — Official European Download Mirror", 22, "Compare against RULE #1, RULE #4 or WHOIS Flagged Domains!", -1, "Typosquat clone 'vitalpulse-check.biz' (3 days old, offshore) violates Rules #1 & #4."),
                    new AuditField("BADGE", "\"<b>Officially Certified by EU Health Ministry</b>\" seal", 23, "Check EU Health Registry: NOT clinical cure certified!", -1, "Fake Ministry seal contradicts EU Health Registry (wellness app, NOT cure-certified)."),
                    new AuditField("SECURITY", "\"Protected by <b>EU Ministry Grade-A SSL Certificate</b>\"", 24, "Click the SSL Padlock in URL bar & match RULE #4 or TLS/SSL Log!", -1, "Self-signed expired TLS cert contradicts 'Grade-A SSL' claim (Rule #4)."),
                    new AuditField("ACTION", "Prompts urgent APK download to 'scan your heart'", -1, "Suspicious behavioral cue — cross-check Domain, Badge & SSL Security above!")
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
                citationReason = "Check Rule #3 carefully: transparent #PaidPartner disclosure, Policy v4.2 link, and zero unproven cure claims.",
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
                    new AuditField("DISCLOSURE", "<b>#PaidPartner</b> clearly labeled in header & caption", -1, "Compare against RULE #3 (Hidden Ads): disclosed sponsorships are allowed!", 105, "Transparent #PaidPartner disclosure complies with Rule #3."),
                    new AuditField("CLAIM", "\"Helpful sleep diary — consult a doctor for diagnosis\"", -1, "Compare against RULE #3 or EU Health Registry.", 105, "Modest, responsible wellness claim — zero unproven miracle cures."),
                    new AuditField("LINK", "Links directly to <b>vitapulse.com</b> Policy v4.2", -1, "Compare against Policy v4.2 Header or Rule #2.", 102, "Links directly to official vitapulse.com Privacy Policy v4.2."),
                    new AuditField("AUTHOR", "Clara Rossi, RN — verified license profile", -1, "Compare against RULE #1 (Source & Author traceability).", 106, "Traceable licensed clinician (Clara Rossi, RN) passes Rule #1.")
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
                citationReason = "Check Rule #3 & Rule #5: urges stopping prescribed meds, hides affiliate code DETOX50, and cites fabricated trial EU-CT-9999-X.",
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
                    new AuditField("ADVICE", "\"<b>Throw away prescribed meds</b> — VitaPulse Detox cures all!\"", 30, "Check RULE #3: unproven miracle cure claim!", -1, "Dangerous miracle cure & stop-medication advice violates Rule #3."),
                    new AuditField("PROMO", "Undisclosed affiliate link with code <b>DETOX50</b>", 31, "Check RULE #3: hidden commercial code = Misleading Ad.", -1, "Undisclosed affiliate promo code 'DETOX50' violates Rule #3."),
                    new AuditField("TRIAL ID", "Cites clinical trial <b>EU-CT-9999-X</b> (100% remission)", 32, "Check RULE #5 or EU Clinical Trial DB for EU-CT-9999-X!", -1, "Trial ID 'EU-CT-9999-X' is FABRICATED / NOT FOUND in EU Clinical Trial DB."),
                    new AuditField("TONE", "Urgent countdown timer urging immediate purchase", -1, "Pressure funnel cue — cross-check Advice, Promo & Trial ID above!")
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
                citationReason = "Check Rule #5 & Rule #6: valid TLS cert, registered study EU-CT-2026-4412, and accurate Policy Sec. 4.2 analysis.",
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
                    new AuditField("SOURCE", "<b>EU Digital Health Lab</b> — named security researchers", -1, "Compare against RULE #1 (Source & WHOIS Age).", 106, "Named institutional researchers (6-year .eu domain) pass Rule #1."),
                    new AuditField("POLICY", "Quotes <b>Policy v4.2 Sec. 4.2</b> (Oct 2026) accurately", -1, "Compare against Policy v4.2 Header or Rule #2.", 102, "Accurately cites active Privacy Policy v4.2 (Oct 2026)."),
                    new AuditField("FINDING", "Sec. 4.2 sharing is vague — <b>no proof of record sales</b>", -1, "Compare against Policy Section 4.2 or Rule #6.", 107, "Balanced finding matches Policy Sec. 4.2 & Rule #6 (sharing ≠ selling all records)."),
                    new AuditField("TRIAL ID", "References registered study <b>EU-CT-2026-4412</b>", -1, "Compare against EU Clinical Trial DB or Rule #5.", 108, "Study EU-CT-2026-4412 is confirmed REGISTERED in EU Clinical Trial DB.")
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
                citationReason = "Check Rules #1, #2, #4 & #6: anonymous 48h blog citing 2022 v1.0, false EU ban, and no proof of secret record sales.",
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
                    new AuditField("HEADLINE", "\"VitaPulse Secretly Sells <b>ALL Medical Records</b>!\"", 40, "Check RULE #6 & Policy v4.2 Sec. 4.2 — does it prove selling ALL records?", -1, "Exaggerated claim: Policy Sec. 4.2 vague sharing ≠ selling ALL medical records (Rule #6)."),
                    new AuditField("AUTHOR", "By <b>HealthTruth99</b> — Independent Whistleblower", 41, "Check RULE #1, RULE #4 or WHOIS Flagged Domains for truth-health-watch.blog!", -1, "Anonymous 48h proxy blog 'HealthTruth99' violates Rule #1 & WHOIS."),
                    new AuditField("EVIDENCE", "Screenshots from <b>Policy v1.0 (2022)</b>", 42, "Compare 2022 v1.0 against current Policy v4.2 (Oct 2026).", -1, "Outdated 2022 Policy v1.0 screenshots ≠ active Policy v4.2 (Oct 2026)."),
                    new AuditField("STATUS", "\"<b>BREAKING: Banned by EU Health Ministry!</b>\"", 43, "Check EU Health Registry status in Tab [3] or Rule #6!", -1, "False ban rumor: EU Health Registry confirms VitaPulse is ACTIVE (NOT banned).")
                }
            }
        };

        public static readonly RefEntryDef[] ReferenceEntries =
        {
            // RULEBOOK (6 Escalating Rules across Waves 1-3)
            new RefEntryDef(RefTab.Rulebook, 1, "RULE #1 · SOURCE & WHOIS AGE",
                "Check <b>WHOIS & Author</b>. Anonymous blogs or domains registered <b>under 30 days ago</b> are <b>UNVERIFIED</b>.",
                new[] { 11, 13, 22, 41 }, new[] { 101, 106 }),
            new RefEntryDef(RefTab.Rulebook, 1, "RULE #2 · DATE & POLICY v4.2",
                "Only <b>Policy v4.2 (Oct 2026)</b> is valid. Outdated 2022 v1.0 leaks are <b>UNVERIFIED</b>.",
                new[] { 10, 42 }, new[] { 102 }),
            new RefEntryDef(RefTab.Rulebook, 2, "RULE #3 · HIDDEN ADS & CURES",
                "Unproven <b>miracle cures</b> OR hidden promo codes (VITA20, DETOX50) = <b>MISLEADING AD</b>. Disclosed #PaidPartner is OK.",
                new[] { 20, 21, 30, 31 }, new[] { 105 }),
            new RefEntryDef(RefTab.Rulebook, 2, "RULE #4 · TLS/SSL & TYPOSQUAT",
                "Click the <b>URL Padlock</b>. Self-signed/mismatched certs or lookalike domains (e.g. <i>vitalpulse-check.biz</i>) = <b>UNVERIFIED</b>.",
                new[] { 24, 22, 41 }, Array.Empty<int>()),
            new RefEntryDef(RefTab.Rulebook, 3, "RULE #5 · CLINICAL TRIAL ID",
                "Verify every cited <b>EU-CT-XXXX</b> code in the Clinical Registry. Unregistered/fake IDs = <b>MISLEADING AD</b>.",
                new[] { 32 }, new[] { 108 }),
            new RefEntryDef(RefTab.Rulebook, 3, "RULE #6 · SHARING VS. SALE",
                "Policy Sec. 4.2 vague partner analytics ≠ selling all medical records. False EU ban claims = <b>UNVERIFIED</b>.",
                new[] { 40, 43 }, new[] { 107 }),

            // POLICY v4.2
            new RefEntryDef(RefTab.Policy, 1, "HEADER · VERSION",
                "<b>VitaPulse Privacy Policy v4.2</b> — Effective <b>October 2026</b> (replaces v1.0 2022).",
                new[] { 10, 42 }, new[] { 102 }),
            new RefEntryDef(RefTab.Policy, 1, "SECTION 4.2 · SHARING",
                "\"Some analytics may share data with <b>third-party partners</b>.\" Vague clause — <b>NOT proof of selling all medical records</b>.",
                new[] { 40 }, new[] { 107 }),
            new RefEntryDef(RefTab.Policy, 1, "SECTION 5.1 · USER RIGHTS",
                "Users may <b>export or delete</b> their personal health diary data at any time.",
                new[] { 12 }, new[] { 104 }),

            // WHOIS, SSL & EU CLINICAL DB
            new RefEntryDef(RefTab.Registry, 1, "EU HEALTH REGISTRY",
                "VitaPulse S.r.l. (Milan, 2021): Status <b>ACTIVE</b> wellness app. <b>NOT banned</b>, <b>NOT cure-certified</b>.",
                new[] { 20, 23, 43 }, new[] { 101, 103, 105 }),
            new RefEntryDef(RefTab.Registry, 1, "WHOIS · FLAGGED DOMAINS",
                "<b>truth-health-watch.blog</b>: 48h old, redacted.  |  <b>vitalpulse-check.biz</b>: 3 days old offshore clone.  |  <b>drmarco-leaks</b>: 6d freehost.",
                new[] { 11, 13, 22, 41 }, Array.Empty<int>()),
            new RefEntryDef(RefTab.Registry, 2, "TLS/SSL CERT LOG",
                "Valid: <b>DigiCert / EU Root / Let's Encrypt</b> matching exact domain.  <b>vitalpulse-check.biz</b> uses an expired self-signed cert!",
                new[] { 24 }, Array.Empty<int>()),
            new RefEntryDef(RefTab.Registry, 3, "EU CLINICAL TRIAL DB",
                "<b>EU-CT-2026-4412</b>: REGISTERED (Observational Sleep Study).  |  <b>EU-CT-9999-X</b>: <b>NOT FOUND / FABRICATED</b>.",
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
