# Age Rating, Content Rating, Ads, Target Audience, and Export Forms — Idle Merge Siege (v1.0)

Status: **DRAFT — factual answers based on repo source inspected 2026-12-30.**
Every legal, tax, publisher-identity, territorial, or store-policy fact that only the account owner can confirm is marked **`OWNER MUST ANSWER`** with the exact question. Do **not** invent any answer.

## Factual Description of Violence & Content (Copy-Ready Basis)
What actually happens in this build:
- Players recruit, merge, and position **stylized wooden/painted miniature toy fantasy figures** (knights, mages, treants, archers, fairies, snow golems, phoenixes, etc. — `game/Assets/Resources/Content/units.json:3-146`) on a tabletop board against opposing toy figures.
- In battle (`Field` phase, up to 20 ticks), figures hop, lunge, and fire stylized arrows or glowing ember/frost/gold orbs (`game/Assets/IMS/View/BattlePlaybackController.cs:829-838, 899-915`; `game/Assets/IMS/View/BoardView3D.cs:1986-2004`).
- When a figure is defeated, it **tips backward (up to 70°), sinks slightly, shrinks, turns grey, and vanishes over 0.24 s** (`game/Assets/IMS/View/BoardView3D.cs:142, 1986-2004`). With `Less motion` enabled, it stays upright, turns grey, and vanishes (`BoardView3D.cs:1991-1996`).
- In the `Siege` phase (up to 12 beats), surviving figures strike a miniature fort gate/seal. On victory, the wooden doors swing open, the seal emblem drops, red wax shards scatter, flags swap, and paper confetti falls (`BoardView3D.cs:620-660, 2418-2463`).
- **There is NO blood, NO gore, NO dismemberment, NO corpses left behind, NO realistic weapons or human injury, NO screaming/torture, NO horror, NO sexual content, NO profanity, NO drugs/alcohol/tobacco, NO gambling, and NO real-world historical conflict.**
- Note: Localized fort name `fort.TWIN` was specifically changed away from "Twin Towers" phrases to "Spires"/"Guglie"/"Iglice" across languages after the second-reader review (`Idle_Merge_Siege_Handoff/qa/evidence/ui_look/second_reader_findings.csv`).
- Audio: CC0 medieval/cozy instrumental tracks and RPG SFX (`Idle_Merge_Siege_Handoff/creative/AUDIO_CUE_MANIFEST.csv:2-20`), **not yet heard by a human** (`BUILT_NOT_HEARD`).

---

## App Store Connect — Age Rating Questionnaire

| Question / Category | Suggested Answer | Evidence / Notes |
|---|---|---|
| Cartoon or Fantasy Violence | **Infrequent / Mild** *(verify visually on final build; could qualify as Frequent/Mild because every level has toy battles — choose **Frequent/Mild** to stay conservative and truthful!)* | Stylized toy figures fight automatically on every fort (`units.json`, `BoardView3D.cs:1986-2004`). Tip over, turn grey, vanish; no blood or gore. Note: `GAME_PROFILE.md:31` assumes stylized fantasy non-graphic. |
| Realistic Violence | **None** | Toy miniatures only (`DECISIONS.csv:8` Art A hand-painted miniature). |
| Prolonged Graphic or Sadistic Realistic Violence | **None** | None. |
| Profanity or Crude Humor | **None** | Verified English strings in `Idle_Merge_Siege_Handoff/content/STRINGS_EN.csv:1-137`. |
| Mature / Suggestive Themes | **None** | Cozy fantasy tabletop theme (`STRINGS_EN.csv:1-137`). |
| Horror / Fear Themes | **None** | No horror themes or frightening imagery. |
| Medical / Treatment Information | **None** | Fictional fairy heal ability only (`RULES_CONTRACT.md:54`); no real medical info. |
| Alcohol, Tobacco, or Drug Use or References | **None** | None in `STRINGS_EN.csv:1-137` or `units.json:1-180`. |
| Simulated Gambling | **None** | No betting, wagering, slots, or cash-out. Draft uses 3 seeded/fixed unit offers bought with free in-match credits (`RULES_CONTRACT.md:17-31`); looks use earned coins (`DECISIONS.csv:25`). |
| Sexual Content or Nudity | **None** | None. |
| Graphic Sexual Content and Nudity | **None** | None. |
| Contests | **None** | Single-player PvE only (`GAME_PROFILE.md:37`). |
| Unrestricted Web Access | **No** | No webview/browser in app. Only optional `Application.OpenURL` for Privacy/Support pages (`SettingsScreen.cs:213-219`, currently empty `""`). |
| Gambling and Contests (real money) | **No** | Free, no IAP, no gambling (`DECISIONS.csv:20`). |
| Loot Boxes / Random Paid Items | **No** | No purchases in v1 (`DECISIONS.csv:20`); offers are bought with free match-only credits, never real money. |
| Made for Kids (Apple Kids Category) | **No** — not specifically targeted to children (`GAME_PROFILE.md:31, 38`). | **`OWNER MUST ANSWER`:** Do you want to list Idle Merge Siege outside the Kids Category (general audience / 13+ design target)? |
| Apple 2026 Age Rating Tier (e.g., 4+ / 9+ / 12+ / 13+) | Calculated by Apple from questionnaire answers (expected mild fantasy violence tier). | Verify exact generated rating in App Store Connect after selecting Frequent/Mild Fantasy Violence. |
| Additional regional/content declarations (Korea, Brazil, Australia, etc.) | Determined from console questionnaire. | **`OWNER MUST ANSWER`:** Which countries/territories are in scope for launch, and should any territory requiring a local game licence or rating be excluded? (`STORE_PLAN.csv:4`, `OWNER_INTAKE.md:11`). |

---

## Google Play Console — Content Rating (IARC)

| Question / Category | Suggested Answer | Evidence / Notes |
|---|---|---|
| Category / App Type | **Game** | `game/ProjectSettings/ProjectSettings.asset:277` (`AndroidIsGame: 1`), `:278` (`androidAppCategory: 3`). |
| Violence — Does the game contain violence? | **Yes** (fantasy violence against non-realistic toy/fantasy characters) | Stylized toy figures battle on a tabletop board and tip over/vanish with no blood or gore (`BoardView3D.cs:1986-2004`, `units.json:1-180`). Answer follow-up questions truthfully: **Implied or mild cartoon/fantasy violence, NO blood/gore, NO realistic humans, NO disturbing death/injury, NO reward for violence beyond standard game win/stars.** |
| Fear / Horror | **No** | None. |
| Sexuality | **No** | None. |
| Simulated Gambling | **No** | No wagering or casino mechanics (`RULES_CONTRACT.md:17-31`, `DECISIONS.csv:20`). |
| Language (Profanity) | **No** | Clean copy (`STRINGS_EN.csv:1-137`). |
| Controlled Substances | **No** | None. |
| Crude Humor | **No** | None. |
| Users interact or exchange content online (chat, UGC, multiplayer)? | **No** | Single-player PvE offline (`GAME_PROFILE.md:37, 39`). |
| Shares current physical location with other users? | **No** | `ProjectSettings.asset:281` (`androidUseLowAccuracyLocation: 0`), no location code. |
| Allows users to purchase digital goods (real money)? | **No** | `DECISIONS.csv:20` (`D-SHIP-FIRST`); looks are earned-coin only (`RULES_CONTRACT.csv` / `economy.json:60-76`). |
| Contains swastikas / Nazi / hate symbols? | **No** | Original fantasy factions (Ember, Grove, Frost) (`DECISIONS.csv:8`). |
| IARC contact email | **`OWNER MUST ANSWER`** | Exact email address to receive official IARC rating certificates and updates. |

---

## Ads Declaration (Both Stores)

| Platform | Question | Answer | Evidence / Notes |
|---|---|---|---|
| Google Play | Does your app contain ads? | **No, my app does not contain ads** | `DECISIONS.csv:20` (`D-SHIP-FIRST`); `GAME_PROFILE.md:41`; `game/Packages/manifest.json:1-18`; `packages-lock.json:1-226`. |
| App Store Connect | Contains third-party advertising / uses IDFA / ATT? | **No** | Same as above. |
| **Contradiction note** | Unused JSON keys in shipped content | Flagged loudly | `game/Assets/Resources/Content/economy.json:77-84` still contains an unused `"ads"` JSON object, and `WEBSITE_PAGES.csv:6` still lists `app-ads`. No ad SDK or ad code exists. |

---

## Google Play Console — Target Audience and Content

| Question | Suggested Answer | Evidence / Notes |
|---|---|---|
| Target age groups | **`OWNER MUST ANSWER`** | `spec/GAME_PROFILE.md:31, 38` states: *"ASSUMED teens/adults, 13+ design target, stylized fantasy non-graphic. Children may encounter it; validate actual age rating/audience before SDKs; no targeting minors or behavioral tracking."* Confirm exact age groups (e.g., 13–15, 16–17, 18+) — selecting under-13 triggers Google Play Families Policy requirements. |
| Could your store listing unintentionally appeal to children? | **Owner/Console review required** (stylized painted **toy** figures may look appealing to children) | **`OWNER MUST ANSWER`:** Because the art style depicts miniature toy figures (`DECISIONS.csv:8`, `LISTINGS.csv:3`), confirm whether to answer "Yes" or "No" and ensure compliance with Google Play Families guidance if applicable. |

---

## Export Compliance & Encryption

| Platform | Question | Answer | Evidence / Notes |
|---|---|---|---|
| App Store Connect | Does your app use encryption? | **No** (verify on final Xcode `Info.plist`) | No network calls, no TLS/SSL usage in game code, no `unitywebrequest` module (`packages-lock.json:1-226`). `SHA256` is used strictly for **integrity checksums** on local saves (`game/Assets/IMS/Application/SaveStore.cs:233`) and **deterministic PRNG seeding** (`game/Docs/RULES_CONTRACT.md:21`), not confidentiality encryption. `ProjectSettings.asset` does **not** currently set `ITSAppUsesNonExemptEncryption` (`NO`). |
| App Store Connect | `ITSAppUsesNonExemptEncryption` in `Info.plist` | **Not set in repo yet** | Set explicitly to `<false/>` in iOS post-build step before uploading if no exempt/non-exempt encryption is added. |
| App Store Connect | Uses encryption exempt under standard OS/Apple rules (if linking HTTPS Privacy/Support via Safari)? | **Not in-app** | `Application.OpenURL` (`SettingsScreen.cs:217`) hands off to the OS browser; the app itself makes no HTTPS connections. Confirm with legal counsel if unsure. |
| **Legal export confirmation** | Final export compliance attestation | **`OWNER MUST ANSWER`** | Confirm you authorize answering "No" to non-exempt encryption for v1.0, and confirm whether distribution excludes any embargoed/restricted countries. |

---

## Legal, Tax, Account, and Territory Facts — ALL `OWNER MUST ANSWER`

1. **Developer / Publisher legal identity:** What is the exact legal entity name, registered address, and public contact email to display on the stores, privacy policy, and support page? (`OWNER_INTAKE.md:9`, `WEBSITE_PAGES.csv:2-5`)
2. **Apple & Google accounts:** Which exact Apple Developer Team (individual vs. company — `PROGRESS.md:31` notes this Mac knows two teams) and Google Play Developer account should be used, and what is the permanent bundle/package ID? (`OWNER_INTAKE.md:7-8`, `PROGRESS.md:30-32`)
3. **EU Digital Services Act (DSA) Trader Status (App Store Connect & Play Console):** Are you a "trader" or "non-trader" under EU law? (Requires owner's legal determination; if trader, EU requires verified address, phone, and email displayed publicly.)
4. **Google Play personal account testing rule:** Was your Google Play personal account created after 13 November 2023? If yes, 12 testers must stay opted in to a closed test for 14 continuous days before applying for production access (`STORE_RUNBOOK.md:40`, `PROGRESS.md:33`).
5. **Tax, banking, and agreements:** Paid apps / tax / banking contracts — even for a free v1 app, confirm store agreements are accepted by the owner personally (`STORE_RUNBOOK.md:14, 42`).
6. **Launch countries / territories:** Which countries are in scope for v1.0? Should any country requiring a local game licence, ISBN, or local content rating (e.g., China mainland, South Korea, Vietnam, Brazil, etc.) be excluded? (`OWNER_INTAKE.md:11`, `STORE_PLAN.csv:4`).
7. **Target audience legal confirmation:** Confirm exact Google Play target age groups (13+ vs. including under-13) and Apple Kids Category decision (`GAME_PROFILE.md:31, 38`).
8. **Audio / font / asset licence review risk:** Does the owner accept relying on the saved CC0 audio proofs (`qa/evidence/audio`, `AUDIO_CUE_MANIFEST.csv`) and OFL fonts (`build_text.py:3`) without an external legal audit before v1.0, and note that no human has yet listened to the audio?
9. **Trademark check:** `DECISIONS.csv:23` (`D20`) notes trademark registers have **not** been searched for "Idle Merge Siege" (and small games use "Merge Siege"). Confirm you accept proceeding with this name or want a trademark search first.
10. **Free v1 pricing confirmation:** Confirm v1.0 launches at **$0.00 / Free** worldwide (`DECISIONS.csv:20`).
