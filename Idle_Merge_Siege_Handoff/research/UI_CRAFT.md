# UI craft: how to avoid an interface that looks generated
Status: READY. This file is knowledge, not a form to fill. Last read 2026-12-29; read the sources again when that is older than 180 days, and add what this game's own closest games do.

Read it before the first drawing of any HUD, menu or popup. The step that stops the work is `qa/UI_LOOK_GATE.md`.

## What "generated" really means
Owners say "it looks AI generated" even when every part was drawn by code or by hand. It rarely means one ugly picture. It means **nobody decided anything**:
- every popup is the same rounded box with the same outline, only the text changes;
- boxes sit inside boxes, and every part has the same edge, shine and shadow;
- the reward, the purchase and the thing being talked about are words, not pictures;
- the loudest button is not the one that matters: "Close" is as strong as "Buy", or "Yes" is the brightest button on a question about deleting something;
- progress and status are bars or dots nobody explained;
- take away the logo and the text, and the screen could belong to any other game.

A cleaner outline, another colour or a new texture does not repair this. If the answer to "what is this popup, as a thing?" is "a panel", go back to the start.

## What studios say
| Source | What it gives us |
|---|---|
| Greg Lobanov on Beastieball, Game Developer, 2024: https://gamedeveloper.com/art/deep-dive-developing-a-clear-and-consistent-visual-language-in-the-ui-of-beastieball | One shape idea taken from the subject of the game, used everywhere, with a fixed set of colours |
| Supercell UI artist, 2022: https://supercell.com/en/news/job-uiux-artists-story/7644/ | "Textures and shadows to draw attention exactly when and where it's supposed to"; few items in a menu; small, happy motion |
| Rovio on Angry Birds 2, 2020: https://rovio.com/articles/brand-new-vs-tried-and-true-designing-ui-for-new-and-established-games | The interface is illustrated like the game. Buttons moved beside pause opened popups by accident |
| ustwo games on Assemble with Care, It's Nice That, 2019: https://www.itsnicethat.com/articles/nicer-tuesdays-november-2019-adrienne-law-ustwo-games-digital-121219 | Things on a screen can feel as if you could pick them up |
| Wren Brier on Unpacking, Game Developer, 2023 (search the title; no address was kept) | Ask of every part: does my game need it, or is it here because other games have it? |
| Heather Murray, King, on interfaceingame.com (no address was kept) | The hard part is keeping to the rules you made for yourself |

These are opinions of good makers, not proof that a look earns more. Write them down as judgement, never as fact.

## What strong store pictures showed (16 games, US App Store, December 2026)
Marketing pictures, not play; Google Play was not checked. Look at real play for your own list.
- **The container is a thing from that world:** a recipe clipboard (Merge Cooking), a newspaper and pinned photos (Love & Pies), a lit fitting room (Cats & Soup).
- **There is a picture in the popup,** of what is earned, sold or asked about.
- **Something breaks the edge:** a clip, a sign, a corner of the thing inside.
- **Counters are led by their icon,** which is larger than its plate (Royal Match).
- **One colour means the main action** on every screen.
- **Quiet play screens:** calm games show almost nothing while the hands are busy (Assemble with Care).

## The method
1. **List the moments** in `spec/UI_MOMENTS.csv`: what the player must know, do and feel. No drawing yet.
2. **Give each material one job.** Example from a shop game: paper and labels tell, painted wood is for pressing, brass only holds. In a flat or typographic game the same rule is made with type, space and one colour. Write the rule in one sentence; a part that breaks it is wrong.
3. **Name the thing.** For each popup: what would lie here in this world? Then the one detail that only this popup has. Two popups may share a container (drawers in one cabinet) if what is inside and how it is laid out differs. If the game has no world, write `TYPE_ONLY:` and what carries the look instead.
4. **Take parts from the game's own scene.** Same materials, same light direction, same amount of detail. Model or draw them as separate parts from one source file, with real text on top. Never paint a whole screen and cut it up.
5. **One button first,** in every state: rest, pressed, not available, too expensive. Pressed must move, not only darken.
6. **Compose on real game frames** at real phone size with the real words. Never on an empty background.
7. **Two or three options that differ in idea,** each with its drawback, for the same moments. Say which you would choose.
8. **Look at the picture yourself,** at phone size, before the owner does. Missing pictures, clipped shadows and overlapping text are found here.

## Tests that cost a minute
| Test | Fails when |
|---|---|
| Swap: hide the logo and put the popup into another game | It would fit there |
| Outline: fill every popup with black | You cannot tell them apart, and nothing inside tells them apart either |
| No words: blur the text | You cannot say what the popup is about |
| Squint: look at it very small | The first thing you see is not the main action or the reward |
| Danger: look at every question that deletes, spends or leaves | The dangerous answer is the most inviting one |
| Remove: take each part away in turn | Nothing is lost. Then leave it out |
| Cold look: a fresh reviewer sees unlabelled pictures and is asked which parts look generated, default or out of place, and why | Any part is named |

## Craft notes that saved time
- Measure text contrast on the darkest and lightest spot of the real texture, not on the flat colour. Keep 4.5:1.
- Leave room for the shadow in the picture of a part, and check no shadow is cut at the edge.
- Give stretchable parts plain middles. Grain, wear and screws belong to the ends, or they smear.
- Keep wear to the edges a hand would touch. The same scratch on two parts gives the trick away.
- Touch targets of 48 or more, gaps of 8 or more, and nothing beside pause that opens something.
- Draw the largest text, the longest language and the smallest phone before calling a part finished.
