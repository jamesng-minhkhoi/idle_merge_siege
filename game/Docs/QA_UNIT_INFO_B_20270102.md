# UnitInfo & Affinity B - QA review, 2027-01-02
Approved design B, branch io/unit-info-affinity-b-20270102 from cc57089. Scope: presentation and input only; no combat stats, campaign, domain or monetization changes. Main ecb4c84 observed unchanged; no push or merge.

## Automated QA
- Domain: 161 passing, 3 opt-in skips (before final detail rendering fix).
- Unity 6000.3.31f1 Windows: EditMode 166 passing, 3 opt-in skips before final one-line visual fix.
- Final full PlayMode: 125 passing, zero failing, 1 optional Film ignored; includes 26/26 UnitInfo tests (normal/narrow).
- 25 localization keys in 14 languages, unchanged 43 baseline string-check warnings, all six generated font coverage checks pass.
- Initial PlayMode found guide hint priority, newcomer driver handling pinned card, and contrast detection; all resolved. Actual POCO capture exposed missing detail text assignment; v2 fixed it and tested F01 +2, F04 rank-based caps and locked pack unlock level.

## Physical POCO F3 (1080x2400, Vietnamese, separate offline QA package)
APK v2: IdleMergeSiege_UnitInfoB_QA_ARM64_v2.apk, 78,314,101 bytes, arm64-v8a, package com.doclapsoftware.idlemergesiege.ioqa.integrated, no Internet permission.
SHA256 FF968EF84D53C3DD3328FEA6E137F9B5885F159D331C53993AD8E085BCFF03E7.
- L11 Scout: fort affinity separate from troop matchup; Frost F01 hold shows +2 starting shield and conditions, locked Frost pack shows unlock level 21; release closes. Scout pinned and outside-dismiss physically confirmed in first build; unchanged in v2.
- L11 shop: initial offers E01/E03/E03, 8 credits. Hold and tap i then outside dismissal leave 8 credits and same offers. Legitimate short tap reduces to 7. Board hold shows HP 18/18; free reroll has 7 credits, fresh offers E01/E02/E03 and fresh card. Stale offer / undo / focus / second finger covered by automated tests.
- L21 Scout: all packs unlocked, Frost pack read. Book F04 rank 1 cap 2 and no overflow.
- L78 combat: F04 rank 2, live HP 9/15 and cap 3 shown; release closes as combat continues. Pinned paused combat deferred because existing PauseScreen covers board; no redesign requested.
- QA original primary and secondary device saves restored and SHA256 checked. Real v2 screenshots and Vietnamese report IMS_UnitInfo_B_QA_POCO_VI.html delivered for Hào review.
