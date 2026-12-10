# The Health Files: Case Zero — Team Data Contract & Unity Guide

**Unity Version (LOCKED for WP2, WP3, WP4, WP5):** `6000.3.12f1` (Unity 6.3 LTS)  
**GitHub Repo:** `https://github.com/Bulnir/TheHealthFiles-CaseZero`  
**Course Collaborators Required:** `@ETauro` and `@chiarapiazzy`

---

## 1. Frozen Evidence IDs (Aligned with WP1 Evidence Register)

All cases use the single shared `EvidenceManager.Instance` (no duplicate inventories).

| ID | Title | Case | Final Board? |
|---|---|---|---|
| `manual_guide` | Investigation Manual | Prologue / Day 0 | No (tutorial) |
| `practice_verified` | Day 0 Practice Audit File | Day 0 (Tutorial) | No (tutorial) |
| `letter_alex` | Alex's Letter | Day 1 — Alex (WP3) | No (context) |
| `blog_unverified` | Unverified Blog Claim | Day 1 — Alex (WP3) | No (Day 4 sort) |
| `affiliate_link` | NovaSleep SAFE20 Affiliate Banner | Day 1 — Alex (WP3) | Yes (Connection D) |
| `policy_42` | VitaPulse Privacy Policy - Section 4.2 | Day 1 — Alex (WP3) | Yes (Connection A) |
| `promo_agreement` | VitaPulse Promotional Agreement | Day 2 — Sofia (WP4) | Yes (Connection B) |
| `fake_engagement` | Fake Engagement Report | Day 2 — Sofia (WP4) | No |
| `archive_warning_2024` | 2024 MDHA Warning Letter (Drawer C) | Day 2 — Sofia (WP4) | Yes (Connection B) |
| `search_ads` | Sponsored Search Results (Luca, Caffè Aurora) | Day 2 — Luca | Yes (Connection D) |
| `permissions_corrected` | Privacy Permissions Corrected | Day 2 — Sofia (WP4) | Yes (Connection A) |
| `hospital_claim` | Viral Video - Hospital Endorsement Claim | Day 2–3 — Sofia/Daniel | Yes (Connection B) |
| `portal_verified` | Official Portal Directory & Certificate Check | Day 3 — Daniel (WP5) | No (teach-back) |
| `clinical_guidance` | Official Clinical Evidence Guidance | Day 3 — Daniel (WP5) | Yes (Connection C) |
| `screenshot_altered` | Altered Approval Screenshot | Day 3 — Daniel (WP5) | Yes (Connection C) |
| `forward_chain` | Traced Forward Chain (VP Ambassador #114) | Day 3 — Marta | Yes (Connection D) |

---

## 2. WP1 -> Unity JSON Format (Drop-in Compatible)

Place curated Hugging Face JSON files directly into:
`Assets/_Game/Resources/Data/`
- `alex_lines.json`
- `sofia_lines.json`
- `daniel_lines.json`
- `luca_lines.json`
- `marta_lines.json`

Schema (raw JSON array — read automatically via `JsonArrayHelper`):
```json
[
  {
    "npc": "alex",
    "line_type": "clue",
    "mode": "guided",
    "text": "The term \"third-party partners\" isn't clear to me either.",
    "evidence_id": "policy_42"
  }
]
```
Allowed `line_type`: `intro`, `hint`, `wrong_answer`, `correct_answer`, `clue`, `reaction_correct`, `reaction_wrong`, `callback_good`, `callback_bad`, `epilogue_good`, `epilogue_bad`, `outcome_a`, `outcome_b`, `outcome_c`, `teachback`.
Call `DialogueManager.Instance.GetLine(npc, lineType, randomize, evidenceId)` — DHLI mode (`guided`/`independent`) is picked automatically!

---

## 3. Frozen 3D Office Interactable IDs (WP2 -> WP3/WP4/WP5)

| Interactable ID | 3D Station | Viewpoint ID | Used By |
|---|---|---|---|
| `bookshelf_manual` | Bookshelf & Manual | `Bookshelf` | Prologue (WP3) |
| `desk_phone` | Desk Telephone (Ringing) | `Desk` | WP3 / WP4 / WP5 |
| `desk_mail_log` | Desk Mail Delivery Log | `Desk` | Case 01 Alex (WP3) |
| `cabinet_drawer_1` / `2` / `3` | 3D Sliding Archive Drawers | `Cabinet` | Case 01 Alex (WP2/WP3) |
| `cabinet_alex_letter` | Alex's Yellow Envelope (in Drawer B-02) | `Cabinet` | Case 01 Alex (WP3) |
| `desk_computer` | Office Computer | `Computer` | WP3 / WP4 / WP5 |
| `printer_daniel` | Office Printer Tray | `Printer` | Case 03 Daniel (WP5) |
| `evidence_board` | Wall Cork Evidence Board | `EvidenceBoard` | WP3 + Finale (WP5) |

---

## 4. Shared WP3 C# API for WP4 & WP5

```csharp
// Add or check evidence:
EvidenceManager.Instance.AddEvidence("promo_agreement");
bool hasPolicy = EvidenceManager.Instance.HasEvidence("policy_42");

// Read WP1 LLM persona line (mode-aware + optional evidenceId):
string line = DialogueManager.Instance.GetLine("sofia", "hint", randomize: true, evidenceId: "fake_engagement");

// Shared Cross-Day Campaign State (Rumor Meter, Callbacks, Clock Pause, Cafe Takeaway Cup, Objectives):
CampaignStateManager.Instance.AddRumor(8f, "Wrong evidence");
float rumor = CampaignStateManager.Instance.RumorMeter; // 0-100 across Days 1-4 (OFF on Day 0)
CampaignStateManager.Instance.PushClockPause("dialogue"); // Pauses shift clock while dialog/doc is open
CampaignStateManager.Instance.PopClockPause("dialogue");
CampaignStateManager.Instance.SetNpcOutcome("sofia", good: true);
string cbType = CampaignStateManager.Instance.GetCallbackLineType("alex"); // "callback_good" or "callback_bad"
CampaignStateManager.Instance.SetMartaReplyChoice("B"); // "A"=delete, "B"=kind (good), "C"=scold
CampaignStateManager.Instance.GrantCafeTakeawayCup(); // Day 2+ extra Focus charge
CampaignStateManager.Instance.CompleteObjective("d1_banner");

// Track DHLI Personalization score, onboarding calibration, rank & adaptive hints:
PersonalizationManager.Instance.ApplyOnboardingSelfCheck(relLevel, privLevel, navLevel); // 1=Low, 2=Med, 3=High
PersonalizationManager.Instance.RecordCorrectAction(DhliDomain.Privacy, 15);
PersonalizationManager.Instance.RecordMistake(DhliDomain.Privacy, 10);
bool guided = PersonalizationManager.Instance.IsGuidedMode(DhliDomain.Privacy);
string mode = PersonalizationManager.Instance.GetAssignedModeLabel(); // Guided / Balanced / Independent
string rank = PersonalizationManager.Instance.GetInvestigatorRank(EvidenceManager.Instance.CollectedEvidence.Count);
string tip = PersonalizationManager.Instance.GetAdaptiveHint(DhliDomain.Privacy);

// Audio volume & mute controls (shared by Pause/Options menu and HUD):
SoundManager.Instance.SetMasterVolume(0.8f);
SoundManager.Instance.ToggleMute();

// Move camera to a station (WP2):
CameraViewpointController.Instance.MoveToViewpoint("Computer");

// Advance shared mission state (and listen for Case 01 completion):
MissionManager.Instance.SetState(MissionState.Daniel_Ready);
MissionManager.Instance.OnCase01Completed += () => { /* Triggered when policy_42 is pinned */ };
```

---

## 5. Git Rules (Preventing Unity Scene Merge Conflicts!)

1. **WP2** is the primary owner of `Assets/_Game/Scenes/OfficeScene.unity`.
2. **WP3, WP4, WP5** should build new UI panels in their own Prefabs (`Assets/_Game/Prefabs/`) and test scenes before wiring them into `OfficeScene.unity`.
3. Always follow: **1. Commit -> 2. Pull -> 3. Push** in GitHub Desktop.

---

## 6. Day 4 (Final Day) Hooks

Code: `Assets/_Game/Scripts/Day4/` (namespace `HealthFiles.Day4`). Content (connections, statements, Vito lines) lives in `FinalDayData.cs`.

```csharp
// Day 3 (Daniel) ends by starting the final day:
MissionManager.Instance.SetState(MissionState.FinalBoard_Ready);

// Day 4 reads these from the shared state (set them on Days 2-3):
CampaignStateManager.Instance.SetNpcOutcome("luca", good);    // Day 2 search sort
CampaignStateManager.Instance.SetNpcOutcome("daniel", good);  // Day 3 teach-back
CampaignStateManager.Instance.SetMartaReplyChoice("B");       // Day 3: "C" = Marta does not call on Day 4

// Optional events:
FinalDayController.Instance.OnReportPublished += ending => { /* 'A', 'B' or 'C' */ };
FinalDayController.Instance.OnCaseZeroClosed += () => { /* MissionState.CaseClosed */ };
```

Editor menu: **HealthFiles > Day 4 (Final Day)** > *Play Final Day in Office* (skips Days 0-3 with all week evidence) or *Create Final Day Test Scene* (no 3D office; outcomes, Marta's reply and Rumor Meter editable in the Inspector).
