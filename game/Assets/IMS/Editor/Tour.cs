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
    public static class Tour
    {
        private const string KeyActive = "IMS_TOUR_ACTIVE";
        private const string KeyOutDir = "IMS_TOUR_OUT_DIR";
        private const string KeyHasError = "IMS_TOUR_HAS_ERROR";
        private const string KeyShotIndex = "IMS_TOUR_SHOT_INDEX";
        private const string KeyResIndex = "IMS_TOUR_RES_INDEX";
        private const string KeyWaitFrames = "IMS_TOUR_WAIT_FRAMES";
        private const string KeyConfigured = "IMS_TOUR_CONFIGURED";
        private const string BootScenePath = "Assets/IMS/Scenes/Boot.unity";

        private static readonly Vector2Int[] Resolutions = new Vector2Int[]
        {
            new Vector2Int(1080, 2340),
            new Vector2Int(1536, 2048),
            new Vector2Int(720, 1280)
        };

        private static readonly string[] ShotNames = new string[]
        {
            "ui_map",
            "ui_scout",
            "ui_draft_l1",
            "ui_draft_l6",
            "ui_field",
            "ui_siege",
            "ui_result_win",
            "ui_result_loss",
            "ui_pause",
            "ui_leave",
            "ui_settings",
            "ui_language",
            "ui_book_troops",
            "ui_book_looks",
            "ui_buy_look",
            "ui_idle_claim",
            "ui_unlock",
            "ui_help_offer",
            "ui_settings_de",
            "ui_result_win_de",
            "ui_leave_de",
            "ui_map_ja",
            "units_16",
            "fort_gate",
            "fort_rune",
            "fort_twin",
            "fort_living",
            "fort_crystal",
            "tiers_2_3",
            "merge_mid"
        };

        static Tour()
        {
            if (SessionState.GetBool(KeyActive, false))
            {
                Application.logMessageReceived -= OnLogMessage;
                Application.logMessageReceived += OnLogMessage;
                EditorApplication.update -= OnEditorUpdate;
                EditorApplication.update += OnEditorUpdate;
            }
        }

        public static void Run()
        {
            string outDir = Environment.GetEnvironmentVariable("IMS_TOUR_OUT");
            if (string.IsNullOrEmpty(outDir))
            {
                outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "TourOut"));
                Debug.LogWarning("[Tour] IMS_TOUR_OUT not set; defaulting to " + outDir);
            }
            Directory.CreateDirectory(outDir);

            SessionState.SetBool(KeyActive, true);
            SessionState.SetString(KeyOutDir, outDir);
            SessionState.SetBool(KeyHasError, false);
            SessionState.SetInt(KeyShotIndex, 0);
            SessionState.SetInt(KeyResIndex, 0);
            SessionState.SetInt(KeyWaitFrames, 2);
            SessionState.SetBool(KeyConfigured, false);

            Application.logMessageReceived -= OnLogMessage;
            Application.logMessageReceived += OnLogMessage;
            EditorApplication.update -= OnEditorUpdate;
            EditorApplication.update += OnEditorUpdate;

            if (!EditorApplication.isPlaying)
            {
                EditorSceneManager.OpenScene(BootScenePath);
                EditorApplication.EnterPlaymode();
            }
        }

        private static void OnLogMessage(string condition, string stackTrace, LogType type)
        {
            // Unity 6000.3's own search indexer throws once when the editor starts without a search index.
            bool editorSearch = stackTrace != null && stackTrace.Contains("UnityEditor.Search.SearchInit");
            if (!editorSearch && (type == LogType.Error || type == LogType.Exception || type == LogType.Assert))
            {
                SessionState.SetBool(KeyHasError, true);
            }
        }

        private static void OnEditorUpdate()
        {
            if (!SessionState.GetBool(KeyActive, false))
            {
                EditorApplication.update -= OnEditorUpdate;
                return;
            }

            if (!EditorApplication.isPlaying)
            {
                return;
            }

            Boot boot = Boot.Instance;
            if (boot == null || !boot.IsReady)
            {
                return;
            }

            int shotIdx = SessionState.GetInt(KeyShotIndex, 0);
            int resIdx = SessionState.GetInt(KeyResIndex, 0);
            if (shotIdx >= ShotNames.Length)
            {
                Finish();
                return;
            }

            bool configured = SessionState.GetBool(KeyConfigured, false);
            if (!configured)
            {
                SetupShot(boot, ShotNames[shotIdx]);
                SessionState.SetBool(KeyConfigured, true);
                SessionState.SetInt(KeyWaitFrames, ShotNames[Mathf.Min(shotIdx, ShotNames.Length - 1)].StartsWith("ui_result_win") ? 1500 : 2);
                return;
            }

            int wait = SessionState.GetInt(KeyWaitFrames, 0);
            if (wait > 0)
            {
                SessionState.SetInt(KeyWaitFrames, wait - 1);
                return;
            }

            Vector2Int res = Resolutions[resIdx];
            string outDir = SessionState.GetString(KeyOutDir, string.Empty);
            string fileName = ShotNames[shotIdx] + "_" + res.x + "x" + res.y + ".png";
            CaptureToPng(boot, res.x, res.y, Path.Combine(outDir, fileName));

            resIdx++;
            if (resIdx >= Resolutions.Length)
            {
                resIdx = 0;
                shotIdx++;
                SessionState.SetBool(KeyConfigured, false);
            }
            SessionState.SetInt(KeyResIndex, resIdx);
            SessionState.SetInt(KeyShotIndex, shotIdx);
        }

        private static void SetupShot(Boot boot, string shotName)
        {
            ContentCatalog catalog = boot.Catalog;
            var clock = new ManualClock(1_700_000_000L);
            GameSession session;

            // Default back to English before each shot unless overridden below.
            string targetLang = shotName.EndsWith("_de", StringComparison.Ordinal)
                ? "de"
                : shotName.EndsWith("_ja", StringComparison.Ordinal)
                    ? "ja"
                    : "en";
            boot.Localization.SetChoice(targetLang);

            switch (shotName)
            {
                case "ui_map":
                case "ui_map_ja":
                    session = MakeProgressSession(catalog, clock, completedUpTo: 4);
                    clock.AdvanceSeconds(7200L); // 2h offline income ready
                    boot.ReplaceSessionForTour(session);
                    break;

                case "ui_scout":
                    session = MakeProgressSession(catalog, clock, completedUpTo: 9);
                    session.OpenScout("L010");
                    boot.ReplaceSessionForTour(session);
                    break;

                case "ui_draft_l1":
                    session = new GameSession(catalog, clock);
                    session.OpenScout("L001");
                    session.EnterDraft();
                    boot.ReplaceSessionForTour(session);
                    break;

                case "ui_draft_l6":
                    session = MakeProgressSession(catalog, clock, completedUpTo: 5);
                    session.OpenScout("L006");
                    session.EnterDraft();
                    session.BuyOffer(0);
                    session.BuyOffer(1);
                    boot.ReplaceSessionForTour(session);
                    break;

                case "ui_field":
                    session = MakeProgressSession(catalog, clock, completedUpTo: 5);
                    session.OpenScout("L006");
                    session.EnterDraft();
                    session.BuyOffer(0);
                    session.BuyOffer(1);
                    session.BuyOffer(2);
                    session.StartBattle();
                    boot.ReplaceSessionForTour(session);
                    boot.Router.Playback.StepOne(session, true, null, boot.Router.RefreshAll);
                    if (session.State == GameState.Field)
                    {
                        boot.Router.Playback.StepOne(session, true, null, boot.Router.RefreshAll);
                    }
                    boot.Router.SnapDraftExit();
                    SettleEffects(boot, 0.8f);
                    break;

                case "ui_siege":
                    session = MakeProgressSession(catalog, clock, completedUpTo: 9);
                    session.OpenScout("L010");
                    Faction pref = SeedDeriver.GetRunePreferredFaction(session.CurrentNode.Seed);
                    session.SelectPacks(new Faction[] { pref });
                    session.EnterDraft();
                    ApplySolutionOrDefault(session, "L010");
                    session.StartBattle();
                    session.AdvanceFromField();
                    boot.ReplaceSessionForTour(session);
                    if (session.State == GameState.Siege)
                    {
                        boot.Router.Playback.StepOne(session, true, null, boot.Router.RefreshAll);
                    }
                    SettleEffects(boot, 0.8f);
                    break;

                case "ui_result_win":
                case "ui_result_win_de":
                    session = MakeProgressSession(catalog, clock, completedUpTo: 5);
                    session.OpenScout("L006");
                    session.EnterDraft();
                    ApplySolutionOrDefault(session, "L006");
                    session.StartBattle();
                    session.AdvanceFromField();
                    if (session.State == GameState.Siege)
                    {
                        session.AdvanceFromSiege();
                    }
                    boot.ReplaceSessionForTour(session);
                    break;

                case "ui_result_loss":
                    session = BuildLossSession(catalog, clock);
                    boot.ReplaceSessionForTour(session);
                    break;

                case "ui_pause":
                    session = MakeProgressSession(catalog, clock, completedUpTo: 5);
                    session.OpenScout("L006");
                    session.EnterDraft();
                    session.BuyOffer(0);
                    boot.ReplaceSessionForTour(session);
                    boot.Router.OpenPause();
                    break;

                case "ui_leave":
                case "ui_leave_de":
                    session = MakeProgressSession(catalog, clock, completedUpTo: 5);
                    session.OpenScout("L006");
                    session.EnterDraft();
                    session.BuyOffer(0);
                    boot.ReplaceSessionForTour(session);
                    boot.Router.OpenPause();
                    boot.Router.Open(UiPage.Leave);
                    break;

                case "ui_settings":
                case "ui_settings_de":
                    session = MakeProgressSession(catalog, clock, completedUpTo: 4);
                    boot.ReplaceSessionForTour(session);
                    boot.Router.OpenSettings();
                    break;

                case "ui_language":
                    session = MakeProgressSession(catalog, clock, completedUpTo: 4);
                    boot.ReplaceSessionForTour(session);
                    boot.Router.OpenSettings();
                    boot.Router.Open(UiPage.Language);
                    break;

                case "ui_book_troops":
                    session = MakeProgressSession(catalog, clock, completedUpTo: 5);
                    boot.ReplaceSessionForTour(session);
                    boot.Router.Open(UiPage.Book, "troops");
                    break;

                case "ui_book_looks":
                    session = MakeProgressSession(catalog, clock, completedUpTo: 12);
                    boot.ReplaceSessionForTour(session);
                    boot.Router.Open(UiPage.Book, "looks");
                    break;

                case "ui_buy_look":
                    session = MakeProgressSession(catalog, clock, completedUpTo: 24);
                    boot.ReplaceSessionForTour(session);
                    boot.Router.Open(UiPage.Book, "looks");
                    boot.Router.Open(UiPage.BuyLook, "fort_crystal");
                    break;

                case "ui_idle_claim":
                    session = MakeProgressSession(catalog, clock, completedUpTo: 4);
                    clock.AdvanceSeconds(7200L);
                    boot.ReplaceSessionForTour(session);
                    boot.Router.Open(UiPage.IdleClaim);
                    break;

                case "ui_unlock":
                    session = MakeProgressSession(catalog, clock, completedUpTo: 4);
                    boot.ReplaceSessionForTour(session);
                    IReadOnlyList<UnlockNote> pending = session.PendingUnlocks();
                    string unlockId = pending.Count > 0 ? pending[0].Id : null;
                    boot.Router.Open(UiPage.Unlock, unlockId);
                    break;

                case "ui_help_offer":
                    session = BuildLossSession(catalog, clock);
                    boot.ReplaceSessionForTour(session);
                    boot.Router.Open(UiPage.HelpOffer);
                    break;

                case "units_16":
                    SetupShowcaseBoard(boot, catalog, clock, FortRule.GATE, null);
                    boot.Board.ClearUnits();
                    string[] playerIds = new string[] { "E01", "E02", "G01", "G04", "E03", "E04", "G02", "G03" };
                    string[] enemyIds = new string[] { "F01", "F03", "E01", "E02", "F02", "F04", "G02", "E03" };
                    for (int s = 0; s < 8; s++)
                    {
                        UnitDef pu = catalog.GetUnit(playerIds[s]);
                        UnitDef eu = catalog.GetUnit(enemyIds[s]);
                        boot.Board.ShowUnit(1 + s, pu, (s % 3) + 1, TeamSide.Player, boot.Board.GetPlayerCellPosition(CellRef.Board(s)));
                        boot.Board.ShowUnit(1001 + s, eu, (s % 2) + 1, TeamSide.Enemy, boot.Board.GetEnemySlotPosition(s));
                    }
                    break;

                case "fort_gate":
                    SetupShowcaseBoard(boot, catalog, clock, FortRule.GATE, null);
                    break;

                case "fort_rune":
                    SetupShowcaseBoard(boot, catalog, clock, FortRule.RUNE, Faction.Ember);
                    break;

                case "fort_twin":
                    SetupShowcaseBoard(boot, catalog, clock, FortRule.TWIN, null);
                    break;

                case "fort_living":
                    SetupShowcaseBoard(boot, catalog, clock, FortRule.LIVING, null);
                    break;

                case "fort_crystal":
                    SetupShowcaseBoard(boot, catalog, clock, FortRule.CRYSTAL, Faction.Frost);
                    break;

                case "tiers_2_3":
                    SetupShowcaseBoard(boot, catalog, clock, FortRule.GATE, null);
                    boot.Board.ClearUnits();
                    UnitDef guard = catalog.GetUnit("E01");
                    UnitDef knight = catalog.GetUnit("E02");
                    UnitDef ice = catalog.GetUnit("F01");
                    boot.Board.ShowUnit(1, guard, 1, TeamSide.Player, boot.Board.GetPlayerCellPosition(CellRef.Board(0)));
                    boot.Board.ShowUnit(2, guard, 2, TeamSide.Player, boot.Board.GetPlayerCellPosition(CellRef.Board(1)));
                    boot.Board.ShowUnit(3, guard, 3, TeamSide.Player, boot.Board.GetPlayerCellPosition(CellRef.Board(2)));
                    boot.Board.ShowUnit(4, knight, 4, TeamSide.Player, boot.Board.GetPlayerCellPosition(CellRef.Board(3)));
                    boot.Board.ShowUnit(5, ice, 2, TeamSide.Enemy, boot.Board.GetEnemySlotPosition(1));
                    boot.Board.ShowUnit(6, ice, 3, TeamSide.Enemy, boot.Board.GetEnemySlotPosition(2));
                    boot.Board.ShowUnit(7, ice, 5, TeamSide.Enemy, boot.Board.GetEnemySlotPosition(0));
                    break;

                case "merge_mid":
                    SetupShowcaseBoard(boot, catalog, clock, FortRule.GATE, null);
                    boot.Board.ClearUnits();
                    UnitDef mk = catalog.GetUnit("E02");
                    Vector3 from = boot.Board.GetPlayerCellPosition(CellRef.Reserve(0));
                    Vector3 to = boot.Board.GetPlayerCellPosition(CellRef.Board(1));
                    boot.Board.ShowUnit(1, mk, 2, TeamSide.Player, to);
                    boot.Board.TriggerMergePop(1, from, mk, 2, reducedMotion: false);
                    boot.Board.TickAnimations(0.08f, reducedMotion: false);
                    break;
            }
        }

        private static GameSession BuildLossSession(ContentCatalog catalog, ManualClock clock)
        {
            GameSession session = MakeProgressSession(catalog, clock, completedUpTo: 9);
            session.OpenScout("L010");
            session.SelectPacks(new Faction[] { Faction.Grove });
            session.EnterDraft();
            session.BuyOffer(0);
            session.StartBattle();
            session.AdvanceFromField();
            if (session.State == GameState.Siege)
            {
                session.AdvanceFromSiege();
            }
            return session;
        }

        private static void ApplySolutionOrDefault(GameSession session, string nodeId)
        {
            TextAsset asset = Resources.Load<TextAsset>("Content/solutions");
            var book = new SolutionBook(asset != null ? asset.text : string.Empty);
            List<SolutionMove> moves = book.Find(nodeId, session.SelectedPacks);
            if (moves != null && moves.Count > 0)
            {
                for (int i = 0; i < moves.Count; i++)
                {
                    SolutionMove m = moves[i];
                    if (m.IsBuy) session.BuyOffer(m.OfferIndex);
                    else session.MoveOrMerge(m.From, m.To);
                }
                return;
            }
            for (int i = 0; i < 6 && session.CurrentDraft != null && session.CurrentDraft.Credits > 0; i++)
            {
                session.BuyOffer(0);
            }
        }

        private static void SettleEffects(Boot boot, float seconds)
        {
            const float step = 0.05f;
            int steps = Mathf.CeilToInt(seconds / step);
            for (int i = 0; i < steps; i++)
            {
                boot.Board.TickAnimations(step, reducedMotion: false);
                boot.Router.WorldLabels.TickFloaters(boot.Board.Camera, step, reducedMotion: false);
            }
        }

        private static void SetupShowcaseBoard(Boot boot, ContentCatalog catalog, ManualClock clock, FortRule fort, Faction? preferred)
        {
            GameSession session = MakeProgressSession(catalog, clock, completedUpTo: 9);
            session.OpenScout("L010");
            boot.ReplaceSessionForTour(session);
            boot.Board.SetPlayfieldVisible(true);
            // Each fort in the land where it first matters: meadow, autumn, snow, ember land.
            boot.Board.SetFort(fort, fort == FortRule.TWIN ? 12 : fort == FortRule.LIVING ? 24 : fort == FortRule.CRYSTAL ? 35 : 6);
            boot.Board.SetFortPreferredFaction(preferred);
        }

        private static GameSession MakeProgressSession(ContentCatalog catalog, ManualClock clock, int completedUpTo)
        {
            var progress = new ProgressState(0);
            for (int lvl = 1; lvl <= completedUpTo; lvl++)
            {
                string id = "L" + lvl.ToString("D3");
                progress.BestStars[id] = lvl % 2 == 0 ? 3 : 2;
                progress.BestPercent[id] = 100;
                progress.Coins += 25;
            }
            if (completedUpTo >= 4)
            {
                progress.LastKnownUtc = clock.UtcNowSeconds;
                progress.LastClaimUtc = clock.UtcNowSeconds;
            }
            return new GameSession(catalog, clock, progress);
        }

        private static void CaptureToPng(Boot boot, int width, int height, string filePath)
        {
            Camera cam = boot.WorldCamera;
            if (cam == null)
            {
                Debug.LogError("[Tour] WorldCamera is null.");
                return;
            }

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            rt.Create();

            RenderTexture prevActive = RenderTexture.active;
            RenderTexture prevTarget = cam.targetTexture;
            float prevAspect = cam.aspect;
            // IMS_TOUR_CLEAN=1: the bare scene without interface, used as background for interface drawings.
            var hidden = new List<Canvas>();
            if (Environment.GetEnvironmentVariable("IMS_TOUR_CLEAN") == "1")
            {
                foreach (Canvas c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                {
                    if (c.enabled && c.isRootCanvas)
                    {
                        c.enabled = false;
                        hidden.Add(c);
                    }
                }
            }

            try
            {
                cam.targetTexture = rt;
                cam.aspect = (float)width / height;
                boot.UpdateCameraFramingForAspect(cam.aspect);
                boot.Board.SnapCamera();
                boot.Router.SetSafeAreaOverride(new Rect(0f, 0f, 1f, 1f));
                boot.ForceUiRebuildForSize(width, height);
                cam.Render();

                RenderTexture.active = rt;
                var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
                tex.Apply();

                byte[] png = tex.EncodeToPNG();
                File.WriteAllBytes(filePath, png);
                UnityEngine.Object.DestroyImmediate(tex);
                Debug.Log("[Tour] Saved " + filePath);
            }
            finally
            {
                foreach (Canvas c in hidden)
                {
                    c.enabled = true;
                }
                RenderTexture.active = prevActive;
                cam.targetTexture = prevTarget;
                cam.aspect = prevAspect;
                boot.Router.SetSafeAreaOverride(null);
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
            }
        }

        private static void Finish()
        {
            bool hasError = SessionState.GetBool(KeyHasError, false);
            SessionState.SetBool(KeyActive, false);
            EditorApplication.update -= OnEditorUpdate;
            Application.logMessageReceived -= OnLogMessage;
            Debug.Log("[Tour] Finished. Errors=" + hasError);
            EditorApplication.Exit(hasError ? 1 : 0);
        }
    }
}
