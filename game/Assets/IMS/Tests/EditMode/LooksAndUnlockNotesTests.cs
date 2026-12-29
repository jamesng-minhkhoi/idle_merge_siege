using System;
using System.Collections.Generic;
using System.IO;
using IMS.App;
using IMS.Domain;
using Newtonsoft.Json;
using NUnit.Framework;

namespace IMS.Tests.EditMode
{
    public sealed class LooksAndUnlockNotesTests
    {
        private sealed class FailingWriteFileSystem : IFileSystem
        {
            private readonly InMemoryFileSystem _inner = new InMemoryFileSystem();
            public bool FailWrites { get; set; }
            public bool FailMoves { get; set; }

            public bool Exists(string path) { return _inner.Exists(path); }
            public byte[] ReadAllBytes(string path) { return _inner.ReadAllBytes(path); }

            public void WriteAllBytes(string path, byte[] data)
            {
                if (FailWrites)
                {
                    throw new IOException("Simulated write failure.");
                }
                _inner.WriteAllBytes(path, data);
            }

            public void CopyOverwrite(string sourcePath, string destinationPath)
            {
                _inner.CopyOverwrite(sourcePath, destinationPath);
            }

            public void MoveOverwrite(string sourcePath, string destinationPath)
            {
                if (FailMoves)
                {
                    throw new IOException("Simulated move failure.");
                }
                _inner.MoveOverwrite(sourcePath, destinationPath);
            }

            public void Delete(string path) { _inner.Delete(path); }
            public void EnsureDirectoryForFile(string path) { _inner.EnsureDirectoryForFile(path); }
        }

        private static string FindContentFile(string fileName)
        {
            string testDir = TestContext.CurrentContext.TestDirectory;
            string cwd = Directory.GetCurrentDirectory();
            string[] candidates = new string[]
            {
                Path.Combine(testDir, "Content", fileName),
                Path.Combine(cwd, "Assets", "Resources", "Content", fileName),
                Path.Combine(cwd, "..", "Idle_Merge_Siege_Handoff", "content", fileName),
                Path.Combine(testDir, "..", "..", "..", "..", "Idle_Merge_Siege_Handoff", "content", fileName)
            };

            for (int i = 0; i < candidates.Length; i++)
            {
                string full = Path.GetFullPath(candidates[i]);
                if (File.Exists(full))
                {
                    return full;
                }
            }

            throw new FileNotFoundException("Could not locate content file: " + fileName);
        }

        private static ContentCatalog LoadCatalog()
        {
            return ContentLoader.LoadFromJsonStrings(
                File.ReadAllText(FindContentFile("campaign.json")),
                File.ReadAllText(FindContentFile("units.json")),
                File.ReadAllText(FindContentFile("forts.json")),
                File.ReadAllText(FindContentFile("economy.json")),
                File.ReadAllText(FindContentFile("fixed_offers.json")));
        }

        private static void ClearLevelsUpTo(ProgressState progress, int maxLevel)
        {
            for (int i = 1; i <= maxLevel; i++)
            {
                progress.BestStars["L" + i.ToString("D3")] = 2;
            }
        }

        [Test]
        public void EconomyLoadsAllFourCosmeticsWithExactPrices()
        {
            ContentCatalog catalog = LoadCatalog();
            Assert.AreEqual(4, catalog.Economy.Cosmetics.Count);
            Assert.AreEqual(150, catalog.Economy.GetCosmetic("frame_amber").CoinCost);
            Assert.AreEqual(300, catalog.Economy.GetCosmetic("banner_grove").CoinCost);
            Assert.AreEqual(600, catalog.Economy.GetCosmetic("fort_crystal").CoinCost);
            Assert.AreEqual(1200, catalog.Economy.GetCosmetic("champion_skin").CoinCost);
        }

        [Test]
        public void DomainBuyCoversOkNotEnoughAlreadyOwnedUnknownAndNeverNegative()
        {
            ContentCatalog catalog = LoadCatalog();
            var progress = new ProgressState(149);

            LookBuyResult shortRes = Looks.Buy(progress, catalog.Economy, "frame_amber");
            Assert.AreEqual(LookBuyCode.NotEnough, shortRes.Code);
            Assert.AreEqual(1, shortRes.MissingCoins);
            Assert.AreEqual(149, progress.Coins);
            Assert.IsFalse(progress.OwnsCosmetic("frame_amber"));

            LookBuyResult unknownRes = Looks.Buy(progress, catalog.Economy, "does_not_exist");
            Assert.AreEqual(LookBuyCode.Unknown, unknownRes.Code);
            Assert.AreEqual(149, progress.Coins);

            LookBuyResult nullRes = Looks.Buy(progress, catalog.Economy, null);
            Assert.AreEqual(LookBuyCode.Unknown, nullRes.Code);

            progress.Coins = 150 + 300 + 600 + 1200;
            Assert.AreEqual(LookBuyCode.Ok, Looks.Buy(progress, catalog.Economy, "frame_amber").Code);
            Assert.AreEqual(LookBuyCode.Ok, Looks.Buy(progress, catalog.Economy, "banner_grove").Code);
            Assert.AreEqual(LookBuyCode.Ok, Looks.Buy(progress, catalog.Economy, "fort_crystal").Code);
            Assert.AreEqual(LookBuyCode.Ok, Looks.Buy(progress, catalog.Economy, "champion_skin").Code);
            Assert.AreEqual(0, progress.Coins);

            LookBuyResult dupRes = Looks.Buy(progress, catalog.Economy, "frame_amber");
            Assert.AreEqual(LookBuyCode.AlreadyOwned, dupRes.Code);
            Assert.AreEqual(0, progress.Coins);
        }

        [Test]
        public void DomainUseTogglesOwnedLooksIndependently()
        {
            ContentCatalog catalog = LoadCatalog();
            var progress = new ProgressState(500);

            Assert.AreEqual(LookUseCode.Unknown, Looks.Use(progress, catalog.Economy, "nope", true).Code);
            Assert.AreEqual(LookUseCode.NotOwned, Looks.Use(progress, catalog.Economy, "frame_amber", true).Code);
            Assert.IsFalse(progress.IsCosmeticActive("frame_amber"));

            Assert.AreEqual(LookBuyCode.Ok, Looks.Buy(progress, catalog.Economy, "frame_amber").Code);
            Assert.AreEqual(LookBuyCode.Ok, Looks.Buy(progress, catalog.Economy, "banner_grove").Code);
            Assert.IsFalse(progress.IsCosmeticActive("frame_amber"));
            Assert.IsFalse(progress.IsCosmeticActive("banner_grove"));

            Assert.AreEqual(LookUseCode.Ok, Looks.Use(progress, catalog.Economy, "frame_amber", true).Code);
            Assert.AreEqual(LookUseCode.Ok, Looks.Use(progress, catalog.Economy, "banner_grove", true).Code);
            Assert.IsTrue(progress.IsCosmeticActive("frame_amber"));
            Assert.IsTrue(progress.IsCosmeticActive("banner_grove"));

            Assert.AreEqual(LookUseCode.Ok, Looks.Use(progress, catalog.Economy, "frame_amber", false).Code);
            Assert.IsFalse(progress.IsCosmeticActive("frame_amber"));
            Assert.IsTrue(progress.IsCosmeticActive("banner_grove"));
        }

        [Test]
        public void SessionBuySavesAtomicallyAndRollsBackOnFailedWrite()
        {
            ContentCatalog catalog = LoadCatalog();
            var fs = new FailingWriteFileSystem();
            var store = new SaveStore(fs, "mem:/save.json");
            var clock = new ManualClock(1000L);
            var progress = new ProgressState(500);
            var session = new GameSession(catalog, clock, progress, store);

            // Successful buy writes save immediately.
            LookBuyResult ok = session.Buy("frame_amber");
            Assert.AreEqual(LookBuyCode.Ok, ok.Code);
            Assert.AreEqual(350, session.Progress.Coins);
            Assert.IsTrue(session.Progress.OwnsCosmetic("frame_amber"));

            SaveLoadResult reloaded = store.Load();
            Assert.AreEqual(SaveLoadStatus.Ok, reloaded.Status);
            GameSession restored = GameSession.FromSaveData(catalog, clock, reloaded.Data);
            Assert.AreEqual(350, restored.Progress.Coins);
            Assert.IsTrue(restored.Progress.OwnsCosmetic("frame_amber"));

            // Failed write rolls back purchase completely.
            fs.FailWrites = true;
            LookBuyResult failed = session.Buy("banner_grove");
            Assert.AreEqual(LookBuyCode.SaveFailed, failed.Code);
            Assert.AreEqual(350, session.Progress.Coins);
            Assert.IsFalse(session.Progress.OwnsCosmetic("banner_grove"));

            // Failed move also rolls back.
            fs.FailWrites = false;
            fs.FailMoves = true;
            LookBuyResult failedMove = session.Buy("banner_grove");
            Assert.AreEqual(LookBuyCode.SaveFailed, failedMove.Code);
            Assert.AreEqual(350, session.Progress.Coins);
            Assert.IsFalse(session.Progress.OwnsCosmetic("banner_grove"));

            // Failed save on Use rolls back toggle state.
            LookUseResult failedUse = session.Use("frame_amber", true);
            Assert.AreEqual(LookUseCode.SaveFailed, failedUse.Code);
            Assert.IsFalse(session.Progress.IsCosmeticActive("frame_amber"));

            fs.FailMoves = false;
            LookUseResult okUse = session.Use("frame_amber", true);
            Assert.AreEqual(LookUseCode.Ok, okUse.Code);
            Assert.IsTrue(session.Progress.IsCosmeticActive("frame_amber"));
        }

        [Test]
        public void OldSaveLoadsWithNoCosmeticsAndExistingUnlocksAlreadySeen()
        {
            ContentCatalog catalog = LoadCatalog();
            string oldPayload = JsonConvert.SerializeObject(new
            {
                SchemaVersion = 1,
                ContentVersion = "v1",
                State = 0,
                Progress = new
                {
                    BestStars = new Dictionary<string, int>
                    {
                        { "L001", 2 },
                        { "L002", 2 },
                        { "L003", 2 },
                        { "L004", 2 },
                        { "L005", 2 },
                        { "L006", 2 },
                        { "L007", 2 }
                    },
                    Coins = 200
                }
            });

            SaveData data = JsonConvert.DeserializeObject<SaveData>(oldPayload);
            GameSession session = GameSession.FromSaveData(catalog, new ManualClock(2000L), data);

            Assert.AreEqual(200, session.Progress.Coins);
            Assert.AreEqual(0, session.Progress.OwnedCosmetics.Count);
            Assert.AreEqual(0, session.Progress.ActiveCosmetics.Count);
            Assert.AreEqual(0, session.PendingUnlocks().Count);

            // Clearing L8..L11 opens L12 (Fairy), which should appear as unseen.
            for (int lv = 8; lv <= 11; lv++)
            {
                session.Progress.BestStars["L" + lv.ToString("D3")] = 2;
            }
            IReadOnlyList<UnlockNote> next = session.PendingUnlocks();
            Assert.AreEqual(1, next.Count);
            Assert.AreEqual(12, next[0].Level);
            Assert.AreEqual("Fairy", next[0].Grant);
        }

        [Test]
        public void DamagedSaveCosmeticsAreCleanedOnLoad()
        {
            ContentCatalog catalog = LoadCatalog();
            string damagedPayload = JsonConvert.SerializeObject(new
            {
                SchemaVersion = 1,
                ContentVersion = "v1",
                State = 0,
                Progress = new
                {
                    Coins = 100,
                    OwnedCosmetics = new string[] { "frame_amber", "frame_amber", "unknown_look", "", null },
                    ActiveCosmetics = new string[] { "frame_amber", "frame_amber", "banner_grove", "unknown_look", "" },
                    SeenUnlocks = new string[] { }
                }
            });

            SaveData data = JsonConvert.DeserializeObject<SaveData>(damagedPayload);
            GameSession session = GameSession.FromSaveData(catalog, new ManualClock(2000L), data);

            Assert.AreEqual(1, session.Progress.OwnedCosmetics.Count);
            Assert.IsTrue(session.Progress.OwnsCosmetic("frame_amber"));
            Assert.AreEqual(1, session.Progress.ActiveCosmetics.Count);
            Assert.IsTrue(session.Progress.IsCosmeticActive("frame_amber"));
            Assert.IsFalse(session.Progress.IsCosmeticActive("banner_grove"));
        }

        [Test]
        public void PendingUnlocksAreOldestFirstAndMarkUnlockSeenPersists()
        {
            ContentCatalog catalog = LoadCatalog();
            var fs = new FailingWriteFileSystem();
            var store = new SaveStore(fs, "mem:/unlocks.json");
            var clock = new ManualClock(3000L);
            var progress = new ProgressState(0);
            ClearLevelsUpTo(progress, 7);

            var session = new GameSession(catalog, clock, progress, store);
            IReadOnlyList<UnlockNote> pending = session.PendingUnlocks();
            Assert.AreEqual(3, pending.Count);
            Assert.AreEqual(5, pending[0].Level);
            Assert.AreEqual(UnlockKind.Squad, pending[0].Kind);
            Assert.AreEqual(6, pending[1].Level);
            Assert.AreEqual(UnlockKind.Squad, pending[1].Kind);
            Assert.AreEqual(8, pending[2].Level);
            Assert.AreEqual(UnlockKind.Pack, pending[2].Kind);

            // Failed write rolls back MarkUnlockSeen.
            fs.FailWrites = true;
            Assert.IsFalse(session.MarkUnlockSeen(pending[0].Id));
            Assert.AreEqual(3, session.PendingUnlocks().Count);

            // Successful write persists MarkUnlockSeen across reload.
            fs.FailWrites = false;
            Assert.IsTrue(session.MarkUnlockSeen(pending[0].Id));

            SaveLoadResult reloaded = store.Load();
            Assert.AreEqual(SaveLoadStatus.Ok, reloaded.Status);
            GameSession restored = GameSession.FromSaveData(catalog, clock, reloaded.Data);
            IReadOnlyList<UnlockNote> after = restored.PendingUnlocks();
            Assert.AreEqual(2, after.Count);
            Assert.AreEqual(6, after[0].Level);
            Assert.AreEqual(8, after[1].Level);
        }

        [Test]
        public void PendingUnlocksClassifiesMergeRankCorrectly()
        {
            ContentCatalog catalog = LoadCatalog();
            var progress = new ProgressState(0);
            ClearLevelsUpTo(progress, 40);

            var session = new GameSession(catalog, new ManualClock(4000L), progress);
            IReadOnlyList<UnlockNote> pending = session.PendingUnlocks();
            Assert.GreaterOrEqual(pending.Count, 7);

            UnlockNote rankNote = pending[pending.Count - 1];
            Assert.AreEqual(41, rankNote.Level);
            Assert.AreEqual(UnlockKind.Rank, rankNote.Kind);
            Assert.AreEqual(4, rankNote.Rank);
        }
    }
}
