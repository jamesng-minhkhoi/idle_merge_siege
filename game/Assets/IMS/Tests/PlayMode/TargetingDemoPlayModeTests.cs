using System.Collections;
using IMS.App;
using IMS.Domain;
using IMS.View;
using NUnit.Framework;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace IMS.Tests.PlayMode
{
    public sealed class TargetingDemoPlayModeTests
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
        public IEnumerator ShowsOnceOnLevelsOneToThree_DismissKeepsProgress()
        {
            Boot boot = Boot.Instance;
            GameRouter router = boot.Router;
            for (int level = 1; level <= 4; level++)
            {
                var progress = new ProgressState(0);
                for (int i = 1; i < level; i++) progress.BestStars["L" + i.ToString("D3")] = 3;
                var session = new GameSession(boot.Catalog, new ManualClock(1_700_000_000L), progress);
                Assert.IsTrue(session.OpenScout("L" + level.ToString("D3")).Success);
                Assert.IsTrue(session.EnterDraft().Success);
                boot.ReplaceSessionForTour(session);
                router.Refresh();
                yield return null;

                Assert.AreEqual(level <= 3, router.TargetingDemo.IsVisible, "level " + level);
                if (level > 3)
                {
                    Assert.IsTrue(router.InputSurface.gameObject.activeSelf);
                    Assert.IsTrue(router.DraftHud.TipStripRect.gameObject.activeSelf);
                    continue;
                }
                Assert.IsFalse(router.DraftHud.TipStripRect.gameObject.activeSelf, "Old guide must wait");
                Assert.IsFalse(router.DraftHud.ShowMeButton.gameObject.activeSelf);
                Assert.IsFalse(router.InputSurface.gameObject.activeSelf);
                Assert.IsFalse(router.DraftHud.FightButton.Interactable);
                Assert.IsFalse(router.DraftHud.GetOfferButton(0).Interactable);
                int squads = session.CurrentDraft.Squads.Count;
                int credits = session.CurrentDraft.Credits;

                // Even a programmatic buy or fight event cannot silently dismiss the card.
                router.GetOfferButton(0).onClick.Invoke();
                router.DraftHud.Fight?.Invoke();
                Assert.IsTrue(router.TargetingDemo.IsVisible);
                Assert.AreEqual(squads, session.CurrentDraft.Squads.Count);
                Assert.AreEqual(credits, session.CurrentDraft.Credits);
                Assert.AreEqual(GameState.Draft, session.State);

                // Pause/resume is not acknowledgement.
                router.OpenPause();
                Assert.IsFalse(router.TargetingDemo.IsVisible);
                router.Back();
                Assert.IsTrue(router.TargetingDemo.IsVisible);
                Assert.IsFalse(router.DraftHud.TipStripRect.gameObject.activeSelf);

                router.TargetingDemo.DismissButton.onClick.Invoke();
                yield return null;
                Assert.IsFalse(router.TargetingDemo.IsVisible);
                Assert.IsTrue(router.DraftHud.TipStripRect.gameObject.activeSelf, "Next action guide now visible");
                Assert.IsTrue(router.InputSurface.gameObject.activeSelf);
                Assert.AreEqual(GameState.Draft, session.State);
                Assert.AreEqual(squads, session.CurrentDraft.Squads.Count);
                Assert.IsTrue(session.TutorialState[TargetingDemoCard.SeenKey(level)]);
                router.Refresh();
                Assert.IsFalse(router.TargetingDemo.IsVisible, "Already confirmed");
            }
        }
    }
}
