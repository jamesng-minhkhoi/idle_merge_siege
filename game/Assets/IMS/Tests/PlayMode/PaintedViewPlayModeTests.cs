using System.Collections;
using IMS.App;
using IMS.Domain;
using IMS.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace IMS.Tests.PlayMode
{
    public sealed class PaintedViewPlayModeTests
    {
        private bool _prevPainted;

        [SetUp]
        public void SetUp()
        {
            _prevPainted = PaintedLook.Enabled;
            PaintedLook.Enabled = true;
        }

        [TearDown]
        public void TearDown()
        {
            PaintedLook.Enabled = _prevPainted;
        }

        [UnityTest]
        public IEnumerator EverySlotPosition_ProjectsInsideItsPaintedTile()
        {
            var rootGo = new GameObject("PaintedSlotProjectionTest");
            var board = new BoardView3D(rootGo.transform);
            try
            {
                float[] aspects = new float[] { 9f / 21f, 9f / 19.5f, 9f / 16f, 3f / 4f };
                for (int a = 0; a < aspects.Length; a++)
                {
                    board.UpdateCameraFraming(aspects[a]);
                    PaintedField pf = board.PaintedField;
                    Assert.IsNotNull(pf, "PaintedField must exist when PaintedLook.Enabled is true.");

                    for (int s = 0; s < BoardGeometry.BoardSlotCount; s++)
                    {
                        Vector3 enemyPos = board.GetEnemySlotPosition(s);
                        Vector2 enemyImg = pf.GroundWorldToImage(enemyPos);
                        Assert.IsTrue(pf.IsImagePointInEnemyTile(enemyImg, s),
                            "Enemy slot " + s + " at aspect " + aspects[a] + " projected to " + enemyImg + " outside its painted tile.");

                        CellRef pc = CellRef.Board(s);
                        Vector3 playerPos = board.GetPlayerCellPosition(pc);
                        Vector2 playerImg = pf.GroundWorldToImage(playerPos);
                        Assert.IsTrue(pf.IsImagePointInPlayerCell(playerImg, pc),
                            "Player slot " + s + " at aspect " + aspects[a] + " projected to " + playerImg + " outside its painted tile.");
                    }

                    for (int r = 0; r < BoardGeometry.ReserveSlotCount; r++)
                    {
                        CellRef rc = CellRef.Reserve(r);
                        Vector3 resPos = board.GetPlayerCellPosition(rc);
                        Vector2 resImg = pf.GroundWorldToImage(resPos);
                        Assert.IsTrue(pf.IsImagePointInPlayerCell(resImg, rc),
                            "Reserve " + r + " at aspect " + aspects[a] + " projected to " + resImg + " outside its reserve patch.");
                    }
                }
                yield return null;
            }
            finally
            {
                board.Dispose();
                Object.Destroy(rootGo);
            }
        }

        [UnityTest]
        public IEnumerator TappingTileCenter_ReturnsThatCell()
        {
            var rootGo = new GameObject("PaintedHitTest");
            var board = new BoardView3D(rootGo.transform);
            try
            {
                board.UpdateCameraFraming(board.Camera.aspect);
                PaintedField pf = board.PaintedField;

                for (int s = 0; s < BoardGeometry.BoardSlotCount; s++)
                {
                    Vector2 centerNorm = pf.GetPlayerTile(s).Center();
                    Vector3 world = pf.ImageToGroundWorld(centerNorm);
                    Vector3 sp = board.Camera.WorldToScreenPoint(world);
                    CellRef hit;
                    bool ok = board.ScreenPointToCell(new Vector2(sp.x, sp.y), out hit);
                    Assert.IsTrue(ok, "Tap on center of player tile " + s + " must hit.");
                    Assert.AreEqual(CellRef.Board(s), hit, "Tap on center of player tile " + s + " returned wrong cell.");
                }

                for (int r = 0; r < BoardGeometry.ReserveSlotCount; r++)
                {
                    Vector2 centerNorm = r == 0 ? pf.ActiveSpec.Reserve0 : pf.ActiveSpec.Reserve1;
                    Vector3 world = pf.ImageToGroundWorld(centerNorm);
                    Vector3 sp = board.Camera.WorldToScreenPoint(world);
                    CellRef hit;
                    bool ok = board.ScreenPointToCell(new Vector2(sp.x, sp.y), out hit);
                    Assert.IsTrue(ok, "Tap on center of reserve patch " + r + " must hit.");
                    Assert.AreEqual(CellRef.Reserve(r), hit, "Tap on center of reserve patch " + r + " returned wrong cell.");
                }
                yield return null;
            }
            finally
            {
                board.Dispose();
                Object.Destroy(rootGo);
            }
        }

        [UnityTest]
        public IEnumerator LowerUnit_IsDrawnInFront()
        {
            ContentCatalog catalog = Boot.LoadCatalogFromResources();
            Assert.IsNotNull(catalog);
            UnitDef e01 = catalog.GetUnit("E01");
            UnitDef f01 = catalog.GetUnit("F01");
            Assert.IsNotNull(e01);
            Assert.IsNotNull(f01);

            var rootGo = new GameObject("PaintedSortOrderTest");
            var board = new BoardView3D(rootGo.transform);
            try
            {
                UnitVisual upperEnemy = board.ShowUnit(100, e01, 1, TeamSide.Enemy, board.GetEnemySlotPosition(5));
                UnitVisual lowerEnemy = board.ShowUnit(101, e01, 1, TeamSide.Enemy, board.GetEnemySlotPosition(1));
                UnitVisual upperPlayer = board.ShowUnit(1, f01, 1, TeamSide.Player, board.GetPlayerCellPosition(CellRef.Board(1)));
                UnitVisual lowerPlayer = board.ShowUnit(2, f01, 1, TeamSide.Player, board.GetPlayerCellPosition(CellRef.Board(5)));

                board.TickAnimations(0.02f, reducedMotion: false);

                Assert.IsTrue(upperEnemy.UsesPainted && lowerEnemy.UsesPainted && upperPlayer.UsesPainted && lowerPlayer.UsesPainted,
                    "Existing E01 and F01 pictures must load as painted visuals.");

                Assert.Greater(lowerEnemy.BodyRenderer.sortingOrder, upperEnemy.BodyRenderer.sortingOrder,
                    "Lower enemy row must be drawn in front of upper enemy row.");
                Assert.Greater(upperPlayer.BodyRenderer.sortingOrder, lowerEnemy.BodyRenderer.sortingOrder,
                    "Player front row must be drawn in front of enemy front row.");
                Assert.Greater(lowerPlayer.BodyRenderer.sortingOrder, upperPlayer.BodyRenderer.sortingOrder,
                    "Lower player row must be drawn in front of upper player row.");

                // Must never exceed UI Canvas sortingOrder (100).
                Assert.Less(lowerPlayer.BodyRenderer.sortingOrder, 0);

                // Both sides use the exact same camera-facing rotation (never mirrored).
                Assert.Greater(upperEnemy.ModelRoot.localScale.x, 0f);
                Assert.Greater(upperPlayer.ModelRoot.localScale.x, 0f);
                Assert.Less(Quaternion.Angle(upperEnemy.ModelRoot.localRotation, upperPlayer.ModelRoot.localRotation), 20f,
                    "Player and enemy painted units must keep the same facing without mirroring.");
                yield return null;
            }
            finally
            {
                board.Dispose();
                Object.Destroy(rootGo);
            }
        }

        [UnityTest]
        public IEnumerator MissingUnitPicture_FallsBackTo3DModelWithOneWarning()
        {
            var rootGo = new GameObject("PaintedFallbackTest");
            var factory = new PaintedUnitFactory();
            try
            {
                TextAsset campaign = Resources.Load<TextAsset>("Content/campaign");
                TextAsset units = Resources.Load<TextAsset>("Content/units");
                TextAsset forts = Resources.Load<TextAsset>("Content/forts");
                TextAsset economy = Resources.Load<TextAsset>("Content/economy");
                TextAsset fixedOffers = Resources.Load<TextAsset>("Content/fixed_offers");
                Assert.IsNotNull(units);
                string extraUnit = "{\"id\":\"Z99\",\"faction\":\"Ember\",\"name\":\"Missing Test\",\"role\":\"Melee\",\"hp\":10,\"attack\":2,\"range\":1,\"ability\":\"Test\",\"silhouette\":\"Test\"},";
                string patchedUnits = units.text.Replace("\"units\": [", "\"units\": [" + extraUnit);
                if (patchedUnits == units.text)
                {
                    patchedUnits = units.text.Replace("\"units\":[", "\"units\":[" + extraUnit);
                }
                ContentCatalog patchedCatalog = ContentLoader.LoadFromJsonStrings(
                    campaign.text,
                    patchedUnits,
                    forts.text,
                    economy.text,
                    fixedOffers != null ? fixedOffers.text : null,
                    "v1");
                UnitDef missing = patchedCatalog.GetUnit("Z99");
                Assert.IsNotNull(missing);

                LogAssert.Expect(LogType.Warning, "[PaintedUnitFactory] Missing painted picture for unit 'Z99'; falling back to 3D model.");
                UnitVisual first = factory.Create(rootGo.transform, missing, 1, TeamSide.Player);
                Assert.IsNotNull(first);
                Assert.IsFalse(first.UsesPainted, "Missing unit picture must fall back rather than rendering a painted quad.");

                // Second request for the same missing id must not log a second warning.
                UnitVisual second = factory.Create(rootGo.transform, missing, 2, TeamSide.Enemy);
                Assert.IsNotNull(second);
                Assert.IsFalse(second.UsesPainted);
                yield return null;
            }
            finally
            {
                Object.Destroy(rootGo);
            }
        }

        [UnityTest]
        public IEnumerator PaintedField_ShowsSideExtensionsOnlyWhenWiderThanPicture()
        {
            var rootGo = new GameObject("PaintedAspectExtensionsTest");
            var board = new BoardView3D(rootGo.transform);
            try
            {
                PaintedField pf = board.PaintedField;
                board.UpdateCameraFraming(9f / 19.5f);
                Assert.IsTrue(pf.SkyExtension.activeSelf);
                Assert.IsTrue(pf.GrassExtension.activeSelf);
                Assert.IsFalse(pf.LeftSideExtension.activeSelf);
                Assert.IsFalse(pf.RightSideExtension.activeSelf);

                board.UpdateCameraFraming(3f / 4f);
                Assert.IsTrue(pf.SkyExtension.activeSelf);
                Assert.IsTrue(pf.GrassExtension.activeSelf);
                Assert.IsTrue(pf.LeftSideExtension.activeSelf);
                Assert.IsTrue(pf.RightSideExtension.activeSelf);
                yield return null;
            }
            finally
            {
                board.Dispose();
                Object.Destroy(rootGo);
            }
        }
    }
}
