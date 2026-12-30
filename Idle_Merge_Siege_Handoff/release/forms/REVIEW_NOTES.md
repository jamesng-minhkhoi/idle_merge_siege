# App Store & Google Play Review Notes — Idle Merge Siege (v1.0)

Status: **DRAFT — ready to paste once contact details and pre-submission blockers are resolved.**
Verify every step below on the exact release build before clicking "Submit for Review."

---

## Contact Information for Reviewers
- **First / Last Name:** `OWNER MUST ANSWER` (exact contact person's full name)
- **Phone Number (with country code):** `OWNER MUST ANSWER`
- **Email Address:** `OWNER MUST ANSWER`
- **Demo Account / Login:** **None required.** The game has no accounts, no sign-in, no passwords, and plays completely offline.

---

## Copy-Ready Review Notes (English)

> **About Idle Merge Siege**
> Idle Merge Siege is a free, single-player, offline fantasy merge-and-siege strategy game featuring stylized miniature toy troops. There are **no ads**, **no in-app purchases**, **no user accounts**, **no multiplayer/chat**, and **no network connection required**. All progress and settings are stored locally on the device.
>
> **No Login Needed**
> Launch the app to play immediately. No sign-in, account creation, or internet connection is required.
>
> **How to Reach Every Feature**
>
> 1. **First Launch (Fort 1 — Draft & Merge)**
>    - First launch opens **Fort 1** directly with two identical Flame Knight toy figures in the reserve row and one open cell on the board.
>    - Drag one Flame Knight onto the other to merge them into a higher-rank troop (or tap one troop, then tap the other). You can also move troops onto open board cells.
>    - Tap **Fight** to start the battle.
>
> 2. **Battle (Field Phase & Siege Phase) & Controls**
>    - **Field phase:** Troops fight automatically (up to 20 ticks).
>    - **Siege phase:** When all enemies are defeated with at least one survivor, surviving troops march to the fort gate and strike its magical seal (up to 12 beats).
>    - **Top-left icon:** Pause (opens Pause popup with **Resume**, **Settings**, and **Leave battle**).
>    - **Top-right icon:** Toggle playback speed (**1x / 2x**).
>    - **Touch-and-hold** any unit on the board during Draft or Battle to inspect its name, rank, HP, and shield.
>    - Earning **2 stars** captures the fort and unlocks the next fort; **3 stars** requires finishing with all deployed troops alive. Retrying a fort is free.
>
> 3. **Campaign Map**
>    - After completing Fort 1, tap **Map** on the victory screen (or, from any battle/draft, tap **Pause → Leave battle → Leave battle** to return to the Map).
>    - Scroll vertically through **200 forts across 10 chapters**. Each fort miniature displays its level number and stars earned. Tapping a locked fort shows why it is locked.
>
> 4. **Scouting & Pack Selection**
>    - From the Map, tap any unlocked fort (or the **Next fort** button at the bottom).
>    - The **Scout report** shows the enemy formation, the fort type/rule (5 types: Amber Gate, Rune Citadel, Twin Spires, Living Fortress, Crystal Sanctuary), and up to 3 faction pennants (**Ember**, **Grove**, **Frost**). Grove unlocks at Fort 8; Frost unlocks at Fort 21.
>    - Tap **March** to enter Draft with your chosen pack(s).
>
> 5. **Draft & Recruit Tray**
>    - Starting at **Fort 3**, a wooden recruit tray appears at the bottom with **3 offers** and a recruit credit counter.
>    - Tap an offer to recruit it (costs 1 match-only credit, refreshes all 3 offers). Credits are free per attempt and reset on retry.
>    - Drag (or tap-then-tap) identical troops of the same rank to merge them, or arrange front and rear rows.
>
> 6. **Free Help / Solution Guide ("Nia can help")**
>    - Help is completely free and costs no stars.
>    - After **3 losses** on the same fort, the **Nia can help** chalk-slate popup appears automatically with a **Show me** button.
>    - On Draft, the **Show me** tag also appears at the top/bottom when a player is idle for 20 seconds, makes 4 refused drops, or has 3+ losses on that fort. Tapping **Show me** replays a legal solution step by step using the game's own controls.
>
> 7. **Offline Idle Coins**
>    - Unlocks automatically after completing **Fort 4** (2+ stars).
>    - A leather **purse** and **Collect** tag appear at the bottom-left of the Map. Tap either to open the **Income while away** popup and collect coins earned while away (capped at 12 hours; clock rollback pays 0).
>
> 8. **Collection & Cosmetics ("Looks" Bought with Earned Coins Only)**
>    - From the Map, tap the miniature case / **Collection** button at the bottom-right.
>    - **Troops tab:** View all 12 troops across Ember, Grove, and Frost (locked troops show their unlock fort number). Tap any troop to read its faction, role, and ability.
>    - **Looks tab:** Browse 4 cosmetic looks (`Amber frame` 150 coins, `Grove banner` 300 coins, `Crystal fort` 600 coins, `Champion colours` 1,200 coins). These are purchased strictly with **in-game earned coins** — never real money — and have no gameplay advantage.
>
> 9. **Settings**
>    - Reachable from the **Map** (top-right **Settings** tag), **Scout** (top-right **Settings** tag), or **Pause** (top-right **Settings** tag).
>    - Includes 4 toggle straps: **Sound**, **Music**, **Vibration**, and **Less motion** (reduces animation/shake for sensitive players), plus **Language**, **Replay tutorial**, and **Close**.
>    - *[LEAD: remove this bracketed note and confirm Privacy & Support links appear here once `UiLinks.PrivacyUrl` and `UiLinks.SupportUrl` are populated before submission.]*
>
> 10. **Language Choice (15 Languages)**
>     - Open **Settings → Language**.
>     - Defaults to **Phone language** (follows the device's system language, falling back to English).
>     - Players can switch live to any of the 15 languages, each displayed in its native script: English, Español, Português (Brasil), Français, Deutsch, Italiano, Русский, Polski, Türkçe, Bahasa Indonesia, Tiếng Việt, 日本語, 한국어, 简体中文, 繁體中文. No progress is lost when switching languages.
>
> **Stylized Toy Combat**
> Combat is non-graphic between painted miniature toy figures: defeated figures tip over, turn grey, shrink, and disappear with no blood or gore.

---

## Internal Pre-Submission Checks for the Lead (Do NOT Paste Into Console)
1. **Cosmetics visual note:** `BookScreen.cs` and `BuyLookScreen.cs` buy/toggle the 4 looks and persist them in `ims_save.json`, but `ActiveCosmetics` was **not** referenced in `GameRouter.cs`, `BattlePlaybackController.cs`, or the inspected lines of `BoardView3D.cs` (`1-800`, `1400-3082`). Check whether equipped looks actually change battlefield visuals before claiming they do; if not, keep the note wording above modest ("browse / trade / toggle") or implement visual hookup before submitting.
2. **Privacy & Support buttons in Settings:** Currently hidden because `UiLinks.PrivacyUrl` and `UiLinks.SupportUrl` are `""` (`game/Assets/IMS/View/UI/SettingsScreen.cs:10-11`). Populate them and rebuild before submission.
3. **Orientation & iPad:** `ProjectSettings.asset:9` has `targetDevice: 2` (iOS Universal: iPhone + iPad) and `:55-58` locks orientation to portrait only. Confirm iPad layout looks clean before submitting, or narrow `targetDevice` to iPhone only if untested on iPad.
4. **Placeholder IDs & Signing:** Replace `PLACEHOLDER` company name and `com.placeholder.idlemergesiege` (`ProjectSettings.asset:12, 167-170`), set Team ID / signing / higher build number before uploading.
5. **Android 15/16 & iOS device test:** Verify cold start, save/resume, stripping (`managedStrippingLevel: 2`), Settings toggles, and language switching on real signed devices first.
6. **App Store Connect Review Contact:** Fill in exact name, phone, email (`OWNER MUST ANSWER`).
