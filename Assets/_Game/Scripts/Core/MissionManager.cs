using System;
using UnityEngine;

namespace HealthFiles
{
    /// <summary>
    /// WP3: Central mission state machine connecting WP2's 3D office interactions to WP3 (Alex),
    /// WP4 (Sofia), and WP5 (Daniel + Final Board).
    /// </summary>
    public class MissionManager : MonoBehaviour
    {
        public static MissionManager Instance { get; private set; }

        [SerializeField] private MissionState currentState = MissionState.Prologue_SupervisorCall;

        public MissionState CurrentState => currentState;
        public int CurrentDay { get; private set; } = 1;
        public bool HasCompletedDay1Commute { get; private set; }
        public bool LastObjectionAdvancedRound { get; private set; }

        private int alexObjectionRound = 1;
        private int alexObjectionMistakes;

        public event Action<MissionState, string> OnMissionChanged;
        public event Action<string> OnStatusMessage;
        // (speakerName, portraitKey, text, allowObjection)
        public event Action<string, string, string, bool> OnPhoneCallRequested;
        public event Action OnAlexComputerOpened;
        public event Action OnMailLogOpened;
        public event Action OnManualOpened;
        public event Action OnAlexLetterOpened;
        public event Action<string> OnExtraLetterOpened;
        public event Action<string> OnBookOpened; // "manual", "myths", "privacy", "coffee"
        public event Action OnPrinterJamOpened;
        public event Action<string> OnObjectionSplash;
        public event Action OnCase01Completed;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            // Auto-bootstrap modular Case 01 & shared cross-day systems so existing scenes work without manual prefab edits
            if (GetComponent<CampaignStateManager>() == null) gameObject.AddComponent<CampaignStateManager>();
            if (GetComponent<DayBriefingAndTvOverlay>() == null) gameObject.AddComponent<DayBriefingAndTvOverlay>();
            if (GetComponent<Day0TutorialController>() == null) gameObject.AddComponent<Day0TutorialController>();
            if (GetComponent<DirectorFerretti3D>() == null) gameObject.AddComponent<DirectorFerretti3D>();
            if (GetComponent<Case01PerformanceOptimizer>() == null) gameObject.AddComponent<Case01PerformanceOptimizer>();
            if (GetComponent<Case01AudioSynth>() == null) gameObject.AddComponent<Case01AudioSynth>();
            if (GetComponent<Case01ShiftManager>() == null) gameObject.AddComponent<Case01ShiftManager>();
            if (GetComponent<Case01BreachMinigame>() == null) gameObject.AddComponent<Case01BreachMinigame>();
            if (GetComponent<Case01DesktopApps>() == null) gameObject.AddComponent<Case01DesktopApps>();
            if (GetComponent<Case01ThreatController>() == null) gameObject.AddComponent<Case01ThreatController>();
            if (GetComponent<Case01WorkstationUI>() == null) gameObject.AddComponent<Case01WorkstationUI>();
            if (GetComponent<Case01DesktopOS>() == null) gameObject.AddComponent<Case01DesktopOS>();
            if (GetComponent<Case01HardwarePanel>() == null) gameObject.AddComponent<Case01HardwarePanel>();
            if (GetComponent<OfficeWorldEnricher>() == null) gameObject.AddComponent<OfficeWorldEnricher>();
            if (GetComponent<DayTransitionController>() == null) gameObject.AddComponent<DayTransitionController>();
            if (GetComponent<Day1IntroController>() == null) gameObject.AddComponent<Day1IntroController>();
        }

        private void Start()
        {
            SetState(MissionState.Prologue_SupervisorCall);
            if (Day1IntroController.Instance == null)
            {
                NotifyStatus("Your phone is ringing.");
            }
        }

        /// <summary>
        /// Main entry point called by WP2's InteractableObject whenever the player clicks a 3D object.
        /// Frozen Interactable IDs:
        /// - bookshelf_manual
        /// - desk_phone
        /// - desk_mail_log
        /// - cabinet_drawer_1 / cabinet_drawer_2 / cabinet_drawer_3
        /// - cabinet_alex_letter
        /// - desk_computer
        /// - printer_daniel
        /// - evidence_board
        /// </summary>
        public void HandleInteractableClicked(string interactableId)
        {
            // The desk clipboard is the Daily Brief on Days 1-4 (works in every day's flow).
            if (interactableId == "desk_mail_log")
            {
                if (OfficeAtmosphereController.Instance != null && !OfficeAtmosphereController.Instance.IsOfficeCeilingLightOn)
                {
                    NotifyStatus("The office is dark: switch on the ceiling lights first (turn left, next to the door).");
                    return;
                }
                if (DailyBriefClipboard.HasBrief)
                {
                    DailyBriefClipboard.Instance.Open();
                    return;
                }
                if (CampaignStateManager.Instance != null && CampaignStateManager.Instance.ActiveDay >= 1)
                {
                    NotifyStatus("Today's brief isn't ready on your desk yet.");
                    return;
                }
            }
            // Day 4 (Final Day): while the final day runs, the phone, board, computer and door open its steps.
            if (HealthFiles.Day4.FinalDayController.Instance != null &&
                HealthFiles.Day4.FinalDayController.Instance.TryHandleInteractable(interactableId)) return;
            // WP5 (Daniel, Case 03): while Daniel's case runs, the desk phone and the manual open his steps.
            if (HealthFiles.WP5.DanielCaseController.Instance != null &&
                HealthFiles.WP5.DanielCaseController.Instance.TryHandleInteractable(interactableId)) return;
            
            // WP4 (Sofia, Case 02): while Sofia's case runs, the desk phone, computer and manual open her steps.
            if (HealthFiles.WP4.SofiaCaseController.Instance != null &&
                HealthFiles.WP4.SofiaCaseController.Instance.TryHandleInteractable(interactableId)) return;

            // Day 0 (Monday Tutorial): while Day 0 orientation runs, intercept 3D clicks for tour/manual/quiz/File 1.
            if (Day0TutorialController.Instance != null &&
                Day0TutorialController.Instance.TryHandleInteractable(interactableId)) return;

            switch (interactableId)
            {
                case "bookshelf_manual":
                    HandleBookshelfClick();
                    break;
                case "book_easter_myths":
                    SoundManager.Instance?.Play("paper_rustle", 0.8f);
                    OnBookOpened?.Invoke("myths");
                    break;
                case "book_easter_privacy":
                    SoundManager.Instance?.Play("paper_rustle", 0.8f);
                    OnBookOpened?.Invoke("privacy");
                    break;
                case "book_easter_coffee":
                    SoundManager.Instance?.Play("paper_rustle", 0.8f);
                    OnBookOpened?.Invoke("coffee");
                    break;
                case "desk_phone":
                    HandlePhoneClick();
                    break;
                case "desk_mail_log":
                    SoundManager.Instance?.Play("paper_rustle", 0.8f);
                    OnMailLogOpened?.Invoke();
                    break;
                case "cabinet_alex_letter":
                    HandleAlexEnvelopeClick();
                    break;
                case "cabinet_letter_citizen_funny":
                case "cabinet_letter_citizen_detox":
                    SoundManager.Instance?.Play("paper_rustle", 0.8f);
                    OnExtraLetterOpened?.Invoke(interactableId);
                    break;
                case "drawer_it_cheatcard":
                    Case01AudioSynth.Instance?.PlayDiscrepancyMatch();
                    Case01ShiftManager.Instance?.GrantBreachCheatCard();
                    OfficeWorldEnricher.Instance?.MarkDrawerItemCollected("drawer_it_cheatcard");
                    NotifyStatus("Marco's cheat sheet: you'll have 4 extra seconds in every hack fight.");
                    break;
                case "drawer_espresso_pod":
                    if (Case01ShiftManager.Instance != null)
                    {
                        var (taken, msg) = Case01ShiftManager.Instance.ActivateOrPocketCoffeeFromDrawer();
                        if (taken) OfficeWorldEnricher.Instance?.MarkDrawerItemCollected("drawer_espresso_pod");
                        NotifyStatus(msg);
                    }
                    else
                    {
                        Case01AudioSynth.Instance?.PlayFocusBoost();
                        OfficeWorldEnricher.Instance?.MarkDrawerItemCollected("drawer_espresso_pod");
                        NotifyStatus("Pocket Coffee. Good for one quick boost.");
                    }
                    break;
                case "drawer_prev_note":
                    SoundManager.Instance?.Play("paper_rustle", 0.8f);
                    PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Privacy, 5);
                    Case01DesktopApps.Instance?.AppendCaseNote("Old note in Drawer B-03: \"Watch for copycat websites. And check what's plugged into your PC.\"");
                    OfficeWorldEnricher.Instance?.MarkDrawerItemCollected("drawer_prev_note");
                    NotifyStatus("An old note: \"Always keep Defender up to date.\"");
                    break;
                case "cabinet_drawer_1":
                case "cabinet_drawer_2":
                case "cabinet_drawer_3":
                case "desk_lamp":
                case "desk_coffee":
                case "office_water_cooler":
                case "desk_trash_can":
                case "office_window":
                    // Handled visually & audibly by WP2 SlidingDrawer / OfficePropInteractions.
                    break;
                case "desk_computer":
                    HandleComputerClick();
                    break;
                case "desk_pc_tower":
                    if (Case01DesktopOS.Instance != null && (Case01DesktopOS.Instance.IsOpen || Case01DesktopOS.Instance.IsTransitioning))
                        break;
                    if (Case01HardwarePanel.Instance != null)
                    {
                        Case01HardwarePanel.Instance.OpenPanel();
                    }
                    else
                    {
                        SoundManager.Instance?.Play("ui_click", 0.7f);
                        NotifyStatus("Your work computer.");
                    }
                    break;
                case "pc_rear_lan":
                case "pc_rear_hdmi":
                case "pc_rear_crypto_usb":
                case "pc_rear_rogue_usb":
                case "pc_rear_audio":
                case "pc_rear_psu":
                    Case01HardwarePanel.Instance?.HandleRearInteractable(interactableId);
                    break;
                case "printer_daniel":
                    HandlePrinterClick();
                    break;
                case "evidence_board":
                    HandleEvidenceBoardClick();
                    break;
                case "office_door":
                    HandleOfficeDoorClick();
                    break;
                case "office_light_switch":
                    OfficeAtmosphereController.Instance?.ToggleOfficeCeilingLights();
                    break;
                default:
                    NotifyStatus($"Inspected: {interactableId}");
                    break;
            }
        }

        private void HandleBookshelfClick()
        {
            if (DailyBriefClipboard.IsPending && currentState <= MissionState.Prologue_FindManual)
            {
                NotifyStatus("Read today's brief first. It's the clipboard on your desk.");
                return;
            }
            if (currentState == MissionState.Prologue_SupervisorCall)
            {
                NotifyStatus("Your phone is ringing. Answer it first.");
                return;
            }

            SoundManager.Instance?.Play("paper_rustle", 0.8f);
            if (currentState == MissionState.Prologue_FindManual)
            {
                EvidenceManager.Instance.AddEvidence("manual_guide");
                SoundManager.Instance?.Play("evidence_unlock", 0.7f);
                PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Navigation, 8);
                SetState(MissionState.Alex_AnswerFirstCall);
                NotifyStatus("Got the Manual. The phone is ringing.");
            }
            OnManualOpened?.Invoke();
            OnBookOpened?.Invoke("manual");
        }

        private void HandlePhoneClick()
        {
            if (DailyBriefClipboard.IsPending)
            {
                NotifyStatus("Read today's brief first. It's the clipboard on your desk.");
                return;
            }
            if (Day1IntroController.Instance != null && Day1IntroController.Instance.IsBlockingPhone)
            {
                string blockMsg = Day1IntroController.Instance.IsWaitingForMorningNews
                    ? "Desk telephone is quiet for now — check today's breaking headlines on your Office Computer first."
                    : "Desk telephone is quiet for now — power on your workstation PC first.";
                NotifyStatus(blockMsg);
                return;
            }

            switch (currentState)
            {
                case MissionState.Prologue_SupervisorCall:
                {
                    string supText =
                        "\"Good morning. You've seen the news about VitaPulse. It's on your desk now.\n\n" +
                        "Grab the Investigation Manual from the bookshelf on your right first.\"";
                    OnPhoneCallRequested?.Invoke("Director Elena Ferretti  •  EXT. 5001", "supervisor", supText, false);
                    SetState(MissionState.Prologue_FindManual);
                    break;
                }

                case MissionState.Prologue_FindManual:
                    NotifyStatus("The Manual is on the bookshelf.");
                    break;

                case MissionState.Alex_AnswerFirstCall:
                {
                    string alexIntro = DialogueManager.Instance.GetLine("alex", "intro");
                    OnPhoneCallRequested?.Invoke("Alex Moretti  •  +39 347 812 4092", "alex", alexIntro, false);
                    SetState(MissionState.Alex_FindHiddenLetter);
                    break;
                }

                case MissionState.Alex_FindHiddenLetter:
                {
                    string alexHint = DialogueManager.Instance.GetLine("alex", "hint");
                    OnPhoneCallRequested?.Invoke("Alex Moretti  •  +39 347 812 4092", "alex", alexHint, false);
                    break;
                }

                case MissionState.Alex_InspectBlogAndPolicy:
                {
                    var sm = Case01ShiftManager.Instance;
                    if (sm != null && sm.Phase == ShiftPhase.WaitingSupervisorCall1)
                    {
                        string msg =
                            "\"Good start. The next batch has copycat download sites. " +
                            "Click the padlock next to the address. If the certificate doesn't match the site, it's fake.\"";
                        OnPhoneCallRequested?.Invoke("Director Elena Ferretti  •  EXT. 5001", "supervisor", msg, false);
                        sm.ResolvePendingSupervisorCall();
                        DailyBriefClipboard.Instance?.SetNewToday("Click the padlock next to a web address. If the certificate doesn't match the site, it's fake.");
                    }
                    else if (sm != null && sm.Phase == ShiftPhase.WaitingSupervisorCall2)
                    {
                        string msg =
                            "\"Alex's blog just passed 150,000 shares. Last batch: some sites quote medical studies. " +
                            "Look every study code up. And remember, sharing data isn't the same as selling it.\"";
                        OnPhoneCallRequested?.Invoke("Director Elena Ferretti  •  EXT. 5001", "supervisor", msg, false);
                        sm.ResolvePendingSupervisorCall();
                        DailyBriefClipboard.Instance?.SetNewToday("Look up every study code in the EU trial database. Sharing data isn't selling records.");
                    }
                    else
                    {
                        string alexHint = DialogueManager.Instance.GetLine("alex", "hint", randomize: true);
                        OnPhoneCallRequested?.Invoke("Alex Moretti  •  +39 347 812 4092", "alex", alexHint, false);
                    }
                    break;
                }

                case MissionState.Alex_ObjectionCall:
                {
                    string prompt = alexObjectionRound == 2
                        ? "\"Fine, the blog is anonymous. But why would anyone make this up? Nobody gets paid for a warning.\""
                        : "\"So? That blog proves VitaPulse is selling everyone's medical records.\"";
                    OnPhoneCallRequested?.Invoke("Alex Moretti  •  +39 347 812 4092", "alex", prompt, true);
                    break;
                }

                case MissionState.Alex_PinPolicyClause:
                {
                    string clue = DialogueManager.Instance.GetLine("alex", "clue");
                    OnPhoneCallRequested?.Invoke("Alex Moretti  •  +39 347 812 4092", "alex", clue, false);
                    break;
                }

                case MissionState.Sofia_Ready when CampaignStateManager.Instance != null && CampaignStateManager.Instance.ActiveDay <= 1:
                    NotifyStatus("Nobody's calling. You're done for today, head home.");
                    break;

                case MissionState.Sofia_Ready:
                {
                    string sofiaIntro = DialogueManager.Instance.GetLine("sofia", "intro");
                    OnPhoneCallRequested?.Invoke("Incoming Call  •  +39 339 604 1825 (Sofia Romano)", "sofia", sofiaIntro, false);
                    break;
                }

                default:
                    NotifyStatus("Nobody's on the line.");
                    break;
            }
        }

        private void HandleAlexEnvelopeClick()
        {
            if (currentState < MissionState.Alex_FindHiddenLetter)
            {
                NotifyStatus("A letter from A. Moretti. Answer the phone first.");
                return;
            }

            SoundManager.Instance?.Play("paper_rustle", 0.85f);
            if (currentState == MissionState.Alex_FindHiddenLetter)
            {
                EvidenceManager.Instance.AddEvidence("letter_alex");
                CampaignStateManager.Instance?.CompleteObjective("d1_alex_call");
                SoundManager.Instance?.Play("evidence_unlock", 0.75f);
                PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Navigation, 12);
                SetState(MissionState.Alex_InspectBlogAndPolicy);
                Case01ShiftManager.Instance?.UnlockPreShiftReady();
                NotifyStatus("Alex's letter. Time to check those websites.");
            }
            // Physically remove the envelope from Drawer B-02 once collected so clicking inside doesn't reopen it
            GameObject env = GameObject.Find("AlexHiddenEnvelope");
            if (env != null && EvidenceManager.Instance.HasEvidence("letter_alex"))
            {
                env.SetActive(false);
            }
            OnAlexLetterOpened?.Invoke();
        }

        private void HandleComputerClick()
        {
            if (Case01HardwarePanel.Instance != null && (Case01HardwarePanel.Instance.IsRebooting || Case01HardwarePanel.Instance.IsPoweringOn)) return;
            var sm = Case01ShiftManager.Instance;
            if (sm != null && !sm.IsPcPoweredOn)
            {
                SoundManager.Instance?.Play("wrong_buzz", 0.35f);
                NotifyStatus("The computer is off. Check the back of the PC tower.");
                return;
            }
            if (sm != null && sm.IsPcBooting)
            {
                NotifyStatus("The computer is starting. Give it a few seconds.");
                return;
            }
            if (sm != null && !sm.IsDisplayCableConnected)
            {
                SoundManager.Instance?.Play("wrong_buzz", 0.55f);
                NotifyStatus("No signal. The monitor cable at the back of the PC is loose.");
                return;
            }
            if (Case01HardwarePanel.Instance != null && Case01HardwarePanel.Instance.IsOpen)
            {
                Case01HardwarePanel.Instance.NotifyExitedPCBackView();
            }
            // Always open the Office Computer Desktop UI so the monitor always feels alive & responsive!
            OnAlexComputerOpened?.Invoke();
        }

        private void HandlePrinterClick()
        {
            SoundManager.Instance?.Play("wrong_buzz", 0.45f);
            OnPrinterJamOpened?.Invoke();
        }

        private void HandleEvidenceBoardClick()
        {
            if (currentState == MissionState.Alex_PinPolicyClause)
            {
                EvidenceManager.Instance.AddEvidence("policy_42");
                bool hasBanner = EvidenceManager.Instance.HasEvidence("affiliate_link");
                if (hasBanner)
                {
                    EvidenceBoardVisual.Instance?.LinkEvidenceCards("policy_42", "affiliate_link");
                }
                CampaignStateManager.Instance?.CompleteObjective("d1_board_pin");
                if (CampaignStateManager.Instance != null && !CampaignStateManager.Instance.HasNpcOutcome("alex"))
                {
                    bool overtime = Case01ShiftManager.Instance != null && Case01ShiftManager.Instance.IsInOvertime;
                    CampaignStateManager.Instance.SetNpcOutcome("alex", alexObjectionMistakes <= 1);
                }

                SoundManager.Instance?.Play("evidence_unlock", 0.85f);
                PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Privacy, 12);
                SetState(MissionState.Sofia_Ready);
                OfficeWorldEnricher.Instance?.SetDoorBeaconActive(true);
                OnCase01Completed?.Invoke();
                NotifyStatus(hasBanner
                    ? "Pinned: Section 4.2 next to the NovaSleep ad. Same ad network on both sides... interesting. Case closed."
                    : "Pinned: Section 4.2. Case closed.");
            }
            else if (currentState == MissionState.FinalBoard_Ready)
            {
                NotifyStatus("The evidence board.");
            }
            else
            {
                NotifyStatus("Your evidence board. Clues get pinned here.");
            }
        }

        private void HandleOfficeDoorClick()
        {
            if (currentState < MissionState.Sofia_Ready)
            {
                SoundManager.Instance?.Play("wrong_buzz", 0.35f);
                NotifyStatus("Not yet. Finish today's case first.");
                return;
            }
            if (!HasCompletedDay1Commute)
            {
                DayTransitionController.Instance?.PlayEndOfDay1Sequence();
            }
            else
            {
                NotifyStatus("It's a new morning. Your phone is ringing.");
            }
        }

        public void BeginDay1FromDay0()
        {
            CurrentDay = 1;
            HasCompletedDay1Commute = false;
            CampaignStateManager.Instance?.SetActiveDay(1);
            Day1IntroController.Instance?.ForceCompleteForReplayOrDay2();
            OfficeAtmosphereController.Instance?.SetMorningDaylightImmediate();
            OfficeWorldEnricher.Instance?.SetDoorBeaconActive(false);

            if (CameraViewpointController.Instance != null)
            {
                CameraViewpointController.Instance.ClearTemporaryOverridePose();
                CameraViewpointController.Instance.JumpToViewpointImmediate("Desk");
            }

            var day1Goals = new (string id, string label)[]
            {
                ("d1_alex_call",   "Answer Alex's call and find his letter (Drawer B-02)"),
                ("d1_audit_shift", "Check all 9 VitaPulse websites"),
                ("d1_banner",      "Find the hidden ad on Alex's blog"),
                ("d1_objection",   "Show Alex the evidence"),
                ("d1_board_pin",   "Pin your findings on the Evidence Board")
            };

            System.Action startDay1Shift = () =>
            {
                SetState(MissionState.Alex_AnswerFirstCall);
                RingingPhoneEffect.Instance?.TriggerImmediateRing();
                NotifyStatus("Your phone is ringing.");
            };

            if (DayBriefingAndTvOverlay.Instance != null)
            {
                DayBriefingAndTvOverlay.Instance.ShowDayTitleCard(
                    1,
                    "Tuesday · Alex: The Hidden Letter",
                    "DAY 1: ALEX MORETTI",
                    () =>
                    {
                        DayBriefingAndTvOverlay.Instance.ShowMorningBriefing(
                            1,
                            "\"IS VITAPULSE SELLING YOUR DATA?\"",
                            "An anonymous blog says VitaPulse sells everyone's medical records. A man called Alex Moretti believes it, and he'll call you this morning. Check the facts, not the noise.",
                            day1Goals,
                            startDay1Shift,
                            "RETURN TO ROOM 504  →",
                            "Alex's letter came in this morning. It's in the filing cabinet, Drawer B-02.");
                    });
            }
            else
            {
                CampaignStateManager.Instance?.SetDayObjectives(1, day1Goals);
                startDay1Shift();
            }
        }

        public void CompleteDay1CommuteToDay2()
        {
            HasCompletedDay1Commute = true;
            CurrentDay = 2;
            Day0TutorialController.Instance?.ForceSkipDay0();
            DayBriefingAndTvOverlay.Instance?.ForceClose();
            CampaignStateManager.Instance?.SetActiveDay(2);
            Day1IntroController.Instance?.ForceCompleteForReplayOrDay2();
            OfficeWorldEnricher.Instance?.SetDoorBeaconActive(false);
            OnMissionChanged?.Invoke(currentState, GetObjectiveText(currentState));
        }

        public void RecordWrongBlogSelection()
        {
            SoundManager.Instance?.Play("wrong_buzz", 0.65f);
            PersonalizationManager.Instance?.RecordMistake(DhliDomain.Reliability, 6);
        }

        public bool CollectNovaSleepAffiliateBanner()
        {
            if (EvidenceManager.Instance == null) return false;
            bool added = EvidenceManager.Instance.AddEvidence("affiliate_link");
            CampaignStateManager.Instance?.CompleteObjective("d1_banner");
            if (added)
            {
                SoundManager.Instance?.Play("evidence_unlock", 0.85f);
                PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Reliability, 8);
                Case01DesktopApps.Instance?.AppendCaseNote("BLOG SIDEBAR AD (affiliate_link): Anti-VitaPulse panic blog runs a NovaSleep SAFE20 sponsor banner (Clickora Ad Network).");
                NotifyStatus("Saved: the NovaSleep ad on Alex's blog.");
            }
            return added;
        }

        public void CompleteAlexBlogInspection()
        {
            if (currentState != MissionState.Alex_InspectBlogAndPolicy)
                return;

            alexObjectionRound = 1;
            alexObjectionMistakes = 0;
            EvidenceManager.Instance.AddEvidence("blog_unverified");
            CampaignStateManager.Instance?.CompleteObjective("d1_audit_shift");
            SoundManager.Instance?.Play("evidence_unlock", 0.85f);
            PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Reliability, 15);
            SetState(MissionState.Alex_ObjectionCall);
            bool bannerFound = EvidenceManager.Instance != null && EvidenceManager.Instance.HasEvidence("affiliate_link");
            NotifyStatus(bannerFound
                ? "All nine websites checked. Time to call Alex back."
                : "All nine websites checked. Before you call Alex: who earns money from his blog? Look at its sponsored banner once more.");
        }

        /// <summary>
        /// Reusable Objection validation API for WP3 (Alex) and WP4 (Sofia).
        /// </summary>
        public bool TrySubmitObjection(string presentedEvidenceId, out string npcResponse, out string adaptiveHint)
        {
            adaptiveHint = string.Empty;
            LastObjectionAdvancedRound = false;

            if (currentState == MissionState.Alex_ObjectionCall)
            {
                if (alexObjectionRound == 1)
                {
                    if (presentedEvidenceId == "blog_unverified")
                    {
                        SoundManager.Instance?.Play("objection_sting", 0.9f);
                        OnObjectionSplash?.Invoke("OBJECTION!");
                        PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Reliability, 20);
                        string conceded = DialogueManager.Instance.GetLine("alex", "correct_answer", randomize: true, evidenceId: "blog_unverified");

                        if (EvidenceManager.Instance != null && EvidenceManager.Instance.HasEvidence("affiliate_link"))
                        {
                            alexObjectionRound = 2;
                            LastObjectionAdvancedRound = true;
                            npcResponse = $"Alex: \"{conceded}\"\n\nAlex: \"But why would anyone make this up? Nobody gets paid for a warning.\"";
                            NotifyStatus("He's not convinced yet.");
                            return false; // Keep call open for Round 2
                        }

                        string clue = DialogueManager.Instance.GetLine("alex", "clue", randomize: true, evidenceId: "policy_42");
                        npcResponse = $"Alex: \"{conceded}\"\n\nAlex: \"{clue}\"";
                        bool overtime = Case01ShiftManager.Instance != null && Case01ShiftManager.Instance.IsInOvertime;
                        CampaignStateManager.Instance?.SetNpcOutcome("alex", alexObjectionMistakes <= 1);
                        CampaignStateManager.Instance?.CompleteObjective("d1_objection");
                        SetState(MissionState.Alex_PinPolicyClause);
                        NotifyStatus("Alex gets it. Pin the evidence on the board.");
                        return true;
                    }
                    else
                    {
                        alexObjectionMistakes++;
                        SoundManager.Instance?.Play("wrong_buzz", 0.75f);
                        PersonalizationManager.Instance?.RecordMistake(DhliDomain.Reliability, 10);
                        CampaignStateManager.Instance?.AddRumor(6f, "Wrong Alex objection evidence");
                        npcResponse = $"Alex: \"{DialogueManager.Instance.GetLine("alex", "wrong_answer", randomize: true)}\"";
                        adaptiveHint = PersonalizationManager.Instance != null
                            ? PersonalizationManager.Instance.GetAdaptiveHint(DhliDomain.Reliability)
                            : "Check which card proves the blog has no reliable author or source.";
                        return false;
                    }
                }
                else // Round 2: affiliate_link reaction
                {
                    if (presentedEvidenceId == "affiliate_link")
                    {
                        SoundManager.Instance?.Play("objection_sting", 0.9f);
                        OnObjectionSplash?.Invoke("OBJECTION!");
                        PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Reliability, 12);
                        string reaction = DialogueManager.Instance.GetLine("alex", "reaction_correct", randomize: true, evidenceId: "affiliate_link");
                        string clue = DialogueManager.Instance.GetLine("alex", "clue", randomize: true, evidenceId: "policy_42");
                        npcResponse = $"Alex: \"{reaction}\"\n\nAlex: \"{clue}\"";
                        bool overtime = Case01ShiftManager.Instance != null && Case01ShiftManager.Instance.IsInOvertime;
                        CampaignStateManager.Instance?.SetNpcOutcome("alex", alexObjectionMistakes <= 1);
                        CampaignStateManager.Instance?.CompleteObjective("d1_objection");
                        SetState(MissionState.Alex_PinPolicyClause);
                        NotifyStatus("Alex gets it. Pin the evidence on the board.");
                        return true;
                    }
                    else
                    {
                        alexObjectionMistakes++;
                        SoundManager.Instance?.Play("wrong_buzz", 0.75f);
                        PersonalizationManager.Instance?.RecordMistake(DhliDomain.Reliability, 8);
                        CampaignStateManager.Instance?.AddRumor(5f, "Wrong Alex Round 2 evidence");
                        npcResponse = $"Alex: \"{DialogueManager.Instance.GetLine("alex", "reaction_wrong", randomize: true)}\"";
                        adaptiveHint = "Who makes money when people panic? Look at what was on the blog's sidebar.";
                        return false;
                    }
                }
            }

            npcResponse = "No active objection right now.";
            return false;
        }

        public void SetState(MissionState newState)
        {
            currentState = newState;
            OnMissionChanged?.Invoke(currentState, GetObjectiveText(currentState));
        }

        public void ResetForCase01Replay()
        {
            CurrentDay = 1;
            HasCompletedDay1Commute = false;
            Day0TutorialController.Instance?.ForceSkipDay0();
            DayBriefingAndTvOverlay.Instance?.ForceClose();
            CampaignStateManager.Instance?.SetActiveDay(1);
            Day1IntroController.Instance?.ForceCompleteForReplayOrDay2();
            OfficeWorldEnricher.Instance?.SetDoorBeaconActive(false);
            SetState(MissionState.Alex_InspectBlogAndPolicy);
            Case01ThreatController.Instance?.ClearAllThreats();
            Case01ShiftManager.Instance?.RestartFullShift();
            OfficeWorldEnricher.Instance?.ResetDrawerItemsForShiftRestart();
            Case01DesktopOS.Instance?.MinimizeToDesktop(false);
            NotifyStatus("Day 1 restarted. It's 09:00 again.");
        }

        public void NotifyStatus(string message)
        {
            OnStatusMessage?.Invoke(message);
        }

        public static string GetObjectiveText(MissionState state)
        {
            switch (state)
            {
                case MissionState.Prologue_SupervisorCall:
                    return "PROLOGUE: Your desk Telephone is ringing! Click the red Phone to speak with your Supervisor.";
                case MissionState.Prologue_FindManual:
                    return "PROLOGUE: Look at the Bookshelf (key 4) and pick up the Investigation Manual.";
                case MissionState.Alex_AnswerFirstCall:
                    return "CASE 01 (ALEX): Incoming call! Click the Telephone on your desk.";
                case MissionState.Alex_FindHiddenLetter:
                    return "CASE 01 (ALEX): Find Alex's letter in Drawer B-02.";
                case MissionState.Alex_InspectBlogAndPolicy:
                    return "CASE 01 (ALEX): Click the Office Computer (key 2) to inspect Alex's blog against VitaPulse's Privacy Policy.";
                case MissionState.Alex_ObjectionCall:
                    return "CASE 01 (ALEX): Call Alex back on the Telephone (key 1) and challenge his claim with OBJECTION!";
                case MissionState.Alex_PinPolicyClause:
                    return "CASE 01 (ALEX): Click the Cork Evidence Board (key 6) to pin Privacy Policy Section 4.2.";
                case MissionState.Sofia_Ready:
                    return Instance != null && Instance.HasCompletedDay1Commute
                        ? "DAY 2 (08:55 AM): Answer your ringing Desk Phone for Case 02 (Sofia Romano)!"
                        : "Day 1 is done. Click the office door to head home.";
                case MissionState.Daniel_Ready:
                    return "CASE 03 (DANIEL): Answer the desk phone.";
                case MissionState.FinalBoard_Ready:
                    return "DAY 4 (FINAL DAY): Connect the evidence on the board, sort the report and publish before noon.";
                case MissionState.CaseClosed:
                    return "THE HEALTH FILES: CASE ZERO - CASE CLOSED.";
                default:
                    return string.Empty;
            }
        }
    }
}
