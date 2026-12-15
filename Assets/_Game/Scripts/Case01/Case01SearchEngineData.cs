using System;
using System.Collections.Generic;

namespace HealthFiles
{
    [Serializable]
    public class SearchResultDef
    {
        public string title;
        public string displayUrl;
        public string snippet;
        public bool isSponsored;
        public bool isTyposquatDecoy;
        public int targetFileIndex; // >= 0 loads AuditFileDef[targetFileIndex]
        public string sslIssuer;
        public bool sslValid;
        public string whoisAge;
        public string typosquatExplanation;
        public string decoyHeadline;
        public string decoyBody;
        /// <summary>Index into Case01FunnyDecoys (-1 = plain decoy).</summary>
        public int funnyTemplate = -1;
        /// <summary>Day 2-4 result that opens a hosted site in a browser tab.</summary>
        public string hostedSiteId;
        public string hostedPageId;
    }

    /// <summary>
    /// Google-style "HealthFind" Search Engine dataset for Case 01.
    /// Provides autocomplete suggestions and search results mixing legitimate audit targets
    /// with subtle typosquat / lookalike clone traps (e.g., v1tapulse.com, health-europa.eu.org).
    /// </summary>
    public static class Case01SearchEngineData
    {
        public static readonly string[] AutocompleteSuggestions =
        {
            "vitapulse official faq",
            "drmirko leaks vitapulse",
            "health europa vitapulse directory",
            "DrMiracleHealth vitapulse reel",
            "vitapulse download mirror check",
            "NurseClaraTips vitapulse review",
            "quickcure vitapulse detox",
            "ehealth-audit vitapulse brief",
            "truth health watch vitapulse blog"
        };

        public static List<SearchResultDef> ExecuteSearch(string rawQuery, int currentFileIndex)
        {
            return ExecuteSearch(rawQuery, currentFileIndex, out _);
        }

        /// <summary>Suggestions for the active dataset (Day 0 training or Day 1).</summary>
        public static string[] ActiveSuggestions
        {
            get
            {
                if (Case01ShiftManager.IsTrainingActive) return Day0TrainingData.AutocompleteSuggestions;
                int day = CampaignStateManager.Instance != null ? CampaignStateManager.Instance.ActiveDay : 1;
                return day >= 2 ? HealthFiles.PC.PcDayContent.Suggestions(day) : AutocompleteSuggestions;
            }
        }

        public static List<SearchResultDef> ExecuteSearch(string rawQuery, int currentFileIndex, out bool matchedExplicitQuery)
        {
            if (Case01ShiftManager.IsTrainingActive)
            {
                return Day0TrainingData.ExecuteSearch(rawQuery, currentFileIndex, out matchedExplicitQuery);
            }

            int activeDay = CampaignStateManager.Instance != null ? CampaignStateManager.Instance.ActiveDay : 1;
            if (activeDay >= 2)
            {
                matchedExplicitQuery = true;
                var dayResults = new List<SearchResultDef>();
                foreach (HealthFiles.PC.PcSearchHit h in HealthFiles.PC.PcDayContent.Search(activeDay, rawQuery))
                {
                    dayResults.Add(new SearchResultDef
                    {
                        title = h.Title,
                        displayUrl = h.Url,
                        snippet = h.Snippet,
                        isSponsored = h.Sponsored,
                        isTyposquatDecoy = h.Fake,
                        targetFileIndex = -1,
                        sslIssuer = h.Fake ? "Self-Signed (Unknown CA)" : "Trusted CA",
                        sslValid = !h.Fake,
                        whoisAge = h.Fake ? "Registered 2 days ago" : "Several years",
                        typosquatExplanation = h.FakeTell,
                        decoyHeadline = h.Title,
                        decoyBody = h.Snippet,
                        funnyTemplate = h.FunnyTemplate,
                        hostedSiteId = h.SiteId,
                        hostedPageId = h.PageId
                    });
                }
                return dayResults;
            }

            string q = (rawQuery ?? "").Trim().ToLowerInvariant();
            var results = new List<SearchResultDef>();

            int matchedIndex = MatchQueryToFileIndex(q, currentFileIndex, out matchedExplicitQuery);
            AuditFileDef target = Case01AuditData.Files[matchedIndex];

            // 1. Occasional Sponsored Typosquat Ad at top (classic search-ad trap!)
            results.Add(BuildSponsoredTrapFor(matchedIndex));

            // 2. Primary Audit Target Result
            results.Add(new SearchResultDef
            {
                title = target.siteHeader + " — " + target.categoryTag,
                displayUrl = (target.isSecureHttps ? "https://" : "http://") + target.domainDisplay,
                snippet = target.heroSubline + " (" + target.engagementFooter + ")",
                isSponsored = false,
                isTyposquatDecoy = false,
                targetFileIndex = matchedIndex,
                sslIssuer = target.sslIssuer,
                sslValid = target.sslValid,
                whoisAge = target.whoisAge
            });

            // 3. Subtle Lookalike / Typosquat Decoy mixed into organic results
            results.Add(BuildOrganicTyposquatFor(matchedIndex));

            // 4. Secondary Official Cross-Reference (EU Directory or VitaPulse FAQ)
            int refIdx = matchedIndex == 2 ? 0 : 2;
            AuditFileDef refFile = Case01AuditData.Files[refIdx];
            results.Add(new SearchResultDef
            {
                title = refFile.siteHeader + " (Official Reference)",
                displayUrl = "https://" + refFile.domainDisplay,
                snippet = refFile.heroSubline,
                isSponsored = false,
                isTyposquatDecoy = false,
                targetFileIndex = refIdx,
                sslIssuer = refFile.sslIssuer,
                sslValid = refFile.sslValid,
                whoisAge = refFile.whoisAge
            });

            Shuffle(results, OrderSeed + matchedIndex * 97);
            return results;
        }

        /// <summary>Changes once per shift so the real site isn't always in the same slot.</summary>
        public static int OrderSeed = new System.Random().Next(1, 100000);
        public static void RerollOrder() { OrderSeed = new System.Random().Next(1, 100000); }

        public static void Shuffle(List<SearchResultDef> list, int seed)
        {
            var rng = new System.Random(seed);
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                SearchResultDef tmp = list[i]; list[i] = list[j]; list[j] = tmp;
            }
        }

        private static int MatchQueryToFileIndex(string q, int fallbackIndex, out bool matchedExplicitQuery)
        {
            if (string.IsNullOrEmpty(q))
            {
                matchedExplicitQuery = true;
                return fallbackIndex;
            }
            matchedExplicitQuery = true;
            if (q.Contains("drmirko") || q.Contains("freehost") || q.Contains("file 02") || q.Contains("leaks")) return 1;
            if (q.Contains("europa") || q.Contains("directory") || q.Contains("registry") || q.Contains("file 03")) return 2;
            if (q.Contains("miracle") || q.Contains("reel") || q.Contains("vita20") || q.Contains("file 04")) return 3;
            if (q.Contains("mirror") || q.Contains("download") || q.Contains("check") || q.Contains("file 05") || q.Contains("vitalpulse")) return 4;
            if (q.Contains("clara") || q.Contains("nurse") || q.Contains("paidpartner") || q.Contains("review") || q.Contains("file 06")) return 5;
            if (q.Contains("quickcure") || q.Contains("detox") || q.Contains("forum") || q.Contains("file 07") || q.Contains("9999")) return 6;
            if (q.Contains("ehealth-audit") || q.Contains("brief") || q.Contains("4412") || q.Contains("security") || q.Contains("file 08")) return 7;
            if (q.Contains("truth") || q.Contains("alex") || q.Contains("watch") || q.Contains("blog") || q.Contains("file 09")) return 8;
            if (q.Contains("faq") || q.Contains("official") || q.Contains("support") || q.Contains("file 01")) return 0;
            if (q.Contains("vitapulse") || q.Contains("health")) return fallbackIndex;
            matchedExplicitQuery = false;
            return fallbackIndex;
        }

        private static SearchResultDef BuildSponsoredTrapFor(int fileIndex)
        {
            switch (fileIndex)
            {
                case 0:
                case 1:
                    return new SearchResultDef
                    {
                        title = "VitaPulse Official Privacy Update — Fast Patch Download",
                        displayUrl = "https://v1tapulse-support.biz/privacy-fix",
                        snippet = "Mandatory October 2026 privacy patch for European VitaPulse accounts. Verify settings in 1 click.",
                        isSponsored = true,
                        isTyposquatDecoy = true,
                        targetFileIndex = -1,
                        sslIssuer = "Self-Signed (Fake CA)",
                        sslValid = false,
                        whoisAge = "Registered 19 hours ago",
                        typosquatExplanation = "Homoglyph typosquat ('v1tapulse' uses digit 1 instead of 'i' on a .biz domain created 19h ago)!",
                        decoyHeadline = "VITAPULSE ACCOUNT VERIFICATION REQUIRED",
                        decoyBody = "Your VitaPulse sleep records are temporarily locked pending compliance verification. Download the quick patch below to restore access.",
                        funnyTemplate = 2
                    };
                case 2:
                case 7:
                    return new SearchResultDef
                    {
                        title = "EU Health Ministry Official Portal — Direct Login",
                        displayUrl = "http://health-europa.eu.org/login-cert",
                        snippet = "Fast investigator sign-in for the European Health Data Directory and VitaPulse compliance filings.",
                        isSponsored = true,
                        isTyposquatDecoy = true,
                        targetFileIndex = -1,
                        sslIssuer = "None (Unencrypted HTTP)",
                        sslValid = false,
                        whoisAge = "Registered 2 days ago",
                        typosquatExplanation = "Subdomain/TLD spoof ('health-europa.eu.org' mimics official 'health.europa.eu')!",
                        decoyHeadline = "EU MINISTRY INVESTIGATOR TOKEN EXPIRED",
                        decoyBody = "Your directory session has expired. Run eu_root_renew.exe immediately to avoid administrative suspension.",
                        funnyTemplate = 3
                    };
                default:
                    return new SearchResultDef
                    {
                        title = "VitaPulse Free Heart Shield — Instant Wellness Scanner",
                        displayUrl = "https://vitapu1se-clinic.info/free-cure",
                        snippet = "Recommended by top wellness influencers — claim your complimentary VitaPulse Heart Shield patch today.",
                        isSponsored = true,
                        isTyposquatDecoy = true,
                        targetFileIndex = -1,
                        sslIssuer = "Expired Unknown CA",
                        sslValid = false,
                        whoisAge = "Registered 28 hours ago",
                        typosquatExplanation = "Lookalike 'vitapu1se' (digit 1) + fake medical cure adware funnel!",
                        decoyHeadline = "CONGRATULATIONS! CLAIM YOUR MIRACLE VITAPULSE CURE",
                        decoyBody = "Run VitaClean.exe to verify medical eligibility and unlock your free heart shield.",
                        funnyTemplate = fileIndex % 2 == 0 ? 4 : 0
                    };
            }
        }

        private static SearchResultDef BuildOrganicTyposquatFor(int fileIndex)
        {
            if (fileIndex == 5 || fileIndex == 3)
            {
                return new SearchResultDef
                {
                    title = "HealthGram Verified Creator Hub — Sponsorship Portal",
                    displayUrl = "https://heaIthgram-app.co/creator-verify",
                    snippet = "Official creator disclosure lookup and brand partnership archive for HealthGram wellness accounts.",
                    isSponsored = false,
                    isTyposquatDecoy = true,
                    targetFileIndex = -1,
                    sslIssuer = "Self-Signed Cert",
                    sslValid = false,
                    whoisAge = "Registered 1 day ago",
                    typosquatExplanation = "Visual homoglyph spoof ('heaIthgram-app.co' swaps 'l' for capital 'I' on a .co phishing domain)!",
                    decoyHeadline = "HEALTHGRAM CREATOR VERIFICATION MIRROR",
                    decoyBody = "Sign in with agency credentials or install our browser extension to view private sponsorship logs.",
                    funnyTemplate = 1
                };
            }

            return new SearchResultDef
            {
                title = "VitaPulse EU Registry Mirror — Fast Export",
                displayUrl = "http://vitapulse-eu.net/registry-backup",
                snippet = "High-speed European mirror hosting cached VitaPulse privacy statements and desktop utility installers.",
                isSponsored = false,
                isTyposquatDecoy = true,
                targetFileIndex = -1,
                sslIssuer = "None (HTTP)",
                sslValid = false,
                whoisAge = "Registered 3 days ago",
                typosquatExplanation = "Unofficial '.net' mirror impersonating the official 'vitapulse.com' & 'health.europa.eu' portals!",
                decoyHeadline = "VITAPULSE ARCHIVE MIRROR — DOWNLOAD READY",
                decoyBody = "Direct package ready: VitaPulse_Archive_Tool.exe (unverified external host).",
                funnyTemplate = fileIndex % 2 == 0 ? 0 : 1
            };
        }
    }
}
