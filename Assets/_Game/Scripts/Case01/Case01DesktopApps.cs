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
            public List<HealthFiles.PC.PcMailLink> links;
            public List<HealthFiles.PC.PcMailAttachment> attachments;
        }

        /// <summary>Days 2-4: the player clicked the trap button of a phishing mail (reason).</summary>
        public static event Action<string> OnDayPhishingTrap;
        /// <summary>Days 2-4: a mail link or attachment was opened (mailId).</summary>
        public static event Action<string> OnMailLinkOpened;

        private Transform mailLinksParent;
        private RectTransform filesListArea;
        private int seededDay = -1;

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
            "• Note: Before installing a Defender update, check its Ticket and Code against IT's email in DHIO Mail."
        };

        private Font uiFont;
        private Font monoFont;
        private Sprite roundedSprite;

        // Mail UI
        private Transform mailListParent;
        private Text mailInboxCountText;
        private Text mailSubjectText;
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
        private Transform recycleListParent;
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

        // ================= DAY 0 TUTORIAL HOOKS =================

        public bool IsMailRead(string id)
        {
            EmailEntry e = visibleInbox.Find(m => m.id == id);
            return e != null && e.read;
        }

        /// <summary>(reported, arrived, fell for) phishing mails in the inbox today.</summary>
        public (int reported, int arrived, int fellFor) GetPhishingStats()
        {
            int rep = 0, arr = 0, fell = 0;
            foreach (EmailEntry e in visibleInbox)
            {
                if (!e.isPhishing) continue;
                arr++;
                if (e.reportedPhishing) rep++;
                if (e.fellForTrap) fell++;
            }
            return (rep, arr, fell);
        }

        public string SelectedMailId =>
            selectedMailIndex >= 0 && selectedMailIndex < visibleInbox.Count ? visibleInbox[selectedMailIndex].id : "";

        public RectTransform GetTutorialAnchor(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (key == "mail_list") return mailListParent as RectTransform;
            if (key == "mail_body") return mailBodyText != null ? mailBodyText.transform.parent as RectTransform : null;
            if (key.StartsWith("mail_item:") && mailListParent != null)
            {
                string id = key.Substring(10);
                int idx = visibleInbox.FindIndex(m => m.id == id);
                if (idx < 0) return null;
                Transform row = mailListParent.Find($"Mail_{idx}");
                return row as RectTransform;
            }
            return null;
        }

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

        private void SeedTrainingContent()
        {
            foreach (TrainingMailDef def in Day0TrainingData.Inbox)
            {
                var e = new EmailEntry
                {
                    id = def.id,
                    senderName = def.senderName,
                    senderEmail = def.senderEmail,
                    subject = def.subject,
                    timeLabel = def.timeLabel,
                    body = def.body
                };
                allInbox.Add(e);
                visibleInbox.Add(e);
            }
            chatFeed.Add("<color=#67E8F9><b>[10:05] Marco (IT):</b></color> Welcome to Floor 5! I sent you an email about today's Defender update.");
            chatUnread = false;
        }

        private static EmailEntry BuildItTicketMail(string id, string time, string package, string ticket, string code, string extra)
        {
            return new EmailEntry
            {
                id = id,
                senderName = "Marco Belli (IT)",
                senderEmail = "m.belli@dhio.europa.eu",
                subject = $"Defender update: {package}",
                timeLabel = time,
                body =
                    "Hi,\n\n" +
                    $"I'm sending <b>{package}</b> to your computer. Only install it if the pop-up matches:\n\n" +
                    $"Ticket: <b>{ticket}</b>\n" +
                    $"Code: <b>{code}</b>\n" +
                    "From: <b>updates.dhio.europa.eu</b>\n\n" +
                    "Different numbers or a different address means it's fake. Block it." +
                    (string.IsNullOrEmpty(extra) ? "" : "\n\n" + extra) +
                    "\n\nMarco"
            };
        }

        private void SeedInitialContent()
        {
            allInbox.Clear();
            visibleInbox.Clear();

            if (Case01ShiftManager.IsTrainingActive)
            {
                SeedTrainingContent();
                return;
            }

            allInbox.Add(new EmailEntry
            {
                id = "ferretti_day1",
                senderName = "Director Elena Ferretti",
                senderEmail = "e.ferretti@dhio.europa.eu",
                subject = "Your first real day",
                timeLabel = "08:45",
                body =
                    "Welcome to your first real day.\n\n" +
                    "You have nine VitaPulse websites to check. Take your time, check every claim, and look closely at web addresses. Fake sites copy real names.\n\n" +
                    "Elena Ferretti"
            });

            allInbox.Add(BuildItTicketMail("it_ticket_adshield", "08:55", "Ad-Shield v2.4", "#IT-409", "7F9A",
                "Two more updates are coming later today. I'll email you the details for each one."));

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
                subject = "Two new rules",
                timeLabel = "11:40",
                body =
                    "Two new rules from now on:\n\n" +
                    "1. A hidden discount code or a miracle cure means MISLEADING AD. Ads that say they're paid are fine.\n" +
                    "2. Click the padlock in the address bar. If the certificate doesn't match the site, it's UNVERIFIED.\n\n" +
                    "E. Ferretti"
            });

            allInbox.Add(BuildItTicketMail("it_ticket_whois", "11:42", "WHOIS Auto-Lens v1.2", "#IT-512", "3C8E", ""));
            allInbox.Add(BuildItTicketMail("it_ticket_certguard", "14:52", "CertGuard SSL v3.0", "#IT-601", "9B2D",
                "PS: your computer keeps reporting a device we don't recognize. Probably nothing."));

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
                    "An anonymous blog (truth-health-watch.blog) says VitaPulse sells all medical records, and it's spreading fast. " +
                    "Check every study code it cites, and remember that sharing data isn't the same as selling records."
            });

            visibleInbox.Add(allInbox[0]);
            visibleInbox.Add(allInbox[1]);

            chatFeed.Add("<color=#67E8F9><b>[08:50] Marco (IT):</b></color> Morning! I emailed you the details for today's first Defender update. Check them before you install anything.");
            chatFeed.Add("<color=#A7F3D0><b>[08:54] Paola (Policy):</b></color> Watch out on HealthFind search results too—sponsored typosquat clones like <i>v1tapulse</i> are everywhere today.");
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
            autoNotes.Add("• Note: Before installing a Defender update, check its Ticket and Code against IT's email in DHIO Mail.");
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
                UnlockMailById("ferretti_rule3", "NEW MAIL: Two new rules", false);
                UnlockMailById("it_ticket_whois", "NEW MAIL: Defender update details", true);
                PushChatMessage("<color=#67E8F9><b>[11:42] Marco (IT):</b></color> Second Defender update is on its way. The details are in your Mail.", 1);
            }
            if (fileIndex == 4)
            {
                UnlockMailById("phish_payroll", "NEW MAIL: €280 Allowance Alert", true);
                PushChatMessage("<color=#FCA5A5><b>[13:18] Marco (IT):</b></color> A fake payroll email is going around Floor 5. Don't click anything in it. Same for update pop-ups that don't match my emails.", 2);
            }
            if (wave == 3 && fileIndex == 6)
            {
                UnlockMailById("healthwire_viral", "ALERT: Alex's Blog Trending!", false);
                UnlockMailById("it_ticket_certguard", "NEW MAIL: Last Defender update", true);
                PushChatMessage("<color=#67E8F9><b>[14:52] Marco (IT):</b></color> Last Defender update for today, details in your Mail. And please check the back of your PC tower. Something odd is plugged in.", 3);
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

        // ================= DAYS 2-4 =================

        /// <summary>Replaces Mail, Chat, Notes and Case Files with the given day's content (Days 2-4).</summary>
        public void SeedDay(int day)
        {
            if (day < 2) return;
            seededDay = day;
            openedLinkMails.Clear();
            HealthFiles.PC.PcGuideArrow.EnsureExists();
            allInbox.Clear();
            visibleInbox.Clear();
            chatFeed.Clear();
            chatStage = 0;
            selectedMailIndex = 0;
            foreach (HealthFiles.PC.PcMailDef d in HealthFiles.PC.PcDayContent.Mails(day))
            {
                var e = new EmailEntry
                {
                    id = d.Id,
                    senderName = d.SenderName,
                    senderEmail = d.SenderEmail,
                    subject = d.Subject,
                    timeLabel = d.Time,
                    body = d.Body,
                    isPhishing = d.IsPhishing,
                    trapButtonLabel = d.TrapLabel,
                    links = new List<HealthFiles.PC.PcMailLink>(d.Links),
                    attachments = new List<HealthFiles.PC.PcMailAttachment>(d.Attachments)
                };
                allInbox.Add(e);
                if (d.StartVisible) visibleInbox.Insert(0, e);
            }
            foreach (string line in HealthFiles.PC.PcDayContent.Chat(day)) chatFeed.Add(line);
            chatUnread = chatFeed.Count > 0;
            usedReplyA = true; usedReplyB = true; // Day 1 quick replies are about Day 1 updates
            if (chatReplyABtn != null) chatReplyABtn.gameObject.SetActive(false);
            if (chatReplyBBtn != null) chatReplyBBtn.gameObject.SetActive(false);
            if (chatStatusText != null) chatStatusText.text = "#floor5-analysts";

            autoNotes.Clear();
            autoNotes.Add($"INVESTIGATOR LOG  ·  DAY {day}");
            autoNotes.Add("----------------------------------------------------------------");
            RefreshMailUI();
            RefreshChatUI();
            RefreshNotesUI();
            RefreshFilesForDay();
            Case01DesktopOS.Instance?.RefreshSystemTrayAndBadges();
        }

        public int SeededDay => seededDay;

        private readonly HashSet<string> openedLinkMails = new HashSet<string>();
        private RectTransform firstLinkButton;

        /// <summary>newest visible mail whose link/attachment has not been opened yet ("" when none).</summary>
        public string PendingLinkMailId
        {
            get
            {
                foreach (EmailEntry e in visibleInbox)
                {
                    bool hasTarget = (e.links != null && e.links.Count > 0) || (e.attachments != null && e.attachments.Count > 0);
                    if (hasTarget && !openedLinkMails.Contains(e.id) && !e.isPhishing) return e.id;
                }
                return "";
            }
        }

        public string SenderOf(string id)
        {
            EmailEntry e = visibleInbox.Find(m => m.id == id);
            return e != null ? e.senderName : "";
        }

        /// <summary>The first link/attachment button of the selected mail (for the guide arrow).</summary>
        public RectTransform FirstLinkButton => firstLinkButton != null && firstLinkButton.gameObject.activeInHierarchy ? firstLinkButton : null;

        public void MarkLinkOpened(string mailId)
        {
            if (!string.IsNullOrEmpty(mailId)) openedLinkMails.Add(mailId);
        }

        public bool HasMail(string id) => visibleInbox.Exists(m => m.id == id);

        /// <summary>Shows a hidden mail of today's inbox (with an OS notification while the PC is open).</summary>
        public void UnlockMail(string id, bool toast = true)
        {
            EmailEntry found = allInbox.Find(e => e.id == id);
            if (found == null || visibleInbox.Contains(found)) return;
            visibleInbox.Insert(0, found);
            selectedMailIndex = 0;
            RefreshMailUI();
            Case01DesktopOS os = Case01DesktopOS.Instance;
            os?.RefreshSystemTrayAndBadges();
            if (toast && os != null && os.IsOpen)
            {
                Case01AudioSynth.Instance?.PlayPopupSpawn();
                os.ShowOSToast($"New mail: {found.senderName}", found.subject, false, () => os.OpenApp("mail"));
            }
            else if (toast)
            {
                SoundManager.Instance?.Play("ui_click", 0.4f);
            }
        }

        /// <summary>Opens Mail with a given message selected.</summary>
        public void SelectMail(string id)
        {
            int idx = visibleInbox.FindIndex(m => m.id == id);
            if (idx < 0) return;
            selectedMailIndex = idx;
            visibleInbox[idx].read = true;
            RefreshMailUI();
        }

        public void PushChat(string line) => PushCustomChatLine(line);

        private void RebuildMailLinks(EmailEntry cur)
        {
            if (mailLinksParent == null) return;
            for (int i = mailLinksParent.childCount - 1; i >= 0; i--) Destroy(mailLinksParent.GetChild(i).gameObject);
            if (cur == null) return;
            string mailId = cur.id;
            if (cur.links != null)
            {
                foreach (HealthFiles.PC.PcMailLink l in cur.links)
                {
                    HealthFiles.PC.PcMailLink link = l;
                    Button b = MakeButton(mailLinksParent, "Link_" + link.Label, $"<color=#7CC4FF>🔗  <i>{link.Label}</i></color>",
                        new Color(0.12f, 0.17f, 0.26f, 1f), new Color(0.49f, 0.77f, 1f, 1f), 15, () =>
                        {
                            SoundManager.Instance?.Play("ui_click", 0.45f);
                            MarkLinkOpened(mailId);
                            OnMailLinkOpened?.Invoke(mailId);
                            HealthFiles.PC.PcSiteRegistry.Open(link.SiteId, link.PageId);
                        });
                    Text t = b.GetComponentInChildren<Text>();
                    t.alignment = TextAnchor.MiddleLeft;
                    t.fontStyle = FontStyle.Normal;
                    b.GetComponent<RectTransform>().sizeDelta = new Vector2(Mathf.Max(320f, link.Label.Length * 9.5f + 70f), 40f);
                    if (firstLinkButton == null) firstLinkButton = b.GetComponent<RectTransform>();
                }
            }
            if (cur.attachments != null)
            {
                foreach (HealthFiles.PC.PcMailAttachment a in cur.attachments)
                {
                    HealthFiles.PC.PcMailAttachment att = a;
                    Button b = MakeButton(mailLinksParent, "Att_" + att.FileName, $"📎  <b>{att.FileName}</b>   <color=#94A3B8>{att.Size}</color>",
                        new Color(0.16f, 0.20f, 0.27f, 1f), new Color(0.90f, 0.93f, 0.97f, 1f), 14, () =>
                        {
                            SoundManager.Instance?.Play("ui_click", 0.45f);
                            MarkLinkOpened(mailId);
                            OnMailLinkOpened?.Invoke(mailId);
                            Case01DesktopOS os = Case01DesktopOS.Instance;
                            if (os != null && os.HasHostedApp(att.AppId)) os.OpenApp(att.AppId);
                            else os?.ShowOSToast("Can't open the file", "There is no app for this file yet.", false, null);
                        });
                    Text t = b.GetComponentInChildren<Text>();
                    t.alignment = TextAnchor.MiddleLeft;
                    t.fontStyle = FontStyle.Normal;
                    Outline ol = b.gameObject.AddComponent<Outline>();
                    ol.effectColor = new Color(0.34f, 0.42f, 0.54f, 0.8f); ol.effectDistance = new Vector2(1f, -1f);
                    b.GetComponent<RectTransform>().sizeDelta = new Vector2(300f, 44f);
                    if (firstLinkButton == null) firstLinkButton = b.GetComponent<RectTransform>();
                }
            }
        }

        /// <summary>Case Files on Days 2-4: today's dossier and every evidence card collected so far.</summary>
        public void RefreshFilesForDay()
        {
            if (filesListArea == null || seededDay < 2) return;
            for (int i = filesListArea.childCount - 1; i >= 0; i--) Destroy(filesListArea.GetChild(i).gameObject);
            AddExplorerColumnHeader(filesListArea);
            string dossier = seededDay == 2 ? "Case_02_Sofia_Romano.dossier" : seededDay == 3 ? "Case_03_Daniel_Conti.dossier" : "Case_Zero_Final_Report.dossier";
            AddExplorerFileRow(filesListArea, "files", new Color(0.64f, 0.46f, 0.14f, 1f), dossier, "Case Dossier", "Today", "Open", null);
            AddExplorerFileRow(filesListArea, "notes", new Color(0.24f, 0.48f, 0.72f, 1f), "CaseNotes.txt", "Text Document", "Live Log", "4 KB", () => Case01DesktopOS.Instance?.OpenApp("notes"));
            AddExplorerFileRow(filesListArea, "policy", new Color(0.76f, 0.24f, 0.26f, 1f), "VitaPulse_Privacy_Policy_v4.2.pdf", "PDF Document", "Oct 2026", "142 KB", () => Case01DesktopOS.Instance?.OpenApp("policy"));
            EvidenceManager em = EvidenceManager.Instance;
            if (em == null) return;
            foreach (EvidenceItem item in em.CollectedEvidence)
            {
                EvidenceItem ev = item;
                AddExplorerFileRow(filesListArea, "lock_ok", new Color(0.39f, 0.12f, 0.17f, 1f), $"Evidence  ·  {ev.title}", "Evidence Card", "Collected", "Open", () =>
                {
                    SoundManager.Instance?.Play("paper_rustle", 0.5f);
                    string info = !string.IsNullOrEmpty(ev.summary) ? ev.summary : (!string.IsNullOrEmpty(ev.claim) ? ev.claim : "Evidence card.");
                    Case01DesktopOS.Instance?.ShowOSToast(ev.title, info, false, null);
                });
            }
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
            // Authentic Modern Dark-Mode Outlook / Webmail Client (zero harsh white glare!)
            RectTransform root = MakePanel(parent, "MailRoot", new Color(0.06f, 0.08f, 0.12f, 1f), false, false);
            SetFill(root, 0f, 0f);
            VerticalLayoutGroup rootLay = root.gameObject.AddComponent<VerticalLayoutGroup>();
            rootLay.spacing = 0;
            rootLay.childControlWidth = true; rootLay.childForceExpandWidth = true;
            rootLay.childControlHeight = true; rootLay.childForceExpandHeight = false;

            // 1. Top Mail Brand & Search Header Bar
            RectTransform topBar = MakePanel(root, "MailTopBar", new Color(0.06f, 0.22f, 0.28f, 1f), false, false);
            LayoutElement tbLe = topBar.gameObject.AddComponent<LayoutElement>();
            tbLe.preferredHeight = 52f; tbLe.minHeight = 52f; tbLe.flexibleHeight = 0f;
            HorizontalLayoutGroup tbLay = topBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            tbLay.padding = new RectOffset(18, 18, 8, 8); tbLay.spacing = 16;
            tbLay.childControlWidth = true; tbLay.childForceExpandWidth = false;
            tbLay.childControlHeight = true; tbLay.childForceExpandHeight = true;
            tbLay.childAlignment = TextAnchor.MiddleLeft;

            Image mailLogo = Case01IconLibrary.AttachIcon(topBar, "mail", 22f, Color.white);
            LayoutElement mlLe = mailLogo.gameObject.AddComponent<LayoutElement>();
            mlLe.minWidth = 24f; mlLe.preferredWidth = 24f; mlLe.flexibleWidth = 0f;

            Text brandTxt = MakeText(topBar, "MailBrand", "DHIO Mail", 18, Color.white, TextAnchor.MiddleLeft, true);
            LayoutElement brLe = brandTxt.gameObject.AddComponent<LayoutElement>();
            brLe.minWidth = 140f; brLe.preferredWidth = 148f; brLe.flexibleWidth = 0f;

            RectTransform searchBox = MakePanel(topBar, "MailSearch", new Color(0.04f, 0.12f, 0.16f, 0.72f), false, true);
            LayoutElement sbLe = searchBox.gameObject.AddComponent<LayoutElement>();
            sbLe.minWidth = 260f; sbLe.preferredWidth = 420f; sbLe.flexibleWidth = 1f;
            Text searchTxt = MakeText(searchBox, "STxt", "🔍   Search mail, senders, or @dhio.europa.eu domains...", 14, new Color(0.74f, 0.84f, 0.90f, 0.90f), TextAnchor.MiddleLeft, false);
            SetFill(searchTxt.GetComponent<RectTransform>(), 14f, 2f);

            Text acctTxt = MakeText(topBar, "AccountTxt", "investigator@dhio.europa.eu", 13, new Color(0.78f, 0.90f, 0.94f, 0.95f), TextAnchor.MiddleRight, true);
            LayoutElement acLe = acctTxt.gameObject.AddComponent<LayoutElement>();
            acLe.minWidth = 220f; acLe.preferredWidth = 240f; acLe.flexibleWidth = 0f;

            // 2. Main 3-Column Body (Folders | Inbox List | Reading Pane)
            GameObject bodyObj = new GameObject("MailBodyCols");
            bodyObj.transform.SetParent(root, false);
            bodyObj.AddComponent<RectTransform>();
            LayoutElement bodyLe = bodyObj.AddComponent<LayoutElement>();
            bodyLe.flexibleHeight = 1f; bodyLe.minHeight = 200f;
            HorizontalLayoutGroup hLay = bodyObj.AddComponent<HorizontalLayoutGroup>();
            hLay.padding = new RectOffset(0, 0, 0, 0); hLay.spacing = 1;
            hLay.childControlWidth = true; hLay.childForceExpandWidth = false;
            hLay.childControlHeight = true; hLay.childForceExpandHeight = true;

            // Column 1: Slim Dark Folder Sidebar
            RectTransform folderCol = MakePanel(bodyObj.transform, "MailFolderRail", new Color(0.07f, 0.09f, 0.14f, 1f), false, false);
            LayoutElement fcLe = folderCol.gameObject.AddComponent<LayoutElement>();
            fcLe.minWidth = 200f; fcLe.preferredWidth = 212f; fcLe.flexibleWidth = 0f;
            VerticalLayoutGroup fLay = folderCol.gameObject.AddComponent<VerticalLayoutGroup>();
            fLay.padding = new RectOffset(12, 12, 16, 16); fLay.spacing = 6;
            fLay.childControlWidth = true; fLay.childForceExpandWidth = true;
            fLay.childControlHeight = false; fLay.childForceExpandHeight = false;

            Button composeBtn = MakeButton(folderCol, "ComposeBtn", "+  New Message", new Color(0.10f, 0.44f, 0.54f, 1f), Color.white, 14, () =>
            {
                Case01DesktopOS.Instance?.ShowOSToast("DHIO Mail", "Outbound mail is restricted during active Case 01 audit.", false, null);
            });
            composeBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 40f);

            RectTransform sp1 = MakePanel(folderCol, "Sp1", Color.clear, false, false);
            sp1.sizeDelta = new Vector2(0f, 6f);

            RectTransform inboxItem = MakePanel(folderCol, "Folder_Inbox", new Color(0.12f, 0.22f, 0.32f, 1f), false, true);
            inboxItem.sizeDelta = new Vector2(0f, 36f);
            mailInboxCountText = MakeText(inboxItem, "InboxLbl", "📥   Inbox", 14, new Color(0.84f, 0.94f, 1f, 1f), TextAnchor.MiddleLeft, true);
            SetFill(mailInboxCountText.GetComponent<RectTransform>(), 12f, 2f);

            string[] otherFolders = { "★   Starred", "➤   Sent Mail", "🛡   Quarantine", "🗑   Trash" };
            foreach (string fn in otherFolders)
            {
                RectTransform fi = MakePanel(folderCol, "Folder_" + fn, Color.clear, false, true);
                fi.sizeDelta = new Vector2(0f, 34f);
                Text ft = MakeText(fi, "Lbl", fn, 14, new Color(0.64f, 0.72f, 0.82f, 1f), TextAnchor.MiddleLeft, false);
                SetFill(ft.GetComponent<RectTransform>(), 12f, 2f);
            }

            RectTransform secNote = MakePanel(folderCol, "SecNote", new Color(0.14f, 0.16f, 0.20f, 1f), false, true);
            secNote.sizeDelta = new Vector2(0f, 76f);
            Outline snOl = secNote.gameObject.AddComponent<Outline>();
            snOl.effectColor = new Color(0.42f, 0.36f, 0.22f, 0.65f); snOl.effectDistance = new Vector2(1f, -1f);
            Text snTxt = MakeText(secNote, "SNTxt", "<color=#FCD34D><b>Security Tip:</b></color>\nOfficial agency senders end in <b>@dhio.europa.eu</b>", 12, new Color(0.82f, 0.86f, 0.92f, 1f), TextAnchor.MiddleLeft, false);
            SetFill(snTxt.GetComponent<RectTransform>(), 10f, 6f);

            // Column 2: Email List Pane (Dark Slate)
            RectTransform leftList = MakePanel(bodyObj.transform, "MailListCol", new Color(0.09f, 0.11f, 0.16f, 1f), false, false);
            LayoutElement leftLe = leftList.gameObject.AddComponent<LayoutElement>();
            leftLe.minWidth = 390f; leftLe.preferredWidth = 420f; leftLe.flexibleWidth = 0f;
            VerticalLayoutGroup lLay = leftList.gameObject.AddComponent<VerticalLayoutGroup>();
            lLay.padding = new RectOffset(0, 0, 0, 0); lLay.spacing = 0;
            lLay.childControlWidth = true; lLay.childForceExpandWidth = true;
            lLay.childControlHeight = true; lLay.childForceExpandHeight = false;

            RectTransform listHdr = MakePanel(leftList, "ListHdr", new Color(0.08f, 0.10f, 0.15f, 1f), false, false);
            LayoutElement lhLe = listHdr.gameObject.AddComponent<LayoutElement>();
            lhLe.preferredHeight = 42f; lhLe.minHeight = 42f; lhLe.flexibleHeight = 0f;
            Text hdr = MakeText(listHdr, "Hdr", "Focused Inbox", 15, Case01Palette.TextLight, TextAnchor.MiddleLeft, true);
            SetFill(hdr.GetComponent<RectTransform>(), 16f, 2f);

            RectTransform listDiv = MakePanel(leftList, "ListDiv", new Color(0.20f, 0.25f, 0.34f, 0.7f), false, false);
            LayoutElement ldLe = listDiv.gameObject.AddComponent<LayoutElement>();
            ldLe.preferredHeight = 1f; ldLe.minHeight = 1f; ldLe.flexibleHeight = 0f;

            RectTransform listContent = MakeScrollArea(leftList, "MailListScroll", new Color(0.09f, 0.11f, 0.16f, 1f), false, out _);
            VerticalLayoutGroup ibLay = listContent.gameObject.AddComponent<VerticalLayoutGroup>();
            ibLay.spacing = 6; ibLay.padding = new RectOffset(10, 10, 10, 12);
            ibLay.childControlWidth = true; ibLay.childForceExpandWidth = true;
            ibLay.childControlHeight = true; ibLay.childForceExpandHeight = false;
            mailListParent = listContent;

            // Column 3: Email Reading Pane (Soft Dark Slate — calm & super legible!)
            RectTransform rightPane = MakePanel(bodyObj.transform, "MailBodyPane", new Color(0.11f, 0.14f, 0.20f, 1f), false, false);
            LayoutElement rpLe = rightPane.gameObject.AddComponent<LayoutElement>();
            rpLe.minWidth = 0f; rpLe.preferredWidth = 0f; rpLe.flexibleWidth = 1f;
            VerticalLayoutGroup rLay = rightPane.gameObject.AddComponent<VerticalLayoutGroup>();
            rLay.padding = new RectOffset(30, 30, 22, 22); rLay.spacing = 12;
            rLay.childControlWidth = true; rLay.childForceExpandWidth = true;
            rLay.childControlHeight = true; rLay.childForceExpandHeight = false;

            mailSubjectText = MakeText(rightPane, "MailSubject", "", 22, Color.white, TextAnchor.MiddleLeft, true);
            LayoutElement subLe = mailSubjectText.gameObject.AddComponent<LayoutElement>();
            subLe.preferredHeight = 36f; subLe.minHeight = 32f; subLe.flexibleHeight = 0f;

            RectTransform senderCard = MakePanel(rightPane, "SenderCard", new Color(0.14f, 0.18f, 0.25f, 1f), false, true);
            LayoutElement scLe = senderCard.gameObject.AddComponent<LayoutElement>();
            scLe.preferredHeight = 62f; scLe.minHeight = 58f; scLe.flexibleHeight = 0f;
            Outline scOl = senderCard.gameObject.AddComponent<Outline>();
            scOl.effectColor = new Color(0.24f, 0.30f, 0.40f, 0.8f); scOl.effectDistance = new Vector2(1f, -1f);

            mailHeaderText = MakeText(senderCard, "MailHdr", "", 14, Case01Palette.TextLight, TextAnchor.MiddleLeft, false);
            mailHeaderText.lineSpacing = 1.22f;
            SetFill(mailHeaderText.GetComponent<RectTransform>(), 16f, 6f);

            RectTransform bodyContent = MakeScrollArea(rightPane, "MailBodyScroll", new Color(0f, 0f, 0f, 0f), false, out _);
            VerticalLayoutGroup bodyVLay = bodyContent.gameObject.AddComponent<VerticalLayoutGroup>();
            bodyVLay.padding = new RectOffset(4, 10, 6, 10);
            bodyVLay.childControlWidth = true; bodyVLay.childForceExpandWidth = true;
            bodyVLay.childControlHeight = true; bodyVLay.childForceExpandHeight = false;
            mailBodyText = MakeText(bodyContent, "MailBody", "", 16, new Color(0.88f, 0.91f, 0.95f, 1f), TextAnchor.UpperLeft, false);
            mailBodyText.lineSpacing = 1.30f;

            GameObject linksGo = new GameObject("MailLinks", typeof(RectTransform));
            linksGo.transform.SetParent(bodyContent, false);
            VerticalLayoutGroup linksLay = linksGo.AddComponent<VerticalLayoutGroup>();
            linksLay.padding = new RectOffset(0, 0, 14, 4); linksLay.spacing = 10;
            linksLay.childControlWidth = false; linksLay.childForceExpandWidth = false;
            linksLay.childControlHeight = false; linksLay.childForceExpandHeight = false;
            linksGo.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            mailLinksParent = linksGo.transform;

            mailStatusText = MakeText(rightPane, "MailStatus", "", 14, new Color(0.44f, 0.90f, 0.72f, 1f), TextAnchor.MiddleLeft, true);
            LayoutElement msLe = mailStatusText.gameObject.AddComponent<LayoutElement>();
            msLe.preferredHeight = 30f; msLe.minHeight = 26f; msLe.flexibleHeight = 0f;

            GameObject actRow = new GameObject("MailActions");
            actRow.transform.SetParent(rightPane, false);
            actRow.AddComponent<RectTransform>();
            LayoutElement arLe = actRow.AddComponent<LayoutElement>();
            arLe.preferredHeight = 46f; arLe.minHeight = 44f; arLe.flexibleHeight = 0f;
            HorizontalLayoutGroup aLay = actRow.AddComponent<HorizontalLayoutGroup>();
            aLay.spacing = 14; aLay.childControlWidth = false; aLay.childForceExpandWidth = false; aLay.childControlHeight = true; aLay.childForceExpandHeight = true;

            mailTrapBtn = MakeButton(actRow.transform, "TrapBtn", "Action", new Color(0.11f, 0.48f, 0.36f, 1f), Color.white, 14, OnMailActionClicked);
            mailTrapBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(260f, 44f);
            mailReportBtn = MakeButton(actRow.transform, "ReportBtn", "⚠  Report Phishing", Case01Palette.AlertCrimson, Color.white, 14, OnMailReportPhishingClicked);
            mailReportBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(230f, 44f);
        }

        private void RefreshMailUI()
        {
            if (mailListParent == null) return;
            for (int i = mailListParent.childCount - 1; i >= 0; i--) Destroy(mailListParent.GetChild(i).gameObject);

            if (mailInboxCountText != null)
            {
                int unread = UnreadMailCount;
                mailInboxCountText.text = unread > 0 ? $"📥   Inbox  ({unread})" : "📥   Inbox";
            }

            Color[] avatarColors =
            {
                new Color(0.18f, 0.48f, 0.72f, 1f),
                new Color(0.14f, 0.54f, 0.44f, 1f),
                new Color(0.48f, 0.34f, 0.72f, 1f),
                new Color(0.72f, 0.46f, 0.18f, 1f)
            };

            for (int i = 0; i < visibleInbox.Count; i++)
            {
                int idx = i;
                EmailEntry e = visibleInbox[i];
                bool sel = i == selectedMailIndex;
                Color bg = sel ? new Color(0.15f, 0.24f, 0.35f, 1f) : new Color(0.12f, 0.15f, 0.22f, 1f);

                RectTransform rowRt = MakePanel(mailListParent, $"Mail_{i}", bg, true, true);
                LayoutElement bLe = rowRt.gameObject.AddComponent<LayoutElement>();
                bLe.minHeight = 82f; bLe.preferredHeight = 84f; bLe.flexibleHeight = 0f;
                Outline rowOl = rowRt.gameObject.AddComponent<Outline>();
                rowOl.effectColor = sel ? new Color(0.32f, 0.64f, 0.88f, 0.85f) : new Color(0.20f, 0.25f, 0.34f, 0.7f);
                rowOl.effectDistance = new Vector2(1f, -1f);

                Button b = rowRt.gameObject.AddComponent<Button>();
                b.targetGraphic = rowRt.GetComponent<Image>();
                b.onClick.AddListener(() =>
                {
                    selectedMailIndex = idx;
                    visibleInbox[idx].read = true;
                    SoundManager.Instance?.Play("ui_click", 0.4f);
                    RefreshMailUI();
                    Case01DesktopOS.Instance?.RefreshSystemTrayAndBadges();
                });

                HorizontalLayoutGroup rowLay = rowRt.gameObject.AddComponent<HorizontalLayoutGroup>();
                rowLay.padding = new RectOffset(10, 12, 10, 10); rowLay.spacing = 12;
                rowLay.childControlWidth = true; rowLay.childForceExpandWidth = false;
                rowLay.childControlHeight = false; rowLay.childForceExpandHeight = false;
                rowLay.childAlignment = TextAnchor.MiddleLeft;

                // Sender initials avatar circle
                string initials = GetInitials(e.senderName);
                RectTransform avRt = MakePanel(rowRt, "Avatar", avatarColors[i % avatarColors.Length], false, true);
                avRt.sizeDelta = new Vector2(40f, 40f);
                LayoutElement avLe = avRt.gameObject.AddComponent<LayoutElement>();
                avLe.minWidth = 40f; avLe.preferredWidth = 40f; avLe.flexibleWidth = 0f;
                avLe.minHeight = 40f; avLe.preferredHeight = 40f;
                Text avTxt = MakeText(avRt, "Init", initials, 14, Color.white, TextAnchor.MiddleCenter, true);
                SetFill(avTxt.GetComponent<RectTransform>(), 0f, 0f);

                string dot = e.read ? "" : "<color=#38BDF8>● </color>";
                string badge = e.reportedPhishing ? " <color=#6EE7B7>[REPORTED]</color>" : (e.fellForTrap ? " <color=#FCA5A5>[BREACHED]</color>" : "");
                string senderStyle = e.read ? e.senderName : $"<b>{e.senderName}</b>";
                string lbl = $"{dot}{senderStyle}  <color=#94A3B8>({e.timeLabel})</color>{badge}\n<color=#CBD5E1>{e.subject}</color>";
                Text rowTxt = MakeText(rowRt, "RowTxt", lbl, 14, Color.white, TextAnchor.MiddleLeft, false);
                rowTxt.lineSpacing = 1.18f;
                rowTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 58f);
                rowTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            }

            if (selectedMailIndex >= 0 && selectedMailIndex < visibleInbox.Count)
            {
                EmailEntry cur = visibleInbox[selectedMailIndex];
                if (mailSubjectText != null) mailSubjectText.text = cur.subject;
                // Keep sender email neutral slate until investigated so phishing isn't spoiled by bright red text!
                string domainCol = cur.resolved
                    ? (cur.isPhishing ? "#FCA5A5" : "#6EE7B7")
                    : "#94A3B8";
                mailHeaderText.text =
                    $"<b>{cur.senderName}</b>  <color={domainCol}>({cur.senderEmail})</color>   <color=#94A3B8>•  {cur.timeLabel}</color>\n" +
                    $"<color=#94A3B8>To: investigator@dhio.europa.eu</color>";
                mailBodyText.text = cur.body;
                RebuildMailLinks(cur);

                bool showPhishBtns = cur.isPhishing && !cur.resolved;
                mailTrapBtn.gameObject.SetActive(showPhishBtns);
                if (showPhishBtns) mailTrapBtn.GetComponentInChildren<Text>().text = cur.trapButtonLabel;
                mailReportBtn.gameObject.SetActive(!cur.resolved);

                if (cur.fellForTrap)
                {
                    mailStatusText.color = new Color(1f, 0.48f, 0.48f, 1f);
                    mailStatusText.text = "⚠ COMPROMISED: You executed this spoofed payload! Purge the breach in Defender.";
                }
                else if (cur.reportedPhishing)
                {
                    mailStatusText.color = new Color(0.44f, 0.90f, 0.72f, 1f);
                    mailStatusText.text = "✓ Phishing domain reported and quarantined (+5 Privacy DHLI).";
                }
                else
                {
                    mailStatusText.color = new Color(0.44f, 0.90f, 0.72f, 1f);
                    mailStatusText.text = "";
                }
            }
        }

        private static string GetInitials(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "?";
            string[] parts = name.Split(new[] { ' ', '.', '-' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2) return (parts[0][0].ToString() + parts[1][0].ToString()).ToUpperInvariant();
            return parts[0].Substring(0, Mathf.Min(2, parts[0].Length)).ToUpperInvariant();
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
                if (CampaignStateManager.Instance != null && CampaignStateManager.Instance.ActiveDay >= 2)
                {
                    // Days 2-4 have no Day 1 infection clock: the day controller counts it as a mistake.
                    SoundManager.Instance?.Play("wrong_buzz", 0.6f);
                    Case01DesktopOS.Instance?.ShakeDesktop(8f, 0.25f);
                    PersonalizationManager.Instance?.RecordMistake(DhliDomain.Privacy, 4);
                    Case01DesktopOS.Instance?.ShowOSToast("That was a fake email", $"{cur.senderEmail} is not the real sender. Next time, check the address and report it.", true, null);
                    OnDayPhishingTrap?.Invoke($"Clicked a fake email from {cur.senderEmail}.");
                    return;
                }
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
                CampaignStateManager cs = CampaignStateManager.Instance;
                if (cs != null && cs.ActiveDay >= 2)
                {
                    cs.AddBonus(cs.ActiveDay, 1, "fake email reported");
                    Case01DesktopOS.Instance?.ShowOSToast("+1 BONUS  ·  FAKE EMAIL REPORTED", $"{cur.senderEmail} is blocked now.", false, null);
                }
                RefreshMailUI();
            }
            else
            {
                SoundManager.Instance?.Play("wrong_buzz", 0.55f);
                mailStatusText.color = Case01Palette.AlertCrimson;
                mailStatusText.text = $"Wait—{cur.senderEmail} is a verified official agency address!";
            }
        }

        // ================= DHIO CHAT APP (Slack / Teams Style) =================
        private void BuildChatApp(Transform parent)
        {
            RectTransform root = MakePanel(parent, "ChatRoot", new Color(0.10f, 0.11f, 0.14f, 1f), false, false);
            SetFill(root, 0f, 0f);
            HorizontalLayoutGroup rootLay = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            rootLay.spacing = 0;
            rootLay.childControlWidth = true; rootLay.childForceExpandWidth = false;
            rootLay.childControlHeight = true; rootLay.childForceExpandHeight = true;

            // Left Workspace Sidebar (Slack deep plum-slate)
            RectTransform sidebar = MakePanel(root, "ChatSidebar", new Color(0.12f, 0.09f, 0.17f, 1f), false, false);
            LayoutElement sbLe = sidebar.gameObject.AddComponent<LayoutElement>();
            sbLe.minWidth = 250f; sbLe.preferredWidth = 264f; sbLe.flexibleWidth = 0f;
            VerticalLayoutGroup sbLay = sidebar.gameObject.AddComponent<VerticalLayoutGroup>();
            sbLay.padding = new RectOffset(14, 14, 16, 16); sbLay.spacing = 6;
            sbLay.childControlWidth = true; sbLay.childForceExpandWidth = true;
            sbLay.childControlHeight = false; sbLay.childForceExpandHeight = false;

            Text wsHdr = MakeText(sidebar, "WsHdr", "DHIO Workspace", 18, Color.white, TextAnchor.MiddleLeft, true);
            wsHdr.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 28f);
            Text wsSub = MakeText(sidebar, "WsSub", "<color=#34D399>●</color>  Investigator · Online", 12, new Color(0.76f, 0.72f, 0.84f, 1f), TextAnchor.MiddleLeft, false);
            wsSub.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 22f);

            RectTransform sbDiv = MakePanel(sidebar, "SbDiv", new Color(1f, 1f, 1f, 0.10f), false, false);
            sbDiv.sizeDelta = new Vector2(0f, 1f);

            Text chLbl = MakeText(sidebar, "ChLbl", "CHANNELS", 11, new Color(0.62f, 0.58f, 0.72f, 1f), TextAnchor.MiddleLeft, true);
            chLbl.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 26f);

            RectTransform activeCh = MakePanel(sidebar, "Ch_Active", new Color(0.26f, 0.20f, 0.42f, 1f), false, true);
            activeCh.sizeDelta = new Vector2(0f, 34f);
            Text actChTxt = MakeText(activeCh, "Txt", "#  floor5-analysts", 14, Color.white, TextAnchor.MiddleLeft, true);
            SetFill(actChTxt.GetComponent<RectTransform>(), 12f, 2f);

            string[] otherChannels = { "#  it-security-tickets", "#  vitapulse-taskforce", "#  general-announcements" };
            foreach (string ch in otherChannels)
            {
                RectTransform ci = MakePanel(sidebar, "Ch_" + ch, Color.clear, false, true);
                ci.sizeDelta = new Vector2(0f, 30f);
                Text ct = MakeText(ci, "Txt", ch, 14, new Color(0.72f, 0.68f, 0.80f, 0.92f), TextAnchor.MiddleLeft, false);
                SetFill(ct.GetComponent<RectTransform>(), 12f, 2f);
            }

            RectTransform dmSp = MakePanel(sidebar, "DmSp", Color.clear, false, false);
            dmSp.sizeDelta = new Vector2(0f, 10f);

            Text dmLbl = MakeText(sidebar, "DmLbl", "DIRECT MESSAGES", 11, new Color(0.62f, 0.58f, 0.72f, 1f), TextAnchor.MiddleLeft, true);
            dmLbl.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 24f);

            string[] dms =
            {
                "<color=#34D399>●</color>  Marco (IT Support)",
                "<color=#FBBF24>●</color>  Dir. Ferretti",
                "<color=#64748B>○</color>  Sofia Romano"
            };
            foreach (string dm in dms)
            {
                RectTransform di = MakePanel(sidebar, "Dm_" + dm, Color.clear, false, true);
                di.sizeDelta = new Vector2(0f, 30f);
                Text dt = MakeText(di, "Txt", dm, 13, new Color(0.80f, 0.78f, 0.86f, 0.95f), TextAnchor.MiddleLeft, false);
                SetFill(dt.GetComponent<RectTransform>(), 12f, 2f);
            }

            // Right Main Chat Channel Area
            RectTransform mainPane = MakePanel(root, "ChatMainPane", new Color(0.11f, 0.13f, 0.16f, 1f), false, false);
            LayoutElement mpLe = mainPane.gameObject.AddComponent<LayoutElement>();
            mpLe.minWidth = 0f; mpLe.preferredWidth = 0f; mpLe.flexibleWidth = 1f;
            VerticalLayoutGroup vLay = mainPane.gameObject.AddComponent<VerticalLayoutGroup>();
            vLay.padding = new RectOffset(0, 0, 0, 14); vLay.spacing = 10;
            vLay.childControlWidth = true; vLay.childForceExpandWidth = true;
            vLay.childControlHeight = true; vLay.childForceExpandHeight = false;

            // Top Channel Header
            RectTransform chHdrBar = MakePanel(mainPane, "ChannelHdr", new Color(0.14f, 0.16f, 0.20f, 1f), false, false);
            LayoutElement chhLe = chHdrBar.gameObject.AddComponent<LayoutElement>();
            chhLe.preferredHeight = 54f; chhLe.minHeight = 54f; chhLe.flexibleHeight = 0f;
            Text hdr = MakeText(chHdrBar, "Hdr", "<b># floor5-analysts</b>   <color=#94A3B8>|   Official DHIO Floor 5 & IT Security Updates   •   4 members</color>", 15, Color.white, TextAnchor.MiddleLeft, false);
            SetFill(hdr.GetComponent<RectTransform>(), 22f, 4f);

            // Message Feed Area
            RectTransform feedWrap = MakePanel(mainPane, "FeedWrap", Color.clear, false, false);
            LayoutElement fwLe = feedWrap.gameObject.AddComponent<LayoutElement>();
            fwLe.flexibleHeight = 1f; fwLe.minHeight = 160f;
            VerticalLayoutGroup fwLay = feedWrap.gameObject.AddComponent<VerticalLayoutGroup>();
            fwLay.padding = new RectOffset(22, 22, 4, 4);
            fwLay.childControlWidth = true; fwLay.childForceExpandWidth = true;
            fwLay.childControlHeight = true; fwLay.childForceExpandHeight = true;

            RectTransform feedContent = MakeScrollArea(feedWrap, "FeedBox", new Color(0.08f, 0.10f, 0.13f, 1f), true, out chatScrollRect);
            Outline ol = chatScrollRect.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0.24f, 0.28f, 0.36f, 0.7f); ol.effectDistance = new Vector2(1f, -1f);
            VerticalLayoutGroup fLay = feedContent.gameObject.AddComponent<VerticalLayoutGroup>();
            fLay.padding = new RectOffset(22, 22, 18, 18);
            fLay.childControlWidth = true; fLay.childForceExpandWidth = true;
            fLay.childControlHeight = true; fLay.childForceExpandHeight = false;
            chatFeedText = MakeText(feedContent, "FeedTxt", "", 16, Case01Palette.TextLight, TextAnchor.UpperLeft, false);
            chatFeedText.lineSpacing = 1.28f;

            // Bottom Slack-Style Composer + Quick Reply Chips
            RectTransform composerWrap = MakePanel(mainPane, "ComposerWrap", Color.clear, false, false);
            LayoutElement cwLe = composerWrap.gameObject.AddComponent<LayoutElement>();
            cwLe.preferredHeight = 116f; cwLe.minHeight = 110f; cwLe.flexibleHeight = 0f;
            VerticalLayoutGroup cwLay = composerWrap.gameObject.AddComponent<VerticalLayoutGroup>();
            cwLay.padding = new RectOffset(22, 22, 0, 0); cwLay.spacing = 8;
            cwLay.childControlWidth = true; cwLay.childForceExpandWidth = true;
            cwLay.childControlHeight = true; cwLay.childForceExpandHeight = false;

            chatStatusText = MakeText(composerWrap, "Status", "Quick Reply in #floor5-analysts (verify IT Ticket # & SHA hashes above):", 12, new Color(0.64f, 0.70f, 0.78f, 1f), TextAnchor.MiddleLeft, false);
            LayoutElement stLe = chatStatusText.gameObject.AddComponent<LayoutElement>();
            stLe.preferredHeight = 20f; stLe.minHeight = 18f; stLe.flexibleHeight = 0f;

            GameObject replyRow = new GameObject("ReplyRow");
            replyRow.transform.SetParent(composerWrap, false);
            replyRow.AddComponent<RectTransform>();
            LayoutElement rrLe = replyRow.AddComponent<LayoutElement>();
            rrLe.preferredHeight = 46f; rrLe.minHeight = 44f; rrLe.flexibleHeight = 0f;
            HorizontalLayoutGroup rLay = replyRow.AddComponent<HorizontalLayoutGroup>();
            rLay.spacing = 12; rLay.childControlWidth = true; rLay.childForceExpandWidth = true; rLay.childControlHeight = true; rLay.childForceExpandHeight = true;

            chatReplyABtn = MakeButton(replyRow.transform, "RepA", "➤  Got the Ticket # & SHA hashes — watching updates!", new Color(0.11f, 0.46f, 0.36f, 1f), Color.white, 14, () =>
            {
                if (usedReplyA) return;
                usedReplyA = true;
                if (chatReplyABtn != null) chatReplyABtn.interactable = false;
                SendPlayerChat("Got your Ticket # and SHA hashes, Marco — only installing verified updates.", "<color=#67E8F9><b>[Marco · IT]:</b></color> Smart. Watch out for lookalike domains like dhio-eu.biz!");
            });
            chatReplyBBtn = MakeButton(replyRow.transform, "RepB", "➤  Why didn't Ferretti restore the IT budget?", new Color(0.20f, 0.25f, 0.34f, 1f), Color.white, 14, () =>
            {
                if (usedReplyB) return;
                usedReplyB = true;
                if (chatReplyBBtn != null) chatReplyBBtn.interactable = false;
                SendPlayerChat("Why didn't Ferretti restore the firewall budget?", "<color=#67E8F9><b>[Marco · IT]:</b></color> Because Italian leather executive chairs don't pay for themselves apparently.");
            });

            RectTransform fakeInput = MakePanel(composerWrap, "FakeComposerInput", new Color(0.16f, 0.18f, 0.22f, 1f), false, true);
            LayoutElement fiLe = fakeInput.gameObject.AddComponent<LayoutElement>();
            fiLe.preferredHeight = 36f; fiLe.minHeight = 34f; fiLe.flexibleHeight = 0f;
            Outline fiOl = fakeInput.gameObject.AddComponent<Outline>();
            fiOl.effectColor = new Color(0.28f, 0.32f, 0.40f, 0.7f); fiOl.effectDistance = new Vector2(1f, -1f);
            Text fiTxt = MakeText(fakeInput, "FiTxt", "Message #floor5-analysts   (use Quick Replies above)", 13, new Color(0.55f, 0.60f, 0.68f, 1f), TextAnchor.MiddleLeft, false);
            SetFill(fiTxt.GetComponent<RectTransform>(), 14f, 2f);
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

        // ================= WINDOWS 11 FILE EXPLORER (Case Files & Recycle Bin) =================
        private void BuildFilesApp(Transform parent)
        {
            RectTransform listArea = BuildExplorerShell(parent, "FilesRoot", "This PC   ›   DHIO-WS12   ›   Case Files", activeNav: "files", out _);
            filesListArea = listArea;

            AddExplorerColumnHeader(listArea);
            AddExplorerFileRow(listArea, "browser",   new Color(0.20f, 0.52f, 0.86f, 1f), "Case_01_VitaPulse_Audit_Portal.url", "Internet Shortcut",  "Today 09:00", "Open",   () => Case01DesktopOS.Instance?.OpenApp("browser"));
            AddExplorerFileRow(listArea, "policy",    new Color(0.76f, 0.24f, 0.26f, 1f), "VitaPulse_Privacy_Policy_v4.2.pdf",  "PDF Document",       "Oct 2026",    "142 KB", () => Case01DesktopOS.Instance?.OpenApp("policy"));
            AddExplorerFileRow(listArea, "notes",     new Color(0.24f, 0.48f, 0.72f, 1f), "CaseNotes.txt",                      "Text Document",      "Live Log",    "4 KB",   () => Case01DesktopOS.Instance?.OpenApp("notes"));
            AddExplorerFileRow(listArea, "defender",  new Color(0.78f, 0.24f, 0.28f, 1f), "HealthOS_Defender_Console.exe",      "Security Utility",   "System",      "Active", () => Case01DesktopOS.Instance?.OpenApp("defender"));
            AddExplorerFileRow(listArea, "lock_warn", new Color(0.55f, 0.58f, 0.64f, 1f), "Case_02_Sofia_Romano.dossier",       "Encrypted Dossier",  "Locked",      "Case 02", () =>
                Case01DesktopOS.Instance?.ShowOSToast("Case 02 Locked", "Finish Case 01 (Alex Moretti) first!", false, null));
        }

        private RectTransform BuildExplorerShell(Transform parent, string name, string breadcrumb, string activeNav, out RectTransform commandBar)
        {
            RectTransform root = MakePanel(parent, name, new Color(0.95f, 0.96f, 0.98f, 1f), false, false);
            SetFill(root, 0f, 0f);
            VerticalLayoutGroup rootLay = root.gameObject.AddComponent<VerticalLayoutGroup>();
            rootLay.spacing = 0;
            rootLay.childControlWidth = true; rootLay.childForceExpandWidth = true;
            rootLay.childControlHeight = true; rootLay.childForceExpandHeight = false;

            // 1. Explorer Top Address / Breadcrumb Bar
            RectTransform addrBar = MakePanel(root, "ExplorerAddrBar", new Color(0.93f, 0.95f, 0.97f, 1f), false, false);
            LayoutElement abLe = addrBar.gameObject.AddComponent<LayoutElement>();
            abLe.preferredHeight = 48f; abLe.minHeight = 48f; abLe.flexibleHeight = 0f;
            HorizontalLayoutGroup abLay = addrBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            abLay.padding = new RectOffset(14, 14, 7, 7); abLay.spacing = 10;
            abLay.childControlWidth = true; abLay.childForceExpandWidth = false;
            abLay.childControlHeight = true; abLay.childForceExpandHeight = true;

            Text navArrows = MakeText(addrBar, "NavArrows", "←    →    ↑", 15, new Color(0.38f, 0.44f, 0.52f, 1f), TextAnchor.MiddleCenter, true);
            LayoutElement naLe = navArrows.gameObject.AddComponent<LayoutElement>();
            naLe.minWidth = 88f; naLe.preferredWidth = 88f; naLe.flexibleWidth = 0f;

            RectTransform crumbPill = MakePanel(addrBar, "Breadcrumb", Case01Palette.WebWhite, false, true);
            LayoutElement cpLe = crumbPill.gameObject.AddComponent<LayoutElement>();
            cpLe.flexibleWidth = 1f; cpLe.minWidth = 300f;
            Outline cpOl = crumbPill.gameObject.AddComponent<Outline>();
            cpOl.effectColor = Case01Palette.WebBorder; cpOl.effectDistance = new Vector2(1f, -1f);
            Text crumbTxt = MakeText(crumbPill, "CrumbTxt", "💻   " + breadcrumb, 14, Case01Palette.WebInk, TextAnchor.MiddleLeft, false);
            SetFill(crumbTxt.GetComponent<RectTransform>(), 14f, 2f);

            RectTransform searchPill = MakePanel(addrBar, "SearchPill", Case01Palette.WebWhite, false, true);
            LayoutElement spLe = searchPill.gameObject.AddComponent<LayoutElement>();
            spLe.minWidth = 220f; spLe.preferredWidth = 240f; spLe.flexibleWidth = 0f;
            Outline spOl = searchPill.gameObject.AddComponent<Outline>();
            spOl.effectColor = Case01Palette.WebBorder; spOl.effectDistance = new Vector2(1f, -1f);
            Text spTxt = MakeText(searchPill, "SpTxt", "🔍  Search files...", 13, new Color(0.46f, 0.52f, 0.60f, 1f), TextAnchor.MiddleLeft, false);
            SetFill(spTxt.GetComponent<RectTransform>(), 12f, 2f);

            // 2. Optional Command Bar (e.g. Empty Recycle Bin button)
            commandBar = MakePanel(root, "ExplorerCommandBar", new Color(0.97f, 0.98f, 0.99f, 1f), false, false);
            LayoutElement cbLe = commandBar.gameObject.AddComponent<LayoutElement>();
            cbLe.preferredHeight = 0f; cbLe.minHeight = 0f; cbLe.flexibleHeight = 0f;
            commandBar.gameObject.SetActive(false);

            RectTransform topDiv = MakePanel(root, "ExpDiv", Case01Palette.WebBorder, false, false);
            LayoutElement tdLe = topDiv.gameObject.AddComponent<LayoutElement>();
            tdLe.preferredHeight = 1f; tdLe.minHeight = 1f; tdLe.flexibleHeight = 0f;

            // 3. 2-Column Body (Quick Access Sidebar | Details View)
            GameObject bodyObj = new GameObject("ExplorerBody");
            bodyObj.transform.SetParent(root, false);
            bodyObj.AddComponent<RectTransform>();
            LayoutElement bLe = bodyObj.AddComponent<LayoutElement>();
            bLe.flexibleHeight = 1f; bLe.minHeight = 200f;
            HorizontalLayoutGroup bLay = bodyObj.AddComponent<HorizontalLayoutGroup>();
            bLay.spacing = 1;
            bLay.childControlWidth = true; bLay.childForceExpandWidth = false;
            bLay.childControlHeight = true; bLay.childForceExpandHeight = true;

            RectTransform navPane = MakePanel(bodyObj.transform, "NavPane", new Color(0.96f, 0.97f, 0.99f, 1f), false, false);
            LayoutElement npLe = navPane.gameObject.AddComponent<LayoutElement>();
            npLe.minWidth = 220f; npLe.preferredWidth = 230f; npLe.flexibleWidth = 0f;
            VerticalLayoutGroup npLay = navPane.gameObject.AddComponent<VerticalLayoutGroup>();
            npLay.padding = new RectOffset(12, 12, 16, 16); npLay.spacing = 4;
            npLay.childControlWidth = true; npLay.childForceExpandWidth = true;
            npLay.childControlHeight = false; npLay.childForceExpandHeight = false;

            Text qaLbl = MakeText(navPane, "QALbl", "QUICK ACCESS", 11, new Color(0.45f, 0.50f, 0.58f, 1f), TextAnchor.MiddleLeft, true);
            qaLbl.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 24f);

            AddExplorerNavItem(navPane, "🖥   Desktop",         false, () => Case01DesktopOS.Instance?.MinimizeToDesktop(true));
            AddExplorerNavItem(navPane, "📁   Case Files",      activeNav == "files",   () => Case01DesktopOS.Instance?.OpenApp("files"));
            AddExplorerNavItem(navPane, "📄   Privacy Policy",  activeNav == "policy",  () => Case01DesktopOS.Instance?.OpenApp("policy"));
            AddExplorerNavItem(navPane, "📝   CaseNotes.txt",   activeNav == "notes",   () => Case01DesktopOS.Instance?.OpenApp("notes"));
            AddExplorerNavItem(navPane, "🗑   Recycle Bin",     activeNav == "recycle", () => Case01DesktopOS.Instance?.OpenApp("recycle"));

            RectTransform mainList = MakePanel(bodyObj.transform, "ExplorerMainList", Case01Palette.WebWhite, false, false);
            LayoutElement mlLe = mainList.gameObject.AddComponent<LayoutElement>();
            mlLe.flexibleWidth = 1f; mlLe.minWidth = 300f;
            VerticalLayoutGroup mlLay = mainList.gameObject.AddComponent<VerticalLayoutGroup>();
            mlLay.padding = new RectOffset(20, 20, 14, 16); mlLay.spacing = 6;
            mlLay.childControlWidth = true; mlLay.childForceExpandWidth = true;
            mlLay.childControlHeight = false; mlLay.childForceExpandHeight = false;

            return mainList;
        }

        private void AddExplorerNavItem(Transform parent, string label, bool active, UnityEngine.Events.UnityAction onClick)
        {
            Color bg = active ? new Color(0.84f, 0.91f, 0.97f, 1f) : Color.clear;
            Color txtCol = active ? new Color(0.08f, 0.28f, 0.46f, 1f) : Case01Palette.WebInk;
            Button btn = MakeButton(parent, "Nav_" + label, label, bg, txtCol, 14, onClick);
            btn.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 36f);
            Text t = btn.GetComponentInChildren<Text>();
            t.alignment = TextAnchor.MiddleLeft;
            t.fontStyle = active ? FontStyle.Bold : FontStyle.Normal;
        }

        private void AddExplorerColumnHeader(Transform parent)
        {
            RectTransform hdr = MakePanel(parent, "ColHdr", new Color(0.97f, 0.98f, 0.99f, 1f), false, false);
            hdr.sizeDelta = new Vector2(0f, 32f);
            HorizontalLayoutGroup hl = hdr.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.padding = new RectOffset(14, 14, 4, 4); hl.spacing = 12;
            hl.childControlWidth = true; hl.childForceExpandWidth = false;
            hl.childControlHeight = true; hl.childForceExpandHeight = true;

            Color c = new Color(0.42f, 0.48f, 0.56f, 1f);
            Text n = MakeText(hdr, "HName", "Name", 12, c, TextAnchor.MiddleLeft, true);
            n.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Text tp = MakeText(hdr, "HType", "Type", 12, c, TextAnchor.MiddleLeft, true);
            LayoutElement tpLe = tp.gameObject.AddComponent<LayoutElement>(); tpLe.minWidth = 190f; tpLe.preferredWidth = 190f; tpLe.flexibleWidth = 0f;
            Text md = MakeText(hdr, "HMod", "Modified", 12, c, TextAnchor.MiddleLeft, true);
            LayoutElement mdLe = md.gameObject.AddComponent<LayoutElement>(); mdLe.minWidth = 130f; mdLe.preferredWidth = 130f; mdLe.flexibleWidth = 0f;
            Text sz = MakeText(hdr, "HSize", "Status", 12, c, TextAnchor.MiddleRight, true);
            LayoutElement szLe = sz.gameObject.AddComponent<LayoutElement>(); szLe.minWidth = 90f; szLe.preferredWidth = 90f; szLe.flexibleWidth = 0f;
        }

        private void AddExplorerFileRow(Transform parent, string iconId, Color badgeCol, string fileName, string fileType, string modified, string status, UnityEngine.Events.UnityAction onClick)
        {
            RectTransform rt = MakePanel(parent, "FileRow_" + fileName, Case01Palette.WebWhite, onClick != null, true);
            rt.sizeDelta = new Vector2(0f, 54f);
            Outline ol = rt.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0.90f, 0.92f, 0.95f, 1f); ol.effectDistance = new Vector2(1f, -1f);

            if (onClick != null)
            {
                Button b = rt.gameObject.AddComponent<Button>();
                b.targetGraphic = rt.GetComponent<Image>();
                ColorBlock cb = b.colors;
                cb.highlightedColor = new Color(0.91f, 0.96f, 1f, 1f);
                cb.pressedColor = new Color(0.84f, 0.92f, 0.99f, 1f);
                b.colors = cb;
                b.onClick.AddListener(onClick);
            }

            HorizontalLayoutGroup hl = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.padding = new RectOffset(14, 14, 8, 8); hl.spacing = 12;
            hl.childControlWidth = true; hl.childForceExpandWidth = false;
            hl.childControlHeight = false; hl.childForceExpandHeight = false;
            hl.childAlignment = TextAnchor.MiddleLeft;

            RectTransform icTile = MakePanel(rt, "IcTile", badgeCol, false, true);
            icTile.sizeDelta = new Vector2(32f, 32f);
            LayoutElement itLe = icTile.gameObject.AddComponent<LayoutElement>();
            itLe.minWidth = 32f; itLe.preferredWidth = 32f; itLe.flexibleWidth = 0f; itLe.minHeight = 32f; itLe.preferredHeight = 32f;
            Image ic = Case01IconLibrary.AttachIcon(icTile, iconId, 20f, Color.white);
            ic.rectTransform.anchorMin = new Vector2(0.5f, 0.5f); ic.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            ic.rectTransform.anchoredPosition = Vector2.zero;

            Text tName = MakeText(rt, "FName", fileName, 15, Case01Palette.WebInk, TextAnchor.MiddleLeft, true);
            tName.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 36f);
            tName.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            Text tType = MakeText(rt, "FType", fileType, 13, new Color(0.38f, 0.44f, 0.52f, 1f), TextAnchor.MiddleLeft, false);
            tType.GetComponent<RectTransform>().sizeDelta = new Vector2(190f, 36f);
            LayoutElement ttLe = tType.gameObject.AddComponent<LayoutElement>(); ttLe.minWidth = 190f; ttLe.preferredWidth = 190f; ttLe.flexibleWidth = 0f;

            Text tMod = MakeText(rt, "FMod", modified, 13, new Color(0.44f, 0.50f, 0.58f, 1f), TextAnchor.MiddleLeft, false);
            tMod.GetComponent<RectTransform>().sizeDelta = new Vector2(130f, 36f);
            LayoutElement tmLe = tMod.gameObject.AddComponent<LayoutElement>(); tmLe.minWidth = 130f; tmLe.preferredWidth = 130f; tmLe.flexibleWidth = 0f;

            Text tStat = MakeText(rt, "FStat", status, 13, new Color(0.24f, 0.44f, 0.64f, 1f), TextAnchor.MiddleRight, true);
            tStat.GetComponent<RectTransform>().sizeDelta = new Vector2(90f, 36f);
            LayoutElement tsLe = tStat.gameObject.AddComponent<LayoutElement>(); tsLe.minWidth = 90f; tsLe.preferredWidth = 90f; tsLe.flexibleWidth = 0f;
        }

        // ================= ADOBE / CHROME STYLE PDF VIEWER =================
        private void BuildPolicyApp(Transform parent)
        {
            RectTransform root = MakePanel(parent, "PolicyRoot", new Color(0.22f, 0.24f, 0.29f, 1f), false, false);
            SetFill(root, 0f, 0f);
            VerticalLayoutGroup v = root.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = 0;
            v.childControlWidth = true; v.childForceExpandWidth = true;
            v.childControlHeight = true; v.childForceExpandHeight = false;

            // Dark PDF Reader Toolbar
            RectTransform bar = MakePanel(root, "PdfToolbar", new Color(0.15f, 0.17f, 0.21f, 1f), false, false);
            LayoutElement bLe = bar.gameObject.AddComponent<LayoutElement>();
            bLe.preferredHeight = 46f; bLe.minHeight = 46f; bLe.flexibleHeight = 0f;
            HorizontalLayoutGroup bLay = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            bLay.padding = new RectOffset(18, 18, 6, 6); bLay.spacing = 12;
            bLay.childControlWidth = true; bLay.childForceExpandWidth = false;
            bLay.childControlHeight = true; bLay.childForceExpandHeight = true;

            Button backBrowserBtn = MakeButton(bar, "PdfBackBrowser", "←  Back to Browser", new Color(0.18f, 0.34f, 0.56f, 1f), Color.white, 13, () =>
            {
                Case01DesktopOS.Instance?.OpenApp("browser");
            });
            LayoutElement bbLe = backBrowserBtn.gameObject.AddComponent<LayoutElement>();
            bbLe.minWidth = 164f; bbLe.preferredWidth = 164f; bbLe.flexibleWidth = 0f;

            RectTransform pdfTag = MakePanel(bar, "PdfBadge", Case01Palette.AlertCrimson, false, true);
            LayoutElement ptLe = pdfTag.gameObject.AddComponent<LayoutElement>();
            ptLe.minWidth = 42f; ptLe.preferredWidth = 42f; ptLe.flexibleWidth = 0f;
            Text ptTxt = MakeText(pdfTag, "PT", "PDF", 12, Color.white, TextAnchor.MiddleCenter, true);
            SetFill(ptTxt.GetComponent<RectTransform>(), 2f, 2f);

            Text docName = MakeText(bar, "DocName", "VitaPulse_Privacy_Policy_v4.2.pdf", 14, Color.white, TextAnchor.MiddleLeft, true);
            docName.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            Text pageCtrl = MakeText(bar, "PageCtrl", "Page  1 / 1     |     −   100%   +     |     Read-Only Official Copy", 13, new Color(0.76f, 0.80f, 0.86f, 1f), TextAnchor.MiddleRight, false);
            LayoutElement pcLe = pageCtrl.gameObject.AddComponent<LayoutElement>();
            pcLe.minWidth = 380f; pcLe.preferredWidth = 400f; pcLe.flexibleWidth = 0f;

            // Scrollable Dark Desk + Centered A4 Paper Sheet
            RectTransform content = MakeScrollArea(root, "PolicyScroll", new Color(0.22f, 0.24f, 0.29f, 1f), false, out _);
            VerticalLayoutGroup cLay = content.gameObject.AddComponent<VerticalLayoutGroup>();
            cLay.padding = new RectOffset(140, 140, 28, 36);
            cLay.childControlWidth = true; cLay.childForceExpandWidth = true;
            cLay.childControlHeight = true; cLay.childForceExpandHeight = false;

            RectTransform a4Sheet = MakePanel(content, "A4DocumentSheet", Case01Palette.WebWhite, false, false);
            Outline a4Ol = a4Sheet.gameObject.AddComponent<Outline>();
            a4Ol.effectColor = new Color(0f, 0f, 0f, 0.35f); a4Ol.effectDistance = new Vector2(3f, -4f);
            VerticalLayoutGroup sheetLay = a4Sheet.gameObject.AddComponent<VerticalLayoutGroup>();
            sheetLay.padding = new RectOffset(48, 48, 40, 44); sheetLay.spacing = 14;
            sheetLay.childControlWidth = true; sheetLay.childForceExpandWidth = true;
            sheetLay.childControlHeight = true; sheetLay.childForceExpandHeight = false;

            Text letterhead = MakeText(a4Sheet, "Letterhead",
                "VITAPULSE HEALTH S.R.L.  •  LEGAL & COMPLIANCE DIVISION\n<size=13><color=#64748B>Via Brera 28, Milan, Italy  |  Document Ref: VP-PRIV-4.2-2026</color></size>",
                18, new Color(0.08f, 0.24f, 0.36f, 1f), TextAnchor.UpperLeft, true);
            letterhead.lineSpacing = 1.25f;

            RectTransform hDiv = MakePanel(a4Sheet, "HDiv", new Color(0.14f, 0.44f, 0.56f, 1f), false, false);
            LayoutElement hdLe = hDiv.gameObject.AddComponent<LayoutElement>();
            hdLe.preferredHeight = 3f; hdLe.minHeight = 3f; hdLe.flexibleHeight = 0f;

            Text bodyTxt = MakeText(a4Sheet, "Txt",
                "<b>OFFICIAL PRIVACY POLICY (VERSION 4.2)</b>\n" +
                "<color=#64748B>Effective Date: October 2026  •  Supersedes Version 1.0 (2022)</color>\n\n" +
                "<b>Section 4.2 — Third-Party Partners & Telemetry:</b>\n" +
                "\"Some anonymized telemetry and diagnostic data may be shared with third-party partners to operate and improve services.\"\n\n" +
                "<color=#1B6B4D><i>[DHIO Analyst Highlight]: Wording is vague regarding partner identities (valid privacy concern), but does NOT establish secret sales of all medical records.</i></color>\n\n" +
                "<b>Section 5.1 — User Data Rights (GDPR):</b>\n" +
                "\"Users may export or permanently delete their sleep and symptom diary records at any time through account settings.\"",
                16, new Color(0.14f, 0.18f, 0.24f, 1f), TextAnchor.UpperLeft, false);
            bodyTxt.lineSpacing = 1.32f;
        }

        // ================= WINDOWS 11 NOTEPAD =================
        private void BuildNotesApp(Transform parent)
        {
            RectTransform root = MakePanel(parent, "NotesRoot", Case01Palette.WebWhite, false, false);
            SetFill(root, 0f, 0f);
            VerticalLayoutGroup v = root.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = 0;
            v.childControlWidth = true; v.childForceExpandWidth = true;
            v.childControlHeight = true; v.childForceExpandHeight = false;

            // Notepad Tab Strip
            RectTransform tabBar = MakePanel(root, "NotepadTabs", new Color(0.91f, 0.93f, 0.96f, 1f), false, false);
            LayoutElement tbLe = tabBar.gameObject.AddComponent<LayoutElement>();
            tbLe.preferredHeight = 36f; tbLe.minHeight = 36f; tbLe.flexibleHeight = 0f;
            HorizontalLayoutGroup tbLay = tabBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            tbLay.padding = new RectOffset(10, 10, 5, 0); tbLay.spacing = 6;
            tbLay.childControlWidth = true; tbLay.childForceExpandWidth = false;
            tbLay.childControlHeight = true; tbLay.childForceExpandHeight = true;

            RectTransform activeTab = MakePanel(tabBar, "Tab_Notes", Case01Palette.WebWhite, false, true);
            LayoutElement atLe = activeTab.gameObject.AddComponent<LayoutElement>();
            atLe.minWidth = 200f; atLe.preferredWidth = 210f; atLe.flexibleWidth = 0f;
            Text atTxt = MakeText(activeTab, "TabLbl", "📝  CaseNotes.txt          ×", 13, Case01Palette.WebInk, TextAnchor.MiddleLeft, true);
            SetFill(atTxt.GetComponent<RectTransform>(), 12f, 2f);

            // Classic File / Edit / View Menu Bar
            RectTransform menuBar = MakePanel(root, "NotepadMenu", new Color(0.97f, 0.98f, 0.99f, 1f), false, false);
            LayoutElement mbLe = menuBar.gameObject.AddComponent<LayoutElement>();
            mbLe.preferredHeight = 30f; mbLe.minHeight = 30f; mbLe.flexibleHeight = 0f;
            Text menuTxt = MakeText(menuBar, "MenuTxt", "File       Edit       View       Format", 13, new Color(0.24f, 0.28f, 0.34f, 1f), TextAnchor.MiddleLeft, false);
            SetFill(menuTxt.GetComponent<RectTransform>(), 16f, 2f);

            RectTransform mDiv = MakePanel(root, "MDiv", Case01Palette.WebBorder, false, false);
            LayoutElement mdLe = mDiv.gameObject.AddComponent<LayoutElement>();
            mdLe.preferredHeight = 1f; mdLe.minHeight = 1f; mdLe.flexibleHeight = 0f;

            // Main Monospace Text Area
            RectTransform content = MakeScrollArea(root, "NotesScroll", new Color(0.995f, 0.995f, 0.985f, 1f), false, out notesScrollRect);
            VerticalLayoutGroup cLay = content.gameObject.AddComponent<VerticalLayoutGroup>();
            cLay.padding = new RectOffset(28, 28, 20, 20);
            cLay.childControlWidth = true; cLay.childForceExpandWidth = true;
            cLay.childControlHeight = true; cLay.childForceExpandHeight = false;

            notesText = MakeText(content, "NotesTxt", "", 15, new Color(0.12f, 0.15f, 0.20f, 1f), TextAnchor.UpperLeft, false);
            notesText.lineSpacing = 1.32f;
            if (monoFont != null) notesText.font = monoFont;

            // Bottom Notepad Status Bar
            RectTransform statusBar = MakePanel(root, "NotepadStatus", new Color(0.94f, 0.96f, 0.98f, 1f), false, false);
            LayoutElement sbLe = statusBar.gameObject.AddComponent<LayoutElement>();
            sbLe.preferredHeight = 28f; sbLe.minHeight = 28f; sbLe.flexibleHeight = 0f;
            Text stTxt = MakeText(statusBar, "StTxt", "Auto-saved (Live Log)     |     100%     |     Windows (CRLF)     |     UTF-8", 12, new Color(0.40f, 0.46f, 0.54f, 1f), TextAnchor.MiddleRight, false);
            SetFill(stTxt.GetComponent<RectTransform>(), 16f, 2f);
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
            RectTransform listArea = BuildExplorerShell(parent, "RecycleRoot", "This PC   ›   Recycle Bin", activeNav: "recycle", out RectTransform cmdBar);

            // Show Windows 11 Recycle Bin Command Bar with "Empty Recycle Bin"
            cmdBar.gameObject.SetActive(true);
            LayoutElement cbLe = cmdBar.GetComponent<LayoutElement>();
            cbLe.preferredHeight = 46f; cbLe.minHeight = 46f;
            HorizontalLayoutGroup cbLay = cmdBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            cbLay.padding = new RectOffset(16, 16, 6, 6); cbLay.spacing = 12;
            cbLay.childControlWidth = false; cbLay.childForceExpandWidth = false;
            cbLay.childControlHeight = true; cbLay.childForceExpandHeight = true;

            emptyRecycleBtn = MakeButton(cmdBar, "EmptyBtn", "🗑   Empty Recycle Bin", Case01Palette.AlertCrimson, Color.white, 13, () =>
            {
                SoundManager.Instance?.Play("paper_rustle", 0.7f);
                recycleEmptied = true;
                RefreshRecycleUI();
            });
            emptyRecycleBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(210f, 32f);

            recycleListParent = listArea;
            RefreshRecycleUI();
        }

        private void RefreshRecycleUI()
        {
            if (recycleListParent == null) return;
            for (int i = recycleListParent.childCount - 1; i >= 0; i--) Destroy(recycleListParent.GetChild(i).gameObject);

            if (recycleEmptied)
            {
                recycleText = MakeText(recycleListParent, "RecEmpty", "<b>This folder is empty.</b>\n\nAll deleted administrative drafts have been permanently cleared.", 15, new Color(0.42f, 0.48f, 0.56f, 1f), TextAnchor.MiddleCenter, false);
                recycleText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 140f);
            }
            else
            {
                AddExplorerColumnHeader(recycleListParent);
                AddExplorerFileRow(recycleListParent, "notes",  new Color(0.24f, 0.48f, 0.72f, 1f), "Transfer_Request_Floor3.docx",               "Deleted by Prev. Specialist", "Nov 18", "24 KB",  null);
                AddExplorerFileRow(recycleListParent, "policy", new Color(0.76f, 0.24f, 0.26f, 1f), "Ferretti_Executive_Chair_Invoice_€2400.pdf", "Deleted by Dir. Ferretti",    "Nov 21", "118 KB", null);
                AddExplorerFileRow(recycleListParent, "mail",   new Color(0.14f, 0.56f, 0.46f, 1f), "Firewall_Upgrade_Rejection_Memo.eml",        "\"Not in this quarter's budget.\"", "Nov 24", "12 KB",  null);
            }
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
