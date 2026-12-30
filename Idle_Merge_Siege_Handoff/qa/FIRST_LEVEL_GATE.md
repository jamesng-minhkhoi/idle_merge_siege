# First finished slice (gate GS)
Status: READY. This file is process, not a form to fill.

## Why this exists
In the first game made with this template, the art, effects, sound and shop were each left to improve later. The independent scores were 7.4 for art and 5.3 for effects against a bar of 8, and the sound score was marked BLOCKED because nobody could listen. Work went on to all the other content, 13 languages and two store listings anyway. The owner then rejected the menus, the store pictures, the sound, the effects and the setting one by one.

Advice did not prevent that, so this gate stops the work. Until it passes, make no second piece of content, no further languages, no store pictures, no public store page and no request for store review. Private uploads to the stores' test channels are allowed and expected, because real test purchases and the long tester period need them.

## What must be in the slice
The slice is the "Finished slice" in `spec/GAME_PROFILE.md`: often one level, but it may be one board set, one race, one chapter, one match or the first ten minutes. All of it is final quality, in the real engine, on a real phone:
- **Setting** at final quality, alive when nothing happens, made after gate GA (`qa/ART_LOOK_GATE.md`) passed and compared with the approved picture (row VA5).
- **The focus of play and at least two kinds of pressure,** one normal and one harder. If the game has only one kind, its easy and hard form; if the profile says `none`, two clearly different things a player can do.
- **A beginning nobody gets stuck in:** every step a new player takes is in `spec/FIRST_STEPS.csv`, shown without words, forgiving, and with a free way on for someone who is stuck. How and why: `research/FIRST_MINUTES.md`.
- **Core action, payoff and setback:** every row of `spec/GAME_FEEL.md` that can happen in the slice, with its sound.
- **Sound:** everything the sound map in `spec/SOUND_MUSIC_BIBLE.md` lists for the slice: music where this game has it, results, background, every action and warning. A calm game may need little; what is there is finished. Follow the source rule in that file.
- **HUD and result screen** in the look the owner chose, built only after gate GU (`qa/UI_LOOK_GATE.md`) passed, and passing rows UI1, UI5, UI6 and UI7. Popups count: shop, pause, settings and every question.
- **Shop in test mode, if the business model has one:** one of each kind of thing the game will sell or offer. Each can be reached from the home or result screen, and each reward really arrives. A paid game without a shop marks MN1 to MN3 as `NOT_APPLICABLE`, as `spec/GAME_PROFILE.md` describes.

## Order
1. Build the slice. Use placeholders only while building, and mark them `PLACEHOLDER` in the manifests.
2. Record one video of about 60 seconds with sound from the phone: home, normal play, the busiest or most important moment, the end of the unit, and the shop if there is one.
3. Get independent scores for VA1, VA4, FX2, UI2 and AU2 beside the same moments of three leading games of the same kind. Below 8: fix and record again. A change of music or effects makes the old score invalid.
4. If the reviewer cannot hear, do not mark AU2 as BLOCKED and continue. Ask a person, or let the owner's answer in step 6 be the sound score, with the owner named as the reviewer.
5. Row CF1 passes: the core action feels good beside the closest games. Row FM5 passes: the four newcomers played by the computer finish the first units. Then let three people who never saw the game play the slice without help (row FM3). Fix what stops them, then try with the next person at once instead of collecting a long list.
6. Send the owner the video and one question: "Is this good enough to build the whole game like this?" Give the scores and the weakest point honestly. Silence is not a yes. While waiting, improve this slice and work on code that does not depend on the look.
7. After a yes, record it: one `GS` row in `qa/GATE_REPORT.csv` with check_id `OWNER_YES`, the date, the owner's own words in `observed` and the video as `evidence_path`. Then run `python3 tools/check_handoff.py --stage content`. It must report 0 errors before more content is made.

After a no, fix the cause in the whole slice, not only the example the owner named, and go back to step 2.

## Afterwards
This slice is the standard. Compare everything new with it side by side, and do not accept anything weaker. When a look changes later, list every older picture, portrait, icon and store image made in the old look and replace them in the same round.
