using System.Collections.Generic;

namespace HealthFiles.Day4
{
    /// <summary>
    /// Day 4 (Friday, "The Case Zero report"): all fixed content of the final day, in one place.
    /// Source: "Case Zero - Game Screenplay" (scenes 4.1 to 4.7) and "Case Zero - Gameplay Spec" (Day 4 table).
    /// Change wording here, not in the panels.
    /// </summary>
    public static class FinalDayData
    {
        // ------------------------------------------------------------------ board connections (scene 4.3)

        public sealed class Connection
        {
            public string Key;       // "A".."D"
            public string Title;     // "Privacy"
            public string Proves;    // what the connection proves (shown as the prompt)
            public string[] Cards;   // evidence IDs that belong together
            public DhliDomain Domain;
        }

        public static readonly Connection[] Connections =
        {
            new Connection
            {
                Key = "A", Title = "Privacy",
                Proves = "The terms are vague and the app asks for too much.",
                Cards = new[] { "policy_42", "permissions_corrected" },
                Domain = DhliDomain.Privacy
            },
            new Connection
            {
                Key = "B", Title = "Sponsorship",
                Proves = "The \"personal story\" was a paid ad, again.",
                Cards = new[] { "promo_agreement", "archive_warning_2024", "hospital_claim" },
                Domain = DhliDomain.Reliability
            },
            new Connection
            {
                Key = "C", Title = "Clinical claim",
                Proves = "Nobody approved VitaPulse to detect disease.",
                Cards = new[] { "clinical_guidance", "screenshot_altered" },
                Domain = DhliDomain.Navigation
            },
            new Connection
            {
                Key = "D", Title = "Who profits",
                Proves = "Clickora earns from the panic and from the hype.",
                Cards = new[] { "affiliate_link", "search_ads", "forward_chain" },
                Domain = DhliDomain.Reliability
            }
        };

        /// <summary>Cards that are on the board but belong to no connection (they make the puzzle a real choice).</summary>
        public static readonly string[] DistractorCards =
        {
            "blog_unverified", "fake_engagement", "letter_alex", "portal_verified"
        };

        /// <summary>Board layout: 4 x 4 grid, read left to right, top to bottom. Groups are mixed on purpose.</summary>
        public static readonly string[] BoardLayout =
        {
            "policy_42",          "search_ads",            "clinical_guidance",   "fake_engagement",
            "promo_agreement",    "letter_alex",           "forward_chain",       "permissions_corrected",
            "screenshot_altered", "archive_warning_2024",  "blog_unverified",     "affiliate_link",
            "portal_verified",    "hospital_claim",        null,                  null
        };

        /// <summary>One line per card: what the card shows. Used on the card and in the "snap back" reason.</summary>
        public static readonly Dictionary<string, string> CardShows = new Dictionary<string, string>
        {
            { "policy_42",             "Section 4.2: data \"may be shared with third-party partners\". No names." },
            { "permissions_corrected", "\"Allow All\" gave the diary app contacts, precise location and the microphone." },
            { "promo_agreement",       "Giulia's \"personal story\" was paid: agreement signed by Clickora Media for VitaPulse." },
            { "archive_warning_2024",  "2024: the MDHA warned Giulia Vale for hidden paid posts. Agency: Clickora Media." },
            { "hospital_claim",        "Giulia's reel flashes a \"San Rocco Hospital - ENDORSED\" badge for two frames." },
            { "clinical_guidance",     "San Rocco's own guidance: no approval, no proven clinical performance." },
            { "screenshot_altered",    "The \"APPROVED\" screenshot: date removed, claim added, footer cropped." },
            { "affiliate_link",        "The scary blog earns from NovaSleep code SAFE20. Affiliate programme: Clickora." },
            { "search_ads",            "Luca's top results were paid: Premium Heart Check and NovaSleep SAFE20 (Clickora)." },
            { "forward_chain",         "Marta's forward began at \"VP Ambassador #114\", a Clickora Media programme." },
            { "blog_unverified",       "The blog has no author and no sources: stamped Unverified." },
            { "fake_engagement",       "A third of the comments under the reel are bots." },
            { "letter_alex",           "Alex's handwritten letter: his two sources, and his anger." },
            { "portal_verified",       "The real San Rocco portal, found through the official directory." }
        };

        /// <summary>The cards whose "Clickora" the camera pushes in on when connection D clicks into place.</summary>
        public static readonly string[] ClickoraCards = { "affiliate_link", "search_ads", "forward_chain" };

        public static Connection ConnectionOf(string evidenceId)
        {
            foreach (Connection c in Connections)
            {
                foreach (string id in c.Cards)
                {
                    if (id == evidenceId) return c;
                }
            }
            return null;
        }

        public static string Shows(string evidenceId)
        {
            return evidenceId != null && CardShows.TryGetValue(evidenceId, out string s) ? s : "";
        }

        // ------------------------------------------------------------------ statement sort (scene 4.4)

        public enum Pile
        {
            None = -1,
            VerifiedFact = 0,
            UnsupportedClaim = 1,
            StillOpen = 2
        }

        public static readonly string[] PileNames = { "Verified fact", "Unsupported claim", "Still open" };

        public sealed class Statement
        {
            public string Text;
            public Pile Correct;
            public string Why;        // shown after the report is checked
            public string HintCards;  // shown to Guided players while sorting
            public bool PanicIfVerified;   // filing it as a fact makes the report read like panic
            public bool AdvertIfVerified;  // filing it as a fact makes the report read like an advert
        }

        public static readonly Statement[] Statements =
        {
            new Statement
            {
                Text = "VitaPulse sells all users' medical records.",
                Correct = Pile.UnsupportedClaim,
                Why = "Section 4.2 says \"may share with partners\", not \"sells records\". Sharing is not selling (Rule #6).",
                HintCards = "Section 4.2, the anonymous blog",
                PanicIfVerified = true
            },
            new Statement
            {
                Text = "Section 4.2 does not name the third-party partners.",
                Correct = Pile.VerifiedFact,
                Why = "Read the clause: it never says who the partners are.",
                HintCards = "Section 4.2"
            },
            new Statement
            {
                Text = "Who the third-party partners are.",
                Correct = Pile.StillOpen,
                Why = "Nothing on the board names them. The MDHA must ask VitaPulse.",
                HintCards = "Section 4.2"
            },
            new Statement
            {
                Text = "Giulia's video was a paid promotion.",
                Correct = Pile.VerifiedFact,
                Why = "The promotional agreement and the hidden #ad in comment 214 prove it.",
                HintCards = "Promotional agreement, 2024 warning letter"
            },
            new Statement
            {
                Text = "San Rocco Hospital endorsed VitaPulse.",
                Correct = Pile.UnsupportedClaim,
                Why = "The badge flashes inside a paid ad; the hospital's own guidance gives no endorsement.",
                HintCards = "Hospital badge, clinical guidance",
                AdvertIfVerified = true
            },
            new Statement
            {
                Text = "VitaPulse is approved to detect disease.",
                Correct = Pile.UnsupportedClaim,
                Why = "It is registered as a wellness app, not a medical device. No approval exists.",
                HintCards = "Clinical guidance, altered screenshot",
                AdvertIfVerified = true
            },
            new Statement
            {
                Text = "The approval screenshot was altered.",
                Correct = Pile.VerifiedFact,
                Why = "Three changes found: date removed, \"APPROVED\" added, footer cropped off.",
                HintCards = "Altered screenshot"
            },
            new Statement
            {
                Text = "Who wrote the anonymous blog.",
                Correct = Pile.StillOpen,
                Why = "We proved the blog earns from SAFE20, not who wrote it. The report must say so.",
                HintCards = "Blog, NovaSleep banner"
            }
        };

        // ------------------------------------------------------------------ Vito's last pitch (scene 4.5)

        public sealed class VitoRound
        {
            public string Claim;
            public string Correct;
            public string Objection;      // what the investigator says when right
            public string NearMissId;     // a card that is related but not the answer
            public string NearMissReply;  // Vito's reply to the near miss
            public string Reaction;       // Vito after the objection
        }

        public const string VitoIntro =
            "Before you publish anything, friend: VitaPulse is loved by millions, approved by experts, and totally private! " +
            "Let's keep it positive!";

        public const string VitoOutro = "...I'm going to need a new script. And a new agency.";

        public static readonly VitoRound[] VitoRounds =
        {
            new VitoRound
            {
                Claim = "Loved by millions! Millions of happy users can't be wrong!",
                Correct = "fake_engagement",
                Objection = "OBJECTION! A third of those comments are bots. Views can be bought.",
                Reaction = "Bots? Those are... very enthusiastic fans! Robots can love apps too!",
                NearMissId = "promo_agreement",
                NearMissReply = "Paid, schmaid! I said MILLIONS love us. Count them, friend! (He is talking about the numbers. What do the numbers really show?)"
            },
            new VitoRound
            {
                Claim = "Approved by experts! Doctors totally recommend us! Clinically!",
                Correct = "clinical_guidance",
                Objection = "OBJECTION! The hospital's own guidance: no approval, no proven clinical performance.",
                Reaction = "Experts said... nothing? That's not in my script. Next slide!",
                NearMissId = "screenshot_altered",
                NearMissReply = "Okay, one picture was a little... edited. But the EXPERTS still love us! (A fake picture is not the experts' answer. What did the hospital itself write?)"
            },
            new VitoRound
            {
                Claim = "Totally private! Your data never leaves VitaPulse. Pinky promise!",
                Correct = "policy_42",
                Objection = "OBJECTION! Your own Section 4.2: data \"may be shared with third-party partners\". You never say who.",
                Reaction = "Partners are... friends! Friends we don't name! Totally normal!",
                NearMissId = "permissions_corrected",
                NearMissReply = "Sofia CHOSE Allow All! That's on her! (That shows what she allowed. What do VitaPulse's own terms say?)"
            }
        };

        // ------------------------------------------------------------------ calls and endings

        public const string BriefingQuote =
            "\"Medora Live goes on air at noon. They want our statement. Not a feeling, not a headline. " +
            "What we can prove, what we can't, and what's still open.\n\n" +
            "Four days of work are on that board. Make it say something.\n\n" +
            "No new case today. Link the evidence, sort the report, and don't let anyone with a cheerful voice write it for you. " +
            "Publish before noon.\"";

        // Scene 4.1, word for word from the screenplay.
        public const string BriefingLine1 =
            "Medora Live goes on air at noon. They want our statement. Not a feeling, not a headline. " +
            "What we can prove, what we can't, and what's still open.";
        public const string BriefingLine2 = "Four days of work are on that board. Make it say something.";

        // Scene 4.3, FERRETTI (from the doorway).
        public const string FerrettiDoorway = "The same agency on both sides of the story. That's why it never calmed down.";

        // FADE OUT. CREDITS. (Add the team's names under each work package before the final build.)
        public const string Credits =
            "<size=40><b>THE HEALTH FILES</b></size>\n<size=26>CASE ZERO</size>\n\n\n" +
            "<i>\"Don't believe anything yet.\"</i>\n\n\n" +
            "<b>A game by</b>\nGroup 12\nPoliMi  ·  eHealth Methods & Applications  ·  2026/27\n\n\n" +
            "<b>WP1  ·  Personas and dialogue</b>\nPersona lines generated offline with an LLM\nand reviewed by the team\n\n" +
            "<b>WP2  ·  The 3D office</b>\nRoom 504, Meeting Room 505, the corridor\n\n" +
            "<b>WP3  ·  Systems, Day 0 and Day 1</b>\nDirector Ferretti, Alex Moretti, the audit desk\n\n" +
            "<b>WP4  ·  Day 2</b>\nSofia Romano, Vito, Caffè Aurora\n\n" +
            "<b>Day 3</b>\nDaniel Conti, Marta Bianchi\n\n" +
            "<b>Day 4  ·  The Case Zero report</b>\nThe board, the report, Vito's last pitch, Medora Live\n\n\n" +
            "<b>Starring</b>\nDirector Elena Ferretti\nAlex Moretti  ·  Sofia Romano  ·  Daniel Conti\nLuca Ferri  ·  Marta Bianchi\n" +
            "and Vito, in a tiny tie\n\n\n" +
            "Medora, its people, VitaPulse, NovaSleep and Clickora Media are fictional.\n\n\n\n" +
            "<size=30><b>CASE ZERO  ·  CLOSED</b></size>\n\nCase One arrives Monday.";

        public const string FerrettiClickora =
            "(From the doorway, coffee in hand)\n\nThe same agency on both sides of the story. That's why it never calmed down.\n\n" +
            "Now write it down. The meeting room screen is yours: eight statements, three piles. What we can prove, what we can't, what's still open.";

        public const string FerrettiClosing =
            "Case Zero is done. Case One arrives Monday.\n\nGo home, Investigator. And don't believe anything yet.";
    }
}
