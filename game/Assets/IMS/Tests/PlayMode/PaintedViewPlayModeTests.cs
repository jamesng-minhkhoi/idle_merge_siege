using System.Collections;
using System.Collections.Generic;
using IMS.App;
using IMS.Domain;
using IMS.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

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
        public IEnumerator QA07_ScoutSlotsReserveRailAndTutorialPortrait()
        {
            GameRouter router = CreateTestRouter(out GameObject rootGo, out BoardView3D board, out GameSession session);
            var rt = new RenderTexture(540, 1200, 24);
            board.Camera.targetTexture = rt;
            try
            {
                foreach (NodeDef n in session.Catalog.Nodes)
                    if (n.Level < 5) session.Progress.BestStars[n.Id] = 3;
                session.ReturnToMap();
                Assert.IsTrue(session.OpenScout("L005").Success);
                router.RefreshAll();
                router.ForceRebuildForRender(540, 1200);
                Transform[] all = router.Canvas.GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < BoardGeometry.BoardSlotCount; i++)
                {
                    Transform empty = System.Array.Find(all, t => t.name == "EnemyEmpty_" + i);
                    Assert.IsNotNull(empty, "Scout must show every slot");
                    Assert.IsTrue(empty.gameObject.activeInHierarchy);
                    Transform enemy = System.Array.Find(all, t => t.name == "Enemy_" + i);
                    Assert.IsNotNull(enemy);
                    bool expected = false;
                    foreach (EnemySpawnDef e in session.CurrentNode.Enemies)
                        if (e.Slot == i)
                        {
                            expected = true;
                            int stars = 0;
                            foreach (Transform child in enemy)
                                if (child.name.StartsWith("TierStar") && child.gameObject.activeSelf) stars++;
                            Assert.AreEqual(e.Tier, stars);
                        }
                    Assert.AreEqual(expected, enemy.gameObject.activeInHierarchy, "Scout must preserve actual enemy positions");
                    if (expected) Assert.Less(Vector3.Distance(empty.position, enemy.position), .01f);
                }
                Transform front = System.Array.Find(all, t => t.name == "EnemyEmpty_0");
                Transform back = System.Array.Find(all, t => t.name == "EnemyEmpty_4");
                Assert.Greater(back.position.y, front.position.y, "Back row is above front row");

                session.ReturnToMap();
                Assert.IsTrue(session.OpenScout("L001").Success);
                session.EnterDraft();
                router.RefreshAll();
                router.ForceRebuildForRender(540, 1200);
                router.DraftHud.PlaceBench(board.Camera, board);
                Transform rail = router.DraftHud.Root.Find("Frame_rail");
                Assert.IsNotNull(rail);
                Assert.IsFalse(rail.GetComponent<Image>().enabled, "Occupied units cannot be behind the full rail");
                Assert.IsTrue(rail.Find("ReserveRailClip0").gameObject.activeSelf, "Bottom trim remains visible");
                for (int i = 0; i < 2; i++)
                    Assert.IsFalse(router.DraftHud.Root.Find("BenchSlot" + i).GetComponent<Image>().enabled);
                session.MoveOrMerge(CellRef.Reserve(0), CellRef.Reserve(1));
                session.MoveOrMerge(CellRef.Reserve(1), CellRef.Board(1));
                router.RefreshAll();
                router.DraftHud.PlaceBench(board.Camera, board);
                Assert.IsTrue(rail.GetComponent<Image>().enabled, "Empty reserve uses original full rail");
                for (int i = 0; i < 2; i++)
                    Assert.IsTrue(router.DraftHud.Root.Find("BenchSlot" + i).GetComponent<Image>().enabled);

                session.ReturnToMap();
                OpenLevel3Draft(session);
                Transform hand = System.Array.Find(all, t => t.name == "Hand");
                Assert.IsNotNull(hand);

                // Replay of a completed L3 whose one-time card was already confirmed: nothing
                // repeats on entry. (The separate idle hint may still appear after its delay.)
                Assert.AreEqual(3, session.Progress.BestStars[session.CurrentNode.Id]);
                session.TutorialState[TargetingDemoCard.SeenKey(3)] = true;
                router.RefreshAll();
                router.ForceRebuildForRender(540, 1200);
                router.Tick(1f);
                Assert.IsFalse(router.TargetingDemo.IsVisible, "A confirmed card does not repeat");
                Assert.IsFalse(hand.gameObject.activeInHierarchy, "No tutorial hand on entering a replay");

                // First time at L3 (only this tutorial flag is reset): the card comes first, then the hand.
                session.TutorialState.Remove(TargetingDemoCard.SeenKey(3));
                router.RefreshAll();
                router.Tick(12f);
                Assert.IsTrue(router.TargetingDemo.IsVisible);
                Assert.IsFalse(hand.gameObject.activeInHierarchy, "The hand waits for the card");
                router.TargetingDemo.DismissButton.onClick.Invoke();
                Assert.IsFalse(router.TargetingDemo.IsVisible);
                router.ForceRebuildForRender(540, 1200);
                router.Tick(12f);
                Assert.IsTrue(hand.gameObject.activeInHierarchy);

                // L3 has one unit type, so exactly one real card is on show.
                Assert.AreEqual(1, session.CurrentDraft.Offers.Count);
                Assert.IsTrue(router.DraftHud.GetOfferRect(0).gameObject.activeInHierarchy);
                for (int i = 1; i < 3; i++)
                    Assert.IsFalse(router.DraftHud.GetOfferRect(i).gameObject.activeInHierarchy);
                RectTransform portrait = router.DraftHud.GetOfferPortraitRect(0);
                Vector2 tip = RectTransformUtility.WorldToScreenPoint(board.Camera, hand.position);
                Vector2 center = RectTransformUtility.WorldToScreenPoint(board.Camera, portrait.TransformPoint(portrait.rect.center));
                Assert.Less(Vector2.Distance(center, tip), 15f, "The tutorial fingertip targets the unit portrait");
                yield return null;
            }
            finally
            {
                board.Camera.targetTexture = null;
                Object.Destroy(rt);
                router.Dispose();
                board.Dispose();
                Object.Destroy(rootGo);
            }
        }

        [UnityTest]
        public IEnumerator ScoutPackButtons_RespectUnlockLimitReplacementAndRecruitPool()
        {
            GameRouter router = CreateTestRouter(out GameObject rootGo, out BoardView3D board, out GameSession session);
            try
            {
                foreach (NodeDef n in session.Catalog.Nodes)
                    if(n.Level<=24) session.Progress.BestStars[n.Id]=3;
                session.ReturnToMap();
                Assert.IsTrue(session.OpenScout("L020").Success);
                router.RefreshAll();
                Assert.IsFalse(UnlockRules.IsPackUnlocked(Faction.Frost,20));
                router.GetScoutPackButton(2).onClick.Invoke();
                CollectionAssert.AreEquivalent(new[]{Faction.Ember},session.SelectedPacks);
                session.ReturnToMap();
                Assert.IsTrue(session.OpenScout("L021").Success);
                Assert.AreEqual(2,session.CurrentNode.PackLimit);
                router.RefreshAll();
                router.GetScoutPackButton(1).onClick.Invoke();
                CollectionAssert.AreEquivalent(new[]{Faction.Ember,Faction.Grove},session.SelectedPacks);
                Faction replaced=session.SelectedPacks[0];
                Faction kept=session.SelectedPacks[1];
                router.GetScoutPackButton(2).onClick.Invoke();
                CollectionAssert.AreEquivalent(new[]{kept,Faction.Frost},session.SelectedPacks);
                Assert.IsFalse(new List<Faction>(session.SelectedPacks).Contains(replaced));
                router.GetScoutPackButton(2).onClick.Invoke();
                CollectionAssert.AreEquivalent(new[]{kept},session.SelectedPacks);
                router.GetScoutPackButton((int)kept).onClick.Invoke();
                CollectionAssert.AreEquivalent(new[]{kept},session.SelectedPacks,"Cannot deselect the last faction");
                Assert.IsTrue(router.ScoutStartButton.interactable);
                router.GetScoutPackButton(2).onClick.Invoke();
                router.ScoutStartButton.onClick.Invoke();
                Assert.AreEqual(GameState.Draft,session.State);
                CollectionAssert.AreEquivalent(new[]{kept,Faction.Frost},session.CurrentDraft.ChosenPacks);
                foreach(string id in session.CurrentDraft.Offers)
                    Assert.Contains(session.Catalog.GetUnit(id).Faction,new List<Faction>(session.CurrentDraft.ChosenPacks));
                foreach(string node in new[]{"L022","L023","L024"})
                {
                    session.ReturnToMap();
                    Assert.IsTrue(session.OpenScout(node).Success);
                    router.RefreshAll();
                    router.GetScoutPackButton(0).onClick.Invoke();
                    CollectionAssert.AreEquivalent(new[]{Faction.Ember},session.SelectedPacks);
                    Assert.IsTrue(router.ScoutStartButton.interactable);
                }
                yield return null;
            }
            finally
            {
                router.Dispose();
                board.Dispose();
                Object.Destroy(rootGo);
            }
        }

        [UnityTest]
        public IEnumerator PaintedFortVictory_KeepsBrokenDoorsAndLossResets()
        {
            var rootGo = new GameObject("PaintedFortCaptureRegression");
            var board = new BoardView3D(rootGo.transform);
            try
            {
                board.SetPlayfieldVisible(true);
                foreach(bool reduced in new[]{true,false})
                {
                    board.SetFort(FortRule.RUNE,10);
                    board.SetGateProgress(10,12);
                    Assert.AreEqual(2,board.PaintedField.GetGateStage(0));
                    Assert.AreEqual(2,board.PaintedField.GetGateStage(1));
                    board.TriggerSiegeVictory(reduced);
                    if(!reduced)
                        for(int i=0;i<100;i++) board.TickAnimations(.05f,false);
                    Assert.AreEqual(1f,board.FortVisual.DoorOpenAmount,.001f);
                    Assert.IsTrue(board.FortVisual.FlagCaptured);
                    Assert.AreEqual(2,board.PaintedField.GetGateStage(0),"Captured painted fort must not visually close doors");
                    Assert.AreEqual(2,board.PaintedField.GetGateStage(1));
                    board.SetFortClosedForLoss();
                    Assert.AreEqual(0f,board.FortVisual.DoorOpenAmount,.001f);
                    Assert.IsFalse(board.FortVisual.FlagCaptured);
                    Assert.AreEqual(0,board.PaintedField.GetGateStage(0));
                    Assert.AreEqual(0,board.PaintedField.GetGateStage(1));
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
        public IEnumerator LegacyFallbackBases_CenterOnPaintedCellsAndScaleByRank()
        {
            var rootGo = new GameObject("PaintedFallbackAlignmentTest");
            var board = new BoardView3D(rootGo.transform);
            var catalog = Boot.LoadCatalogFromResources();
            try
            {
                board.SetPlayfieldVisible(true);
                int checkedCases = 0;
                string[] ids = { "E04", "G04", "F03", "F04" };
                foreach (float aspect in new[]{9f/21f,9f/19.5f,9f/16f,3f/4f})
                {
                    board.UpdateCameraFraming(aspect);
                    PaintedField pf = board.PaintedField;
                    foreach (string id in ids)
                    foreach (TeamSide side in new[]{TeamSide.Player,TeamSide.Enemy})
                    foreach (int slot in new[]{0,3,4,7})
                    {
                        float lastWidth=0f;
                        for(int tier=1;tier<=3;tier++)
                        {
                            var cell=CellRef.Board(slot);
                            Vector3 p=side==TeamSide.Player?board.GetPlayerCellPosition(cell):board.GetEnemySlotPosition(slot);
                            var u=board.ShowUnit(991,catalog.GetUnit(id),tier,side,p);
                            board.TickAnimations(.25f,true);
                            if(u.UsesPainted || u.UsesIms3d) {board.ClearUnits();continue;}
                            Assert.IsTrue(u.UsesModel,id+" must have real fallback model");
                            var tile=side==TeamSide.Player?pf.GetPlayerTile(slot):pf.GetEnemyTile(slot);
                            Vector3 centre=pf.ImageToGroundWorld(tile.Center());
                            Bounds bb=u.BaseRenderer.bounds;
                            float w=side==TeamSide.Player?pf.GetPlayerCellWorldWidth(cell):pf.GetEnemyTileWorldWidth(slot);
                            Assert.Less(Vector3.Distance(u.Root.transform.position,p),.001f,id+" logical root shifted");
                            Assert.Less(new Vector2(bb.center.x-centre.x,bb.center.z-centre.z).magnitude,.015f,id+" physical base off centre");
                            Assert.LessOrEqual(bb.size.x,w*.91f,id+" base too wide");
                            Assert.LessOrEqual(u.TeamRingRenderer.bounds.size.x,w*.91f,id+" team ring too wide");
                            foreach(GameObject rank in new[]{u.Tier2Rim,u.Tier3Crown})
                                if(rank!=null && rank.activeSelf)
                                    foreach(Renderer rr in rank.GetComponentsInChildren<Renderer>())
                                        Assert.LessOrEqual(rr.bounds.size.x,w*.95f,id+" rank ornament too wide");
                            Assert.GreaterOrEqual(bb.size.x+0.001f,lastWidth,id+" higher rank shrinks");
                            lastWidth=bb.size.x;
                            Assert.Greater(u.GetWorldLabelPosition().y,u.GetWorldFootPosition().y,id+" invalid label anchor");
                            checkedCases++;
                            board.ClearUnits();
                        }
                    }
                }
                Assert.Greater(checkedCases,0,"Expected current build to exercise at least one legacy fallback.");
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

        [UnityTest]
        public IEnumerator PaintedTray_CoversFromFieldBottomToScreenBottom_AtAllAspects()
        {
            var sizes = new Vector2Int[]
            {
                new Vector2Int(540, 1260), // 9:21
                new Vector2Int(540, 1170), // 9:19.5
                new Vector2Int(540, 960),  // 9:16
                new Vector2Int(768, 1024)  // 3:4
            };

            GameRouter router = CreateTestRouter(out GameObject rootGo, out BoardView3D board, out GameSession session);
            try
            {
                OpenLevel3Draft(session);
                router.RefreshAll();
                RectTransform canvasRt = (RectTransform)router.Canvas.transform;

                for (int i = 0; i < sizes.Length; i++)
                {
                    var rt = new RenderTexture(sizes[i].x, sizes[i].y, 16);
                    board.Camera.targetTexture = rt;
                    try
                    {
                        float aspect = (float)sizes[i].x / sizes[i].y;
                        board.UpdateCameraFraming(aspect);
                        router.ForceRebuildForRender(sizes[i].x, sizes[i].y);
                        yield return null;
                        router.ForceRebuildForRender(sizes[i].x, sizes[i].y);

                        Rect canvasRect = canvasRt.rect;
                        Rect draftTray = GetLocalBounds(router.DraftHud.TrayRect, canvasRt);
                        Rect battleTray = GetLocalBounds(router.BattleHud.TrayRect, canvasRt);

                        Assert.AreEqual(canvasRect.xMin, draftTray.xMin, 2f, "Draft tray left edge must reach screen left at " + sizes[i]);
                        Assert.AreEqual(canvasRect.xMax, draftTray.xMax, 2f, "Draft tray right edge must reach screen right at " + sizes[i]);
                        Assert.AreEqual(canvasRect.yMin, draftTray.yMin, 2f, "Draft tray bottom must reach screen bottom at " + sizes[i]);
                        Assert.AreEqual(canvasRect.yMin + PaintedField.TrayLogicalHeight, draftTray.yMax, 2f,
                            "Draft tray top must sit at TrayLogicalHeight above screen bottom at " + sizes[i]);

                        Assert.AreEqual(canvasRect.xMin, battleTray.xMin, 2f, "Battle tray left edge must reach screen left at " + sizes[i]);
                        Assert.AreEqual(canvasRect.xMax, battleTray.xMax, 2f, "Battle tray right edge must reach screen right at " + sizes[i]);
                        Assert.AreEqual(canvasRect.yMin, battleTray.yMin, 2f, "Battle tray bottom must reach screen bottom at " + sizes[i]);
                        Assert.AreEqual(canvasRect.yMin + PaintedField.TrayLogicalHeight, battleTray.yMax, 2f,
                            "Battle tray top must sit at TrayLogicalHeight above screen bottom at " + sizes[i]);

                        // Lower edge of visible painted field (py = 0.97) must meet or tuck behind tray top (no gap).
                        Vector3 fieldBottomWorld = board.PaintedField.ImageToGroundWorld(new Vector2(0.5f, 0.97f));
                        Vector2 fieldBottomSp = board.Camera.WorldToScreenPoint(fieldBottomWorld);
                        Vector2 fieldBottomLocal;
                        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, fieldBottomSp, board.Camera, out fieldBottomLocal);
                        Assert.LessOrEqual(fieldBottomLocal.y, draftTray.yMax + 2.5f,
                            "No gap allowed between painted field bottom and tray top at " + sizes[i]);
                    }
                    finally
                    {
                        board.Camera.targetTexture = null;
                        Object.Destroy(rt);
                    }
                }
            }
            finally
            {
                router.Dispose();
                board.Dispose();
                Object.Destroy(rootGo);
            }
        }

        [UnityTest]
        public IEnumerator PaintedDraftTray_CardsAndFightButton_DoNotOverlap_AndMeetMinTouchSize()
        {
            GameRouter router = CreateTestRouter(out GameObject rootGo, out BoardView3D board, out GameSession session);
            var rt = new RenderTexture(540, 1170, 16);
            board.Camera.targetTexture = rt;
            try
            {
                OpenLevel3Draft(session);
                board.UpdateCameraFraming(9f / 19.5f);
                router.RefreshAll();
                router.ForceRebuildForRender(540, 1170);
                yield return null;
                router.ForceRebuildForRender(540, 1170);

                RectTransform canvasRt = (RectTransform)router.Canvas.transform;
                Assert.IsNotNull(router.DraftBattleButton);
                Assert.IsNotNull(router.GetOfferButton(0));
                Assert.IsNotNull(router.GetOfferButton(1));
                Assert.IsNotNull(router.GetOfferButton(2));

                Rect r0 = GetLocalBounds(router.DraftHud.GetOfferRect(0), canvasRt);
                Rect r1 = GetLocalBounds(router.DraftHud.GetOfferRect(1), canvasRt);
                Rect r2 = GetLocalBounds(router.DraftHud.GetOfferRect(2), canvasRt);
                Rect rFight = GetLocalBounds((RectTransform)router.DraftBattleButton.transform, canvasRt);
                Rect rCredits = GetLocalBounds(router.DraftHud.CreditsPillRect, canvasRt);
                Rect rPause = GetLocalBounds((RectTransform)router.DraftHud.PauseButton.transform, canvasRt);

                Rect[] touchTargets = new Rect[] { r0, r1, r2, rFight, rPause };
                for (int i = 0; i < touchTargets.Length; i++)
                {
                    Assert.GreaterOrEqual(touchTargets[i].width, 44f, "Touch target " + i + " width must be >= 44 logical.");
                    Assert.GreaterOrEqual(touchTargets[i].height, 44f, "Touch target " + i + " height must be >= 44 logical.");
                }

                Rect[] trayItems = new Rect[] { r0, r1, r2, rFight, rCredits };
                for (int i = 0; i < trayItems.Length; i++)
                {
                    for (int j = i + 1; j < trayItems.Length; j++)
                    {
                        Rect a = ShrinkRect(trayItems[i], 0.5f);
                        Rect b = ShrinkRect(trayItems[j], 0.5f);
                        Assert.IsFalse(a.Overlaps(b), "Tray items " + i + " (" + a + ") and " + j + " (" + b + ") must not overlap.");
                    }
                }

                for (int i = 0; i < 3; i++)
                {
                    Text[] texts = router.DraftHud.GetOfferRect(i).GetComponentsInChildren<Text>(true);
                    bool foundName = false;
                    for (int t = 0; t < texts.Length; t++)
                    {
                        if (texts[t].gameObject.name == "Name")
                        {
                            foundName = true;
                            Assert.GreaterOrEqual(texts[t].resizeTextMinSize, 11, "Offer card name min font size must be >= 11 logical.");
                            Assert.GreaterOrEqual(texts[t].fontSize, 11, "Offer card name font size must be >= 11 logical.");
                        }
                    }
                    Assert.IsTrue(foundName, "Offer card " + i + " must contain a Name label.");
                }
            }
            finally
            {
                board.Camera.targetTexture = null;
                Object.Destroy(rt);
                router.Dispose();
                board.Dispose();
                Object.Destroy(rootGo);
            }
        }

        [UnityTest]
        public IEnumerator PaintedUnitBars_StarsEqualTier_AndHidesFullHpInDraft()
        {
            var rootGo = new GameObject("PaintedUnitBarsTest");
            var board = new BoardView3D(rootGo.transform);
            var canvasGo = new GameObject("TestCanvas");
            canvasGo.transform.SetParent(rootGo.transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = board.Camera;
            var bars = new UnitBars(canvasGo.transform);
            try
            {
                Camera cam = board.Camera;
                Vector3 upper = board.GetEnemySlotPosition(5);
                Vector3 mid = board.GetEnemySlotPosition(1);
                Vector3 lower = board.GetPlayerCellPosition(CellRef.Board(5));

                // Draft mode at full HP: star count equals tier, full HP bars hidden.
                bars.BeginFrame(draft: true);
                bars.PlaceUnitBar(cam, upper, Faction.Ember, 1, 100, 100, 0, isEnemy: true, tileLogicalWidth: 60f);
                bars.PlaceUnitBar(cam, mid, Faction.Grove, 2, 100, 100, 0, isEnemy: true, tileLogicalWidth: 60f);
                bars.PlaceUnitBar(cam, lower, Faction.Frost, 3, 100, 100, 0, isEnemy: false, tileLogicalWidth: 60f);
                bars.EndFrame();

                Assert.AreEqual(3, bars.ActiveCount);
                Assert.AreEqual(1, bars.GetActiveStarCount(0));
                Assert.AreEqual(2, bars.GetActiveStarCount(1));
                Assert.AreEqual(3, bars.GetActiveStarCount(2));
                Assert.IsFalse(bars.IsActiveHpBarVisible(0));
                Assert.IsFalse(bars.IsActiveHpBarVisible(1));
                Assert.IsFalse(bars.IsActiveHpBarVisible(2));

                // Lower row draws above upper row (greater sibling index).
                Assert.Greater(bars.GetActiveEntryRect(2).GetSiblingIndex(), bars.GetActiveEntryRect(1).GetSiblingIndex());
                Assert.Greater(bars.GetActiveEntryRect(1).GetSiblingIndex(), bars.GetActiveEntryRect(0).GetSiblingIndex());

                // Battle mode at full HP: HP bars visible, 60% of tile width.
                bars.BeginFrame(draft: false);
                bars.PlaceUnitBar(cam, lower, Faction.Frost, 2, 100, 100, 0, isEnemy: false, tileLogicalWidth: 60f);
                bars.EndFrame();
                Assert.AreEqual(2, bars.GetActiveStarCount(0));
                Assert.IsTrue(bars.IsActiveHpBarVisible(0));
                Assert.AreEqual(36f, bars.GetActiveHpBarRect(0).sizeDelta.x, 0.5f);

                // Reuse the same entry and tier across a model with a plate and one without.
                foreach (bool modelPlate in new[] { true, false })
                {
                    bars.BeginFrame(draft: false);
                    bars.PlaceUnitBar(cam, lower, Faction.Frost, 2, 70, 100, 3, false, hasRankPlate: modelPlate);
                    bars.EndFrame();
                    Assert.AreEqual(modelPlate ? 0 : 2, bars.GetActiveStarCount(0));
                    Assert.IsTrue(bars.GetActiveHpBarRect(0).gameObject.activeInHierarchy);
                    Assert.IsTrue(bars.GetActiveHpBarRect(0).Find("ShieldStrip").gameObject.activeInHierarchy);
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
        public IEnumerator UnitBars_FrontAndBackRanks_DoNotCollide()
        {
            var rootGo = new GameObject("UnitBarsRankTest");
            var board = new BoardView3D(rootGo.transform);
            var canvasGo = new GameObject("TestCanvas");
            canvasGo.transform.SetParent(rootGo.transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = board.Camera;
            var bars = new UnitBars(canvasGo.transform);
            try
            {
                Camera cam = board.Camera;
                yield return null;
                // Screen-space offsets in canvas units, so the case holds at any test resolution.
                System.Func<Vector3, float, Vector3> up = (world, units) =>
                {
                    Vector3 s = cam.WorldToScreenPoint(world);
                    s.y += units * canvas.scaleFactor;
                    return cam.ScreenToWorldPoint(s);
                };
                Vector3 frontFoot = board.GetPlayerCellPosition(CellRef.Board(5));
                Vector3 frontHead = up(frontFoot, 40f);
                Vector3 backFoot = up(frontFoot, 52f); // right where the front troop's bar would be

                foreach (bool backHasPlate in new[] { true, false })
                {
                    foreach (bool enemy in new[] { true, false })
                    {
                        bars.BeginFrame(draft: false);
                        bars.PlaceUnitBar(cam, frontHead, Faction.Frost, 3, 70, 100, 3, enemy, 60f, false, frontFoot);
                        bars.PlaceUnitBar(cam, up(backFoot, 40f), Faction.Ember, 2, 70, 100, 0, enemy, 60f, backHasPlate, backFoot);
                        bars.EndFrame();
                        bars.ReprojectAll(cam);

                        var space = (RectTransform)bars.Container;
                        Rect frontBar = GetLocalBounds(bars.GetActiveHpBarRect(0), space);
                        Rect frontRank = GetLocalBounds(bars.GetActiveRankRect(0), space);
                        Rect backRank = GetLocalBounds(bars.GetActiveRankRect(1), space);
                        Assert.IsFalse(frontRank.Overlaps(backRank), "ranks collide");
                        Assert.IsFalse(frontBar.Overlaps(backRank), "front health bar covers the rank behind");
                        Assert.Less(frontRank.center.y, frontBar.center.y, "rank stays on the base, bar above the head");
                        Assert.AreEqual(3, bars.GetActiveStarCount(0));
                        Assert.AreEqual(backHasPlate ? 0 : 2, bars.GetActiveStarCount(1));
                    }
                }
            }
            finally
            {
                board.Dispose();
                Object.Destroy(rootGo);
            }
        }

        [UnityTest]
        public IEnumerator PaintedDraftHint_DoesNotIntersectPaintedTiles_AtAllAspects()
        {
            var sizes = new Vector2Int[]
            {
                new Vector2Int(540, 1260), // 9:21
                new Vector2Int(540, 1170), // 9:19.5
                new Vector2Int(540, 960),  // 9:16
                new Vector2Int(768, 1024)  // 3:4
            };

            GameRouter router = CreateTestRouter(out GameObject rootGo, out BoardView3D board, out GameSession session);
            try
            {
                OpenLevel3Draft(session);
                router.RefreshAll();
                router.DraftHud.SetTip("tutorial.merge");
                RectTransform canvasRt = (RectTransform)router.Canvas.transform;

                for (int i = 0; i < sizes.Length; i++)
                {
                    var rt = new RenderTexture(sizes[i].x, sizes[i].y, 16);
                    board.Camera.targetTexture = rt;
                    try
                    {
                        float aspect = (float)sizes[i].x / sizes[i].y;
                        board.UpdateCameraFraming(aspect);
                        router.ForceRebuildForRender(sizes[i].x, sizes[i].y);
                        yield return null;
                        router.ForceRebuildForRender(sizes[i].x, sizes[i].y);

                        Rect hintRect = ShrinkRect(GetLocalBounds(router.DraftHud.TipStripRect, canvasRt), 0.5f);
                        PaintedField pf = board.PaintedField;
                        for (int s = 0; s < BoardGeometry.BoardSlotCount; s++)
                        {
                            Rect enemyTile = ProjectTileRect(pf.GetEnemyTile(s), pf, board.Camera, canvasRt);
                            Rect playerTile = ProjectTileRect(pf.GetPlayerTile(s), pf, board.Camera, canvasRt);
                            Assert.IsFalse(hintRect.Overlaps(enemyTile),
                                "Hint " + hintRect + " overlapped enemy tile " + s + " (" + enemyTile + ") at " + sizes[i]);
                            Assert.IsFalse(hintRect.Overlaps(playerTile),
                                "Hint " + hintRect + " overlapped player tile " + s + " (" + playerTile + ") at " + sizes[i]);
                        }
                    }
                    finally
                    {
                        board.Camera.targetTexture = null;
                        Object.Destroy(rt);
                    }
                }
            }
            finally
            {
                router.Dispose();
                board.Dispose();
                Object.Destroy(rootGo);
            }
        }

        [UnityTest]
        public IEnumerator PaintedUnits_DoNotShowTeamRing3DBase_AndPaintedUiFallbacksWork()
        {
            ContentCatalog catalog = Boot.LoadCatalogFromResources();
            UnitDef e01 = catalog.GetUnit("E01");
            UnitDef f01 = catalog.GetUnit("F01");
            var rootGo = new GameObject("PaintedNoRingTest");
            var board = new BoardView3D(rootGo.transform);
            try
            {
                UnitVisual ev = board.ShowUnit(100, e01, 1, TeamSide.Enemy, board.GetEnemySlotPosition(0));
                UnitVisual fv = board.ShowUnit(1, f01, 1, TeamSide.Player, board.GetPlayerCellPosition(CellRef.Board(0)));
                Assert.IsTrue(ev.UsesPainted && fv.UsesPainted);
                Assert.IsTrue(ev.TeamRingRenderer == null || !ev.TeamRingRenderer.enabled);
                Assert.IsTrue(fv.TeamRingRenderer == null || !fv.TeamRingRenderer.enabled);

                string[] uiParts = new string[]
                {
                    "btn_red", "btn_red_pressed", "btn_green", "btn_green_pressed",
                    "btn_play", "btn_play_pressed", "card", "card_chosen",
                    "tray", "pill_dark", "pause", "plate_scout",
                    "ic_coin", "ic_star", "ic_star_empty", "ic_ember",
                    "ic_grove", "ic_frost", "ic_swords", "ic_lock",
                    "ic_retry", "ic_speed1", "ic_speed2", "ic_plus"
                };
                for (int i = 0; i < uiParts.Length; i++)
                {
                    Sprite s = PaintedUi.Sprite(uiParts[i]);
                    Assert.IsNotNull(s, "PaintedUi.Sprite returned null for '" + uiParts[i] + "'.");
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
        public IEnumerator PaintedScreens_NoOldWoodenPartSpritesActive()
        {
            GameRouter router = CreateTestRouter(out GameObject rootGo, out BoardView3D board, out GameSession session);
            var rt = new RenderTexture(540, 960, 16);
            board.Camera.targetTexture = rt;
            try
            {
                Transform safeArea = router.Canvas.transform.Find("SafeArea");
                Assert.IsNotNull(safeArea);

                // Base Map
                router.RefreshAll();
                router.ForceRebuildForRender(540, 960);
                yield return null;
                AssertNoOldWoodenSprites(safeArea.Find("MapScreen"), "MapScreen", includeInactive: false);

                // Base Scout
                OpenLevel3Draft(session);
                NodeDef level3 = session.CurrentNode;
                Assert.IsNotNull(level3);
                session.ReturnToMap();
                Assert.IsTrue(session.OpenScout(level3.Id).Success);
                router.RefreshAll();
                router.ForceRebuildForRender(540, 960);
                yield return null;
                AssertNoOldWoodenSprites(safeArea.Find("ScoutScreen"), "ScoutScreen", includeInactive: false);

                // Result Win & Loss (verify every sprite inside both subtrees)
                Transform resultRoot = safeArea.Find("ResultScreen");
                Assert.IsNotNull(resultRoot);
                AssertNoOldWoodenSprites(resultRoot, "ResultScreen", includeInactive: true);

                // Overlay pages
                UiPage[] pages = new UiPage[]
                {
                    UiPage.Pause,
                    UiPage.Leave,
                    UiPage.Settings,
                    UiPage.Language,
                    UiPage.HelpOffer,
                    UiPage.IdleClaim,
                    UiPage.Unlock,
                    UiPage.Book,
                    UiPage.Looks,
                    UiPage.BuyLook
                };
                string[] pageRoots = new string[]
                {
                    "PauseScreen",
                    "LeaveScreen",
                    "SettingsScreen",
                    "LanguageScreen",
                    "HelpOfferScreen",
                    "IdleClaimScreen",
                    "UnlockScreen",
                    "BookScreen",
                    "BookScreen",
                    "BuyLookScreen"
                };

                for (int i = 0; i < pages.Length; i++)
                {
                    router.CloseAll();
                    string arg = pages[i] == UiPage.BuyLook ? "fort_crystal" : pages[i] == UiPage.Looks ? "looks" : pages[i] == UiPage.Book ? "troops" : null;
                    router.Open(pages[i], arg);
                    router.ForceRebuildForRender(540, 960);
                    yield return null;
                    Transform sr = safeArea.Find(pageRoots[i]);
                    Assert.IsNotNull(sr, "Missing screen root: " + pageRoots[i]);
                    AssertNoOldWoodenSprites(sr, pageRoots[i] + "(" + pages[i] + ")", includeInactive: false);
                }

                // Also verify all newly added PaintedUi fallback sprites load cleanly.
                string[] extraParts = new string[]
                {
                    "pill_dark_pressed", "pill_gold", "btn_back",
                    "medal_locked", "medal_open", "medal_done",
                    "toggle_on", "toggle_off", "ic_coins_pile", "ic_check",
                    "ic_arrow_right", "ic_sound", "ic_music", "ic_vibration",
                    "ic_motion", "ic_globe", "ic_settings", "ic_hourglass",
                    "ic_crown", "ic_shield_broken", "ic_fort", "ic_flag", "ic_leave"
                };
                for (int i = 0; i < extraParts.Length; i++)
                {
                    Assert.IsNotNull(PaintedUi.Sprite(extraParts[i]), "PaintedUi.Sprite returned null for '" + extraParts[i] + "'.");
                }
            }
            finally
            {
                board.Camera.targetTexture = null;
                Object.Destroy(rt);
                router.Dispose();
                board.Dispose();
                Object.Destroy(rootGo);
            }
        }

        [UnityTest]
        public IEnumerator Book_BackFromBuyLook_PreservesChosenTabAndCoins()
        {
            GameRouter router = CreateTestRouter(out GameObject root, out BoardView3D board, out GameSession session);
            try
            {
                router.Open(UiPage.Book, "troops");
                yield return null;
                Transform book = router.Canvas.transform.Find("SafeArea/BookScreen");
                Transform looks = System.Array.Find(book.GetComponentsInChildren<Transform>(true),
                    t => t.name == "LooksGroup");
                Assert.IsFalse(looks.gameObject.activeInHierarchy);
                string label = router.Localization.T("book.looks");
                UiButton tab = System.Array.Find(book.GetComponentsInChildren<UiButton>(),
                    b => b.Label != null && b.Label.text == label);
                Assert.IsNotNull(tab);
                tab.Button.onClick.Invoke();
                Assert.IsTrue(looks.gameObject.activeInHierarchy);
                int coins = session.Progress.Coins;
                router.Open(UiPage.BuyLook, "fort_crystal");
                router.Back();
                Assert.IsTrue(looks.gameObject.activeInHierarchy);
                Assert.AreEqual(coins, session.Progress.Coins);
                router.CloseAll();
                router.Open(UiPage.Book, "troops");
                Assert.IsFalse(looks.gameObject.activeInHierarchy);
            }
            finally
            {
                router.Dispose();
                board.Dispose();
                Object.Destroy(root);
            }
        }

        [UnityTest]
        public IEnumerator PaintedScreens_MainButtonVisibleOnScreen_AndAtLeast44Logical_AtAllAspects()
        {
            var sizes = new Vector2Int[]
            {
                new Vector2Int(540, 960),  // 9:16
                new Vector2Int(540, 1260), // 9:21
                new Vector2Int(768, 1024)  // 3:4
            };

            GameRouter router = CreateTestRouter(out GameObject rootGo, out BoardView3D board, out GameSession session);
            try
            {
                RectTransform canvasRt = (RectTransform)router.Canvas.transform;
                Transform safeArea = router.Canvas.transform.Find("SafeArea");
                Assert.IsNotNull(safeArea);

                for (int s = 0; s < sizes.Length; s++)
                {
                    Vector2Int sz = sizes[s];
                    var rt = new RenderTexture(sz.x, sz.y, 16);
                    board.Camera.targetTexture = rt;
                    try
                    {
                        board.UpdateCameraFraming((float)sz.x / sz.y);

                        // Map
                        router.CloseAll();
                        session.ReturnToMap();
                        router.RefreshAll();
                        router.ForceRebuildForRender(sz.x, sz.y);
                        yield return null;
                        AssertScreenMainButton(safeArea.Find("MapScreen"), "MapScreen", canvasRt, sz);

                        // Scout
                        OpenLevel3Draft(session);
                        NodeDef level3 = session.CurrentNode;
                        session.ReturnToMap();
                        session.OpenScout(level3.Id);
                        router.RefreshAll();
                        router.ForceRebuildForRender(sz.x, sz.y);
                        yield return null;
                        AssertButtonVisibleOnScreenAndMinSize(router.ScoutStartButton, canvasRt, "ScoutScreen.March", sz);

                        // Result win & loss
                        Transform resultRoot = safeArea.Find("ResultScreen");
                        SetResultSubtree(resultRoot, win: true);
                        router.ForceRebuildForRender(sz.x, sz.y);
                        yield return null;
                        AssertButtonVisibleOnScreenAndMinSize(router.ResultNextButton, canvasRt, "ResultScreen.Win.Next", sz);
                        SetResultSubtree(resultRoot, win: false);
                        router.ForceRebuildForRender(sz.x, sz.y);
                        yield return null;
                        AssertButtonVisibleOnScreenAndMinSize(router.ResultRetryButton, canvasRt, "ResultScreen.Loss.Retry", sz);
                        resultRoot.gameObject.SetActive(false);

                        // Pause
                        router.Open(UiPage.Pause);
                        router.ForceRebuildForRender(sz.x, sz.y);
                        yield return null;
                        AssertButtonVisibleOnScreenAndMinSize(router.PauseResumeButton, canvasRt, "PauseScreen.Resume", sz);

                        // Leave
                        router.Open(UiPage.Leave);
                        router.ForceRebuildForRender(sz.x, sz.y);
                        yield return null;
                        AssertScreenMainButton(safeArea.Find("LeaveScreen"), "LeaveScreen", canvasRt, sz);

                        // Settings
                        router.CloseAll();
                        router.Open(UiPage.Settings);
                        router.ForceRebuildForRender(sz.x, sz.y);
                        yield return null;
                        AssertButtonVisibleOnScreenAndMinSize(router.SettingsCloseButton, canvasRt, "SettingsScreen.Close", sz);

                        // Language (BackButton is its primary navigation button)
                        router.Open(UiPage.Language);
                        router.ForceRebuildForRender(sz.x, sz.y);
                        yield return null;
                        AssertFirstActiveButtonByName(safeArea.Find("LanguageScreen"), "btn_back", "LanguageScreen.Back", canvasRt, sz);

                        // HelpOffer
                        router.CloseAll();
                        router.Open(UiPage.HelpOffer);
                        router.ForceRebuildForRender(sz.x, sz.y);
                        yield return null;
                        AssertButtonVisibleOnScreenAndMinSize(router.HelpOfferShowMeButton, canvasRt, "HelpOfferScreen.ShowMe", sz);

                        // IdleClaim
                        router.CloseAll();
                        router.Open(UiPage.IdleClaim);
                        router.ForceRebuildForRender(sz.x, sz.y);
                        yield return null;
                        AssertScreenMainButton(safeArea.Find("IdleClaimScreen"), "IdleClaimScreen", canvasRt, sz);

                        // Unlock
                        router.CloseAll();
                        router.Open(UiPage.Unlock);
                        router.ForceRebuildForRender(sz.x, sz.y);
                        yield return null;
                        AssertButtonVisibleOnScreenAndMinSize(router.UnlockWelcomeButton, canvasRt, "UnlockScreen.Welcome", sz);

                        // Book (Looks tab shows main action button)
                        router.CloseAll();
                        router.Open(UiPage.Looks, "looks");
                        router.ForceRebuildForRender(sz.x, sz.y);
                        yield return null;
                        AssertScreenMainButton(safeArea.Find("BookScreen"), "BookScreen(Looks)", canvasRt, sz);

                        // BuyLook
                        router.CloseAll();
                        router.Open(UiPage.BuyLook, "fort_crystal");
                        router.ForceRebuildForRender(sz.x, sz.y);
                        yield return null;
                        AssertScreenMainButton(safeArea.Find("BuyLookScreen"), "BuyLookScreen", canvasRt, sz);
                    }
                    finally
                    {
                        board.Camera.targetTexture = null;
                        Object.Destroy(rt);
                    }
                }
            }
            finally
            {
                router.Dispose();
                board.Dispose();
                Object.Destroy(rootGo);
            }
        }

        [UnityTest]
        public IEnumerator PaintedScreens_TextsNotCut_InDeAndJa()
        {
            string[] langs = new string[] { "de", "ja" };
            GameRouter router = CreateTestRouter(out GameObject rootGo, out BoardView3D board, out GameSession session);
            var rt = new RenderTexture(540, 960, 16);
            board.Camera.targetTexture = rt;
            try
            {
                Transform safeArea = router.Canvas.transform.Find("SafeArea");
                Assert.IsNotNull(safeArea);

                for (int l = 0; l < langs.Length; l++)
                {
                    string lang = langs[l];
                    router.Localization.SetChoice(lang);

                    // Map
                    router.CloseAll();
                    session.ReturnToMap();
                    router.RefreshAll();
                    router.ForceRebuildForRender(540, 960);
                    yield return null;
                    AssertTextsNotCut(safeArea.Find("MapScreen"), "MapScreen", lang);

                    // Scout
                    OpenLevel3Draft(session);
                    NodeDef level3 = session.CurrentNode;
                    session.ReturnToMap();
                    session.OpenScout(level3.Id);
                    router.RefreshAll();
                    router.ForceRebuildForRender(540, 960);
                    yield return null;
                    AssertTextsNotCut(safeArea.Find("ScoutScreen"), "ScoutScreen", lang);

                    // Result Win & Loss
                    Transform resultRoot = safeArea.Find("ResultScreen");
                    SetResultSubtree(resultRoot, win: true);
                    router.ForceRebuildForRender(540, 960);
                    yield return null;
                    AssertTextsNotCut(resultRoot, "ResultScreen(Win)", lang);
                    SetResultSubtree(resultRoot, win: false);
                    router.ForceRebuildForRender(540, 960);
                    yield return null;
                    AssertTextsNotCut(resultRoot, "ResultScreen(Loss)", lang);
                    resultRoot.gameObject.SetActive(false);

                    // Overlay screens
                    UiPage[] pages = new UiPage[]
                    {
                        UiPage.Pause,
                        UiPage.Leave,
                        UiPage.Settings,
                        UiPage.Language,
                        UiPage.HelpOffer,
                        UiPage.IdleClaim,
                        UiPage.Unlock,
                        UiPage.Book,
                        UiPage.Looks,
                        UiPage.BuyLook
                    };
                    string[] pageRoots = new string[]
                    {
                        "PauseScreen",
                        "LeaveScreen",
                        "SettingsScreen",
                        "LanguageScreen",
                        "HelpOfferScreen",
                        "IdleClaimScreen",
                        "UnlockScreen",
                        "BookScreen",
                        "BookScreen",
                        "BuyLookScreen"
                    };

                    for (int i = 0; i < pages.Length; i++)
                    {
                        router.CloseAll();
                        string arg = pages[i] == UiPage.BuyLook ? "fort_crystal" : pages[i] == UiPage.Looks ? "looks" : pages[i] == UiPage.Book ? "troops" : null;
                        router.Open(pages[i], arg);
                        router.ForceRebuildForRender(540, 960);
                        yield return null;
                        AssertTextsNotCut(safeArea.Find(pageRoots[i]), pageRoots[i] + "(" + pages[i] + ")", lang);
                    }
                }
            }
            finally
            {
                board.Camera.targetTexture = null;
                Object.Destroy(rt);
                router.Dispose();
                board.Dispose();
                Object.Destroy(rootGo);
            }
        }

        private static readonly string[] ForbiddenLegacySprites = new string[]
        {
            "scene_table", "scene_cloth", "scene_tent",
            "container_map_cloth", "container_field_report", "container_victory_banner",
            "container_torn_pennant", "container_sand_timer", "container_trunk",
            "container_seal_rail", "container_marching_order", "container_chalk_slate",
            "container_mini_case", "container_crate", "container_purse",
            "container_scales", "container_seal_ring", "container_battle_banner",
            "container_tray_drawer", "btn_main_rest", "btn_main_pressed", "btn_main_disabled",
            "btn_tag_linen", "title_plaque_linen", "wax_tag_", "switch_strap_", "tag_nail",
            "pennant_", "scales_front_chains", "bit_scales_twine", "bit_map_terrain",
            "bit_map_flag", "bit_leave_diagram", "bit_help_chalk", "bit_scout_board",
            "bit_scout_seal_circle", "bit_contact_shadow", "bit_unlock_rays", "bit_nest_rim",
            "bit_check_badge", "bit_faction_disc", "bit_lock_icon", "bit_star_", "bit_motion",
            "icon_coin", "icon_credit", "icon_star_full", "icon_check", "icon_horn",
            "icon_lute", "icon_bell", "icon_speech", "icon_fort_node", "icon_faction_",
            "seal_seg_", "look_frame_amber", "look_banner_grove", "look_champion"
        };

        private static void AssertNoOldWoodenSprites(Transform root, string screenName, bool includeInactive)
        {
            Assert.IsNotNull(root, "Screen root missing: " + screenName);
            Image[] images = root.GetComponentsInChildren<Image>(includeInactive);
            for (int i = 0; i < images.Length; i++)
            {
                Image img = images[i];
                if (!img.enabled || img.sprite == null) continue;
                string sname = img.sprite.name;
                if (sname.EndsWith("_s", System.StringComparison.Ordinal))
                {
                    Assert.Fail(screenName + " uses legacy shadow sprite '" + sname + "' on '" + img.gameObject.name + "'.");
                }
                if (sname.StartsWith("unit_", System.StringComparison.Ordinal))
                {
                    Assert.Fail(screenName + " uses legacy troop sprite '" + sname + "' on '" + img.gameObject.name + "'.");
                }
                for (int f = 0; f < ForbiddenLegacySprites.Length; f++)
                {
                    if (sname.StartsWith(ForbiddenLegacySprites[f], System.StringComparison.Ordinal))
                    {
                        Assert.Fail(screenName + " uses forbidden legacy sprite '" + sname + "' on '" + img.gameObject.name + "'.");
                    }
                }
            }
        }

        private static void AssertScreenMainButton(Transform screenRoot, string screenName, RectTransform canvasRt, Vector2Int size)
        {
            AssertFirstActiveButtonByName(screenRoot, "btn_main_rest", screenName + ".Main", canvasRt, size);
        }

        private static void AssertFirstActiveButtonByName(Transform screenRoot, string goName, string label, RectTransform canvasRt, Vector2Int size)
        {
            Assert.IsNotNull(screenRoot, "Screen root missing for " + label);
            Button[] buttons = screenRoot.GetComponentsInChildren<Button>(false);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i].gameObject.name == goName && buttons[i].gameObject.activeInHierarchy)
                {
                    AssertButtonVisibleOnScreenAndMinSize(buttons[i], canvasRt, label, size);
                    return;
                }
            }
            Assert.Fail("Active button '" + goName + "' not found on " + label + " at " + size);
        }

        private static void AssertButtonVisibleOnScreenAndMinSize(Button btn, RectTransform canvasRt, string label, Vector2Int size)
        {
            Assert.IsNotNull(btn, "Button missing: " + label);
            Assert.IsTrue(btn.gameObject.activeInHierarchy, label + " must be active at " + size);
            Rect br = GetLocalBounds((RectTransform)btn.transform, canvasRt);
            Rect cr = canvasRt.rect;
            Assert.GreaterOrEqual(br.width, 44f, label + " width must be >= 44 logical at " + size + " (got " + br.width + ")");
            Assert.GreaterOrEqual(br.height, 44f, label + " height must be >= 44 logical at " + size + " (got " + br.height + ")");
            Assert.GreaterOrEqual(br.xMin, cr.xMin - 2f, label + " left edge off screen at " + size);
            Assert.LessOrEqual(br.xMax, cr.xMax + 2f, label + " right edge off screen at " + size);
            Assert.GreaterOrEqual(br.yMin, cr.yMin - 2f, label + " bottom edge off screen at " + size);
            Assert.LessOrEqual(br.yMax, cr.yMax + 2f, label + " top edge off screen at " + size);
        }

        private static void SetResultSubtree(Transform resultRoot, bool win)
        {
            resultRoot.gameObject.SetActive(true);
            Transform wt = resultRoot.Find("WinTop");
            Transform wb = resultRoot.Find("WinBottom");
            Transform wtr = resultRoot.Find("WinTray");
            Transform lt = resultRoot.Find("LossTop");
            Transform lb = resultRoot.Find("LossBottom");
            Transform ltr = resultRoot.Find("LossTray");
            if (wt != null) wt.gameObject.SetActive(win);
            if (wb != null) wb.gameObject.SetActive(win);
            if (wtr != null) wtr.gameObject.SetActive(win);
            if (lt != null) lt.gameObject.SetActive(!win);
            if (lb != null) lb.gameObject.SetActive(!win);
            if (ltr != null) ltr.gameObject.SetActive(!win);
        }

        private static void AssertTextsNotCut(Transform root, string screenName, string lang)
        {
            Assert.IsNotNull(root, "Screen root missing: " + screenName);
            Canvas.ForceUpdateCanvases();
            Text[] texts = root.GetComponentsInChildren<Text>(false);
            for (int i = 0; i < texts.Length; i++)
            {
                Text t = texts[i];
                if (!t.enabled || !t.gameObject.activeInHierarchy || string.IsNullOrEmpty(t.text)) continue;
                string stripped = t.text.Replace("\r", "").Replace("\n", "").Trim();
                if (stripped.Length <= 1) continue;
                Rect r = t.rectTransform.rect;
                if (r.width < 4f || r.height < 4f) continue;

                int visible = t.cachedTextGenerator.characterCountVisible;
                if (t.cachedTextGenerator.characterCount > 0 && visible < stripped.Length)
                {
                    Assert.Fail("[" + lang + "] Text cut on " + screenName + "/" + t.gameObject.name + ": '" + t.text + "' visible=" + visible + "/" + stripped.Length + " box=" + r.size);
                }
                if (t.horizontalOverflow == HorizontalWrapMode.Overflow && t.preferredWidth > r.width + 2f)
                {
                    Assert.Fail("[" + lang + "] Single-line text overflowed on " + screenName + "/" + t.gameObject.name + ": '" + t.text + "' prefW=" + t.preferredWidth + " boxW=" + r.width);
                }
            }
        }

        [UnityTest]
        public IEnumerator PaintedScreens_TextAndIconsOnPaper_MeetContrast45()
        {
            GameRouter router = CreateTestRouter(out GameObject rootGo, out BoardView3D board, out GameSession session);
            var rt = new RenderTexture(540, 960, 16);
            board.Camera.targetTexture = rt;
            try
            {
                RectTransform canvasRt = (RectTransform)router.Canvas.transform;
                Transform safeArea = router.Canvas.transform.Find("SafeArea");
                Assert.IsNotNull(safeArea);

                // Base Map
                router.CloseAll();
                session.ReturnToMap();
                router.RefreshAll();
                router.ForceRebuildForRender(540, 960);
                yield return null;
                AssertContrastOnPaper(safeArea.Find("MapScreen"), "MapScreen", canvasRt);

                // Base Scout
                OpenLevel3Draft(session);
                NodeDef level3 = session.CurrentNode;
                session.ReturnToMap();
                session.OpenScout(level3.Id);
                router.RefreshAll();
                router.ForceRebuildForRender(540, 960);
                yield return null;
                AssertContrastOnPaper(safeArea.Find("ScoutScreen"), "ScoutScreen", canvasRt);

                // Result Win & Loss
                Transform resultRoot = safeArea.Find("ResultScreen");
                SetResultSubtree(resultRoot, win: true);
                router.ForceRebuildForRender(540, 960);
                yield return null;
                AssertContrastOnPaper(resultRoot, "ResultScreen(Win)", canvasRt);
                SetResultSubtree(resultRoot, win: false);
                router.ForceRebuildForRender(540, 960);
                yield return null;
                AssertContrastOnPaper(resultRoot, "ResultScreen(Loss)", canvasRt);
                resultRoot.gameObject.SetActive(false);

                // Overlay screens (including Looks tab & IdleClaim where cream-on-cream bugs occurred)
                UiPage[] pages = new UiPage[]
                {
                    UiPage.Pause,
                    UiPage.Leave,
                    UiPage.Settings,
                    UiPage.Language,
                    UiPage.HelpOffer,
                    UiPage.IdleClaim,
                    UiPage.Unlock,
                    UiPage.Book,
                    UiPage.Looks,
                    UiPage.BuyLook
                };
                string[] pageRoots = new string[]
                {
                    "PauseScreen",
                    "LeaveScreen",
                    "SettingsScreen",
                    "LanguageScreen",
                    "HelpOfferScreen",
                    "IdleClaimScreen",
                    "UnlockScreen",
                    "BookScreen",
                    "BookScreen",
                    "BuyLookScreen"
                };

                for (int i = 0; i < pages.Length; i++)
                {
                    router.CloseAll();
                    string arg = pages[i] == UiPage.BuyLook ? "fort_crystal" : pages[i] == UiPage.Looks ? "looks" : pages[i] == UiPage.Book ? "troops" : null;
                    router.Open(pages[i], arg);
                    router.ForceRebuildForRender(540, 960);
                    yield return null;
                    AssertContrastOnPaper(safeArea.Find(pageRoots[i]), pageRoots[i] + "(" + pages[i] + ")", canvasRt);
                }
            }
            finally
            {
                board.Camera.targetTexture = null;
                Object.Destroy(rt);
                router.Dispose();
                board.Dispose();
                Object.Destroy(rootGo);
            }
        }

        [UnityTest]
        public IEnumerator PaintedMap_UsesCalmMeadowSmoothPath_AndFirstStopClearOfTray()
        {
            GameRouter router = CreateTestRouter(out GameObject rootGo, out BoardView3D board, out GameSession session);
            var rt = new RenderTexture(540, 960, 16);
            board.Camera.targetTexture = rt;
            try
            {
                RectTransform canvasRt = (RectTransform)router.Canvas.transform;
                router.CloseAll();
                session.ReturnToMap();
                router.RefreshAll();
                router.ForceRebuildForRender(540, 960);
                yield return null;

                Transform mapRoot = router.Canvas.transform.Find("SafeArea/MapScreen");
                Assert.IsNotNull(mapRoot);
                Assert.IsNull(mapRoot.Find("Background"), "MapScreen must not show the battle board Background.");

                RawImage mapBg = mapRoot.Find("MapBgTiled")?.GetComponent<RawImage>();
                Assert.IsNotNull(mapBg, "MapScreen must have MapBgTiled.");
                Assert.IsTrue(mapBg.gameObject.activeInHierarchy && mapBg.texture != null);

                Transform mapContent = mapRoot.Find("ClothArea/MapViewport/MapContent");
                Assert.IsNotNull(mapContent);
                Transform pathTr = mapContent.Find("SmoothMapPath");
                Assert.IsNotNull(pathTr, "MapScreen must have SmoothMapPath.");
                Assert.IsTrue(pathTr.gameObject.activeInHierarchy);

                Transform stop0 = mapContent.Find("FortSlot_0");
                Assert.IsNotNull(stop0);
                Assert.Less(pathTr.GetSiblingIndex(), stop0.GetSiblingIndex(), "SmoothMapPath must render underneath stops.");

                // Scroll fully to the bottom and confirm Stop 1 clears the bottom tray.
                ScrollRect sr = mapRoot.Find("ClothArea/MapViewport").GetComponent<ScrollRect>();
                sr.verticalNormalizedPosition = 0f;
                router.ForceRebuildForRender(540, 960);
                yield return null;

                Assert.IsNull(mapRoot.Find("Top/map.title"));
                RectTransform trayRt = (RectTransform)mapRoot.Find("Bottom/btn_main_rest");
                Assert.LessOrEqual(trayRt.rect.height, 56f);
                Rect trayBounds = GetLocalBounds(trayRt, canvasRt);
                Rect stopBounds = GetLocalBounds((RectTransform)stop0, canvasRt);
                Assert.GreaterOrEqual(stopBounds.yMin, trayBounds.yMax - 2f,
                    "First stop and its stars (" + stopBounds + ") must never lie under the tray (" + trayBounds + ").");
            }
            finally
            {
                board.Camera.targetTexture = null;
                Object.Destroy(rt);
                router.Dispose();
                board.Dispose();
                Object.Destroy(rootGo);
            }
        }

        [UnityTest]
        public IEnumerator PaintedSettingsButtons_AreSquare48x48GearPlate()
        {
            GameRouter router = CreateTestRouter(out GameObject rootGo, out BoardView3D board, out GameSession session);
            var rt = new RenderTexture(540, 960, 16);
            board.Camera.targetTexture = rt;
            try
            {
                RectTransform canvasRt = (RectTransform)router.Canvas.transform;
                Transform safeArea = router.Canvas.transform.Find("SafeArea");

                // Map
                router.CloseAll();
                session.ReturnToMap();
                router.RefreshAll();
                router.ForceRebuildForRender(540, 960);
                yield return null;
                AssertSquareGearSettingsButton(safeArea.Find("MapScreen"), "MapScreen", canvasRt);

                // Scout
                OpenLevel3Draft(session);
                NodeDef level3 = session.CurrentNode;
                session.ReturnToMap();
                session.OpenScout(level3.Id);
                router.RefreshAll();
                router.ForceRebuildForRender(540, 960);
                yield return null;
                AssertSquareGearSettingsButton(safeArea.Find("ScoutScreen"), "ScoutScreen", canvasRt);

                // Pause
                router.Open(UiPage.Pause);
                router.ForceRebuildForRender(540, 960);
                yield return null;
                AssertSquareGearSettingsButton(safeArea.Find("PauseScreen"), "PauseScreen", canvasRt);
            }
            finally
            {
                board.Camera.targetTexture = null;
                Object.Destroy(rt);
                router.Dispose();
                board.Dispose();
                Object.Destroy(rootGo);
            }
        }

        [UnityTest]
        public IEnumerator PaintedField_SkyGradientNoStreaks_AndGateBannerKeepsWood()
        {
            var rootGo = new GameObject("PaintedSkyAndGateTest");
            var board = new BoardView3D(rootGo.transform);
            try
            {
                board.UpdateCameraFraming(9f / 21f);
                PaintedField pf = board.PaintedField;
                Assert.IsNotNull(pf);

                Renderer skyRend = pf.SkyExtension.GetComponent<Renderer>();
                Vector2 skyScale = skyRend.sharedMaterial.GetTextureScale("_MainTex");
                Assert.Greater(skyScale.y, 0.5f, "Sky extension must use a vertical gradient, never a stretched single row.");
                Assert.IsNotNull(pf.SkyExtension.transform.parent.Find("SkyBlendStrip"), "SkyBlendStrip must exist for seamless sky blending.");

                pf.SetFortState(FortRule.RUNE, true);
                pf.SetFortPreferredGlow(Faction.Grove);
                Transform fortOverlays = pf.FieldQuad.transform.parent.parent.Find("FortOverlays");
                Assert.IsNotNull(fortOverlays);
                Transform oldGlow = fortOverlays.Find("PreferredGlow");
                Assert.IsNotNull(oldGlow);
                Assert.IsFalse(oldGlow.gameObject.activeSelf, "Wide PreferredGlow oval must stay disabled so wood never turns green.");

                Transform gateBanner = fortOverlays.Find("PreferredGateBanner");
                Assert.IsNotNull(gateBanner);
                Assert.IsTrue(gateBanner.gameObject.activeSelf, "Grove fort must colour only the banner cloth.");
                Assert.LessOrEqual(gateBanner.localScale.x, pf.FieldWorldWidth * 0.10f,
                    "Gate banner overlay must stay strictly within the cloth banner width so wood stays wood.");
                yield return null;
            }
            finally
            {
                board.Dispose();
                Object.Destroy(rootGo);
            }
        }

        [UnityTest]
        public IEnumerator PaintedStandInIcons_Are256PxWithMipmaps()
        {
            string[] icons = new string[] { "ic_hourglass", "ic_coins_pile", "ic_shield_broken", "ic_leave" };
            for (int i = 0; i < icons.Length; i++)
            {
                Sprite sp = PaintedUi.Sprite(icons[i]);
                Assert.IsNotNull(sp, "Sprite missing: " + icons[i]);
                if (sp.name.StartsWith("PaintedFallback_", System.StringComparison.Ordinal))
                {
                    Assert.AreEqual(256, sp.texture.width, icons[i] + " width must be 256 px.");
                    Assert.AreEqual(256, sp.texture.height, icons[i] + " height must be 256 px.");
                    Assert.Greater(sp.texture.mipmapCount, 1, icons[i] + " must have mipmaps enabled.");
                }
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator PaintedFullPages_UseFortHeaderOnly_NoTiles()
        {
            GameRouter router = CreateTestRouter(out GameObject rootGo, out BoardView3D board, out GameSession session);
            var rt = new RenderTexture(540, 960, 16);
            board.Camera.targetTexture = rt;
            try
            {
                Transform safeArea = router.Canvas.transform.Find("SafeArea");
                UiPage[] pages = new UiPage[]
                {
                    UiPage.Settings,
                    UiPage.Language,
                    UiPage.Book,
                    UiPage.Looks,
                    UiPage.BuyLook,
                    UiPage.Unlock,
                    UiPage.IdleClaim
                };
                string[] roots = new string[]
                {
                    "SettingsScreen",
                    "LanguageScreen",
                    "BookScreen",
                    "BookScreen",
                    "BuyLookScreen",
                    "UnlockScreen",
                    "IdleClaimScreen"
                };

                for (int i = 0; i < pages.Length; i++)
                {
                    router.CloseAll();
                    string arg = pages[i] == UiPage.BuyLook ? "fort_crystal" : pages[i] == UiPage.Looks ? "looks" : pages[i] == UiPage.Book ? "troops" : null;
                    router.Open(pages[i], arg);
                    router.ForceRebuildForRender(540, 960);
                    yield return null;

                    Transform sr = safeArea.Find(roots[i]);
                    Assert.IsNotNull(sr, "Missing screen: " + roots[i]);
                    Assert.IsNull(sr.Find("Background"), roots[i] + " must not show the full tiled board Background.");

                    Transform hdr = sr.Find("FortHeader");
                    Assert.IsNotNull(hdr, roots[i] + " must show FortHeader.");
                    Image hdrImg = hdr.GetComponent<Image>();
                    Assert.IsNotNull(hdrImg.sprite);
                    Assert.GreaterOrEqual(hdrImg.sprite.rect.y, hdrImg.sprite.texture.height * 0.70f,
                        roots[i] + " FortHeader sprite must crop strictly above the battle tiles.");
                }
            }
            finally
            {
                board.Camera.targetTexture = null;
                Object.Destroy(rt);
                router.Dispose();
                board.Dispose();
                Object.Destroy(rootGo);
            }
        }

        private static void AssertSquareGearSettingsButton(Transform screenRoot, string label, RectTransform canvasRt)
        {
            Assert.IsNotNull(screenRoot, "Missing screen: " + label);
            Transform btnTr = screenRoot.Find("Top/btn_settings");
            Assert.IsNotNull(btnTr, label + " must have square Top/btn_settings button.");
            Assert.IsTrue(btnTr.gameObject.activeInHierarchy);
            Rect r = GetLocalBounds((RectTransform)btnTr, canvasRt);
            Assert.AreEqual(48f, r.width, 1.5f, label + " settings button width must match pause plate (48).");
            Assert.AreEqual(48f, r.height, 1.5f, label + " settings button height must match pause plate (48).");
            Text txt = btnTr.GetComponentInChildren<Text>(false);
            Assert.IsNull(txt, label + " settings button must show gear icon, not word pill.");
        }

        private static void AssertContrastOnPaper(Transform screenRoot, string screenName, RectTransform canvasRt)
        {
            Assert.IsNotNull(screenRoot, "Missing screen: " + screenName);
            Canvas.ForceUpdateCanvases();

            var plates = new List<KeyValuePair<Rect, string>>();
            var graphics = screenRoot.GetComponentsInChildren<Graphic>(false);
            float paperLum = RelativeLuminance(PaintedUi.Paper);

            for (int i = 0; i < graphics.Length; i++)
            {
                Graphic g = graphics[i];
                if (!g.enabled || !g.gameObject.activeInHierarchy) continue;

                Image img = g as Image;
                if (img != null && img.sprite != null)
                {
                    string spName = img.sprite.name;
                    if (IsPlateSprite(spName))
                    {
                        Rect pRect = GetLocalBounds(img.rectTransform, canvasRt);
                        if (pRect.width > 4f && pRect.height > 4f)
                        {
                            plates.Add(new KeyValuePair<Rect, string>(pRect, spName));
                        }
                        continue;
                    }

                    // Check tinted monochrome arrows/icons drawn over paper.
                    if (spName.Contains("ic_arrow_right"))
                    {
                        Rect iconRect = GetLocalBounds(img.rectTransform, canvasRt);
                        string underIcon = FindTopmostPlate(plates, iconRect.center);
                        if (IsPaperPlate(underIcon))
                        {
                            float iconLum = RelativeLuminance(img.color);
                            float iconContrast = ContrastRatio(iconLum, paperLum);
                            Assert.GreaterOrEqual(iconContrast, 4.5f,
                                screenName + "/" + img.gameObject.name + " icon on paper (" + underIcon + ") contrast=" + iconContrast.ToString("F2") + " < 4.5.");
                        }
                    }
                    continue;
                }

                Text txt = g as Text;
                if (txt != null && !string.IsNullOrEmpty(txt.text) && !string.IsNullOrEmpty(txt.text.Trim()))
                {
                    Rect tRect = GetLocalBounds(txt.rectTransform, canvasRt);
                    if (tRect.width < 4f || tRect.height < 4f) continue;
                    string under = FindTopmostPlate(plates, tRect.center);
                    if (IsPaperPlate(under))
                    {
                        float textLum = RelativeLuminance(txt.color);
                        float contrast = ContrastRatio(textLum, paperLum);
                        Assert.GreaterOrEqual(contrast, 4.5f,
                            screenName + "/" + txt.gameObject.name + " ('" + txt.text + "') on paper (" + under + ") contrast=" + contrast.ToString("F2") + " < 4.5.");
                    }
                }
            }
        }

        private static bool IsPlateSprite(string spName)
        {
            return spName.Contains("card")
                || spName.Contains("plate_scout")
                || spName.Contains("pill_dark")
                || spName.Contains("pill_gold")
                || spName.Contains("btn_red")
                || spName.Contains("btn_green")
                || spName.Contains("btn_play")
                || spName.Contains("pack_")
                || spName.Contains("tray")
                || spName.Contains("map_stop_stone")
                || spName.Contains("map_stop_locked");
        }

        private static bool IsPaperPlate(string spName)
        {
            if (string.IsNullOrEmpty(spName)) return false;
            return spName.Contains("card") || spName.Contains("plate_scout");
        }

        private static string FindTopmostPlate(List<KeyValuePair<Rect, string>> plates, Vector2 pt)
        {
            for (int i = plates.Count - 1; i >= 0; i--)
            {
                if (plates[i].Key.Contains(pt)) return plates[i].Value;
            }
            return null;
        }

        private static float RelativeLuminance(Color c)
        {
            float r = Linearize(c.r);
            float g = Linearize(c.g);
            float b = Linearize(c.b);
            return 0.2126f * r + 0.7152f * g + 0.0722f * b;
        }

        private static float Linearize(float ch)
        {
            return ch <= 0.03928f ? (ch / 12.92f) : Mathf.Pow((ch + 0.055f) / 1.055f, 2.4f);
        }

        private static float ContrastRatio(float lumA, float lumB)
        {
            float lighter = Mathf.Max(lumA, lumB);
            float darker = Mathf.Min(lumA, lumB);
            return (lighter + 0.05f) / (darker + 0.05f);
        }

        private static GameRouter CreateTestRouter(out GameObject rootGo, out BoardView3D board, out GameSession session)
        {
            rootGo = new GameObject("PaintedUiRouterTest");
            board = new BoardView3D(rootGo.transform);
            ContentCatalog catalog = Boot.LoadCatalogFromResources();
            GameSession s = new GameSession(catalog, new SystemClock());
            session = s;
            var settings = new SettingsStore(usePlayerPrefs: false);
            var loc = new Localization(settings);
            var guide = new GuideController();
            return new GameRouter(rootGo.transform, board, loc, settings, guide, () => s, () => { });
        }

        private static void OpenLevel3Draft(GameSession session)
        {
            for (int i = 0; i < session.Catalog.Nodes.Count; i++)
            {
                NodeDef n = session.Catalog.Nodes[i];
                if (n.Level < 3)
                {
                    session.Progress.BestStars[n.Id] = 3;
                }
            }
            NodeDef level3 = null;
            for (int i = 0; i < session.Catalog.Nodes.Count; i++)
            {
                if (session.Catalog.Nodes[i].Level == 3)
                {
                    level3 = session.Catalog.Nodes[i];
                    break;
                }
            }
            Assert.IsNotNull(level3, "Campaign must contain level 3.");
            Assert.IsTrue(session.OpenScout(level3.Id).Success, "Failed to open scout for level 3.");
            var chosen = new List<Faction>();
            Faction[] all = new Faction[] { Faction.Ember, Faction.Grove, Faction.Frost };
            int limit = Mathf.Max(1, level3.PackLimit);
            for (int i = 0; i < all.Length && chosen.Count < limit; i++)
            {
                if (UnlockRules.IsPackUnlocked(all[i], level3.Level))
                {
                    chosen.Add(all[i]);
                }
            }
            if (chosen.Count > 0)
            {
                session.SelectPacks(chosen);
            }
            Assert.IsTrue(session.EnterDraft().Success, "Failed to enter draft for level 3.");
        }

        private static Rect GetLocalBounds(RectTransform rt, RectTransform space)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            float minX = float.MaxValue;
            float maxX = float.MinValue;
            float minY = float.MaxValue;
            float maxY = float.MinValue;
            for (int i = 0; i < 4; i++)
            {
                Vector3 local = space.InverseTransformPoint(corners[i]);
                if (local.x < minX) minX = local.x;
                if (local.x > maxX) maxX = local.x;
                if (local.y < minY) minY = local.y;
                if (local.y > maxY) maxY = local.y;
            }
            return Rect.MinMaxRect(minX, minY, maxX, maxY);
        }

        private static Rect ProjectTileRect(PaintedField.TileQuad q, PaintedField pf, Camera cam, RectTransform canvasRt)
        {
            Vector2[] pts = new Vector2[] { q.TL, q.TR, q.BR, q.BL };
            float minX = float.MaxValue;
            float maxX = float.MinValue;
            float minY = float.MaxValue;
            float maxY = float.MinValue;
            for (int i = 0; i < 4; i++)
            {
                Vector3 sp = cam.WorldToScreenPoint(pf.ImageToGroundWorld(pts[i]));
                Vector2 local;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, sp, cam, out local);
                if (local.x < minX) minX = local.x;
                if (local.x > maxX) maxX = local.x;
                if (local.y < minY) minY = local.y;
                if (local.y > maxY) maxY = local.y;
            }
            return Rect.MinMaxRect(minX, minY, maxX, maxY);
        }

        private static Rect ShrinkRect(Rect r, float pad)
        {
            return Rect.MinMaxRect(r.xMin + pad, r.yMin + pad, r.xMax - pad, r.yMax - pad);
        }
    }
}
