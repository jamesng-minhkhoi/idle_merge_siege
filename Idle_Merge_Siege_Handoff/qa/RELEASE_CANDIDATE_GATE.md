# Release candidate gate (gate GR)
Status: READY. This file is process, not a form to fill. Record results in `qa/GATE_REPORT.csv` with gate_id `GR`.

## Why this exists
In the first game made with this template, a version was sent to both stores and only then opened on a real phone in a new way. The shop closed the game when it was opened before the payment service was ready. The review had to be cancelled and everything sent again. Development builds, test builds and automatic tours had all passed.

## Rule
Test the **exact file that will be submitted**, installed from the store's own test channel (TestFlight, Google Play testing), on at least one real phone per platform, before asking for review. Write one row per check and platform, with `platform` as in `spec/GAME_PROFILE.md`. Simulators do not count here. All checks of one platform name the same build number. **Any new build starts this gate again from zero.** Submitting first and testing later is not allowed.

| check_id | What to do |
|---|---|
| CHANGES_SINCE_ROUND | List every change since the build of the last maturity round. Anything a player can see or hear was captured and compared again |
| CLEAN_INSTALL | Install on a phone that never had the game. Play from the first screen to the end of the first session |
| OFFLINE_START | Start in flight mode, open **every** screen, then switch the network on while playing |
| SLOW_SERVICES | Open every screen that uses an outside service (shop, ads, sign-in, scores) within the first two seconds after starting, and again with a very slow network |
| UPDATE_KEEPS | Install the last public version, make progress and own something, update to this build: nothing is lost. First release: update from the previous test build |
| INTERRUPT | Call, lock, switch app and force-close during play, during a purchase and during an advert |
| BUY_AND_RESTORE | One test purchase of each product type, a cancelled one, and a restore, through the store's test account |
| ADS_SAFE | Adverts load in test mode only for testers; no real advert is tapped by the team; no advert available is handled |
| ALL_LANGUAGES | Every screen in the longest language and in one with thick characters, on the smallest phone |
| LANGUAGE_CHOICE | In the settings, change to a language with other letters and back, without help: every screen follows, nothing is lost, and the choice is still there after a forced close. Then try a phone set to a language the game does not have |
| MEASURES_ARRIVE | A crash made on purpose in a test build of the same code, and the measures in `release/LIVE_PLAN.csv` from this build, arrive in the reports, and nothing arrives after consent is refused |
| WAY_BACK | Pausing the release, switching off one feature and restoring a lost purchase or saved game were each tried once. If the game cannot do one of them, the answer to a bad release is written down |
| LOOK_MATCH | Captures of the main screens from this build stand beside the approved picture (gate GA) and the approved interface drawings. No difference the owner has not accepted by name |
| STORE_MATCH | Icon, pictures, video, text, prices, age rating and data answers in the store match this build. Every web address in the stores and in the game opens the right page |

Only SLOW_SERVICES (no outside services), BUY_AND_RESTORE, ADS_SAFE, ALL_LANGUAGES and LANGUAGE_CHOICE (one language) and MEASURES_ARRIVE (a game that collects nothing) can be `NOT_APPLICABLE`, with the ID of a LOCKED decision in `blocker`. "No time" and "no phone" are not reasons; those are `BLOCKED`, and the game waits.

Found something? Fix the cause, look for the same cause elsewhere, add an automatic test that would have caught it, make a new build, start again. Keep the failed rows.
