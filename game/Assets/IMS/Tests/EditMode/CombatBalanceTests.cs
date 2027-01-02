using System.Collections.Generic;
using IMS.Domain;
using NUnit.Framework;

namespace IMS.Tests.EditMode
{
    /// <summary>Mechanics of the opt-in combat experiments. Level 1: no faction synergy.</summary>
    [TestFixture]
    public sealed class CombatBalanceTests
    {
        private static UnitDef Dummy(string id, Faction faction, int hp, int attack, int range)
        {
            return new UnitDef(id, faction, id, range > 1 ? UnitRole.Ranged : UnitRole.Melee, hp, attack, range, "", "");
        }

        private static ContentCatalog Catalog(params UnitDef[] extra)
        {
            ContentCatalog c = TestContentHelper.LoadCatalog();
            var units = new List<UnitDef>(c.Units);
            units.AddRange(extra);
            return new ContentCatalog(
                c.ContentVersion, units, new List<TierDef>(c.Tiers), c.Affinity, new List<FortDef>(c.Forts),
                c.FortPhase2TickCap, new List<NodeDef>(c.Nodes), c.Economy, c.FixedOffers,
                c.PlayerTierMaxAtLaunch, new Dictionary<int, int>());
        }

        private static SquadInit S(int id, string unit, int slot, int tier = 1)
        {
            return new SquadInit(id, unit, tier, slot);
        }

        private static FieldResult Run(ContentCatalog c, CombatProfile p, SquadInit[] players, SquadInit[] enemies)
        {
            return FieldSim.Run(c, 1, players, enemies, FieldSim.MaxTicks, p);
        }

        private static List<BattleEvent> All(FieldResult f, BattleEventType type, int sourceId)
        {
            var list = new List<BattleEvent>();
            foreach (BattleEvent e in f.Events)
                if (e.Type == type && e.SourceId == sourceId) list.Add(e);
            return list;
        }

        private static CombatProfile Treant { get { return CombatProfile.Legacy.WithTreantHeal(150); } }

        [TestCase(1, 3)]
        [TestCase(2, 5)]
        [TestCase(3, 8)]
        [TestCase(4, 14)]
        [TestCase(5, 22)]
        public void Treant_HealsFifteenPercentOnce_NoStartShield(int tier, int heal)
        {
            ContentCatalog c = TestContentHelper.LoadCatalog();
            int max = FixedMath.SquadHp(c.GetUnit("G01"), c.GetTier(tier));
            ContentCatalog cat = Catalog(Dummy("T_HIT", Faction.Grove, 1000, max / 2 + 1, 1));
            FieldResult f = Run(cat, Treant, new[] { S(1, "G01", 0, tier) }, new[] { S(1001, "T_HIT", 0) });

            Assert.AreEqual(0, All(f, BattleEventType.Shield, 1).Count);
            List<BattleEvent> heals = All(f, BattleEventType.Heal, 1);
            Assert.AreEqual(1, heals.Count, "once per battle, even though it drops below half again");
            Assert.AreEqual(1, heals[0].Tick);
            Assert.AreEqual(heal, heals[0].Amount);
        }

        [Test]
        public void Treant_ExactlyHalfDoesNotHeal_BelowHalfDoes()
        {
            ContentCatalog cat = Catalog(Dummy("T_HIT", Faction.Grove, 1000, 5, 1));
            FieldResult f = Run(cat, Treant, new[] { S(1, "G01", 0) }, new[] { S(1001, "T_HIT", 0) });
            List<BattleEvent> heals = All(f, BattleEventType.Heal, 1);
            Assert.AreEqual(1, heals.Count);
            Assert.AreEqual(3, heals[0].Tick, "20 -> 15 -> 10 (no heal) -> 5 (heal)");
            Assert.AreEqual(8, heals[0].HpAfter);
        }

        [TestCase(6, 1, 11)]
        [TestCase(10, 0, 0)]
        public void Treant_TwoHitsInOneTick_HealAfterBoth_NeverWhenLethal(int attack, int heals, int hpAfter)
        {
            ContentCatalog cat = Catalog(Dummy("T_HIT", Faction.Grove, 1000, attack, 3));
            FieldResult f = Run(cat, Treant,
                new[] { S(1, "G01", 0) },
                new[] { S(1001, "T_HIT", 0), S(1002, "T_HIT", 1) });
            List<BattleEvent> events = All(f, BattleEventType.Heal, 1);
            Assert.AreEqual(heals, events.Count);
            if (heals > 0) Assert.AreEqual(hpAfter, events[0].HpAfter);
        }

        [Test]
        public void Treant_EnemySideHealsToo_AndSiegeGrantsNoShield()
        {
            ContentCatalog cat = Catalog(Dummy("T_HIT", Faction.Grove, 1000, 11, 1));
            FieldResult f = Run(cat, Treant, new[] { S(1, "T_HIT", 0) }, new[] { S(1001, "G01", 0) });
            Assert.AreEqual(1, All(f, BattleEventType.Heal, 1001).Count);

            var survivor = new Combatant(1, TeamSide.Player, cat.GetUnit("G01"), 1, 0, 20, 2);
            SiegeResult siege = SiegeSim.Run(FortRule.GATE, 2, 0, new[] { survivor }, false, SiegeSim.MaxBeats, Treant);
            foreach (BattleEvent e in siege.Events) Assert.AreNotEqual(BattleEventType.Shield, e.Type);
        }

        // E04 hunts the furthest squad, so it reaches past the Guard.
        [TestCase(0, 4, false, 2)]
        [TestCase(0, 4, true, 2)]
        [TestCase(0, 1, false, 2)]
        [TestCase(0, 1, true, 4)]
        [TestCase(4, 1, true, 4)] // a rear Guard protects nobody under the candidate
        public void Guard_CandidateCoversOnlyTheSquadDirectlyBehind(int guardSlot, int allySlot, bool candidate, int firstHit)
        {
            ContentCatalog cat = Catalog(Dummy("T_ALLY", Faction.Ember, 1000, 1, 1));
            CombatProfile p = candidate ? CombatProfile.Legacy.WithGuardBehind() : CombatProfile.Legacy;
            SquadInit[] players = { S(1, "E01", guardSlot), S(2, "T_ALLY", allySlot) };
            FieldResult f = Run(cat, p, players, new[] { S(1001, "E04", 0) });
            List<BattleEvent> hits = All(f, BattleEventType.Attack, 1001);
            Assert.AreEqual(2, hits[0].TargetId);
            Assert.AreEqual(firstHit, hits[0].Amount);
            Assert.AreEqual(4, hits[1].Amount, "one use only");
        }

        [Test]
        public void Guard_CandidateLeavesAtLeastOneDamage()
        {
            // A 1-attack stand-in replaces E04, keeping its reach to the furthest squad.
            ContentCatalog cat = Catalog(Dummy("T_ALLY", Faction.Ember, 1000, 1, 1), Dummy("E04", Faction.Ember, 1000, 1, 3));
            FieldResult f = Run(cat, CombatProfile.Legacy.WithGuardBehind(),
                new[] { S(1, "E01", 0), S(2, "T_ALLY", 4) }, new[] { S(1001, "E04", 0) });
            Assert.AreEqual(1, All(f, BattleEventType.Attack, 1001)[0].Amount);
        }

        [TestCase(0, 4)] // ally behind
        [TestCase(0, 1)] // nobody behind: nearest ally
        [TestCase(4, 1)] // Guard in the rear: nearest ally
        public void Guard_Preferred_FallsBackToNearest(int guardSlot, int allySlot)
        {
            ContentCatalog cat = Catalog(Dummy("T_ALLY", Faction.Ember, 1000, 1, 1));
            FieldResult f = Run(cat, CombatProfile.Legacy.WithGuardBehindPreferred(),
                new[] { S(1, "E01", guardSlot), S(2, "T_ALLY", allySlot) }, new[] { S(1001, "E04", 0) });
            Assert.AreEqual(2, All(f, BattleEventType.Attack, 1001)[0].Amount);
        }

        // Slots 1 and 4 are equally near the Guard: today the lower ID wins; "behind" ignores IDs.
        [TestCase(false, 2)]
        [TestCase(true, 4)]
        public void Guard_Preferred_KeepsItsUseForTheSquadBehind(bool preferred, int firstHit)
        {
            ContentCatalog cat = Catalog(Dummy("T_ALLY", Faction.Ember, 1000, 1, 1));
            FieldResult f = Run(cat, preferred ? CombatProfile.Legacy.WithGuardBehindPreferred() : CombatProfile.Legacy,
                new[] { S(1, "E01", 0), S(2, "T_ALLY", 1), S(3, "T_ALLY", 4) }, new[] { S(1001, "E04", 0) });
            BattleEvent hit = All(f, BattleEventType.Attack, 1001)[0];
            Assert.AreEqual(2, hit.TargetId);
            Assert.AreEqual(firstHit, hit.Amount);
        }

        // Guard at slot 1, nobody behind, allies at slots 0 and 2 are equally near. E04 hits slot 0.
        [TestCase(3, 2, false, 4)]
        [TestCase(3, 2, true, 2)]
        [TestCase(2, 3, false, 2)]
        [TestCase(2, 3, true, 2)]
        public void Guard_PositionTie_PrefersScreenLeft_NotId(int leftId, int rightId, bool byPosition, int firstHit)
        {
            ContentCatalog cat = Catalog(Dummy("T_ALLY", Faction.Ember, 1000, 1, 1));
            CombatProfile p = byPosition
                ? CombatProfile.Legacy.WithGuardBehindByPosition() : CombatProfile.Legacy.WithGuardBehindPreferred();
            FieldResult f = Run(cat, p,
                new[] { S(1, "E01", 1), S(leftId, "T_ALLY", 0), S(rightId, "T_ALLY", 2) }, new[] { S(1001, "E04", 2) });
            BattleEvent hit = All(f, BattleEventType.Attack, 1001)[0];
            Assert.AreEqual(leftId, hit.TargetId);
            Assert.AreEqual(firstHit, hit.Amount);
        }

        // Rear Guard at slot 5: slot 1 (same column) and slot 4 (same row) are equally near.
        [TestCase(false, 4)]
        [TestCase(true, 2)]
        public void Guard_PositionTie_PrefersSameColumn(bool byPosition, int firstHit)
        {
            ContentCatalog cat = Catalog(Dummy("T_ALLY", Faction.Ember, 1000, 1, 1), Dummy("T_HIT", Faction.Ember, 1000, 4, 3));
            CombatProfile p = byPosition
                ? CombatProfile.Legacy.WithGuardBehindByPosition() : CombatProfile.Legacy.WithGuardBehindPreferred();
            FieldResult f = Run(cat, p,
                new[] { S(1, "E01", 5), S(2, "T_ALLY", 4), S(3, "T_ALLY", 1) }, new[] { S(1001, "T_HIT", 1) });
            BattleEvent hit = All(f, BattleEventType.Attack, 1001)[0];
            Assert.AreEqual(3, hit.TargetId);
            Assert.AreEqual(firstHit, hit.Amount);
        }

        [TestCase(1, 2)]
        [TestCase(3, 4)]
        [TestCase(5, 6)]
        public void Spirit_TierPlusOne_Grant(int tier, int amount)
        {
            ContentCatalog cat = Catalog(Dummy("T_LOW", Faction.Frost, 6, 1, 1), Dummy("T_WALL", Faction.Frost, 10000, 1, 1));
            FieldResult f = Run(cat, CombatProfile.Legacy.WithTierPlusOneWard(),
                new[] { S(1, "T_WALL", 0), S(2, "T_LOW", 5), S(3, "F04", 4, tier) }, new[] { S(1001, "T_WALL", 0) });
            Assert.AreEqual(amount, All(f, BattleEventType.Ward, 3)[0].Amount);
        }

        // The ally holds 2 shield: below a tier 2 grant of 3 it gets all 3; at a tier 1 grant of 2 it gets nothing.
        [TestCase(1, 0)]
        [TestCase(2, 3)]
        public void Spirit_TierPlusOne_ThresholdIsTheGrant(int tier, int amount)
        {
            ContentCatalog cat = Catalog(Dummy("F01", Faction.Frost, 6, 1, 1), Dummy("T_WALL", Faction.Frost, 10000, 1, 1));
            FieldResult f = Run(cat, CombatProfile.Legacy.WithTierPlusOneWard(),
                new[] { S(1, "T_WALL", 0), S(2, "F01", 5), S(3, "F04", 4, tier) }, new[] { S(1001, "T_WALL", 0) });
            int first = 0;
            foreach (BattleEvent e in All(f, BattleEventType.Ward, 3))
                if (e.Tick == 3) first += e.Amount;
            Assert.AreEqual(amount, first);
        }

        private static CombatProfile ApprovedWard
        {
            get { return CombatProfile.ComboWitch4GuardByPosition.WithTierPlusOneWardCapped(); }
        }

        // Two Spirits act on the same tick: the first fills the target to tier + 1, the second attacks instead.
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void CappedWard_TwoSpirits_NeverExceedTierPlusOne(int tier)
        {
            ContentCatalog cat = Catalog(Dummy("T_LOW", Faction.Frost, 2, 1, 1), Dummy("T_WALL", Faction.Frost, 10000, 1, 1));
            FieldResult f = Run(cat, ApprovedWard,
                // The front wall keeps the enemy busy; both Spirits can reach it from the flanks.
                new[] { S(1, "T_WALL", 1), S(2, "T_LOW", 7), S(3, "F04", 0, tier), S(4, "F04", 2, tier) },
                new[] { S(1001, "T_WALL", 1) });
            int granted = 0;
            foreach (BattleEvent e in All(f, BattleEventType.Ward, 3))
                if (e.Tick == 3) granted += e.Amount;
            Assert.AreEqual(tier + 1, granted);
            Assert.AreEqual(0, All(f, BattleEventType.Ward, 4).FindAll(e => e.Tick == 3).Count);
            Assert.AreEqual(1, All(f, BattleEventType.Attack, 4).FindAll(e => e.Tick == 3).Count, "falls back to its attack");
            Assert.AreEqual(tier + 1, f.PlayerBuffs.MaxSquadShield);
        }

        // The ally opens with 2 from Guard: the event carries only what was missing, and a shield already at
        // or above the cap is left alone.
        [TestCase(1, 0)]
        [TestCase(2, 1)]
        [TestCase(3, 2)]
        [TestCase(5, 4)]
        public void CappedWard_GrantsOnlyTheMissingAmount(int tier, int amount)
        {
            ContentCatalog cat = Catalog(Dummy("F01", Faction.Frost, 2, 1, 1), Dummy("T_WALL", Faction.Frost, 10000, 1, 1));
            FieldResult f = Run(cat, ApprovedWard,
                new[] { S(1, "T_WALL", 1), S(2, "F01", 7), S(3, "F04", 0, tier) }, new[] { S(1001, "T_WALL", 1) });
            int granted = 0;
            foreach (BattleEvent e in All(f, BattleEventType.Ward, 3))
                if (e.Tick == 3) granted += e.Amount;
            Assert.AreEqual(amount, granted);
            Assert.AreEqual(2 + amount, f.PlayerBuffs.MaxSquadShield);
        }

        // Two tier 2 Spirits pick the same ally, which holds its own 2 shield, on the same tick.
        [TestCase(false, 2)]
        [TestCase(true, 4)]
        public void Spirits_SameTick_OnlyOneWards(bool overfill, int amount)
        {
            ContentCatalog cat = Catalog(Dummy("F01", Faction.Frost, 6, 1, 1), Dummy("T_WALL", Faction.Frost, 1000, 1, 1));
            CombatProfile p = overfill ? CombatProfile.Legacy.WithTierWardOverfill() : CombatProfile.Legacy.WithTierWard();
            FieldResult f = Run(cat, p,
                new[] { S(1, "T_WALL", 0), S(2, "F01", 5), S(3, "F04", 4, 2), S(4, "F04", 1, 2) },
                new[] { S(1001, "T_WALL", 0) });

            var wards = new List<BattleEvent>();
            foreach (BattleEvent e in f.Events)
                if (e.Type == BattleEventType.Ward && e.Tick == 3) wards.Add(e);
            Assert.AreEqual(1, wards.Count);
            Assert.AreEqual(amount, wards[0].Amount);
            Assert.AreEqual(1, All(f, BattleEventType.Attack, 4).FindAll(e => e.Tick == 3).Count);
        }

        // A tier 2 Spirit (cap 4) wards an ally that still holds its own 2 shield.
        [TestCase(false, 2)]
        [TestCase(true, 4)]
        public void Spirit_StrictCapFills_OverfillAddsInFull(bool overfill, int amount)
        {
            ContentCatalog cat = Catalog(Dummy("F01", Faction.Frost, 6, 1, 1), Dummy("T_WALL", Faction.Frost, 1000, 1, 1));
            CombatProfile p = overfill ? CombatProfile.Legacy.WithTierWardOverfill() : CombatProfile.Legacy.WithTierWard();
            FieldResult f = Run(cat, p,
                new[] { S(1, "T_WALL", 0), S(2, "F01", 5), S(3, "F04", 4, 2) }, new[] { S(1001, "T_WALL", 0) });
            List<BattleEvent> wards = All(f, BattleEventType.Ward, 3);
            Assert.AreEqual(3, wards[0].Tick);
            Assert.AreEqual(2, wards[0].TargetId);
            Assert.AreEqual(amount, wards[0].Amount);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void IceKnight_ShieldedAtTheHit_ResistsTheFirstChill(bool witchIsPlayer)
        {
            ContentCatalog c = TestContentHelper.LoadCatalog();
            var witch = new[] { S(witchIsPlayer ? 1 : 1001, "F02", 0) };
            var knight = new[] { S(witchIsPlayer ? 1001 : 1, "F01", 0) };
            SquadInit[] players = witchIsPlayer ? witch : knight;
            SquadInit[] enemies = witchIsPlayer ? knight : witch;

            FieldResult legacy = Run(c, CombatProfile.Legacy, players, enemies);
            Assert.AreEqual(1, All(legacy, BattleEventType.Chill, witch[0].Id).Count);

            FieldResult f = Run(c, CombatProfile.Legacy.WithIceKnightResist(), players, enemies);
            Assert.AreEqual(0, All(f, BattleEventType.Chill, witch[0].Id).Count, "4 damage eats the shield, still resisted");
            Assert.AreEqual(0, All(f, BattleEventType.Skip, knight[0].Id).Count);
        }

        [Test]
        public void IceKnight_ShieldAlreadyGone_IsChilled()
        {
            ContentCatalog cat = Catalog(Dummy("T_HIT", Faction.Frost, 1000, 5, 3));
            FieldResult f = Run(cat, CombatProfile.Legacy.WithIceKnightResist(),
                new[] { S(1, "F01", 0) },
                new[] { S(1001, "T_HIT", 1), S(1002, "F02", 0) });
            Assert.AreEqual(1, All(f, BattleEventType.Chill, 1002).Count);
        }

        [TestCase(1)]
        [TestCase(2)]
        public void Witch_EveryFourthAttack_NeverLocksATarget(int witches)
        {
            ContentCatalog cat = Catalog(Dummy("T_WALL", Faction.Frost, 1000, 1, 1));
            var players = new List<SquadInit> { S(1, "T_WALL", 0), S(2, "F02", 4) };
            if (witches == 2) players.Add(S(3, "F02", 5));
            FieldResult f = Run(cat, CombatProfile.Legacy.WithWitchEveryFourth(), players.ToArray(), new[] { S(1001, "T_WALL", 0) });

            var chillTicks = new List<int>();
            foreach (BattleEvent e in f.Events)
                if (e.Type == BattleEventType.Chill) chillTicks.Add(e.Tick);
            CollectionAssert.AreEqual(new[] { 1, 5, 9, 13, 17 }, chillTicks, "one Chill per proc, never two in a tick");

            int last = -10;
            foreach (BattleEvent e in All(f, BattleEventType.Skip, 1001))
            {
                Assert.Greater(e.Tick - last, 1, "skipped twice in a row");
                last = e.Tick;
            }
        }

        [TestCase(false, 2)]
        [TestCase(true, 1)]
        public void Spirits_TierWard_DoesNotOverfill_SecondOneAttacks(bool candidate, int wards)
        {
            ContentCatalog cat = Catalog(Dummy("T_LOW", Faction.Frost, 6, 1, 1), Dummy("T_WALL", Faction.Frost, 1000, 1, 1));
            CombatProfile p = candidate ? CombatProfile.Legacy.WithTierWard() : CombatProfile.Legacy;
            FieldResult f = Run(cat, p,
                new[] { S(1, "T_LOW", 0), S(2, "F04", 4), S(3, "F04", 5) },
                new[] { S(1001, "T_WALL", 0) });

            int count = 0;
            foreach (BattleEvent e in f.Events)
                if (e.Type == BattleEventType.Ward && e.Tick == 3) { count++; Assert.AreEqual(2, e.Amount); }
            Assert.AreEqual(wards, count);
            int attacks = All(f, BattleEventType.Attack, 3).FindAll(e => e.Tick == 3).Count;
            Assert.AreEqual(candidate ? 1 : 0, attacks);
        }

        // E04 (Ember) removes the 1 HP ally on tick 1; Frost has the advantage, so the Golem hits 5, or 6 when Sturdy.
        [TestCase(GolemRule.Dynamic, 5, 6)]
        [TestCase(GolemRule.LockedSoloColumn, 5, 5)]
        [TestCase(GolemRule.AllyBehind, 6, 5)]
        public void Golem_Variants_WhenTheAllyBehindDies(GolemRule rule, int first, int second)
        {
            ContentCatalog cat = Catalog(Dummy("T_WEAK", Faction.Frost, 1, 1, 1));
            FieldResult f = Run(cat, CombatProfile.Legacy.WithGolem(rule),
                new[] { S(1, "F03", 0), S(2, "T_WEAK", 4) },
                new[] { S(1001, "E04", 0) });
            List<BattleEvent> hits = All(f, BattleEventType.Attack, 1);
            Assert.AreEqual(first, hits[0].Amount);
            Assert.AreEqual(second, hits[1].Amount);
        }

        [TestCase(GolemRule.Dynamic, 6)]
        [TestCase(GolemRule.LockedSoloColumn, 6)]
        [TestCase(GolemRule.AllyBehind, 5)]
        public void Golem_Variants_StartingAlone(GolemRule rule, int hit)
        {
            ContentCatalog c = TestContentHelper.LoadCatalog();
            FieldResult f = Run(c, CombatProfile.Legacy.WithGolem(rule), new[] { S(1, "F03", 0) }, new[] { S(1001, "E04", 0) });
            Assert.AreEqual(hit, All(f, BattleEventType.Attack, 1)[0].Amount);
        }

        [Test]
        public void NoProfile_EqualsLegacy_OnEveryCampaignEnemyLine()
        {
            ContentCatalog c = TestContentHelper.LoadCatalog();
            SquadInit[] players = { S(1, "G01", 0, 3), S(2, "E01", 1, 3), S(3, "F04", 4, 3), S(4, "F02", 5, 3) };
            foreach (NodeDef node in c.Nodes)
            {
                BattleResult a = BattleRunner.Run(c, node, players);
                BattleResult b = BattleRunner.Run(c, node, players, CombatProfile.Legacy);
                Assert.AreEqual(a.Events.Count, b.Events.Count, node.Id);
                Assert.AreEqual(a.Stars, b.Stars, node.Id);
            }
        }
    }
}
