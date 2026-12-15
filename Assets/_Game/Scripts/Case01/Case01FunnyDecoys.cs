using UnityEngine;

namespace HealthFiles
{
    /// <summary>
    /// Over-the-top fake websites the player can stumble into from HealthFind. They are funny on purpose,
    /// but every one hides one clear "tell" that teaches what to look for (shown after reporting the site).
    /// </summary>
    public static class Case01FunnyDecoys
    {
        public struct Template
        {
            public string brand, navLinks, category, headline, body, cta, sideTitle, sideBody, footer, tell;
            public Color navColor, heroColor;
        }

        public const int Count = 5;

        public static Template Get(int index)
        {
            switch (Mathf.Abs(index) % Count)
            {
                case 0:
                    return new Template
                    {
                        brand = "★  VitaPuIse Rewards  ★",
                        navLinks = "Prizes    ·    Winners    ·    Claim Now!!",
                        category = "CONGRATULATIONS!!!",
                        headline = "YOU ARE OUR 1,000,000th VISITOR!!",
                        body = "You have been randomly selected* to win a FREE golden heart monitor!\n\n" +
                               "Claim it in the next <b><color=#DC2626>00:59</color></b> or your prize goes to someone else.\n\n" +
                               "<size=12><i>*Selection is random. Every visitor is selected.</i></size>",
                        cta = "CLAIM MY PRIZE (.exe)",
                        sideTitle = "WINNERS TODAY",
                        sideBody = "Maria from Milan  ✓\nMaria from Milan  ✓\nMaria from Milan  ✓\n\n<i>Will YOU be next?</i>",
                        footer = "© 2019 VitalPulse Inc.  ·  Not affilated with VitaPulse  ·  Traffic by CLK Media Network",
                        tell = "The same 'winner' three times, a 2019 copyright, and 'VitaPuIse' spelled with a capital I.",
                        navColor = new Color(0.86f, 0.15f, 0.47f, 1f),
                        heroColor = new Color(1f, 0.95f, 0.55f, 1f)
                    };
                case 1:
                    return new Template
                    {
                        brand = "Dr. Real Doctor's Health Secrets",
                        navLinks = "Secrets    ·    Testimonials    ·    Buy",
                        category = "DOCTORS HATE HIM",
                        headline = "Local man fixes his heart with ONE weird app trick",
                        body = "<i>\"I was skeptic but now my heart is 200% healthy!\"</i>\n— Dr. Reel Doctor, MD <size=12>(Totally A Doctor)</size>\n\n" +
                               "<i>\"5 stars. My cat downloaded it and now she can read.\"</i>\n— Verified Buyer\n\n" +
                               "Get the <b>Pro Heart Fix</b> before Big Pharma takes it down!",
                        cta = "DOWNLOAD HEART FIX",
                        sideTitle = "TRUSTED BY",
                        sideBody = "<b>9,999,999</b> users\n★★★★★  4.99 / 5\n<size=12>(3 reviews)</size>",
                        footer = "Disclaimer: Dr. Reel Doctor is a stage name.  ·  Traffic by CLK Media Network",
                        tell = "'200% healthy', a 'doctor' without a real name, and almost 10 million users but only 3 reviews.",
                        navColor = new Color(0.10f, 0.40f, 0.20f, 1f),
                        heroColor = new Color(0.92f, 0.98f, 0.90f, 1f)
                    };
                case 2:
                    return new Template
                    {
                        brand = "⚠  VitaPulse Security Center  ⚠",
                        navLinks = "Scan    ·    Clean    ·    Panic",
                        category = "YOUR PHONE HAS 47 VIRUSES",
                        headline = "WARNING! Your VitaPulse data is INFECTED!!",
                        body = "Our scan found <b>47 viruses</b>, 12 trojans and 1 very sad battery.\n\n" +
                               "Install <b>VitaClean Turbo</b> in the next 30 seconds to save your sleep data.\n\n" +
                               "<size=12><i>(This website scanned your phone by looking at it.)</i></size>",
                        cta = "INSTALL VITACLEAN TURBO",
                        sideTitle = "SCAN RESULTS",
                        sideBody = "Viruses: 47\nTrojans: 12\nSad batteries: 1\n<b>Scan took: 0.0 seconds</b>",
                        footer = "VitaClean Turbo is not a VitaPulse product. Probably.",
                        tell = "A website can't scan your device, and a 0.0-second scan isn't a scan.",
                        navColor = new Color(0.72f, 0.06f, 0.06f, 1f),
                        heroColor = new Color(1f, 0.90f, 0.88f, 1f)
                    };
                case 3:
                    return new Template
                    {
                        brand = "EU Health Ministry (Official!!)",
                        navLinks = "Log in    ·    Log in again    ·    Help",
                        category = "SESSION EXPIRED",
                        headline = "Please log in with your work password to continue",
                        body = "For your security, please type your password, your mother's maiden name, " +
                               "and the 3 numbers on the back of your bank card.\n\n" +
                               "This is a completely normal thing that official websites ask for.",
                        cta = "LOG IN SAFELY",
                        sideTitle = "OFFICIAL SEALS",
                        sideBody = "✓  100% Official\n✓  Very Secure\n✓  Not a scam",
                        footer = "© health-europa.eu.org  ·  Hosted in a basement",
                        tell = "Real offices never ask for card numbers, and the address isn't health.europa.eu.",
                        navColor = new Color(0.12f, 0.20f, 0.52f, 1f),
                        heroColor = new Color(0.92f, 0.94f, 1f, 1f)
                    };
                default:
                    return new Template
                    {
                        brand = "QuickCure Wellness Shop",
                        navLinks = "Shop    ·    Miracles    ·    Checkout",
                        category = "LIMITED OFFER!!",
                        headline = "Detox Drops cure EVERYTHING in 24 hours*",
                        body = "Colds? Gone. Tiredness? Gone. Bad Wi-Fi? Also gone.\n\n" +
                               "Only <color=#9CA3AF>€99.99</color> <b>€9.99</b> with code <b>MIRACLE90</b>!\n\n" +
                               "<size=12><i>*Everything = some things. 24 hours = eventually.</i></size>",
                        cta = "BUY NOW + FREE GIFT",
                        sideTitle = "AS SEEN ON",
                        sideBody = "A website\nAnother website\nThis website",
                        footer = "Not checked by any health authority. Or anyone.",
                        tell = "A cure for 'everything', a fake discount code, and fine print that takes it all back.",
                        navColor = new Color(0.45f, 0.18f, 0.62f, 1f),
                        heroColor = new Color(0.97f, 0.92f, 1f, 1f)
                    };
            }
        }
    }
}
