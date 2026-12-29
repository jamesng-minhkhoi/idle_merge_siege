using System;
using System.Collections.Generic;
using IMS.App;
using IMS.Domain;
using NUnit.Framework;

namespace IMS.Tests.EditMode
{
    [TestFixture]
    public sealed class NumbersAndBoardTests
    {
        [Test]
        public void HalfUpRounding_PermilleMultipliers_Exact()
        {
            Assert.AreEqual(1, FixedMath.MulPermille(1, 500));
            Assert.AreEqual(0, FixedMath.MulPermille(1, 499));
            Assert.AreEqual(22, FixedMath.MulPermille(13, 1700)); // 22.1 -> 22
            Assert.AreEqual(8, FixedMath.MulPermille(5, 1650));   // 8.25 -> 8
            Assert.AreEqual(1, FixedMath.MulPermille(4, 350));    // 1.4 -> 1
            Assert.AreEqual(2, FixedMath.MulPermille(5, 350));    // 1.75 -> 2
            Assert.AreEqual(6, FixedMath.MulPermille(5, 1250));   // 6.25 -> 6
            Assert.AreEqual(3, FixedMath.MulPermille(2, 1250));   // 2.5 -> 3 (half-up)
            Assert.AreEqual(4, FixedMath.MulPermille(5, 800));    // 4.0 -> 4
        }

        [Test]
        public void SquadStats_UsePermilleMultipliersFromContent()
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            UnitDef e02 = catalog.GetUnit("E02");
            Assert.IsNotNull(e02);
            Assert.AreEqual(13, FixedMath.SquadHp(e02, catalog.GetTier(1)));
            Assert.AreEqual(5, FixedMath.SquadAttack(e02, catalog.GetTier(1)));
            Assert.AreEqual(22, FixedMath.SquadHp(e02, catalog.GetTier(2)));
            Assert.AreEqual(8, FixedMath.SquadAttack(e02, catalog.GetTier(2)));
            Assert.AreEqual(1700, catalog.GetTier(2).HpPermille);
            Assert.AreEqual(1650, catalog.GetTier(2).AttackPermille);
        }

        [Test]
        public void Affinity_CyclePermilles_Exact()
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            AffinityDef aff = catalog.Affinity;
            Assert.AreEqual(1250, aff.GetPermille(Faction.Ember, Faction.Grove));
            Assert.AreEqual(1250, aff.GetPermille(Faction.Grove, Faction.Frost));
            Assert.AreEqual(1250, aff.GetPermille(Faction.Frost, Faction.Ember));
            Assert.AreEqual(800, aff.GetPermille(Faction.Grove, Faction.Ember));
            Assert.AreEqual(800, aff.GetPermille(Faction.Frost, Faction.Grove));
            Assert.AreEqual(800, aff.GetPermille(Faction.Ember, Faction.Frost));
            Assert.AreEqual(1000, aff.GetPermille(Faction.Ember, Faction.Ember));
            Assert.AreEqual(1000, aff.GetPermille(Faction.Grove, Faction.Grove));
            Assert.AreEqual(1000, aff.GetPermille(Faction.Frost, Faction.Frost));
        }

        [Test]
        public void BoardOpeningOrders_L1ToL5_And_L6Plus()
        {
            CollectionAssert.AreEqual(
                new int[] { 1, 2, 0, 3, 5, 6, 4, 7 },
                BoardGeometry.GetOpenSlots(5, 8));
            CollectionAssert.AreEqual(
                new int[] { 1, 2, 0 },
                BoardGeometry.GetOpenSlots(4, 3));
            CollectionAssert.AreEqual(
                new int[] { 1, 2, 5, 6, 0, 4, 3, 7 },
                BoardGeometry.GetOpenSlots(6, 8));
            CollectionAssert.AreEqual(
                new int[] { 1, 2, 5, 6 },
                BoardGeometry.GetOpenSlots(6, 4));
        }

        [Test]
        public void UnlockRules_ExactByLevel()
        {
            CollectionAssert.AreEqual(new string[] { "E02" }, UnlockRules.GetUnlockedUnits(1));
            CollectionAssert.AreEqual(new string[] { "E02" }, UnlockRules.GetUnlockedUnits(4));
            CollectionAssert.AreEqual(new string[] { "E01", "E02" }, UnlockRules.GetUnlockedUnits(5));
            CollectionAssert.AreEqual(new string[] { "E01", "E02", "E03" }, UnlockRules.GetUnlockedUnits(6));
            CollectionAssert.AreEqual(new string[] { "E01", "E02", "E03", "G01", "G02", "G04" }, UnlockRules.GetUnlockedUnits(8));
            CollectionAssert.AreEqual(new string[] { "E01", "E02", "E03", "G01", "G02", "G03", "G04" }, UnlockRules.GetUnlockedUnits(12));
            CollectionAssert.AreEqual(new string[] { "E01", "E02", "E03", "E04", "G01", "G02", "G03", "G04" }, UnlockRules.GetUnlockedUnits(13));
            CollectionAssert.AreEqual(
                new string[] { "E01", "E02", "E03", "E04", "F01", "F02", "F03", "F04", "G01", "G02", "G03", "G04" },
                UnlockRules.GetUnlockedUnits(21));

            CollectionAssert.AreEqual(new Faction[] { Faction.Ember }, UnlockRules.GetUnlockedPacks(7));
            CollectionAssert.AreEqual(new Faction[] { Faction.Ember, Faction.Grove }, UnlockRules.GetUnlockedPacks(8));
            CollectionAssert.AreEqual(new Faction[] { Faction.Ember, Faction.Grove, Faction.Frost }, UnlockRules.GetUnlockedPacks(21));
        }

        [Test]
        public void ContentLoader_LoadsAll240Nodes_WithUniqueSeeds()
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            Assert.AreEqual(240, catalog.Nodes.Count);
            Assert.AreEqual(12, catalog.Units.Count);
            Assert.AreEqual(5, catalog.Tiers.Count);
            Assert.AreEqual(5, catalog.Forts.Count);
            Assert.AreEqual(12, catalog.FortPhase2TickCap);

            var seeds = new HashSet<long>();
            for (int i = 0; i < catalog.Nodes.Count; i++)
            {
                NodeDef node = catalog.Nodes[i];
                Assert.IsTrue(seeds.Add(node.Seed), "Duplicate seed on " + node.Id);
            }
            Assert.AreEqual(240, seeds.Count);
        }

        [Test]
        public void FixedOffers_L003ToL008_ValidNewUnitAndLastShopMatch()
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            var expectedNewUnits = new Dictionary<string, string[]>
            {
                { "L005", new string[] { "E01" } },
                { "L006", new string[] { "E03" } },
                { "L008", new string[] { "G01", "G02", "G04" } }
            };

            for (int lvl = 3; lvl <= 8; lvl++)
            {
                string nodeId = "L" + lvl.ToString("D3");
                NodeDef node = catalog.GetNode(nodeId);
                Assert.IsNotNull(node);

                IEnumerable<Faction> packs;
                Assert.IsTrue(catalog.FixedOffers.TryGetPacksForNode(nodeId, out packs), "Missing fixed offers for " + nodeId);

                if (lvl == 8)
                {
                    var packSet = new HashSet<Faction>(packs);
                    Assert.IsTrue(packSet.Contains(Faction.Ember));
                    Assert.IsTrue(packSet.Contains(Faction.Grove));
                }

                List<string> unlocked = UnlockRules.GetUnlockedUnits(lvl);
                var unlockedSet = new HashSet<string>(unlocked, StringComparer.Ordinal);
                var allowedSet = new HashSet<string>(catalog.ExpandAllowedUnitIds(node), StringComparer.Ordinal);

                foreach (Faction pack in packs)
                {
                    IReadOnlyList<IReadOnlyList<string>> shops;
                    Assert.IsTrue(catalog.FixedOffers.TryGetShops(nodeId, pack, out shops));
                    Assert.GreaterOrEqual(shops.Count, node.Budget);

                    // Pool for this node + pack
                    var pool = DraftSession.BuildPool(catalog, node, new Faction[] { pack }, unlocked);
                    IReadOnlyList<string> lastShop = shops[node.Budget - 1];
                    for (int p = 0; p < pool.Count; p++)
                    {
                        bool present = false;
                        for (int o = 0; o < lastShop.Count; o++)
                        {
                            if (string.Equals(lastShop[o], pool[p], StringComparison.Ordinal))
                            {
                                present = true;
                                break;
                            }
                        }
                        Assert.IsTrue(present, nodeId + "/" + pack + " last affordable shop missing pool unit " + pool[p]);
                    }

                    // Shop 1 contains new unit(s) matching this pack
                    string[] newUnits;
                    if (expectedNewUnits.TryGetValue(nodeId, out newUnits))
                    {
                        IReadOnlyList<string> shop1 = shops[0];
                        for (int n = 0; n < newUnits.Length; n++)
                        {
                            if (catalog.GetUnit(newUnits[n]).Faction == pack)
                            {
                                Assert.IsTrue(Contains(shop1, newUnits[n]), nodeId + "/" + pack + " shop 1 missing new unit " + newUnits[n]);
                            }
                        }
                    }

                    for (int s = 0; s < shops.Count; s++)
                    {
                        Assert.AreEqual(3, shops[s].Count);
                        for (int o = 0; o < 3; o++)
                        {
                            string uid = shops[s][o];
                            Assert.IsTrue(unlockedSet.Contains(uid));
                            Assert.IsTrue(allowedSet.Contains(uid));
                            Assert.AreEqual(pack, catalog.GetUnit(uid).Faction);
                        }
                    }
                }
            }

            // L003 shop 1 all Flame Knight
            IReadOnlyList<IReadOnlyList<string>> l003Shops;
            Assert.IsTrue(catalog.FixedOffers.TryGetShops("L003", Faction.Ember, out l003Shops));
            CollectionAssert.AreEqual(new string[] { "E02", "E02", "E02" }, l003Shops[0]);
        }

        [Test]
        public void ContentLoader_RejectsDuplicateEnemySlotsAndDuplicateSeeds()
        {
            string units = @"{""units"":[{""id"":""E02"",""faction"":""Ember"",""name"":""K"",""role"":""Melee"",""hp"":13,""attack"":5,""range"":1,""ability"":"""",""silhouette"":""""}],""tiers"":[{""tier"":1,""hp_multiplier"":1,""attack_multiplier"":1}],""affinity"":{""Ember"":""Grove"",""Grove"":""Frost"",""Frost"":""Ember"",""advantage"":1.25,""disadvantage"":0.8,""neutral"":1}}";
            string forts = @"{""rules"":[{""id"":""GATE"",""name"":""Gate"",""base_goal"":2}],""phase2_tick_cap"":12}";
            string econ = @"{""currencies"":{""coin"":{""first_clear_normal"":25,""elite"":30,""boss"":40,""third_star_bonus_once"":5,""replay"":0,""initial"":0},""idle"":{""starts_after_level"":4,""coins_per_hour_base"":6,""plus_per_cleared_chapter"":2,""max_rate"":24,""cap_hours"":12}}}";
            string badCamp = @"{""nodes"":[
                {""id"":""L001"",""level"":1,""chapter"":1,""chapter_name"":""C"",""position"":1,""release_band"":""PUBLIC"",""category"":""FTUE"",""label"":""A"",""challenge"":"""",""seed"":123,""slots"":1,""budget"":2,""draft"":""fixed"",""allowed"":[""E02""],""pack_limit"":1,""max_tier"":1,""enemies"":[{""slot"":1,""unit"":""E02"",""tier"":1},{""slot"":1,""unit"":""E02"",""tier"":1}],""fort"":""GATE"",""fort_goal"":2,""reward_coin_first_clear"":25,""third_star"":"""",""prerequisite"":null,""prereq_stars"":2},
                {""id"":""L002"",""level"":2,""chapter"":1,""chapter_name"":""C"",""position"":2,""release_band"":""PUBLIC"",""category"":""FTUE"",""label"":""B"",""challenge"":"""",""seed"":123,""slots"":1,""budget"":2,""draft"":""fixed"",""allowed"":[""E02""],""pack_limit"":1,""max_tier"":1,""enemies"":[{""slot"":0,""unit"":""E02"",""tier"":1}],""fort"":""GATE"",""fort_goal"":2,""reward_coin_first_clear"":25,""third_star"":"""",""prerequisite"":""L001"",""prereq_stars"":2}
            ]}";

            Assert.Throws<ContentValidationException>(() =>
                ContentLoader.LoadFromJsonStrings(badCamp, units, forts, econ));
        }

        private static bool Contains(IReadOnlyList<string> list, string value)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i], value, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
