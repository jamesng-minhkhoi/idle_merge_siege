# Progress: Idle Merge Siege
Updated 2026-12-30. Resume from here.

## Now
Step 2 of 9: worker A writes the level solver (`.worker/T02_solver.md`) and the grey playable L1-L10 (`.worker/T03_grey_ui.md`).

## Done
- Local git repo, handoff imported unchanged in the first commit. Nothing is pushed.
- Delegated owner decisions logged: D-SHIP-FIRST, D-DELEGATE, D19. Gate row GC/OWNER_GO added.
- `game/Docs/RULES_CONTRACT.md`: exact rules, with the gaps in the specs settled.

- Rules engine, save store and session: `game/Assets/IMS/Domain`, `Application`. 41 tests pass (`dotnet test game/Tools/DomainTests`).

## Next
1. Run the solver, balance nodes nobody can win. 2. Open the Unity project, run ProjectSetup, PlayMode tests and the tour. 3. Play it. 4. Gate GU.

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
- Quota 2026-12-30: A weekly 68%, five-hour 95%.

## Disk
15 GB free at the start. Check before every native build.
