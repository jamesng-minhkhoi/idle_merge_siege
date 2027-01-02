using System.Collections.Generic;
using IMS.Domain;
using NUnit.Framework;

namespace IMS.Tests.EditMode
{
    /// <summary>The non-stacking shield and heal experiments.</summary>
    [TestFixture]
    public sealed class CombatStackingTests
    {
        private static ContentCatalog _catalog;
        private static ContentCatalog Catalog
        {
            get { return _catalog ?? (_catalog = TestContentHelper.LoadCatalog()); }
        }

        private static SquadInit S(int id, string unit, int slot, int tier = 1)
        {
            return new SquadInit(id, unit, tier, slot);
        }

        private static FieldResult Run(CombatProfile p, int level, SquadInit[] players, SquadInit[] enemies)
        {
            return FieldSim.Run(Catalog, level, players, enemies, FieldSim.MaxTicks, p);
        }

        private static List<BattleEvent> Of(FieldResult f, BattleEventType type)
        {
            var list = new List<BattleEvent>();
            foreach (BattleEvent e in f.Events)
                if (e.Type == type) list.Add(e);
            return list;
        }

        // Ice Knight opens with 2 from Guard; F04 makes Frost a two-type faction, so synergy offers 1.
        [TestCase(false, 3)]
        [TestCase(true, 2)]
        public void SynergyOnTopOfGuard(bool strongest, int knightShield)
        {
            CombatProfile p = strongest ? CombatProfile.Legacy.WithStrongestShield() : CombatProfile.Legacy;
            // Zero ticks: opening shields only, before any Ward.
            FieldResult f = FieldSim.Run(Catalog, FieldSim.SynergyUnlockLevel,
                new[] { S(1, "F01", 0), S(2, "F04", 4) }, new[] { S(1001, "F01", 0), S(1002, "F04", 4) }, 0, p);
            Assert.AreEqual(knightShield, f.PlayerBuffs.MaxSquadShield);
            Assert.AreEqual(strongest ? 1 : 0, f.PlayerBuffs.ShieldDenied);
            Assert.AreEqual(knightShield, f.EnemyBuffs.MaxSquadShield, "both sides follow one rule");
        }

        [TestCase(1)]
        [TestCase(3)]
        [TestCase(5)]
        public void StrongestShield_NeverExceedsTheLargestGrant(int tier)
        {
            CombatProfile p = CombatProfile.Legacy.WithTierPlusOneWard().WithStrongestShield();
            var team = new[] { S(1, "F01", 0, tier), S(2, "F04", 3, tier), S(3, "F04", 4, tier), S(4, "F04", 5, tier) };
            var foes = new[] { S(1001, "F01", 0, tier), S(1002, "F04", 3, tier), S(1003, "F04", 4, tier), S(1004, "F04", 5, tier) };
            FieldResult f = Run(p, 30, team, foes);
            Assert.LessOrEqual(f.PlayerBuffs.MaxSquadShield, System.Math.Max(2, tier + 1));
            Assert.LessOrEqual(f.EnemyBuffs.MaxSquadShield, System.Math.Max(2, tier + 1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Heals_Reconcile_AndStrongestAllowsOnePerTargetPerTick(bool strongest)
        {
            CombatProfile p = strongest ? CombatProfile.Legacy.WithStrongestHeal() : CombatProfile.Legacy;
            var team = new[] { S(1, "G01", 1, 3), S(2, "G03", 3, 3), S(3, "G03", 4, 3), S(4, "G03", 5, 3) };
            var foes = new[] { S(1001, "E02", 0, 3), S(1002, "E02", 1, 3), S(1003, "E02", 2, 3) };
            FieldResult f = Run(p, 1, team, foes);
            BuffStats b = f.PlayerBuffs;
            Assert.AreEqual(b.HealRequested, b.HealActual + b.Overheal + b.HealDenied);
            Assert.Greater(b.HealRequested, 0);
            if (!strongest)
            {
                Assert.Zero(b.HealDenied);
                return;
            }
            var perTargetTick = new Dictionary<string, int>();
            foreach (BattleEvent e in Of(f, BattleEventType.Heal))
            {
                string key = e.Tick + ":" + e.TargetId;
                int sum;
                perTargetTick.TryGetValue(key, out sum);
                perTargetTick[key] = sum + e.Amount;
            }
            // Three tier 3 Fairies offer 6 each.
            foreach (int total in perTargetTick.Values) Assert.LessOrEqual(total, 6);
        }

        [Test]
        public void NoHealReachesADeadSquad()
        {
            var team = new[] { S(1, "G01", 0), S(2, "G03", 3), S(3, "G03", 4) };
            var foes = new[] { S(1001, "E02", 0, 5), S(1002, "E02", 1, 5) };
            FieldResult f = Run(CombatProfile.Legacy.WithStrongestHeal(), 1, team, foes);
            var dead = new HashSet<int>();
            foreach (BattleEvent e in f.Events)
            {
                if (e.Type == BattleEventType.Death) dead.Add(e.TargetId);
                else if (e.Type == BattleEventType.Heal || e.Type == BattleEventType.Ward)
                    Assert.IsFalse(dead.Contains(e.TargetId));
            }
            Assert.IsNotEmpty(dead);
        }
    }
}
