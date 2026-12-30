Reviewer: separate Gemini session (agy, gemini-helium-high), fresh context, unlabelled folders (A = this build, B Clash Royale, C Kingdom Clash, D Rush Royale). 2026-12-30, commit 182b5e8. Opened all 49 files. Lead's check: the camera fault marked Critical is real on fort 10 but small (one frame about 2% upward, then the glide down). Full reply, unchanged:

# Final Visual & UX Review — Game A (vs Benchmarks B, C, D)

All 49 listed images were opened and inspected (`A/*` stills and contact sheets, plus store screenshots for `B`, `C`, and `D`). Reference bar: **8 / 10 = stands beside B, C, and D without looking worse.**

## Summary Scores

| Area | Score | Verdict vs B / C / D |
|---|---:|---|
| 1. Art | **5.5 / 10** | Charming toy-tabletop silhouettes and palette harmony, but matte untextured materials, blown-out emissives, weak merge-tier evolution, poor mirror-team readability, and several broken/flat assets keep it well below shipped-hit quality. |
| 2. Setting | **5.5 / 10** | Cohesive tactile tabletop-medieval wrapper (planks, parchment, felt, chalkboard, luggage tags), undercut by the exact same neutral stone grid pasted into every biome, thematic mismatches (green Living Fort in snow), and empty map/unlock backdrops. |
| 3. Effects and motion feel | **5.5 / 10** | Merge bursts, `CHILL` popups, projectiles, siege ring fill, and gate-break wood debris work and read reliably; however, erratic battle-start camera overshoot, severe bridge unit clumping, abrupt tray pop-out, overlapping damage numbers, and understated impact VFX hurt polish. |
| 4. HUD and menus | **5.5 / 10** | Clear hierarchy, friendly low-text copy, and strong luggage-tag/button language, held back by a broken-looking settings toggle, cramped tray info buttons, inconsistent tutorial banner placement, sparse map with ghost stamps, and weak result/loss feedback. |

---

## 1. Art — **5.5 / 10**

### What works
- Charming, approachable low-poly toy-miniature aesthetic across heroes and forts; the autumn twin-tower windmill scene (`still_fort_twin.png`) and core troop silhouettes like the Snowman, Treant, Moss Guardian, Fire Mage, and Phoenix (`still_units_16.png`) have genuine personality.
- Tactile props in the menus (leather/wood buttons, stitched felt mat, clipboard, chalkboard in `still_ui_help_offer.png`, mini Troop Book icon in `still_ui_map.png`) establish an appealing visual identity.

### Faults

- **[Critical] Broken-looking "Less motion" toggle strap** — `still_ui_settings.png`
  - The 4th toggle strap droops/bends awkwardly out of its recessed track with an empty, misaligned buckle box on the right, reading immediately as a broken/deformed UI widget rather than a clean "off" state.
  - **Fix:** Replace the drooping strap with a straight, crisp horizontal "off" state (muted wood/grey track, knob/buckle seated cleanly on the left, subtle `ON`/`OFF` glyph or tick/cross) matching the geometry of the first three switches.

- **[Critical] Mirror-faction units share identical colors on both teams** — `still_units_16.png`, `still_ui_draft_l1.png`, `film1_01.png`, `film1_02.png`
  - Flame Knight, Red Knight, Fire Mage, and Elf Archer render with identical armor/robe/weapon colors on both Player and Enemy sides; only the thin circular base disk separates teams. In fast melee or bridge pile-ups, players cannot tell friend from foe at a glance (contrast with `B/1–5.png` and `D/2–5.png`).
  - **Fix:** Add unmistakable team tinting on silhouettes themselves—e.g. player teal/gold vs enemy crimson/charcoal cape, banner pennant, trim, or rim-light color—and make base rings thicker, higher-contrast, and consistently filled (not pale cream blending into beige stone).

- **[High] Blown-out additive/unlit emissives and flat primitive assets** — `still_units_16.png`, `still_fort_crystal.png`, `still_fort_living.png`
  - The Fairy's wings in `still_units_16.png` blow out into flat neon yellow-white triangles clipping across the neighboring archer's base. In `still_fort_crystal.png`, the center green crystal looks completely unlit/flat mint green, the right blue crystal blows out to solid cyan-white losing all facets, and the left red crystal looks muddy peach. In `still_fort_living.png`, brown cylindrical roots look glued diagonally onto a flat tan box wall with blocky green canopy blobs and square mossy pegs.
  - **Fix:** Tone down emissive bloom and use soft-gradient translucent shaders with visible facet shading on crystals and wings; constrain Fairy wings within its tile footprint. Rework the Living Fort wall/roots with tapered organic geometry, recessed bark/stone seams, and grounded base shadows.

- **[High] Weak visual progression across merge tiers 1–3** — `still_tiers_2_3.png`
  - Tier 1, 2, and 3 Red Knights and Blue Knights use virtually identical meshes scaled slightly larger with an extra flag or studded disk rim. Worse, Tier 3 studded rims overlap and clip directly into neighboring units' rims and arms, and flags pierce into the river/bridge row above.
  - **Fix:** Give each tier distinct silhouette upgrades (crest/plume, shoulder pauldrons, glowing weapon/trim, richer cape) and cap pedestal radius strictly below the tile width with shorter flags so adjacent units never clip horizontally or vertically.

- **[High] Flat clay/plastic shading and inconsistent character face styles** — `still_units_16.png`
  - Compared to the painted textures, sculpted shadows, and crisp lighting of `B/1–5.png`, `C/0–1.png`, and `D/2–5.png`, Game A's units look matte and lightly shaded with minimal ambient occlusion. Fire Mage and Elf Archer have simple dot eyes on blank peach spheres, while Knights have featureless visors.
  - **Fix:** Add baked ambient occlusion/gradient maps (darker lower limbs, brighter shoulders/head), subtle specular/rim highlights, crisp contact shadows under every unit's feet on the pedestal, and unified stylization across all faces/visors.

- **[High] Giant creased polygon flag on loss screen** — `still_ui_result_loss.png`
  - The "Keep trying" banner is a harsh flat cream polygon with jagged right-edge teeth and one stark diagonal shading split across its center, looking like low-poly folded paper; its wooden pole clips into the left fort parapet.
  - **Fix:** Replace it with a symmetrically hanging banner/pennant matching the craftsmanship of `still_ui_result_win.png` (torn bottom edge with subtle cloth folds and soft gradient shading), properly anchored away from the tower roof edge.

- **[Other] Sparse, ungrounded unlock presentation** — `still_ui_unlock.png`
  - Ember Guard's circular pedestal floats slightly above the wooden crate with no contact shadow beneath it, sharp stray wood splinters jut awkwardly around the lid rim, and the thin blurry beige rays against a plain drab tan tent wall look cheap beside `D/4.png` or `C/0–1.png`.
  - **Fix:** Seat the base flush onto the crate with a crisp dark contact shadow, clean up the lid splinters, add warm radial key light + dust motes/sparks, and enrich the tent backdrop with subtle drapery, banners, or silhouette depth.

- **[Other] Low-contrast locked unit silhouettes** — `still_ui_book_troops.png`
  - Locked Frost units (bottom row) and Treant silhouettes are muddy dark green-grey on dark green felt tiles, reducing visual intrigue and readability.
  - **Fix:** Lift silhouette value slightly with a soft backlit rim or embossed paper-stamp silhouette tint so every locked troop reads sharply against the felt slot.

---

## 2. Setting — **5.5 / 10**

### What works
- The tabletop medieval campaign wrapper—wooden planks, parchment scroll map, cork/wood clipboard scout sheet, green felt troop book, chalkboard hint, luggage-tag navigation—is unusually cohesive and charming.
- Individual biome props (lava river & furnace in `still_fort_crystal.png`, pumpkins & windmill in `still_fort_twin.png`, snow-covered pines & red sled in `still_fort_living.png`) show real thematic potential.

### Faults

- **[High] Identical neutral stone slab grid copy-pasted across every biome** — `still_fort_crystal.png`, `still_fort_living.png`, `still_fort_twin.png`, `still_ui_field.png`
  - Forest, lava, snow, and autumn all share the exact same generic beige-tan cracked stone tile grid with identical fractured rectangle subdivisions. Compare with `B/1–5.png` (grass, obsidian magma, royal tile, sandstone) and `C/0–1.png` (desert temple, gilded hall), where the ground IS the setting.
  - **Fix:** Tint/re-skin the courtyard slab material and seam infill per biome (charred slate with ember cracks for lava, frosted blue-grey flagstone with snow drift corners for snow, warm ochre/moss cobblestone for autumn, mossy flagstone for forest) and remove the awkward tiny sliver subdivisions on the stone tiles.

- **[High] Biome-to-fort and prop mismatches** — `still_fort_living.png`, `still_fort_crystal.png`
  - A lush green tree-canopy Living Fort sits incongruously inside a winter snow biome across an ice bridge, with brown mud road and red flowers poking out of flat snow; `still_fort_crystal.png` flies bright blue flags on a warm volcanic lava fort.
  - **Fix:** Pair each special fort with its matching biome (Living Fort in forest/grove; Crystal Fort with dark slate/arcane palette or unified molten/crystal flag colors), and swap road mud/flower colors in snow to packed slush/frosty tufts rather than bare grass flowers.

- **[High] Empty, sketchy parchment map with ghost castle stamps** — `still_ui_map.png`
  - Next to `C/2.png` and `C/3.png` (lush multi-biome valleys, rivers, castles, villages, waterfalls), ~90% of Game A's scroll is blank beige paper with tiny wire doodles (three stick trees, a flat grey river ribbon, curved lines for a bridge). Faint duplicate grey castle silhouettes appear behind Fort 3's stars and Fort 5's red flag, reading as stray stamp artifacts.
  - **Fix:** Populate the map with illustrated terrain layers (shaded hills, clustered trees, textured river with real wooden bridge, gentle elevation contours), delete or reposition the distracting faint ghost castle watermarks clear of nodes/stars/flags, and give completed vs locked segments stronger color contrast.

- **[Other] Repeated stamped grass-tuft decals on empty grid slots** — `still_fort_crystal.png`, `still_fort_living.png`, `still_fort_twin.png`, `still_ui_draft_l1.png`, `still_ui_draft_l6.png`
  - Every empty unpaved cell shows the same repeated cluster of dark triangle tufts with four corner pebbles stuck awkwardly at each corner—especially jarring on snow (`still_fort_living.png`) and lava dirt (`still_fort_crystal.png`).
  - **Fix:** Randomize rotation/density across 3–4 decal variants and replace corner rock bumps with seamless recessed dirt/moss/snow border shading matching each biome.

- **[Other] Drab, disconnected unlock tent backdrop** — `still_ui_unlock.png`
  - The flat striped tan tent wall breaks the rich storybook mood established by the forest battlefields, felt troop book, and parchment scroll.
  - **Fix:** Stage troop unlocks in a themed corner of the camp (warm glowing hearth, banner wall, soft depth-of-field crates/foliage, faction-colored backdrop cloth matching the unlocked unit).

---

## 3. Effects and Motion Feel — **5.5 / 10**

### What works
- **Merge feedback feels good** (`film2_02.png` r1c6–r2c2, `film2_03.png` r2c4–c5): crisp white-gold burst flash, expanding ring ripple, and crown pop clearly celebrate merges.
- **Combat legibility & projectiles work cleanly** (`film2_05.png`, `film2_06.png`): sharp green archer bolts, ice spike projectiles, crescent melee slash arcs, frost shard hits, and cyan-outlined `CHILL` popups give clear state feedback.
- **Siege climax & gate destruction shine** (`film1_04–05.png`, `film2_07–09.png`): faction-icon siege ring filling smoothly with `+2` pops, shield glow bounce at full charge, flying wooden planks/dust puff on breach, tower flags flipping to yellow, and confetti burst.

### Faults

- **[Critical] Wild camera direction-reversal / overshoot on battle start** — `film2_04.png` r2c4–r2c6, `film1_01.png` r2c2–r2c4
  - Beyond the 1/6 s or 1/8 s frame gap, the camera **reverses direction sharply** right after pressing Fight: in `film2_04.png`, r2c4 reveals the bottom mud road while keeping the parapet near the top; r2c5 jumps dramatically *down/zoomed out* revealing the whole purple castle keep, pitched roof, red flag, and trees while cropping the bottom mud road away; r2c6 jumps back *up* cropping the keep roof behind the `Field battle` banner. In `film1_01.png`, r2c2 pulls back showing the mud road, r2c3 zooms tightly *in* pushing roofs to the top edge, and r2c4 pulls back out. It looks buggy and nauseating.
  - **Fix:** Use a single smooth, monotonically eased transition (250–350 ms ease-out, zero overshoot, no competing camera targets) directly from the draft framing to the locked battle framing—keep vertical drift under ~5% of viewport height.

- **[High] Severe unit clumping on the single narrow bridge** — `film2_07.png` r1c5–r2c1
  - When the 5-unit Grove squad advances after clearing the enemy front, all units funnel into a tangled pile on top of the bridge planks (`r1c6`), merging sprites, white bases, and health bars into one unreadable heap.
  - **Fix:** Either widen the bridge to hold 2–3 lanes comfortably with soft separation steering/boids radius while crossing, or stagger squad departure times slightly so units cross in a readable formation column instead of stacking.

- **[High] Leftover gate medallion clipping into units on win screen** — `still_ui_result_win.png`
  - Between the Fire Mage (col 2) and Flame Knight (col 3), a large translucent yellow circular diamond emblem (the broken gate crest) rests on top of the stone courtyard, clipping straight across both white unit rings and the Fire Mage's hand.
  - **Fix:** Despawn, shatter, or fully fade the gate emblem upon gate breach before entering the victory camera state.

- **[High] Instantaneous disappearance of troop tray and Fight button** — `film2_04.png` r1c3–r1c4, `film1_01.png` r2c1–r2c2
  - Spending the last recruit causes the entire wooden card tray to vanish in a single frame (`film2_04.png` r1c4), stranding the white `0` counter tag floating awkwardly over bare stone tiles. Pressing Fight similarly pops the button out instantly (`film1_01.png` r2c2).
  - **Fix:** Slide/fade the tray down smoothly (180–220 ms ease-in) and hide/tuck the `0` recruit tag together with it (or keep a dimmed empty-tray state until Fight is pressed). Fade/scale down the Fight button gently on tap.

- **[High] Overlapping damage numbers & low contrast over water/shadows** — `film2_06.png` r2c6, `film2_07.png` r1c1–c2, `film1_02.png` r2c1–c3
  - `-5` and `-10` numbers overlap directly above the dying Frost Mage; `-3` sits directly over the bright cyan river with weak legibility; `-9` sits awkwardly over dark gate-arch shadows.
  - **Fix:** Add slight horizontal arc staggering + random x-jitter so simultaneous damage pops separate cleanly, thicken dark outlines (2–3 px) on floating numbers, and tint crit/status/damage pops higher contrast against water and stone.

- **[Other] Understated hit impact & short-lived confetti** — `film1_02–03.png`, `film2_05–06.png`, `film2_10.png`
  - Compared to `B/4–5.png` (thick explosion plumes, electric arcs, charred dust) and `D/2–5.png` (vivid lasers, glowing spell trails), melee/spell hits are small and clean but light on weight—no brief white hit-flash on struck meshes, minimal recoil/knockback, and faint ground effects. On the win screen (`film2_10.png`), confetti dies out quickly leaving the scene completely static.
  - **Fix:** Add a brief 60–80 ms white emissive hit-flash + micro-recoil on impacted units, thicker projectile trails/ground scorch or frost decals, and gentle lingering ambient confetti/sparkles on the victory hold.

- **[Other] Victory banner covers the newly broken gate** — `film1_06.png`, `film2_09–10.png`, `still_ui_result_win.png`
  - The zoom/pan cleanly reveals the surviving army beneath the banner, which is nice, yet the big cream banner sits straight over the castle's broken gate archway—hiding the focal reward you just smashed.
  - **Fix:** Shift the banner slightly higher toward the upper third/sky margin (or compact its height slightly) so the breached gate and flipped yellow tower flags remain clearly framed beneath it.

- **[Other] Tutorial prompt updates mid-merge** — `film2_03.png` r2c3
  - The top hint switches to `"One of these matches your troops."` before the two dragged Thorn Archers finish their merge burst and while the tray hasn't yet finished settling.
  - **Fix:** Delay tutorial prompt swaps until the merge animation completes (~0.25–0.3 s).

---

## 4. HUD and Menus — **5.5 / 10**

### What works
- Excellent core hierarchy and restraint: bold, unmistakable primary CTAs (`Fight`, `Next fort`, `March`, `Try again`), charming consistent luggage-tag secondary buttons, clean `II` pause and `x2` controls, and zero currency/ad clutter.
- Strong pre-battle readability on `still_ui_scout.png` (`Fort 10` miniature castle, enemy placement grid, `Weakness Grove`) and clear visual onboarding on the chalkboard (`still_ui_help_offer.png`).

### Faults

- **[Critical] Broken-looking "Less motion" switch & `Close` button clipping border** — `still_ui_settings.png`
  - As noted under Art, the 4th leather toggle strap droops out of its track looking glitched. In addition, the toggles give no explicit `ON`/`OFF` text/icon cue, and the `Close` luggage tag sits directly on top of the white dashed mat border line at the bottom.
  - **Fix:** Fix the off-state strap geometry cleanly, add subtle `ON`/`OFF` or check/dash glyphs, and raise the `Close` tag ~24–32 px cleanly inside the dashed stitched frame.

- **[High] Troop tray touch-target size, contrast & scenery overlap** — `still_ui_draft_l6.png`, `film2_01–04.png`
  - The card `i` (info) buttons in the upper-right corners are tiny (hard to hit cleanly on a phone without accidentally buying the troop). Role icons (shield/sword/orb) are dark, small, and low-contrast against dark brown cards, troop names are small, and the left card corner collides with the wooden battlefield cart.
  - **Fix:** Enlarge the `i` badge hit area (minimum 44–48 dp equivalent) or move unit inspection to long-press/dedicated preview icon; lighten role badges with crisp outlines; bump troop-name font size slightly; lift/inset the tray slightly clear of edge scenery.

- **[High] Inconsistent prompt position & confusing empty-tile visuals** — `still_ui_draft_l1.png`, `still_ui_draft_l6.png`
  - The exact same prompt (`"Drag two matching troops together."`) sits at the bottom above `Fight` in `still_ui_draft_l1.png`, then jumps to the very top squeezed tightly beside the `II` pause button in `still_ui_draft_l6.png`. Meanwhile, `still_ui_draft_l1.png` displays 1 empty stone cell + 7 empty grass cells, `still_ui_draft_l6.png` displays 4 stone + 4 grass, and `still_ui_field.png` displays 8 stone—making grass vs stone unreadable as "locked vs unlocked" or "empty vs filled".
  - **Fix:** Pin the draft instruction banner consistently in one position (bottom above tray/Fight, or centered below top bar with clear spacing from `II`). Make slot states visually unmistakable (e.g., all unlocked empty slots share one clean subtle paved look; locked slots show a muted turf/fence/dim tint with a clear visual cue).

- **[High] Map scroll cuts Fort 2, omits `Collect` status, and lacks progression context** — `still_ui_map.png`
  - Fort 2 and its stars fade awkwardly into the bottom scroll edge. The `Collect` coin-sack button has no notification dot, timer, or stored coin badge telling the player whether anything is ready to claim. Compared to `C/2.png` (chapter star milestone bar `42/60`), there is no clear star-reward incentive.
  - **Fix:** Adjust scroll padding/clipping so partial nodes don't fade oddly at rest; add a glowing badge/coin counter on `Collect` when claimable (or subtle timer when filling); add a compact star-milestone strip along the top or bottom of the scroll.

- **[High] Inconsistent star outline & missing feedback on Win / Loss screens** — `still_ui_result_win.png`, `still_ui_result_loss.png`, `film2_10.png`
  - In `still_ui_result_win.png`, the left two stars have black dashed outlines while the right 3rd star has **no dashed outline** (whereas all three are dashed in `film2_10.png`). Also, the win mini-castle flags are tiny white-with-green-stripe instead of matching the golden diamond flags behind it, and neither Win nor Loss explains star criteria or loss tips—`"0% done"` on `still_ui_result_loss.png` gives zero guidance on how to win next try.
  - **Fix:** Standardize all three star slots (consistent dashed empty outline + solid filled gold state) with a brief star breakdown line; match mini-castle flag art to the captured fort; on Loss, show one crisp actionable tip (e.g., *"Try Grove troops — strong vs Frost"* or *"Merge two troops before fighting"*).

- **[High] Scout screen trapezoid clipping, floating banners & dead space** — `still_ui_scout.png`
  - Inside the 4×2 grid, cells are skewed trapezoids while unit portraits are straight-on, and circular snowflake badges (`*`) jut outside the left border strokes. At the bottom, the selected red faction banner sits on a circular peg base while the green and locked blue banners float in mid-air with chopped sticks and no base; ~20% of the viewport above them is bare brown planks.
  - **Fix:** Make the grid cells clean crisp rectangles (or pad badges well inside cell bounds), give all three faction banners matching floor stands (dimmed/locked for unavailable), and tighten vertical spacing so the clipboard and banners feel unified.

- **[Other] Thin, pale unit HP bars during combat** — `still_ui_field.png`, `still_ui_siege.png`, `film2_05–07.png`
  - White/cream HP bars blend into beige stone courtyards and get overlapped when units stand behind one another (`still_ui_field.png` Fire Mage hat overlaps upper Fire Mage's HP bar).
  - **Fix:** Switch HP fills to high-contrast green (player) vs red (enemy) on a dark pill backing with crisp border, slightly thicker height, and render HP bars on a clean UI layer above overlapping hats/flags.

- **[Other] Unexplained character name & minor polish details** — `still_ui_help_offer.png`, `still_ui_book_troops.png`, `still_ui_unlock.png`, `still_ui_scout.png`
  - `"Nia can help"` names a character who never appears visually. `still_ui_book_troops.png` leaves ~40% blank wood margin around the felt board and hides locked names/roles. `still_ui_unlock.png` uses `"Welcome"` (slightly unusual vs `"Got it"` / `"Continue"`). The `From fort 21` tag under the locked blue banner in `still_ui_scout.png` feels cramped and slightly small.
  - **Fix:** Either add a small charming portrait/stamp of Nia beside the chalkboard or simplify to `"Quick tip"`; tighten margins/scale up the troop book slightly; polish `"Welcome"` copy and slightly enlarge the `From fort 21` unlock tag.

---

## Six Most Useful Changes (in order)

1. **Fix the battle-start camera jump & smooth tray transitions** (`film1_01.png`, `film2_04.png`): Replace the reversing/overshooting camera jerk with a single monotonic ease-out pan to the locked battle frame, and smoothly slide/fade the troop tray + `0` pill and Fight button instead of popping them out in one frame.
2. **Enforce clear team color identity & fix Tier 1–3 silhouettes/clipping** (`still_units_16.png`, `still_tiers_2_3.png`, `still_ui_draft_l1.png`): Distinguish player vs enemy units directly on their bodies/capes/weapons (not just the floor disk), add green/red high-contrast HP bars on a top layer, give Tiers 2–3 real silhouette upgrades, and shrink pedestal/flag radii so adjacent units never overlap.
3. **Fix broken/glitch polish bugs across UI & victory** (`still_ui_settings.png`, `still_ui_result_win.png`, `still_ui_result_loss.png`): Repair the drooping `"Less motion"` toggle strap + keep `Close` inside the dashed frame; remove the leftover golden gate medallion clipping into winning units; unify the three star outlines; replace the jagged creased loss flag and add a crisp loss tip.
4. **Re-skin the stone battle grid per biome & align fort/environment themes** (`still_fort_crystal.png`, `still_fort_living.png`, `still_fort_twin.png`): Swap out the identical beige slab grid for lava/snow/autumn/forest-matched stonework, pair forts with coherent biomes/flag colors, and fix the blown-out Fairy wings and Crystal/Living Fort materials.
5. **Fix bridge unit clumping & polish combat readability** (`film2_07.png`, `film2_06.png`): Add separation steering or staggered movement across a slightly wider bridge so squads never stack into an unreadable pile; stagger simultaneous damage numbers with thicker outlines; add quick white hit-flashes and ground contact shadows across units and `still_ui_unlock.png`.
6. **Upgrade the map, scout, and draft tray UX to close the gap to C & D** (`still_ui_map.png`, `still_ui_scout.png`, `still_ui_draft_l6.png`, `still_ui_draft_l1.png`): Fill the sparse parchment map with real terrain, remove ghost castles, and add a `Collect` ready indicator + star milestone bar; enlarge tray `i` hit targets and keep the draft prompt consistently placed; clean up scout badge clipping and floating banner poles.

---

## Files That Could Not Be Opened

None. All 49 listed image files opened successfully.
