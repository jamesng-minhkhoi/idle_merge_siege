using System;
using System.Collections.Generic;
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
    public static class StoreCaptures
    {
        private const string Active = "IMS.StoreCaptures";
        private static readonly string[] Screens = { "merge", "scout", "formation", "siege", "map", "table" };
        private static readonly Vector2Int[] Sizes = {
            new Vector2Int(1320, 2868), new Vector2Int(1080, 1920), new Vector2Int(2064, 2752)
        };
        private static readonly List<string> Languages = new List<string>();
        private static readonly Dictionary<string, GameSession> Scenes = new Dictionary<string, GameSession>();
        private static int _index, _wait, _written;
        private static double _deadline;

        static StoreCaptures()
        {
            if (SessionState.GetBool(Active, false)) Watch();
        }

        public static void Run()
        {
            string output = Environment.GetEnvironmentVariable("IMS_STORE_OUT");
            if (string.IsNullOrWhiteSpace(output) || EditorApplication.isPlaying)
            {
                Debug.LogError("Set IMS_STORE_OUT and start in edit mode.");
                EditorApplication.Exit(1);
                return;
            }
            // Boot selects its in-memory save and settings before the first editor update.
            Environment.SetEnvironmentVariable("IMS_TOUR_OUT", output);
            EditorSceneManager.OpenScene("Assets/IMS/Scenes/Boot.unity");
            SessionState.SetBool(Active, true);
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
                string output = Environment.GetEnvironmentVariable("IMS_STORE_OUT");
                if (Languages.Count == 0)
                {
                    Directory.CreateDirectory(output);
                    string filter = Environment.GetEnvironmentVariable("IMS_STORE_LANG");
                    if (string.IsNullOrWhiteSpace(filter))
                        foreach (var language in Localization.Languages) Languages.Add(language.Code);
                    else
                        Languages.AddRange(filter.Split(new[] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries));
                    if (Languages.Count == 0) throw new ArgumentException("IMS_STORE_LANG");
                }

                string screen = Screens[_index % Screens.Length];
                string lang = Languages[_index / Screens.Length];
                if (_wait == 0)
                {
                    if (!boot.Localization.SetChoice(lang) || boot.Localization.Current != lang)
                        throw new ArgumentException(lang);
                    if (!Scenes.TryGetValue(screen, out GameSession session))
                        Scenes.Add(screen, session = Prepare(boot.Catalog, screen));
                    boot.Router.Playback.Stop();
                    if (screen == "siege") session.SetSiegeBeat(0);
                    boot.ReplaceSessionForTour(session);
                    _wait = 2;
                    return;
                }
                if (--_wait > 0) return;

                if (screen == "merge") PoseMerge(boot);
                if (screen == "siege") PoseStrike(boot);
                foreach (var size in Sizes)
                {
                    string path = Path.Combine(output, $"{screen}_{lang}_{size.x}x{size.y}.png");
                    Capture(boot, size.x, size.y, path);
                    _written++;
                }
                if (screen == "siege") boot.Router.Playback.Stop();
                if (++_index == Screens.Length * Languages.Count)
                    Finish(_written == _index * Sizes.Length ? 0 : 1);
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
            SessionState.SetBool(Active, false);
            EditorApplication.Exit(code);
        }

        private static GameSession Prepare(ContentCatalog catalog, string screen)
        {
            int level = screen switch {
                "merge" => 6, "scout" => 10, "formation" => 61, "table" => 120,
                "siege" => 172, "map" => 200, _ => throw new ArgumentException(screen)
            };
            var session = new GameSession(catalog, new ManualClock(1700000000L));
            var book = new SolutionBook(Resources.Load<TextAsset>("Content/solutions").text);
            // Earn the displayed stars, unlocks and purse through the campaign itself.
            for (int i = 1; i <= level; i++)
            {
                string id = $"L{i:D3}";
                if (i == level && screen == "map" && session.Progress.GetNextNodeId(catalog) == id)
                    return session;
                if (!session.OpenScout(id).Success) throw new InvalidOperationException(id);
                if (i == level && screen == "scout") return session;
                bool fillBoard = i == level && (screen == "formation" || screen == "table");
                if (fillBoard && !session.SelectPacks(new[] { Faction.Ember, Faction.Frost }).Success)
                    throw new InvalidOperationException(id);
                if (!session.EnterDraft().Success) throw new InvalidOperationException(id);
                if (i == level && screen == "merge")
                {
                    if (session.BuyOffer(1).Success && session.BuyOffer(1).Success &&
                        session.BuyOffer(2).Success && session.MoveOrMerge(CellRef.Board(5), CellRef.Board(1)).Success)
                        return session;
                    throw new InvalidOperationException(screen);
                }
                foreach (var move in book.Find(id, session.SelectedPacks))
                {
                    var result = move.IsBuy ? session.BuyOffer(move.OfferIndex) : session.MoveOrMerge(move.From, move.To);
                    if (!result.Success) throw new InvalidOperationException(id);
                    if (fillBoard &&
                        session.CurrentDraft.GetDeployedBoardSquads().Count == BoardGeometry.BoardSlotCount)
                        return session;
                }
                if (fillBoard) throw new InvalidOperationException("Incomplete formation at " + id);
                if (!session.StartBattle().Success || !session.AdvanceFromField().Success || !session.LastBattleResult.Won)
                    throw new InvalidOperationException(id);
                if (i == level && screen == "siege") return session;
                session.AdvanceFromSiege();
                session.ReturnToMap();
            }
            throw new InvalidOperationException(screen);
        }

        private static void PoseMerge(Boot boot)
        {
            var draft = boot.Router.Session.CurrentDraft;
            var from = draft.GetSquadAt(CellRef.Board(1));
            var to = draft.GetSquadAt(CellRef.Board(2));
            if (from.UnitId != to.UnitId || from.Tier != to.Tier) throw new InvalidOperationException("Merge pair");
            var board = boot.Board;
            Vector3 position = Vector3.Lerp(board.GetPlayerCellPosition(from.Cell), board.GetPlayerCellPosition(to.Cell), 0.30f);
            board.SetUnitTargetPosition(from.Id, position + Vector3.up * 0.22f, true);
            board.SetPlayerCellHighlight(to.Cell, CellHighlight.Match);
        }

        private static void PoseStrike(Boot boot)
        {
            var playback = boot.Router.Playback;
            bool striking = false;
            void OnStrike(BattleEvent e) => striking = playback.SiegeProgress >= playback.SiegeGoal * 0.85f;
            playback.StrikeStarted += OnStrike;
            try
            {
                for (int frame = 0; frame < 2400 && !striking; frame++) boot.Router.Tick(1f / 60f);
                boot.Router.Tick(0.08f);
                if (!striking || playback.SiegeProgress >= playback.SiegeGoal || playback.IsVictoryPlaying)
                    throw new InvalidOperationException("No standing gate during strike");
            }
            finally
            {
                playback.StrikeStarted -= OnStrike;
            }
        }

        private static void Capture(Boot boot, int width, int height, string path)
        {
            Camera cam = boot.WorldCamera;
            var previous = cam.targetTexture;
            var active = RenderTexture.active;
            float aspect = cam.aspect;
            var rt = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                cam.targetTexture = rt;
                cam.aspect = (float)width / height;
                boot.UpdateCameraFramingForAspect(cam.aspect);
                boot.Board.SnapCamera();
                boot.Router.SetSafeAreaOverride(new Rect(0, 0, 1, 1));
                boot.ForceUiRebuildForSize(width, height);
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
