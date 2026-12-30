# Progress: Idle Merge Siege
Updated 2026-12-30. Resume from here.

## Now
Gate GS, maturity round 3 of 3 (the last).
- Round 1 and 2 are in `qa/ROUND_LOG.csv`. Round 2 scores by a Gemini session that saw film sheets only: art 4.5, setting 4, effects 3.5, HUD and menus 4.5 (target 8 each).
- Codex works on `.worker/T33_round3.md`: march over the bridge, gate damage, shots and hits, contrast.
- Then: full tests, film, final independent review with stills and film. An area still under 8 stays open as "left for an update".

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
- Round 2 (ec302e1, a9a67a4): hits land on impact, war banners, props per land; endless loop in crowded health bars found and fixed; bought looks now show in play; pictures compressed on phones (223 were not); store picture, trailer and capture tools; draft store forms in `release/forms`; website built in `site/`, not online.

## Next
1. Full tests and film of round 3, final review. 2. `StoreCaptures.Run` (IMS_STORE_OUT), then `game/Tools/build_store_art.py` and `build_trailer.py`. 3. Android bundle and size, iPhone build. 4. Tune L003, L038, L208. 5. Gate GR.

## Waiting (human only, collected for one list at the end)
- The SETUP line of the goal arrived empty (`[..]`): Apple team, Play account, publisher name, support email, bundle ID, browser profile, test phones.
  - Apple: this Mac knows two teams, one individual and one company. Which one to use is not guessed.
  - The bundle ID is permanent after the first upload, so nothing is registered until the account is known. Local builds use a placeholder ID.
- Google Play: if the account is a personal one made after 13 Nov 2023, 12 testers must stay joined for 14 days.

## Known open, never to be written as passed
- GC PROMISE, CORE_TEST, APPEAL: no player has tested the game. Risk accepted by the owner. `--stage handoff` keeps 3 errors for these.

## Workers
- A = agy gemini-helium-high. No shell in headless mode: briefs start with `.worker/RULES_A.md`; the lead runs the tests.
- B = codex, in use. Unity itself runs one at a time.
- Quota 2026-12-30 13:28: A weekly 49%, five-hour 100%.

## Disk
About 7.4 GB free on 2026-12-30, under the 15 GB floor. After a phone build delete `game/Library/Bee/artifacts` and `game/Library/Bee/Android`.
