using System;
using System.Collections.Generic;
using IMS.Domain;
using NUnit.Framework;

namespace IMS.Tests.EditMode
{
    [TestFixture]
    public sealed class CombatAndSiegeTests
    {
        [Test]
        public void L001_MergedSquad_WinsWithThreeStars()
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            NodeDef l001 = catalog.GetNode("L001");
            // Merged E02 T2 placed in open cell slot 1.
            BattleResult result = BattleRunner.Run(
                catalog,
                l001,
                new SquadInit[] { new SquadInit(1, "E02", 2, 1) });

            Assert.IsTrue(result.Won);
            Assert.AreEqual(100, result.Percent);
            Assert.AreEqual(3, result.Stars);
        }

        [Test]
        public void L001_UnmergedSquad_DoesNotWin()
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            NodeDef l001 = catalog.GetNode("L001");
            BattleResult result = BattleRunner.Run(
                catalog,
                l001,
                new SquadInit[] { new SquadInit(1, "E02", 1, 1) });

            Assert.IsFalse(result.Won);
        }

        [Test]
        public void Ability_E01_GuardAura_ReducesFirstHitOnNearestAlly()
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            FieldResult field = FieldSim.Run(
                catalog,
                1,
                new SquadInit[]
                {
                    new SquadInit(1, "E01", 1, 0),
                    new SquadInit(2, "E02", 1, 1)
                },
                new SquadInit[]
                {
                    new SquadInit(1001, "G02", 1, 1) // Grove into Ember is a disadvantage: round(5 * 0.8) = 4
                });

            BattleEvent hit1 = FindEvent(field.Events, BattleEventType.Attack, 1, 1001, 2);
            BattleEvent hit2 = FindEvent(field.Events, BattleEventType.Attack, 2, 1001, 2);
            Assert.IsNotNull(hit1);
            Assert.IsNotNull(hit2);
            Assert.AreEqual(2, hit1.Amount); // 4 - 2 GuardAura
            Assert.AreEqual(11, hit1.HpAfter);
            Assert.AreEqual(4, hit2.Amount); // full damage after GuardAura consumed
            Assert.AreEqual(7, hit2.HpAfter);
        }

        [Test]
        public void Ability_E02_Vanguard_And_G01_Roots()
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            FieldResult field = FieldSim.Run(
                catalog,
                1,
                new SquadInit[] { new SquadInit(1, "E02", 1, 0) },
                new SquadInit[] { new SquadInit(1001, "G01", 1, 0) }); // HP 20, Roots +2 shield

            BattleEvent shieldEv = FindEvent(field.Events, BattleEventType.Shield, 0, 1001, 1001);
            Assert.IsNotNull(shieldEv);
            Assert.AreEqual(2, shieldEv.Amount);

            // E02 vs G01: Ember > Grove (1250) -> round(5 * 1.25) = 6; +1 Vanguard = 7 on tick 1.
            // G01 has 2 shield -> absorbs 2 -> 5 HP dmg -> 15 HP left.
            BattleEvent hit1 = FindEvent(field.Events, BattleEventType.Attack, 1, 1, 1001);
            BattleEvent hit2 = FindEvent(field.Events, BattleEventType.Attack, 2, 1, 1001);
            Assert.AreEqual(7, hit1.Amount);
            Assert.AreEqual(15, hit1.HpAfter);
            Assert.AreEqual(6, hit2.Amount);
            Assert.AreEqual(9, hit2.HpAfter);
        }

        [Test]
        public void Ability_E03_Splash_HitsLowestIdAdjacentEnemy()
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            FieldResult field = FieldSim.Run(
                catalog,
                1,
                new SquadInit[] { new SquadInit(1, "E03", 1, 1) },
                new SquadInit[]
                {
                    new SquadInit(1001, "G02", 1, 1), // primary target (dist 1)
                    new SquadInit(1002, "G04", 1, 0), // adjacent lowest ID
                    new SquadInit(1003, "G04", 1, 2)  // adjacent higher ID
                });

            // E03 vs G02: round(4 * 1250 / 1000) = 5. Splash = round(5 * 350 / 1000) = 2.
            BattleEvent atk = FindEvent(field.Events, BattleEventType.Attack, 1, 1, 1001);
            BattleEvent splash = FindEvent(field.Events, BattleEventType.Splash, 1, 1, 1002);
            Assert.IsNotNull(atk);
            Assert.IsNotNull(splash);
            Assert.AreEqual(5, atk.Amount);
            Assert.AreEqual(2, splash.Amount);
            Assert.AreEqual(12, splash.HpAfter);
        }

        [Test]
        public void Ability_E04_Hunter_TargetsFurthestEligible()
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            FieldResult field = FieldSim.Run(
                catalog,
                1,
                new SquadInit[] { new SquadInit(1, "E04", 1, 1) }, // range 3
                new SquadInit[]
                {
                    new SquadInit(1001, "G01", 1, 1), // dist 1
                    new SquadInit(1002, "G02", 1, 7)  // rear col 3, unshielded -> dist 3
                });

            BattleEvent atk = FindEvent(field.Events, BattleEventType.Attack, 1, 1, 1002);
            Assert.IsNotNull(atk);

            // Contrast: ordinary ranged G02 targets nearest (1001).
            FieldResult ranged = FieldSim.Run(
                catalog,
                1,
                new SquadInit[] { new SquadInit(1, "G02", 1, 1) },
                new SquadInit[]
                {
                    new SquadInit(1001, "G01", 1, 1),
                    new SquadInit(1002, "G02", 1, 7)
                });
            Assert.IsNotNull(FindEvent(ranged.Events, BattleEventType.Attack, 1, 1, 1001));
        }

        [Test]
        public void Ability_G03_Heal_EveryThirdAction_AndAttacksWhenNobodyWounded()
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            FieldResult field = FieldSim.Run(
                catalog,
                1,
                new SquadInit[]
                {
                    new SquadInit(1, "G03", 1, 4), // rear col 0 (shielded by G01, depth 1 -> dist 2 <= range 2)
                    new SquadInit(2, "G01", 1, 0)  // front col 0 (takes hits from F03)
                },
                new SquadInit[]
                {
                    new SquadInit(1001, "F03", 1, 0)
                });

            BattleEvent heal = FindEvent(field.Events, BattleEventType.Heal, 3, 1, 2);
            Assert.IsNotNull(heal);
            Assert.AreEqual(2, heal.Amount); // 2 * tier 1

            // Nobody wounded on L12 with Roots(2) + Synergy(1) = 3 shield and E01 GuardAura(-2):
            // tick 1: enemy G01 hits for 2 -> GuardAura -2 -> min 1 (shield 3->2, HP 20)
            // tick 2: enemy G01 hits for 2 -> shield 2->0, HP 20
            // tick 3: nobody wounded -> G03 attacks instead of healing!
            FieldResult noHeal = FieldSim.Run(
                catalog,
                12,
                new SquadInit[]
                {
                    new SquadInit(1, "G03", 1, 4),
                    new SquadInit(2, "G01", 1, 0),
                    new SquadInit(3, "E01", 1, 1)
                },
                new SquadInit[]
                {
                    new SquadInit(1001, "G01", 1, 0)
                });
            Assert.IsNull(FindEvent(noHeal.Events, BattleEventType.Heal, 3, 1, 2));
            Assert.IsNotNull(FindEvent(noHeal.Events, BattleEventType.Attack, 3, 1, 1001));
        }

        [Test]
        public void Ability_G04_Armor_And_StacksWithE01GuardAura()
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            // Armor alone: G02 (atk 5) vs G04 -> tick 1: 3 dmg (11 HP), tick 2: 5 dmg (6 HP).
            FieldResult solo = FieldSim.Run(
                catalog,
                1,
                new SquadInit[] { new SquadInit(1, "G04", 1, 0) },
                new SquadInit[] { new SquadInit(1001, "G02", 1, 0) });

            BattleEvent h1 = FindEvent(solo.Events, BattleEventType.Attack, 1, 1001, 1);
            BattleEvent h2 = FindEvent(solo.Events, BattleEventType.Attack, 2, 1001, 1);
            Assert.AreEqual(3, h1.Amount);
            Assert.AreEqual(11, h1.HpAfter);
            Assert.AreEqual(5, h2.Amount);
            Assert.AreEqual(6, h2.HpAfter);

            // Stacked E01 GuardAura (-2) + G04 Armor (-2) = -4 total -> 5 - 4 = 1 dmg!
            FieldResult stacked = FieldSim.Run(
                catalog,
                1,
                new SquadInit[]
                {
                    new SquadInit(1, "G04", 1, 0),
                    new SquadInit(2, "E01", 1, 1)
                },
                new SquadInit[] { new SquadInit(1001, "G02", 1, 0) });
            BattleEvent s1 = FindEvent(stacked.Events, BattleEventType.Attack, 1, 1001, 1);
            Assert.AreEqual(1, s1.Amount);
            Assert.AreEqual(13, s1.HpAfter);
        }

        [Test]
        public void Ability_F01_Guard_FieldStartOnly_NotSiegeStart()
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            var f01Unit = catalog.GetUnit("F01");
            var g01Unit = catalog.GetUnit("G01");

            FieldResult field = FieldSim.Run(
                catalog,
                1,
                new SquadInit[]
                {
                    new SquadInit(1, "F01", 1, 0),
                    new SquadInit(2, "G01", 1, 1)
                },
                new SquadInit[0]);

            Assert.IsNotNull(FindEvent(field.Events, BattleEventType.Shield, 0, 1, 1));
            Assert.IsNotNull(FindEvent(field.Events, BattleEventType.Shield, 0, 2, 2));

            SiegeResult siege = SiegeSim.Run(FortRule.GATE, 2, 1, field.GetLivingPlayers(), false);
            Assert.IsNull(FindEvent(siege.Events, BattleEventType.Shield, 0, 1, 1)); // F01: field start only
            Assert.IsNotNull(FindEvent(siege.Events, BattleEventType.Shield, 0, 2, 2)); // G01: each phase
            Assert.IsNotNull(f01Unit);
            Assert.IsNotNull(g01Unit);
        }

        [Test]
        public void Ability_F02_Chill_SkipsTargetNextActionOnce()
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            FieldResult field = FieldSim.Run(
                catalog,
                1,
                new SquadInit[] { new SquadInit(1, "F02", 1, 0) },
                new SquadInit[] { new SquadInit(1001, "G02", 1, 0) });

            Assert.IsNotNull(FindEvent(field.Events, BattleEventType.Chill, 1, 1, 1001));
            Assert.IsNotNull(FindEvent(field.Events, BattleEventType.Skip, 2, 1001, 1001));
            Assert.IsNull(FindEvent(field.Events, BattleEventType.Attack, 2, 1001, 1));
            Assert.IsNull(FindEvent(field.Events, BattleEventType.Chill, 2, 1, 1001));
        }

        [Test]
        public void Ability_F03_Sturdy_BonusOnlyWhenAloneInColumn()
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            FieldResult alone = FieldSim.Run(
                catalog,
                1,
                new SquadInit[] { new SquadInit(1, "F03", 1, 0) },
                new SquadInit[] { new SquadInit(1001, "F01", 1, 0) });
            Assert.AreEqual(5, FindEvent(alone.Events, BattleEventType.Attack, 1, 1, 1001).Amount);

            FieldResult sharedCol = FieldSim.Run(
                catalog,
                1,
                new SquadInit[]
                {
                    new SquadInit(1, "F03", 1, 0),
                    new SquadInit(2, "G01", 1, 4) // same col 0
                },
                new SquadInit[] { new SquadInit(1001, "F01", 1, 0) });
            Assert.AreEqual(4, FindEvent(sharedCol.Events, BattleEventType.Attack, 1, 1, 1001).Amount);
        }

        [Test]
        public void Ability_F04_Ward_ShieldsLowestHpAllyEveryThirdAction()
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            FieldResult field = FieldSim.Run(
                catalog,
                1,
                new SquadInit[]
                {
                    new SquadInit(1, "F04", 1, 4), // HP 9 (lowest on tick 3!)
                    new SquadInit(2, "G01", 1, 0)  // HP 20 -> 18 -> 14
                },
                new SquadInit[] { new SquadInit(1001, "G04", 1, 0) });

            BattleEvent ward = FindEvent(field.Events, BattleEventType.Ward, 3, 1, 1);
            Assert.IsNotNull(ward);
            Assert.AreEqual(2, ward.Amount);
        }

        [Test]
        public void Synergy_L12_BothSidesShield_And_ThreeRolesSiegeBonus()
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            // L11: no synergy!
            FieldResult l11 = FieldSim.Run(
                catalog,
                11,
                new SquadInit[]
                {
                    new SquadInit(1, "E01", 1, 0),
                    new SquadInit(2, "E02", 1, 1),
                    new SquadInit(3, "E03", 1, 4)
                },
                new SquadInit[]
                {
                    new SquadInit(1001, "G01", 1, 0),
                    new SquadInit(1002, "G02", 1, 1)
                });
            Assert.IsFalse(l11.PlayerRoleSynergyActive);
            Assert.IsNull(FindEvent(l11.Events, BattleEventType.Synergy, 0, 1, 1));

            // L12: both sides get faction synergy shield; player has 3 roles (Tank, Melee, Mage).
            FieldResult l12 = FieldSim.Run(
                catalog,
                12,
                new SquadInit[]
                {
                    new SquadInit(1, "E01", 1, 0),
                    new SquadInit(2, "E02", 1, 1),
                    new SquadInit(3, "E03", 1, 4)
                },
                new SquadInit[]
                {
                    new SquadInit(1001, "G01", 1, 0),
                    new SquadInit(1002, "G02", 1, 1)
                });
            Assert.IsTrue(l12.PlayerRoleSynergyActive);
            Assert.IsNotNull(FindEvent(l12.Events, BattleEventType.Synergy, 0, 1, 1));
            Assert.IsNotNull(FindEvent(l12.Events, BattleEventType.Synergy, 0, 2, 2));
            Assert.IsNotNull(FindEvent(l12.Events, BattleEventType.Synergy, 0, 3, 3));
            Assert.IsNotNull(FindEvent(l12.Events, BattleEventType.Synergy, 0, 1001, 1001));
            Assert.IsNotNull(FindEvent(l12.Events, BattleEventType.Synergy, 0, 1002, 1002));
        }

        [Test]
        public void SimultaneousKO_IsLoss()
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            // E02 T1 vs E02 T1 directly opposite (col 0 vs col 0, dist 1) -> both die on tick 3!
            FieldResult field = FieldSim.Run(
                catalog,
                1,
                new SquadInit[] { new SquadInit(1, "E02", 1, 0) },
                new SquadInit[] { new SquadInit(1001, "E02", 1, 0) });

            Assert.IsFalse(field.Won);
            Assert.AreEqual(0, field.LivingPlayerCount);
            Assert.AreEqual(1, field.ClearedEnemyCount);
            Assert.AreEqual(3, field.TicksElapsed);
        }

        [Test]
        public void FieldCap20_And_SiegeCap12_Exact()
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            // Synthetic low-attack / high-HP wall unit guarantees reaching tick 20 without KO.
            var wallUnits = new List<UnitDef>(catalog.Units);
            wallUnits.Add(new UnitDef("T_WALL", Faction.Ember, "Wall", UnitRole.Tank, 100, 1, 1, "", ""));
            var wallCat = new ContentCatalog(
                catalog.ContentVersion,
                wallUnits,
                new List<TierDef>(catalog.Tiers),
                catalog.Affinity,
                new List<FortDef>(catalog.Forts),
                catalog.FortPhase2TickCap,
                new List<NodeDef>(catalog.Nodes),
                catalog.Economy,
                catalog.FixedOffers,
                catalog.PlayerTierMaxAtLaunch,
                new Dictionary<int, int>());

            FieldResult timeout = FieldSim.Run(
                wallCat,
                1,
                new SquadInit[] { new SquadInit(1, "T_WALL", 1, 0) },
                new SquadInit[] { new SquadInit(1001, "T_WALL", 1, 0) });
            Assert.IsFalse(timeout.Won);
            Assert.IsTrue(timeout.TimedOut);
            Assert.AreEqual(20, timeout.TicksElapsed);
            Assert.AreEqual(0, timeout.ClearedEnemyCount);

            // Single survivor vs GATE goal 20 -> max 12 progress in 12 beats -> lost.
            Combatant survivor = new Combatant(1, TeamSide.Player, catalog.GetUnit("E02"), 1, 0, 13, 5);
            SiegeResult siegeTimeout = SiegeSim.Run(FortRule.GATE, 20, 0, new Combatant[] { survivor }, false);
            Assert.IsFalse(siegeTimeout.Won);
            Assert.AreEqual(12, siegeTimeout.BeatsElapsed);
            Assert.AreEqual(12, siegeTimeout.Progress);
        }

        [Test]
        public void AllFiveFortRules_Exact()
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            Combatant ember = new Combatant(1, TeamSide.Player, catalog.GetUnit("E02"), 1, 0, 13, 5);
            Combatant grove = new Combatant(2, TeamSide.Player, catalog.GetUnit("G02"), 1, 1, 10, 5);

            // GATE: 1 each per beat.
            SiegeResult gate = SiegeSim.Run(FortRule.GATE, 4, 0, new Combatant[] { ember, grove }, false);
            Assert.IsTrue(gate.Won);
            Assert.AreEqual(2, gate.BeatsElapsed);
            Assert.AreEqual(4, gate.Progress);

            // RUNE: seed 0 -> preferred Ember -> ember contributes 2, grove 1 = 3/beat -> goal 6 in 2 beats.
            SiegeResult rune = SiegeSim.Run(FortRule.RUNE, 6, 0, new Combatant[] { ember, grove }, false);
            Assert.IsTrue(rune.Won);
            Assert.AreEqual(2, rune.BeatsElapsed);
            Assert.AreEqual(6, rune.Progress);

            // TWIN: goal 5 -> left 2, right 3. Single survivor alternates beats: b1->L(1), b2->R(1), b3->L(2, done!), b4->R(2), b5->R(3, done!).
            SiegeResult twinSingle = SiegeSim.Run(FortRule.TWIN, 5, 0, new Combatant[] { ember }, false);
            Assert.IsTrue(twinSingle.Won);
            Assert.AreEqual(5, twinSingle.BeatsElapsed);
            Assert.AreEqual(2, twinSingle.LeftProgress);
            Assert.AreEqual(3, twinSingle.RightProgress);

            // LIVING: single survivor, goal 10.
            // b1:1, b2:2, b3:3->regrow->2, b4:3, b5:4, b6:5->regrow->4, b7:5, b8:6, b9:7->regrow->6, b10:7, b11:8, b12:9!
            SiegeResult living = SiegeSim.Run(FortRule.LIVING, 10, 0, new Combatant[] { ember }, false);
            Assert.IsFalse(living.Won);
            Assert.AreEqual(12, living.BeatsElapsed);
            Assert.AreEqual(9, living.Progress);

            // CRYSTAL: seed 0 -> b1 Ember(2), b2 Grove(1), b3 Frost(1) -> 4 total with ember alone.
            SiegeResult crystal = SiegeSim.Run(FortRule.CRYSTAL, 4, 0, new Combatant[] { ember }, false);
            Assert.IsTrue(crystal.Won);
            Assert.AreEqual(3, crystal.BeatsElapsed);
            Assert.AreEqual(4, crystal.Progress);
        }

        [Test]
        public void PercentAndStars_ExactFormulaExamples()
        {
            // From DRAFT_AND_SIEGE.md: 4/4 enemies cleared + 6/12 seals = 75%, 1 star.
            Assert.AreEqual(75, BattleResult.ComputePercent(4, 4, 6, 12));
            Assert.AreEqual(1, BattleResult.ComputeStars(true, false, 75, 3, 4));
            Assert.AreEqual(2, BattleResult.ComputeStars(true, true, 100, 3, 4));
            Assert.AreEqual(3, BattleResult.ComputeStars(true, true, 100, 4, 4));
            Assert.AreEqual(0, BattleResult.ComputeStars(false, false, 0, 0, 4));
        }

        // --- Targeting trial: normal ranged attacks ----------------------------------------------------------------

        // Level 1 has no synergy. G02 has range 3 and attack 5.
        private static FieldResult Duel(SquadInit[] players, SquadInit[] enemies)
        {
            return FieldSim.Run(TestContentHelper.LoadCatalog(), 1, players, enemies);
        }

        private static int FirstTarget(FieldResult field, int sourceId)
        {
            for (int i = 0; i < field.Events.Count; i++)
            {
                BattleEvent e = field.Events[i];
                if (e.Type == BattleEventType.Attack && e.SourceId == sourceId) return e.TargetId;
            }
            return 0;
        }

        private static int SlotHit(string unitA, int slotA, string unitB, int slotB, int shooterSlot, bool swapIds)
        {
            var enemies = new[]
            {
                new SquadInit(swapIds ? 1002 : 1001, unitA, 1, slotA),
                new SquadInit(swapIds ? 1001 : 1002, unitB, 1, slotB)
            };
            int id = FirstTarget(Duel(new[] { new SquadInit(1, "G02", 1, shooterSlot) }, enemies), 1);
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i].Id == id) return enemies[i].Slot;
            }
            return -1;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RangedTie_FrontRow_Tank_ThenScreenLeft_IgnoresIds(bool swapIds)
        {
            // Shooter in lane 1; every pair below is at distance 2.
            Assert.AreEqual(0, SlotHit("G04", 0, "G04", 2, 1, swapIds), "screen-left column");
            Assert.AreEqual(2, SlotHit("G04", 0, "G01", 2, 1, swapIds), "tank before column order");
            Assert.AreEqual(2, SlotHit("G01", 4, "G04", 2, 1, swapIds), "front row before tank role");
        }

        [Test]
        public void Ranged_NearestWins_AndAFrontSquadShieldsTheOneBehind()
        {
            var enemies = new[]
            {
                new SquadInit(1001, "G04", 1, 5), // lane 1 rear, shielded: dist 2
                new SquadInit(1002, "G04", 1, 1)  // lane 1 front: dist 1
            };
            Assert.AreEqual(1002, FirstTarget(Duel(new[] { new SquadInit(1, "G02", 1, 1) }, enemies), 1));
        }

        // Synthetic squads (100 HP, 1 attack) so that nobody dies and positions alone decide.
        private static ContentCatalog LockCatalog()
        {
            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            var units = new List<UnitDef>(catalog.Units);
            units.Add(new UnitDef("T_SHOOT", Faction.Ember, "Shooter", UnitRole.Ranged, 100, 1, 3, "", ""));
            units.Add(new UnitDef("T_WALK", Faction.Ember, "Walker", UnitRole.Melee, 100, 1, 1, "", ""));
            units.Add(new UnitDef("T_WEAK", Faction.Ember, "Weak", UnitRole.Ranged, 1, 1, 3, "", ""));
            units.Add(new UnitDef("T_SHORT", Faction.Ember, "Short", UnitRole.Ranged, 100, 1, 2, "", ""));
            return new ContentCatalog(
                catalog.ContentVersion, units, new List<TierDef>(catalog.Tiers), catalog.Affinity,
                new List<FortDef>(catalog.Forts), catalog.FortPhase2TickCap, new List<NodeDef>(catalog.Nodes),
                catalog.Economy, catalog.FixedOffers, catalog.PlayerTierMaxAtLaunch, new Dictionary<int, int>());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RangedLock_HoldsWhenAnotherEnemyBecomesCloser(bool shooterIsEnemy)
        {
            int shooter = shooterIsEnemy ? 1001 : 1;
            int held = shooterIsEnemy ? 1 : 1001;
            int walker = held + 1;
            var one = new[] { new SquadInit(shooter, "T_SHOOT", 1, 0) };
            // The walker moves from lane 3 in front of the held squad, which is then farther (3) than the walker (2).
            var two = new[] { new SquadInit(held, "T_SHOOT", 1, 5), new SquadInit(walker, "T_WALK", 1, 3) };
            FieldResult field = FieldSim.Run(LockCatalog(), 1, shooterIsEnemy ? two : one, shooterIsEnemy ? one : two);

            for (int tick = 1; tick <= FieldSim.MaxTicks; tick++)
            {
                Assert.IsNotNull(FindEvent(field.Events, BattleEventType.Attack, tick, shooter, held), "tick " + tick);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RangedPursuit_OutOfRangeTie_IgnoresIds(bool swapIds)
        {
            // The shooter stands behind its own front squad, so lanes 0 and 2 are both at distance 3 > range 2.
            // It must walk toward screen-left (slot 4), whichever enemy has the lower ID.
            FieldResult field = FieldSim.Run(
                LockCatalog(),
                1,
                new[] { new SquadInit(1, "T_SHORT", 1, 5), new SquadInit(2, "T_WALK", 1, 1) },
                new[]
                {
                    new SquadInit(swapIds ? 1002 : 1001, "T_SHOOT", 1, 0),
                    new SquadInit(swapIds ? 1001 : 1002, "T_SHOOT", 1, 2)
                });
            BattleEvent step = FindEvent(field.Events, BattleEventType.Step, 1, 1, 1);
            Assert.IsNotNull(step);
            Assert.AreEqual(4, step.Amount);
        }

        [Test]
        public void RangedLock_HoldsThroughChill()
        {
            // F02 chills the shooter on tick 1. By tick 3 the walker is closer (2) than the held squad (3).
            FieldResult field = FieldSim.Run(
                LockCatalog(),
                1,
                new[] { new SquadInit(1, "T_SHOOT", 1, 0) },
                new[]
                {
                    new SquadInit(1001, "T_SHOOT", 1, 5),
                    new SquadInit(1002, "T_WALK", 1, 3),
                    new SquadInit(1003, "F02", 1, 6)
                });
            Assert.IsNotNull(FindEvent(field.Events, BattleEventType.Attack, 1, 1, 1001));
            Assert.IsNotNull(FindEvent(field.Events, BattleEventType.Skip, 2, 1, 1));
            Assert.IsNotNull(FindEvent(field.Events, BattleEventType.Attack, 3, 1, 1001));
        }

        [Test]
        public void RangedLock_RetargetsWhenOutOfRange()
        {
            // The walker steps in front of the held rear squad, which moves out of reach (distance 4 > range 3).
            FieldResult field = FieldSim.Run(
                LockCatalog(),
                1,
                new[] { new SquadInit(1, "T_SHOOT", 1, 0) },
                new[] { new SquadInit(1001, "T_SHOOT", 1, 6), new SquadInit(1002, "T_WALK", 1, 3) });
            Assert.IsNotNull(FindEvent(field.Events, BattleEventType.Attack, 1, 1, 1001));
            Assert.IsNotNull(FindEvent(field.Events, BattleEventType.Attack, 2, 1, 1002));
        }

        [Test]
        public void RangedLock_RetargetsWhenTargetDies()
        {
            FieldResult field = FieldSim.Run(
                LockCatalog(),
                1,
                new[] { new SquadInit(1, "T_SHOOT", 1, 1) },
                new[] { new SquadInit(1001, "T_SHOOT", 1, 2), new SquadInit(1002, "T_WEAK", 1, 0) });
            Assert.IsNotNull(FindEvent(field.Events, BattleEventType.Attack, 1, 1, 1002));
            Assert.IsNotNull(FindEvent(field.Events, BattleEventType.Attack, 2, 1, 1001));
        }

        [Test]
        public void Targeting_MeleeAndPhoenix_KeepLowestIdTie()
        {
            // Equal distance, IDs opposite to screen order: the old rule still picks the lowest ID.
            var enemies = new[] { new SquadInit(1001, "G04", 1, 2), new SquadInit(1002, "G04", 1, 0) };
            Assert.AreEqual(1001, FirstTarget(Duel(new[] { new SquadInit(1, "E04", 1, 1) }, enemies), 1));
            Assert.AreEqual(1002, FirstTarget(Duel(new[] { new SquadInit(1, "G02", 1, 1) }, enemies), 1));
        }

        private static BattleEvent FindEvent(
            IReadOnlyList<BattleEvent> events,
            BattleEventType type,
            int tick,
            int sourceId,
            int targetId)
        {
            for (int i = 0; i < events.Count; i++)
            {
                BattleEvent e = events[i];
                if (e.Type == type && e.Tick == tick && e.SourceId == sourceId && e.TargetId == targetId)
                {
                    return e;
                }
            }
            return null;
        }
    }
}
