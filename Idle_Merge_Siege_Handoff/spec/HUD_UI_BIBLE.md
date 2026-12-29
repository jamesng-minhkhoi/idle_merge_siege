# HUD/UI/UX Bible (mandatory production gate)
Status: DRAFT — project-specific handoff, not verified production evidence
Use the words of `spec/GAME_PROFILE.md`.
## Reference matrix
Inspect actual screenshots/footage from at least five titles of the project list, in depth and at real phone size. Label platform/viewport/date, observed control patterns and what not to copy. Derive visual hierarchy and why; compare at least two layout approaches, use the chosen design's reference IDs. Provide annotated wireframes and polished target captures at real game aspect ratios, not just a moodboard.
## Choose the look before building
Show the owner two or three finished options for the live HUD, home screen, choice screen and shop, at real size with real text, each with its idea and drawback. Options differ in idea, not only in color. Record the choice. Frames, buttons and icons must look made for this game; default engine controls and generic app styling fail UI3.
While designing, always check the longest language, a language with thick characters (Chinese, Japanese or Korean, if supported) and large text, not only English.
## Design by moment, not by style
Before drawing, write one line for each moment (calm, under pressure, something ready to use, close to a setback, choosing, buying; use this game's own): what the player must know, what they must do, what they should feel. Every element on screen answers one of these; remove the rest. A style is judged only after this works. If a current look exists, start from what the owner likes in it and raise its craft. Do not replace it unless the owner asks.
## Made with intent (row UI5)
The interface looks as if one person decided every part of it, for this game. That can be carved wood, or plain type on an empty page. Rules:
- **Belongs to the setting.** In a game with a drawn or built world, it shares that world's shapes, edges, light and amount of detail. In a flat or typographic game, spacing, type and colour carry it, and adding material would be the mistake. Design it on real game frames, never on an empty background.
- **One finished button first.** Finish it in every state (rest, pressed, chosen, disabled, too expensive) and get a yes. All others are built from it.
- **One idea per piece, taken from its job, plus one small detail with a reason.** Everything else stays plain. Shine, wear and shadow go only where the eye should go.
- **Picture generators make sketches only.** Final parts are modelled or drawn as separate, editable assets from one source file, with real text on top. A painting cut into pieces is not a UI kit.
- **Tells that fail the row in any game:** glow or gloss on everything; line weight, spacing or corner shape that changes between pieces; ornament without a purpose; a default look that could belong to any app.
- **Further tells in a game with a drawn world:** trim repeated like wallpaper; the same bevel on every piece; realistic texture over a stylised world; light from different sides; soft shadows where the world has hard ones; more wear or more softness than the world has.
- Ask a reviewer who does not know how it was made: "Which parts look generated, and why?" Any named part is fixed.
## Popups are things, not boxes (row UI7, gate GU)
Read `research/UI_CRAFT.md`, then fill `spec/UI_MOMENTS.csv` before drawing. Each popup is a thing from this game's world with one detail of its own, shows a picture of what it is about, and has one loudest control, which is never the dangerous one. One shared frame with different text fails, however well the frame is made. Nothing is styled in the engine before `qa/UI_LOOK_GATE.md` passes.
## Screen inventory and state contract
For each screen list ID, purpose, entrance/exit, route/modal, reference IDs, annotated layout with coordinates relative to safe area, all buttons/actions, data/format, default/empty/loading/locked/disabled/pressed/failure/offline, localization and accessibility, performance, acceptance screenshot. Include home, tutorial, choosing what to play, live play, paused, results, settings, errors, resume, and, where the game has them, upgrades, collection, shop, consent and purchase states. Settings always hold the choice of language when the game has more than one (`release/ASO_LOCALIZATION.md`, "Changing the language").
## Live HUD spec
Record camera-safe gameplay zone, fixed anchors, exact size/spacing tokens derived from smallest supported device, art style, reading order. Specify each indicator the game needs, such as resources, goal, time, score or condition (what and when), input zones and conflict priority, control feedback, warnings, markers for what matters next, tutorials, pause, map/minimap only when needed. Annotate peak action: nothing important hidden, readable text in all backdrops, no accidental IAP controls, overlays cannot consume play input. Define state transitions and animations, number formatting, color-blind redundant cues, scalable text, touch hit areas and safe-area behavior per platform. HUD is runtime UI, not an AI-painted image.
## Design system
Token table: font family/license, type role/size/weight/line-height, color semantic roles, spacing/grid, border/shadow/material, icons, button states, panels/dialogs, motion curves/durations, safe-area constraints. Produce source files, reusable components and interactive rules; specify language stress and layout tests. No arbitrary style mix or clutter.
## QA
Side-by-side approved target vs real build captures at minimum/current phones and supported tablets/foldables; actual touch tests for all controls, interruption, modal/input priority, localization, dark/bright background, accessibility and frame rate. Review at normal handset scale, not just enlarged screenshots. Measure with agreed thresholds; do not claim pixel fidelity without visual comparison.
Screen/state matrix, annotated wireframes, token tables, thresholds and decisions: See exact responsive wireframe and token matrix below. A visual reference selected; all images are sketches; runtime UI editable, no generated lettering; D16 pending actual captures.

## Safe-area coordinate system
Base 360×780dp content. Safe top/bottom dynamic. Minimum supported visual target 360×640dp; use normalized proportions with a minimum 48×48dp hit zone. At compact height collapse title to 36dp, packs into chips, reserve shop 112dp. No modal or art covers army cells. Top-to-bottom: escape/pause and node, enemy preview, fantasy fort condition, enemy 2×4, gap/phase, player 2×4, three offer cards, recruit credits, confirm. Touch 48dp+; use 8dp rhythm; within each board 4 cells at 72–76dp wide and 56dp high. Drag ghost above cards, target on cells underneath. Reflow at 130% text; if insufficient height scroll Scout/Map only, never live board.
## Tokens
| Token | Candidate |
|---|---|
| Body | open licensed Noto Sans, with its own Japanese, Korean, Simplified and Traditional Chinese fonts (verify licenses before import), 14–16sp |
| Title | 20sp semibold, editable text, candidate readable humanist |
| Primary action | 52dp height, wood/cream frame, deep teal fill |
| Touch / margins | >=48dp, 8/16dp rhythm |
| Color | ivory #F4E7CB, ink #28383A, teal #387A72, bronze #C49350; Ember coral #C85B46 triangle, Grove leaf #5E8950, Frost blue #559CC0 diamond |
| Motion | 120ms tap / 220ms merge / 450ms payout, ease-out; reduced motion instant |
| State | normal, pressed relief, selected outline+check, disabled contrast+reason, insufficient credit icon, loading skeleton, offline text |
## Screen matrix
| ID | Purpose and route | Main controls | Empty/loading/failure/offline | Acceptance |
|---|---|---|---|---|
| S00 First launch/FTUE | direct L1 board; back saves | drag/tap, Battle, optional help | retry/load from checkpoint, no login | first move under 15 sec |
| S01 Map/Home | node list, territory balance, current region | node, barracks, book, settings | offline local map, locked prerequisite | next node/preview accessible |
| S02 Scout | enemy board, fort rule, star history | choose pack, back | unknown config blocks gracefully | source data exact IDs |
| S03 Pack select | one/two pack max before run | pack chips, confirm | locked reason; no pay gate | minimum one, change resets run |
| S04 Draft | credits, 3 cards, player board, enemy preview | buy, drag merge, tap move, confirm | insufficient credits, full board, invalid pair no spend | foreseen rules and seed consistent |
| S05 Field | phase banner + troop HP + target line | pause only | resume deterministic snapshot; no commerce | no shop mid-battle |
| S06 Siege | seals and objective progress, survivors | pause only | cap and partial result explain | carried HP and tier |
| S07 Result | stars, % progress, first-clear grant, next | retry, next, map | next locked <2 stars; receipt once | best preserved |
| S08 Barracks | offline coin and cap | claim, optional cosmetics | no clock rollback mint | claim once |
| S09 Collection | pack/role unlocks, cosmetic slots | try/equip | earned locked, unmet level reason | no stats sold |
| S10 Shop | optional cosmetics, test rewarded opt-in | preview/buy/restore/back | unknown localized prices, no fill, refusal | sandbox only GS |
| S11 Settings | language, audio, haptic, reduced motion, help, accessibility | toggles/refresher/support | persisted offline; privacy link at release | layout stress |
| S12 Daily/Endless | optional after L15 | select/leave | no penalty for skipping, seeded challenge | never blocks campaign |
Wireframes: creative/wireframes/HUD_contract.html, selected visual boards in creative/concepts/approved_direction. Wireframes show English only; the game ships in 15 languages (D18), so check German or Russian, Japanese and 130% text, and give S11 Settings the language choice. All captures pending actual GS. Reference G01/G03/G04/G08/G09/E01; screen layout observations partly listing-level, no pixel-level device comparison completed.
