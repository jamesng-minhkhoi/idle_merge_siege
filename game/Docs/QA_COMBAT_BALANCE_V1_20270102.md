# Combat Balance V1 — QA checkpoint, 2027-01-02

Approved scope: QA V1 profile, shield badge beside HP, Ward caps to caster tier + 1
(2/3/4/5/6), actual accepted amount only; stronger previously existing shields
are not stripped. No global strongest-only healing, no anti-heal, no numerical
unit stat/campaign changes, no monetization or other art changes.

## Verified automated results

- .NET Domain: 161 passed, 3 opt-in report tests skipped in the regular run.
- Unity EditMode: 166 passed, 3 opt-in tests skipped.
- Unity PlayMode original full run: 92 passed, 7 older onboarding-driver failures,
  one optional film test skipped. The drivers were updated to acknowledge the
  previously approved sequential targeting cards through normal pointer input.
  Targeted rerun of both affected classes: 10/10 passed. Combined unique outcomes:
  99 pass, one optional skip, zero outstanding failures. No runtime changes for
  the test-driver fix.
- All four CappedWardPlayback tests passed (1x and 2x partial accepted gain,
  capped zero-gain, actual exhaustion/break).
- Exact capped profile: all 1,363 legal pack rows across 240 nodes had a >=2-star
  solution in solver search; verified recorded and search replays cover all
  240 nodes with a three-star route. Public book: 1,123 rows; reserve: 40.
  Replays were regenerated and replay-validated without changing authored nodes.
- Stress comparison, 5,040 fixed-formation authored cases per profile: max shield
  pool 14 -> 6; timeouts 49 -> 42; three-stars 1,710 -> 1,784. Strongest-only
  healing would reduce total healing by about 22% but reduce timeouts by just two
  more and lose 26 three-star outcomes in this sample. These are controlled test
  formations, not live-player win rates.
- Ability UI copy and shield cues updated in all 15 language files. Generated
  font subsets report zero missing characters. Existing 43 copy-length/format
  checker warnings are identical to base (no newly introduced warnings).
- ARM64 isolated Android QA APK built successfully, 78,256,321 bytes,
  SHA256 3b4e521f6bae4ffb57309439d5dcd13d1138648a269f43581575ff4979c923d7.
  Package com.doclapsoftware.idlemergesiege.ioqa.integrated, no INTERNET permission.
- Physical POCO F3 verification PASS, 1080x2400, installed isolated QA APK.
  L078 Frost legal replay finished at both 1x and 2x with 3 stars, 100% and
  7/7 squads alive. Captures show the numeric shield badges and +2 then +1
  partial Ward gain at 2x; the 1x capture shows the +1 gain and badge 3.
  The 2x device save confirmed CombatRules=1 and L078 3 stars/100%.
  The original QA primary and backup saves were restored and verified by
  SHA-256 after playback. The production Play Store app was not touched.
  Device screenshots are retained separately for review.

Before integration, compare Khôi's latest design artifact and ask before
resolving any conflicting design changes. Do not merge into main automatically.
