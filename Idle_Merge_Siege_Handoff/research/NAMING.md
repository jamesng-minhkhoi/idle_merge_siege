# Naming a mobile game
Status: READY. Finished research, reusable for every game. Do not repeat it: run `tools/name_check.py` for your own words and read the charts again only when the date below is more than a year old.

## What the charts show (measured 2026-12-29)
Public App Store charts, five lists of 100 each (all games, puzzle, casual, simulation, family), top grossing and top free, in the US, UK and Vietnam. "Brand" is the part before a colon or dash.

| | US grossing (355) | US free (343) | UK grossing (344) | Vietnam grossing (397) | US top 30 grossing, all games |
|---|---|---|---|---|---|
| Brand of 1 word | 17% | 15% | 18% | 11% | 23% |
| **Brand of 2 words** | **51%** | **57%** | **51%** | **41%** | **63%** |
| 3 words | 21% | 20% | 21% | 27% | 7% |
| 4 or more | 10% | 8% | 10% | 21% | 7% |
| Middle length of the brand, characters | 12 | 12 | 12 | 13 | 11 |
| Brand followed by describing words | 55% | 54% | 53% | 52% | 30% |
| Whole name uses 27 to 30 characters | 39% | 36% | 36% | 35% | 13% |

- The biggest games need no describing words, because people already search for the brand. A new game does: use them.
- Common describing words in the US lists: game(s), puzzle, merge, match, story, sort, simulator, makeover, relaxing. They say the kind of game, not a slogan.
- Limits: this counts names of games that already succeeded. It shows what is normal, not that a name causes success. No studio's own account of how it chose a name was found.

## Shapes used by leading studios
| Shape | Examples | Good for |
|---|---|---|
| Feeling or quality + action | Royal Match, Magic Sort!, Perfect Tidy | The action is known and searched |
| Theme + place or world | Gardenscapes, Homescapes, Township, Hay Day | Building, decorating, collecting |
| Two nouns that make a picture | Candy Crush, Gossip Harbor, Travel Town | A theme people remember and can draw as an icon |
| Action + object or place | Merge Mansion, Project Makeover | Mechanic first |
| Brand: kind of game | Gossip Harbor: Merge & Story, Tasty Travels: Merge Game | Any new game; the normal choice |

## Rules
1. Brand of one or two words, about 8 to 14 characters, easy to spell after hearing it once.
2. Full store name: `Brand: what it is`, at most 30 characters in both stores. Use the phrase with the best fit that small games can still win. The name on the phone is the brand alone.
3. Words with a picture behind them beat abstract words. Test: could an artist draw the icon from the name?
4. Search first for a second meaning, in every launch language and in health, religion and politics. A game called "Second Spring" nearly shipped before anyone saw that it is a common term for menopause.
5. Do not take a pattern that three close games already use ("X & Shine", "X Restoration"): people mix them up and Apple warns against names too similar to others.
6. No word from another game's brand, no "free", "best", "#1", "new", emoji or capitals for attention.
7. Apple: a word in the name is not repeated in the subtitle or the keyword field. Vendors agree the name weighs most, then the subtitle, then the keyword field; Apple gives no weights. Google Play has no keyword field: use the words naturally in the short and full description.
8. Conflicts: exact and close names in both stores, a web search, and the trademark registers of the launch countries (classes 9 and 41). A clean store search is not a legal check.
9. The app id is permanent after the first upload. Use the studio's own prefix and the brand, without the describing words, so that those may change.

## Method, about half an hour
1. Write 20 to 40 names from the theme, the main action, the feeling and the object, in the shapes above.
2. `python3 tools/name_check.py "Name One" "Name Two" --phrases "antique repair" "cozy shop"`. It lists apps with the same words in the App Store, and how strong the games are that appear for each phrase. Search Google Play for the last five by hand.
3. Drop every name with a direct conflict or a bad second meaning. Score the rest from 0 to 3: says what it is, can be pictured, easy to say and spell, free of conflicts, room for a good phrase.
4. Choose one and show the owner that one with two spares, not a list. Owner yes, then lock it and the id.
5. After release, test the describing words, not the brand.

## Reading a search phrase
Look at the ten games that appear first and their number of ratings. Many with fewer than 100: a new game can be seen there, but perhaps few people search it. All above 10,000: use the word only as a second word. Best use of the space: one winnable phrase in the name, one bigger word in the subtitle. Ratings are not search volume; Apple Ads shows a popularity number to account holders.

Measured example, US, 2026-12-29: "antique restoration", nine of ten games had 0 or 1 rating. "Cozy game", "tidy up", "makeover": leaders with 70,000 to 800,000.

Sources: Apple chart feeds and search interface; https://developer.apple.com/app-store/product-page/ ; https://developer.apple.com/app-store/search/ ; https://support.google.com/googleplay/android-developer/answer/9898842 ; https://support.google.com/googleplay/android-developer/answer/13393723 ; vendor opinion only: https://www.apptweak.com/en/aso-blog/app-store-ranking-factors , https://geeklab.app/posts/find-best-mobile-game-name/
