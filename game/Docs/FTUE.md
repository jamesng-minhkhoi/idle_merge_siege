# FTUE B: expected flow and migration

One guide at a time: a rule card hides the tip strip, rims and hand. Nothing blocks input. A step moves on only when
the draft itself has changed.

| Fort | Guide |
|---|---|
| 1 | merge the two troops → drag to the lit tile → tap Battle |
| 2 | existing "merge or keep" |
| 3 | tap to recruit (hand at once) → recruit another → merge the pair → place / fight |
| 4 | draft: existing recruit tip. Map: note and rim on the idle collect button, only when coins are waiting |
| 5 | one-time "hold or tap i" note |
| 6 | guard front, mage rear; then the three targeting rules (cards) once a ranged troop is on the board |
| 7 | existing affinity tip |
| 8 | Scout: "i to read, pack to choose" |
| 9 | one free reroll (optional) → "new offers, same credits" |
| 10 | fort's faction counts double |
| 11 | Scout: choose two packs |
| 12–13 | synergy when true; Phoenix note when a Phoenix is in the draft |

Rule cards can appear on forts 6–13, whichever first has a ranged troop on the board. Show Me (20 s idle, 4 refused,
3 losses) and the 6 s / 2 refused hand are unchanged.

## Save flags (GameSession.TutorialState)
- Reused: `ftue.l1.*`, `ftue.first_launch`, `ftue.unitinfo.hint`.
- `ftue.targeting.l1..l3` now mean "rule 1..3 read", so rules confirmed on the old L1–L3 cards do not repeat.
- New: `ftue.l4.claim`, `ftue.l6.formation`, `ftue.l8.scout`, `ftue.l9.reroll`, `ftue.l10.fort`, `ftue.l11.packs`,
  `ftue.l12.synergy`, `ftue.l13.phoenix`, `ftue.replay`.
- The action lessons of forts 1 and 3 end with their first battle, won or lost (`ftue.l1.battle`, `ftue.l3.battle`).
  An unfinished draft resumes its lesson. Replay help clears both flags for one more run. An old save that lost fort 3
  before this change has no flag, so it sees that lesson once more.
- A fort already won with two stars teaches nothing new. Settings → replay help removes every `ftue.` flag and sets
  `ftue.replay`, which lets won forts teach again.

## Before running
`python3 game/Tools/apply_ftue_strings.py` (only adds missing keys), then the usual `check_strings.py` and CJK
`build_text.py`.
