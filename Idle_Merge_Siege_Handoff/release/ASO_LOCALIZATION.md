# Being found and understood in the stores (ASO and localization)
Status: READY. This file is process. Fill `release/KEYWORDS.csv` and `release/LISTINGS.csv`.

Two jobs: a player who searches finds the game, and the page they open reads as if it was written for them. Good search words cannot help a page nobody wants, so pictures and text pass their own gates too.

## When
| Step | When |
|---|---|
| Choose countries and languages; look at how the closest games are named and found there | Loop R1, before the name is final |
| Check that the name can be found, spelled and said in each launch language, and has no bad meaning or conflict | Before the name is locked |
| Search words, names, short texts and descriptions per language | After gate GS, finished in the last maturity round |
| Test, read results, improve | After release, loop R5 |

## Languages every game speaks
The default from the first release, without asking: `en, es, pt-BR, fr, de, it, ru, pl, tr, id, vi, ja, ko, zh-Hans, zh-Hant`. Leave some out only when the owner says so (a LOCKED `owner` decision, value beginning `LANGUAGES`) or the game itself cannot be moved into a language. Arabic, Hebrew, Hindi and Thai come next; they need right-to-left layout or letter shaping, so decide on them before the interface is built.

- **From the first screen on:** all text in one file per language, by key. No text in pictures or code. No sentence glued together from pieces; placeholders have names. Names of things stand in sentences that work without changing their ending.
- **Letters:** check that the fonts have every sign of every language. Chinese, Japanese and Korean need fonts of their own; the same sign looks different in each. Chinese and Japanese lines break without spaces, so layout code must not wait for one.
- **Which language at the first start:** the phone's; if the game does not have it, the next one on the player's own list that it has; English last. Tell the build which languages it has (`CFBundleLocalizations` on iPhone, `localeConfig` on Android), or the store and the phone list only one.
- **The player can change it:** see "Changing the language" below. Following the phone is a first guess, not the player's choice.
- **Automatic check for each file:** same keys, same placeholders, no text left in English by mistake, length beside English, different things keep different names.
- **Look at it:** play the automatic tour in German or Russian (long words) and in Japanese, at the smallest screen and largest text.
- **Do it after the finished slice** and before store pictures: earlier, every changed sentence is changed 15 times.

## Changing the language
Every game with more than one language lets the player choose it inside the game. Phones are shared, set to a work language, or set to one the game does not have; some players want to practise a language, others prefer the original to a translation.
- **Where:** in the settings, reachable from the first screen without playing. If the game shows a first text that must be understood (age, consent, a story), the choice is reachable there too.
- **Findable by someone who cannot read the current language:** a globe or similar sign, and every language by its own name in its own letters ("Deutsch", "日本語"). No flags: they stand for countries.
- **First entry: the phone's language.** Choosing it goes back to following the phone.
- **It works at once** or after one clear restart, on every screen, including letters, line breaks, pictures with text, voices and messages sent later. It is kept after closing the game, and in saves from before the choice existed.
- **Nothing is lost by it.** Progress, purchases and settings stay. Where the content itself depends on the language (word lists, quiz, voices to download), say what changes, and keep the progress of each language.
- **Together with the phone's own setting per app** (iPhone; Android 13 and later): decide which one wins, usually the last choice made, and try both. That setting alone is not enough: it is outside the game, hard to find, and missing on older Android phones.
- **How it looks** is this game's own. Two languages may be a switch; fifteen need a list that scrolls or a grid.

Read on 2026-12-30, look again as a `fact` question: https://developer.android.com/guide/topics/resources/app-languages (in-app choice and the phone's setting kept in step). For iPhone, an answer by an Apple engineer in the developer forum says that an app cannot switch the system's own localization by itself: https://developer.apple.com/forums/thread/741550. A game that loads its own text files can still show any language; only system windows stay in the phone's.

## Name
Use `research/NAMING.md`: chart numbers, shapes, rules and a half-hour method. Do not start that research again.

## Search words
1. List what players would type: kind of game, feeling, theme, main action, problem it solves for them. Use the words of real reviews of the closest games, in that language. **Never translate the English list**; people in another country search with other words.
2. For each phrase, search it in that store and country. Note which games appear, how close they are to ours and how strong they look. If the store shows suggestions, note them. Write only what was seen. Search volumes from paid tools are estimates; name the tool and date.
3. Prefer phrases that fit the game exactly and where a new game could be seen. A huge general word is usually won by huge games.
4. Fill one row per phrase in `KEYWORDS.csv`, also for the rejected ones. At least five per store and language.

## Page per store and language
One row in `LISTINGS.csv` for each store and launch language. `language` is as in `spec/GAME_PROFILE.md`; `store_locale` is the store's own code, because the two stores name some languages differently.

Limits read on 2026-12-27; look them up again as `fact` questions in loop R4:

| | App Store | Google Play |
|---|---|---|
| Name | 30 characters | 30 characters |
| Second line | Subtitle, 30 | Short description, 80 |
| Search words | Own field, 100 characters, commas without spaces | No own field; natural words in name, short and full description |
| Long text | Description | Full description, 4,000 |
| Changeable without a new version | Promotional text, 170; it does not affect search | |

- **App Store search words:** no word that is already in the name, subtitle or category, no word twice, no plural of a word already there, no names of other games, brands or famous people.
- **Google Play name, icon and developer name:** no emojis, no capitals for attention, nothing like "#1", "free", "new" or a discount. No lists of search words in the description.
- The first sentence says what the player does and why it is different. Claim only what is in this build. No invented reviews or awards.
- In-app purchases shown on the page need a name and description in each language too.

## Localization of the whole path
- The same languages in the page, the pictures, the game, the purchases, notifications, the support answer and the privacy page. If one is not translated, say so in `LISTINGS.csv` and decide on purpose.
- Pictures: headline and the game screen inside the picture are both in that language. Check line breaks, thick characters and right-to-left layouts by looking.
- Numbers, dates, money and names follow the country. Check colours, gestures, symbols and jokes with someone from there.
- Someone who did not write the text reads page and pictures (`checked_by`): best a fluent speaker, otherwise a second model that sees the text fresh. A machine may write the text. Not having a fluent speaker does not hold back a language; name such languages to the owner and correct them in updates. Exception: word games, humour and anything about law or health need a fluent person.
- Without our own text, Google Play may show players a machine translation. That is not a localized page.

## After release
- Watch, per country and language: how many who see the page install, which searches bring players, and whether those players stay (LIVE_PLAN, area `discovery`).
- Use the stores' own tests: Apple product page optimization (icon, pictures, video) and Google Play store listing experiments (icon, banner, pictures, and descriptions in localized tests). Change one thing at a time, write down the expected result first, and wait for enough visitors.
- Review search words with each larger update. Keep what works; do not change everything at once.
- Answering reviews in public, paid adverts and changes to a live page need the owner's yes. Never buy or trade reviews, ratings or installs.

Sources: https://developer.apple.com/app-store/product-page/ , https://developer.apple.com/app-store/search/ , https://developer.apple.com/app-store/product-page-optimization/ , https://support.google.com/googleplay/android-developer/answer/9859152 , https://support.google.com/googleplay/android-developer/answer/9898842 , https://support.google.com/googleplay/android-developer/answer/9844778 , https://support.google.com/googleplay/android-developer/answer/6227309
