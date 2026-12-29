# Game design document
Status: DRAFT — project-specific handoff, not verified production evidence
Read `spec/GAME_PROFILE.md` first and replace the neutral words here with this game's own.
- Core loop: input → feedback → challenge → outcome → reward → upgrade → next session. Enumerate states and exits, online/offline policy.
- Controls: exact gestures, input arbitration, camera, input feedback, dead zones, accessibility and smallest-screen layouts. Describe active vs automatic tasks.
- First-time user experience: read `research/FIRST_MINUTES.md`, then plan every step in `spec/FIRST_STEPS.csv`: easier first, then shown on the real object, then a free way on for a stuck player. Also write the step-by-step first-run script with triggers, objectives, tutorial dismiss/replay, clear success/fail/recovery, no ad/purchase interruption before demonstrated value.
- Content: complete list of units of play and events, kinds of pressure, mechanics taught, exact rules and limits, how computer players or systems behave, results, points to resume from, what unlocks when, and rewards; leave out what the game does not have. Include data tables with IDs and quantities; not a count-only wishlist.
- Depth table. Fill every cell before scope is locked, or write `none: reason` in a row that has no meaning here; a smaller number than every reference needs a written reason.

| Amount | Ours | Reference 1 | Reference 2 | Reference 3 | Evidence IDs |
|---|---|---|---|---|---|
| Things the player does and decides during play, and how often per minute | Target 4–8 choices/min in prep; auto combat | Pre-placement and merge, rate unknown | 3 picks/round (G03) | Buy/sell/merge (G04) | G01,G03,G04 |
| Choices offered and taken per run | 3 shop offers per buy, 1–2 packs, 1–8 slots, 2–19 credits | 4-card loadout + 3 draws | 3 shop cards, 4 elixir per round | Pack selection, shop/team | G03,G04,G05 |
| Choices that change how the game plays / only raise numbers | At least 2/3 change role/placement/affinity; merge tiers raise numbers | Army arrangement + upgrades | Deck/choice combos | Traits + unit abilities | G01,G03,G04 |
| Combinations of two or more choices | Pack pair × role × merge vs spread × fort rule | Troop combos | Deck synergy | Trait synergy | G01,G03,G04 |
| Clearly different ways to succeed | Target >=3 on full representative nodes: coverage/merge/role mix | Formation changes | Draft choices | Composition and positioning | G01,G03,G08 |
| Kinds of pressure and their harder versions (and what each forces the player to do) | Slots, credits, affinity, formation, RNG, rune/parallel/regrowth/rotation | Post-L50 hard walls reduced | Different enemies/drafts | Distinct boss puzzles | G01,G03,G08,E02 |
| Minutes of play before content repeats | 200 nodes; ~39 retained active days candidate, 14 heavy; no raw time guaranteed | ~200–300 before PvP focus | Short match repeatability | 70+ unique missions at launch | G01,G03,G08,E09 |
| Things to collect or complete, how many are rare, and days for a free player to earn the rarest | 12 units by L21, 600 possible stars, 4 sample cosmetic goals; rare skin 1,200 coins | Units/hero collection | Four-card builds | Mini collection | G01,G03,G08 |
| Goals after the main content; reasons to return tomorrow | Daily seed, optional endless, stars, cosmetic & captured map | PvP/hero/bosses | Ladder, draft variants | Heroic campaign and daily activities | G01,G03,G08 |

- If the game offers choices, the player should be able to say what is different because of them. Choices that only raise a number are filler and stay a minority.
- Meta: equipment/upgrades, resources, resource income/spend, unlock prerequisites, path for free player, paid value, replay, save/restore, failed/disconnected session behavior. Specify exact state and balance rules.
- Cast and roles, if the game has several characters, vehicles or sets: each has one clear role that can be said in a sentence and shows in how it plays, talks or looks, whichever matters in this game. Shape and colour show it before any text is read. If there is only one, or none, write what gives variety instead. All content must be possible with each one, shown by simulation.
- Guide: list every mechanic, the moment it is first needed, how the player learns it by doing it, and how to replay it.
- Story or theme, as much as this kind of game carries. If there is a story: short, skippable scenes with named characters, stakes, a turn and an ending. Give actual narrative beats, characters, naming, localization and tone. Keep original IP and content appropriate to target rating.
- Each mechanic needs expected outcome, edge cases, reference evidence IDs, implementation contract and acceptance test. Include actual sample run/expected economy totals; calibrate numerical values before lock.
Decisions and exact values: See linked detailed contracts below. All values in content/*.json and FTUE tables are candidates until tested; D02–D06 locked principles.

## Detailed implementation handoff
- [Draft/Siege rules and worked examples](DRAFT_AND_SIEGE.md); [Combat state, targets, stats and setbacks](COMBAT_RULES.md).
- [FTUE](FTUE.md); [Level design and 240-node content](LEVEL_DESIGN.md); [Data contracts](DATA_CONTRACTS.md).
- [Economy](ECONOMY_MONETIZATION.md); [UI](HUD_UI_BIBLE.md); [Art](ART_ASSET_BIBLE.md). 
- State: ColdOpen → FTUE/Map → Scout → ChoosePacks → Draft/Arrange → Confirm → FieldBattle → Siege → Result → Map/Retry. Pause/resume exactly this snapshot; reset returns same node/seed and restores credits, does not duplicate rewards.
- Tap a squad then slot/other identical squad, or drag and drop. Invalid action bounces with explanation and no spend; drag pointer priority over board scroll. Camera fixed, no pan/zoom during live combat. Use separate selection mode for accessibility.
- Original world: small enchanted settlements made of lacquered miniatures. Guide Nia the Cartographer points to the next region, no mandatory cutscenes. L1 rescue a tiny amber gate; L4 restore map banner; L10 rune unlock; L15 celebrate new daily challenge; L20 chapter tale resolves. Fictional non-graphic combat; no real-world weapon simulation.
- Victory records best stars and completion independently; retry does not grant first-clear twice. Campaign challenge uses deterministic simulation and UI evidence; 240 data rows are design drafts, not playable content. No native build exists.
