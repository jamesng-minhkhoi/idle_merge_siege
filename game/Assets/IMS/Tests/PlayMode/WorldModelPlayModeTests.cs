using System.Collections;
using System.Collections.Generic;
using IMS.App;
using IMS.Domain;
using IMS.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace IMS.Tests.PlayMode
{
    public sealed class WorldModelPlayModeTests
    {
        [Test]
        public void AllUnitIds_HaveModelsWithRequiredChildren()
        {
            ContentCatalog catalog = Boot.LoadCatalogFromResources();
            Assert.IsNotNull(catalog, "Content catalog must load from Resources/Content.");
            Assert.GreaterOrEqual(catalog.Units.Count, 12);

            for (int i = 0; i < catalog.Units.Count; i++)
            {
                UnitDef unit = catalog.Units[i];
                string error;
                bool ok = ModelUnitFactory.ValidateUnitModel(unit, out error);
                Assert.IsTrue(ok, error);
            }
        }

        [Test]
        public void AllFortRules_HaveModelsWithRequiredChildren()
        {
            FortRule[] rules = new FortRule[]
            {
                FortRule.GATE,
                FortRule.RUNE,
                FortRule.TWIN,
                FortRule.LIVING,
                FortRule.CRYSTAL
            };

            for (int i = 0; i < rules.Length; i++)
            {
                string error;
                bool ok = ModelFortFactory.ValidateFortModel(rules[i], out error);
                Assert.IsTrue(ok, error);
            }
        }

        [Test]
        public void AllAudioCues_LoadFromResources()
        {
            var go = new GameObject("AudioTest");
            try
            {
                AudioService audio = go.AddComponent<AudioService>();
                audio.Initialize(new SettingsStore(usePlayerPrefs: false));

                string missing;
                bool ok = audio.HasAllRequiredClips(out missing);
                Assert.IsTrue(ok, "Missing audio clip: " + missing);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [UnityTest]
        public IEnumerator FullL1AndL10Run_WithModels_HasNoErrors()
        {
            bool prevPainted = PaintedLook.Enabled;
            PaintedLook.Enabled = false;
            ContentCatalog catalog = Boot.LoadCatalogFromResources();
            Assert.IsNotNull(catalog, "Content catalog must load from Resources/Content.");

            var rootGo = new GameObject("WorldRunTest");
            var canvasGo = new GameObject("TestCanvas", typeof(Canvas));
            canvasGo.transform.SetParent(rootGo.transform, false);

            var board = new BoardView3D(rootGo.transform, new ModelUnitFactory(), new ModelFortFactory());
            var labels = new WorldLabelsOverlay(canvasGo.transform);
            var text = new TextService("en");
            var playback = new BattlePlaybackController(board, labels, text);
            var clock = new ManualClock(1_700_000_000L);

            try
            {
                // Run L001 (merge + deploy + battle + siege).
                var s1 = new GameSession(catalog, clock);
                Assert.IsTrue(s1.OpenScout("L001").Success);
                Assert.IsTrue(s1.EnterDraft().Success);
                Assert.IsTrue(s1.MoveOrMerge(CellRef.Reserve(1), CellRef.Reserve(0)).Success);
                Assert.IsTrue(s1.MoveOrMerge(CellRef.Reserve(0), CellRef.Board(1)).Success);
                Assert.IsTrue(s1.StartBattle().Success);
                RunPlaybackToEnd(playback, board, s1, reducedMotion: false);
                Assert.AreEqual(GameState.Result, s1.State);
                Assert.IsNotNull(s1.LastBattleResult);
                yield return null;

                // Run L010 (Rune Citadel).
                var progress = new ProgressState(0);
                for (int lvl = 1; lvl <= 9; lvl++)
                {
                    progress.BestStars["L" + lvl.ToString("D3")] = 2;
                    progress.BestPercent["L" + lvl.ToString("D3")] = 100;
                }
                var s10 = new GameSession(catalog, clock, progress);
                Assert.IsTrue(s10.OpenScout("L010").Success);
                Faction pref = SeedDeriver.GetRunePreferredFaction(s10.CurrentNode.Seed);
                s10.SelectPacks(new Faction[] { pref });
                Assert.IsTrue(s10.EnterDraft().Success);
                for (int i = 0; i < 6 && s10.CurrentDraft.Credits > 0; i++)
                {
                    s10.BuyOffer(0);
                }
                Assert.IsTrue(s10.StartBattle().Success);
                RunPlaybackToEnd(playback, board, s10, reducedMotion: false);
                Assert.AreEqual(GameState.Result, s10.State);
                Assert.IsNotNull(s10.LastBattleResult);
                yield return null;

                Assert.LessOrEqual(board.AliveParticleCount, BoardView3D.MaxParticles);
            }
            finally
            {
                board.Dispose();
                Object.Destroy(rootGo);
                PaintedLook.Enabled = prevPainted;
            }
        }

        [UnityTest]
        public IEnumerator EveryUnit_ShowsItsRankParts()
        {
            ContentCatalog catalog = Boot.LoadCatalogFromResources();
            var rootGo = new GameObject("RankPartsTest");
            var factory = new ModelUnitFactory();
            try
            {
                foreach (UnitDef unit in catalog.Units)
                {
                    for (int tier = 1; tier <= 3; tier++)
                    {
                        UnitVisual v = factory.Create(rootGo.transform, unit, tier, TeamSide.Player);
                        if (v.UsesIms3d)
                        {
                            // Approved 3D look: rank is shown only by that many stars on a centred plate, no rings.
                            Assert.IsNull(v.Tier2Rim, unit.Id + " has no rim in 3D");
                            Assert.IsTrue(v.RankPlate != null && v.RankPlate.activeInHierarchy, unit.Id + " plate, rank " + tier);
                            Assert.AreEqual(0f, v.RankPlate.transform.localPosition.x, 0.01f, unit.Id + " plate centred");
                            int stars = 0;
                            float starX = 0f;
                            foreach (SpriteRenderer star in v.RankPlateStars)
                            {
                                if (star == null || !star.gameObject.activeInHierarchy || !star.enabled || star.sprite == null) continue;
                                stars++;
                                starX += star.transform.localPosition.x;
                            }
                            Assert.AreEqual(tier, stars, unit.Id + " stars, rank " + tier);
                            Assert.AreEqual(0f, starX, 0.01f, unit.Id + " stars centred");
                            continue;
                        }
                        AssertDrawn(v.Tier2Rim, tier >= 2, unit.Id + " rim, rank " + tier);
                        AssertDrawn(v.Tier2Trim, tier >= 2, unit.Id + " trim, rank " + tier);
                        AssertDrawn(v.Tier3Crown, tier >= 3, unit.Id + " crown, rank " + tier);
                        AssertDrawn(v.Tier3Crest, tier >= 3, unit.Id + " crest, rank " + tier);
                    }
                }
                yield return null;
            }
            finally
            {
                Object.Destroy(rootGo);
            }
        }

        private static void AssertDrawn(GameObject part, bool expected, string what)
        {
            Assert.IsNotNull(part, what);
            Renderer r = part.GetComponent<Renderer>();
            Assert.IsNotNull(r, what);
            Assert.AreEqual(expected, part.activeInHierarchy && r.enabled, what);
        }

        [UnityTest]
        public IEnumerator ReducedMotionPath_SkipsHopsShakesAndKnockback()
        {
            bool prevPainted = PaintedLook.Enabled;
            PaintedLook.Enabled = false;
            ContentCatalog catalog = Boot.LoadCatalogFromResources();
            Assert.IsNotNull(catalog);
            UnitDef e02 = catalog.GetUnit("E02");
            Assert.IsNotNull(e02);

            var rootGo = new GameObject("ReducedMotionTest");
            var board = new BoardView3D(rootGo.transform, new ModelUnitFactory(), new ModelFortFactory());

            try
            {
                Vector3 pos = board.GetPlayerCellPosition(CellRef.Board(1));
                UnitVisual vis = board.ShowUnit(1, e02, 2, TeamSide.Player, pos);
                board.SetFort(FortRule.GATE);

                board.TriggerDropSquash(1, reducedMotion: true);
                board.TriggerUnitHop(1, reducedMotion: true);
                board.TriggerUnitAttackLunge(1, Vector3.forward, reducedMotion: true);
                board.TriggerUnitHit(1, Vector3.back, reducedMotion: true);
                board.TickAnimations(0.04f, reducedMotion: true);

                if (vis.ModelRoot != null)
                {
                    Assert.AreEqual(Vector3.zero, vis.ModelRoot.localPosition, "Reduced motion must not hop, lunge, or knock back.");
                    Assert.AreEqual(Vector3.one * vis.BaseScale, vis.ModelRoot.localScale, "Reduced motion must not squash or breathe.");
                }

                // Victory under reduced motion opens doors immediately.
                board.TriggerSiegeVictory(reducedMotion: true);
                Assert.AreEqual(1f, board.FortVisual.DoorOpenAmount, 0.001f);

                // Defeat under reduced motion fades grey without tipping/sinking.
                board.SetUnitAlive(1, false);
                board.TickAnimations(0.20f, reducedMotion: true);
                if (vis.ModelRoot != null)
                {
                    Assert.AreEqual(Vector3.zero, vis.ModelRoot.localPosition, "Reduced motion death must not sink.");
                }
                yield return null;
            }
            finally
            {
                board.Dispose();
                Object.Destroy(rootGo);
                PaintedLook.Enabled = prevPainted;
            }
        }

        private static void RunPlaybackToEnd(BattlePlaybackController playback, BoardView3D board, GameSession session, bool reducedMotion)
        {
            playback.BeginFromSession(session);
            int guard = 0;
            while ((session.State == GameState.Field || session.State == GameState.Siege) && guard++ < 150)
            {
                if (!playback.IsActive)
                {
                    playback.BeginFromSession(session);
                }
                playback.StepOne(session, reducedMotion, null, null);
                board.TickAnimations(0.05f, reducedMotion);
            }
        }
    }
}
