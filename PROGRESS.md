# Progress: Idle Merge Siege
Updated 2026-12-30. Resume from here.

## Now
Step 3 of 9 (gate GU) with step 4 prepared.
- T09 (worker A): 17 repairs to the interface parts and drawings, `game/ArtSource/ui/**`, brief `.worker/T09_ui_repairs.md`.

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

- Real searches: 180 in 15 languages, `release/KEYWORDS.csv` (`game/Tools/keyword_search.py`, `keywords_table.py`). Store art direction D23.

## Next
1. Render T09, look at every drawing, cold look by an independent agent, gate GU. 2. Styled UI in Unity from the parts. 3. Gate GS slice.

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
- Quota 2026-12-30 05:28: A weekly 62%, five-hour 82%.

## Disk
13 GB free on 2026-12-30, under the 15 GB floor. This project uses about 2 GB, all needed. A phone build needs several GB: check first.
