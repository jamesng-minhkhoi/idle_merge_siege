using IMS.App;
using IMS.Domain;
using IMS.View;
using NUnit.Framework;
using UnityEngine;

namespace IMS.Tests.PlayMode
{
    public sealed class LooksPlayModeTests
    {
        // These cases check the 3D world, which stays available behind PaintedLook.Enabled = false.
        [SetUp]
        public void UseModelWorld() { PaintedLook.Enabled = false; }

        [TearDown]
        public void RestoreLook() { PaintedLook.Enabled = true; }

        private static Color Tint(Renderer renderer)
        {
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            return block.isEmpty ? Color.white : block.GetColor("_Tint");
        }

        [TestCase("frame_amber")]
        [TestCase("banner_grove")]
        [TestCase("fort_crystal")]
        [TestCase("champion_skin")]
        [TestCase("all")]
        public void TwentyTogglesRestorePlayerAndLeaveEnemyAlone(string id)
        {
            var host = new GameObject("LooksTest");
            var board = new BoardView3D(host.transform);
            try
            {
                var catalog = Boot.LoadCatalogFromResources();
                var session = new GameSession(catalog, new ManualClock(1700000000), new ProgressState(2500));
                string[] looks = id == "all"
                    ? new[] { "frame_amber", "banner_grove", "fort_crystal", "champion_skin" }
                    : new[] { id };
                foreach (string look in looks) Assert.IsTrue(session.Buy(look).Success);
                board.SetFort(FortRule.RUNE, 10);
                board.SetFortPreferredFaction(Faction.Ember);
                var unit = catalog.GetUnit("E01");
                var player = board.ShowUnit(1, unit, 1, TeamSide.Player, board.GetPlayerCellPosition(CellRef.Board(1)));
                var enemy = board.ShowUnit(100, unit, 1, TeamSide.Enemy, board.GetEnemySlotPosition(1));
                var grove = host.transform.Find("BoardWorld3D/Playfield/GroveBanners");
                Assert.IsNotNull(grove.GetComponentInChildren<SpriteRenderer>(true).sprite);
                var stone = System.Array.Find(board.FortVisual.ModelRoot.GetComponentsInChildren<Renderer>(),
                    r => r.name == "fort_body");
                var gem = board.FortVisual.GemEmberRenderers[0];
                Color preferred = Tint(gem);
                Color body = Tint(player.BodyRenderer), ring = Tint(player.TeamRingRenderer), wall = Tint(stone);
                var enemies = enemy.Root.GetComponentsInChildren<Renderer>(true);
                Color[] original = System.Array.ConvertAll(enemies, Tint);
                int count = host.GetComponentsInChildren<Transform>(true).Length;
                for (int i = 0; i < 20; i++)
                {
                    bool on = i % 2 == 0;
                    foreach (string look in looks) Assert.IsTrue(session.Use(look, on).Success);
                    board.ApplyLooks(session.Progress);
                    board.TickAnimations(0.016f, false);
                    Assert.AreEqual(on && (id == "all" || id == "frame_amber"), Tint(player.TeamRingRenderer) != ring);
                    Assert.AreEqual(on && (id == "all" || id == "champion_skin"), Tint(player.BodyRenderer) != body);
                    Assert.AreEqual(on && (id == "all" || id == "fort_crystal"), Tint(stone) != wall);
                    Assert.AreEqual(on && (id == "all" || id == "banner_grove"), grove.gameObject.activeSelf);
                    Assert.AreEqual(preferred, Tint(gem));
                    CollectionAssert.AreEqual(original, System.Array.ConvertAll(enemies, Tint));
                    Assert.AreEqual(count, host.GetComponentsInChildren<Transform>(true).Length);
                }
            }
            finally
            {
                board.Dispose();
                Object.Destroy(host);
            }
        }
    }
}
