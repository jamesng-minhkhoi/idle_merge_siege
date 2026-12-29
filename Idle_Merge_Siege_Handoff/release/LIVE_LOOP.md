# After release: the live loop
Status: READY. This file is process. Fill `release/LIVE_PLAN.csv` before release and its results after.

Release is the first time the important guesses meet real players. Plan what you will look at, and what you will do, before you see any numbers.

## Before release
- **Fill `release/LIVE_PLAN.csv`:** one row per measure and stage, with its `area` (`quality`, `return`, `earning`, `discovery`), with the exact definition, the number that means go, the number that means stop, the least number of players needed before anyone may judge it, and where the target comes from. Choose measures that fit the game: return rate for a game meant to last, share who finish for a game meant to end, waiting time and fairness for a game against others.
- **Always measure the beginning step by step:** the share of new players who finish each step of `spec/FIRST_STEPS.csv`, and how many used the way on. The step that loses clearly more than its neighbours is the first thing to fix. Without measures, watch new people play again after each change to the beginning.
- Write plain numbers (`40`, `40%`, `1,000`) in the go, stop, observed and player columns, and units in `definition`. Add one G6 row per platform with the released build to `qa/GATE_REPORT.csv`; testing the next update does not change it.
- **Release in stages.** Stage A, does it work (crashes, losing progress, first minutes). Stage B, do they stay or finish. Stage C, does it earn fairly. Only then widen. Start in a few countries when the store allows it. A stage must last long enough to see what it asks: nobody can judge a 30-day return after two weeks.
- **A way back.** Know how to pause the release, switch a feature off and restore lost purchases, and try each once (check WAY_BACK in gate GR).
- The measures work, respect consent, and leave out the team and testers.

## After release
| When | Do |
|---|---|
| First 3 days, daily | Crashes, purchases that did not arrive, store reviews, first-session drop-off. Fix group 1 of the work order only |
| Each week | Read every new review; group complaints; compare with LIVE_PLAN; reopen the research questions they touch (loop R5) |
| At each stage end | Fill in every measure of that stage, not only the good ones. Write GO, CHANGE, STOP or NOT_KNOWN_YET with the numbers, and give the owner one recommendation |
| Each update | `qa/RELEASE_CANDIDATE_GATE.md` again, store pictures checked again |
| Day 30 and 90 | Compare every guess in `research/QUESTIONS.csv` marked `LIVE:` with what happened. Send the lessons that hold for any game to the master template |

## Rules
- Decide by the numbers written before release. Changing a target after seeing the result needs a reason and the owner's yes.
- Too few players means "not known yet", never "good" or "bad".
- Look at groups by start date and country, not only totals. Say when a change came from an advert or a feature by the store.
- Stopping is allowed. Say what was learned, and what happens to people who paid.
- Spending on players, answering reviews in public and widening the release need the owner's yes.
