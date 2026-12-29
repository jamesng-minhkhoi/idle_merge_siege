# Acceptance matrix (planned unless explicitly observed)
| ID | Test | Expected | State |
|---|---|---|---|
| D01 | identical seed/node/pack/action list with preview and save | exact offer arrays, credits/pity/cursor equal | prototype unit tests subset only |
| D02 | eligible T1 and final credit / 2 drought shops | duplicate displayed and buyable | prototype unit tests subset only |
| D03 | change packs or reopen saved run | no prior offers retained or silent reroll | contract, native pending |
| M01 | same exact type+same tier, max tier / invalid drop | allowed merge once; invalid no mutation | prototype unit tests subset |
| M02 | touch drag and tap, full reserve, disabled controls | no spend/wrong merges; tap fallback | real phone pending |
| C01 | target stable tie/range/row/ability | deterministic field result; ordinary range vs special clear | candidate simplified demo, native pending |
| C02 | simultaneous KO and empty board | no siege without survivors | native pending |
| S01 | field → siege phase | same survivors/HP/tier, objective preview matches | simplified demo subset |
| S02 | all 4 objective families soft preferred | no hard faction lock; 3 viable solutions each representative sample | pending |
| R01 | star 0–3, best stars/pct, 2-star unlock, free retry | reveal correct; grant once | prototype tests subset, save native pending |
| E01 | duplicate result callbacks/reopen/withdraw | ledger idempotent, coin correct | native pending |
| E02 | negative clock, 12h clamp, long return | no mint/negative/duplicate | candidate arithmetic only |
| UX01 | first action/time, guided levels, no shop interruptions | L1/3/10 targets real people | not run |
| UX02 | 360×640/780, 130% font, color vision, motion settings | no overlaps, target >=48dp | wireframe only; real device pending |
| PERF | 20min min phone, p95, RSS, thermals, scene load | budget in tech spec | not run |
| AUDIO | final real assets, license manifest, mix on two phones | verified rights + independent score >=8 | blocked unacquired |
| COMMERCE | sandbox cancel/restore/no-fill/decline | cosmetic only, reward once no live charges | not run |
| RELEASE | actual native signed exact build, offline, interrupt, permissions, stores | all gate GR checks and approval | not authorized |
