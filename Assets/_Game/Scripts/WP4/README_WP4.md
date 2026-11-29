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

Pressure: the clock continues from Alex's case (deadline 20:00, "Medora Evening News"). Mistakes and expired timers raise the
Rumor Meter (#VitaPulse trending %) and lower the grade. The case never fails. If Sofia's patience runs out she hangs up and you call
her back. The desk coffee gives Caffeine Focus (20 s, clock and timers at 0.4x, 45 s cooldown).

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

## Evidence register

New entry added after `promo_agreement`: `fake_engagement` (Fake Engagement Report, Reliability, not on the final board).
Used: `promo_agreement`, `fake_engagement`, `permissions_corrected`, `hospital_claim`, plus Alex's `policy_42` in the link step.

## How to test

0. Fastest: **HealthFiles > WP4 > Play Sofia in Office** (skips the menu and Alex).
1. Panels only: **HealthFiles > WP4 > Create / Open Sofia Test Scene**, then Play. Select `WP4 Sofia Test` to change the DHLI profile
   or shorten the shift (Test Shift Seconds).

## Integration (for WP3)

The controller adds itself to any scene with a `MissionManager`. Until the hook exists, the Case 02 bar gives Phone / Computer /
Coffee / Manual / Sound buttons. One-line hook, first line of `MissionManager.HandleInteractableClicked`:

```csharp
if (HealthFiles.WP4.SofiaCaseController.Instance != null &&
    HealthFiles.WP4.SofiaCaseController.Instance.TryHandleInteractable(interactableId)) return;
```

Event for WP5: `SofiaCaseController.Instance.OnSofiaCaseCompleted`.
