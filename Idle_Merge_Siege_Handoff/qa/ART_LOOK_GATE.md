# Art look gate (gate GA)
Status: READY. This file is process, not a form to fill. Record results in `qa/GATE_REPORT.csv` with gate_id `GA`.

## Why this exists
A game was built to the end and its files were at the stores when the owner put the approved picture beside it: different characters, a different interface, a different finish. The picture had been handed to the makers as "mood only", and nobody had compared the two. The repair then failed twice in ways this gate also stops: the new pictures "looked AI", because one scratchy, sparkling surface covered every material; and the cleaned pictures were "too clean", because every material had become the same smooth plastic.

Gate GU covers the interface. This gate covers everything else the player sees: characters, setting, objects, effects and icons. **Until it passes, make one example only,** not the set. Everything that is not the look continues.

## What must exist
1. `research/ART_CRAFT.md` was read.
2. **One approved picture**, saved in `qa/evidence/`. It is the standard, not the mood. Attach the picture itself to every brief for art or interface, and name what may differ. Without that sentence, nothing may differ.
3. `spec/MATERIALS.csv`: one row for each material the player sees, at least three. Columns:
   - `material` and `where_seen`.
   - `own_mark`: the kind of mark only this material has, such as "broad chisel planes, pits in groups". Words like "texture", "noise", "scratches" or "brush strokes" alone are not an answer. No two materials share one. For a material left smooth: `none:` and why.
   - `amount`: smooth, few, some or rough. Not all the same.
   - `light`: how it answers light: matt, one broad highlight, sharp reflection, glows.
   - `varies_how`: what makes two pieces of it differ, so that no mark is copied.
   - `sample_path`: an enlarged picture of it from this game.
4. One example at final quality in the real engine: one character or focus of play, and one piece of the setting with at least three materials.

## Checks
| check_id | Passes when |
|---|---|
| APPROVED_PICTURE | The picture the owner approved is saved. Quote their words. When the owner approves a new one, add a new row |
| SIDE_BY_SIDE | A capture from the engine stands beside the approved picture, same crop and size. `observed` lists every difference in shape, pose, colour, layout, camera and finish. Each was repaired, or the owner accepted it by name |
| SURFACE_ZOOM | Every material was enlarged two to three times and also seen at phone size. The seven signs in `research/ART_CRAFT.md` are absent, and it is not too clean either |
| COLD_LOOK | Someone who did not make it, with no history of the project, saw unlabelled pictures and was asked which parts look generated, plastic, copied or out of place, and to name each material. Save the full reply |
| OWNER_FINISH | The owner saw the example beside the approved picture, whole and enlarged, and said yes. Quote the words. If the owner said at intake that the recommended look may be built without waiting, quote those words |

Evidence for APPROVED_PICTURE, SIDE_BY_SIDE, SURFACE_ZOOM and OWNER_FINISH is the picture itself. Then run `python3 tools/check_handoff.py --stage art`. It must report 0 errors before the rest of the art is made.

## When the owner wants something else
These are defaults. If the owner asks for it, for example one flat finish everywhere, a rough look on every surface or a game of type alone, record a LOCKED decision of the family `owner` whose value begins with `ART_FINISH`, with their words in `reasoning`. The rules for MATERIALS.csv and the check SURFACE_ZOOM then no longer apply. The approved picture and the side-by-side always do. Only the owner can decide this; a preference of the maker is not an instruction.

## Afterwards
- Compare again after every change of art, light, camera or engine settings, and after each batch of new pieces. Drift comes in small steps.
- Row VA5 needs it in every maturity round, and check LOOK_MATCH in gate GR needs it on the exact build.
- When the owner rejects a look, ask first which layer was meant: **design** (shape, character, layout) or **finish** (surface, light, texture). A complaint about the finish keeps the design unchanged. Do not answer it with new styles.
