# Rules contract (implementation source of truth)

Combines `spec/COMBAT_RULES.md`, `DRAFT_AND_SIEGE.md`, `DATA_CONTRACTS.md` and `FTUE.md`, and settles what they leave open.
Points marked **[C]** are clarifications chosen by the lead (decision D19 in `research/DECISIONS.csv`); everything else is from the specs.
Values come from `content/*.json`. Never copy a stat, budget or goal into code.

## 1. Numbers
- Integers only. Multipliers are read as decimals and held as permille integers (1.65 -> 1650). No float or double in Domain.
- Half-up rounding for non-negative values: `(value * permille + 500) / 1000`.
- Squad HP = round(baseHp * tierHp). Attack = round(baseAttack * tierAttack).

## 2. Board
- Slots 0-3 front row (columns 0-3), slots 4-7 rear row (columns 0-3). The enemy board is the same, mirrored only in the view.
- Player cells opened by `slots`: L1-L5 take the first N of `[1,2,0,3,5,6,4,7]`; L6 and later take the first N of `[1,2,5,6,0,4,3,7]`.
- Two reserve cells. Squads in reserve do not fight and do not count as deployed.
- In battle a squad may step to any of the 8 cells of its own board. **[C]**

## 3. Draft
- Unlocked units by level being played: E02 L1; E01 L5; E03 L6; G01, G02, G04 L8; G03 L12; E04 L13; F01-F04 L21.
- Pool = unlocked units of the chosen packs, intersected with the node's `allowed`, sorted by ordinal ID.
- Packs: Ember from L1, Grove from L8, Frost from L21. Choose 1 to `pack_limit` packs.
- L1-L2: two E02 T1 start in the reserve, no shop, credits 0. L3-L8: fixed offers from `fixed_offers.json`. L9+: seeded.
- Seed = first 4 bytes, little-endian, of SHA256 of UTF-8 `contentVersion|nodeID|sortedPacks|sortedUnlocked|node.seed`; lists joined with `,`; 0 becomes 1.
- RNG = xorshift32 (13, 17, 5). `Next(n)` uses rejection sampling: reject values >= floor(2^32 / n) * n.
- Three offers, each an independent uniform draw from the pool, subject to shop variety below. Buying one costs 1 credit, creates a tier 1 squad with the next squad ID, then refreshes the shop.
- **Recruit-shop A+B (approved QA prototype; replaces the "no manual reroll" and "redraw after L20" wording in `spec/DRAFT_AND_SIEGE.md` for this build).** No change to pool, packs, tiers, stars, budgets, prices, targeting or combat. Where the rules here and below differ, this block wins.
  - **One-type pool** (e.g. L3-L4): one real offer is shown, with a note, never three copies. Purchases are unchanged.
  - **A, variety (seeded shops):** with 2 or more types in the pool, a shop never shows three of one type; two of a kind are allowed. One card of a triple is redrawn from the other types, in a random position; a pity card keeps its place. L5-L8 fixed shops are unchanged.
  - **B, free reroll:** once per match from L9; no credit, ad or extra recruit. The new shop holds at least one type that was not displayed and can be bought now (empty board/reserve cell, or an immediate T1 merge). Drought, shop index, credits and purchases do not change. If a merge is owed (pity shop, or last credit with an eligible T1), the new shop keeps a match.
  - **Refusal:** with no such new type, the shop closed, no credits, or the reroll already used, nothing changes: no offers, RNG or reroll spent.
  - **Undo and save:** a reroll ends the current Undo window, and Undo never refunds it. Used state and pity flag are saved; reload gives the same shop. Restarting the attempt restores the reroll and repeats the same draws for the same actions.
  - **Selective Undo (approved 2027-01-02):** reverses the last manual recruit while that squad still stands alone. Moving or swapping any squad, the recruit included, and merges that do not take the recruit in keep the window. Undo removes the recruit wherever it is, returns 1 credit and restores the earlier offers, RNG, shop index, refresh count, drought, purchase history, next squad ID, shop-closed, pity and reroll state. Other squads keep their current cells and tiers; nothing is redrawn. The window ends when the recruit merges (either half), on a purchase that merges at once on a full board, a later purchase (which opens its own), a reroll, battle, restart, retry or reload. It is not saved and is not a sell.
  - **Old saves:** an open L9+ shop of three identical types gets one card replaced on load, the same way each time; credits, drought, squads and later draws are unchanged. Other old shops load as saved.
- A bought squad goes to the first empty open board cell in the opening order, else the first empty reserve cell. **[C]** If there is no space, buying is refused with nothing spent, unless the bought unit can merge at once with an existing T1 of the same type, in which case it merges. **[C]**
- Offers are still generated at 0 credits only if a purchase could follow; at 0 credits the shop is closed and no RNG is consumed. **[C]**
- Pity (seeded only). "Match" = an offer whose unit has a living T1 squad of the same type on board or reserve, and max tier >= 2.
  - If such a T1 exists, that type is in the pool, and the last 2 displayed shops had no match, the next refresh replaces the third offer with a match.
  - If exactly 1 credit is left, a T1 exists and the three offers hold no match, replace the third offer.
  - The replacement is picked with one `Next(k)` over the sorted distinct eligible types.
  - A shop is judged when it is displayed. Drought resets to 0 on a match or when no eligible T1 exists.
- Reading, previewing, saving, loading and refused actions consume no RNG and change nothing.
- Same node, packs, unlock snapshot and action list always give the same offers, squad IDs and result.

## 4. Merge and move
- Merge: same unit, same tier, tier < node `max_tier`. The lower squad ID survives, in the cell of the drop target, at tier + 1 and full HP. **[C: cell]**
- Moving onto an empty open cell moves; onto a different squad swaps. **[C]** Onto a closed cell: refused.
- Battle needs at least one squad on the board.

## 5. Field phase (at most 20 ticks)
**Distance.** `1 + ownDepth + enemyDepth + abs(column difference)`.
Depth of a front squad = 0. Depth of a rear squad = 1 only while a living squad of its own side stands in front of it in the same column, else 0. **[C]** Without this, a melee squad could never reach a rear enemy. It reads as "front squads shield the ones behind them".

**Each tick**
1. Expire statuses.
2. From one snapshot, every living squad decides: skip (chilled), support action, attack, or step.
3. Steps resolve one after another in squad ID order, each decided again from the positions at that moment: a squad that now has an enemy in range stays, and a taken cell is never entered. **[C]** Without this, two melee squads side-step past each other for ever.
4. Attacks and heals from the snapshot are applied together. Deaths are simultaneous; HP never goes below 0.
Player squad IDs are 1..n; enemy IDs are 1001.. in the order of the node's list. "Stable order" = ascending ID.

**Targets.** Nearest living enemy with distance <= range; tie: lowest ID. Phoenix (E04): furthest eligible; tie: lowest ID.
**Targeting trial (test build only, branch `io/targeting-test-20270102`; a proposal, not a locked design).** It replaces the line above for the normal attacks of ranged squads (range > 1, except E04), both sides. Melee, E04, step choice, support actions, splash and chill are unchanged.
- Pick the nearest living enemy in range. Ties, in order: same column as the attacker; enemy front row; Tank role; screen-left to right (column 0 first); front row before rear. Squad IDs are not used.
- Hold that target while it is alive and within range, through chilled and support actions. Retarget only when it is dead or out of range.
- Note: with the distance formula above, a same-column enemy can only tie with another column when a same-column squad stands in front of it, and that squad is nearer. So the same-column tie step does not decide a pick today.
**Step.** Only if nobody is in range: move to the empty cell of the own board that is one orthogonal neighbour away and lowers the distance to the nearest enemy; tie: lowest slot. If none lowers it, stay. **[C]**
**Damage.** `round(attack * affinity)`, min 1, then flat bonuses, then reductions (result min 1), then shield absorbs. Affinity permille 1250 / 800 / 1000.

**Abilities**
| Unit | Rule |
|---|---|
| E01 Guard aura | Once per phase, the first hit on the nearest living ally (not itself; distance by cells; tie lowest ID) is reduced by 2 |
| E02 Vanguard | Its first hit in the battle does +1 |
| E03 Splash | 35% of the damage dealt (half-up, min 1) also hits one living enemy orthogonally next to the target; lowest ID |
| E04 Hunter | Target rule above |
| G01 Roots | +2 shield at the start of each phase |
| G03 Heal | Every 3rd action heals the most wounded living ally in ratio (itself included; tie lowest ID) by 2 x tier, not over full HP, instead of attacking. Nobody wounded: attacks **[C]** |
| G04 Armor | The first hit it takes in each phase is reduced by 2 |
| F01 Guard | +2 shield at field start only |
| F02 Chill | Its first hit in the battle makes that target skip its next action |
| F03 Sturdy | +1 damage while no other living ally is in its column |
| F04 Ward | Every 3rd action gives the living ally with the lowest HP +2 shield instead of attacking |

- Two or more ability reductions on one hit add up. Shields last until used or the battle ends.
- An "action" is an attack or a support action, not a step or a skipped tick.
- Synergy from L12, both sides, **[C: both]**: two or more different unit types of one faction give each squad of that faction +1 shield at field start. Three or more different roles on the player board give +1 progress on the first siege beat.

**Approved QA V1 rules (approved 2027-01-02, QA build only).** `CombatProfile.QaV1`, both sides. Where it differs, it replaces the table and lines above; everything not listed is unchanged.
| Unit | QA V1 rule |
|---|---|
| E01 Guard aura | Once per phase, -2 on the first hit. A front-row Guard protects the living ally directly behind. With none there, or from the rear row, the nearest living ally; ties: same column, front row, screen-left. Squad IDs are not used |
| G01 Roots | No shield. Once per battle, after a tick's hits, if alive below half HP, heals 15% of max HP (not over max). No revival |
| F01 Guard | +2 shield at field start. The first incoming Chill is resisted if it had shield before that hit; later Chills are not |
| F02 Chill | Attacks 1, 5, 9... chill; never a squad that is skipping this tick or already chilled |
| F03 Sturdy | +1 damage for the whole battle if it started alone in its column |
| F04 Ward | Every 3rd action, the living ally with the lowest HP is filled up to shield = Spirit tier + 1 (tiers 1-5: 2, 3, 4, 5, 6). Only the missing amount is added, checked again when it resolves. A larger shield is never reduced |

- No limit on stacking other shields or heals (faction +1 and initial shields stack; heals add up to max HP). No anti-heal.
- A saved battle stores its rules (`CombatRules`). Saves without the field replay under the earlier rules; every new battle uses QA V1.

**End.** All enemies dead and at least one player squad alive: siege. All player squads dead, or both sides dead: lost. Tick 20 reached with enemies alive: lost with partial progress.

## 6. Siege phase (at most 12 beats)
Survivors keep ID, tier, cell and HP. Each beat every survivor contributes, in ID order.
- GATE: 1 each.
- RUNE: 2 if the squad's faction is preferred, else 1. Preferred = `[Ember, Grove, Frost][seed % 3]`.
- TWIN: two seals, floor(goal/2) and ceil(goal/2). Squads are assigned alternately, first squad to the left seal; if a seal is complete the squad helps the other. A single squad alternates by beat. 1 each.
- LIVING: 1 each. After beats 3, 6 and 9, an unfinished core regains 1 (not below 0 progress).
- CRYSTAL: as RUNE; preference moves Ember -> Grove -> Frost each beat, starting at `seed % 3`.
- Progress never exceeds the goal. Done when the goal is reached.

## 7. Result
- percent = floor(50 * clearedShare + 50 * siegeShare), in integers: `(50*cleared*goal + 50*progress*initial) / (initial*goal)`. Cleared = number of enemy squads defeated.
- 3 stars: both phases complete and every deployed squad alive. 2: both complete. 1: percent > 0. 0: otherwise.
- 2 stars complete the node and open the next one. Retry is free and always the same node seed.
- Coins once per receipt: `nodeID|first` pays `reward_coin_first_clear` at 2 stars; `nodeID|third` pays 5 at 3 stars.

## 8. Idle income
- Starts when L4 is completed. Rate per hour = min(24, 6 + 2 * chapters completed). Cap 12 hours.
- Claim = floor(rate * seconds / 3600), with seconds clamped to 0..43200. If the clock went back, claim 0 and keep the later saved time. The unclaimed fraction is carried by moving the claim time only by the whole coins paid; at the cap the claim time becomes now.

## 9. Event log
The battle returns a full ordered list of events (phase start, step, attack, splash, shield, heal, ward, chill, skip, death, beat, contribution, regrowth, synergy, end), each with tick, source, target, amount and HP after. The view plays this list and never decides an outcome.

## 10. Looks, unlock notes and localization
- **Looks (cosmetics):** Four looks come from `economy.json` `cosmetics` (`frame_amber` 150, `banner_grove` 300, `fort_crystal` 600, `champion_skin` 1200). Coins only, no real money, no gameplay effect. `Buy(id)` returns `Ok`, `NotEnough` (with `MissingCoins`), `AlreadyOwned`, `Unknown`, or `SaveFailed`; coins never drop below 0 and each look is bought once. `Use(id, on)` toggles owned looks on and off independently (`Ok`, `NotOwned`, `Unknown`, `SaveFailed`). When a `SaveStore` is attached, purchase/toggle writes the save in the same step and rolls back state on any failed write. Old saves without cosmetic fields load as owning and using none. Damaged entries (unknown ID, duplicates, empty/null, active but not owned) are cleaned on load.
- **Unlock notes:** `PendingUnlocks()` returns unseen grants from `economy.json` `unlocks` whose `level <= highestUnlockedLevel`, ordered oldest first (ascending `level`, then file order), so the UI can show them one at a time. `MarkUnlockSeen(id)` persists the seen state (rolling back if saving fails). Old saves without the `SeenUnlocks` field count every already-open unlock as seen.
- **Localization:** `Localization` supports `en, es, pt-BR, fr, de, it, ru, pl, tr, id, vi, ja, ko, zh-Hans, zh-Hant`, each listed by its own native name. Strings load from `Resources/Strings/<code>.csv` (`key,text`). Choice defaults to `Follow phone` (`system`) and persists in `SettingsStore.LanguageChoice`; changing it updates `Current`, reloads strings/culture, and fires `Changed`. Missing keys fall back to English, then to the key itself with one warning. Phone mapping from `Application.systemLanguage` and `CultureInfo`: Portuguese -> `pt-BR`; `ChineseTraditional` or `zh-TW`/`zh-HK`/`zh-MO`/`zh-Hant` -> `zh-Hant`; other Chinese -> `zh-Hans`; unknown -> `en`. Numbers format with the active language's culture (`1,200` / `1.200` / `1 200`). Legacy `TextService` remains unchanged for old screens.
