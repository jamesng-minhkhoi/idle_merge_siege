using System;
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
    public sealed class Hud3dTests
    {
        private bool _prevEnabled;
        private bool _prevWorld3D;
        private GameObject _root;
        private BoardView3D _board;
        private GameRouter _router;
        private GameSession _session;
        private Localization _loc;

        [SetUp]
        public void SetUp()
        {
            _prevEnabled = PaintedLook.Enabled;
            _prevWorld3D = PaintedLook.World3D;
        }

        [TearDown]
        public void TearDown()
        {
            if (_router != null)
            {
                _router.Dispose();
                _router = null;
            }
            if (_board != null)
            {
                _board.Dispose();
                _board = null;
            }
            if (_root != null)
            {
                UnityEngine.Object.Destroy(_root);
                _root = null;
            }
            _session = null;
            _loc = null;
            PaintedLook.Enabled = _prevEnabled;
            PaintedLook.World3D = _prevWorld3D;
        }

        [Test]
        public void PaintedLook_Use3D_SplitsWorldAndInterface()
        {
            PaintedLook.Use3D(true);
            Assert.IsFalse(PaintedLook.Enabled);
            Assert.IsTrue(PaintedLook.World3D);
            Assert.IsTrue(PaintedLook.PaintedInterface);

            PaintedLook.Use3D(false);
            Assert.IsTrue(PaintedLook.Enabled);
            Assert.IsFalse(PaintedLook.World3D);
            Assert.IsTrue(PaintedLook.PaintedInterface);

            PaintedLook.Enabled = false;
            PaintedLook.World3D = false;
            Assert.IsFalse(PaintedLook.PaintedInterface);
        }

        private void BuildDraftRouter()
        {
            var settings = new SettingsStore(false);
            _loc = new Localization(settings);
            var text = new TextService(settings.Language);
            var guide = new GuideController();

            _root = new GameObject("Hud3dTestsRoot");
            _board = new BoardView3D(_root.transform);
            _router = new GameRouter(
                _root.transform,
                _board,
                _loc,
                settings,
                guide,
                () => _session,
                () => { },
                labels => new BattlePlaybackController(_board, labels, text));
        }

        [UnityTest]
        public IEnumerator ZeroPoints_PaintedCardsStayVisible() => CheckFinalPoint(false);

        [UnityTest]
        public IEnumerator ZeroPoints_World3DCollapsesAndUndoReopens() => CheckFinalPoint(true);

        private IEnumerator CheckFinalPoint(bool world3D)
        {
            PaintedLook.Use3D(world3D);
            var progress = new ProgressState(0);
            for (int i = 1; i < 9; i++) progress.BestStars["L" + i.ToString("D3")] = 3;
            _session = new GameSession(Boot.LoadCatalogFromResources(), new ManualClock(1700000000L), progress);
            _session.TutorialState[GuideController.KeyFirstLaunchDone] = true;
            Assert.IsTrue(_session.OpenScout("L009").Success);
            Assert.IsTrue(_session.EnterDraft().Success);
            while (_session.CurrentDraft.Credits > 1) Assert.IsTrue(_session.BuyOffer(0).Success);
            BuildDraftRouter();
            _router.RefreshAll();
            yield return null;

            var before = _session.CurrentDraft.Snapshot();
            var hud = _router.DraftHud;
            Assert.IsTrue(_router.GetOfferButton(1).IsInteractable());
            _router.GetOfferButton(1).onClick.Invoke();
            _router.RefreshAll();
            yield return null;
            AssertSpentCards(hud, before, true);
            Assert.AreEqual(DraftResultCode.ShopClosed, _session.BuyOffer(2).Code);
            hud.UndoButton.Button.onClick.Invoke();
            _router.RefreshAll();
            yield return null;
            Assert.AreEqual(1, _session.CurrentDraft.Credits);
            Assert.IsTrue(hud.CreditsPillRect.gameObject.activeInHierarchy);
            Assert.IsTrue(_router.GetOfferButton(0).gameObject.activeInHierarchy);
            Assert.AreEqual(before.RngState, _session.CurrentDraft.RngState);
            Assert.AreEqual(before.Drought, _session.CurrentDraft.Drought);
            CollectionAssert.AreEqual(before.Offers, _session.CurrentDraft.Offers);
            Assert.IsFalse(hud.UndoButton.Interactable);
            Assert.IsFalse(_session.UndoRecruit());
            for (int i = 0; i < 3; i++) Assert.IsTrue(_router.GetOfferButton(i).IsInteractable());
            _router.GetOfferButton(1).onClick.Invoke();
            _session = GameSession.FromSaveData(_session.Catalog, new ManualClock(1700000000L), _session.ToSaveData());
            _router.RefreshAll();
            yield return null;
            AssertSpentCards(hud, before, false);
        }

        private void AssertSpentCards(DraftHud hud, DraftSnapshot before, bool canUndo)
        {
            Assert.AreEqual(0, _session.CurrentDraft.Credits);
            CollectionAssert.AreEqual(before.Offers, _session.CurrentDraft.Offers);
            Assert.IsTrue(hud.UndoButton.gameObject.activeInHierarchy);
            Assert.AreEqual(canUndo, hud.UndoButton.Button.IsInteractable());
            foreach (int height in new[] { 1920, 2340, 2400 })
            {
                _router.ForceRebuildForRender(1080, height);
                Rect undo = GetLocalBounds((RectTransform)hud.UndoButton.transform, hud.Root);
                for (int i = 0; i < 3; i++)
                {
                    var card = _router.GetOfferButton(i);
                    if (PaintedLook.World3D)
                    {
                        Assert.IsFalse(card.gameObject.activeInHierarchy);
                        Assert.IsFalse(hud.CreditsPillRect.gameObject.activeInHierarchy);
                        Assert.IsTrue(hud.FightButton.gameObject.activeInHierarchy);
                        AssertMinTouchTarget(hud.FightButton, 48f, "Fight", "closed");
                        Assert.Less(hud.TrayRect.offsetMax.y, 100f);
                        continue;
                    }
                    Assert.IsTrue(card.gameObject.activeInHierarchy);
                    Assert.IsFalse(card.IsInteractable());
                    var portrait = card.transform.Find("Content/Portrait").GetComponent<Image>();
                    Assert.IsTrue(portrait.isActiveAndEnabled);
                    Assert.IsNotNull(portrait.sprite);
                    var name = card.transform.Find("Content/Name").GetComponent<Text>();
                    Assert.IsTrue(name.isActiveAndEnabled);
                    Assert.AreEqual(_loc.T("unit." + before.Offers[i]), name.text);
                    Assert.IsFalse(undo.Overlaps(GetLocalBounds(hud.GetOfferRect(i), hud.Root)));
                }
            }
        }

        [UnityTest]
        public IEnumerator Draft3dHud_PartsInsideSafeArea_NoOverlap_StartsBattle_Localised()
        {
            PaintedLook.Use3D(true);
            ContentCatalog catalog = Boot.LoadCatalogFromResources();
            Assert.IsNotNull(catalog, "Catalog missing from Resources/Content/.");

            _session = PrepareDraftLevel(catalog, "L008");
            BuildDraftRouter();
            var safeOverride = new Rect(0.02f, 0.04f, 0.96f, 0.90f);
            _router.SetSafeAreaOverride(safeOverride);
            _router.RefreshAll();
            yield return null;
            _router.ForceRebuildForRender(1080, 2340);

            var canvasRt = (RectTransform)_router.Canvas.transform;
            var safeAreaRt = canvasRt.Find("SafeArea") as RectTransform;
            Assert.IsNotNull(safeAreaRt, "SafeArea rect missing.");

            int credits = _session.CurrentDraft.Credits;
            _router.GetOfferButton(0).onClick.Invoke();
            foreach (LanguageOption language in Localization.Languages)
            {
                string lang = language.Code;
                Assert.IsTrue(_loc.SetChoice(lang), "Language failed: " + lang);
                _router.RefreshAll();
                yield return null;
                _router.ForceRebuildForRender(1080, 2340);

                DraftHud draft = _router.DraftHud;
                Assert.IsNotNull(draft);
                Assert.IsTrue(draft.IsOpen, "DraftHud should be open for " + lang);

                Assert.IsNotNull(draft.LevelPillRect, "LevelPill missing for " + lang);
                Assert.IsNotNull(draft.TopCoinsPillRect, "TopCoinsPill missing for " + lang);
                Assert.IsNotNull(draft.PauseButton, "PauseButton missing for " + lang);
                Assert.IsNotNull(draft.TrayRect, "TrayRect missing for " + lang);
                Assert.IsNotNull(draft.CreditsPillRect, "CreditsPill missing for " + lang);
                Assert.IsNotNull(draft.FightButton, "FightButton missing for " + lang);

                Assert.IsTrue(draft.LevelPillRect.gameObject.activeInHierarchy, "LevelPill inactive for " + lang);
                Assert.IsTrue(draft.TopCoinsPillRect.gameObject.activeInHierarchy, "TopCoinsPill inactive for " + lang);
                Assert.IsTrue(draft.PauseButton.gameObject.activeInHierarchy, "PauseButton inactive for " + lang);
                Assert.IsTrue(draft.TrayRect.gameObject.activeInHierarchy, "TrayRect inactive for " + lang);
                Assert.IsTrue(draft.CreditsPillRect.gameObject.activeInHierarchy, "CreditsPill inactive for " + lang);
                Assert.IsTrue(draft.FightButton.gameObject.activeInHierarchy, "FightButton inactive for " + lang);

                // Tray spans full canvas width (no side bands).
                Rect canvasBounds = canvasRt.rect;
                Rect trayInCanvas = GetLocalBounds(draft.TrayRect, canvasRt);
                Assert.LessOrEqual(trayInCanvas.xMin, canvasBounds.xMin + 1f, "Left band beside tray for " + lang);
                Assert.GreaterOrEqual(trayInCanvas.xMax, canvasBounds.xMax - 1f, "Right band beside tray for " + lang);

                // All interactive parts lie inside safe area.
                Rect safeBounds = safeAreaRt.rect;
                AssertInside(draft.LevelPillRect, safeAreaRt, safeBounds, "LevelPill", lang);
                AssertInside(draft.TopCoinsPillRect, safeAreaRt, safeBounds, "TopCoinsPill", lang);
                AssertInside((RectTransform)draft.PauseButton.transform, safeAreaRt, safeBounds, "PauseButton", lang);
                AssertInside(draft.CreditsPillRect, safeAreaRt, safeBounds, "CreditsPill", lang);
                AssertInside((RectTransform)draft.FightButton.transform, safeAreaRt, safeBounds, "FightButton", lang);
                if (draft.TipStripRect != null && draft.TipStripRect.gameObject.activeInHierarchy)
                {
                    AssertInside(draft.TipStripRect, safeAreaRt, safeBounds, "TipStrip", lang);
                }

                // Touch target floor: >= 120 px at 1080 wide (>= 40 logical units on 360-wide ref).
                Assert.IsTrue(draft.UndoButton.gameObject.activeInHierarchy);
                AssertInside((RectTransform)draft.UndoButton.transform, safeAreaRt, safeBounds, "Undo", lang);
                AssertMinTouchTarget(draft.UndoButton, 48f, "Undo", lang);
                Rect tip = GetLocalBounds(draft.TipStripRect, safeAreaRt);
                for (int slot = 0; slot < BoardGeometry.ReserveSlotCount; slot++)
                {
                    RectTransform bench = (RectTransform)draft.Root.Find("BenchSlot" + slot);
                    AssertInside(bench, safeAreaRt, safeBounds, "Bench", lang);
                    Assert.IsFalse(GetLocalBounds(bench, safeAreaRt).Overlaps(tip));
                    foreach (Graphic graphic in bench.GetComponentsInChildren<Graphic>())
                        Assert.IsFalse(graphic.raycastTarget);
                }
                AssertMinTouchTarget(draft.PauseButton, 48f, "PauseButton", lang);
                Assert.Greater(draft.FightButton.Label.color.r, .9f);
                Assert.Greater(draft.UndoButton.Label.color.r, .9f);
                AssertMinTouchTarget(draft.FightButton, 48f, "FightButton", lang);

                Rect fightBounds = GetLocalBounds((RectTransform)draft.FightButton.transform, safeAreaRt);
                Rect undoBounds = GetLocalBounds((RectTransform)draft.UndoButton.transform, safeAreaRt);
                Rect creditsBounds = GetLocalBounds(draft.CreditsPillRect, safeAreaRt);
                Assert.IsFalse(undoBounds.Overlaps(fightBounds) || undoBounds.Overlaps(creditsBounds));
                Assert.IsFalse(fightBounds.Overlaps(creditsBounds), "FightButton overlaps CreditsPill for " + lang);

                // The open-shop column stays inside the tray's cream border.
                Assert.LessOrEqual(fightBounds.xMax, safeBounds.xMax - 15f, "Fight crosses the right border, " + lang);
                Assert.LessOrEqual(creditsBounds.xMax, safeBounds.xMax - 15f, "Credits cross the right border, " + lang);
                Assert.GreaterOrEqual(fightBounds.yMin, safeBounds.yMin + 13f, "Fight crosses the bottom border, " + lang);
                if (draft.RerollButton != null && draft.RerollButton.gameObject.activeInHierarchy)
                {
                    Rect rerollBounds = GetLocalBounds((RectTransform)draft.RerollButton.transform, safeAreaRt);
                    Assert.LessOrEqual(rerollBounds.xMax, safeBounds.xMax - 15f, "Reroll crosses the right border, " + lang);
                    Assert.IsFalse(rerollBounds.Overlaps(fightBounds) || rerollBounds.Overlaps(creditsBounds), "Reroll overlaps, " + lang);
                    AssertMinTouchTarget(draft.RerollButton, 48f, "Reroll", lang);
                }

                var cardBounds = new Rect[3];
                for (int i = 0; i < 3; i++)
                {
                    RectTransform cardRt = draft.GetOfferRect(i);
                    UiButton cardBtn = draft.GetOfferButton(i);
                    Assert.IsNotNull(cardRt, "Offer " + i + " missing for " + lang);
                    Assert.IsTrue(cardRt.gameObject.activeInHierarchy, "Offer " + i + " inactive for " + lang);
                    AssertInside(cardRt, safeAreaRt, safeBounds, "Offer_" + i, lang);
                    AssertMinTouchTarget(cardBtn, 40f, "Offer_" + i, lang);
                    cardBounds[i] = GetLocalBounds(cardRt, safeAreaRt);

                    Assert.IsFalse(cardBounds[i].Overlaps(undoBounds));
                    Assert.IsFalse(cardBounds[i].Overlaps(fightBounds), "Offer " + i + " overlaps FightButton for " + lang);
                    Assert.IsFalse(cardBounds[i].Overlaps(creditsBounds), "Offer " + i + " overlaps CreditsPill for " + lang);
                    for (int j = 0; j < i; j++)
                    {
                        Assert.IsFalse(cardBounds[i].Overlaps(cardBounds[j]), "Offer " + i + " overlaps Offer " + j + " for " + lang);
                    }
                }

                // Active labels enforce floor >= 24 px at 1080 wide (>= 8 logical; our floor is 10 logical).
                Text[] labels = draft.Root.GetComponentsInChildren<Text>(false);
                for (int i = 0; i < labels.Length; i++)
                {
                    Text t = labels[i];
                    if (t == null || !t.gameObject.activeInHierarchy) continue;
                    int floor = t.resizeTextForBestFit ? t.resizeTextMinSize : t.fontSize;
                    Assert.GreaterOrEqual(floor, 8, "Text '" + t.name + "' below 24px@1080 floor for " + lang);
                }
            }

            _router.DraftHud.UndoButton.Button.onClick.Invoke();
            Assert.AreEqual(credits, _session.CurrentDraft.Credits);
            Assert.IsTrue(_router.DraftHud.UndoButton.gameObject.activeInHierarchy);
            Assert.IsFalse(_router.DraftHud.UndoButton.Interactable);

            // Ensure fight button starts battle and BattleHud shows top pills with no tray.
            Assert.IsTrue(_loc.SetChoice("en"));
            _router.RefreshAll();
            yield return null;

            if (!_session.CurrentDraft.CanStartBattle)
            {
                _router.GetOfferButton(0).onClick.Invoke();
                yield return null;
            }
            Assert.IsTrue(_session.CurrentDraft.CanStartBattle, "Draft must be ready to start battle.");

            _router.DraftBattleButton.onClick.Invoke();
            yield return null;
            _router.ForceRebuildForRender(1080, 2340);

            Assert.IsTrue(_session.State == GameState.Field || _session.State == GameState.Siege,
                "Fight button should start battle, got state: " + _session.State);

            BattleHud battle = _router.BattleHud;
            Assert.IsNotNull(battle);
            Assert.IsTrue(battle.IsOpen, "BattleHud should be open.");
            Assert.IsTrue(battle.LevelPillRect.gameObject.activeInHierarchy, "Battle LevelPill should be visible.");
            Assert.IsTrue(battle.CoinsPillRect.gameObject.activeInHierarchy, "Battle CoinsPill should be visible.");
            Assert.IsTrue(battle.PauseButton.gameObject.activeInHierarchy, "Battle PauseButton should be visible.");
            Assert.IsFalse(battle.TrayRect != null && battle.TrayRect.gameObject.activeInHierarchy,
                "Battle screen must have no tray in 3D look.");
        }

        [UnityTest]
        public IEnumerator Draft3dFraming_ReserveAboveTipStrip_FortGateBelowPills_AtTallAnd16x9()
        {
            PaintedLook.Use3D(true);
            ContentCatalog catalog = Boot.LoadCatalogFromResources();
            Assert.IsNotNull(catalog, "Catalog missing from Resources/Content/.");

            _session = PrepareDraftLevel(catalog, "L008");
            var settings = new SettingsStore(false);
            _loc = new Localization(settings);
            var text = new TextService(settings.Language);
            var guide = new GuideController();

            _root = new GameObject("Hud3dFramingTestsRoot");
            _board = new BoardView3D(_root.transform);
            _router = new GameRouter(
                _root.transform,
                _board,
                _loc,
                settings,
                guide,
                () => _session,
                () => { },
                labels => new BattlePlaybackController(_board, labels, text));

            _router.SetSafeAreaOverride(new Rect(0f, 0f, 1f, 1f));
            _router.RefreshAll();
            yield return null;

            DraftHud draft = _router.DraftHud;
            Assert.IsNotNull(draft);
            if (!draft.TipStripRect.gameObject.activeInHierarchy)
            {
                draft.TipStripRect.gameObject.SetActive(true);
            }

            int[][] sizes = { new[] { 1080, 2400 }, new[] { 1080, 2340 }, new[] { 1080, 1920 }, new[] { 1125, 2436 } };
            Camera cam = _board.Camera;
            RenderTexture prevRt = cam.targetTexture;
            float prevAspect = cam.aspect;

            try
            {
                for (int si = 0; si < sizes.Length; si++)
                {
                    int w = sizes[si][0];
                    int h = sizes[si][1];
                    string label = w + "x" + h;
                    // The last size is an iPhone 11 Pro with its notch and home bar.
                    _router.SetSafeAreaOverride(w == 1125 ? new Rect(0f, 34f / 812f, 1f, 734f / 812f) : new Rect(0f, 0f, 1f, 1f));
                    RenderTexture rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                    try
                    {
                        cam.targetTexture = rt;
                        float aspect = (float)w / h;
                        cam.aspect = aspect;
                        _board.UpdateCameraFraming(aspect);
                        _board.SnapCamera();
                        _router.ForceRebuildForRender(w, h);

                        Assert.IsTrue(draft.TipStripRect.gameObject.activeInHierarchy, "TipStrip should be active at " + label);
                        float tipTopY = GetScreenBounds(draft.TipStripRect, cam).yMax;
                        Assert.GreaterOrEqual(GetScreenBounds(draft.TipStripRect, cam).yMin, GetScreenBounds(draft.TrayRect, cam).yMax);
                        float levelPillBotY = GetScreenBounds(draft.LevelPillRect, cam).yMin;
                        float coinsPillBotY = GetScreenBounds(draft.TopCoinsPillRect, cam).yMin;
                        float pillsBotY = Mathf.Min(levelPillBotY, coinsPillBotY);

                        float halfW = BoardView3D.CellTileWidth * 0.5f;
                        float halfD = BoardView3D.CellTileDepth * 0.5f;
                        for (int r = 0; r < BoardGeometry.ReserveSlotCount; r++)
                        {
                            Vector3 center = _board.GetPlayerCellPosition(CellRef.Reserve(r));
                            for (int sx = -1; sx <= 1; sx += 2)
                            {
                                for (int sz = -1; sz <= 1; sz += 2)
                                {
                                    Vector3 corner = new Vector3(center.x + sx * halfW, center.y, center.z + sz * halfD);
                                    Vector3 sp = cam.WorldToScreenPoint(corner);
                                    Assert.Greater(sp.y, tipTopY,
                                        "Reserve " + r + " corner (" + sx + "," + sz + ") y=" + sp.y + " must be above TipStrip top=" + tipTopY + " at " + label);
                                }
                            }
                        }

                        Vector3 gateSp = cam.WorldToScreenPoint(_board.GetFortGateCenterPosition());
                        Assert.Less(gateSp.y, pillsBotY,
                            "Fort gate y=" + gateSp.y + " must be below top pills bottom=" + pillsBotY + " at " + label);
                    }
                    finally
                    {
                        cam.targetTexture = prevRt;
                        RenderTexture.ReleaseTemporary(rt);
                    }
                }
            }
            finally
            {
                cam.targetTexture = prevRt;
                cam.aspect = prevAspect;
                _router.SetSafeAreaOverride(null);
            }
        }

        private static Rect GetScreenBounds(RectTransform target, Camera cam)
        {
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            float minX = float.MaxValue;
            float minY = float.MaxValue;
            float maxX = float.MinValue;
            float maxY = float.MinValue;
            for (int i = 0; i < 4; i++)
            {
                Vector2 sp = RectTransformUtility.WorldToScreenPoint(cam, corners[i]);
                if (sp.x < minX) minX = sp.x;
                if (sp.y < minY) minY = sp.y;
                if (sp.x > maxX) maxX = sp.x;
                if (sp.y > maxY) maxY = sp.y;
            }
            return Rect.MinMaxRect(minX, minY, maxX, maxY);
        }

        private static GameSession PrepareDraftLevel(ContentCatalog catalog, string targetLevelId)
        {
            var session = new GameSession(catalog, new ManualClock(1700000000L));
            session.TutorialState[GuideController.KeyFirstLaunchDone] = true;
            TextAsset solutionsAsset = Resources.Load<TextAsset>("Content/solutions");
            var book = new SolutionBook(solutionsAsset != null ? solutionsAsset.text : string.Empty);

            for (int i = 1; i <= 20; i++)
            {
                string id = "L" + i.ToString("D3");
                if (!session.OpenScout(id).Success) throw new InvalidOperationException("OpenScout failed: " + id);
                if (!session.EnterDraft().Success) throw new InvalidOperationException("EnterDraft failed: " + id);
                if (i == 1) new GuideController().MarkL1Step(session, true, true, true);
                if (string.Equals(id, targetLevelId, StringComparison.Ordinal))
                {
                    return session;
                }
                List<SolutionMove> moves = book.Find(id, session.SelectedPacks);
                Assert.IsNotNull(moves, "No solution for " + id);
                for (int m = 0; m < moves.Count; m++)
                {
                    SolutionMove move = moves[m];
                    DraftResult r = move.IsBuy ? session.BuyOffer(move.OfferIndex) : session.MoveOrMerge(move.From, move.To);
                    if (!r.Success) throw new InvalidOperationException("Solution move failed on " + id);
                }
                if (!session.StartBattle().Success || !session.AdvanceFromField().Success || !session.LastBattleResult.Won)
                {
                    throw new InvalidOperationException("Battle failed on " + id);
                }
                session.AdvanceFromSiege();
                session.ReturnToMap();
            }
            throw new InvalidOperationException("Target level not reached: " + targetLevelId);
        }

        private static Rect GetLocalBounds(RectTransform target, RectTransform space)
        {
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            float minX = float.MaxValue;
            float minY = float.MaxValue;
            float maxX = float.MinValue;
            float maxY = float.MinValue;
            for (int i = 0; i < 4; i++)
            {
                Vector3 local = space.InverseTransformPoint(corners[i]);
                if (local.x < minX) minX = local.x;
                if (local.y < minY) minY = local.y;
                if (local.x > maxX) maxX = local.x;
                if (local.y > maxY) maxY = local.y;
            }
            return Rect.MinMaxRect(minX, minY, maxX, maxY);
        }

        private static void AssertInside(RectTransform target, RectTransform space, Rect safeBounds, string name, string lang)
        {
            Rect r = GetLocalBounds(target, space);
            const float eps = 1f;
            Assert.GreaterOrEqual(r.xMin, safeBounds.xMin - eps, name + " left outside safe area for " + lang);
            Assert.LessOrEqual(r.xMax, safeBounds.xMax + eps, name + " right outside safe area for " + lang);
            Assert.GreaterOrEqual(r.yMin, safeBounds.yMin - eps, name + " bottom outside safe area for " + lang);
            Assert.LessOrEqual(r.yMax, safeBounds.yMax + eps, name + " top outside safe area for " + lang);
        }

        private static void AssertMinTouchTarget(UiButton button, float minLogical, string name, string lang)
        {
            var rt = (RectTransform)button.transform;
            Vector4 pad = button.Art != null ? button.Art.raycastPadding : Vector4.zero;
            float hitW = rt.rect.width - pad.x - pad.z;
            float hitH = rt.rect.height - pad.y - pad.w;
            Assert.GreaterOrEqual(hitW, minLogical - 0.1f, name + " hit width too small for " + lang);
            Assert.GreaterOrEqual(hitH, minLogical - 0.1f, name + " hit height too small for " + lang);
        }
    }
}
