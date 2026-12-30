# Template changes
## 2.13 (2026-12-30)
Reason: a finished game did not look like the picture its owner had approved; the repainted art then looked generated, and after that too clean.
- New gate GA in `qa/ART_LOOK_GATE.md` and checker stage `--stage art`: one example beside the approved picture before the set is made. `content` and `release` need it too.
- New `spec/MATERIALS.csv`: each material has its own mark, amount and light. The checker refuses shared marks, "add texture", and one amount everywhere.
- New `research/ART_CRAFT.md`: seven signs of a generated surface, signs of too clean, method, one-minute tests.
- New scorecard row VA5, and check LOOK_MATCH in gate GR on the exact build.
- "When a look is rejected" now separates design from finish. Lessons L45 and L46.
- It is the default. Only a LOCKED owner decision beginning with `ART_FINISH` lifts the material rules; the comparison with the approved picture stays.
- Projects started before 2.13: add the two files, the empty CSV, row VA5 and LOOK_MATCH, save the approved picture, then run the gate on the current look.
- Known limit: the checker sees that the comparison was made, not that the two pictures match. COLD_LOOK and the owner do that.
## 2.12 (2026-12-30)
Reason: the owner found that a game in 15 languages gave the player no way to choose one.
- "Changing the language" in `release/ASO_LOCALIZATION.md`: where, how to find it without reading the current language, what must not be lost.
- New check `LANGUAGE_CHOICE` in gate GR, per platform on a real phone. It can be left out only by a game with one language.
- Row LC1 and the screen list in `spec/HUD_UI_BIBLE.md` name the choice.
- Lesson L44.
- Projects started before 2.12: add the choice to the settings and the check to gate GR. A build already in review need not be pulled back; the choice goes into the next update.
- Known limit: the checker sees that the test was done, not how easy the choice is to find.
## 2.11 (2026-12-30)
Reason: the owner found a finished game's website to be a bare placeholder, and asked for pages designed from research and from the game itself, without one look for all.
- New `research/WEBSITE_CRAFT.md`: a method, questions, very different examples, seven tests, signs of an undesigned page. It prescribes no layout.
- New `release/SITE_BRIEF.csv`: pages studied, what is only this game's, two ideas, the pick, and a stranger's words. The planning rows are needed from `--stage content`, the judged result for `--stage release`.
- `release/WEBSITE.md`: a plain page is never the home page; look and order are open.
- Lesson L43.
- Projects started before 2.11: add the two files and expect new errors until the brief is answered.
- Known limit: the checker sees that the work was done and judged by someone else, not that the page is beautiful.
## 2.10 (2026-12-29)
Reason: the owner found the first levels of a finished game too hard for new players, which costs players and income.
- New `research/FIRST_MINUTES.md`: easier first, then show, then always a way on; the help ladder; what that means in nine kinds of game and in games that are hard on purpose; evidence with its limits.
- New `spec/FIRST_STEPS.csv`: every step of the first units, how it is shown without words, what it forgives, and the free way on. The checker needs it from `--stage content`.
- New scorecard row FM5: four newcomers played by the computer finish the first units. Needed for gate GS, beside the three people of FM3.
- Lesson L42.
- Projects started before 2.10: add the two files and row FM5, and expect new errors until the first steps are planned.
- Known limit: the checker sees that a way on is written down, not that it works; FM5 and FM3 show that. The start numbers are rules of thumb.
## 2.9 (2026-12-29)
Reason: first store pages in 15 languages and first upload, done in the browser.
- "Fifteen languages in the store pages" in `release/STORE_RUNBOOK.md`: the order that works, and the slips to avoid.
## 2.8 (2026-12-29)
Reason: the owner tried a finished game and found it in English only. All popular languages are now the default.
- "Languages every game speaks" in `release/ASO_LOCALIZATION.md`: 15 languages and how to build for them.
- The checker names each usual language that is missing, unless a LOCKED owner decision begins with `LANGUAGES`.
- A language no longer waits for a fluent speaker; it is checked automatically and by a second reader, and named to the owner.
- Lesson L41.
- Projects started before 2.8: add the languages, or record the owner's decision.
- Known limit: Arabic, Hebrew, Hindi and Thai are not in the default, because they need layout or letter work.
## 2.7 (2026-12-29)
Reason: the owner asked to ship first and improve later, to have store setup done in the browser, and never to repeat the naming research.
- New `research/NAMING.md`: measured names from US, UK and Vietnam charts, shapes, rules and method. New `tools/name_check.py`.
- "Shipping first" in `release/STORE_PLAN.md`: what holds a release and what waits for an update.
- "Store setup in the browser" in `release/STORE_RUNBOOK.md`: who does which step.
- Lessons L39 and L40.
- Known limit: the name check covers the App Store search only; Google Play, the web and trademark registers are checked by hand.
## 2.6 (2026-12-29)
Reason: the owner of a second game had to ask whether store setup, ASO, screenshots and the demo video were done. The instructions were there; the plan and the reports did not show the work.
- New `release/STORE_PLAN.csv` with 21 jobs every game needs, and `release/STORE_PLAN.md` with the rules.
- The checker needs rows started and done on time at `handoff`, `content`, `release` and `live`, refuses moved dates and removed rows, and prints the state of the store work at every stage.
- Reports to the owner always include the store line. Lesson L38.
- Projects started before 2.6: add both files, enter the true state, and expect new errors for rows that are late.
- Known limit: the checker sees that proof exists, not that a console is really filled in.
## 2.5 (2026-12-29)
Reason: a second game reached the owner with popups and a HUD that "look AI generated". The advice was already in the HUD bible, but nothing checked it before the look was built.
- New gate GU in `qa/UI_LOOK_GATE.md` and checker stage `--stage ui`: comes before any styled interface; the game stays plain grey until then. `content` and `release` need it too.
- New `spec/UI_MOMENTS.csv`: each HUD, screen and popup is a named thing with its own detail, picture, main and dangerous action. The checker refuses "panel", popups that differ only in text, a dangerous action as the loudest one, and generated parts.
- New `research/UI_CRAFT.md`: what studios say, what 16 games' store pictures showed, the method, one-minute tests.
- Scorecard row UI7. The first slice now also needs UI1, UI6 and UI7. Lesson L37.
- Projects started before 2.5: add the two files, the empty CSV and row UI7, then run the gate on the current look.
- Known limit: the checker cannot see whether something looks generated. COLD_LOOK and the owner's pick do that.
## 2.4 (2026-12-27)
Reason: the owner asked for instructions for the game's website, which the stores need for submission.
- New `release/WEBSITE.md` and `WEBSITE_PAGES.csv`: home page that presents the game, privacy, support, terms, account deletion, `app-ads.txt`, free hosting. Profile question `Players have accounts`.
- `--stage release` needs each page the game requires: live address, evidence, date and the owner's approval.
- Vercel's free plan is not for commercial use by its terms, so Cloudflare Pages is the default.
## 2.3 (2026-12-27)
Reason: the owner asked about store search (ASO) and localization. The template had one line on store text.
- New `release/ASO_LOCALIZATION.md`, `KEYWORDS.csv`, `LISTINGS.csv`, scorecard row MK6, and `Launch languages` in the profile.
- `--stage release` needs a page and at least five searched phrases per store and language, checks lengths and repeated search words, and needs a second reader, an `aso` question and a `discovery` measure.
## 2.2 (2026-12-27)
Reason: the owner asked whether purchases and adverts are in the research gates. They were tested late, but nothing demanded research on how the game should earn.
- `--stage handoff` needs a researched, LOCKED `monetization` decision for every game, and `spec/OFFERS.csv` with a reason, a free way and two similar games for each offer and advert.
- Gate G3 has named checks. LIVE_PLAN has a column `area` and needs an `earning` measure when the game earns.
## 2.1 (2026-12-27)
Reason: the owner asked whether store design and video are included. The instructions were, but the checker accepted one icon as the whole set.
- `--stage release` now needs the full store set per platform, a promo video with storyboard, and the owner's recorded yes (G5, STORE_ART_YES).
## 2.0 (2026-12-27)
Reason: the owner asked for gaps, further gates and research loops, and for a template that fits any kind of game. The old text and checker assumed an action game.
- **Any kind of game:** new `spec/GAME_PROFILE.md` translates neutral words into each game's own. All files reworded. Rows without meaning can be left out with a LOCKED decision; at least two own rows (X...) are added. Five yes/no answers in the profile switch on extra rows from `qa/MODULE_ROWS.csv`: online, children, user_content, paid_once, adverts.
- **Research loop:** `research/RESEARCH_LOOP.md` and `QUESTIONS.csv`, from idea to after release. Facts need one official source; judgements need a search for the opposite, a stop rule, a test in the game and a date to look again. BENCHMARK has a new column `kind`.
- **New gates:** GC (idea) and GR (the exact store build on real phones, per platform). G6 is now checked. New checker stages `concept` and `live`; `release/LIVE_LOOP.md` and `LIVE_PLAN.csv`.
- **Other:** list of slow store steps, `spec/PLAN_BUDGET.md`, safe keeping of keys, one list of owner points (silence is not a yes), private test uploads allowed before gate GS.
- **Checker rewritten.** GATE_REPORT is a history with a new column `platform`; the newest row counts. Emptied forms, wrong file types and evidence outside `qa/evidence/` are refused. `tools/test_checker.py` runs eight kinds of game through every stage tries known ways to cheat, and tries honest variations that must pass. `tools/form_labels.json` lists every question of the blank forms, so a removed one is noticed; `tools/update_manifest.py` rebuilds it.
- Projects started from 1.x: add the new columns and files before using the new checker.
- Known limit: the checker sees structure, not truth. Invented text, a false date or one capture used for many rows still needs a reader who checks.
## 1.5 (2026-12-27)
Reason: a check against the full list of what the owner had to correct by hand on the first game. Most of look, sound and content was already covered; collecting and store art upkeep were not.
- New scorecard row MN4 (something rare to want, and a collection page). RT4 no longer forbids long prices for rare extras.
- Store art: on the board from day one, owner approval before upload, both picture directions compared, checked again for every update (MK2).
- Test runs are muted. Intake question 14. Lessons L26 to L29.
## 1.4 (2026-12-27)
Reason: after version 1.0 went to the stores, the owner still had to point out by hand that the HUD looked AI-made, the cast had no clear roles, the player only steered, the content lasted a day or two, and the designs were impossible to follow.
- New scorecard rows: UI5 (made by hand), UI6 (designed by moment), CH1 (cast and classes), CF3 (things to do in a fight), RT5 (how long it lasts). The first-level gate now needs UI5.
- HUD_UI_BIBLE: design by moment; how to avoid the generated look. Picture generators make sketches, final UI parts are modelled or drawn.
- MATURITY_LOOP: what to do when a look is rejected. AGENTS: one board for the owner, look approval before building, corrections are patterns.
- Owner intake: lifespan and ranked play, backup tools, what to review. Lessons L17 to L25.
## 1.3 (2026-12-26)
Reason: the same game still reached the store stage with script-made sound, weak effects and environments, a late shop and rejected store pictures. Rules existed for some of these, but nothing stopped the work. The owner chose the answers: free licensed sound libraries, one finished level first, and prevention of cheap look and sound, late shop and time spent on small fixes.
- New gate GS in `qa/FIRST_LEVEL_GATE.md` and a new checker stage, `--stage content`.
- New scorecard rows: VA4, AU3, MN1, MN2, MN3, MK5. New columns: `source_type` and `source_url` for sounds, `player_visible_change` for rounds.
- Sound source rule; layers every hit needs; work order; store picture quality bar.
## 1.2 (2026-12-25)
Reason: in the first game made with this template, the owner had to ask separately for effects, a guide, languages, a story, better art, a better HUD and more depth.
- New: `qa/MATURITY_LOOP.md`, `qa/MATURITY_SCORECARD.csv` (40 checks), `qa/ROUND_LOG.csv`, `spec/GAME_FEEL.md`, `spec/OWNER_INTAKE.md`, `research/LESSONS.md`, `tools/update_manifest.py`.
- New gate GM. The checker refuses `--stage handoff` until targets are set from references, and `--stage release` until the loop's stop rule is met with files in `qa/evidence/round-N/`. An independent agent tried to cheat the first version and succeeded; those holes are closed.
- Scope limits must be compared with real games before they are locked. A depth table was added to GAME_DESIGN.
- Research is one list of 20 games with at least five studied in depth per decision, instead of 20 new games for every decision, which nobody completed honestly.
- Look and HUD options come before building; one approved scene comes before all other art; store pictures come last.
