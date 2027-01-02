using System.Text;
using IMS.App;
using IMS.Domain;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace IMS.Tests.EditMode
{
    /// <summary>New battles use QA V1; a saved battle keeps the rules it started with.</summary>
    public sealed class CombatRulesActivationTests
    {
        private static GameSession Battle(ContentCatalog catalog, IClock clock)
        {
            var session = new GameSession(catalog, clock, new ProgressState(0));
            Assert.IsTrue(session.OpenScout("L001").Success);
            Assert.IsTrue(session.EnterDraft().Success);
            // L001 has no shop: its two Flame Knights wait in reserve. Merge them and field the result.
            Assert.IsTrue(session.MoveOrMerge(CellRef.Reserve(0), CellRef.Reserve(1)).Success);
            Assert.IsTrue(session.MoveOrMerge(CellRef.Reserve(1), CellRef.Board(1)).Success);
            Assert.IsTrue(session.StartBattle().Success);
            return session;
        }

        private static void AssertSame(BattleResult expected, BattleResult actual)
        {
            Assert.AreEqual(expected.Events.Count, actual.Events.Count);
            for (int i = 0; i < expected.Events.Count; i++)
            {
                BattleEvent a = expected.Events[i], b = actual.Events[i];
                Assert.AreEqual(a.Type, b.Type, "event " + i);
                Assert.AreEqual(a.TargetId, b.TargetId, "event " + i);
                Assert.AreEqual(a.Amount, b.Amount, "event " + i);
            }
        }

        [TestCase(SaveData.QaV1CombatRules)]
        [TestCase(SaveData.LegacyCombatRules)]
        public void SavedBattleReloadsUnderItsOwnRules(int rules)
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            var clock = new ManualClock(1700000000L);
            GameSession session = Battle(catalog, clock);
            SaveData save = session.ToSaveData();
            Assert.AreEqual(SaveData.QaV1CombatRules, save.CombatRules);
            save.CombatRules = rules;

            GameSession resumed = GameSession.FromSaveData(catalog, clock, save);

            CombatProfile profile = rules == SaveData.LegacyCombatRules ? CombatProfile.Legacy : CombatProfile.QaV1;
            AssertSame(BattleRunner.Run(catalog, catalog.GetNode("L001"), session.DeployedSquads, profile),
                resumed.LastBattleResult);
            Assert.AreEqual(rules, resumed.ToSaveData().CombatRules);
        }

        // A save file as the earlier build wrote it: no CombatRules key at all, loaded through SaveStore.
        // A Treant tells the rules apart: only the earlier rules give it a Roots shield.
        [Test]
        public void SaveFileWithoutTheRulesKey_ResumesUnderTheEarlierRules()
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            var clock = new ManualClock(1700000000L);
            SaveData save = Battle(catalog, clock).ToSaveData();
            save.CurrentNodeId = "L030";
            save.DeployedSquads.Clear();
            save.DeployedSquads.Add(new SquadInitDto { Id = 1, UnitId = "G01", Tier = 1, Slot = 0 });

            var fs = new InMemoryFileSystem();
            var store = new SaveStore(fs, "mem:/save.json");
            store.Save(save);
            JObject envelope = JObject.Parse(Encoding.UTF8.GetString(fs.ReadAllBytes(store.PrimaryPath)));
            JObject payload = JObject.Parse((string)envelope["payload"]);
            Assert.IsTrue(payload.Remove("CombatRules"));
            string old = payload.ToString(Formatting.None);
            envelope["payload"] = old;
            envelope["checksum"] = SaveStore.ComputeSha256Hex(old);
            fs.WriteAllBytes(store.PrimaryPath, Encoding.UTF8.GetBytes(envelope.ToString(Formatting.None)));

            SaveLoadResult loaded = store.Load();
            Assert.AreEqual(SaveLoadStatus.Ok, loaded.Status, loaded.Error);
            GameSession resumed = GameSession.FromSaveData(catalog, clock, loaded.Data);

            Assert.IsTrue(HasRootsShield(resumed.LastBattleResult));
            Assert.AreEqual(SaveData.LegacyCombatRules, resumed.ToSaveData().CombatRules);
            Assert.IsFalse(HasRootsShield(BattleRunner.Run(catalog, catalog.GetNode("L030"), resumed.DeployedSquads,
                CombatProfile.QaV1)), "the scenario must tell the two rule sets apart");
        }

        private static bool HasRootsShield(BattleResult result)
        {
            foreach (BattleEvent e in result.Events)
                if (e.Type == BattleEventType.Shield && e.Detail == "Roots") return true;
            return false;
        }
    }
}
