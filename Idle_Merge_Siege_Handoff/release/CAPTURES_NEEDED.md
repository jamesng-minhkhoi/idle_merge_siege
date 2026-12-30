# T36 capture sheet

Use the final-look build after VA1, FX2 and UI2. Record build, scene, seed, device and locale alongside the originals. Use the real localized HUD, with no debug overlays, cursor, device chrome or added art. Confirm the release includes 200 playable forts, is free with no ads or purchases and works offline before using this set. Hold it for a shorter launch campaign.

## Still images

Run the editor entry point `IMS.EditorTools.StoreCaptures.Run` with `IMS_STORE_OUT` set to a clean capture directory. Leave `IMS_STORE_LANG` unset for all languages or supply a comma list such as `en,pt-BR,ja`. One scene serves every selected language before advancing.

`game/Tools/store_art.json` defines each slot. Capture opaque sRGB PNGs at the full slot width and the slot height minus the linen band. Name them `<screen>_<lang>_<capture width>x<capture height>.png`, for example `merge_pt-BR_1080x1632.png`. The builder pastes each frame unchanged. Expect 18 originals per language and one shared HUD-free `feature.png` (271 files for all languages).

| Slot | Game capture | Final export |
| --- | --- | --- |
| iPhone 6.9 inch | 1320x2438 | 1320x2868 |
| Google Play phone | 1080x1632 | 1080x1920 |
| iPad 13 inch | 2064x2268 | 2064x2752 |

Unity's ProjectSettings.asset has `targetDevice: 2` (iPhone and iPad). Sizes checked against [Apple](https://developer.apple.com/help/app-store-connect/reference/app-information/screenshot-specifications/) and [Google Play](https://support.google.com/googleplay/android-developer/answer/9866151?hl=en). Recheck the actual slots before upload.

Use these exact codes, including case and hyphens.

`en es pt-BR fr de it ru pl tr id vi ja ko zh-Hans zh-Hant`

| Screen | Moment to capture |
| --- | --- |
| merge | Catch the real rank-up pop just after two equal fire mages merge. Only this frame may show the merge hint. |
| scout | Open a scouted fort with the enemy and its weakness visible, before marching. |
| formation | Show placed troops in formation with enemies behind them, before combat resolves. |
| siege | Show the gate still standing, attackers at work and the progress ring almost full. |
| map | Show the campaign route near fort 200 with the final fort visible. |
| battle | Catch a ranged shot in flight in the ember field with health bars visible. |

For the 1024×500 Play feature, use the same late siege strike with the army below the gate. The builder adds only “Idle Merge Siege” in Title.ttf. Check the title and action inside the central 80% at 300 px wide. Check each portrait headline at 200 px wide.

From the repository root with Python 3, Pillow and fontTools installed, run

```sh
python3 game/Tools/build_store_art.py CAPTURE_DIR game/Assets/Resources/Fonts OUT_DIR
```

Append `--lang zh-Hant` for a single set. Each language folder contains six numbered files per slot, feature.png and contact.png. The sheet shows iPhone, Play, iPad and banner in order. Inspect every sheet at thumbnail size and review full-size captures with native readers. Check the banner crop against the Play video button. Show both orientation options and the set beside references for owner approval before uploading.

The shipped CJK subsets lack some headline glyphs. The tool checks coverage and falls back to macOS Hiragino Sans, Apple SD Gothic Neo and STHeiti. Elsewhere, use a separate FONT_DIR with Title.ttf and full licensed ja.ttf, ko.ttf, zh-Hans.ttf and zh-Hant.ttf. A file named for a language takes priority. Keep game assets unchanged.

## Film

Supply one edited 1080×1920 square-pixel MP4 per desired language, ideally 28 seconds at 60 fps. Cut real play on the beat. Start with the merge and result (0–3 s), scout and choose a pack, shop and position troops (3–12 s), resolve the field and break the gate (12–22 s), then show the captured fort on the map and chapter or collection (22–28 s). Keep all five actions if shortening the edit. The tool rejects films under 20 s and uses at most the first 28 s.

```sh
python3 game/Tools/build_trailer.py FILM_MP4 OUT_DIR
```

Install ffmpeg with libx264 and ffprobe. Use a separate output folder per film. The tool keeps the full HUD, adds dark teal padding as needed and writes play.mp4 (1920×1080) and web.mp4 (1080×1920). It discards film sound and crossfades from game/Assets/Resources/Audio/M02_field.wav to game/Assets/Resources/Audio/M03_siege.wav around 12 s. Review timing, mobile readability, sound and trailer rights before approval. No Apple preview for v1.
