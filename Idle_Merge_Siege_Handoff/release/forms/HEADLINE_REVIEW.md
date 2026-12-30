# Store Headline Review (T34)

> **Note:** This is an AI reading, not a review by a native speaker.

Reviewed all 15 languages in `game/Tools/store_art.json` against the English headlines, `Idle_Merge_Siege_Handoff/content/strings_en.csv`, `Idle_Merge_Siege_Handoff/content/strings/<lang>.csv`, and `Idle_Merge_Siege_Handoff/release/listings/<lang>.txt`.

Checks applied: naturalness, length, terminology match (troops / fort / merge), consistent tone of address across all six screens, factual accuracy (no ads, works offline, 200 forts), no wrong meaning, and standard merge-game wording in CJK.

## Fixes Applied

| Language | Screen | Old | New | Reason |
| --- | --- | --- | --- | --- |
| `vi` | `scout` | `Trinh sát pháo đài trước` | `Trinh sát pháo đài trước khi đánh` | Trailing `trước` after `pháo đài` reads stiffly and can be misread as "the fort in front"; adding `khi đánh` removes the ambiguity while keeping `trinh sát` (`scout.title`) and `pháo đài` (`fort.level`). |
| `vi` | `table` | `Không quảng cáo.\nChơi ngoại tuyến.` | `Không quảng cáo.\nKhông cần mạng.` | `Chơi ngoại tuyến` sounds like translated UI copy; `Không cần mạng` is idiomatic Vietnamese mobile copy and matches `listings/vi.txt` (`không cần mạng`). |
| `ja` | `siege` | `門を破れ` | `門を突破` | `門を破れ` is a harsh command (*meireikei*) that clashes with the game's soft tone (`strings/ja.csv`, `listings/ja.txt`) and the noun-stop (*taigen-dome*) pattern of screens 1–3 (`合成`, `偵察`, `配置`). `門を突破` matches that pattern naturally. |
| `zh-Hans` | `table` | `没有广告。\n可以离线玩。` | `无广告。\n离线也能玩。` | Old line reads like a literal translation of "No ads. Works offline." `无广告。\n离线也能玩。` is concise, warm, and standard Simplified Chinese store copy. |
| `zh-Hant` | `table` | `沒有廣告。\n可以離線玩。` | `無廣告。\n離線也能玩。` | Same literal-translation stiffness as `zh-Hans`; `無廣告。\n離線也能玩。` is concise, warm, and natural Traditional Chinese store copy. |

## Languages With No Fault (11)

- `en` — crisp, consistent imperative/statement voice; matches game terms.
- `es` — consistent *tú* imperative; matches `fusiona`, `tropas`, `explora`, `fuerte`, `puerta`, `sin anuncios`.
- `pt-BR` — consistent *você* imperative; matches `combine`, `tropas`, `espie`, `forte`, `portão`, `sem anúncios`.
- `fr` — consistent *tu* imperative; matches `fusionne`, `troupes`, `observe`, `fort`, `brise`, `porte`.
- `de` — consistent impersonal infinitive + short statements; matches `verschmelzen`, `Truppen`, `ausspähen`, `Festung`, `Tor`.
- `it` — consistent *tu* imperative; matches `unisci`, `truppe`, `esplora`, `forte`. Note: `portone` differs slightly from `porta` (`fort.GATE`, listing) but is more natural for a fort gate, so left unchanged.
- `ru` — consistent *ты* voice (imperfective for ongoing actions, perfective for single steps); matches `отряды`, `разведай`, `форт`, `врата` (`fort.GATE`). Note: `без сети` is short and understandable; listing uses `без интернета`.
- `pl` — consistent *ty* imperative; matches `łącz`, `oddziały`, `fort`, `bramę`. `zbadaj` is natural for scouting a fort.
- `tr` — consistent *sen* imperative; matches `birleştir`, `birlik`, `keşfet`, `kale`, `kapı`, `kır`.
- `id` — consistent casual imperative; matches `gabungkan`, `pasukan`, `intai`, `benteng`, `gerbang`.
- `ko` — consistent soft polite `-요` tone across all five verb lines; matches `성채`, `정찰`, `배치`, `성문`, `성채 200곳`. Note: `병사를 합쳐요` uses `합치다` (matching `strings/ko.csv` and `listings/ko.txt` `모집과 합치기`), which is natural for a cozy game; other Korean merge games also use `합성` or `머지`.

## CJK "Merge Troops" & Truth Checks

- **CJK merge wording:** `zh-Hans` `合成士兵` and `zh-Hant` `合成士兵` use `合成` (standard Chinese merge-game term); `ja` `兵士を合成` uses `合成` (standard Japanese merge-game term); `ko` `병사를 합쳐요` matches the game's own Korean word (`합치기` / `합쳐요`).
- **Truth check (all 15):** Every language accurately reflects 200 forts, no ads, and offline play.
- **Font note:** `vi` adds `ầ` (`cần`) and `ja`/`zh-Hans`/`zh-Hant` add common characters (`突破`, `无`/`無`, `也`, `能`). Check font coverage if `vi.ttf` is subsetted.
- **Tests:** tests not run (no shell available in this worker session).
