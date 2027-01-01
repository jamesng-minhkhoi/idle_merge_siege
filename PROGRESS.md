# Progress: Idle Merge Siege
Updated 2027-01-01. Resume from here.

## Now
3D look approved for the whole game (D40). Ice Knight, Snow Golem, Frost Witch and Flame Knight exist in 3D behind `PaintedLook.Use3D(true)`; the default is still the 2D look. The last three were shown on the Design board 1 Jan 2027, WAITING for the owner's review; then the other 8 troops, two or three at a time. Star plates are now drawn in front of the troop ahead.
QA branch `io/idle-merge-siege-qa-20261231` merged locally 1 Jan (b28080a) by the owner's decision (D41). The 3D look keeps the approved tray, cards and Fight button, plus undo, bench count and troop names; the 2D look is as the QA branch made it. Not pushed. Tests 1 Jan: EditMode 68/68, PlayMode 82 passed, 0 failed, 1 skipped (Film). The 3D draft camera now follows the phone's bottom safe area. Known: in battle, 3D troops show their stars twice (health bar and base).
Stores: build 2 (2D look) waits for Apple review and is in Google's closed test. Never release build 2; the 3D game goes out as build 3.

## Done
- Local git repo, handoff imported unchanged in the first commit. Nothing is pushed.
- Delegated owner decisions logged: D-SHIP-FIRST, D-DELEGATE, D19 to D22. Gate row GC/OWNER_GO added.
- `game/Docs/RULES_CONTRACT.md`: exact rules, with the gaps in the specs settled.
- Rules engine, save store and session. 41 tests pass (`dotnet test game/Tools/DomainTests`, and in Unity).
- Solver and tuner (`game/Tools/Solver`). All 240 levels and all legal pack choices have a 2-star solution. Every fort has a 3-star solution since T38.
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

- Round 3 and its last faults repaired (T37); ground, wall and trees reach tablet edges. EditMode 56, PlayMode 43 plus film, DomainTests 51 pass (before the ad and price notes left economy.json; rerun on the final version).
- Android APK 61 MB, all large pictures compressed, no INTERNET permission. iPhone simulator build starts, saves and loads again (`qa/evidence/release/ios_simulator_first_start.png`). Neither has run on a real phone.
- Store pictures in 15 languages, two trailers: `release_out/` (not in git), made by `StoreCaptures.Run`, `build_store_art.py`, `build_trailer.py --parts 4.9-13.5,24.5-42`. Forms, review notes, STORE_PLAN and decisions to D36 updated.

- New icon, third of eight in an independent look (`qa/evidence/icon/look_2.md`). Film on the website. Trial Google Play file builds, 61 MB, placeholder ID, not for upload.
- Final version: EditMode 56, PlayMode 43, film test, DomainTests 51 pass. Checker: content 24, release 209 errors open (`qa/evidence/release/`).

- **2026-12-30, look corrected (D37).** The built game did not match the approved picture. Owner approved a repaint with its own texture per material. Release is on hold until it is in the game. Template rules 2.13 (gate GA) added.

- **2026-12-30, 17:00, new look in the game.** Battle view, 8 of 12 painted troops, and all 12 other screens in the approved style (stand-in panels and buttons). EditMode 56 of 56; PlayMode 63 passed, 1 failed (map still shows the old Phoenix picture), 1 skipped. Compared by the lead with the approved pictures on the Design board; the owner has not yet judged these screens.

- **2026-12-30, 17:30, build 1.0 (2) with the new look so far.** iPhone: uploaded, processed, selected for version 1.0, not submitted. Android: `release_out/android/idle-merge-siege-1.0-2.aab`, signed, not uploaded (the owner drags it into the Play draft). Still old look: icon, four troops, some fort pictures. Not run on a phone. Old-look packages and store pictures deleted.
- Android build needs about 5 GB free by itself; run it alone, never beside an upload.

## Next
0. Painting queues T59, T60, T63 are stopped (2D pictures are only guides now; Phoenix picture missing).
0b. Pictures of the running 3D game: `zsh .worker/look3d.sh` (add `IMS_LOOK_FILM=1` for the attack film). HUD parts: `hud_parts.py`, run it alone (it runs out of graphics memory beside another Blender).
Needs `OWNER_STEPS.md`. Then: set ID, publisher and links (`site/settings.json`, `UiLinks`), signed builds, store records, TestFlight and Play test, phone checks, gate GR, submission, release.

## Waiting (human only, collected for one list at the end)
- The SETUP line of the goal arrived empty (`[..]`): Apple team, Play account, publisher name, support email, bundle ID, browser profile, test phones.
  - Apple: this Mac knows two teams, one individual and one company. Which one to use is not guessed.
  - The bundle ID is permanent after the first upload, so nothing is registered until the account is known. Local builds use a placeholder ID.
- Google Play: if the account is a personal one made after 13 Nov 2023, 12 testers must stay joined for 14 days.

## Known open, never to be written as passed
- GC PROMISE, CORE_TEST, APPEAL: no player has tested the game. Risk accepted by the owner. `--stage handoff` keeps 3 errors for these.

## Workers
- A = agy gemini-helium-high. No shell in headless mode: briefs start with `.worker/RULES_A.md`; the lead runs the tests.
- B = codex, out of credits since 2026-12-30 (budget 0). Unity itself runs one at a time.
- Quota 2026-12-30 17:04: A weekly 35%, five-hour 53%; its picture limit resets about 21:05.

## Disk
About 4 to 5 GB free on 2026-12-30, under the 15 GB floor. A phone build needs 5 to 6 GB for a while, so none is started until there is room. After a build delete `game/Library/Bee/artifacts` and `game/Library/Bee/Android`.

## Store pages, 30 Dec evening (build 2)
- App Store: 1.0 (2) SUBMITTED for review 30 Dec about 18:56, up to 48 hours. Manual release: approval makes nothing public.
- Google Play: 16 changes submitted 30 Dec about 19:05 (closed test Alpha with build 2, tester list Internal Testers, listing, rating, all forms). Seen 30 Dec about 19:20: Google shows it published, closed test ACTIVE with 2 (1.0). Testers join at https://play.google.com/apps/testing/com.doclapsoftware.idlemergesiege (owner sends it; the 14 days start once 12 have joined).
- Google rating answers: mild fantasy violence against humans and creatures, childlike style, unrealistic, seen from a distance, no blood; everything else no. Internal test holds an unused draft of the same file.
- Owner still: trader address and phone in both stores; at least 12 testers accept the invite and stay 14 days; back up the Android key and its Keychain password.
- Next: check both reviews; tonight's paintings; build 3 (build number 3) with new icon and store pictures; other 14 store languages.

## Owner correction, 30 Dec 19:45 (D38)
- Troops and fort must be real 3D. Public release on hold (both stores) until this is in the game. Apple build 2 stays in review with manual release: do not release it.
- First: one 3D troop, animated, in the engine beside the approved picture. Then the owner judges it. Tonight's flat troop paintings are reference only.
- HUD faults seen: stand-in buttons and panel, small cards and text, green side bands, troops overlapping tiles, flat and 3D troops mixed.

## 3D samples, 30 Dec 20:30 (D38, D39)
- On the Design board, waiting for the owner's review: Ice Knight second try, 3D fort (707 pieces) with a physics collapse. Blender renders only, NOT in the game.
- Owner asked for agy to do the coding; Claude briefs, renders and checks. Render everything: `zsh .worker/render3d.sh full`.
- After approval: lighter models, into Unity (collapse as recorded movement per piece), HUD sample on the board, then the other troops.
- Disk about 1.6 GB free; a store build needs about 15 GB.
