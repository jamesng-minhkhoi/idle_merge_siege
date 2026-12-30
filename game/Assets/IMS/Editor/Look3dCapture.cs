using System;
using System.IO;
using IMS.App;
using IMS.Domain;
using IMS.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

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
        private static double _deadline;
        private static string _outputDir;

        static Look3dCapture()
        {
            if (SessionState.GetBool(Active, false))
            {
                PaintedLook.Enabled = false;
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
            PaintedLook.Enabled = false;
            SessionState.SetBool(Active, true);
            EditorSceneManager.OpenScene("Assets/IMS/Scenes/Boot.unity");
            Watch();
            EditorApplication.EnterPlaymode();
        }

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
                UnitDef iceKnight = catalog.GetUnit("F01");
                if (iceKnight == null) throw new InvalidOperationException("Missing F01 unit definition.");

                if (_stage == 0)
                {
                    if (_wait == 0)
                    {
                        boot.Router.Playback.Stop();
                        boot.ReplaceSessionForTour(PrepareLevel(catalog));
                        PlaceIceKnights(board, iceKnight);
                        board.SetFort(FortRule.GATE, 8);
                        board.TickAnimations(0.05f, false);
                        _wait = 2;
                        return;
                    }
                    if (--_wait > 0) return;

                    Capture(boot, Path.Combine(_outputDir, "draft.png"), keepCanvas: true);
                    _stage = 1;
                    _wait = 0;
                    return;
                }

                if (_stage == 1)
                {
                    board.SetBattleView(true, true);
                    board.ResetPlayerHighlightsForBattle();
                    PlaceIceKnights(board, iceKnight);
                    board.TriggerUnitAttackLunge(9001, board.GetEnemySlotPosition(0), false);
                    board.TriggerUnitHit(9010, board.GetPlayerCellPosition(CellRef.Board(0)), false);
                    for (int i = 0; i < 6; i++) board.TickAnimations(1f / 60f, false);

                    Capture(boot, Path.Combine(_outputDir, "battle.png"), keepCanvas: false);
                    _stage = 2;
                    return;
                }

                if (_stage == 2)
                {
                    board.SetFort(FortRule.GATE, 8);
                    board.SetGateProgress(1, 3);
                    TickSeconds(board, 2.5f);
                    Capture(boot, Path.Combine(_outputDir, "gate_hit1.png"), keepCanvas: false);
                    _stage = 3;
                    return;
                }

                if (_stage == 3)
                {
                    board.SetGateProgress(2, 3);
                    TickSeconds(board, 2.5f);
                    Capture(boot, Path.Combine(_outputDir, "gate_hit2.png"), keepCanvas: false);
                    _stage = 4;
                    return;
                }

                if (_stage == 4)
                {
                    board.TriggerSiegeVictory(false);
                    // Clear hit-stop freeze (0.08 s) then step 0.5 s into Break3 so the keep is mid fall.
                    TickSeconds(board, 0.08f + 0.50f);
                    Capture(boot, Path.Combine(_outputDir, "gate_break3_mid.png"), keepCanvas: false);
                    _stage = 5;
                    return;
                }

                if (_stage == 5)
                {
                    float break3Duration = GetClipDuration(board, "Break3", 1.2f);
                    TickSeconds(board, Mathf.Max(0.5f, break3Duration - 0.50f + 0.5f));
                    Capture(boot, Path.Combine(_outputDir, "gate_after.png"), keepCanvas: false);
                    _stage = 6;
                    return;
                }

                if (_stage == 6)
                {
                    board.SetFort(FortRule.GATE, 8);
                    board.TickAnimations(0.05f, false);
                    CaptureFortClose(boot, Path.Combine(_outputDir, "fort_close.png"));
                    Finish(0);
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
            EditorApplication.update -= Update;
            PaintedLook.Enabled = SessionState.GetBool(PrevPaintedKey, true);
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

        private static void PlaceIceKnights(BoardView3D board, UnitDef iceKnight)
        {
            board.ClearUnits();
            board.ShowUnit(9001, iceKnight, 1, TeamSide.Player, board.GetPlayerCellPosition(CellRef.Board(0)));
            board.ShowUnit(9002, iceKnight, 2, TeamSide.Player, board.GetPlayerCellPosition(CellRef.Board(1)));
            board.ShowUnit(9003, iceKnight, 3, TeamSide.Player, board.GetPlayerCellPosition(CellRef.Board(2)));
            board.ShowUnit(9004, iceKnight, 1, TeamSide.Player, board.GetPlayerCellPosition(CellRef.Board(3)));
            board.ShowUnit(9005, iceKnight, 2, TeamSide.Player, board.GetPlayerCellPosition(CellRef.Reserve(0)));
            board.ShowUnit(9010, iceKnight, 1, TeamSide.Enemy, board.GetEnemySlotPosition(0));
            board.ShowUnit(9011, iceKnight, 1, TeamSide.Enemy, board.GetEnemySlotPosition(6));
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

        private static void Capture(Boot boot, string path, bool keepCanvas)
        {
            Camera cam = boot.WorldCamera;
            RenderTexture previous = cam.targetTexture;
            RenderTexture active = RenderTexture.active;
            float aspect = cam.aspect;
            bool canvasEnabled = boot.Router.Canvas.enabled;
            RenderTexture rt = RenderTexture.GetTemporary(CaptureWidth, CaptureHeight, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var pixels = new Texture2D(CaptureWidth, CaptureHeight, TextureFormat.RGB24, false);
            try
            {
                cam.targetTexture = rt;
                cam.aspect = (float)CaptureWidth / CaptureHeight;
                boot.UpdateCameraFramingForAspect(cam.aspect);
                boot.Board.SnapCamera();
                boot.Router.SetSafeAreaOverride(new Rect(0, 0, 1, 1));
                boot.Router.Canvas.enabled = keepCanvas;
                if (keepCanvas)
                {
                    boot.ForceUiRebuildForSize(CaptureWidth, CaptureHeight);
                }
                cam.Render();
                RenderTexture.active = rt;
                pixels.ReadPixels(new Rect(0, 0, CaptureWidth, CaptureHeight), 0, 0, false);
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
