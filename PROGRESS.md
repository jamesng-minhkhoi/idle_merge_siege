# Progress: Idle Merge Siege
Updated 2026-12-30. Resume from here.

## Now
Gate GS, the first finished slice (forts 1 to 10), maturity round 1 of at most 3.
- Styled screens are in the game. Film with sound: `qa/evidence/slice/slice_2026-12-30.mp4`, recorded by `FilmTests` through real touches (`IMS_FILM_OUT=... `).
- Blind review of art, setting, effects and interface running; findings become round 1 in `qa/ROUND_LOG.csv`.
- First iPhone simulator build being made.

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
- T11: looks bought with earned coins, unlock notes, language service. 54 EditMode, 11 PlayMode tests pass. 
- Android APK built (39.1 MB) and inspected: no network permission, analytics off, stripping Medium with `Assets/link.xml`. Not run on any device, so loading and saving in a stripped build is unproven.

- Real searches: 180 in 15 languages, `release/KEYWORDS.csv` (`game/Tools/keyword_search.py`, `keywords_table.py`). Store art direction D23.

- Styled interface, app icon (`game/Assets/IMS/Icon`), solution player as free help.
- Four scripted newcomers finish forts 1 to 10 by touch alone (`NewcomerTests`). Help now also comes to someone stuck before the first fight.
- Battles play blow by blow (fort 10: 9 s, was 3.5 s). 55 EditMode and 22 PlayMode tests pass.

## Next
1. Repair the worst findings, film again. 2. Simulator run. 3. Store pictures, trailer, website, forms and review notes as finished files. 4. Gate GR.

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
- Quota 2026-12-30 07:30: A weekly 48%, five-hour 19% (back 10:08 local).

## Disk
11 GB free on 2026-12-30, under the 15 GB floor. This project uses about 2 GB, all needed. A phone build needs several GB: check first.
