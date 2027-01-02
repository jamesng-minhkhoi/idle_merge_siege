# Scout: suggested counters

A paper strip between the star goals and the affinity chain. It only informs: nothing is selected or changed, and it
takes no touches. It is separate from the fort's own "x2" preference.

- A faction counters an enemy squad when troop affinity gives it the advantage. Forts play no part.
- Score = sum of the tiers of the squads countered; tie: more squads; then Ember, Grove, Frost.
- Shows at most the fort's pack limit, with the number of enemy squads each one counters.
- A locked faction is named with its unlock level when a place is free, or it ranks at least level with the weakest
  pick. It is never suggested.
- No open counter: a short note instead.

Campaign examples: L005 Ember (2); L008 Grove (2); L011 Ember (1), Grove (1), Frost locked until 21; L021 Grove (3),
Ember (1).

Layout: 40 to 60 units high (7.5% of the screen). The header art moves up where needed to make room. On screens under
700 units high (16:9 phones) the star goal text is 12 instead of 14. If less than 28 units are still free (tablets),
the strip is hidden rather than overlapping.

Strings: run `python3 game/Tools/apply_counter_strings.py`, then `check_strings.py` and CJK `build_text.py`.
Painted interface only.
