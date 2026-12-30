Reviewer: separate Gemini session (agy, gemini-helium-high), fresh context, unlabelled folders (A = this build, B Clash Royale, C Kingdom Clash, D Rush Royale). 2026-12-30, build of commit 'Round 2 repairs'. LIMIT: the reviewer reports it did not find the still pictures of A and judged from film sheets only, so it never saw the four lands. Lead's check at 10 frames per second: the camera jump marked Critical is a smooth glide of about half a second; the overlapping numbers, the jump to the gate and the undamaged gate are confirmed. Full reply, unchanged:

# Cold Art & UX Review — Game A (vs. B, C, D)

> **Benchmark (score = 8/10):** Shipped leaders **B** (`B/01.png`, `B/2.png`–`B/5.png`), **C** (`C/1.png`, `C/3.png`, `C/4.png`), and **D** (`D/1.png`–`D/5.png`). An **8** means Game A can sit beside them on a store page or phone screen without looking cheaper, flatter, or rougher.
>
> **Note on inputs:** All findings on Game A are drawn from the 26 film contact sheets in `.worker/blind3/A/film/` (`strip_01.png`–`strip_06.png` and `close_01.png`–`close_20.png`; `close` = 8 fps). I had no shell tool to list directory contents, so I could not discover individual 1080×2340 stills in `.worker/blind3/A/` (listed at the end).

---

## Scores (0–10, halves allowed)

| Area | Score | Summary vs. B / C / D (8.0) |
|---|---:|---|
| **1. Art** | **4.5** | Coherent, cute low-poly silhouette ideas, but washed-out olive/beige/brown palette, noisy pinwheel tile grooves, chunky flat cream unit pedestals, and untextured meta props make it look prototype-grade next to B, C, and D. |
| **2. Setting** | **4.0** | Clear river-bridge siege premise, but **zero biome change** between Fort 1 and Frost Fort 10, a flat beige paper diagram map (far below `C/3.png`–`C/4.png`), disconnected wood-plank/tent/office-clipboard meta screens, and a frozen static environment. |
| **3. Effects and motion feel** | **3.5** | Merge starburst/crown pop and victory coin tick-up work, but 8 fps sheets expose a **jarring camera snap/shift on `Fight`**, 1-frame teleporting on recruit/death/bridge-crossing, overlapping combat numbers (`-510`, `-3-1`), flat thin VFX, and completely frozen unlock/income screens. |
| **4. HUD and menus** | **4.5** | Core flow is understandable and combat chrome stays minimal, but tiny white luggage-tag buttons, squint-sized thin text, overlapping Campaign Map bottom dock, muddy cramped recruit cards, stale tutorial text, and sparse briefing/unlock screens trail far behind B/C/D. |

---

## Benchmark Reference (What 8/10 Looks Like)

- **B (`B/01.png`, `B/2.png`–`B/5.png`):** Strong directional sunlight with cool shadows, subtle grounded shadows (no clunky discs under feet), distinct arena themes (meadow, lava cavern, steampunk workshop, sandstone ruin, 2v2 moat), thick layered VFX (billowing rocket smoke, glowing chain lightning, rubble piles), unmistakable level crowns and outlined team-colored health bars.
- **C (`C/1.png`, `C/3.png`, `C/4.png`):** Dramatic diagonal sunbeams across a vaulted hall filled with props and coin piles (`C/1.png`), lush 3D/painterly river-valley chapter map (`C/3.png`), rich multi-biome expedition map (`C/4.png`), sculpted beveled navy-and-gold medieval UI with crisp status badges and clear reward tracks.
- **D (`D/1.png`–`D/5.png`):** High-chroma readable silhouettes on clean bright turf, explosive unmistakable VFX (spiraling fire vortex + stacked bold `300` popups, glowing lasers, comets, portals), and juicy bold framed collection UI (`D/4.png`) with unmistakable rarity borders, faction filters, and upgrade affordances.

---

## 1. Art — **4.5 / 10**

**Reasons:** The underlying chunky character designs (knight, treant, moss guardian, thorn archer, frost mage, snowman, ember guard) are genuinely charming and stylistically consistent in proportion. What drags the art well below 8 is **value contrast, surface finish, grounding, and staging**: almost everything on the battlefield sits in a desaturated mid-value beige/olive/brown band with weak directional lighting, thick tabletop-token discs clutter the ground under every troop, repetitive grooved stone squares compete with unit outlines, and meta screens look like untextured clay scenes.

### Faults

- **[High] Muddy, low-contrast palette and flat lighting; Grove units camouflage into the board**
  - *Pictures:* `strip_01.png`–`strip_06.png`, `close_01.png`–`close_17.png` (worst in `close_11.png`–`close_16.png`).
  - *What is wrong:* Grass, flagstones, walls, dirt, bridges, and shadows all hover in the same dusty mid-value warm-olive band without crisp sunlit highlights or cool shadows. In Fort 10, olive-green Treants, gray-green Moss Guardians, and muted-green Thorn Archers blend straight into the grass borders and tan tiles.
  - *Exact fix:* Push directional lighting harder (+25–35% brighter lit faces, cool blue-slate shadow tint instead of muddy brown). Slightly darken/desaturate the terrain grid relative to units, and boost faction accent chroma (bright emerald/leaf + warm amber wood for Grove; crisp cyan + deep royal indigo for Frost) so units pop instantly like B and D.

- **[High] Oversized flat cream circular pedestals make troops look like sliding board-game tokens**
  - *Pictures:* `close_01.png`–`close_17.png` (especially crowded in `close_14.png`–`close_17.png`).
  - *What is wrong:* Every unit stands on a thick opaque cream/tan disc with double dark borders, a curved health bar tucked underneath, a level circle on the left, and a tall flagpole behind. With 6 Grove troops vs. 4 Frost troops (`close_14.png`), overlapping discs swallow feet and create dense brown-and-cream clutter.
  - *Exact fix:* Replace opaque wide discs with soft grounded contact shadows plus a thin translucent team-colored ring directly beneath the feet (matching `B/01.png`). Move thin, crisp, outlined team-colored health bars *above* each unit's head so feet, silhouettes, and HP read independently.

- **[High] Heavy, repetitive pinwheel-grooved tile pattern fights unit readability**
  - *Pictures:* `close_01.png`–`close_17.png` (clearly visible in `close_01.png`, `close_04.png`, `close_16.png`).
  - *What is wrong:* Every grid square contains thick dark-brown interlocking rectangle grooves forming a busy repeating pinwheel/maze pattern (on some tiles even awkwardly evoking a swastika-like layout). Those dark internal cracks sit at higher contrast than character edges and clutter empty and occupied cells alike.
  - *Exact fix:* Replace them with clean, soft-beveled two-tone alternating stone or turf slabs (like `B/01.png`'s subtle meadow checkerboard or `D/2.png`'s clean grid). Keep surface wear faint, subtle, and distributed across 3–4 non-repetitive variants so troops own visual contrast.

- **[High] Untextured, clay-like surfaces and bare staging on meta screens**
  - *Pictures:* `close_08.png` (`strip_03.png`), `close_09.png`–`close_10.png` (`strip_03.png`), `close_19.png`–`close_20.png` (`strip_06.png`).
  - *What is wrong:* The "Income while away" sack (`close_08.png`) is a smooth matte brown blob sitting on bare planks in front of a featureless beige curtain with thick hanging ropes—no fabric weave, stitching, spilled gold coins, or gleam (compare to `C/1.png`'s coin piles). The Ember Guard unlock (`close_19.png`–`close_20.png`) puts a great knight figure on top of a plain unpainted wooden crate with a random stick leaning against the right side and faint flat yellow lines behind it.
  - *Exact fix:* Texture the money sack (canvas weave, stitched seam, leather cinch, glowing gold coins spilling at the base, warm overhead spotlight). Place unlocked troops on a sculpted stone/gold pedestal draped with a faction banner, lit with rim lighting and rising ember/leaf/frost motes.

- **[Other] Mixed facet shading and mirrored edge props**
  - *Pictures:* `close_01.png`–`close_17.png`.
  - *What is wrong:* Sharp flat-faceted low-poly pine trees contrast subtly with smoother rounded troops and castle turrets; bottom-left and bottom-right dirt lanes repeat identical crate/barrel clusters symmetrically.
  - *Exact fix:* Soften foliage shading with vertical sunlight-to-shadow gradients (bright warm tips, deep cool bases) and break left/right symmetry with varied siege props (signpost, banner stand, shield rack, wagon wheel).

- **[Other] Washed-out mini-castle emblem on the victory banner**
  - *Pictures:* `close_06.png`, `close_18.png`.
  - *What is wrong:* The tiny castle illustration on the cream parchment banner sits on pale yellow rays with no drop shadow or dark frame, so Fort 1's pale tan walls lose separation.
  - *Exact fix:* Add a crisp soft drop shadow or subtle recessed crest backing behind the miniature castle and boost roof saturation.

- **[Other] Enemy fort facade feels flat and under-dressed**
  - *Pictures:* `strip_01.png`, `strip_04.png`, `close_01.png`, `close_14.png`.
  - *What is wrong:* Fort 10's muted plum-purple cone roofs make the top third look dark and sleepy, and the tiny snowflake badges on banners are barely legible.
  - *Exact fix:* Add bold faction architecture details on the keep facade: icicle eaves, snowdrifts on parapets, and glowing blue rune trims for Frost; glowing braziers, scorched crests, and fluttering pennants for Ember.

---

## 2. Setting — **4.0 / 10**

**Reasons:** The medieval siege setup (cross the river bridge, clear defenders, break the fort gate, advance along a campaign path) is immediately graspable, and tower roofs change hue between Fort 1 and Fort 10. Everything beyond that basic premise feels thin, recycled, or disconnected compared to B's distinct themed arenas and C's atmospheric painted world.

### Faults

- **[High] Fort 10 (Frost) reuses the exact same sunny green battlefield as Fort 1**
  - *Pictures:* `strip_01.png` / `close_01.png` vs. `strip_04.png` / `close_14.png`.
  - *What is wrong:* Fort 10 is an explicit Frost fort guarded by Snowmen and Ice Mages with purple towers and snowflake crests, yet the grass, pine trees, sandy flagstones, bright teal river, brown wooden bridges, crates, and warm daylight are **100% identical** to Fort 1. Next to `B/01.png`–`B/4.png` (green meadow, lava cavern, steampunk forge, sandstone desert) and `C/4.png`'s multi-biome map, A feels like one recycled stage.
  - *Exact fix:* Bind terrain, water, foliage, lighting tint, and weather particles to the fort's faction/biome. For Frost forts: snow-dusted ground and frost patches, snow-laden conifers, icy blue river with drifting ice floes, cool winter sunlight, and subtle falling snow.

- **[High] Campaign map looks like a flat beige diagram, not a living fantasy world**
  - *Pictures:* `strip_02.png`, `close_07.png`, `close_08.png`.
  - *What is wrong:* Placed next to `C/3.png` and `C/4.png`, A's map is a plain cream vertical rectangle containing tiny line-drawn triangles for trees/mountains, sparse curved dashes, and a red dotted path. Locked forts (`11`, `12`, `13`) render as muddy dark-charcoal silhouettes on blank paper. Worse, the cream sheet cuts off sharply against flat brown planks.
  - *Exact fix:* Replace the blank paper rectangle with a richly illustrated full-bleed terrain/biome map (meadows → frosty mountains → volcanic peaks, winding painted river, shaded contours, soft atmospheric clouds/fog hiding locked forts instead of dark smudges).

- **[High] Jarring "wood planks, office clipboard, and empty tent" meta screens break fantasy immersion**
  - *Pictures:* `close_08.png`, `close_09.png`, `close_10.png`, `close_19.png`, `close_20.png`.
  - *What is wrong:* Leaving a bright outdoor sunlit castle siege drops the player onto bare brown planks holding a **modern office clipboard with a brass binder clip** (`close_09.png`), or inside a dark empty canvas tent (`close_08.png`, `close_19.png`). Those screens feel like unrelated placeholders.
  - *Exact fix:* Unify all meta screens into one warm, cohesive **Commander's War Table / Siege Camp** theme: aged wood with subtle grain and warm lantern pools, a pinned medieval parchment scroll (replacing the office clipboard), draped faction banners, and small ambient props (coins, compass, lantern, helmet, map wax seal).

- **[Other] Near-orthographic camera angle and thin river strip flatten world scale**
  - *Pictures:* `close_01.png`–`close_17.png`.
  - *What is wrong:* The straight-down compression turns the world into a narrow layered strip with no horizon, sky, or imposing castle keep height (unlike `C/1.png`'s dramatic perspective or `B`'s crisp elevated arena framing).
  - *Exact fix:* Tilt the camera slightly lower (3–6° more perspective), deepen the river bank drop-off and bridge elevation shadows, and add slight vertical keep/tower framing at the top.

- **[Other] Battlefield background feels completely frozen**
  - *Pictures:* `close_01.png`–`close_05.png`, `close_14.png`–`close_17.png`.
  - *What is wrong:* Across consecutive 8 fps frames, torches cast no noticeable pulsing glow or smoke wisps, the river shows minimal live flow/foam variation, trees and pennants show barely any wind sway, and there are zero ambient particles (dust, pollen, birds, snow).
  - *Exact fix:* Add scrolling river ripples and bridge-pier foam, subtle flickering torch pools with rising ember wisps, slow flag/tree sway, and gentle biome particles (pollen in meadows, flurries in Frost forts).

---

## 3. Effects and Motion Feel — **3.5 / 10**

**Reasons:** Inspecting the 8 fps `close` sheets reveals solid baseline hooks—dragging a unit visibly lifts it, merging fires a clear radial burst + crown pop (`close_02.png`, `close_12.png`, `close_13.png`), and the victory banner ticks coins upward (`+2` to `+30`) while confetti falls. However, **critical transition bugs and stiff/teleporting motion** break game feel throughout the loop.

### Faults

- **[Critical] Jarring snap/zoom/vertical-shift camera jump when pressing `Fight`**
  - *Pictures:* `close_14.png` row 1 cols 1→2→3→4, `close_03.png` row 1 cols 3→4→5→6, `strip_01.png` row 2 col 8.
  - *What is wrong:* In `close_14.png` row 1, tapping `Fight` makes the recruit tray vanish in 1 frame, jumps the camera **in** (col 2), jumps **back/up** clipping the top purple towers right against the screen edge (col 3), and then abruptly shifts the entire battlefield **down** leaving tall strips of forest (col 4). The exact same jarring snap/slide happens in `close_03.png` row 1 cols 3→4→5→6 (`strip_01.png` row 2 col 8 captures it mid-snap).
  - *Exact fix:* Drive the prep-to-battle camera change with one smooth, damped 250–350 ms ease-out cubic interpolation (no double-bounce or vertical jump). Simultaneously slide/fade the recruit tray smoothly downward offscreen, keep the fort towers anchored inside safe margins, and wait ~150 ms after the camera settles before troops begin attacking.

- **[High] Instant 1-frame teleportation on recruiting, enemy death, and entering Gate Siege**
  - *Pictures:* `close_11.png` row 1 cols 3→4 & row 2 cols 1→2, `close_12.png` row 2 cols 1→2 (recruit); `close_04.png` row 1 col 6 & `close_15.png` row 3 col 3→`close_16.png` row 1 col 1 (death); `close_04.png` row 2 cols 3→4 & `close_16.png` row 1 cols 5→6 (bridge crossing).
  - *What is wrong:*
    - Tapped tray units blink instantly onto empty board cells with no arc, bounce, or dust.
    - Defeated enemies vanish into 4 tiny faint dots with no collapse or pop cloud.
    - Worst of all, **in `close_16.png` row 1 col 5→6**, all 6 Grove troops are standing south of the river on frame 5 and **instantly teleport north of the river right in front of the gate** on frame 6 (with the `0/12` gate dial already active!). The exact same teleport happens in `close_04.png` row 2 cols 3→4.
  - *Exact fix:*
    - Recruit: animate a ~180 ms parabola arc from card to tile with landing squash-and-stretch (`1.25×0.75 → 1.0`) and a small dust puff.
    - Death: play a ~200 ms knockback/deflate pop into an opaque faction-tinted smoke puff with scattered motes.
    - Gate Siege transition: visibly **march** surviving units across the bridge over ~0.6–0.8 s with bouncing walk cycles and dust puffs before deploying the siege dial.

- **[High] Overlapping, colliding combat text (`-510`, `-610`, `-3-1`) and stray `CHILL` floating into the river**
  - *Pictures:* `close_14.png` row 3 cols 3–6, `close_15.png` row 1 cols 1–6 & row 2 cols 1–2, `close_03.png` row 3 col 4.
  - *What is wrong:* Damage popups stack directly on top of each other—reading visually like `-510` / `-610` (`close_14.png` row 3 cols 3–6) and `-3-1` (`close_15.png` row 1 cols 1–2). On Fort 1 (`close_03.png` row 3 col 4), `-6` overlaps the knight's helmet. `CHILL` (`close_15.png` row 1 col 3–row 2 col 2) floats far above into the blue river bank and lingers slowly for ~1.2+ seconds across 10+ consecutive frames.
  - *Exact fix:* Offset stacked damage numbers along staggered horizontal arcs with crisp scale-pop (`1.25 → 1.0`) and a shorter ~0.55 s fade lifetime. Color-code numbers (white/gold normal, cyan frost, green weakness bonus, red heavy hit). Keep `CHILL` compact with a snowflake icon anchored directly over the affected unit's head for ~0.65 s.

- **[High] Weak, flat combat VFX and missing anticipation/impact feel**
  - *Pictures:* `close_03.png` row 3, `close_04.png` row 1, `close_14.png` row 2–3, `close_15.png` row 1–3.
  - *What is wrong:* Melee attacks pop a generic white comic-book starburst sticker with no sword slash arc, recoil, white hit-flash, or hitstop. Ranged shots are razor-thin straight white/pale-green lines (nearly invisible in `close_15.png` row 2 col 3, row 3 col 4), and frost spells are small flat pale triangles—worlds away from `D/2.png`–`D/5.png` (lasers, comets, lightning, green magic spirals) and `B/5.png` (massive rocket plume, glowing electrocution).
  - *Exact fix:* Add 2–3 frame melee anticipation + bright crescent slash smear + 1–2 frame white hit-flash + knockback recoil + ~40 ms hitstop on lethal hits. Upgrade projectiles to thicker glowing tapered ribbons with faction trails (emerald thorn bolts with leaf flecks; icy cyan shards with snowflake burst rings on impact).

- **[High] Gate siege feels static until the gate suddenly disappears**
  - *Pictures:* `close_05.png` row 1–2, `close_16.png` row 2–3, `close_17.png` row 1–3.
  - *What is wrong:* While units peck the gate from `0/12` to `11/12` (`close_16.png`–`close_17.png`), the wooden door stays completely pristine—no cracks, no shake, no splinters, just a filling beige pie chart. At `12/12`, it pops straight into a black doorway with a quick smoke blob and flat floating confetti.
  - *Exact fix:* Add progressive damage states on the gate (cracks at 33%, bent boards + smoke at 66%), micro camera shake and wood splinters on every volley, a bright breach flash + brief hitstop + radial debris burst on break, and lively upward parabolic confetti arcs.

- **[High] Hard-cut screen changes and completely frozen meta/unlock screens**
  - *Pictures:* `close_06.png`→`close_07.png`→`close_08.png`→`close_09.png`→`close_19.png`→`close_20.png`.
  - *What is wrong:* Every transition between victory, map, offline income, briefing, prep, and unlock is an abrupt 1-frame cut. Worse, `close_19.png`–`close_20.png` (Ember Guard unlock) is **100% static for ~2.5 seconds** (20 identical frames—no idle bounce, no rotating light rays, no particles, no entrance pop), and `close_08.png` ("Income while away") is 14 frozen frames of a still brown sack.
  - *Exact fix:* Add 200–280 ms eased transitions (backdrop fade + banner spring drop, panel slide). Give unlocked troops a bouncy landing entrance, gentle breathing idle, slowly rotating golden god-rays, and rising sparkles. Give the offline income sack a squash/jiggle + shimmering coin glow + rolling coin counter.

- **[Other] Abrupt backdrop darkening and harsh star pop on victory banner**
  - *Pictures:* `close_06.png` row 1 cols 2→4, `close_18.png` row 1 cols 5→6.
  - *What is wrong:* The playfield darkens instantaneously on the same frame the full-size `Fort captured` banner pops in, and the stars inflate huge and settle abruptly with minimal flare/ease.
  - *Exact fix:* Fade the dark dim layer smoothly over 200 ms, drop the banner with a subtle spring overshoot, and stagger the three stars ~140 ms apart with a bright flare burst on the final star.

- **[Other] Stale tutorial hand timing and leftover `Field battle` ribbon**
  - *Pictures:* `close_02.png` row 2 col 3 & row 3 col 1; `close_03.png` row 2 col 6; `close_14.png` row 2 col 5.
  - *What is wrong:* On Fort 1 (`close_02.png` row 2 col 3), the hand icon lingers over empty grid cells after the player has merged and dragged their unit. During combat (`close_03.png` row 2 col 6, `close_14.png` row 2 col 5), the translucent `Field battle` ribbon hangs awkwardly over the top roof while hits are already landing.
  - *Exact fix:* Dismiss the drag hand the instant the merge completes. Show `Field battle!` cleanly during the camera settle and scale/fade it out *before* the first attack fires.

---

## 4. HUD and Menus — **4.5 / 10**

**Reasons:** To its credit, Game A avoids intrusive pop-up clutter during live combat (only Pause and `x2` top corners, echoing B's restraint), and the Fort 10 briefing + faction-weakness structure makes strategic sense. However, the **visual craft, typography scale, dock alignment, card legibility, and contextual guidance** feel early-draft next to B, C, and D.

### Faults

- **[High] Overused tiny white "luggage-tag" UI lacks fantasy craft and readable typography**
  - *Pictures:* `close_06.png`–`close_20.png`.
  - *What is wrong:* Almost every secondary control and label shares the same thin pale paper luggage-tag with a punched eyelet (`Play again`, `Map`, `Settings`, `Collect`, `Collection`, `Income while away 30`, `From fort 21`, `Ember Guard`, and the recruit counter). Text on these tags (`Settings`, `Ember · Defender`, `From fort 21`, `Weakness · Grove`, `Moss Guardian`) is tiny, thin, and low-weight for a portrait phone screen—far less readable than B's outlined bold digits, C's gold-beveled plates (`C/3.png`), or D's punchy card headers (`D/4.png`).
  - *Exact fix:* Reserve the luggage-tag shape for at most one minor charm accent. Give buttons and panels proper sculpted beveled frames (parchment, wood, brass, teal/gold fills), heavy border contrast, and +25–40% larger bold readable typography.

- **[High] Misaligned, overlapping bottom dock and cramped top safe-area on Campaign Map**
  - *Pictures:* `strip_02.png`, `close_07.png`, `close_08.png`.
  - *What is wrong:* Along the bottom bar of the Campaign Map, the `Collect` luggage tag overlaps the bottom half of the brown money sack icon near the left screen edge, `Collection` overlaps the bottom half of the green card deck icon near the right edge, and the narrower teal `Next fort` button floats awkwardly *higher* above empty brown plank space. At the top, `★ 24`, `🪙 460`, and `Settings` sit right inside the rolled parchment header edge with tight padding.
  - *Exact fix:* Align all three bottom actions cleanly inside one balanced safe-area dock (`Collect` left with badge if coins > 0, wider primary `Next fort` centered, `Collection` right) with tags cleanly beneath icons—zero overlap. Move currency counters and a crisp circular gear icon into framed top pills respecting safe-area insets (≥44–48 px from top edge).

- **[High] Muddy, cramped recruit tray cards, weak merge signal, and broken-looking `0` state**
  - *Pictures:* `close_11.png`–`close_13.png`.
  - *What is wrong:* Cards sit on dark flat olive-brown backgrounds with tiny, nearly unreadable heart/sword/tier icons tucked beside the unit art. When a card matches a troop already on the board (`close_11.png` row 1 cols 4–6, `close_12.png`), it only gets a faint thin highlight instead of a clear `"MERGE"` indicator. When `0` recruits remain (`close_13.png` row 2 col 6–row 3), the entire tray turns into empty brown wood with a lonely `0` tag—looking missing/broken. The `Fight` button sits pressed tightly against the bottom screen edge, and Fort 1's pre-merge `Fight` button (`close_01.png`) looks flat and dead rather than deliberately locked.
  - *Exact fix:* Lighten card faces to warm parchment/slate with clear class trim and larger bold stat badges. Add a bright golden upward merge chevron + pulsing halo linking matching cards to their board mate. At `0` recruits, show a tidy `"Army ready — tap Fight!"` bar and give `Fight` a warm active pulse with generous bottom safe-area margin.

- **[High] Sparse Fort 10 briefing wastes 60% of the screen and barely highlights the right counter**
  - *Pictures:* `close_09.png`, `close_10.png`.
  - *What is wrong:* Bare vertical wood planks fill most of the viewport. The clipboard shows only enemy unit icons and `Weakness  Grove`—no enemy power/count, no coin/star reward preview, and no multiplier explanation. Below, the `Grove` banner has zero `"Recommended"` cue when unselected (`close_09.png`), and selecting it (`close_10.png` row 1 col 5→6) only bumps the flag upward slightly with a tiny checkmark.
  - *Exact fix:* Replace the empty vertical spacing with a richer parchment briefing displaying total enemy power, expected coin/star reward, and `Weakness: Grove (+damage)`. Put a clear glowing `"Recommended"` tag above the matching counter banner and enlarge/glow the selected banner state.

- **[High] Thin `Fort captured` summary gives no breakdown or unlock foreshadowing**
  - *Pictures:* `close_06.png`, `close_18.png`.
  - *What is wrong:* Only shows stars, castle icon, `Fort captured`, and `+30`. It omits which fort was cleared (`Fort 10`), why 3 stars were earned, any coin breakdown, and any hint that a new troop (`Ember Guard`) is about to unlock right after (`close_18.png` → `close_19.png`).
  - *Exact fix:* Show `Fort 10 captured!`, compact star-objective icons, a brief coin breakdown, and a shimmer teaser (`"New troop unlocked!"`) when tapping `Next fort` leads to an unlock screen.

- **[Other] Combat HUD omits fort number, phase progress, and clear `x2` active state**
  - *Pictures:* `close_01.png`–`close_17.png`.
  - *What is wrong:* Pause and `x2` hug the extreme top corners (risking clipping near rounded corners / Dynamic Island), the tiny beige `x2` circle doesn't clearly show whether double speed is ON or OFF, and there is no fort label or `"Field → Gate"` phase indicator.
  - *Exact fix:* Inset Pause and `1×`/`2×` into ≥44 pt safe-area touch targets with unmistakable amber/teal active styling for `2×`, and add a compact top-center pill (`Fort 10 · Phase 1/2`).

- **[Other] Incorrect Fort 1 prompt and nagging tutorial copy on Fort 10**
  - *Pictures:* `close_02.png` row 3, `close_11.png`–`close_13.png`.
  - *What is wrong:* After the player merges the two starting knights into **one** troop on Fort 1 (`close_02.png` row 3), the top banner nonsensically reads `"Merge into one, or keep both."`. On Fort 10 (`close_11.png`–`close_13.png`), verbose beginner banners still fire on every recruit/merge (`"Tap a troop in the tray to recruit it."`, `"One of these matches your troops."`, `"Drag two matching troops together."`).
  - *Exact fix:* Fix Fort 1's post-merge text to `"Tap Fight to battle!"`. Retire verbose text banners after Fort 1–2 in favor of subtle diegetic glow/arrow cues directly on matching troops.

- **[Other] Ember Guard unlock omits stats, role, and faction matchup**
  - *Pictures:* `close_19.png`, `close_20.png`.
  - *What is wrong:* Only displays `"Ember Guard / Ember · Defender"` and `"Welcome"`, giving players zero reason to feel excited or know what it does.
  - *Exact fix:* Add a compact stat row (HP, ATK, Range/Role icon), a punchy 1-line trait (e.g., `"Shielded frontline · Strong vs Frost"`), and relabel `"Welcome"` to `"Add to army"` or `"Claim"`.

- **[Other] Ambiguous tiny unit tier circles overlap adjacent units**
  - *Pictures:* `close_01.png`–`close_17.png`.
  - *What is wrong:* Small gray circles reading `1` or `2` tucked beside bottom HP curves are hard to parse as tier vs. level and collide with adjacent pedestals when units cluster (`close_14.png`, `close_16.png`).
  - *Exact fix:* Pair clean above-head HP bars with a distinct star/pip tier badge (1, 2, 3…) matching the instant readability of `B/01.png`–`B/5.png`.

---

## Six Changes That Would Raise the Scores Most (In Order)

1. **Fix the `Fight` camera snap, unit teleporting, and hard-cut transitions.**
   Replace the jumping zoom/shift in `close_03.png`/`close_14.png` with one smooth 250–350 ms eased camera pull, add parabola recruit drop animations with landing bounce, visibly march survivors across the bridge into Gate Siege (fixing the 1-frame teleport in `close_16.png`), play real death pops, and add smooth transitions + living idle/glow motion on `Ember Guard` unlock and `Income while away`. *(Fixes the Critical bug; largest single jump in Effects & motion feel.)*
2. **Lift color/lighting contrast, drop the cream unit discs, and clean up the grid tiles.**
   Add stronger warm-key/cool-shadow lighting, boost faction chroma so Grove troops stop camouflaging, swap wide opaque cream pedestals for contact shadows + thin team rings + above-head HP bars, and replace the heavy pinwheel-grooved squares with calm, soft-beveled two-tone tiles. *(Largest jump in Art and moment-to-moment readability.)*
3. **Give forts distinct biome environments and add ambient world life.**
   Turn Fort 10 (Frost) into an actual snowy battlefield (frosted grass, snow-laden pines, icy river, cool winter lighting, falling snow) rather than reusing Fort 1's sunny green meadow, and animate water ripples, flickering torch pools, swaying flags, and drifting motes across every arena. *(Transforms Setting toward B/C's standard.)*
4. **Overhaul combat VFX, gate siege feedback, and floating combat text.**
   Add melee slash arcs, hit flashes, recoil, and brief hitstop; thicken ranged projectiles into glowing tapered faction ribbons; stagger and shorten damage popups (eliminating `-510`, `-610`, `-3-1`, and river-floating `CHILL`); and add progressive gate damage cracks, shake, splinters, and lively parabolic confetti. *(Brings combat juice up toward D and B.)*
5. **Redesign HUD craft, typography, safe areas, Campaign Map dock, and Recruit Tray.**
   Replace repetitive tiny white luggage tags with bold, sculpted medieval buttons and larger readable text; align the Campaign Map bottom dock cleanly inside safe areas (zero icon overlap); brighten Recruit Tray cards with clear stats, golden merge-link chevrons, and an `"Army ready!"` zero state; add a Fort/phase pill and clear `2×` active state; and fix the stale Fort 1 prompt and repetitive Fort 10 banners. *(Major lift in HUD & menus.)*
6. **Rebuild meta screens into cohesive illustrated fantasy staging.**
   Upgrade the flat beige Campaign Map to a rich illustrated terrain/biome map (`C/3.png`/`C/4.png` direction) with fog-covered locked forts, and replace the modern office clipboard briefing, untextured clay coin sack, and bare crate unlock stage with a unified warm Commander's War Table / Siege Camp featuring textured props, reward/power previews, `"Recommended"` counter highlights, and an Ember Guard stat strip. *(Closes the remaining Art, Setting, and HUD gap across non-combat screens.)*

---

## Pictures I Could Not Open

Because I have no shell tool in this session and could not list directory contents:

- **`.worker/blind3/A/` individual 1080×2340 stills:** Could not discover exact filenames. I probed common numeric and descriptive names (`00.png`–`10.png`, `1.png`–`6.png`, `01.jpg`/`01.webp`/`01.jpeg`, `01_title.png`, `01_merge.png`, `01_battle.png`, `01_map.png`, `01_prep.png`, `01_home.png`, `01_start.png`, `01_fort.png`, `01_tutorial.png`, `00_title.png`, `battle.png`, `map.png`, `collection.png`, `settings.png`, `victory.png`, `defeat.png`, `merge.png`, `away.png`, `home.png`, `prep.png`, `campaign_map.png`, `field_battle.png`, `fort_captured.png`, `fort_prep.png`, `income_away.png`, `away_income.png`, `unlock.png`, `title.png`, `pause.png`, `shop.png`, `collect.png`, `combat.png`, `fight.png`, `fort.png`, `march.png`, `fort_1.png`, `fort_10.png`, `board.png`, `campaign.png`, `result.png`, `win.png`, `world.png`, `setup.png`, `roster.png`, `tutorial.png`, `briefing.png`, `offline.png`, `welcome.png`, `hud.png`, `idle.png`, `still_01.png`, `shot_01.png`, `screen_01.png`, `frame_01.png`, `cap_01.png`, `s01.png`, `s1.png`, `001.png`, `a_01.png`, `a1.png`, `img_01.png`, `p01.png`, `stills/01.png`, `stills/1.png`) and none existed. Any screens not shown in the film sheets (e.g., Collection, Settings, Defeat, or native 1080×2340 pixel-sharpness checks) could not be reviewed directly.
- **`.worker/blind3/C/` gap:** `C/1.png`, `C/3.png`, and `C/4.png` opened; `C/2.png` (and `C/2.jpg`, `C/2.jpeg`, `C/2.webp`), `C/5.png`, `C/6.png`, and `C/7.png` did not exist.
- **`.worker/blind3/B/` and `D/`:** Opened `B/01.png`, `B/2.png`–`B/5.png` (note `B/02.png`–`B/06.png`, `B/6.png`, `B/7.png` did not exist) and `D/1.png`–`D/5.png` (`D/6.png`, `D/7.png` did not exist).
- **`.worker/blind3/A/film/`:** All 6 overview strips (`strip_01.png`–`strip_06.png`) and all 20 close-up sheets (`close_01.png`–`close_20.png`) opened completely (`strip_07.png`, `close_00.png`, `close_21.png`–`close_26.png` do not exist; `strip_06.png` and `close_20.png` both end with black padding tiles).
