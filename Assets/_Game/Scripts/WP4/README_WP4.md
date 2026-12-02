# WP4: Case 02, Sofia Romano (The Viral Trap)

Owner: Ada (WP4). Unity 6000.3.12f1. Branch: `wp4-sofia`.
Flow: "Case 02 · Sofia Romano: The Viral Trap · Game flow proposal" (29 Nov 2026).

## Game flow

| Step | What happens | Evidence |
| --- | --- | --- |
| Bridge | Two new MDHA manual pages: **Rule #7 Popularity is not proof**, **Rule #8 Only the permissions a feature needs** (Rule #3 hidden ads is reminded). | |
| First call | Phone rings until answered. Sofia (spin class) sends the viral video. Clock and Rumor Meter start. | |
| Act 1 | HealthGram: reel, profile, older posts, "see more", hidden `#ad`, campaign link. Timer: the video keeps spreading. | `promo_agreement` |
| Act 2 | Comment audit: 10 comments, label Real or Bot (timed). | `fake_engagement` (new) |
| Act 3 | Interrogation with patience bar. Round 1 "Millions watched it!" -> `fake_engagement`. Vito interrupts. Round 2 "It's not even an ad!" -> `promo_agreement`. | |
| Act 4 | Permissions puzzle: Allow All, live data leak, Vito pleads on each row. | `permissions_corrected` |
| Act 5 | Connect "Allow All" to Alex's `policy_42`, then a second look at the reel: the hospital logo is visible only for about 2 seconds. | `hospital_claim` |
| End | Shift slip: grade S/A/B/C, DHLI, closing time, views stopped, data points leaked. Then `MissionState.Daniel_Ready`. | |

Day 2: Sofia's case starts on the morning of Day 2, after Alex's case is pinned on the board and the player goes home
through the Glass Office Door (WP3's day transition). Director Ferretti calls first, then the Manual on the bookshelf shows
the two new MDHA pages, then Sofia calls.

Pressure: Day 2 shift clock 09:05 -> 17:00 (same rhythm as Alex's Day 1). Mistakes and expired timers raise the Rumor Meter
(#VitaPulse trending %) and lower the grade. Passing 17:00 is overtime. The case never fails. If Sofia's patience runs out she
hangs up and you call her back. The desk coffee gives Caffeine Focus (20 s, clock and timers at 0.4x, 45 s cooldown).

## Files

| File | What it does |
| --- | --- |
| `SofiaCaseController.cs` | Runs the whole flow above. Starts at `MissionState.Sofia_Ready`, ends with `Daniel_Ready`. |
| `SofiaShift.cs` | Clock (from Alex's end time if `Case01ShiftManager` exists, read by reflection), Rumor Meter, mistakes, Caffeine Focus, grade. |
| `SofiaSocialApp.cs` | HealthGram: viral reel with live views, profile, hidden `#ad`, promotional agreement, hospital logo frames. |
| `SofiaCommentSorter.cs` | Act 2 mini-game: 6 bot and 4 real comments. Guided players get the reason for each mistake. |
| `SofiaPermissionsPanel.cs` | Phone settings puzzle with Vito's pleas and a leak counter. |
| `SofiaCallPanel.cs` | Call window: portrait, typewriter text, patience bar, "OBJECTION!" evidence buttons. |
| `SoftTimer.cs` | DHLI-scaled timer (Guided x1.5), slowed by Caffeine Focus. |
| `SofiaLines.cs` | Reads WP1's `sofia_lines.json` (mode + evidence_id). |
| `WP4Audio.cs` | Ringing phone, key clicks, Mute. |
| `WP4UI.cs` | UI helper (same colours as `CaseZeroHUD`). |
| `SofiaTestBootstrap.cs`, `Editor/SofiaTestSceneMenu.cs` | Test scene and menu **HealthFiles > WP4**. |

## Media

| File | What it is |
| --- | --- |
| `Resources/Video/sofia_reel.mp4` | Giulia's viral reel (18 s, 1280x720, H.264), played in HealthGram in Act 1. |
| `Resources/Video/sofia_reel_secondlook.mp4` | The same reel with the "San Rocco Hospital · ENDORSED" badge, top-right, 6.5-8.5 s. Act 5: an invisible button sits on the badge only in that window (`SofiaSocialApp.LogoStartSeconds`). |
| `Resources/Portraits/Avatars/sara_wellness_life.png`, `jess_m_official.png` | Bot accounts with "stock photo" avatars, so the comment audit can't be solved by the photo alone. |

The videos are drawn frame by frame in the same flat style as the avatars. If a clip is missing, HealthGram falls back
to the old caption reel.

## Evidence register

New entry added after `promo_agreement`: `fake_engagement` (Fake Engagement Report, Reliability, not on the final board).
Used: `promo_agreement`, `fake_engagement`, `permissions_corrected`, `hospital_claim`, plus Alex's `policy_42` in the link step.

## How to test

0. Fastest: **HealthFiles > WP4 > Play Sofia in Office**. It skips the menu, the Day 1 intake and Alex's case and starts
   Day 2 morning in the real office. Click the ringing desk phone, then turn right to the bookshelf.
1. Panels only: **HealthFiles > WP4 > Create / Open Sofia Test Scene**, then Play. Select `WP4 Sofia Test` to change the DHLI profile
   or shorten the shift (Test Shift Seconds). This scene has no office, so the Case 02 button bar is shown.

## Office integration

The case is played with the real 3D objects (no button bar in the office):

| Object | Interactable id | What it does in Case 02 |
| --- | --- | --- |
| Desk phone | `desk_phone` | Ferretti's morning call, Sofia's calls, interrogation, permissions, link to Alex |
| Monitor | `desk_computer` | HealthGram and the comment audit |
| Manual on the bookshelf | `bookshelf_manual` | The two new MDHA pages |
| Coffee mug | `desk_coffee` | Caffeine Focus (through `InteractableObject.OnAnyObjectClicked`) |

The objective is written into the office HUD's objective pill. Two small edits in shared files make this work:

- `MissionManager.HandleInteractableClicked` (WP3), first line:

```csharp
if (HealthFiles.WP4.SofiaCaseController.Instance != null &&
    HealthFiles.WP4.SofiaCaseController.Instance.TryHandleInteractable(interactableId)) return;
```

- `RingingPhoneEffect.Update` (WP2): in `Sofia_Ready` the 3D phone rings only while `SofiaCaseController.IsPhoneRinging`
  (before, it rang for the whole state, also on Day 1 evening).

Event for WP5: `SofiaCaseController.Instance.OnSofiaCaseCompleted`.
