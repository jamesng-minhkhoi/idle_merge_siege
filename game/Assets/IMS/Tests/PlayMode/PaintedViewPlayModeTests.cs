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
                yield return null;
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
