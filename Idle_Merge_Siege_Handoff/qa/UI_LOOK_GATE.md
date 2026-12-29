# Interface look gate (gate GU)
Status: READY. This file is process, not a form to fill. Record results in `qa/GATE_REPORT.csv` with gate_id `GU`.

## Why this exists
Two games made with this template reached the owner with an interface that "looks AI generated". The second one had all the right advice in its HUD bible. It failed anyway, because the advice was only checked after the finished slice: a provisional look was built into the game with the note "assumed", every popup reused it, and the rows for the look stayed open. This gate comes **before** the look is built.

**Until it passes, the game may only use a plain grey interface:** system font, flat boxes, marked `PLACEHOLDER`. It must be impossible to mistake for a finished look. No "provisional" look, no styled panels, no icons made for it. Everything that is not the look, such as rules, saving, layout and touch input, continues.

## What must exist
1. `research/UI_CRAFT.md` was read, and at least five of the closest games were studied for their popups and HUD.
2. `spec/UI_MOMENTS.csv` has one row for the live HUD, the home screen, the result, pause, settings, every question that deletes, spends or leaves, and every other popup. Columns:
   - `kind`: hud, screen or popup.
   - `container_thing`: what it is in this world. "Panel", "box", "card", "modal" and similar words are not an answer. A game without a world writes `TYPE_ONLY:` and what carries the look.
   - `own_detail`: what only this one has. Two popups may not have the same.
   - `picture`: what is shown instead of said, or `none:` and why.
   - `main_action` and `danger_action`: the loudest control, and the dangerous one (`none` if there is none). They are never the same.
   - `made_by`: modelled, drawn, photographed or type. A picture generator may only sketch.
   - `reference_ids`: at least two games from BENCHMARK that solve this moment.
3. One LOCKED decision of the family `ux`, with the look that was chosen and those that were not.

## Checks
| check_id | Passes when |
|---|---|
| BUTTON_STATES | One finished button in every state, on a real game frame, at phone size |
| SWAP_TEST | The tests in `research/UI_CRAFT.md` were done on every row and the failures were repaired |
| COLD_LOOK | Someone who did not make it, with no history of the project, saw unlabelled pictures and was asked which parts look generated, default or out of place. Every part they named was repaired, or the owner accepted it by name. Save the full reply, also the bad ones |
| OWNER_PICK | The owner saw two or three finished options on real game frames, and picked one. Quote the words. If the owner said at intake that the recommended look may be built without waiting, quote those words |

Evidence for BUTTON_STATES and OWNER_PICK is the picture itself, not a description. Then run `python3 tools/check_handoff.py --stage ui`. It must report 0 errors before the look is built into the game.

## How to use the cold look
- Use a new person or agent each round. One who knows the last round checks the repairs instead of the look.
- A strict reviewer always finds something, and scores differ from person to person. Work from the list of named parts, not from the score.
- Repair the worst three each round. After three rounds stop, and show the owner what is still on the list. The owner accepts each part by name or sends it back; quote the words. Until then the row stays OPEN.

## Afterwards
- Every new popup gets its row in UI_MOMENTS and a drawing before it gets code. "Same as the others" is how the sameness starts.
- After building, put the drawing and a capture from the phone side by side. A weaker capture is not finished.
- If the owner says again that it looks generated, do not adjust the drawing. Follow "When a look is rejected" in MATURITY_LOOP and run this gate again from step 2.
