using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles
{
    /// <summary>
    /// Interactive 1080p agency apps inside HealthOS 26.2:
    /// - DHIO Mail (official Director memos + IT alerts + live Phishing traps)
    /// - DHIO Chat (#floor5-analysts & #it-emergency with Marco's verified Defender Module tickets & SHA hashes!)
    /// - Case Files Explorer, Policy v4.2 PDF, Auto-Updating CaseNotes.txt, and Recycle Bin lore
    /// </summary>
    public class Case01DesktopApps : MonoBehaviour
    {
        public static Case01DesktopApps Instance { get; private set; }

        [Serializable]
        private class EmailEntry
        {
            public string id;
            public string senderName;
            public string senderEmail;
            public string subject;
            public string timeLabel;
            public string body;
            public bool isPhishing;
            public string trapButtonLabel;
            public bool read;
            public bool resolved;
            public bool reportedPhishing;
            public bool fellForTrap;
        }

        private readonly List<EmailEntry> allInbox = new List<EmailEntry>();
        private readonly List<EmailEntry> visibleInbox = new List<EmailEntry>();
        private int selectedMailIndex = 0;

        private readonly List<string> chatFeed = new List<string>();
        private int chatStage = 0;
        private readonly List<string> autoNotes = new List<string>
        {
            "INVESTIGATOR LOG — DHIO CYBER-LITERACY DESK (GRADE III)",
            "----------------------------------------------------------------",
            "• Agency Mandate: Verify viral VitaPulse claims (Source · Evidence · Context).",
            "• Note: Check IT Chat for official Defender Module Ticket #s & SHA hashes before installing pop-up updates!"
        };

        private Font uiFont;
        private Font monoFont;
        private Sprite roundedSprite;

        // Mail UI
        private Transform mailListParent;
        private Text mailHeaderText;
        private Text mailBodyText;
        private Text mailStatusText;
        private Button mailTrapBtn;
        private Button mailReportBtn;

        // Chat UI
        private Text chatFeedText;
        private ScrollRect chatScrollRect;
        private Button chatReplyABtn;
        private Button chatReplyBBtn;
        private Text chatStatusText;
        private bool chatUnread;
        private bool usedReplyA;
        private bool usedReplyB;

        // Notes & Recycle Bin
        private Text notesText;
        private ScrollRect notesScrollRect;
        private Text recycleText;
        private Button emptyRecycleBtn;
        private bool recycleEmptied;

        public int UnreadMailCount
        {
            get
            {
                int c = 0;
                foreach (var e in visibleInbox) if (!e.read) c++;
                return c;
            }
        }

        public int UnreadChatCount => chatUnread ? 1 : 0;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            SeedInitialContent();
        }

        private void SeedInitialContent()
        {
            allInbox.Clear();
            visibleInbox.Clear();

            allInbox.Add(new EmailEntry
            {
                id = "ferretti_day1",
                senderName = "Director Elena Ferretti",
                senderEmail = "e.ferretti@dhio.europa.eu",
                subject = "Day 1 Expectations — Zero Delays on VitaPulse",
                timeLabel = "08:45",
                body =
                    "Investigator,\n\n" +
                    "You were hired as a Grade III Cyber-Literacy Specialist because you supposedly handle pressure well. " +
                    "Audit all 9 incoming VitaPulse cases via HealthFind before 17:00.\n\n" +
                    "Yes, the Sandbox browser is noisy—I froze IT's firewall upgrade this quarter so Floor 5 executive renovations stay on budget. " +
                    "Watch for lookalike domains in search results and do not embarrass my division.\n\n" +
                    "— Dir. Elena Ferretti, DHIO Milan"
            });

            allInbox.Add(new EmailEntry
            {
                id = "marco_it_warn",
                senderName = "Marco Belli (IT Security)",
                senderEmail = "m.belli@dhio.europa.eu",
                subject = "RE: Why HealthOS Defender is on Legacy Mode",
                timeLabel = "08:55",
                body =
                    "Hey,\n\n" +
                    "Between us: Director Ferretti cut 60% of our firewall budget AND clicked a 'Free Milan Spa & Detox Voucher' ad yesterday on the executive VLAN.\n\n" +
                    "I'll push 3 signed Defender defense modules (Ad-Shield, WHOIS Auto-Lens, CertGuard SSL) to your desktop during the shift. " +
                    "Check DHIO Chat for the EXACT Ticket # and SHA hash so you don't install a spoofed update!\n\n" +
                    "Also: if a Wave 3 C2 trojan locks Defender over the network, step out [Esc] and unplug the RJ-45 Ethernet cable on the PC Tower!\n\n" +
                    "— Marco"
            });

            allInbox.Add(new EmailEntry
            {
                id = "phish_cert",
                senderName = "DHIO IT Urgent Desk",
                senderEmail = "it-urgent@dhio-sec-check.biz",
                subject = "MANDATORY: Root Certificate Patch Required (Error 409)",
                timeLabel = "09:35",
                body =
                    "ATTENTION AGENCY STAFF:\n\n" +
                    "Your workstation certificate is expired. Unpatched investigators will receive automatic shift citations.\n\n" +
                    "Click 'Install Root Patch' below immediately to apply dhio_cert_patch.exe.",
                isPhishing = true,
                trapButtonLabel = "Install Root Patch (.exe)"
            });

            allInbox.Add(new EmailEntry
            {
                id = "ferretti_rule3",
                senderName = "Director Elena Ferretti",
                senderEmail = "e.ferretti@dhio.europa.eu",
                subject = "DIRECTIVE #44-B: Rules #3 & #4 (Ads, SSL & Typosquats)",
                timeLabel = "11:40",
                body =
                    "Effective immediately for Wave 2:\n\n" +
                    "1. Hidden promo codes (VITA20) or unproven miracle cures = MISLEADING AD. Transparent '#PaidPartner' reviews are ALLOWED.\n" +
                    "2. Always click the URL Padlock to inspect TLS/SSL certificates—self-signed or mismatched domains = UNVERIFIED.\n\n" +
                    "— E. Ferretti"
            });

            allInbox.Add(new EmailEntry
            {
                id = "phish_payroll",
                senderName = "EU Civil Service Payroll",
                senderEmail = "payroll-alert@dhio-benefits.ru",
                subject = "Action Required: €280 Overtime Allowance Failed",
                timeLabel = "13:15",
                body =
                    "Dear Investigator,\n\n" +
                    "A banking mismatch blocked your €280 digital health hazard allowance.\n" +
                    "Verify your DHIO credentials within 10 minutes or forfeit this cycle's payment.",
                isPhishing = true,
                trapButtonLabel = "Verify DHIO Login Now"
            });

            allInbox.Add(new EmailEntry
            {
                id = "healthwire_viral",
                senderName = "HealthWire Desk",
                senderEmail = "alerts@healthwire.europa.eu",
                subject = "ALERT: 'TruthHealthWatch' Blog Surges Past 150K Shares",
                timeLabel = "14:50",
                body =
                    "Citizen Alert:\n\n" +
                    "An anonymous blog (truth-health-watch.blog) alleging VitaPulse sells all medical records is trending across Europe. " +
                    "Verify Clinical Trial IDs (Rule #5) and Sec. 4.2 vs. record sales (Rule #6) immediately."
            });

            visibleInbox.Add(allInbox[0]);
            visibleInbox.Add(allInbox[1]);

            chatFeed.Add("<color=#67E8F9><b>[08:50] Marco (IT):</b></color> Morning! Pushing signed Defender module #1 soon: <b>Ad-Shield v2.4</b> | Domain: <b>updates.dhio.europa.eu</b> | Ticket: <b>#IT-409</b> | SHA: <b>7F9A</b>. Reject any lookalike domain/SHA!");
            chatFeed.Add("<color=#A7F3D0><b>[08:54] Giulia (Policy):</b></color> Watch out on HealthFind search results too—sponsored typosquat clones like <i>v1tapulse</i> are everywhere today.");
            chatUnread = true;
        }

        public void BuildAllApps(
            Transform mailParent,
            Transform chatParent,
            Transform filesParent,
            Transform policyParent,
            Transform notesParent,
            Transform recycleParent,
            Font ui, Font mono, Sprite rounded)
        {
            uiFont = ui;
            monoFont = mono;
            roundedSprite = rounded;

            BuildMailApp(mailParent);
            BuildChatApp(chatParent);
            BuildFilesApp(filesParent);
            BuildPolicyApp(policyParent);
            BuildNotesApp(notesParent);
            BuildRecycleApp(recycleParent);

            RefreshMailUI();
            RefreshChatUI();
            RefreshNotesUI();
            RefreshRecycleUI();
        }

        public void ResetForNewShift()
        {
            chatFeed.Clear();
            chatStage = 0;
            selectedMailIndex = 0;
            usedReplyA = false;
            usedReplyB = false;
            recycleEmptied = false;
            autoNotes.Clear();
            autoNotes.Add("INVESTIGATOR LOG — DHIO CYBER-LITERACY DESK (GRADE III)");
            autoNotes.Add("----------------------------------------------------------------");
            autoNotes.Add("• Agency Mandate: Verify viral VitaPulse claims (Source · Evidence · Context).");
            autoNotes.Add("• Note: Check IT Chat for official Defender Module Ticket #s & SHA hashes before installing pop-up updates!");
            SeedInitialContent();
            if (chatReplyABtn != null) chatReplyABtn.interactable = true;
            if (chatReplyBBtn != null) chatReplyBBtn.interactable = true;
            RefreshMailUI();
            RefreshChatUI();
            RefreshNotesUI();
            RefreshRecycleUI();
            Case01DesktopOS.Instance?.RefreshSystemTrayAndBadges();
        }

        public void OnAppOpened(string appId)
        {
            if (appId == "mail")
            {
                if (selectedMailIndex >= 0 && selectedMailIndex < visibleInbox.Count)
                    visibleInbox[selectedMailIndex].read = true;
                RefreshMailUI();
            }
            else if (appId == "chat")
            {
                chatUnread = false;
                RefreshChatUI();
            }
            else if (appId == "notes") RefreshNotesUI();
            else if (appId == "recycle") RefreshRecycleUI();
            Case01DesktopOS.Instance?.RefreshSystemTrayAndBadges();
        }

        public void OnShiftBeat(int fileIndex, int wave)
        {
            if (fileIndex == 1) UnlockMailById("phish_cert", "NEW MAIL: Urgent IT Patch?", true);
            if (wave == 2 && fileIndex == 3)
            {
                UnlockMailById("ferretti_rule3", "MEMO: Dir. Ferretti — Rules #3 & #4", false);
                PushChatMessage("<color=#67E8F9><b>[11:42] Marco (IT):</b></color> Module #2 approved: <b>WHOIS Auto-Lens v1.2</b> | <b>updates.dhio.europa.eu</b> | Ticket: <b>#IT-512</b> | SHA: <b>3C8E</b>!", 1);
            }
            if (fileIndex == 4)
            {
                UnlockMailById("phish_payroll", "NEW MAIL: €280 Allowance Alert", true);
                PushChatMessage("<color=#FCA5A5><b>[13:18] Marco (IT):</b></color> Spoofed .ru payroll mail hit Floor 5! Also ignore fake update pop-ups with mismatched SHA hashes.", 2);
            }
            if (wave == 3 && fileIndex == 6)
            {
                UnlockMailById("healthwire_viral", "ALERT: Alex's Blog Trending!", false);
                PushChatMessage("<color=#67E8F9><b>[14:52] Marco (IT):</b></color> Final module: <b>CertGuard SSL v3.0</b> | <b>updates.dhio.europa.eu</b> | Ticket: <b>#IT-601</b> | SHA: <b>9B2D</b>. Also check your PC Tower backplate—sensors flagged an unknown USB HID device & C2 traffic!", 3);
            }
        }

        public void PushCustomChatLine(string line)
        {
            chatFeed.Add(line);
            chatUnread = true;
            RefreshChatUI();
            Case01DesktopOS.Instance?.RefreshSystemTrayAndBadges();
        }

        private void UnlockMailById(string id, string toastTitle, bool showToast)
        {
            EmailEntry found = allInbox.Find(e => e.id == id);
            if (found == null || visibleInbox.Contains(found)) return;
            visibleInbox.Insert(0, found);
            selectedMailIndex = 0;
            RefreshMailUI();
            Case01DesktopOS.Instance?.RefreshSystemTrayAndBadges();

            if (showToast && Case01DesktopOS.Instance != null && Case01DesktopOS.Instance.IsOpen)
            {
                Case01AudioSynth.Instance?.PlayPopupSpawn();
                Case01DesktopOS.Instance.ShowOSToast(toastTitle, $"From: {found.senderEmail}", false, () =>
                {
                    Case01DesktopOS.Instance.OpenApp("mail");
                });
            }
        }

        private void PushChatMessage(string line, int newStage)
        {
            if (chatStage >= newStage) return;
            chatStage = newStage;
            chatFeed.Add(line);
            chatUnread = true;
            RefreshChatUI();
            Case01DesktopOS.Instance?.RefreshSystemTrayAndBadges();
        }

        public void AppendCaseNote(string note)
        {
            string stamp = Case01ShiftManager.Instance != null ? Case01ShiftManager.Instance.ShiftClockFormatted : "09:00";
            autoNotes.Add($"[{stamp}] {note}");
            RefreshNotesUI();
        }

        // ================= MAIL APP =================
        private void BuildMailApp(Transform parent)
        {
            RectTransform root = MakePanel(parent, "MailRoot", Case01Palette.GlassDark, false, false);
            SetFill(root, 0f, 0f);
            HorizontalLayoutGroup hLay = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            hLay.padding = new RectOffset(14, 14, 14, 14); hLay.spacing = 16;
            hLay.childControlWidth = true; hLay.childForceExpandWidth = false;
            hLay.childControlHeight = true; hLay.childForceExpandHeight = true;

            RectTransform leftList = MakePanel(root, "MailListCol", Case01Palette.GlassPanel, false, true);
            LayoutElement leftLe = leftList.gameObject.AddComponent<LayoutElement>();
            leftLe.minWidth = 440f; leftLe.preferredWidth = 460f; leftLe.flexibleWidth = 0f;
            Outline lOl = leftList.gameObject.AddComponent<Outline>();
            lOl.effectColor = Case01Palette.GlassBorder; lOl.effectDistance = new Vector2(1.5f, -1.5f);
            VerticalLayoutGroup lLay = leftList.gameObject.AddComponent<VerticalLayoutGroup>();
            lLay.padding = new RectOffset(16, 16, 16, 16); lLay.spacing = 10;
            lLay.childControlWidth = true; lLay.childForceExpandWidth = true;
            lLay.childControlHeight = true; lLay.childForceExpandHeight = false;

            Text hdr = MakeText(leftList, "Hdr", "INBOX  —  VERIFY @dhio.europa.eu SENDER DOMAINS", Case01Palette.FontCaption, Case01Palette.HighlightGold, TextAnchor.MiddleLeft, true);
            LayoutElement hdrLe = hdr.gameObject.AddComponent<LayoutElement>();
            hdrLe.preferredHeight = 28f; hdrLe.minHeight = 26f; hdrLe.flexibleHeight = 0f;

            RectTransform listContent = MakeScrollArea(leftList, "MailListScroll", new Color(0f, 0f, 0f, 0f), false, out _);
            VerticalLayoutGroup ibLay = listContent.gameObject.AddComponent<VerticalLayoutGroup>();
            ibLay.spacing = 10; ibLay.padding = new RectOffset(2, 6, 2, 10);
            ibLay.childControlWidth = true; ibLay.childForceExpandWidth = true;
            ibLay.childControlHeight = true; ibLay.childForceExpandHeight = false;
            mailListParent = listContent;

            RectTransform rightPane = MakePanel(root, "MailBodyPane", Case01Palette.WebWhite, false, true);
            LayoutElement rpLe = rightPane.gameObject.AddComponent<LayoutElement>();
            rpLe.minWidth = 0f; rpLe.preferredWidth = 0f; rpLe.flexibleWidth = 1f;
            VerticalLayoutGroup rLay = rightPane.gameObject.AddComponent<VerticalLayoutGroup>();
            rLay.padding = new RectOffset(32, 32, 24, 22); rLay.spacing = 12;
            rLay.childControlWidth = true; rLay.childForceExpandWidth = true;
            rLay.childControlHeight = true; rLay.childForceExpandHeight = false;

            mailHeaderText = MakeText(rightPane, "MailHdr", "", Case01Palette.FontField, Case01Palette.WebInk, TextAnchor.UpperLeft, true);
            LayoutElement mhLe = mailHeaderText.gameObject.AddComponent<LayoutElement>();
            mhLe.preferredHeight = 84f; mhLe.minHeight = 74f; mhLe.flexibleHeight = 0f;

            RectTransform div = MakePanel(rightPane, "Div", Case01Palette.WebBorder, false, false);
            LayoutElement divLe = div.gameObject.AddComponent<LayoutElement>();
            divLe.preferredHeight = 2f; divLe.minHeight = 2f; divLe.flexibleHeight = 0f;

            RectTransform bodyContent = MakeScrollArea(rightPane, "MailBodyScroll", new Color(0f, 0f, 0f, 0f), false, out _);
            VerticalLayoutGroup bodyVLay = bodyContent.gameObject.AddComponent<VerticalLayoutGroup>();
            bodyVLay.padding = new RectOffset(0, 8, 4, 8);
            bodyVLay.childControlWidth = true; bodyVLay.childForceExpandWidth = true;
            bodyVLay.childControlHeight = true; bodyVLay.childForceExpandHeight = false;
            mailBodyText = MakeText(bodyContent, "MailBody", "", Case01Palette.FontField, Case01Palette.WebInk, TextAnchor.UpperLeft, false);

            mailStatusText = MakeText(rightPane, "MailStatus", "", Case01Palette.FontBody, Case01Palette.VerifiedPine, TextAnchor.MiddleLeft, true);
            LayoutElement msLe = mailStatusText.gameObject.AddComponent<LayoutElement>();
            msLe.preferredHeight = 32f; msLe.minHeight = 28f; msLe.flexibleHeight = 0f;

            GameObject actRow = new GameObject("MailActions");
            actRow.transform.SetParent(rightPane, false);
            actRow.AddComponent<RectTransform>();
            LayoutElement arLe = actRow.AddComponent<LayoutElement>();
            arLe.preferredHeight = 54f; arLe.minHeight = 48f; arLe.flexibleHeight = 0f;
            HorizontalLayoutGroup aLay = actRow.AddComponent<HorizontalLayoutGroup>();
            aLay.spacing = 16; aLay.childControlWidth = true; aLay.childForceExpandWidth = true; aLay.childControlHeight = true; aLay.childForceExpandHeight = true;

            mailTrapBtn = MakeButton(actRow.transform, "TrapBtn", "Action", Case01Palette.VerifiedPine, Color.white, Case01Palette.FontBody, OnMailActionClicked);
            mailReportBtn = MakeButton(actRow.transform, "ReportBtn", "Report Phishing Domain", Case01Palette.AlertCrimson, Color.white, Case01Palette.FontBody, OnMailReportPhishingClicked);
        }

        private void RefreshMailUI()
        {
            if (mailListParent == null) return;
            for (int i = mailListParent.childCount - 1; i >= 0; i--) Destroy(mailListParent.GetChild(i).gameObject);

            for (int i = 0; i < visibleInbox.Count; i++)
            {
                int idx = i;
                EmailEntry e = visibleInbox[i];
                bool sel = i == selectedMailIndex;
                string dot = e.read ? "" : "<color=#EF4444>● </color>";
                string badge = e.reportedPhishing ? " <color=#6EE7B7>[REPORTED]</color>" : (e.fellForTrap ? " <color=#FCA5A5>[COMPROMISED]</color>" : "");
                string lbl = $"{dot}<b>{e.senderName}</b>  <color=#94A3B8>({e.timeLabel})</color>{badge}\n<color=#CBD5E1>{e.subject}</color>";
                Color bg = sel ? new Color(0.18f, 0.28f, 0.42f, 1f) : Case01Palette.GlassDark;
                Button b = MakeButton(mailListParent, $"Mail_{i}", lbl, bg, Color.white, 15, () =>
                {
                    selectedMailIndex = idx;
                    visibleInbox[idx].read = true;
                    SoundManager.Instance?.Play("ui_click", 0.4f);
                    RefreshMailUI();
                    Case01DesktopOS.Instance?.RefreshSystemTrayAndBadges();
                });
                LayoutElement bLe = b.gameObject.AddComponent<LayoutElement>();
                bLe.minHeight = 84f; bLe.preferredHeight = 86f; bLe.flexibleHeight = 0f;
                b.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;
            }

            if (selectedMailIndex >= 0 && selectedMailIndex < visibleInbox.Count)
            {
                EmailEntry cur = visibleInbox[selectedMailIndex];
                // Keep sender email neutral slate until investigated so phishing isn't spoiled by bright red text!
                string domainCol = cur.resolved
                    ? (cur.isPhishing ? "#B82028" : "#1B6B4D")
                    : "#334155";
                mailHeaderText.text =
                    $"<b>{cur.subject}</b>\n" +
                    $"<color=#64748B>From:</color> {cur.senderName}  <color={domainCol}>({cur.senderEmail})</color>   •   {cur.timeLabel}";
                mailBodyText.text = cur.body;

                bool showPhishBtns = cur.isPhishing && !cur.resolved;
                mailTrapBtn.gameObject.SetActive(showPhishBtns);
                if (showPhishBtns) mailTrapBtn.GetComponentInChildren<Text>().text = cur.trapButtonLabel;
                mailReportBtn.gameObject.SetActive(!cur.resolved);

                if (cur.fellForTrap)
                {
                    mailStatusText.color = Case01Palette.AlertCrimson;
                    mailStatusText.text = "⚠ COMPROMISED: You executed this spoofed payload! Purge the breach in Defender.";
                }
                else if (cur.reportedPhishing)
                {
                    mailStatusText.color = Case01Palette.VerifiedPine;
                    mailStatusText.text = "✓ Phishing domain reported and quarantined (+5 Privacy DHLI).";
                }
                else
                {
                    mailStatusText.color = Case01Palette.VerifiedPine;
                    mailStatusText.text = "";
                }
            }
        }

        private void OnMailActionClicked()
        {
            if (selectedMailIndex < 0 || selectedMailIndex >= visibleInbox.Count) return;
            EmailEntry cur = visibleInbox[selectedMailIndex];
            if (cur.isPhishing && !cur.resolved)
            {
                cur.resolved = true;
                cur.fellForTrap = true;
                RefreshMailUI();
                Case01ThreatController.Instance?.TriggerInfection($"Opened spoofed email payload from {cur.senderEmail}!");
            }
        }

        private void OnMailReportPhishingClicked()
        {
            if (selectedMailIndex < 0 || selectedMailIndex >= visibleInbox.Count) return;
            EmailEntry cur = visibleInbox[selectedMailIndex];
            if (cur.resolved) return;

            if (cur.isPhishing)
            {
                cur.resolved = true;
                cur.reportedPhishing = true;
                Case01AudioSynth.Instance?.PlayDiscrepancyMatch();
                PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Privacy, 5);
                Case01BreachMinigame.Instance?.AddThreatLog($"Reported phishing domain: {cur.senderEmail} (+5 Privacy DHLI).");
                AppendCaseNote($"PHISHING BLOCKED: Reported spoofed domain {cur.senderEmail}.");
                RefreshMailUI();
            }
            else
            {
                SoundManager.Instance?.Play("wrong_buzz", 0.55f);
                mailStatusText.color = Case01Palette.AlertCrimson;
                mailStatusText.text = $"Wait—{cur.senderEmail} is a verified official agency address!";
            }
        }

        // ================= DHIO CHAT APP =================
        private void BuildChatApp(Transform parent)
        {
            RectTransform root = MakePanel(parent, "ChatRoot", Case01Palette.GlassDark, false, false);
            SetFill(root, 0f, 0f);
            VerticalLayoutGroup vLay = root.gameObject.AddComponent<VerticalLayoutGroup>();
            vLay.padding = new RectOffset(28, 28, 20, 20); vLay.spacing = 12;
            vLay.childControlWidth = true; vLay.childForceExpandWidth = true;
            vLay.childControlHeight = true; vLay.childForceExpandHeight = false;

            Text hdr = MakeText(root, "Hdr", "DHIO INTERNAL MESSENGER  •  #floor5-analysts  |  #it-security-tickets", Case01Palette.FontField, Case01Palette.HighlightGold, TextAnchor.MiddleLeft, true);
            LayoutElement hLe = hdr.gameObject.AddComponent<LayoutElement>();
            hLe.preferredHeight = 34f; hLe.minHeight = 30f; hLe.flexibleHeight = 0f;

            RectTransform feedContent = MakeScrollArea(root, "FeedBox", new Color(0.05f, 0.08f, 0.12f, 1f), true, out chatScrollRect);
            Outline ol = chatScrollRect.gameObject.AddComponent<Outline>();
            ol.effectColor = Case01Palette.GlassBorder; ol.effectDistance = new Vector2(1.5f, -1.5f);
            VerticalLayoutGroup fLay = feedContent.gameObject.AddComponent<VerticalLayoutGroup>();
            fLay.padding = new RectOffset(24, 24, 18, 18);
            fLay.childControlWidth = true; fLay.childForceExpandWidth = true;
            fLay.childControlHeight = true; fLay.childForceExpandHeight = false;
            chatFeedText = MakeText(feedContent, "FeedTxt", "", Case01Palette.FontField, Case01Palette.TextLight, TextAnchor.UpperLeft, false);

            chatStatusText = MakeText(root, "Status", "Quick Reply (Optional — verify IT Ticket # & SHA hashes above):", Case01Palette.FontCaption, Case01Palette.TextMuted, TextAnchor.MiddleLeft, false);
            LayoutElement stLe = chatStatusText.gameObject.AddComponent<LayoutElement>();
            stLe.preferredHeight = 24f; stLe.minHeight = 22f; stLe.flexibleHeight = 0f;

            GameObject replyRow = new GameObject("ReplyRow");
            replyRow.transform.SetParent(root, false);
            replyRow.AddComponent<RectTransform>();
            LayoutElement rrLe = replyRow.AddComponent<LayoutElement>();
            rrLe.preferredHeight = 52f; rrLe.minHeight = 48f; rrLe.flexibleHeight = 0f;
            HorizontalLayoutGroup rLay = replyRow.AddComponent<HorizontalLayoutGroup>();
            rLay.spacing = 16; rLay.childControlWidth = true; rLay.childForceExpandWidth = true; rLay.childControlHeight = true; rLay.childForceExpandHeight = true;

            chatReplyABtn = MakeButton(replyRow.transform, "RepA", "Got the Ticket # & SHA hashes — watching updates!", Case01Palette.VerifiedPine, Color.white, Case01Palette.FontBody, () =>
            {
                if (usedReplyA) return;
                usedReplyA = true;
                if (chatReplyABtn != null) chatReplyABtn.interactable = false;
                SendPlayerChat("Got your Ticket # and SHA hashes, Marco — only installing verified updates.", "<color=#67E8F9><b>[Marco · IT]:</b></color> Smart. Watch out for lookalike domains like dhio-eu.biz!");
            });
            chatReplyBBtn = MakeButton(replyRow.transform, "RepB", "Why didn't Ferretti restore the IT budget?", new Color(0.18f, 0.24f, 0.34f, 1f), Color.white, Case01Palette.FontBody, () =>
            {
                if (usedReplyB) return;
                usedReplyB = true;
                if (chatReplyBBtn != null) chatReplyBBtn.interactable = false;
                SendPlayerChat("Why didn't Ferretti restore the firewall budget?", "<color=#67E8F9><b>[Marco · IT]:</b></color> Because Italian leather executive chairs don't pay for themselves apparently.");
            });
        }

        private void SendPlayerChat(string myMsg, string replyMsg)
        {
            SoundManager.Instance?.Play("ui_click", 0.45f);
            chatFeed.Add($"<color=#FDE047><b>[You — Investigator]:</b></color> {myMsg}");
            chatFeed.Add(replyMsg);
            RefreshChatUI();
        }

        private void RefreshChatUI()
        {
            if (chatFeedText != null) chatFeedText.text = string.Join("\n\n", chatFeed);
            if (chatScrollRect != null)
            {
                Canvas.ForceUpdateCanvases();
                chatScrollRect.verticalNormalizedPosition = 0f;
            }
        }

        // ================= FILES / POLICY / NOTES / RECYCLE =================
        private void BuildFilesApp(Transform parent)
        {
            RectTransform root = MakePanel(parent, "FilesRoot", Case01Palette.WebSurface, false, false);
            SetFill(root, 0f, 0f);
            VerticalLayoutGroup vLay = root.gameObject.AddComponent<VerticalLayoutGroup>();
            vLay.padding = new RectOffset(36, 36, 28, 28); vLay.spacing = 14;
            vLay.childControlWidth = true; vLay.childForceExpandWidth = true;
            vLay.childControlHeight = false; vLay.childForceExpandHeight = false;

            Text hdr = MakeText(root, "Hdr", "THIS PC  ›  DHIO WORKSTATION-12  ›  CASE FILES", Case01Palette.FontHeading, Case01Palette.WebInk, TextAnchor.MiddleLeft, true);
            hdr.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 40f);

            AddFileButton(root, "browser",  "Case_01_VitaPulse_Audit_Portal.url   (Open HealthFind Browser)", () => Case01DesktopOS.Instance?.OpenApp("browser"));
            AddFileButton(root, "policy",   "VitaPulse_Privacy_Policy_v4.2.pdf", () => Case01DesktopOS.Instance?.OpenApp("policy"));
            AddFileButton(root, "notes",    "CaseNotes.txt   (Live Investigation Log)", () => Case01DesktopOS.Instance?.OpenApp("notes"));
            AddFileButton(root, "defender", "HealthOS_Defender_Console.exe", () => Case01DesktopOS.Instance?.OpenApp("defender"));
            AddFileButton(root, "lock_warn","Case_02_Sofia_Romano.dossier   (Locked — Complete Case 01)", () =>
                Case01DesktopOS.Instance?.ShowOSToast("Case 02 Locked", "Finish Case 01 (Alex Moretti) first!", false, null));
        }

        private void AddFileButton(Transform parent, string iconId, string label, UnityEngine.Events.UnityAction onClick)
        {
            RectTransform rt = MakePanel(parent, "FileBtn_" + iconId, Case01Palette.WebWhite, true, true);
            rt.sizeDelta = new Vector2(0f, 68f);
            Outline ol = rt.gameObject.AddComponent<Outline>();
            ol.effectColor = Case01Palette.WebBorder; ol.effectDistance = new Vector2(1.5f, -1.5f);
            Button b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = rt.GetComponent<Image>();
            b.onClick.AddListener(onClick);
            rt.gameObject.AddComponent<UIHoverFX>().Configure(1.015f);

            HorizontalLayoutGroup hl = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.padding = new RectOffset(20, 20, 10, 10); hl.spacing = 16;
            hl.childControlWidth = false; hl.childForceExpandWidth = false;
            hl.childControlHeight = false; hl.childForceExpandHeight = false;
            hl.childAlignment = TextAnchor.MiddleLeft;
            Case01IconLibrary.AttachIcon(rt, iconId, 32f, Case01Palette.WebBlue);
            Text t = MakeText(rt, "Lbl", label, Case01Palette.FontField, Case01Palette.WebInk, TextAnchor.MiddleLeft, true);
            t.GetComponent<RectTransform>().sizeDelta = new Vector2(1200f, 44f);
        }

        private void BuildPolicyApp(Transform parent)
        {
            RectTransform root = MakePanel(parent, "PolicyRoot", Case01Palette.WebWhite, false, false);
            SetFill(root, 0f, 0f);
            VerticalLayoutGroup v = root.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(28, 28, 24, 24);
            v.childControlWidth = true; v.childForceExpandWidth = true;
            v.childControlHeight = true; v.childForceExpandHeight = true;

            RectTransform content = MakeScrollArea(root, "PolicyScroll", new Color(0f, 0f, 0f, 0f), false, out _);
            VerticalLayoutGroup cLay = content.gameObject.AddComponent<VerticalLayoutGroup>();
            cLay.padding = new RectOffset(14, 14, 10, 14);
            cLay.childControlWidth = true; cLay.childForceExpandWidth = true;
            cLay.childControlHeight = true; cLay.childForceExpandHeight = false;

            MakeText(content, "Txt",
                "<b>VITAPULSE HEALTH S.R.L. — OFFICIAL PRIVACY POLICY (v4.2)</b>\n" +
                "<color=#64748B>Effective Date: October 2026  •  Milan, Italy  •  Supersedes v1.0 (2022)</color>\n\n" +
                "<b>Section 4.2 — Third-Party Partners:</b>\n" +
                "\"Some anonymized telemetry and diagnostic data may be shared with third-party partners to operate and improve services.\"\n" +
                "<i>Investigator Note: Vague regarding partner identities (valid privacy concern), but does NOT prove secret sales of all medical records.</i>\n\n" +
                "<b>Section 5.1 — User Data Rights:</b>\n" +
                "\"Users may export or permanently delete their sleep and symptom diary records at any time.\"",
                Case01Palette.FontField, Case01Palette.WebInk, TextAnchor.UpperLeft, false);
        }

        private void BuildNotesApp(Transform parent)
        {
            RectTransform root = MakePanel(parent, "NotesRoot", new Color(0.99f, 0.98f, 0.94f, 1f), false, false);
            SetFill(root, 0f, 0f);
            VerticalLayoutGroup v = root.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(24, 24, 20, 20);
            v.childControlWidth = true; v.childForceExpandWidth = true;
            v.childControlHeight = true; v.childForceExpandHeight = true;

            RectTransform content = MakeScrollArea(root, "NotesScroll", new Color(0f, 0f, 0f, 0f), false, out notesScrollRect);
            VerticalLayoutGroup cLay = content.gameObject.AddComponent<VerticalLayoutGroup>();
            cLay.padding = new RectOffset(14, 14, 10, 14);
            cLay.childControlWidth = true; cLay.childForceExpandWidth = true;
            cLay.childControlHeight = true; cLay.childForceExpandHeight = false;

            notesText = MakeText(content, "NotesTxt", "", Case01Palette.FontBody, Case01Palette.WebInk, TextAnchor.UpperLeft, false);
            if (monoFont != null) notesText.font = monoFont;
        }

        private void RefreshNotesUI()
        {
            if (notesText != null) notesText.text = string.Join("\n\n", autoNotes);
            if (notesScrollRect != null)
            {
                Canvas.ForceUpdateCanvases();
                notesScrollRect.verticalNormalizedPosition = 0f;
            }
        }

        private void BuildRecycleApp(Transform parent)
        {
            RectTransform root = MakePanel(parent, "RecycleRoot", Case01Palette.WebSurface, false, false);
            SetFill(root, 0f, 0f);
            VerticalLayoutGroup vLay = root.gameObject.AddComponent<VerticalLayoutGroup>();
            vLay.padding = new RectOffset(36, 36, 30, 30); vLay.spacing = 20;
            vLay.childControlWidth = true; vLay.childForceExpandWidth = false;
            vLay.childControlHeight = false; vLay.childForceExpandHeight = false;

            recycleText = MakeText(root, "RecTxt", "", Case01Palette.FontField, Case01Palette.WebInk, TextAnchor.UpperLeft, false);
            recycleText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 420f);
            recycleText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            emptyRecycleBtn = MakeButton(root, "EmptyBtn", "Empty Recycle Bin", Case01Palette.AlertCrimson, Color.white, Case01Palette.FontBody, () =>
            {
                SoundManager.Instance?.Play("paper_rustle", 0.7f);
                recycleEmptied = true;
                RefreshRecycleUI();
            });
            emptyRecycleBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(320f, 56f);
            LayoutElement ebLe = emptyRecycleBtn.gameObject.AddComponent<LayoutElement>();
            ebLe.minWidth = 320f; ebLe.preferredWidth = 320f; ebLe.flexibleWidth = 0f;
        }

        private void RefreshRecycleUI()
        {
            if (recycleText == null) return;
            recycleText.text = recycleEmptied
                ? "<b>Recycle Bin is empty.</b>\n\nAll old administrative drafts cleared."
                : "<b>RECYCLE BIN — DELETED WORKSTATION FILES:</b>\n\n" +
                  "•  <b>Transfer_Request_Floor3.docx</b>  — Deleted by Previous Specialist\n" +
                  "•  <b>Ferretti_Executive_Chair_Invoice_€2400.pdf</b>  — Deleted by Dir. Ferretti\n" +
                  "•  <b>Firewall_Upgrade_Rejection_Memo.eml</b>  — \"Not in this quarter's budget.\"";
            if (emptyRecycleBtn != null) emptyRecycleBtn.interactable = !recycleEmptied;
        }

        private RectTransform MakeScrollArea(Transform parent, string name, Color bgCol, bool rounded, out ScrollRect scrollRect)
        {
            RectTransform scrollRt = MakePanel(parent, name, bgCol, true, rounded);
            LayoutElement sLe = scrollRt.gameObject.AddComponent<LayoutElement>();
            sLe.flexibleHeight = 1f; sLe.minHeight = 120f; sLe.preferredHeight = 0f;
            scrollRt.gameObject.AddComponent<RectMask2D>();

            scrollRect = scrollRt.gameObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 36f;

            GameObject contentGo = new GameObject("Content");
            contentGo.transform.SetParent(scrollRt, false);
            RectTransform contentRt = contentGo.AddComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.offsetMin = Vector2.zero;
            contentRt.offsetMax = Vector2.zero;
            ContentSizeFitter fitter = contentGo.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.viewport = scrollRt;
            scrollRect.content = contentRt;
            return contentRt;
        }

        private RectTransform MakePanel(Transform parent, string name, Color col, bool raycast, bool rounded)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            Image img = go.AddComponent<Image>();
            img.color = col; img.raycastTarget = raycast;
            if (rounded && roundedSprite != null) { img.sprite = roundedSprite; img.type = Image.Type.Sliced; }
            return rt;
        }

        private Text MakeText(Transform parent, string name, string content, int size, Color col, TextAnchor align, bool bold)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            Text t = go.AddComponent<Text>();
            t.font = uiFont != null ? uiFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = size; t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.color = col; t.alignment = align;
            t.supportRichText = true; t.raycastTarget = false; t.text = content;
            return t;
        }

        private Button MakeButton(Transform parent, string name, string label, Color bgCol, Color txtCol, int size, UnityEngine.Events.UnityAction onClick)
        {
            RectTransform rt = MakePanel(parent, name, bgCol, true, true);
            Button btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = rt.GetComponent<Image>();
            btn.onClick.AddListener(onClick);
            rt.gameObject.AddComponent<UIHoverFX>().Configure(1.025f);
            Text t = MakeText(rt, "Lbl", label, size, txtCol, TextAnchor.MiddleCenter, true);
            SetFill(t.GetComponent<RectTransform>(), 14f, 6f);
            return btn;
        }

        private static void SetFill(RectTransform rt, float padX, float padY)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY); rt.offsetMax = new Vector2(-padX, -padY);
        }
    }
}
