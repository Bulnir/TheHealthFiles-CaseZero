using System.Collections.Generic;

namespace HealthFiles.PC
{
    public sealed class PcMailLink
    {
        public string Label;   // shown text (an address)
        public string SiteId;
        public string PageId;
        public PcMailLink(string label, string siteId, string pageId = null) { Label = label; SiteId = siteId; PageId = pageId; }
    }

    public sealed class PcMailAttachment
    {
        public string FileName;
        public string Size;
        public string AppId;   // HealthOS app that opens it (e.g. "photos")
        public PcMailAttachment(string file, string size, string appId) { FileName = file; Size = size; AppId = appId; }
    }

    public sealed class PcMailDef
    {
        public string Id, SenderName, SenderEmail, Subject, Time, Body;
        public bool StartVisible = true;
        public bool IsPhishing;
        public string TrapLabel;
        public readonly List<PcMailLink> Links = new List<PcMailLink>();
        public readonly List<PcMailAttachment> Attachments = new List<PcMailAttachment>();
    }

    public sealed class PcSearchHit
    {
        public string Title, Url, Snippet, SiteId, PageId;
        public bool Sponsored;
        public bool Fake;            // opens the Day 1 fake-site page (funny template)
        public int FunnyTemplate = -1;
        public string FakeTell;
    }

    /// <summary>
    /// what the investigator's PC shows on Days 2-4 (mail, chat, HealthWire Daily, HealthFind).
    /// All in-game text is English, short sentences, no symbol clutter. Change wording here.
    /// </summary>
    public static class PcDayContent
    {
        // ------------------------------------------------------------------ mail

        public static List<PcMailDef> Mails(int day)
        {
            var list = new List<PcMailDef>();
            switch (day)
            {
                case 2:
                    list.Add(Mail("ferretti_day2", "Director Elena Ferretti", "e.ferretti@dhio.europa.eu", "Today: the viral reel", "08:50",
                        "Morning.\n\nGiulia Vale's reel is everywhere. Sofia Romano shared it and she will come by today.\n\n" +
                        "Popular is not the same as proven. Find out who is behind it.\n\nElena"));
                    list.Add(Mail("it_companion", "Marco Belli (IT)", "m.belli@dhio.europa.eu", "VitaPulse Companion installed", "08:52",
                        "Hi,\n\nThe Ministry asked us to put the VitaPulse Companion app on your PC, so you can see what users see. " +
                        "It runs in a sandbox, so it can't touch your files.\n\n" +
                        "Chat with it if you want, but don't give it anything. I'll remove it on Friday.\n\nMarco"));
                    list.Add(Hidden(Mail("sofia_reel", "Sofia Romano", "sofia.romano@mailbox.it", "THE video!!", "09:41",
                        "Here it is! Watch it till the end, it's so moving.\n\nTell me it's real, ok? Everyone loves it!\n\nSofia",
                        new PcMailLink("healthgram.app/@giulia.glows/reel/2m", "healthgram", "reel"))));
                    list.Add(Hidden(Mail("healthgram_comments", "HealthGram", "no-reply@healthgram.app", "2,481 new comments on a reel you viewed", "10:20",
                        "People are talking about \"Doctors Missed It, But VitaPulse Saved My Life!\"\n\n2,481 comments so far.",
                        new PcMailLink("healthgram.app/@giulia.glows/reel/2m/comments", "healthgram", "comments"))));
                    PcMailDef phish2 = Hidden(Mail("phish_healthgram", "HealthGram Security", "security@healthgram-verify.co", "Verify your account within 24 hours", "11:05",
                        "We noticed unusual activity on your account.\n\nVerify your login within 24 hours or your account will be suspended."));
                    phish2.IsPhishing = true; phish2.TrapLabel = "Verify my account";
                    list.Add(phish2);
break;

                case 3:
                    list.Add(Mail("ferretti_day3", "Director Elena Ferretti", "e.ferretti@dhio.europa.eu", "The hospital screenshot", "08:50",
                        "A screenshot says San Rocco Hospital approved VitaPulse. Daniel Conti will call about it.\n\n" +
                        "Start from the official directory, not from links people send you.\n\nElena"));
                    PcMailDef shot = Hidden(Mail("daniel_screenshot", "Daniel Conti", "d.conti@scuola-medora.it", "The screenshot", "09:20",
                        "Here is the screenshot everyone is sharing. My two links are on your printer. I always print.\n\nDaniel"));
                    shot.Attachments.Add(new PcMailAttachment("screenshot.png", "412 KB", "photos"));
                    list.Add(shot);
                    list.Add(Hidden(Mail("daniel_links", "Daniel Conti", "d.conti@scuola-medora.it", "The two links (typed out)", "09:48",
                        "In case my printer was unreadable. Both say San Rocco. Which one is real?\n\nDaniel\n\n" +
                        "<i>(Remember Ferretti's rule: start from the MDHA Official Directory in your bookmarks, then compare the address.)</i>",
                        new PcMailLink("portal.sanrocco-hospital.it", "sanrocco_real", "portal"),
                        new PcMailLink("sanrocco-portal-login.com", "sanrocco_fake", "login"))));
                    PcMailDef phish3 = Hidden(Mail("phish_sanrocco", "San Rocco Patient Portal", "noreply@sanrocco-portal-login.com", "Your session has expired", "10:35",
                        "Your patient portal session has expired.\n\nLog in again now to keep access to your results."));
                    phish3.IsPhishing = true; phish3.TrapLabel = "Log in again";
                    list.Add(phish3);
                    break;

                case 4:
                    list.Add(Mail("ferretti_day4", "Director Elena Ferretti", "e.ferretti@dhio.europa.eu", "Noon", "08:50",
                        "Medora Live goes on air at 12:00.\n\nThe report draft is on your desktop. What we can prove, what we can't, what's still open.\n\nElena"));
                    list.Add(Mail("medoralive_producer", "Giada Russo (Medora Live)", "g.russo@medoralive.it", "We go live at noon", "08:55",
                        "Hello,\n\nWe will read your statement word for word at 12:00. Please send it before then.\n\nGiada"));
                    list.Add(Hidden(Mail("it_companion_remove", "Marco Belli (IT)", "m.belli@dhio.europa.eu", "You can remove the Companion now", "11:20",
                        "The case is closed on our side. Open Defender and remove VitaPulse Companion.\n\nThanks for putting up with it.\n\nMarco")));
                    break;
            }
            return list;
        }

        private static PcMailDef Mail(string id, string sender, string email, string subject, string time, string body, params PcMailLink[] links)
        {
            var m = new PcMailDef { Id = id, SenderName = sender, SenderEmail = email, Subject = subject, Time = time, Body = body };
            if (links != null) m.Links.AddRange(links);
            return m;
        }

        private static PcMailDef Hidden(PcMailDef m) { m.StartVisible = false; return m; }

        // ------------------------------------------------------------------ chat

        public static string[] Chat(int day)
        {
            switch (day)
            {
                case 2:
                    return new[]
                    {
                        "<color=#67E8F9><b>[08:53] Marco (IT):</b></color> The Companion app is on your PC now. Fair warning: it talks a lot.",
                        "<color=#A7F3D0><b>[08:58] Paola (Policy):</b></color> That reel is in my family group chat too. My aunt sent it three times."
                    };
                case 3:
                    return new[]
                    {
                        "<color=#67E8F9><b>[08:52] Marco (IT):</b></color> Network team says someone copied the San Rocco login page. Be careful with links today.",
                        "<color=#A7F3D0><b>[09:01] Paola (Policy):</b></color> My neighbour printed that hospital screenshot and stuck it on the pharmacy door."
                    };
                case 4:
                    return new[]
                    {
                        "<color=#A7F3D0><b>[08:51] Paola (Policy):</b></color> Everyone on Floor 5 is watching the clock today.",
                        "<color=#67E8F9><b>[08:57] Marco (IT):</b></color> The Companion's CPU use just spiked. No idea what it's doing."
                    };
                default:
                    return new string[0];
            }
        }

        // ------------------------------------------------------------------ HealthWire Daily (news tab)

        public static (string ticker, string headline, string body) News(int day)
        {
            switch (day)
            {
                case 2:
                    return ("LIVE  ·  Giulia Vale's reel passes 2 million views  ·  Caffè Aurora reopens today",
                            "A Reel, Two Million Views, Zero Proof",
                            "Influencer Giulia Vale says VitaPulse found a disease her doctors missed. The video spread overnight.\n\n" +
                            "The MDHA reminds viewers that popularity is not evidence.\n\n" +
                            "Caffè Aurora, the café on the ground floor, reopens today after renovation.");
                case 3:
                    return ("LIVE  ·  Screenshot claims San Rocco approved VitaPulse  ·  Hospital: \"We will clarify\"",
                            "Did San Rocco Really Approve VitaPulse?",
                            "A screenshot of the San Rocco Hospital website is being shared across Medora. It says the hospital approved VitaPulse.\n\n" +
                            "The hospital has not confirmed it. A spokesperson said they will clarify later today.");
                case 4:
                    return ("LIVE  ·  MDHA report on VitaPulse today at noon  ·  VitaPulse \"confident\"",
                            "Noon: The MDHA Report",
                            "The Medora Digital Health Authority publishes its findings on VitaPulse at 12:00 on Medora Live.\n\n" +
                            "VitaPulse says it is \"confident and positive\" ahead of the report.");
                default:
                    return (null, null, null);
            }
        }

        // ------------------------------------------------------------------ HealthFind

        public static string SearchPrompt(int day)
        {
            switch (day)
            {
                case 2: return "<b>TODAY:</b>  Giulia Vale's viral reel. Sofia's link is in your Mail.";
                case 3: return "<b>TODAY:</b>  The San Rocco screenshot. Start from the official directory.";
                case 4: return "<b>TODAY:</b>  The Case Zero report goes out at noon.";
                default: return "";
            }
        }

        public static string[] Suggestions(int day)
        {
            switch (day)
            {
                case 2: return new[] { "giulia glows reel", "vitapulse saved my life", "healthgram giulia vale" };
                case 3: return new[] { "san rocco hospital portal", "mdha official directory", "san rocco vitapulse approved" };
                case 4: return new[] { "medora live", "vitapulse report", "clickora media" };
                default: return new string[0];
            }
        }

        public static (string label, string query)[] Trending(int day)
        {
            switch (day)
            {
                case 2: return new[] { ("Giulia Vale's reel passes 2 million views", "giulia glows reel"), ("Caffè Aurora reopens today", "caffe aurora"), ("MDHA: popularity is not evidence", "vitapulse saved my life") };
                case 3: return new[] { ("Screenshot: San Rocco approves VitaPulse?", "san rocco vitapulse approved"), ("How to find an official health portal", "mdha official directory"), ("San Rocco: \"We will clarify\"", "san rocco hospital portal") };
                case 4: return new[] { ("MDHA report today at noon", "vitapulse report"), ("Medora Live schedule", "medora live"), ("Who is Clickora Media?", "clickora media") };
                default: return new (string, string)[0];
            }
        }

        /// <summary>Day 2-4 search results. Real hosted sites open in a tab; fakes open the Day 1 fake-site page.</summary>
        public static List<PcSearchHit> Search(int day, string rawQuery)
        {
            string q = (rawQuery ?? "").Trim().ToLowerInvariant();
            var hits = new List<PcSearchHit>();
            switch (day)
            {
                case 2:
                    hits.Add(new PcSearchHit { Title = "VitaPulse Premium — 50% off with GLOW50", Url = "https://vitapulse-deals.biz/glow50", Snippet = "Giulia's favourite app. Limited offer, today only.", Sponsored = true, Fake = true, FunnyTemplate = 0, FakeTell = "A paid ad with a discount code on a .biz address. Not HealthGram." });
                    hits.Add(new PcSearchHit { Title = "HealthGram — @giulia.glows", Url = "https://healthgram.app/@giulia.glows", Snippet = "Doctors Missed It, But VitaPulse Saved My Life! 2M views.", SiteId = "healthgram", PageId = "reel" });
                    hits.Add(new PcSearchHit { Title = "HealthGram Verified Creator Hub", Url = "https://heaIthgram-app.co/creator", Snippet = "Check creator sponsorships. Sign in with your work account.", Fake = true, FunnyTemplate = 1, FakeTell = "'heaIthgram' uses a capital I instead of an l, on a .co address." });
                    break;
                case 3:
                    hits.Add(new PcSearchHit { Title = "San Rocco Patient Login — Fast Access", Url = "https://sanrocco-portal-login.com", Snippet = "Log in to see your results and hospital news.", Sponsored = true, SiteId = "sanrocco_fake", PageId = "login" });
                    hits.Add(new PcSearchHit { Title = "MDHA Official Directory", Url = "https://directory.mdha.medora.gov", Snippet = "The official list of health offices and hospital portals in Medora.", SiteId = "mdha_directory", PageId = "index" });
                    hits.Add(new PcSearchHit { Title = "San Rocco Hospital — Patient Portal", Url = "https://portal.sanrocco-hospital.it", Snippet = "Appointments, messages, health resources and notices.", SiteId = "sanrocco_real", PageId = "portal" });
                    break;
                case 4:
                    hits.Add(new PcSearchHit { Title = "VitaPulse — Loved by Millions", Url = "https://vitapulse-official-news.biz", Snippet = "Read the REAL story before the report. Approved by experts!", Sponsored = true, Fake = true, FunnyTemplate = 4, FakeTell = "A .biz site pretending to be official news, paid to show up first." });
                    break;
            }
            if (!string.IsNullOrEmpty(q))
            {
                // Put the best match first, keep sponsored results on top like a real search engine.
                hits.Sort((a, b) =>
                {
                    if (a.Sponsored != b.Sponsored) return a.Sponsored ? -1 : 1;
                    return Score(b, q).CompareTo(Score(a, q));
                });
            }
            return hits;
        }

        private static int Score(PcSearchHit h, string q)
        {
            int s = 0;
            foreach (string w in q.Split(' '))
            {
                if (w.Length < 3) continue;
                if ((h.Title ?? "").ToLowerInvariant().Contains(w)) s += 2;
                if ((h.Url ?? "").ToLowerInvariant().Contains(w)) s += 1;
            }
            return s;
        }
    }
}
