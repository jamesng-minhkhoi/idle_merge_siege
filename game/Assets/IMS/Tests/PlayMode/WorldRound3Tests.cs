using IMS.App;
using IMS.Domain;
using IMS.View;
using NUnit.Framework;
using UnityEngine;

namespace IMS.Tests.PlayMode
{
    public sealed class WorldRound3Tests
    {
        private GameObject _host;
        private BoardView3D _board;
        private WorldLabelsOverlay _labels;
        private TextService _text;
        private BattlePlaybackController _playback;
        private ContentCatalog _catalog;

        // These cases check the 3D world, which stays available behind PaintedLook.Enabled = false.
        [SetUp]
        public void SetUp()
        {
            PaintedLook.Enabled = false;
            _host = new GameObject("WorldRound3TestHost");
            _catalog = Boot.LoadCatalogFromResources();
            Assert.IsNotNull(_catalog, "Content catalog must load from Resources.");
            _board = new BoardView3D(_host.transform);
            _text = new TextService("en");
            var canvasGo = new GameObject("TestCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(_host.transform, false);
            _labels = new WorldLabelsOverlay(canvasGo.transform);
            _playback = new BattlePlaybackController(_board, _labels, _text);
        }

        [TearDown]
        public void TearDown()
        {
            PaintedLook.Enabled = true;
            if (_board != null)
            {
                _board.Dispose();
                _board = null;
            }
            if (_host != null)
            {
                Object.DestroyImmediate(_host);
                _host = null;
            }
        }

        [TestCase("L001")]
        [TestCase("L010")]
        [TestCase("L024")]
        [TestCase("L035")]
        public void Fight_GlidesDownFromDisplayedDraftWithoutReversing(string id)
        {
            NodeDef node = _catalog.GetNode(id);
            _board.SetFort(node.Fort, node.Level);
            Camera camera = _board.Camera;
            Vector3 cell = _board.GetPlayerCellPosition(CellRef.Board(1));
            foreach (float offset in new[] { 0f, 0.28f })
            foreach (float aspect in new[] { 0.35f, 9f / 19.5f, 9f / 16f, 0.75f, 1.8f })
            {
                camera.aspect = aspect;
                _board.UpdateCameraFraming(aspect);
                _board.SetBattleView(false, true);
                // Exercise a displayed pose offset from the nominal draft framing.
                camera.transform.position += camera.transform.up * offset;
                float start = camera.WorldToViewportPoint(cell).y;
                _board.SetBattleView(true, false);
                Assert.AreEqual(start, camera.WorldToViewportPoint(cell).y, 0.00001f);
                float previous = start;
                for (int frame = 0; frame < 32; frame++)
                {
                    if (frame == 1) _board.TriggerCameraShake(0.06f);
                    _board.TickAnimations(1f / 60f, false);
                    float y = camera.WorldToViewportPoint(cell).y;
                    Assert.LessOrEqual(y, previous + 0.00001f);
                    Assert.Less(previous - y, 0.007f);
                    previous = y;
                }
                Assert.Less(previous, start - 0.05f);
            }
        }

        /// <summary>Crowded bars once restarted their own placement for ever and froze the game.</summary>
        [Test, Timeout(20000)]
        public void CrowdedHealthBars_AlwaysFindAPlace()
        {
            var bars = new UnitBars(_labels.Container);
            for (int round = 0; round < 400; round++)
            {
                bars.BeginFrame(false);
                for (int i = 0; i < 12; i++)
                    bars.PlaceUnitBar(_board.Camera, new Vector3(0.013f * i + 0.0037f * round, 0f, 0.011f * (i % 4) - 0.0029f * round),
                        Faction.Ember, 1, 10, 10, 0, false);
                bars.EndFrame();
            }
            Assert.AreEqual(12, bars.PoolSize);
        }

        [Test]
        public void TallUnitScales_StayAtOrAbove085_AndShrinkTallestUnits()
        {
            string[] ids = new string[] { "E01", "E02", "E03", "E04", "G01", "G02", "G03", "G04", "F01", "F02", "F03", "F04" };
            for (int i = 0; i < ids.Length; i++)
            {
                UnitDef unit = _catalog.GetUnit(ids[i]);
                Assert.IsNotNull(unit, "Missing unit " + ids[i]);
                float scale = ModelUnitFactory.GetUnitVisualScale(unit);
                Assert.GreaterOrEqual(scale, 0.85f, ids[i] + " must not scale below 0.85.");
                Assert.LessOrEqual(scale, 1.0f, ids[i] + " must not scale above 1.0.");
            }

            Assert.Less(ModelUnitFactory.GetUnitVisualScale(_catalog.GetUnit("F02")), 1.0f);
            Assert.Less(ModelUnitFactory.GetUnitVisualScale(_catalog.GetUnit("F04")), 1.0f);
            Assert.Less(ModelUnitFactory.GetUnitVisualScale(_catalog.GetUnit("G01")), 1.0f);
        }

        [Test]
        public void TeamRings_AndCoolMeadow_SeparateAtAGlance()
        {
            float playerLuma = ToyMaterialLibrary.PlayerRingColor.grayscale;
            float enemyLuma = ToyMaterialLibrary.EnemyRingColor.grayscale;
            Assert.Greater(playerLuma - enemyLuma, 0.5f, "Player ivory ring and enemy dark ring must have strong luminance contrast.");

            // Meadow must be cooler / lower saturation than bright Grove greens (green not overpowering red/blue).
            Color meadow = ToyMaterialLibrary.MeadowColor;
            float maxC = Mathf.Max(meadow.r, Mathf.Max(meadow.g, meadow.b));
            float minC = Mathf.Min(meadow.r, Mathf.Min(meadow.g, meadow.b));
            float sat = maxC > 0.001f ? (maxC - minC) / maxC : 0f;
            Assert.Less(sat, 0.35f, "Meadow rim must stay low-saturation so Grove troops pop.");

            Assert.IsNotNull(ToyMaterialLibrary.GetTeamRingMesh(true));
            Assert.IsNotNull(ToyMaterialLibrary.GetTeamRingMesh(false));
            Assert.IsNotNull(ToyMaterialLibrary.GetPlayerBannerMesh(true));
            Assert.IsNotNull(ToyMaterialLibrary.GetPlayerBannerMesh(false));
        }

        [Test]
        public void HitFeedback_UsesWarmTintAtMost012_NeverWhiteFlash()
        {
            UnitDef unit = _catalog.GetUnit("E02");
            UnitVisual visual = _board.ShowUnit(77, unit, 1, TeamSide.Player, _board.GetPlayerCellPosition(CellRef.Board(1)));
            _board.TriggerUnitHit(77, _board.GetEnemySlotPosition(1), reducedMotion: false);
            _board.TickAnimations(0.01f, reducedMotion: false);

            Assert.Greater(visual.SquashTimer, 0f, "Hit must trigger a short squash.");
            if (visual.UsesModel && visual.AllRenderers != null && visual.AllRenderers.Length > 0)
            {
                var block = new MaterialPropertyBlock();
                // The 3D troops keep their colour in _BaseColor of the first submesh; the older models use _Tint.
                if (visual.UsesIms3d) visual.AllRenderers[0].GetPropertyBlock(block, 0);
                else visual.AllRenderers[0].GetPropertyBlock(block);
                Assert.AreEqual(0f, block.GetFloat(ToyMaterialLibrary.FlashId), 0.001f, "Hit feedback must not flash pure white.");
                Color tint = block.GetColor(visual.UsesIms3d ? Shader.PropertyToID("_BaseColor") : ToyMaterialLibrary.TintId);
                Assert.LessOrEqual(Mathf.Abs(tint.r - 1f), 0.125f);
                Assert.LessOrEqual(Mathf.Abs(tint.b - 1f), 0.125f);
            }

            // After 0.8 s effects settle back to neutral.
            for (int i = 0; i < 16; i++)
            {
                _board.TickAnimations(0.05f, reducedMotion: false);
            }
            Assert.AreEqual(0f, visual.FlashTimer, 0.0001f);
            Assert.AreEqual(0f, visual.SquashTimer, 0.0001f);
        }

        [Test]
        public void ResultScene_Win_OpensGate_ShowsBannerAndSurvivorsOnly()
        {
            var clock = new ManualClock(1_700_000_000L);
            var progress = new ProgressState(0);
            for (int lvl = 1; lvl <= 5; lvl++)
            {
                string id = "L" + lvl.ToString("D3");
                progress.BestStars[id] = 3;
                progress.BestPercent[id] = 100;
            }
            var session = new GameSession(_catalog, clock, progress);
            Assert.IsTrue(session.OpenScout("L006").Success);
            Assert.IsTrue(session.EnterDraft().Success);
            for (int i = 0; i < 5 && session.CurrentDraft.Credits > 0; i++)
            {
                session.BuyOffer(0);
            }
            Assert.IsTrue(session.StartBattle().Success);
            session.AdvanceFromField();
            if (session.State == GameState.Siege)
            {
                session.AdvanceFromSiege();
            }
            Assert.AreEqual(GameState.Result, session.State);
            Assert.GreaterOrEqual(session.LastBattleResult.Stars, 2, "L006 full draft must win for win-scene check.");

            _playback.ShowResultScene(session);

            Assert.IsTrue(_board.IsPlayfieldVisible);
            Assert.IsNotNull(_board.FortVisual);
            Assert.IsTrue(_board.FortVisual.Root.activeSelf);
            if (_board.FortVisual.UsesModel)
            {
                Assert.AreEqual(1f, _board.FortVisual.DoorOpenAmount, 0.001f, "Win must open gate doors.");
                Assert.IsTrue(_board.FortVisual.FlagCaptured, "Win must raise player banner on fort.");
            }

            // No enemies shown, survivors only.
            for (int i = 0; i < session.CurrentNode.Enemies.Count; i++)
            {
                UnitVisual ev;
                Assert.IsFalse(_board.TryGetUnitVisual(FieldSim.EnemyIdStart + i, out ev) && ev.Root.activeSelf,
                    "No enemies may stand in the win result scene.");
            }
            Assert.AreEqual(session.LastBattleResult.LivingPlayers, _board.ActiveUnitCount);
        }

        [Test]
        public void ResultScene_Loss_ClosesGate_ShowsEnemiesOnly_NoPlayers()
        {
            var clock = new ManualClock(1_700_000_000L);
            var progress = new ProgressState(0);
            for (int lvl = 1; lvl <= 9; lvl++)
            {
                string id = "L" + lvl.ToString("D3");
                progress.BestStars[id] = 3;
                progress.BestPercent[id] = 100;
            }
            var session = new GameSession(_catalog, clock, progress);
            Assert.IsTrue(session.OpenScout("L010").Success);
            session.SelectPacks(new Faction[] { Faction.Grove });
            Assert.IsTrue(session.EnterDraft().Success);
            Assert.IsTrue(session.BuyOffer(0).Success);
            Assert.IsTrue(session.StartBattle().Success);
            session.AdvanceFromField();
            if (session.State == GameState.Siege)
            {
                session.AdvanceFromSiege();
            }
            Assert.AreEqual(GameState.Result, session.State);
            Assert.Less(session.LastBattleResult.Stars, 2, "Single Grove squad on L010 must lose for loss-scene check.");

            _playback.ShowResultScene(session);

            Assert.IsTrue(_board.IsPlayfieldVisible);
            Assert.IsNotNull(_board.FortVisual);
            Assert.IsTrue(_board.FortVisual.Root.activeSelf);
            if (_board.FortVisual.UsesModel)
            {
                Assert.AreEqual(0f, _board.FortVisual.DoorOpenAmount, 0.001f, "Loss must keep gate doors closed.");
                Assert.IsFalse(_board.FortVisual.FlagCaptured, "Loss must not raise player banner.");
            }

            // No player troops standing or lying on the field in loss scene.
            for (int i = 0; i < session.DeployedSquads.Count; i++)
            {
                UnitVisual pv;
                Assert.IsFalse(_board.TryGetUnitVisual(session.DeployedSquads[i].Id, out pv) && pv.Root.activeSelf,
                    "No player troops may remain in the loss result scene.");
            }
            Assert.Greater(_board.ActiveUnitCount, 0, "Remaining enemies must stand in the loss result scene.");
        }

        [Test]
        public void BattleHighlights_OpenAllBoardCells_AndRuneGemsStayVisibleWhenUnchosen()
        {
            NodeDef node = null;
            for (int i = 0; i < _catalog.Nodes.Count; i++)
            {
                if (_catalog.Nodes[i].Id == "L010")
                {
                    node = _catalog.Nodes[i];
                    break;
                }
            }
            Assert.IsNotNull(node);

            _board.ResetPlayerHighlights(node);
            _board.ResetPlayerHighlightsForBattle();

            GameObject locked4 = _host.transform.Find("BoardWorld3D/Playfield/PlayerCellLocked_4")?.gameObject;
            GameObject open4 = _host.transform.Find("BoardWorld3D/Playfield/PlayerCell_4")?.gameObject;
            if (locked4 != null && open4 != null)
            {
                Assert.IsFalse(locked4.activeSelf, "Battle must not display slot 4 as locked.");
                Assert.IsTrue(open4.activeSelf, "Battle must display slot 4 as open.");
            }

            _board.SetFort(FortRule.RUNE);
            _board.SetFortPreferredFaction(Faction.Ember);
            if (_board.FortVisual.UsesModel && _board.FortVisual.GemFrostRenderers.Length > 0)
            {
                var block = new MaterialPropertyBlock();
                _board.FortVisual.GemFrostRenderers[0].GetPropertyBlock(block);
                Assert.LessOrEqual(block.GetFloat(ToyMaterialLibrary.GreyId), 0.25f,
                    "Unchosen Rune gem must stay colourful and readable (>= 2:1 contrast to dark socket).");
                Color tint = block.GetColor(ToyMaterialLibrary.TintId);
                Assert.GreaterOrEqual(tint.r, 0.80f, "Unchosen Rune gem must not be dimmed dark.");
            }
        }
    }
}
