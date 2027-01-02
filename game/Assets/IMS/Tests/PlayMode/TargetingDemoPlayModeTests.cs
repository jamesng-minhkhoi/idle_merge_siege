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
    /// <summary>FTUE B: the action steps move on real actions, and the ranged rules wait for a ranged troop.</summary>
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

        private static GameRouter Router { get { return Boot.Instance.Router; } }

        private static GameSession Open(int level, ProgressState progress = null)
        {
            if (progress == null)
            {
                progress = new ProgressState(0);
                for (int i = 1; i < level; i++) progress.BestStars["L" + i.ToString("D3")] = 3;
            }
            var session = new GameSession(Boot.Instance.Catalog, new ManualClock(1_700_000_000L), progress);
            Assert.IsTrue(session.OpenScout("L" + level.ToString("D3")).Success);
            Assert.IsTrue(session.EnterDraft().Success);
            Boot.Instance.ReplaceSessionForTour(session);
            Router.Refresh();
            return session;
        }

        private static string Tip()
        {
            RectTransform strip = Router.DraftHud.TipStripRect;
            return strip.gameObject.activeSelf ? strip.GetComponentInChildren<UnityEngine.UI.Text>(true).text : null;
        }

        private static string T(string key) { return Boot.Instance.Localization.T(key); }

        // Buys until a ranged troop is among the squads, then stands it on the board.
        private static DraftSquad PlaceRanged(GameSession session)
        {
            DraftSession draft = session.CurrentDraft;
            for (int safety = 0; safety < 20; safety++)
            {
                foreach (DraftSquad s in draft.Squads)
                {
                    if (!FtueGuide.IsRanged(session.Catalog, s.UnitId)) continue;
                    if (s.Cell.Kind == CellKind.Board) return s;
                    foreach (int slot in draft.OpenSlots)
                    {
                        if (draft.GetSquadAt(CellRef.Board(slot)) != null) continue;
                        Assert.IsTrue(session.MoveOrMerge(s.Cell, CellRef.Board(slot)).Success);
                        Router.Refresh();
                        return s;
                    }
                }
                int offer = -1;
                for (int i = 0; i < draft.Offers.Count; i++)
                    if (FtueGuide.IsRanged(session.Catalog, draft.Offers[i])) offer = i;
                Assert.IsTrue(session.BuyOffer(Mathf.Max(0, offer), false).Success, "no ranged troop to be had");
            }
            Assert.Fail("no ranged troop");
            return null;
        }

        [UnityTest]
        public IEnumerator Fort1_StepsFollowTheRealActions()
        {
            GameSession session = Open(1);
            yield return null;
            Assert.IsFalse(Router.TargetingDemo.IsVisible);
            Assert.AreEqual(T("ftue.merge"), Tip());

            // A refused move advances nothing.
            session.MoveOrMerge(CellRef.Reserve(0), CellRef.Reserve(0));
            Router.Refresh();
            Assert.AreEqual(T("ftue.merge"), Tip());

            Assert.IsTrue(session.MoveOrMerge(CellRef.Reserve(1), CellRef.Reserve(0)).Success);
            Router.Refresh();
            Assert.AreEqual(T("ftue.deploy"), Tip());

            int slot = session.CurrentDraft.OpenSlots[0];
            Assert.IsTrue(session.MoveOrMerge(CellRef.Reserve(0), CellRef.Board(slot)).Success);
            Router.Refresh();
            Assert.AreEqual(T("ftue.battle"), Tip());
        }

        [UnityTest]
        public IEnumerator Fort3_RecruitThenMerge_NoRuleCard()
        {
            GameSession session = Open(3);
            yield return null;
            Assert.IsFalse(Router.TargetingDemo.IsVisible);
            Assert.AreEqual(T("ftue.recruit"), Tip());
            Router.GetOfferButton(0).onClick.Invoke();
            Assert.AreEqual(T("ftue.recruit_more"), Tip());
            Router.GetOfferButton(0).onClick.Invoke();
            // Two matching troops side by side: the step asks for the merge and waits for it.
            DraftSession draft = session.CurrentDraft;
            Assert.AreEqual(2, draft.Squads.Count);
            Assert.AreEqual(T("ftue.merge"), Tip());
            Assert.IsTrue(session.MoveOrMerge(draft.Squads[1].Cell, draft.Squads[0].Cell).Success);
            Router.Refresh();
            Assert.AreEqual(1, draft.Squads.Count);
            Assert.AreEqual(2, draft.Squads[0].Tier);
            Assert.That(Tip(), Is.EqualTo(T("ftue.deploy")).Or.EqualTo(T("ftue.ready")));
            Assert.AreEqual(GameState.Draft, session.State);
        }

        [UnityTest]
        public IEnumerator Fort3_UndoBringsBackTheRecruitStep_ThenTheMergeStepStillFollows()
        {
            GameSession session = Open(3);
            yield return null;
            int credits = session.CurrentDraft.Credits;
            Router.GetOfferButton(0).onClick.Invoke();
            Router.DraftHud.UndoButton.Button.onClick.Invoke();
            Assert.AreEqual(0, session.CurrentDraft.Squads.Count);
            Assert.AreEqual(credits, session.CurrentDraft.Credits);
            Assert.AreEqual(T("ftue.recruit"), Tip());

            Router.GetOfferButton(0).onClick.Invoke();
            Router.GetOfferButton(0).onClick.Invoke();
            Assert.AreEqual(T("ftue.merge"), Tip());
            DraftSession draft = session.CurrentDraft;
            Assert.IsTrue(session.MoveOrMerge(draft.Squads[1].Cell, draft.Squads[0].Cell).Success);
            Router.Refresh();
            Assert.AreEqual(2, draft.Squads[0].Tier);
            Assert.That(Tip(), Is.EqualTo(T("ftue.deploy")).Or.EqualTo(T("ftue.ready")));
        }

        // A retry or a restart: the same fort, drafted again, with the flags as they come back from the save.
        private static GameSession Reenter(int level, GameSession from)
        {
            GameSession loaded = GameSession.FromSaveData(Boot.Instance.Catalog, new ManualClock(1_700_000_000L), from.ToSaveData());
            GameSession session = Open(level);
            session.TutorialState.Clear();
            foreach (var kv in loaded.TutorialState) session.TutorialState[kv.Key] = kv.Value;
            Router.Refresh();
            return session;
        }

        private static void RecruitDeployAndFight(GameSession session, int level)
        {
            DraftSession draft = session.CurrentDraft;
            if (level == 1)
                Assert.IsTrue(session.MoveOrMerge(CellRef.Reserve(1), CellRef.Reserve(0)).Success);
            else
                Router.GetOfferButton(0).onClick.Invoke();
            DraftSquad squad = draft.Squads[0];
            if (squad.Cell.Kind != CellKind.Board)
                Assert.IsTrue(session.MoveOrMerge(squad.Cell, CellRef.Board(draft.OpenSlots[0])).Success);
            Router.Refresh();
            Router.DraftBattleButton.onClick.Invoke();
            Assert.AreEqual(GameState.Field, session.State);
        }

        [UnityTest]
        public IEnumerator Forts1And3_DoNotRepeatAfterTheFirstBattle_UntilHelpIsReplayed()
        {
            foreach (int level in new[] { 1, 3 })
            {
                string first = level == 1 ? "ftue.merge" : "ftue.recruit";
                GameSession session = Open(level);
                yield return null;

                // Leaving an unfinished draft keeps the lesson.
                session = Reenter(level, session);
                Assert.AreEqual(T(first), Tip(), "resumed, fort " + level);

                RecruitDeployAndFight(session, level);
                session = Reenter(level, session);
                Assert.IsNull(FtueGuide.Draft(session), "retry without a win, fort " + level);

                // Replay help teaches once more, and the next battle ends it again.
                new GuideController().ReplayAllGuides(session);
                session.TutorialState[FtueGuide.KeyReplay] = true;
                Router.Refresh();
                Assert.AreEqual(T(first), Tip(), "replay, fort " + level);

                RecruitDeployAndFight(session, level);
                session = Reenter(level, session);
                Assert.IsNull(FtueGuide.Draft(session), "after the replayed battle, fort " + level);
            }
        }

        [UnityTest]
        public IEnumerator Fort6_RulesFollowOneByOne_WithoutBlocking_AndDoNotRepeat()
        {
            GameSession session = Open(6);
            yield return null;
            Assert.IsFalse(Router.TargetingDemo.IsVisible, "no ranged troop yet");
            PlaceRanged(session);
            yield return null;

            for (int rule = 1; rule <= TargetingDemoCard.RuleCount; rule++)
            {
                Assert.IsTrue(Router.TargetingDemo.IsVisible, "rule " + rule);
                Assert.AreEqual(rule, Router.TargetingDemo.Rule);
                Assert.IsNull(Tip(), "one guide at a time");
                Assert.IsTrue(Router.InputSurface.gameObject.activeSelf, "the board stays usable");
                Assert.IsTrue(session.CurrentDraft.CanStartBattle, "the fixture's formation is legal");
                Assert.IsTrue(Router.DraftHud.FightButton.Interactable, "Fight stays usable");

                // Pausing is not reading; the card is still there afterwards.
                Router.OpenPause();
                Assert.IsFalse(Router.TargetingDemo.IsVisible);
                Assert.IsFalse(session.TutorialState.ContainsKey(TargetingDemoCard.SeenKey(rule)), "pause is not an OK");
                Router.Back();
                yield return null; // the card returns with the next frame
                Assert.IsTrue(Router.TargetingDemo.IsVisible, "resumed, rule " + rule);
                Assert.AreEqual(rule, Router.TargetingDemo.Rule, "pause does not advance");
                Assert.IsNull(Tip(), "one guide after resuming");
                Assert.IsFalse(session.TutorialState.ContainsKey(TargetingDemoCard.SeenKey(rule)));

                Router.TargetingDemo.DismissButton.onClick.Invoke();
                Assert.IsTrue(session.TutorialState[TargetingDemoCard.SeenKey(rule)]);
                yield return null;
            }
            Assert.IsFalse(Router.TargetingDemo.IsVisible);
            Assert.IsNotNull(Tip());

            // A restart midway keeps what was read.
            GameSession restored = GameSession.FromSaveData(Boot.Instance.Catalog, new ManualClock(1_700_000_000L), session.ToSaveData());
            for (int rule = 1; rule <= TargetingDemoCard.RuleCount; rule++)
                Assert.IsTrue(restored.TutorialState[TargetingDemoCard.SeenKey(rule)], "saved, rule " + rule);
            Assert.AreEqual(0, TargetingDemoCard.NextRule(restored));
        }

        [UnityTest]
        public IEnumerator WonFort_StaysQuiet_UntilHelpIsReplayed()
        {
            var progress = new ProgressState(0);
            for (int i = 1; i <= 3; i++) progress.BestStars["L" + i.ToString("D3")] = 3;
            GameSession session = Open(3, progress);
            yield return null;
            Assert.AreNotEqual(T("ftue.recruit"), Tip());

            session.TutorialState[FtueGuide.KeyReplay] = true;
            Router.Refresh();
            Assert.AreEqual(T("ftue.recruit"), Tip());
        }

        [UnityTest]
        public IEnumerator Fort9_FreeRerollIsOptional_AndMarkedOnce()
        {
            GameSession session = Open(9);
            yield return null;
            // Any rule card does not matter here: it never blocks the reroll.
            session.TutorialState[TargetingDemoCard.SeenKey(1)] = true;
            session.TutorialState[TargetingDemoCard.SeenKey(2)] = true;
            session.TutorialState[TargetingDemoCard.SeenKey(3)] = true;
            Router.Refresh();
            Assert.AreEqual(T("ftue.reroll"), Tip());
            Assert.IsTrue(Router.DraftHud.FightButton.gameObject.activeInHierarchy);

            int credits = session.CurrentDraft.Credits;
            Router.DraftHud.RerollButton.Button.onClick.Invoke();
            Assert.AreEqual(credits, session.CurrentDraft.Credits);
            Assert.AreEqual(T("ftue.reroll_done"), Tip());
            Assert.IsTrue(session.TutorialState[FtueGuide.KeyReroll]);
        }

        [UnityTest]
        public IEnumerator RuleCard_DoesNotCoverEnemyTilesOrUnits_OnSupportedPortraitViewports()
        {
            GameSession session = Open(6);
            yield return null;
            PlaceRanged(session);
            var camera = Boot.Instance.WorldCamera;
            var previous = camera.targetTexture;
            // Real camera dimensions and safe area, not just a logical rect on the editor window.
            var sizes = new[] { new Vector2Int(540, 1170), new Vector2Int(540, 960), new Vector2Int(540, 1170) };
            for (int viewport = 0; viewport < sizes.Length; viewport++)
            {
                var size = sizes[viewport];
                bool narrow = viewport == 2;
                var rt = new RenderTexture(size.x, size.y, 24);
                camera.targetTexture = rt;
                Boot.Instance.UpdateCameraFramingForAspect((float)size.x / size.y);
                Boot.Instance.Board.SnapCamera();
                Router.SetSafeAreaOverride(new Rect(0f, 0f, narrow ? 320f / 360f : 1f, 1f));
                Router.ForceRebuildForRender(size.x, size.y);
                yield return null;
                Canvas.ForceUpdateCanvases();
                Rect card = ScreenRect(Router.TargetingDemo.Root, camera);
                Assert.IsTrue(Router.TargetingDemo.IsVisible);
                Assert.IsFalse(card.Overlaps(ScreenRect(Router.DraftHud.LevelPillRect, camera)), "header " + size);
                Assert.IsFalse(card.Overlaps(ScreenRect((RectTransform)Router.DraftHud.PauseButton.transform, camera)), "pause " + size);
                Assert.IsFalse(card.Overlaps(ScreenRect((RectTransform)Router.DraftHud.FightButton.transform, camera)), "Fight " + size);
                for (int i = 0; i < BoardGeometry.BoardSlotCount; i++)
                {
                    GameObject tile = GameObject.Find("EnemyCell_" + i);
                    Assert.IsNotNull(tile, "enemy tile " + i);
                    foreach (Renderer renderer in tile.GetComponentsInChildren<Renderer>())
                        if (renderer.enabled && renderer.gameObject.activeInHierarchy)
                            Assert.IsFalse(card.Overlaps(ScreenRect(renderer.bounds, camera)), "enemy tile " + i + " " + size);
                }
                for (int i = 0; i < session.CurrentNode.Enemies.Count; i++)
                {
                    Assert.IsTrue(Boot.Instance.Board.TryGetUnitVisual(FieldSim.EnemyIdStart + i, out UnitVisual visual));
                    foreach (Renderer renderer in visual.Root.GetComponentsInChildren<Renderer>())
                        if (renderer.enabled && renderer.gameObject.activeInHierarchy)
                            Assert.IsFalse(card.Overlaps(ScreenRect(renderer.bounds, camera)), "enemy unit " + i + " " + size);
                }
                camera.targetTexture = previous;
                Object.Destroy(rt);
            }
            Router.SetSafeAreaOverride(null);
        }

        private static Rect ScreenRect(RectTransform rect, Camera camera)
        {
            var corners = new Vector3[4]; rect.GetWorldCorners(corners);
            return ScreenRect(corners, camera);
        }

        private static Rect ScreenRect(Bounds bounds, Camera camera)
        {
            var points = new Vector3[8];
            for (int i = 0; i < 8; i++)
                points[i] = new Vector3((i & 1) == 0 ? bounds.min.x : bounds.max.x,
                    (i & 2) == 0 ? bounds.min.y : bounds.max.y,
                    (i & 4) == 0 ? bounds.min.z : bounds.max.z);
            return ScreenRect(points, camera);
        }

        private static Rect ScreenRect(Vector3[] points, Camera camera)
        {
            Vector2 lower = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 upper = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            foreach (Vector3 point in points)
            {
                Vector2 screen = camera.WorldToScreenPoint(point);
                lower = Vector2.Min(lower, screen); upper = Vector2.Max(upper, screen);
            }
            return Rect.MinMaxRect(lower.x, lower.y, upper.x, upper.y);
        }

        [UnityTest]
        public IEnumerator NarrowScreen_RimsAndCardTakeNoExtraTouches()
        {
            Router.SetSafeAreaOverride(new Rect(0f, 0f, 320f / 360f, 1f));
            GameSession session = Open(6);
            yield return null;
            PlaceRanged(session);
            Router.ForceRebuildForRender(Screen.width, Screen.height);
            yield return null;

            var card = new Vector3[4];
            var fight = new Vector3[4];
            Router.TargetingDemo.Root.GetWorldCorners(card);
            ((RectTransform)Router.DraftHud.FightButton.transform).GetWorldCorners(fight);
            Assert.Greater(card[0].y, fight[1].y, "the card is above Fight");
            foreach (UnityEngine.UI.Graphic g in Router.Ftue.Root.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
                Assert.IsFalse(g.raycastTarget, g.name + " must not take touches");
            Router.SetSafeAreaOverride(null);
        }
    }
}
