# Game profile (fill first; every other file is read through it)
Status: DRAFT — project-specific handoff, not verified production evidence
In this and all other forms: keep the questions as they are and write the answer in place of the blank placeholder. The checker reports a question that was removed. If it has no meaning here, answer `none: reason`.
This template serves any kind of game. Its rules use the neutral words below. Say once what each word means in this game, and use this game's own words in all other files. If a word has no meaning here, write `none` and why; do not invent a feature so that a rule fits.

| Neutral word | Meaning | In this game |
|---|---|---|
| Core action | What the player does most, second by second | Recruit tier-1, drag identical troops to merge, place squads in formation |
| Unit of play | One start-to-finish piece: level, match, race, run, puzzle, chapter, day | A campaign node, 2-phase automatic fantasy battle and siege objective |
| Pressure | What makes the core action interesting: a rival, a clock, scarcity, a hazard, the puzzle itself, a hard choice | Limited recruitment credits/slots, different enemy affinity/role, fort puzzle, soft draft variance |
| Setback | What going wrong looks like, or `none` if the game has no failure | Partial progress or defeat, 0/1 stars; restore all units on free retry, no permanent loss |
| Payoff | The moment the player plays for | Merge pop, two-phase capture, stars and map banner, unlocking land |
| Focus | What the eye should be on: a character, a vehicle, a board, a word, a hand of cards | Player and enemy two-row formations, target arrows and fort goal |
| Setting | What fills the screen behind the focus: a world, a table, a page, an abstract field | Original hand-painted miniature fantasy diorama with parchment/wood/ceramic UI |
| Progress | What the player keeps after a unit of play | Best stars, clear IDs, land/barracks idle coins, unlocked packs/roles/cosmetics only |
| Finished slice | The smallest piece that shows the whole game at final quality (gate GS) | First 10 minutes / L1–10: full real art, first pack, first draft, Rune Siege L10, home/results, test commerce and audio |

## The same words in very different games
Examples only. They show that the words stretch; they are not options to choose from.

| Word | Match puzzle | Racing | Idle builder | Story game | Card duel | Action |
|---|---|---|---|---|---|---|
| Core action | Swap two pieces | Steer and brake | Choose what to build next | Choose a reply | Play a card | Aim and move |
| Unit of play | A board | A race | A visit of a few minutes | A chapter | A match | A level |
| Pressure | Moves left | Rivals and the clock | Limited resources | Consequences | The other player | Enemies |
| Setback | Out of moves | Finishing late | none | A choice that costs something | Losing the match | Losing the level |
| Payoff | A chain reaction | A clean overtake | A leap in output | A turn in the story | A combination that wins | A big enemy beaten |
| Focus | The board | The car | The building being grown | The speaker | The hand of cards | The hero |

## What this game is and is not
- Two or three things this game must do better than its closest games, in one line each: One-hand merge with meaningful composition; forecast both army and fantasy objective; forgiving repeatable map progress without paid power.
- Business model: free with purchases, free with ads, paid once, subscription, or none; and why it fits this game: Free with optional cosmetic purchases and optional rewarded ads; no forced ad or permanent power. D10.
- Played alone, with others at the same time, or with others in turns; online needed or not: PvE single-player offline core; network only for approved store/analytics and optional ads, no gameplay dependency.
- Natural length: a game to finish, or a game to return to for months or years: Return across weeks/months; finite 200 nodes + optional repeat/daily/endless D05.
- Audience age, and whether children are likely players (changes ads, data and chat rules): ASSUMED teens/adults, 13+ design target, stylized fantasy non-graphic. Children may encounter it; validate actual age rating/audience before SDKs; no targeting minors or behavioral tracking.
- What must be made separately for each language, not only translated (word lists, letters, difficulty, humour, bad-word filter), or `none`: none: no new word lists; English is the source text; all strings externalized by key and translated into the other 14 launch languages after the finished slice (D18).
- **Platforms at launch:** iOS, Android
- **Launch languages:** en, es, pt-BR, fr, de, it, ru, pl, tr, id, vi, ja, ko, zh-Hans, zh-Hant
- **Players have accounts:** no — local profile; restore platform purchases through authorized store; account/cloud save later optional
- **Online with other people:** no — PvE only
- **Children are likely players:** no — not specifically targeted to children; classification and actual audience must be rechecked before release
- **Players make things others can see:** no — no UGC/chat
- **Costs money to download:** no — free download
- **Shows adverts:** no — version 1 has none (D-SHIP-FIRST); optional rewarded adverts may come in a later version

Write platforms as `iOS, Android` and languages as codes, the main one first, for example `en, ja, pt-BR`. The default is all 15 languages listed in `release/ASO_LOCALIZATION.md`; fewer needs a LOCKED `owner` decision whose value begins with `LANGUAGES`. Begin each of the six answers with `yes` or `no`; a reason may follow. A yes to accounts makes the deletion page necessary (`release/WEBSITE.md`). Each `yes` to the other five switches on a module: copy its rows from `qa/MODULE_ROWS.csv` into the scorecard (`online`, `children`, `user_content`, `paid_once`, `adverts`, in this order). Leave the others out. Look up the current official rules for children, player content and online play; the rows say what to prove, not what the law is.

## Rows that do not apply
A scorecard row may be `NOT_APPLICABLE` only when the profile makes its question meaningless, not because it is hard or late. Rows that may be left out: FM4, CF2, CF3, CH1, all DP and RT rows, ST1, MK4, all MN rows, any module row, and the AU rows when a LOCKED `owner` decision with the value `SILENT` says the game has no sound. All others apply to every game. Record one LOCKED decision per group of rows in `research/DECISIONS.csv` and name its ID in the row's `open_finding`. Then add what this kind of game needs instead: extra rows with IDs starting `X`, for example fairness of matches in a versus game, time without a session in an idle game, or tension between scenes in a story game. At least two `X` rows are required, because every kind of game has something the common rows do not ask.
Extra rows and their reasons: X01 seeded draft fairness; X02 two-phase carryover and fort solve diversity; X03 offline reward/idempotency; X04 chapter novelty QA.
