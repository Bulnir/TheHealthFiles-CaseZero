# The Health Files: Case Zero

A 3D investigation game about **digital health literacy**, made for the E-Health Methods and Applications course (Politecnico di Milano). The player is a new investigator at the fictional Medora Digital Health Authority. Over five working days the player checks a viral rumor about a health app (VitaPulse), helps four citizens judge the health information they found online, and writes a final report.

> All people, apps, companies and websites in the game are fictional.

## How to run

- **Windows build:** run `TheHealthFiles-CaseZero.exe` from the build folder (keep the `_Data` folder next to it). No installation or internet connection is needed.
- **From source:** Unity **6000.3.12f1** (URP). Open `Assets/_Game/Scenes/OfficeScene.unity` and press Play. All rooms, UI and characters are built by code at runtime.
- Controls: mouse to look and click, **E** to interact, **Esc** for the pause menu. The main menu has a **Choose a day** button to start directly at any day (useful for grading).

## Target audience

Young adults (about 18–30) who use smartphones and social media every day but have never been taught how to judge health information: they can *find* information easily, but they don't check *who* said it, *what proof* there is, or *what an app collects*. The game also includes characters from other groups (a student, a grandmother, a father) so that players practise explaining good habits to others.

## What the player learns (game mechanics)

| Day | Case | Skill (DHLI domain) | Main mechanic |
|---|---|---|---|
| 0 · Monday | Onboarding | all | Short self-check, then a guided first look at the desk, manual and stamps |
| 1 · Tuesday | Alex's panic blog | Reliability | Audit nine websites, collect evidence, stamp each source **Verified / Misleading / Unverified**, find the hidden sponsor |
| 2 · Wednesday | Sofia's viral video | Reliability + Privacy | Inspect a social-media post, sort app permissions into *needed / not needed*, interview Sofia, help Luca with paid search results |
| 3 · Thursday | Daniel's screenshot | Navigation + Privacy | Reach the hospital portal through the official directory, avoid fake pop-ups and look-alike links, compare a screenshot with the real page, teach the steps back, trace a forwarded chain message with Marta |
| 4 · Friday | Final report | all | Build the evidence board and present a fair final report |

Across the week a **rumor meter** rises when the player shares unchecked content or makes wrong calls and falls with good decisions. Each day ends with a report card (grade, goals, Director Ferretti's comment).

## Personalization

1. **Day 0 self-check:** the player's answers place them in one of three support levels: **Guided, Balanced or Independent** (`PersonalizationManager`).
2. **During play** every correct or wrong action is recorded per domain (Reliability, Privacy, Navigation). The level is adjusted at the end of each day according to the grade.
3. **What changes with the level:**
   - the daily goals (step-by-step tasks for Guided, questions to answer for Independent),
   - the on-screen notes and hints (full hints, a direction only, or none),
   - the characters' dialogue (separate *guided* and *independent* line sets, see below).
4. The **DHLI profile** (pause menu) shows the player's current score in each domain.

## How the LLM was used (offline content pipeline)

The game does **not** call a language model while it runs. An LLM was used **offline**, before the build, to write the characters' dialogue:

1. For each character (Alex, Sofia, Luca, Daniel, Marta) we wrote a persona sheet: age, background, digital habits, what they believe and why.
2. The LLM — **[model name / version — WP1 to fill in]** — was prompted with the persona sheet, the case facts and a required output format, and asked to write lines for each situation (`intro`, `hint`, `clue`, `wrong_answer`, `correct_answer`, `callback_good/bad`, …), in two versions: *guided* (more explicit) and *independent* (shorter, less help). **[Example prompt — WP1 to paste here.]**
3. The team reviewed every line for medical accuracy, tone and length, removed or rewrote unsuitable ones, and tagged lines with the evidence they refer to.
4. The approved lines are stored as JSON in `Assets/_Game/Resources/Data/*_lines.json` (154 lines in total).
5. At runtime `DialogueManager.GetLine(npc, lineType, evidenceId)` picks a matching line for the player's current support level, so the same situation sounds different for a Guided and an Independent player.

| Character | Lines | Guided | Independent | Shared |
|---|---|---|---|---|
| Alex | 30 | 9 | 9 | 12 |
| Sofia | 47 | 17 | 18 | 12 |
| Luca | 25 | 8 | 8 | 9 |
| Daniel | 29 | 10 | 11 | 8 |
| Marta | 23 | 6 | 6 | 11 |

## Project structure

- `Assets/_Game/Scripts/Core` — game state, missions, evidence, dialogue, personalization
- `Assets/_Game/Scripts/Case01` — the office, computer (HealthOS) and Day 0–1 content
- `Assets/_Game/Scripts/WP4` — Day 2 (Sofia, Luca, café)
- `Assets/_Game/Scripts/WP5` — Day 3 (Daniel, Marta)
- `Assets/_Game/Scripts/Day4` — final day and credits
- `Assets/_Game/Resources/Data` — dialogue and evidence data (see `DATA_CONTRACT.md`)

## Team

**[Names and roles — to fill in]**
