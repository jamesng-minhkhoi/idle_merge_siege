# Data Safety and Privacy Labels — Idle Merge Siege (v1.0)

Status: **DRAFT — pre-submission answers based on repo source inspected 2026-12-30.**
Not yet verified on a signed release IPA/AAB or in App Store Connect / Play Console.
Do not submit until all **Contradictions and Open Blockers** below are resolved on the exact release build.

## Scope and Inspection Limits (Honest Record)
- Inspected repo files directly (no shell/grep available under `.worker/RULES_A.md`).
- **Path note:** `game/Assets/IMS/App` does **not** exist in this repository. The actual code lives in `game/Assets/IMS/Application/` (`noEngineReferences: true` in `game/Assets/IMS/Application/IMS.Application.asmdef:17`) and `game/Assets/IMS/View/`.
- **Not exhaustively grepped:** Because no shell or grep tool was available, this audit could not run a repo-wide text search for `PlayerPrefs`, `UnityWebRequest`, `Application.OpenURL`, or `persistentDataPath` across every `.cs` file in `game/Assets/IMS/View/` (e.g., unread lines `game/Assets/IMS/View/BoardView3D.cs:801-1399` or factory/helper files). The lead must run a grep and inspect the final compiled APK/AAB manifest and Xcode `Info.plist` / PrivacyInfo.xcprivacy before submission.
- Android APK was previously reported built (`39.1 MB`, no network permission, analytics off) in `PROGRESS.md:20`, **not run on a real device**.

---

## LOUD CONTRADICTIONS AND OPEN BLOCKERS

1. **CRITICAL — Placeholder identity & bundle IDs in build config**
   - `game/ProjectSettings/ProjectSettings.asset:12` → `companyName: PLACEHOLDER`
   - `game/ProjectSettings/ProjectSettings.asset:167-170` → `applicationIdentifier` for Android, Standalone, and iPhone is `com.placeholder.idlemergesiege`
   - `game/ProjectSettings/ProjectSettings.asset:243` → `appleDeveloperTeamID:` is empty
   - `game/ProjectSettings/ProjectSettings.asset:273-274, 282` → `AndroidKeystoreName:` / `AndroidKeyaliasName:` empty, `androidUseCustomKeystore: 0`
   - **Action:** Cannot create store records or submit until owner provides final account, team, publisher name, and permanent bundle/package ID.

2. **CONTRADICTION — Privacy & Support links are empty inside the game**
   - `Idle_Merge_Siege_Handoff/release/WEBSITE.md:14` requires the privacy page to be "Also linked inside the game."
   - `game/Assets/IMS/View/UI/SettingsScreen.cs:10-11` → `UiLinks.PrivacyUrl = "";` and `UiLinks.SupportUrl = "";`
   - `game/Assets/IMS/View/UI/SettingsScreen.cs:69-81, 118-121` → Both buttons are hidden (`SetActive(false)`) when URLs are empty, so `Application.OpenURL(url)` (`SettingsScreen.cs:217`) is currently unreachable in the built app.
   - `site/privacy/index.html:10` and `site/support/index.html:10` → `"The support email address will appear here before launch."`
   - `Idle_Merge_Siege_Handoff/release/WEBSITE_PAGES.csv:2-6` → `address` is `OWNER_BLOCKER` for `home`, `privacy`, `support`, `terms`, and `app-ads`.
   - **Action:** Populate live HTTPS URLs and owner-approved support email before submission (and rebuild so the links appear in Settings).

3. **CANDIDATE MONETIZATION METADATA STILL PRESENT IN SHIPPED JSON (Code Not Active)**
   - `D-SHIP-FIRST` (`Idle_Merge_Siege_Handoff/research/DECISIONS.csv:20`) locks v1 as free with no ads, purchases, accounts, or data collection.
   - **However**, `game/Assets/Resources/Content/economy.json:77-100` (inside `Resources/`, so it ships inside the build) still contains unused `"ads": { "optional": true, "first_seen_at_level": 16, "cap_per_day": 3, "reward_coin": 25, "no_fill": 0, "power": false }` and `"paid_proposals": [ { "sku": "ims.cosmetic.starter", ... }, { "sku": "ims.cosmetic.fort", ... } ]`.
   - Legacy specs also still describe future ads/IAP: `Idle_Merge_Siege_Handoff/spec/ECONOMY_MONETIZATION.md`, `spec/GAME_PROFILE.md:29`, `spec/OWNER_INTAKE.md:15`, and `release/WEBSITE_PAGES.csv:6` (`app-ads` listed as `PLANNED`).
   - No ad, IAP, account, or analytics SDK exists in `game/Packages/manifest.json:1-18` or `game/Packages/packages-lock.json:1-226`. Remove or ignore unused keys at release audit so reviewers/automated scanners are not confused.

4. **COSMETICS (LOOKS) STATE VS. RENDERING (Verify before describing in store/review)**
   - `BookScreen.cs` and `BuyLookScreen.cs` allow buying/toggling four looks with earned coins (`frame_amber`, `banner_grove`, `fort_crystal`, `champion_skin`).
   - Neither `game/Assets/IMS/View/GameRouter.cs` (lines 1-1594) nor the inspected lines of `game/Assets/IMS/View/BoardView3D.cs` (lines 1-800, 1400-3082) or `BattlePlaybackController.cs` (lines 1-989) reference `OwnedCosmetics`, `ActiveCosmetics`, or `IsCosmeticActive`. Confirm in the build whether looks change board visuals yet. (Not a privacy issue; noted here for honesty.)

5. **Minor Unity Build Settings to Check on Final IPA/AAB**
   - `game/ProjectSettings/ProjectSettings.asset:84` → `usePlayerLog: 1` (writes local Unity player log; not transmitted off-device).
   - `game/ProjectSettings/ProjectSettings.asset:557` → `logObjCUncaughtExceptions: 1` (local iOS logging; not sent to a crash service, `enableCrashReportAPI: 0` at `:558`).
   - `game/ProjectSettings/ProjectSettings.asset:294` → `AndroidReportGooglePlayAppDependencies: 1` (includes Gradle/Play dependency metadata in the AAB; does not collect player data).
   - `game/ProjectSettings/ProjectSettings.asset:9` → `targetDevice: 2` (iOS Universal: iPhone + iPad).
   - No `PrivacyInfo.xcprivacy` file was checked in this repo; verify before iOS submission whether Unity 6000.3.31f1 or `PlayerPrefs` (`NSUserDefaults`) requires declaring required-reason API `CA92.1` in Apple's privacy manifest.

---

## Core Facts Proven by Files

| Fact | Value | Evidence (file:line) |
|---|---|---|
| Price / monetization (v1) | Free, no ads, no IAP, no accounts, no data collection | `Idle_Merge_Siege_Handoff/research/DECISIONS.csv:20` (`D-SHIP-FIRST`); `Idle_Merge_Siege_Handoff/spec/GAME_PROFILE.md:36-41` |
| Third-party SDKs (ads, IAP, analytics, crash, auth) | **None** in manifest or lockfile | `game/Packages/manifest.json:1-18`; `game/Packages/packages-lock.json:1-226` (only URP, Input System, Newtonsoft.Json, Test Framework, uGUI, built-in Unity modules — no `unitywebrequest`, `purchasing`, `ads`, `analytics`, `services`) |
| Unity Analytics / Cloud / Crash Reporting | Disabled | `game/ProjectSettings/ProjectSettings.asset:83` (`submitAnalytics: 0`); `:558` (`enableCrashReportAPI: 0`); `:942,946` (`cloudProjectId:`, `cloudEnabled: 0`) |
| Android `INTERNET` permission forced | No (`0`) | `game/ProjectSettings/ProjectSettings.asset:184` (`ForceInternetPermission: 0`); `PROGRESS.md:20` ("APK built (39.1 MB) and inspected: no network permission, analytics off") |
| Android SDCard / Location permissions | No (`0`) | `game/ProjectSettings/ProjectSettings.asset:185` (`ForceSDCardPermission: 0`); `:281` (`androidUseLowAccuracyLocation: 0`) |
| iOS Camera / Location / Mic / Bluetooth descriptions | All empty | `game/ProjectSettings/ProjectSettings.asset:559-562` |
| iOS URL schemes / background modes | None (`[]`, `0`) | `game/ProjectSettings/ProjectSettings.asset:225, 227` |
| Insecure HTTP allowed | No (`0`, default) | `game/ProjectSettings/ProjectSettings.asset:950` (`insecureHttpOption: 0`) |
| Accounts / login / server backend | None | `game/Assets/IMS/Application/IMS.Application.asmdef:17` (`noEngineReferences: true`); `game/Assets/IMS/View/Boot.cs:71-147` (loads local save only, opens L001 directly) |
| Local save file | `Application.persistentDataPath/ims_save.json` (+ `.bak`, `.tmp`), SHA-256 checksum | `game/Assets/IMS/View/Boot.cs:11, 95`; `game/Assets/IMS/Application/SaveStore.cs:62-64, 134-149, 233` |
| Local preferences (`PlayerPrefs`) | 6 keys only: `sound`, `music`, `vibration`, `reduced_motion`, `language`, `language_choice` | `game/Assets/IMS/View/SettingsStore.cs:9-14, 30-42, 85-106` |
| External links (`Application.OpenURL`) | Privacy & Support buttons only; **currently disabled (`""`)** | `game/Assets/IMS/View/UI/SettingsScreen.cs:10-11, 69-81, 213-219` |
| Device backups | Local save/settings may be included in OS backups; uninstall deletes local save | `site/privacy/index.html:10` |
| Website cookies / trackers | None ("sets no cookies and loads everything from this site alone") | `site/privacy/index.html:10` |
| Exact Unity version | `6000.3.31f1 (52445af23368)` | `game/ProjectSettings/ProjectVersion.txt:1-2` |

### Local Save Contents (`ims_save.json`)
Verified in `game/Assets/IMS/Application/SaveData.cs:25-137`:
- Gameplay state only: `SchemaVersion`, `ContentVersion`, `State`, `CurrentNodeId`, `SelectedPacks`, `UnlockedSnapshot`, `Draft`, `DeployedSquads`, `CurrentFieldTick`, `CurrentSiegeBeat`, `LastCoinsPaid`, `TutorialState`
- `ProgressDto`: `BestStars`, `BestPercent`, `Receipts` (local node reward IDs like `L001|first`, `L001|third` — NOT store transactions; `ProgressState.cs:211-225`), `Coins`, `OwnedCosmetics`, `ActiveCosmetics`, `SeenUnlocks`, `LastClaimUtc`, `LastKnownUtc` (Unix timestamps from local `SystemClock` for offline idle coin calculation; never sent off-device).
- **Zero personal identifiers** (no name, email, phone, user ID, device ID, advertising ID, IP, or location).

---

## App Store Connect — App Privacy (Nutrition Label)

| Console Question | Answer to Type | Proof / Notes |
|---|---|---|
| Do you or your third-party partners collect data from this app? | **No, we do not collect data from this app** ("Data Not Collected") | `game/Packages/manifest.json:1-18`; `packages-lock.json:1-226`; `ProjectSettings.asset:83,184,558,946`; `Boot.cs:95`; `SaveData.cs:25-137`; `SettingsStore.cs:9-14`. All state stays on device. |
| Privacy Policy URL | **OWNER MUST ANSWER** (must be live HTTPS, matching `site/privacy/index.html` with support email filled in) | `Idle_Merge_Siege_Handoff/release/WEBSITE_PAGES.csv:3` (`OWNER_BLOCKER`); `site/privacy/index.html:10` |
| Privacy Choices URL (optional) | Leave blank (no opt-in tracking or data collection) | Same as above |
| Data Used to Track You | **None** | No ATT, no IDFA, no ads, no third-party SDKs (`manifest.json:1-18`, `packages-lock.json:1-226`). |
| Data Linked to You | **None** | No accounts, no backend (`Boot.cs:71-147`, `SaveData.cs:25-137`). |
| Data Not Linked to You | **None** | No analytics or crash reporting (`ProjectSettings.asset:83,558,946`). |
| Required-reason API Privacy Manifest (`PrivacyInfo.xcprivacy`) | **VERIFY IN XCODE BUILD** — check `NSUserDefaults` (`CA92.1`) because `SettingsStore.cs:30-42,85-106` calls `PlayerPrefs` | Not verified (no shell/Xcode access in this session). |

---

## Google Play Console — Data Safety Form

| Console Question | Answer to Type | Proof / Notes |
|---|---|---|
| Does your app collect or share any of the required user data types? | **No** | No network permission forced (`ProjectSettings.asset:184`), no analytics/ads/IAP/auth SDKs (`manifest.json:1-18`, `packages-lock.json:1-226`), `submitAnalytics: 0` (`:83`), `enableCrashReportAPI: 0` (`:558`). Data stored locally only (`Boot.cs:95`, `SettingsStore.cs:9-14`). |
| Is all user data collected by your app encrypted in transit? | **N/A** (no data is collected or transmitted) | Same as above; `insecureHttpOption: 0` (`ProjectSettings.asset:950`). |
| Do you provide a way for users to request that their data be deleted? | **N/A** (no accounts, no developer-held data; uninstalling removes local save and preferences) | `site/privacy/index.html:10`; `Boot.cs:95`; `SaveStore.cs:62-64`; `spec/GAME_PROFILE.md:36`. |
| Can users create an account inside the app? | **No** | `spec/GAME_PROFILE.md:36`; `Boot.cs:71-147`. |
| Privacy Policy URL | **OWNER MUST ANSWER** (must be live HTTPS, matching `site/privacy/index.html` with support email filled in) | `Idle_Merge_Siege_Handoff/release/WEBSITE_PAGES.csv:3` (`OWNER_BLOCKER`) |
| Google Play `app-ads.txt` | **Not needed for v1** (no ads under `D-SHIP-FIRST`) | `DECISIONS.csv:20`. Note `WEBSITE_PAGES.csv:6` still lists `app-ads` as `PLANNED` (legacy). |

### Pre-Submission Verification Checklist (Lead Must Run Before Answering Consoles)
1. Run repo-wide grep in `game/Assets/` for `PlayerPrefs`, `UnityWebRequest`, `HttpClient`, `WebClient`, `Socket`, `Application.OpenURL`, `persistentDataPath`, `advertisingIdentifier`, `deviceUniqueIdentifier`, `LocationService`, `Microphone`, `WebCamTexture`.
2. Inspect final signed Android AAB merged `AndroidManifest.xml` (confirm **no** `INTERNET`, `AD_ID`, location, camera, or mic permissions).
3. Inspect final signed iOS Xcode project `Info.plist` and `PrivacyInfo.xcprivacy` (confirm **no** tracking/usage strings, check `CA92.1` for `UserDefaults`/`PlayerPrefs`).
4. Confirm `UiLinks.PrivacyUrl` and `UiLinks.SupportUrl` (`SettingsScreen.cs:10-11`) are populated with live HTTPS URLs and match the store forms and `site/privacy/index.html`.
5. Confirm whether `game/Assets/Resources/Content/economy.json:77-100` (`ads`, `paid_proposals`) should be cleaned out for v1.
