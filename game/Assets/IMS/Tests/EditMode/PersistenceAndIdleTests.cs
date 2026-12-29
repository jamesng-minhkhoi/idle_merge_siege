using System;
using System.Collections.Generic;
using System.Text;
using IMS.App;
using IMS.Domain;
using NUnit.Framework;

namespace IMS.Tests.EditMode
{
    [TestFixture]
    public sealed class PersistenceAndIdleTests
    {
        [Test]
        public void ResultCoins_NeverPaidTwice_AndThirdStarPaysBonusOnce()
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            NodeDef l001 = catalog.GetNode("L001"); // reward 25
            var progress = new ProgressState(0);

            var twoStar = new BattleResult("L001", true, false, true, 2, 2, 2, 1, 1, 1, 2, 2, 2, 2, 0, 0, 100, 2, new List<CombatantSummary>(), new List<BattleEvent>());
            var threeStar = new BattleResult("L001", true, false, true, 2, 2, 1, 1, 1, 1, 2, 2, 2, 2, 0, 0, 100, 3, new List<CombatantSummary>(), new List<BattleEvent>());

            Assert.AreEqual(25, progress.ApplyBattleResult(l001, twoStar, catalog.Economy));
            Assert.AreEqual(0, progress.ApplyBattleResult(l001, twoStar, catalog.Economy));
            Assert.AreEqual(5, progress.ApplyBattleResult(l001, threeStar, catalog.Economy));
            Assert.AreEqual(0, progress.ApplyBattleResult(l001, threeStar, catalog.Economy));
            Assert.AreEqual(30, progress.Coins);
            Assert.AreEqual(3, progress.GetBestStars("L001"));
            Assert.IsTrue(progress.IsNodeUnlocked(catalog.GetNode("L002")));
        }

        [Test]
        public void IdleIncome_RateCapFractionCarry_AndClockRollbackPaysZero()
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            var progress = new ProgressState(0);

            // Locked before L004 completed.
            Assert.AreEqual(0, IdleIncome.Claim(progress, catalog, 1000L).CoinsPaid);

            // Mark L004 complete (rate 6/hr, 600s/coin).
            progress.BestStars["L004"] = 2;
            progress.InitializeIdleClockIfNeeded(catalog.Economy, 1000L);
            Assert.AreEqual(1000L, progress.LastClaimUtc);

            // 900s elapsed -> 1 coin paid, LastClaimUtc advances only by 600s -> 1600L (300s carried!).
            IdleClaimResult c1 = IdleIncome.Claim(progress, catalog, 1900L);
            Assert.AreEqual(1, c1.CoinsPaid);
            Assert.AreEqual(6, c1.RatePerHour);
            Assert.AreEqual(1600L, progress.LastClaimUtc);
            Assert.AreEqual(1900L, progress.LastKnownUtc);

            // Another 300s (total 600s from 1600L) -> 1 coin paid!
            IdleClaimResult c2 = IdleIncome.Claim(progress, catalog, 2200L);
            Assert.AreEqual(1, c2.CoinsPaid);
            Assert.AreEqual(2200L, progress.LastClaimUtc);

            // Clock rollback pays 0 and keeps later saved time (2200L)!
            IdleClaimResult back = IdleIncome.Claim(progress, catalog, 1500L);
            Assert.IsTrue(back.ClockRolledBack);
            Assert.AreEqual(0, back.CoinsPaid);
            Assert.AreEqual(2200L, progress.LastKnownUtc);
            Assert.AreEqual(2200L, progress.LastClaimUtc);

            // 20 hours elapsed (> 12h cap) -> clamped to 12 * 6 = 72 coins; LastClaimUtc becomes now.
            long later = 2200L + 20L * 3600L;
            IdleClaimResult capped = IdleIncome.Claim(progress, catalog, later);
            Assert.IsTrue(capped.HitCap);
            Assert.AreEqual(72, capped.CoinsPaid);
            Assert.AreEqual(later, progress.LastClaimUtc);

            // Rate cap check: 10 chapters -> min(24, 6 + 20) = 24.
            Assert.AreEqual(24, IdleIncome.GetRatePerHour(10, catalog.Economy));
        }

        [Test]
        public void SaveStore_DamagedPrimary_FallsBackWithoutOverwritingGoodBackup()
        {
            var fs = new InMemoryFileSystem();
            var store = new SaveStore(fs, "/saves/player.json");

            // Save v1 -> primary only.
            var s1 = new SaveData { ContentVersion = "v1", State = GameState.Map, Progress = new ProgressDto { Coins = 100 } };
            store.Save(s1);
            Assert.IsTrue(fs.Exists(store.PrimaryPath));
            Assert.IsFalse(fs.Exists(store.BackupPath));

            // Save v2 -> v1 promoted to backup, v2 in primary.
            var s2 = new SaveData { ContentVersion = "v1", State = GameState.Map, Progress = new ProgressDto { Coins = 200 } };
            store.Save(s2);
            Assert.IsTrue(fs.Exists(store.BackupPath));
            byte[] goodBackupBytes = fs.ReadAllBytes(store.BackupPath);

            // Corrupt primary.
            fs.WriteAllBytes(store.PrimaryPath, Encoding.UTF8.GetBytes("{corrupt"));

            SaveLoadResult loaded = store.Load();
            Assert.AreEqual(SaveLoadStatus.RecoveredFromBackup, loaded.Status);
            Assert.AreEqual(100, loaded.Data.Progress.Coins);

            // Saving a new state while primary is damaged must NOT overwrite the good backup!
            var s3 = new SaveData { ContentVersion = "v1", State = GameState.Map, Progress = new ProgressDto { Coins = 300 } };
            store.Save(s3);
            CollectionAssert.AreEqual(goodBackupBytes, fs.ReadAllBytes(store.BackupPath));
            Assert.AreEqual(300, store.Load().Data.Progress.Coins);
        }

        [Test]
        public void SaveStore_BothDamaged_ReturnsCorrupted()
        {
            var fs = new InMemoryFileSystem();
            var store = new SaveStore(fs, "/saves/player.json");
            fs.WriteAllBytes(store.PrimaryPath, Encoding.UTF8.GetBytes("bad1"));
            fs.WriteAllBytes(store.BackupPath, Encoding.UTF8.GetBytes("bad2"));

            SaveLoadResult loaded = store.Load();
            Assert.AreEqual(SaveLoadStatus.Corrupted, loaded.Status);
            Assert.IsNull(loaded.Data);
        }

        [Test]
        public void SaveStore_UnknownNewerSchema_DetectedAndNotOverwritten()
        {
            var fs = new InMemoryFileSystem();
            var store = new SaveStore(fs, "/saves/player.json");

            string payload = "{\"schemaVersion\":99,\"coins\":500}";
            string checksum = SaveStore.ComputeSha256Hex(payload);
            string envelopeJson = "{\"schemaVersion\":99,\"checksum\":\"" + checksum + "\",\"payload\":\"" + payload.Replace("\"", "\\\"") + "\"}";
            fs.WriteAllBytes(store.PrimaryPath, Encoding.UTF8.GetBytes(envelopeJson));

            SaveLoadResult loaded = store.Load();
            Assert.AreEqual(SaveLoadStatus.UnsupportedNewerSchema, loaded.Status);

            string err;
            Assert.IsFalse(store.TrySave(new SaveData { State = GameState.Map }, out err));
            Assert.IsNotNull(err);
        }

        [Test]
        public void GameSession_StateMachine_AndExactResumeAcrossStates()
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            var clock = new ManualClock(5000L);
            var session = new GameSession(catalog, clock);

            Assert.AreEqual(GameState.Map, session.State);
            Assert.IsFalse(session.OpenScout("L002").Success); // locked

            // Open L003 by marking L001 & L002 complete in progress.
            session.Progress.BestStars["L001"] = 2;
            session.Progress.BestStars["L002"] = 2;

            Assert.IsTrue(session.OpenScout("L003").Success);
            Assert.AreEqual(GameState.Scout, session.State);
            Assert.IsTrue(session.SelectPacks(new Faction[] { Faction.Ember }).Success);
            Assert.IsFalse(session.SelectPacks(new Faction[] { Faction.Frost }).Success); // locked at L3

            Assert.IsTrue(session.EnterDraft().Success);
            Assert.AreEqual(GameState.Draft, session.State);
            Assert.IsTrue(session.BuyOffer(0).Success);

            // Exact resume in Draft.
            GameSession resumedDraft = GameSession.FromSaveData(catalog, clock, session.ToSaveData());
            Assert.AreEqual(GameState.Draft, resumedDraft.State);
            Assert.AreEqual(session.CurrentDraft.Credits, resumedDraft.CurrentDraft.Credits);
            Assert.AreEqual(session.CurrentDraft.Squads.Count, resumedDraft.CurrentDraft.Squads.Count);
            CollectionAssert.AreEqual(session.CurrentDraft.Offers, resumedDraft.CurrentDraft.Offers);

            Assert.IsTrue(resumedDraft.BuyOffer(0).Success);
            Assert.IsTrue(resumedDraft.StartBattle().Success);
            Assert.AreEqual(GameState.Field, resumedDraft.State);

            // Exact resume in Field.
            resumedDraft.SetFieldTick(1);
            GameSession resumedField = GameSession.FromSaveData(catalog, clock, resumedDraft.ToSaveData());
            Assert.AreEqual(GameState.Field, resumedField.State);
            Assert.AreEqual(1, resumedField.CurrentFieldTick);
            Assert.AreEqual(resumedDraft.LastBattleResult.Percent, resumedField.LastBattleResult.Percent);

            Assert.IsTrue(resumedField.AdvanceFromField().Success);
            if (resumedField.State == GameState.Siege)
            {
                resumedField.SetSiegeBeat(1);
                GameSession resumedSiege = GameSession.FromSaveData(catalog, clock, resumedField.ToSaveData());
                Assert.AreEqual(GameState.Siege, resumedSiege.State);
                Assert.AreEqual(1, resumedSiege.CurrentSiegeBeat);
                Assert.IsTrue(resumedSiege.AdvanceFromSiege().Success);
                resumedField = resumedSiege;
            }

            Assert.AreEqual(GameState.Result, resumedField.State);
            int coinsAfterResult = resumedField.Progress.Coins;

            // Resuming in Result never pays coins twice!
            GameSession resumedResult = GameSession.FromSaveData(catalog, clock, resumedField.ToSaveData());
            Assert.AreEqual(GameState.Result, resumedResult.State);
            Assert.AreEqual(coinsAfterResult, resumedResult.Progress.Coins);
        }
    }
}
