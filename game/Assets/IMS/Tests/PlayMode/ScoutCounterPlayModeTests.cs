using System.Collections;
using System.Collections.Generic;
using IMS.App;
using IMS.Domain;
using IMS.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace IMS.Tests.PlayMode
{
    public sealed class ScoutCounterPlayModeTests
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

        private static GameRouter Router { get { return Boot.Instance.Router; } }
        private static string T(string key, params object[] args) { return Boot.Instance.Localization.T(key, args); }

        private static GameSession OpenScout(int level)
        {
            var progress = new ProgressState(0);
            for (int i = 1; i < level; i++) progress.BestStars["L" + i.ToString("D3")] = 3;
            var session = new GameSession(Boot.Instance.Catalog, new ManualClock(1_700_000_000L), progress);
            Assert.IsTrue(session.OpenScout("L" + level.ToString("D3")).Success);
            Boot.Instance.ReplaceSessionForTour(session);
            Router.Refresh();
            return session;
        }

        [UnityTest]
        public IEnumerator Fort11_NamesEmberAndGrove_NotesFrost_AndSelectsNothing()
        {
            GameSession session = OpenScout(11);
            yield return null;
            var before = new List<Faction>(session.SelectedPacks);
            Router.ScoutScreen.Refresh();

            ScoutScreen scout = Router.ScoutScreen;
            Assert.AreEqual(T("scout.counter_chip", T("faction.Ember"), "1"), scout.CounterChip(0).text);
            Assert.AreEqual(T("scout.counter_chip", T("faction.Grove"), "1"), scout.CounterChip(1).text);
            Assert.AreEqual(T("scout.counter_locked", T("faction.Frost"), "21"), scout.CounterNote.text);
            CollectionAssert.AreEqual(before, session.SelectedPacks);
            Assert.IsTrue(scout.FortPreferenceLabel.gameObject.activeInHierarchy, "the fort's own x2 line stays");
        }

        [UnityTest]
        public IEnumerator Strip_StaysBetweenStarGoalsAndChain_OnTallAndNarrowScreens()
        {
            OpenScout(11);
            yield return null;
            ScoutScreen scout = Router.ScoutScreen;
            RectTransform root = (RectTransform)scout.CounterStrip.parent.parent;
            float full = root.rect.height;
            // Logical safe-area width and height: tall phone, 16:9, and 320 wide.
            var sizes = new[] { new Vector2(360f, 780f), new Vector2(360f, 640f), new Vector2(320f, 693f) };
            foreach (Vector2 size in sizes)
            {
                Router.SetSafeAreaOverride(new Rect(0f, 0f, size.x / 360f, Mathf.Min(1f, size.y / full)));
                yield return null;
                Router.ScoutScreen.Refresh();
                Canvas.ForceUpdateCanvases();
                if (root.rect.height >= 639f)
                    Assert.IsTrue(scout.CounterStrip.gameObject.activeInHierarchy, "shown at " + size);
                if (!scout.CounterStrip.gameObject.activeInHierarchy) continue;

                Vector2 stripTop, stripBottom, chainTop, unused;
                Edges(root, scout.CounterStrip, out stripTop, out stripBottom);
                Edges(root, scout.AffinityChainText.rectTransform, out chainTop, out unused);
                Assert.GreaterOrEqual(stripBottom.y, chainTop.y - 0.5f, "clear of the chain at " + size);
                for (int i = 0; i < 3; i++)
                {
                    Vector2 goalTop;
                    Edges(root, scout.StarGoalText(i).rectTransform, out goalTop, out unused);
                    float lastLine = goalTop.y - Mathf.Min(68f, scout.StarGoalText(i).preferredHeight);
                    Assert.LessOrEqual(stripTop.y, lastLine + 0.5f, "clear of star goal " + (i + 1) + " at " + size);
                }
                foreach (UnityEngine.UI.Graphic g in scout.CounterStrip.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
                    Assert.IsFalse(g.raycastTarget, g.name + " must not take touches");
            }
        }

        // Top-left and bottom-left corners in the screen root's coordinates.
        private static void Edges(RectTransform root, RectTransform rect, out Vector2 top, out Vector2 bottom)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            bottom = root.InverseTransformPoint(corners[0]);
            top = root.InverseTransformPoint(corners[1]);
        }
    }
}
