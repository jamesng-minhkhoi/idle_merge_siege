using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using IMS.Domain;
using NUnit.Framework;

namespace IMS.Tests.EditMode
{
    /// <summary>
    /// Shield and heal stacking stress. Runs only when IMS_STRESS_REPORT=1; writes stress.csv to
    /// IMS_BALANCE_OUT. Equal-tier formations, not legal drafts: a comparison between rules, not a claim about
    /// what a player can field. Read the tier against the level band before calling anything too strong.
    /// </summary>
    [TestFixture]
    public sealed class CombatStackingReport
    {
        // Geometry (BoardGeometry): 4 columns x 2 rows. Slots 0-3 are the front row, 4-7 the rear row, and
        // column = slot % 4. Entries are unit:slot.
        private sealed class FormationSet
        {
            public string Name;
            public string[] Subjects;
            public string[] Opponents; // same squad count as the subjects
        }

        private static readonly string[] Opponents4 =
        {
            "front-burst|E02:0,E02:1,E02:2,F02:4",
            "normal-dps|F01:1,G02:3,G02:4,F02:5"
        };

        private static readonly FormationSet[] Sets =
        {
            // The first layout, kept as a comparator: its third support stands in front (slot 3).
            new FormationSet
            {
                Name = "original",
                Subjects = new[]
                {
                    "treant-3fairy|G01:1,G03:3,G03:4,G03:5",
                    "knight-3spirit|F01:1,F04:3,F04:4,F04:5",
                    "golem-3spirit|F03:1,F04:3,F04:4,F04:5",
                    "treant-fairy-spirit|G01:1,G03:3,F04:4,F04:5",
                    "mixed-two-synergies|G01:0,F01:2,G03:3,F04:5"
                },
                Opponents = Opponents4
            },
            // Every support protected in the rear row.
            new FormationSet
            {
                Name = "rear",
                Subjects = new[]
                {
                    "treant-3fairy|G01:1,G03:4,G03:5,G03:6",
                    "knight-3spirit|F01:1,F04:4,F04:5,F04:6",
                    "golem-3spirit|F03:1,F04:4,F04:5,F04:6",
                    "treant-fairy-spirit|G01:1,G03:4,F04:5,F04:6",
                    "mixed-two-synergies|G01:0,F01:2,G03:4,F04:6"
                },
                Opponents = Opponents4
            },
            // Worst cases within board capacity (8 slots); not real drafts.
            new FormationSet
            {
                Name = "worst5",
                Subjects = new[] { "2tank-3spirit|G01:1,F01:2,F04:4,F04:5,F04:6" },
                Opponents = new[]
                {
                    "front-burst|E02:0,E02:1,E02:2,E02:3,F02:5",
                    "normal-dps|F01:1,G02:4,G02:5,G02:6,F02:7"
                }
            },
            new FormationSet
            {
                Name = "worst6",
                Subjects = new[] { "2tank-2fairy-2spirit|G01:1,F01:2,G03:4,G03:5,F04:6,F04:7" },
                Opponents = new[]
                {
                    "front-burst|E02:0,E02:1,E02:2,E02:3,F02:4,F02:5",
                    "normal-dps|F01:1,F01:2,G02:4,G02:5,G02:6,F02:7"
                }
            }
        };

        private sealed class Tally
        {
            public int Rows, Wins, Stars, ThreeStars, Timeouts, MaxSquad, MaxSide, FirstDeathRows;
            public long Ticks, Survivors, FirstDeath, Granted, ShieldDenied, Requested, Actual, Over, HealDenied, Self;
        }

        private static List<KeyValuePair<string, CombatProfile>> Profiles()
        {
            CombatProfile current = CombatProfile.ComboWitch4GuardByPosition;
            CombatProfile capped = current.WithTierPlusOneWardCapped();
            CombatProfile strongest = current.WithTierPlusOneWard().WithStrongestShield();
            var list = new List<KeyValuePair<string, CombatProfile>>();
            Action<string, CombatProfile> add = (n, p) => list.Add(new KeyValuePair<string, CombatProfile>(n, p));
            add("legacy", CombatProfile.Legacy);
            add("current", current);
            add("cappedTierPlus1", capped);
            add("tierPlus1Stacking", current.WithTierPlusOneWard());
            add("strongestShield", strongest);
            add("current+strongestHeal", current.WithStrongestHeal());
            add("cappedTierPlus1+strongestHeal", capped.WithStrongestHeal());
            add("strongestShield+strongestHeal", strongest.WithStrongestHeal());
            return list;
        }

        private static List<SquadInit> Team(string formation, int tier, int firstId)
        {
            var squads = new List<SquadInit>();
            string[] units = formation.Split('|')[1].Split(',');
            for (int i = 0; i < units.Length; i++)
            {
                string[] u = units[i].Split(':');
                squads.Add(new SquadInit(firstId + i, u[0], tier, int.Parse(u[1])));
            }
            return squads;
        }

        private static string Name(string formation) { return formation.Split('|')[0]; }

        [Test]
        public void CompareStacking()
        {
            if (Environment.GetEnvironmentVariable("IMS_STRESS_REPORT") != "1")
                Assert.Ignore("Set IMS_STRESS_REPORT=1 to run.");

            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            var tallies = new SortedDictionary<string, Tally>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, CombatProfile> profile in Profiles())
            {
                foreach (FormationSet set in Sets)
                foreach (string subject in set.Subjects)
                {
                    foreach (int tier in new[] { 1, 3, 5 })
                    {
                        List<SquadInit> team = Team(subject, tier, 1);
                        string key = profile.Key + "," + set.Name + "," + Name(subject) + "," + team.Count + "," + tier + ",";

                        // Authored lines, split by level so a high tier on an early map stays visible.
                        foreach (NodeDef node in catalog.Nodes)
                        {
                            int from = (node.Level - 1) / 60 * 60 + 1;
                            string group = "authored L" + from.ToString("000") + "-" + (from + 59).ToString("000");
                            FieldResult field = FieldSim.Run(catalog, node, team, profile.Value);
                            BattleResult battle = BattleRunner.Run(catalog, node, team, profile.Value);
                            Tally t = Get(tallies, key + group + ",player");
                            Count(t, field, TeamSide.Player);
                            t.Stars += battle.Stars;
                            if (battle.Stars == 3) t.ThreeStars++;
                            if (battle.Won) t.Wins++;
                            Count(Get(tallies, key + group + ",enemy"), field, TeamSide.Enemy);
                        }

                        // Even-tier matchups in both seats, without (level 11) and with (level 30) synergy.
                        var foes = new List<string>(set.Opponents) { subject };
                        foreach (string foe in foes)
                        {
                            foreach (int level in new[] { FieldSim.SynergyUnlockLevel - 1, 30 })
                            {
                                string match = (foe == subject ? "mirror" : Name(foe)) + " L" + level;
                                Duel(catalog, profile.Value, level, Team(subject, tier, 1), Team(foe, tier, 1001),
                                    tallies, key + match, TeamSide.Player);
                                Duel(catalog, profile.Value, level, Team(foe, tier, 1), Team(subject, tier, 1001),
                                    tallies, key + match, TeamSide.Enemy);
                            }
                        }
                    }
                }
            }

            var csv = new StringBuilder("profile,set,formation,squads,tier,matchup,seat,rows,wins,avgStars,threeStars,timeouts,avgTicks,"
                + "avgSurvivors,avgFirstDeathTick,maxSquadShield,maxSideShield,shieldGranted,shieldDenied,"
                + "healRequested,healActual,overheal,healDenied,selfHeal\n");
            foreach (KeyValuePair<string, Tally> kv in tallies)
            {
                Tally t = kv.Value;
                bool stars = kv.Key.Contains(",authored ") && kv.Key.EndsWith(",player", StringComparison.Ordinal);
                csv.AppendLine(string.Join(",", new[]
                {
                    kv.Key, "" + t.Rows, "" + t.Wins, stars ? Ratio(t.Stars, t.Rows) : "", stars ? "" + t.ThreeStars : "",
                    "" + t.Timeouts, Ratio(t.Ticks, t.Rows), Ratio(t.Survivors, t.Rows), Ratio(t.FirstDeath, t.FirstDeathRows),
                    "" + t.MaxSquad, "" + t.MaxSide, "" + t.Granted, "" + t.ShieldDenied,
                    "" + t.Requested, "" + t.Actual, "" + t.Over, "" + t.HealDenied, "" + t.Self
                }));
            }

            string dir = Environment.GetEnvironmentVariable("IMS_BALANCE_OUT");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Path.GetTempPath(), "ims_balance");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "stress.csv"), csv.ToString());
            TestContext.WriteLine("Report in " + dir);
        }

        // The subject sits in the given seat; its numbers are recorded for that seat.
        private static void Duel(ContentCatalog catalog, CombatProfile profile, int level, List<SquadInit> players,
            List<SquadInit> enemies, SortedDictionary<string, Tally> tallies, string key, TeamSide seat)
        {
            FieldResult field = FieldSim.Run(catalog, level, players, enemies, FieldSim.MaxTicks, profile);
            Tally t = Get(tallies, key + "," + (seat == TeamSide.Player ? "player" : "enemy"));
            Count(t, field, seat);
            // A double knock-out is a win for neither seat.
            bool enemyWon = field.LivingPlayerCount == 0 && field.InitialEnemyCount > field.ClearedEnemyCount;
            if (seat == TeamSide.Player ? field.Won : enemyWon) t.Wins++;
        }

        private static Tally Get(SortedDictionary<string, Tally> tallies, string key)
        {
            Tally t;
            if (!tallies.TryGetValue(key, out t)) tallies[key] = t = new Tally();
            return t;
        }

        private static void Count(Tally t, FieldResult field, TeamSide side)
        {
            BuffStats b = side == TeamSide.Player ? field.PlayerBuffs : field.EnemyBuffs;
            t.Rows++;
            if (field.TimedOut) t.Timeouts++;
            t.Ticks += field.TicksElapsed;

            var ids = new HashSet<int>();
            foreach (Combatant c in field.FinalCombatants)
            {
                if (c.Side != side) continue;
                ids.Add(c.Id);
                if (c.Alive) t.Survivors++;
            }
            foreach (BattleEvent e in field.Events)
            {
                if (e.Type != BattleEventType.Death || !ids.Contains(e.TargetId)) continue;
                t.FirstDeath += e.Tick;
                t.FirstDeathRows++;
                break;
            }

            t.MaxSquad = Math.Max(t.MaxSquad, b.MaxSquadShield);
            t.MaxSide = Math.Max(t.MaxSide, b.MaxSideShield);
            t.Granted += b.ShieldGranted;
            t.ShieldDenied += b.ShieldDenied;
            t.Requested += b.HealRequested;
            t.Actual += b.HealActual;
            t.Over += b.Overheal;
            t.HealDenied += b.HealDenied;
            t.Self += b.SelfHeal;
        }

        private static string Ratio(long a, long b)
        {
            return b == 0 ? "" : ((double)a / b).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
