# Reusable official source starting points (checked 2026-12-24)
These sources seed research; they are not 20-game evidence. Recheck live rules per game, region and release date.
## Ideas, stopping and launch stages (read 2026-12-27)
- Supercell, ten learnings: stops games that players would not play for years, even well-made ones; judged mainly by return rate in beta; one game most leaders wanted to stop later succeeded; a fixed time limit for a first playable was dropped because it did not suit every game. https://supercell.com/en/news/10-learnings-10-years/7436/
- a16z, limited launch: first test the core game and the technology, then return, growth and earnings; write the numbers for the next stage beforehand; a 30-day return needs a longer test than 30 days. Numbers there are for free games meant to last. https://a16z.com/mobile-game-soft-launch/
- Rapid testing (RITE): fix a clear problem at once and test the fix with the next person. https://en.wikipedia.org/wiki/RITE_method
- Google Play testing rule for new personal accounts: https://support.google.com/googleplay/android-developer/answer/14151465?hl=en
These come from studios with large free games. They support the method (decide the numbers first, stop early, test with real people), not any target number for another kind of game.
## First minutes
- Beginnings, guides, difficulty and players who leave: findings, sources and their limits are in `research/FIRST_MINUTES.md`.
## UI/art
- The game's website: pages seen, guides, method and tests are in `research/WEBSITE_CRAFT.md`.
- HUD and popups: sources, patterns, tests and method are in `research/UI_CRAFT.md`.
- Riot, gameplay visual clarity and prioritization: https://www.leagueoflegends.com/en-us/news/dev/clarity-in-league/
- Riot VFX education: https://www.riotgames.com/en/artedu/visual-effects
- For every new genre, inspect actual comparable HUD at first play, the busiest moment, and every other state the game has, across multiple device aspect ratios. Record visual hierarchy, touch ergonomics, state feedback, menus, typography and readability. Don't clone another game's assets.
## Game audio
- Supercell Audio Lab: https://supercell.com/en/news/sound-of-supercell/
- Riot Sound Design: https://www.riotgames.com/en/artedu/sound-design
- Verify relevant game-specific background score, event feedback, loop/repetition, mix, state transitions and settings from authorized playback. Use SOUND_MUSIC_BIBLE.md; no protected track extraction or cloning.
## Store and publishing
- Apple screenshot slots: https://developer.apple.com/help/app-store-connect/reference/app-information/screenshot-specifications/
- Apple app preview specifications: https://developer.apple.com/help/app-store-connect/reference/app-information/app-preview-specifications/
- Apple App Review Guidelines: https://developer.apple.com/app-store/review/guidelines/
- Apple icon: https://developer.apple.com/help/app-store-connect/manage-app-information/add-an-app-icon
- Apple upload: https://developer.apple.com/help/app-store-connect/manage-builds/upload-builds/
- Google Play preview assets: https://support.google.com/googleplay/android-developer/answer/9866151?hl=en
- Google Play first release: https://support.google.com/googleplay/android-developer/answer/9859348?hl=en
- App Store product page optimization: https://developer.apple.com/app-store/product-page-optimization/
- Google Play countries: https://support.google.com/googleplay/android-developer/answer/7550024?hl=en
- Apple Small Business: https://developer.apple.com/app-store/small-business-program/
- Google service fee enrollment: https://support.google.com/googleplay/android-developer/answer/10632485?hl=en
- Google changing regional rates: https://support.google.com/googleplay/android-developer/answer/16954621?hl=en
## Video and social
- YouTube video encoding settings: https://support.google.com/youtube/answer/1722171
- YouTube thumbnails: https://support.google.com/youtube/answer/72431
- Check actual target subreddit rules and post formats, X upload/composition constraints, each selected platform's native current specifications and disclosure/advertising rules before writing or exporting. Do not blindly cross-post. Inspect at least five relevant games' launch assets and official trailers/soc posts; no inference from view counts alone.
## Commerce
- AdMob: https://developers.google.com/admob
- Apple StoreKit: https://developer.apple.com/storekit/
- Play Billing: https://developer.android.com/google/play/billing
- SDK-specific consent, server verification, refunds, reconciliation, security and release requirements must be researched against the chosen implementation. No hardcoded global take rate.
