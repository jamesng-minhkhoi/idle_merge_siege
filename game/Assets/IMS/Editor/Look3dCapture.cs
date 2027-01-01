using System;
using System.IO;
using IMS.App;
using IMS.Domain;
using IMS.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace IMS.EditorTools
{
    [InitializeOnLoad]
    public static class Look3dCapture
    {
        private const string Active = "IMS.Look3dCapture";
        private const string PrevPaintedKey = "IMS.Look3dCapture.PrevPainted";
        private const int CaptureWidth = 1080;
        private const int CaptureHeight = 2340;
        private const string LevelId = "L008";

        private static int _stage;
        private static int _wait;
        private static int _frame;
        private static double _deadline;
        private static string _outputDir;

        static Look3dCapture()
        {
            if (SessionState.GetBool(Active, false))
            {
                PaintedLook.Use3D(true);
                Watch();
            }
        }

        public static void Run()
        {
            string output = Environment.GetEnvironmentVariable("IMS_LOOK_OUT");
            if (string.IsNullOrWhiteSpace(output) || EditorApplication.isPlaying)
            {
                Debug.LogError("Set IMS_LOOK_OUT and start in edit mode.");
                EditorApplication.Exit(1);
                return;
            }
            // Boot selects in-memory save and settings before the first editor update.
            Environment.SetEnvironmentVariable("IMS_TOUR_OUT", output);
            SessionState.SetBool(PrevPaintedKey, PaintedLook.Enabled);
            PaintedLook.Use3D(true);
            SessionState.SetBool(Active, true);
            EditorSceneManager.OpenScene("Assets/IMS/Scenes/Boot.unity");
            Watch();
            EditorApplication.EnterPlaymode();
        }

        private static double _from;

        private static void Watch()
        {
            _deadline = EditorApplication.timeSinceStartup + 180;
            EditorApplication.update -= Update;
            EditorApplication.update += Update;
        }

        private static void Update()
        {
            try
            {
                Boot boot = Boot.Instance;
                if (!EditorApplication.isPlaying || boot == null || !boot.IsReady)
                {
                    if (EditorApplication.timeSinceStartup > _deadline) throw new TimeoutException("Boot");
                    return;
                }
                if (string.IsNullOrEmpty(_outputDir))
                {
                    _outputDir = Environment.GetEnvironmentVariable("IMS_LOOK_OUT");
                    Directory.CreateDirectory(_outputDir);
                    _stage = 0;
                    _wait = 0;
                }

                BoardView3D board = boot.Board;
                ContentCatalog catalog = boot.Catalog;
                if (catalog.GetUnit("F01") == null) throw new InvalidOperationException("Missing F01 unit definition.");

                if (_stage == 0)
                {
                    if (_wait == 0)
                    {
                        boot.Router.Playback.Stop();
                        boot.ReplaceSessionForTour(PrepareLevel(catalog));
                        PlaceTroops(board, catalog);
                        board.ResetPlayerHighlightsForBattle();
                        board.SetFort(FortRule.GATE, 8);
                        TickSeconds(board, 1.2f);
                        Time.timeScale = 0f;
                        _wait = 2;
                        return;
                    }
                    if (--_wait > 0) return;

                    board.ResetPlayerHighlightsForBattle();
                    Capture(boot, Path.Combine(_outputDir, "draft.png"), keepCanvas: true, CaptureWidth, CaptureHeight);
                    Capture(boot, Path.Combine(_outputDir, "draft_16x9.png"), keepCanvas: true, 1080, 1920);
                    // iPhone 11 Pro with its notch and home bar.
                    Capture(boot, Path.Combine(_outputDir, "draft_iphone.png"), keepCanvas: true, 1125, 2436, new Rect(0f, 34f / 812f, 1f, 734f / 812f));
                    Time.timeScale = 1f;
                    _stage = 1;
                    _wait = 0;
                    return;
                }

                if (_stage == 1)
                {
                    if (_wait == 0)
                    {
                        board.SetBattleView(true, true);
                        board.ResetPlayerHighlightsForBattle();
                        PlaceTroops(board, catalog);
                        board.TriggerUnitAttackLunge(9001, board.GetEnemySlotPosition(0), false);
                        board.TriggerUnitHit(9010, board.GetPlayerCellPosition(CellRef.Board(0)), false);
                        for (int i = 0; i < 6; i++) board.TickAnimations(1f / 60f, false);
                        Time.timeScale = 0f;
                        _wait = 2;
                        return;
                    }
                    if (--_wait > 0) return;

                    Capture(boot, Path.Combine(_outputDir, "battle.png"), keepCanvas: false);
                    Time.timeScale = 1f;
                    _stage = 2;
                    _wait = 0;
                    return;
                }

                if (_stage == 2)
                {
                    if (_wait == 0)
                    {
                        board.SetFort(FortRule.GATE, 8);
                        board.SetGateProgress(1, 3);
                        TickSeconds(board, 2.5f);
                        Time.timeScale = 0f;
                        _wait = 2;
                        return;
                    }
                    if (--_wait > 0) return;

                    Capture(boot, Path.Combine(_outputDir, "gate_hit1.png"), keepCanvas: false);
                    Time.timeScale = 1f;
                    _stage = 3;
                    _wait = 0;
                    return;
                }

                if (_stage == 3)
                {
                    if (_wait == 0)
                    {
                        board.SetGateProgress(2, 3);
                        TickSeconds(board, 2.5f);
                        Time.timeScale = 0f;
                        _wait = 2;
                        return;
                    }
                    if (--_wait > 0) return;

                    Capture(boot, Path.Combine(_outputDir, "gate_hit2.png"), keepCanvas: false);
                    Time.timeScale = 1f;
                    _stage = 4;
                    _wait = 0;
                    return;
                }

                if (_stage == 4)
                {
                    if (_wait == 0)
                    {
                        board.TriggerSiegeVictory(false);
                        // Clear hit-stop freeze (0.08 s) then step 0.5 s into Break3 so the keep is mid fall.
                        TickSeconds(board, 0.08f + 0.50f);
                        Time.timeScale = 0f;
                        _wait = 2;
                        return;
                    }
                    if (--_wait > 0) return;

                    Capture(boot, Path.Combine(_outputDir, "gate_break3_mid.png"), keepCanvas: false);
                    Time.timeScale = 1f;
                    _stage = 5;
                    _wait = 0;
                    return;
                }

                if (_stage == 5)
                {
                    if (_wait == 0)
                    {
                        float break3Duration = GetClipDuration(board, "Break3", 1.2f);
                        TickSeconds(board, Mathf.Max(0.5f, break3Duration - 0.50f + 0.5f));
                        Time.timeScale = 0f;
                        _wait = 2;
                        return;
                    }
                    if (--_wait > 0) return;

                    Capture(boot, Path.Combine(_outputDir, "gate_after.png"), keepCanvas: false);
                    Time.timeScale = 1f;
                    _stage = 6;
                    _wait = 0;
                    return;
                }

                if (_stage == 6)
                {
                    if (_wait == 0)
                    {
                        board.SetFort(FortRule.GATE, 8);
                        board.TickAnimations(0.05f, false);
                        Time.timeScale = 0f;
                        _wait = 2;
                        return;
                    }
                    if (--_wait > 0) return;

                    CaptureFortClose(boot, Path.Combine(_outputDir, "fort_close.png"));
                    Time.timeScale = 1f;
                    if (Environment.GetEnvironmentVariable("IMS_LOOK_FILM") != "1")
                    {
                        _stage = 8;
                        _wait = 0;
                        return;
                    }
                    Directory.CreateDirectory(Path.Combine(_outputDir, "film"));
                    _stage = 7;
                    _wait = 0;
                    _frame = 0;
                    return;
                }

                // The real battle screen with its interface: stage 8 starts it, 9 shows the field, 10 the siege.
                if (_stage == 8)
                {
                    GameSession battle = PrepareLevel(catalog);
                    foreach (var move in new SolutionBook(Resources.Load<TextAsset>("Content/solutions").text).Find(LevelId, battle.SelectedPacks))
                    {
                        var moved = move.IsBuy ? battle.BuyOffer(move.OfferIndex) : battle.MoveOrMerge(move.From, move.To);
                        if (!moved.Success) throw new InvalidOperationException(LevelId);
                    }
                    board.SetBattleView(false, true);
                    boot.ReplaceSessionForTour(battle);
                    boot.Router.DraftBattleButton.onClick.Invoke();
                    _from = Time.timeAsDouble;
                    _stage = 9;
                    return;
                }
                if (_stage == 9 || _stage == 10)
                {
                    if (EditorApplication.timeSinceStartup > _deadline) throw new TimeoutException("Battle screen");
                    if (_stage == 10 && boot.Router.Playback.Phase != BattlePhase.Siege)
                    {
                        _from = Time.timeAsDouble;
                        return;
                    }
                    if (Time.timeAsDouble - _from < (_stage == 9 ? 2.0 : 0.6)) return;
                    Capture(boot, Path.Combine(_outputDir, _stage == 9 ? "battle_hud.png" : "siege_hud.png"), keepCanvas: true);
                    _from = Time.timeAsDouble;
                    if (++_stage > 10) Finish(0);
                    return;
                }

                // Optional film of the whole attack at 30 pictures a second (IMS_LOOK_FILM=1).
                if (_stage == 7)
                {
                    if (_wait == 0)
                    {
                        Time.timeScale = 1f;
                        if (_frame % 30 == 5 && _frame < 125)
                        {
                            for (int k = 0; k < 4; k++) board.TriggerUnitAttackLunge(9001 + k, board.GetEnemySlotPosition(k), false);
                        }
                        if (_frame == 15) board.SetGateProgress(1, 3);
                        if (_frame == 65) board.SetGateProgress(2, 3);
                        if (_frame == 115) board.TriggerSiegeVictory(false);
                        board.TickAnimations(1f / 30f, false);
                        Time.timeScale = 0f;
                        _wait = 2;
                        return;
                    }
                    if (--_wait > 0) return;
                    Capture(boot, Path.Combine(_outputDir, "film", _frame.ToString("D3") + ".png"), keepCanvas: false);
                    _wait = 0;
                    if (++_frame >= 200) Finish(0);
                    return;
                }
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                Finish(1);
            }
        }

        private static void Finish(int code)
        {
            Time.timeScale = 1f;
            EditorApplication.update -= Update;
            PaintedLook.Use3D(false); PaintedLook.Enabled = SessionState.GetBool(PrevPaintedKey, true);
            SessionState.SetBool(Active, false);
            EditorApplication.Exit(code);
        }

        private static GameSession PrepareLevel(ContentCatalog catalog)
        {
            var session = new GameSession(catalog, new ManualClock(1700000000L));
            session.TutorialState[GuideController.KeyFirstLaunchDone] = true;
            var book = new SolutionBook(Resources.Load<TextAsset>("Content/solutions").text);

            for (int i = 1; i <= 8; i++)
            {
                string id = $"L{i:D3}";
                if (!session.OpenScout(id).Success) throw new InvalidOperationException(id);
                if (!session.EnterDraft().Success) throw new InvalidOperationException(id);
                if (i == 1) new GuideController().MarkL1Step(session, true, true, true);
                if (id == LevelId)
                {
                    return session;
                }
                foreach (var move in book.Find(id, session.SelectedPacks))
                {
                    var result = move.IsBuy ? session.BuyOffer(move.OfferIndex) : session.MoveOrMerge(move.From, move.To);
                    if (!result.Success) throw new InvalidOperationException(id);
                }
                if (!session.StartBattle().Success || !session.AdvanceFromField().Success || !session.LastBattleResult.Won)
                    throw new InvalidOperationException(id);
                session.AdvanceFromSiege();
                session.ReturnToMap();
            }
            throw new InvalidOperationException(LevelId);
        }

        // The troops that exist in 3D, arranged like the approved gameplay picture.
        private static void PlaceTroops(BoardView3D board, ContentCatalog catalog)
        {
            UnitDef knight = catalog.GetUnit("F01"), witch = catalog.GetUnit("F02"), golem = catalog.GetUnit("F03"), flame = catalog.GetUnit("E02");
            board.ClearUnits();
            board.ShowUnit(9001, knight, 1, TeamSide.Player, board.GetPlayerCellPosition(CellRef.Board(0)));
            board.ShowUnit(9002, golem, 2, TeamSide.Player, board.GetPlayerCellPosition(CellRef.Board(1)));
            board.ShowUnit(9003, knight, 3, TeamSide.Player, board.GetPlayerCellPosition(CellRef.Board(2)));
            board.ShowUnit(9004, golem, 1, TeamSide.Player, board.GetPlayerCellPosition(CellRef.Board(3)));
            board.ShowUnit(9006, witch, 1, TeamSide.Player, board.GetPlayerCellPosition(CellRef.Board(5)));
            board.ShowUnit(9007, witch, 2, TeamSide.Player, board.GetPlayerCellPosition(CellRef.Board(6)));
            board.ShowUnit(9005, witch, 1, TeamSide.Player, board.GetPlayerCellPosition(CellRef.Reserve(0)));
            board.ShowUnit(9010, flame, 1, TeamSide.Enemy, board.GetEnemySlotPosition(0));
            board.ShowUnit(9011, flame, 2, TeamSide.Enemy, board.GetEnemySlotPosition(6));
            board.ShowUnit(9012, flame, 1, TeamSide.Enemy, board.GetEnemySlotPosition(2));
            board.ShowUnit(9013, flame, 1, TeamSide.Enemy, board.GetEnemySlotPosition(7));
        }

        private static float GetClipDuration(BoardView3D board, string clipName, float fallback)
        {
            FortVisual fv = board.FortVisual;
            Ims3dClip clip;
            if (fv != null && fv.UsesIms3d && fv.Ims3dInstance != null
                && fv.Ims3dInstance.Model.TryGetClip(clipName, out clip))
            {
                return Mathf.Max(0.1f, clip.Duration);
            }
            return fallback;
        }

        private static void TickSeconds(BoardView3D board, float seconds)
        {
            const float step = 1f / 30f;
            int count = Mathf.CeilToInt(seconds / step);
            for (int i = 0; i < count; i++)
            {
                board.TickAnimations(step, false);
            }
        }

        private static void CaptureFortClose(Boot boot, string path)
        {
            const int size = 1080;
            Camera cam = boot.WorldCamera;
            RenderTexture previous = cam.targetTexture;
            RenderTexture active = RenderTexture.active;
            float prevAspect = cam.aspect;
            float prevOrtho = cam.orthographicSize;
            Vector3 prevPos = cam.transform.position;
            Quaternion prevRot = cam.transform.rotation;
            bool canvasEnabled = boot.Router.Canvas.enabled;
            RenderTexture rt = RenderTexture.GetTemporary(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var pixels = new Texture2D(size, size, TextureFormat.RGB24, false);
            try
            {
                Quaternion rot = Quaternion.Euler(36f, 0f, 0f);
                Vector3 target = new Vector3(0f, 1.55f, BoardView3D.FortZ - 0.35f);
                cam.transform.rotation = rot;
                cam.transform.position = target - (rot * Vector3.forward) * 26f;
                cam.orthographicSize = 3.35f;
                cam.aspect = 1f;
                cam.targetTexture = rt;
                boot.Router.Canvas.enabled = false;
                cam.Render();
                RenderTexture.active = rt;
                pixels.ReadPixels(new Rect(0, 0, size, size), 0, 0, false);
                byte[] png = pixels.EncodeToPNG();
                if (png == null || png.Length == 0) throw new IOException(path);
                File.WriteAllBytes(path, png);
                if (new FileInfo(path).Length != png.Length) throw new IOException(path);
            }
            finally
            {
                boot.Router.Canvas.enabled = canvasEnabled;
                RenderTexture.active = active;
                cam.targetTexture = previous;
                cam.aspect = prevAspect;
                cam.orthographicSize = prevOrtho;
                cam.transform.position = prevPos;
                cam.transform.rotation = prevRot;
                UnityEngine.Object.DestroyImmediate(pixels);
                RenderTexture.ReleaseTemporary(rt);
            }
        }

        private static void ShowF01OnOfferCardIfAvailable(DraftHud draft)
        {
            if (draft == null) return;
            Sprite f01 = Ui3d.UnitPortrait("F01");
            if (f01 == null) return;
            RectTransform offer = draft.GetOfferRect(0);
            if (offer == null) return;
            Transform pTr = offer.Find("Content/Portrait");
            Image pImg = pTr != null ? pTr.GetComponent<Image>() : null;
            if (pImg != null)
            {
                pImg.sprite = f01;
                pImg.enabled = true;
            }
            Text name = offer.Find("Content/Name")?.GetComponent<Text>();
            if (name != null) name.text = Boot.Instance.Router.Localization.T("unit.F01");
            Transform fTr = offer.Find("Content/Faction");
            Image fImg = fTr != null ? fTr.GetComponent<Image>() : null;
            if (fImg != null)
            {
                fImg.sprite = Ui3d.FactionBadge(Faction.Frost);
            }
        }

        private static void Capture(Boot boot, string path, bool keepCanvas, int width = CaptureWidth, int height = CaptureHeight, Rect? safeArea = null)
        {
            Camera cam = boot.WorldCamera;
            RenderTexture previous = cam.targetTexture;
            RenderTexture active = RenderTexture.active;
            float aspect = cam.aspect;
            bool canvasEnabled = boot.Router.Canvas.enabled;
            RenderTexture rt = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                cam.targetTexture = rt;
                cam.aspect = (float)width / height;
                boot.UpdateCameraFramingForAspect(cam.aspect);
                boot.Board.SnapCamera();
                boot.Router.SetSafeAreaOverride(safeArea ?? new Rect(0, 0, 1, 1));
                boot.Router.Canvas.enabled = keepCanvas;
                if (keepCanvas)
                {
                    boot.ForceUiRebuildForSize(width, height);
                    ShowF01OnOfferCardIfAvailable(boot.Router.DraftHud);
                }
                cam.Render();
                RenderTexture.active = rt;
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
                byte[] png = pixels.EncodeToPNG();
                if (png == null || png.Length == 0) throw new IOException(path);
                File.WriteAllBytes(path, png);
                if (new FileInfo(path).Length != png.Length) throw new IOException(path);
            }
            finally
            {
                boot.Router.Canvas.enabled = canvasEnabled;
                RenderTexture.active = active;
                cam.targetTexture = previous;
                cam.aspect = aspect;
                boot.Router.SetSafeAreaOverride(null);
                UnityEngine.Object.DestroyImmediate(pixels);
                RenderTexture.ReleaseTemporary(rt);
            }
        }
    }
}
