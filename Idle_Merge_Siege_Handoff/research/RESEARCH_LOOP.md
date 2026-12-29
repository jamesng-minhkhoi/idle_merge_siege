# Research loop
Status: READY. This file is process, not a form to fill. Fill `research/QUESTIONS.csv`.

## Why this exists
Research done once at the start answers the questions of the start. Later the game, the market and the store rules change, and guesses quietly become facts. This loop keeps every important question tied to a decision, looks for proof against the answer, tests the answer in the game, and reopens it when something changes.

## Two types of question
- **`fact`**: a store rule, a size, a price, a version. One current official page or one own measurement settles it. Fill `evidence_for`, `answer`, `last_looked` and `review_by`; nothing more is needed.
- **`judgement`**: what players want, what feels good, how much is enough. Use the full loop below. Keep these few: ten good questions are better than fifty filled rows.

## One turn of the loop
1. **Ask.** Write a question whose answer would change a decision. Name the decision and what finding would change it. If nothing would change it, do not research it.
2. **Look.** Start with the closest games, seen directly. Then people who made such games, then official rules, then players' own words in recent low reviews. Two pages repeating one source count as one.
3. **Look for the opposite.** Search for a successful game that does it differently and for a failed game that did what you plan. Record it in `evidence_against`. It must be different evidence from `evidence_for`. If there is none, write `NONE_FOUND:` and where you looked.
4. **Answer** in one or two sentences, with HIGH, MEDIUM or LOW confidence. Say what was seen, what is inferred and what is unknown.
5. **Decide**, and link the decision.
6. **Test in the game.** Turn the answer into something that can fail: a number in a simulation, a task for a new player, a score from an outside reviewer. If only real players can answer it, write `LIVE:` and the `measure_id` from `release/LIVE_PLAN.csv`.
7. **Close or reopen.** `CONFIRMED` or `REFUTED` with the result. A refuted answer changes the decision the same day: set the old one to `REPLACED`, add the new one, link it, and write what changed in `what_changed`.

## When to stop looking
Stop a question when the last two independent sources did not change the answer and the search for the opposite is done. Record `sources_checked` and `last_changed_at_source`; the difference must be at least 2. If time runs out first, set confidence to LOW, choose the option that is easiest to undo, and rely on the test. Spend effort by cost of being wrong: much for things hard to undo (kind of game, art style, business model, platform), little for things changed in an hour.

## When it runs
| Loop | When | Typical questions |
|---|---|---|
| R0 Idea | Before gate GC | Who wants this, what do they play today, why would they switch, what killed similar games? |
| R1 Scope | Before the brief is locked | How much content, which look, which business model, which countries and rules? |
| R2 Slice | While building the first finished slice | Does the core action feel right beside the closest games? What do new players miss? |
| R3 Round | In every maturity round | What did the last round get wrong? What is new in the charts and in low reviews? Which answers are out of date? |
| R4 Store | Before the release candidate | Current store rules, sizes, prices, review refusals for this kind of game, how the closest store pages look |
| R5 Live | After release, on the dates in `release/LIVE_LOOP.md` | Where do real players stop, what do they complain about, which guess was wrong? |

Set `loop` to the first loop in which the question was asked. `status` is `OPEN`, `ANSWERED`, `TESTING`, `CONFIRMED`, `REFUTED` or `RETIRED`. Retire an answered question that no longer matters (the feature is gone, the step is done) and give the reason in `what_changed`; keep the row.

## Earning is researched too
Every game answers at least one `judgement` question of the family `monetization` in R0 or R1, even if the answer is "it earns nothing". Typical questions, for the kind of game in the profile:
- R0: how do the closest games earn, and what do their players pay for gladly or complain about?
- R1: which offers fit this game, at what moment does the player first want each one, what is the free way, which adverts would harm play?
- R2: do new players find the first offer, understand it and call it fair?
- R4: what are the current store rules and fees on purchases, chances, adverts, consent and children (type `fact`)?
- R5: which offer or advert do real players use, and does it cost us returning players?

Write each chosen offer and advert as one row in `spec/OFFERS.csv`.

## Being found is researched too
Before release, at least one `judgement` question has the family `aso`: which words do players of this kind of game really search with in each launch language, and where can a new game be seen? Method: `release/ASO_LOCALIZATION.md`.

## What reopens an answer
- its `review_by` date has passed (30 days for store rules, prices and SDKs; 90 days for the market; never more than 180 days after `last_looked`). Looking again means opening the sources again: set `last_looked`, and write in `what_changed` what is different, or `nothing` and which pages were opened. Moving the date without looking is a false record;
- a test in the game or a real player contradicts it;
- the owner corrects something it was the reason for;
- the game changed enough that the closest games are now different ones.

## Rules
- Never research one kind of game and apply it to another without saying so. Compare with `spec/GAME_PROFILE.md`.
- Never use a published number (return rate, price, share of paying players) as a target until you know which kind of game, which year and who measured it.
- Everything cited is a row in `research/BENCHMARK.csv` with its `kind`: `game`, `official`, `talk`, `review` or `own_test`. For a page, `title` is the page and `studio` its publisher. Only `game` rows count towards the games studied.
- A page you could not open is not a source. A search summary is a lead, not evidence.
- Do not contact people, publish tests or spend money on adverts without the owner's yes.
