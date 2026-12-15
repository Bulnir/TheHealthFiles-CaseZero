# The Health Files: Case Zero

**Team 12 | E-Health Methods and Applications, Politecnico di Milano**

A 3D investigation game about **digital health literacy**. You are a new investigator at the fictional Medora Digital Health Authority. Over five days (Day 0 to Day 4) you check a viral rumor about a health app (VitaPulse), help five citizens (Alex, Sofia, Luca, Daniel, Marta) judge the health information they found online, and write a final report.

> All people, apps, companies and websites in the game are fictional.

---

## How to Run (Windows Build)

1. Extract the whole zip to a folder (keep `TheHealthFiles-CaseZero_Data` next to the `.exe`).
2. Run `TheHealthFiles-CaseZero.exe`. No installation and no internet connection are needed.
3. If Windows shows a warning, click **"More info"**, then **"Run anyway"** (the build is not signed).

## Controls

- **Mouse:** look and click. **E:** interact. **Esc:** pause menu.
- **Number keys** open the main objects (`1` phone, `2` computer, `3` drawer, `4` manual, `6` evidence board).
- **Main menu:** *"Choose a day"* starts directly at any day.
- **Tip:** in each day, switch on the office lights first, then read the briefing.

---

## Running from Source (Unity)

- **Engine:** Unity **6000.3.12f1** (Unity 6), Universal Render Pipeline. Install it with Unity Hub.
- The project uses **Git LFS**. Install Git LFS first, then clone the repository and run `git lfs pull`.
- In Unity Hub choose **Add**, then select the project folder (the one that contains the `Assets` folder). The first import takes several minutes.
- Open the scene `Assets/_Game/Scenes/OfficeScene.unity` and press **Play**. The rooms, UI and characters are built by code at runtime, so the scene looks mostly empty in the editor.
- The **HealthFiles** menu at the top of the editor starts a specific day (*Play Main Menu, Day 0 Tutorial, Day 1 Alex Shift, Day 2 Sofia Shift, Day 3 Daniel Shift, Day 4 Final Day*).
- **Dialogue data:** `Assets/_Game/Resources/Data/*_lines.json` (loaded by `DialogueManager`) and `evidence_register.json` (the 16 evidence items).
- **Main code folders:** `Scripts/Core` (game state, evidence, dialogue, personalization), `Scripts/Case01` (office, computer, Day 0 and Day 1), `Scripts/Day2` (Day 2), `Scripts/Day3` (Day 3), `Scripts/Day4` (final day).
- **To make the Windows build:** `File > Build Profiles > Windows > Build`. Keep the `_Data` folder next to the `.exe`.

---

## How the LLM Was Used (Offline Content Pipeline)

The game does **not** call a language model while it runs. An LLM was used **offline**, before the build, to draft the characters' dialogue. The people made the decisions and wrote the key lines.

1. For each character (Alex, Sofia, Luca, Daniel, Marta) we wrote a persona card: age, job, manner and the digital-health weakness the character stands for.

2. The LLM is **Qwen2.5-1.5B-Instruct** (open weights), run with the Hugging Face `transformers` library in half precision on a free Google Colab T4 GPU. We chose it because it is free, repeatable by every team member, instruction-tuned and small enough for a free GPU; we did not compare several models. For every slot in the script (a character, a line type, a mode and an evidence ID) we wrote a short "idea to express". The code fills in the metadata (`npc`, `line_type`, `mode`, `evidence_id`) and the model writes only the spoken sentence, in two versions: **guided** (more explicit) and **independent** (shorter, less help). Sampling: `temperature 0.8`, `top-p 0.9`, `repetition penalty 1.05`, 12 to 40 candidates per slot. Code filters remove swearing, narration, character names, cut-off text, duplicates and lines more than 80 percent similar to an existing line.

   **Example prompt** (final version; the system message is the same for all slots):

   ```text
   SYSTEM:
   You write one short line of spoken dialogue for a character in a health-literacy serious game
   set in the fictional city of Medora. English, first person, 1 or 2 sentences, max 35 words.
   Write only what the character SAYS out loud: no narration, no actions, no character name,
   no quotation marks, no swearing. Do not give medical advice. The fictional app is VitaPulse.

   USER:
   Character: Sofia, 27, marketing specialist: always in a hurry, believes what has many views
   and likes, shares first and reads later. Warm and funny, never mean.
   Idea to express: You have just been shown that many comments under the video are bots. Say in
   one short sentence that you did not realise they were bots.
   Say this idea in the character's own voice, in your own words. Output only the spoken line.
   ```

   - **Slot:** `sofia / correct_answer / independent / fake_engagement`
   - **Accepted output:** *"I didn't realize all those comments under the video were bots."*

3. The team reviewed every remaining candidate for medical accuracy, tone and length, then kept, edited or rejected it, and tagged each kept line with the evidence it refers to (**727 candidates, 94 kept, 496 rejected, 137 usable but not needed**). Rules: the line fits the character, mode and scene; a hint does not give away the answer; it never says VitaPulse sells records or that a hospital approved it; no medical advice; Marta is never mocked.

4. The approved lines are stored as JSON in `Assets/_Game/Resources/Data/*_lines.json` (**154 lines in total**). 88 of the 94 accepted lines are in the game; Alex's six reaction lines were replaced by hand-written lines, and a few key lines are hand-written in the scripts. The full prompts, notebook and review logs are in the separate LLM package.

5. At runtime `DialogueManager.GetLine(npc, lineType, evidenceId)` picks a matching line for the player's current support level, so the same situation sounds different for a Guided and an Independent player.

---

## Team 12

Ozge Ada Bozbas, Sule Korkmaz, Praveen Babu Krishna, Defne Ozkan, Mustafa Ozturk

## Source Code

GitHub: https://github.com/Bulnir/thehealthfiles-casezero
