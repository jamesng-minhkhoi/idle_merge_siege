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
        [Serializable] private class Slot { public int width, height, band; }
        [Serializable] private class Layout { public Slot[] slots; public string[] screens; }
        private static Layout _layout;
        private static readonly List<string> Languages = new List<string>();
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
                    _layout = JsonUtility.FromJson<Layout>(File.ReadAllText("Tools/store_art.json"));
                    string filter = Environment.GetEnvironmentVariable("IMS_STORE_LANG");
                    if (string.IsNullOrWhiteSpace(filter))
                        foreach (var language in Localization.Languages) Languages.Add(language.Code);
                    else
                        Languages.AddRange(filter.Split(new[] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries));
                    if (Languages.Count == 0) throw new ArgumentException("IMS_STORE_LANG");
                }

                string screen = _layout.screens[_index];
                if (_wait == 0)
                {
                    boot.Router.Playback.Stop();
                    boot.ReplaceSessionForTour(Prepare(boot.Catalog, screen));
                    _wait = 2;
                    return;
                }
                if (--_wait > 0) return;

                // Language changes refresh the HUD synchronously. Keep playback on the same frame.
                if (screen == "siege")
                {
                    PoseStrike(boot);
                    Capture(boot, 1024, 500, Path.Combine(output, "feature.png"), true);
                }
                if (screen == "battle") PoseBattle(boot);
                foreach (string lang in Languages)
                {
                    if (!boot.Localization.SetChoice(lang) || boot.Localization.Current != lang)
                        throw new ArgumentException(lang);
                    if (screen == "merge") PoseMerge(boot);
                    foreach (var slot in _layout.slots)
                    {
                        int height = slot.height - slot.band;
                        string path = Path.Combine(output, $"{screen}_{lang}_{slot.width}x{height}.png");
                        Capture(boot, slot.width, height, path);
                        _written++;
                    }
                }
                if (++_index == _layout.screens.Length)
                    Finish(_written == _index * Languages.Count * _layout.slots.Length ? 0 : 1);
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
                "merge" => 6, "scout" => 10, "formation" => 61, "battle" => 120,
                "siege" => 172, "map" => 200, _ => throw new ArgumentException(screen)
            };
            var session = new GameSession(catalog, new ManualClock(1700000000L));
            session.TutorialState[GuideController.KeyFirstLaunchDone] = true;
            var book = new SolutionBook(Resources.Load<TextAsset>("Content/solutions").text);
            // Earn the displayed stars, unlocks and purse through the campaign itself.
            for (int i = 1; i <= level; i++)
            {
                string id = $"L{i:D3}";
                if (i == level && screen == "map" && session.Progress.GetNextNodeId(catalog) == id)
                    return session;
                if (!session.OpenScout(id).Success) throw new InvalidOperationException(id);
                if (i == level && screen == "scout") return session;
                bool fillBoard = i == level && (screen == "formation" || screen == "battle");
                if (fillBoard && !session.SelectPacks(new[] { Faction.Ember, Faction.Frost }).Success)
                    throw new InvalidOperationException(id);
                if (!session.EnterDraft().Success) throw new InvalidOperationException(id);
                if (i == 1) new GuideController().MarkL1Step(session, true, true, true);
                if (i == level && screen == "merge")
                {
                    if (session.BuyOffer(1).Success && session.BuyOffer(1).Success &&
                        session.BuyOffer(2).Success && session.MoveOrMerge(CellRef.Board(5), CellRef.Board(1)).Success &&
                        session.MoveOrMerge(CellRef.Board(1), CellRef.Board(2)).Merged)
                        return session;
                    throw new InvalidOperationException(screen);
                }
                foreach (var move in book.Find(id, session.SelectedPacks))
                {
                    var result = move.IsBuy ? session.BuyOffer(move.OfferIndex) : session.MoveOrMerge(move.From, move.To);
                    if (!result.Success) throw new InvalidOperationException(id);
                    if (fillBoard &&
                        session.CurrentDraft.GetDeployedBoardSquads().Count == BoardGeometry.BoardSlotCount)
                    {
                        if (screen == "battle")
                        {
                            if (!session.StartBattle().Success) throw new InvalidOperationException(id);
                        }
                        else
                        {
                            // Suggestions still follow legal moves after FTUE. Resolve matching pairs first.
                            var guide = new GuideController();
                            while (guide.ComputeSuggestion(session) is GuideSuggestion hint && hint.TipKey == TextKeys.TutorialMerge)
                                if (!session.MoveOrMerge(hint.FromCell, hint.ToCell).Success)
                                    throw new InvalidOperationException(id);
                        }
                        return session;
                    }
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
            var session = boot.Router.Session;
            var to = session.CurrentDraft.GetSquadAt(CellRef.Board(2));
            var board = boot.Board;
            board.TickAnimations(1f, false);
            board.TriggerMergePop(to.Id, board.GetPlayerCellPosition(CellRef.Board(1)),
                session.Catalog.GetUnit(to.UnitId), to.Tier, false);
            for (int i = 0; i < 13; i++) board.TickAnimations(1f / 60f, false);
        }

        private static void PoseBattle(Boot boot)
        {
            var playback = boot.Router.Playback;
            playback.SetSpeed(1);
            int flying = 0;
            for (int frame = 0; frame < 1800 && boot.Router.Session.State == GameState.Field; frame++)
            {
                boot.Router.Tick(1f / 60f);
                int shots = 0;
                foreach (var unit in playback.Units.Values) shots += playback.PendingShotsAt(unit.Id);
                flying = shots > 0 ? flying + 1 : 0;
                if (flying == 7) return;
            }
            throw new InvalidOperationException("No field projectile");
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

        private static void Capture(Boot boot, int width, int height, string path, bool feature = false)
        {
            Camera cam = boot.WorldCamera;
            var previous = cam.targetTexture;
            var active = RenderTexture.active;
            float aspect = cam.aspect;
            bool canvasEnabled = boot.Router.Canvas.enabled;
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
                if (feature)
                {
                    // Frame the gate and survivors below the title, without the battle HUD.
                    boot.Router.Canvas.enabled = false;
                    cam.orthographicSize = 3.95f;
                    cam.transform.position = cam.transform.up * 3.4f - cam.transform.forward * 26f;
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
                if (feature)
                {
                    boot.Router.Canvas.enabled = canvasEnabled;
                    boot.Board.SnapCamera();
                }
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
