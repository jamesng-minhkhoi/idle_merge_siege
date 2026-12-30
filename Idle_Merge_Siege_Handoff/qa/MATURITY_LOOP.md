# Maturity loop (mandatory, runs without the owner asking)
Status: READY. This file is process, not a form to fill. Fill `qa/MATURITY_SCORECARD.csv` and `qa/ROUND_LOG.csv`.

## Why this exists
A build can pass every technical gate and still be thin, plain and hard to learn. In the first game made with this template the owner had to ask, one message at a time, for effects, a guide, languages, a story, better art, a better HUD, and then "what else to improve?". Finding those gaps is the lead's job. The owner should never be the one to notice them.

## When it runs
1. **Before scope is locked:** fill `floor`, `reference_value` and `reference_evidence_ids` on every scorecard row. A scope limit that makes a row impossible to pass is a wrong limit. Change it now, before any code depends on it.
2. **At the first playable unit:** round 1. Do not wait for "feature complete"; art style, HUD and depth are cheapest to change here. Pass CF1 before making more content; more content does not repair a dull basic action.
3. **After that:** a round after each milestone, until the stop rule is met.

## One round
1. **Capture the real game** at the smallest and largest supported screens: first minute, normal play, the busiest moment, every menu, success, setback, the longest language, large text. Record video for motion and feel. Delete or date old captures first, so that no old picture is judged.
2. **Play it as a new player**, then as a player who has finished everything. Write down each moment that is confusing, dull, repeated or ugly.
3. **Compare, and turn the research loop (R3).** Reopen answers that are out of date or were contradicted, add the questions this round raised, and write their IDs in `question_ids` of the round log. Put each capture beside the same moment in at least three leading games. Read recent one- and two-star reviews of those games, award reasons and studio articles. Ask: what do they have that we do not, and does it matter to our player?
4. **Independent review.** Art, setting, HUD, effects, sound, depth and store pictures each get a score from 0 to 10 and their three worst faults, from someone who did not make that work. Whoever made the art, including Astra, cannot score the art. Use the first available: (a) a person or service that did not build it, (b) a fresh agent with no project history. Give only the unlabelled captures of our game and three references, and the questions; never your opinion, the earlier score or the target. Depth is scored from playing or from two full unedited runs, not from pictures. If the reviewer cannot hear, a person scores the sound. Save the full reply. A row is `BLOCKED` only if nobody is available, and a blocked score never lets gate GS pass. Never invent a score, and never reuse one after the look has changed.
5. **Update every scorecard row** with the measured value and the evidence path.
6. **Fix the highest-impact gaps** in the same round, in the work order of AGENTS.md. Write the change a player can see or hear in `player_visible_change`; a round without one does not count. Fix the cause: if a screen has failed twice, redesign it instead of adjusting it again.
7. **Prove it.** Capture the same moments again and run the tests. Log the round.

Save captures, videos, reviewer replies and test logs in `qa/evidence/round-N/`; every `evidence_path` points there. Separate games in `games_compared` with semicolons. Some rows check our own work and have no value in another game: write `PROCESS` as their reference value. These are VA5, AU3, MN1, MN2, FM3, FX1, UI1, UI4, UI5, UI6, UI7, LC2, PF1, PF2, MK2, MK4, GAP1, your own X rows, and the module rows marked `yes` under `process` in `qa/MODULE_ROWS.csv`.

**Severity is set by the reviewer, not the builder.** Critical: a new player cannot continue, loses progress or would delete the game. High: a scorecard row fails, a score is below 8, or all compared games have something our player would miss. Other: everything else. When unsure, choose the higher. A round counts only if the build changed since the last one and new captures were made.

## Stop rule
Stop only when all of these are true:
- every scorecard row is `PASS`, or `NOT_APPLICABLE` with a written reason;
- each independent score is 8 or higher and was given on the current look;
- at least three rounds are logged, and the last two found no new critical or high gap;
- row FM3 has passed with at least three people who had never seen the game.

"Feature complete" and "tests pass" are not stop conditions. If a row is `BLOCKED` by the owner or an account, continue with the others.

## When to involve the owner
This is the full list; other files only describe the details. Each time: one recommendation, one question, and the real thing to look at. Collect small questions into the next of these points. Yes to spending, legal terms, accounts, messages to people and public posts is always needed, whenever it comes up.
1. **Intake**, once, at the start: `spec/OWNER_INTAKE.md`.
2. **Idea:** go, change or stop, from gate GC.
3. **Look, cast and HUD choice:** two or three finished options on real game frames, with one finished button, before they are built into the game (gates GA, `qa/ART_LOOK_GATE.md`, and GU, `qa/UI_LOOK_GATE.md`). A later change of look comes back here.
4. **Downloads and sources:** the list of sounds, music, fonts or art to fetch, with licences, in one go.
5. **First finished slice:** the 60-second video with sound from `qa/FIRST_LEVEL_GATE.md`. This one needs a real yes.
6. **A limit the owner set must change:** show the reference numbers and ask once, with all such changes in one question.
7. **Store pictures, video and website,** before they go online.
8. **Release approval**, together with the proposed additions to the master template (one yes or no).
9. **End of each live stage:** go, change or stop, from `release/LIVE_LOOP.md`.

Silence is not a yes. While a look waits for an answer, do not build it into the game; work on what does not depend on it. The owner may say once, at intake, that the recommended look may be built without waiting; gates GA and GU still have to pass, with those words as the owner's pick.

Routine gaps are fixed, not reported as questions. Never ask "what should I improve?".

## When a look is rejected
1. Write down the owner's own words and what in the picture causes them.
2. Decide which layer was meant: design or finish. If it is the finish ("looks AI", "plastic", "too clean"), keep every shape, character, colour and layout, and change only the surface, material by material (`research/ART_CRAFT.md`). Do not overshoot from one fault into the opposite one.
3. Go back to the version the owner liked most, or to the current game. Do not start a new style.
4. Check it against "Design by moment" and "Made with intent" in `spec/HUD_UI_BIBLE.md` and the tests in `research/UI_CRAFT.md` before showing it again.
5. After two rejections in a row, stop drawing. Study how studios solve this exact problem, change the method, and make one element perfect before making a full screen.

## After the project
During the work, keep a list in this project's `research/LESSONS.md`. Every time the owner points out a gap, add it the same day with symptom, cause and the row that should have caught it, then search the whole game for the same kind of gap. After approval, copy the new lessons and rows to the master, add new row IDs to `master` in `tools/check_handoff.py`, run `python3 tools/test_checker.py`, update CHANGELOG.md and run `python3 tools/update_manifest.py <version>`.
