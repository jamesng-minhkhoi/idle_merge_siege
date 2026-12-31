using System.Collections;
using IMS.App;
using IMS.Domain;
using IMS.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace IMS.Tests.PlayMode
{
    public sealed class HelpOfferPlayModeTests
    {
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Boot.SetNextOverrides(new InMemoryFileSystem(), new ManualClock(1_700_000_000L), usePlayerPrefs: false);
            SceneManager.LoadScene("Boot");
            yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Boot.ClearOverrides();
            yield return null;
        }

        [UnityTest]
        public IEnumerator DraftShowMe_BackPreservesLiveRecruit_ConfirmRestarts()
        {
            Boot boot = Boot.Instance;
            var progress = new ProgressState(0);
            for (int i = 1; i < 9; i++) progress.BestStars["L" + i.ToString("D3")] = 3;
            var session = new GameSession(boot.Catalog, new ManualClock(1700000000L), progress);
            Assert.IsTrue(session.OpenScout("L009").Success);
            Assert.IsTrue(session.SelectPacks(new[] { Faction.Ember }).Success);
            Assert.IsTrue(session.EnterDraft().Success);
            boot.ReplaceSessionForTour(session);
            GameRouter router = boot.Router;
            int initial = session.CurrentDraft.Credits;
            router.GetOfferButton(0).onClick.Invoke();
            DraftSnapshot before = session.CurrentDraft.Snapshot();
            Assert.AreEqual(initial - 1, before.Credits);
            router.Tick(GuideController.StuckHelpSeconds + 1f);
            Assert.IsTrue(router.DraftShowMeButton.gameObject.activeInHierarchy);
            router.DraftShowMeButton.onClick.Invoke();
            Assert.AreEqual(UiPage.HelpOffer, router.TopPage);
            yield return null;
            Assert.IsFalse(router.IsPlayingSolution);
            router.Back();
            Assert.IsTrue(session.CanUndoRecruit);
            DraftSnapshot after = session.CurrentDraft.Snapshot();
            CollectionAssert.AreEqual(before.Offers, after.Offers);
            Assert.AreEqual(before.RngState, after.RngState);
            Assert.AreEqual(before.Drought, after.Drought);
            Assert.AreEqual(before.Credits, after.Credits);
            Assert.AreEqual(before.ShopIndex, after.ShopIndex);
            Assert.AreEqual(before.Squads.Count, after.Squads.Count);
            Assert.AreEqual(before.Squads[0].UnitId, after.Squads[0].UnitId);
            Assert.AreEqual(before.Squads[0].CellIndex, after.Squads[0].CellIndex);
            Assert.AreEqual(before.Squads[0].CellKind, after.Squads[0].CellKind);
            router.DraftShowMeButton.onClick.Invoke();
            router.HelpOfferShowMeButton.onClick.Invoke();
            Assert.IsTrue(router.IsPlayingSolution);
            Assert.AreEqual(initial, session.CurrentDraft.Credits);
            Assert.IsFalse(session.CanUndoRecruit);
        }

        [UnityTest]
        public IEnumerator ThreeLosses_AcceptHelp_PlaySolution_WinsWithTwoOrMoreStars()
        {
            Boot boot = Boot.Instance;
            Assert.IsNotNull(boot);
            Assert.IsTrue(boot.IsReady);

            GameRouter router = boot.Router;
            ContentCatalog catalog = boot.Catalog;
            var clock = new ManualClock(1_700_000_000L);
            var progress = new ProgressState(0);
            for (int lvl = 1; lvl <= 9; lvl++)
            {
                string id = "L" + lvl.ToString("D3");
                progress.BestStars[id] = 3;
                progress.BestPercent[id] = 100;
            }
            var session = new GameSession(catalog, clock, progress);
            boot.ReplaceSessionForTour(session);

            // Lose L010 three times with weak placement (Grove pack, single buy).
            for (int attempt = 1; attempt <= 3; attempt++)
            {
                if (attempt == 1)
                {
                    Assert.IsTrue(session.OpenScout("L010").Success);
                }
                else
                {
                    router.ResultRetryButton.onClick.Invoke();
                }
                router.RefreshAll();

                Assert.IsTrue(session.SelectPacks(new Faction[] { Faction.Grove }).Success);
                router.RefreshAll();

                router.ScoutStartButton.onClick.Invoke();
                Assert.AreEqual(GameState.Draft, session.State);

                router.GetOfferButton(0).onClick.Invoke();
                router.DraftBattleButton.onClick.Invoke();
                Assert.IsTrue(session.State == GameState.Field || session.State == GameState.Siege);

                router.ForceFinishCurrentBattleInstant();
                Assert.AreEqual(GameState.Result, session.State);
                Assert.Less(session.LastBattleResult.Stars, 2, "Attempt " + attempt + " should lose.");

                if (attempt < 3)
                {
                    Assert.AreNotEqual(UiPage.HelpOffer, router.TopPage, "HelpOffer must not open before the 3rd loss.");
                }
            }

            Assert.AreEqual(UiPage.HelpOffer, router.TopPage, "HelpOffer must open automatically after the 3rd loss.");

            // Accept help -> returns to Draft of same fort with same packs and plays recorded solution.
            router.HelpOfferShowMeButton.onClick.Invoke();
            Assert.AreEqual(GameState.Draft, session.State);
            Assert.AreEqual("L010", session.CurrentNode.Id);
            Assert.AreEqual(1, session.SelectedPacks.Count);
            Assert.AreEqual(Faction.Grove, session.SelectedPacks[0]);
            Assert.IsTrue(router.IsPlayingSolution, "Solution playback should start when accepting HelpOffer.");

            // While playing, Fight clicks are ignored, but Pause works and freezes playback.
            router.DraftBattleButton.onClick.Invoke();
            Assert.AreEqual(GameState.Draft, session.State, "Fight must be ignored while solution is playing.");
            router.OpenPause();
            Assert.AreEqual(UiPage.Pause, router.TopPage);
            router.Back();
            Assert.AreEqual(UiPage.None, router.TopPage);

            // Step until the recorded solution finishes.
            int steps = 0;
            while (router.IsPlayingSolution && steps++ < 100)
            {
                router.Tick(GameRouter.SolutionStepSeconds);
            }
            Assert.IsFalse(router.IsPlayingSolution, "Solution playback should complete.");

            // Press Fight and verify win with 2+ stars.
            router.DraftBattleButton.onClick.Invoke();
            Assert.IsTrue(session.State == GameState.Field || session.State == GameState.Siege);
            router.ForceFinishCurrentBattleInstant();

            Assert.AreEqual(GameState.Result, session.State);
            Assert.GreaterOrEqual(session.LastBattleResult.Stars, 2, "Recorded solution must win with at least 2 stars.");
            yield return null;
        }
    }
}
