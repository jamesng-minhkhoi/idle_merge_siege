# Progress: Idle Merge Siege
Updated 2026-12-30. Resume from here.

## Now
Step 3 of 9 (gate GU), round 2 of at most 3.
- Cold look round 1 is done: `qa/evidence/ui_look/cold_look_round1.md`. Worker A repairs the drawings, brief `.worker/T12_ui_round2.md`. Then render (`ui.sh`), look, new cold look by a new agent.

## Done
- Local git repo, handoff imported unchanged in the first commit. Nothing is pushed.
- Delegated owner decisions logged: D-SHIP-FIRST, D-DELEGATE, D19 to D22. Gate row GC/OWNER_GO added.
- `game/Docs/RULES_CONTRACT.md`: exact rules, with the gaps in the specs settled.
- Rules engine, save store and session. 41 tests pass (`dotnet test game/Tools/DomainTests`, and in Unity).
- Solver and tuner (`game/Tools/Solver`). All 240 levels and all legal pack choices have a 2-star solution. L003, L038, L208 have no 3-star solution found.
- Grey playable game, map to result. 11 PlayMode and 41 EditMode tests pass; tour clean, captures looked at. Nobody has played it by hand yet.
- 12 squads, 5 forts and scenery as models (`game/ArtSource/blender`), in budget. In Unity with light, movement, effects, sound (T08); colours, glow and camera corrected after looking.
- Sound and music from CC0 recordings, proof in `qa/evidence/audio`. Not heard by a person yet.
- `spec/UI_MOMENTS.csv`: 16 moments planned.
- Texts: 136 lines in 15 languages (`content/STRINGS_EN.csv`, `content/strings`), checked by `game/Tools/check_strings.py`. Second reader was an independent AI agent: 166 findings, applied with 7 clearer English lines (`qa/evidence/ui_look/second_reader_findings.csv`). No native speaker has read them. `game/Tools/build_text.py` copies them into the game and cuts the fonts.
- T11: looks bought with earned coins, unlock notes, language service. 54 EditMode, 11 PlayMode tests pass. The screens do not use them yet.
- Android APK built (39.1 MB) and inspected: no network permission, analytics off, stripping Medium with `Assets/link.xml`. Not run on any device, so loading and saving in a stripped build is unproven.

- Real searches: 180 in 15 languages, `release/KEYWORDS.csv` (`game/Tools/keyword_search.py`, `keywords_table.py`). Store art direction D23.

## Next
1. Close gate GU. 2. Styled UI in Unity from the parts. 3. Gate GS slice.

## Waiting (human only, collected for one list at the end)
- The SETUP line of the goal arrived empty (`[..]`): Apple team, Play account, publisher name, support email, bundle ID, browser profile, test phones.
  - Apple: this Mac knows two teams, one individual and one company. Which one to use is not guessed.
  - The bundle ID is permanent after the first upload, so nothing is registered until the account is known. Local builds use a placeholder ID.
- Google Play: if the account is a personal one made after 13 Nov 2023, 12 testers must stay joined for 14 days.

## Known open, never to be written as passed
- GC PROMISE, CORE_TEST, APPEAL: no player has tested the game. Risk accepted by the owner. `--stage handoff` keeps 3 errors for these.

## Workers
- A = agy gemini-helium-high. No shell in headless mode: briefs start with `.worker/RULES_A.md`; the lead runs the tests.
- B = codex. Not used yet.
- Quota 2026-12-30 06:01: A weekly 56%, five-hour 57%.

## Disk
13 GB free on 2026-12-30, under the 15 GB floor. This project uses about 2 GB, all needed. A phone build needs several GB: check first.
