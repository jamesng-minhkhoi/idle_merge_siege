# Idle Merge Siege — Concept v0.5 / handoff 2026-12-29
**Hào's independent fantasy strategy project. Handoff only.**
## Read first
1. This README and spec/PRODUCT_BRIEF.md (English implementation brief).
2. spec/GAME_DESIGN.md, DRAFT_AND_SIEGE.md, COMBAT_RULES.md, FTUE.md, LEVEL_DESIGN.md (locked mechanics; candidate numbers).
3. content/LEVELS.csv + campaign.json (200+40 draft nodes), UNITS.csv + units.json (12 candidate units), economy/forts JSON and STRINGS_EN.csv.
4. creative/OWNER_BOARD.md; five concept PNGs; A is selected direction, B/C archive. creative/wireframes/HUD_contract.html is editable schematic, not screenshot.
5. prototypes/IMS_v05_mechanics_demo.html offline simplified 3-stage mechanic demo; prototypes/Greybox_v0.3.html older 3-level greybox. Read PROTOTYPE_LIMITATIONS.md and test report. Neither validates full game.
6. research/BENCHMARK.csv (24 games + 19 refs), DECISIONS.csv, QUESTIONS.csv; qa/GC_TEST_KIT.md, QA_TEST_MATRIX.md, GATE_REPORT.csv, scorecard; checker report.
7. Technical, economy, audio, release files. No licensed audio assets, Unity project, signing/publish, actual IAP/ads or final store screenshots in handoff; future production gates remain closed.
## Approval / review
A hand-painted miniature approved 16:08 VN Dec 29. Layout, exact unit stats, AI, pack/fort numbers, star condition, economy balance and actual runtime assets are not validated through playtest. No playtest fabricated. GC remains blocked on actual interviews/core/appeal and owner GO after results. User requested handoff only. Do NOT interpret handoff as production authorization.
## Template provenance
Public upstream https://github.com/jamesng-minhkhoi/game-production-template commit 4e532dc2633157de909e15f81efe2489afb1f3dc, v2.4; updated 2026-12-30 to commit 071155c82e70bf9a078bd08091293a456fcb9a8a, v2.12 (template changes merged, project content kept; see CHANGELOG.md). Derived a separate copy, upstream unchanged; UPSTREAM_TEMPLATE_MANIFEST.json retained, project PACKAGE_MANIFEST.json generated after deliverable. Checker and form labels unmodified; real evidence gates remain open. Run python3 tools/check_handoff.py --stage template; --stage handoff truthfully reports blockers; run tools/validate_design.py for static structure checks.
