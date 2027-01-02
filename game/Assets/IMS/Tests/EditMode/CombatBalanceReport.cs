using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using IMS.App;
using IMS.Domain;
using NUnit.Framework;

namespace IMS.Tests.EditMode
{
    /// <summary>
    /// Compares combat profiles. Runs only when IMS_BALANCE_REPORT=1; writes CSV files to IMS_BALANCE_OUT
    /// (default: ims_balance in the temp folder). Read-only for the game and the solution books.
    /// Recorded lines were solved for today's rules: a lost line does not prove a level cannot be beaten.
    /// </summary>
    [TestFixture]
    public sealed class CombatBalanceReport
    {
        private sealed class Case
        {
            public string Group;
            public string Name;
            public NodeDef Node;
            public List<SquadInit> Squads;
            public string Packs; // set only on the one row per recorded line that goes to outcomes.csv
        }

        // Index 0 = player, 1 = enemy.
        private sealed class Sides
        {
            public readonly long[] RootsHeal = new long[2], OtherHeal = new long[2], Wards = new long[2],
                Skips = new long[2], Resists = new long[2], GolemHits = new long[2], GolemSturdy = new long[2];

            public void Add(Sides o)
            {
                for (int i = 0; i < 2; i++)
                {
                    RootsHeal[i] += o.RootsHeal[i]; OtherHeal[i] += o.OtherHeal[i]; Wards[i] += o.Wards[i];
                    Skips[i] += o.Skips[i]; Resists[i] += o.Resists[i];
                    GolemHits[i] += o.GolemHits[i]; GolemSturdy[i] += o.GolemSturdy[i];
                }
            }
        }

        private sealed class Tally
        {
            public int Rows, Wins, Stars, ThreeStars, Worse, Better, LostWin, Timeouts;
            public long Ticks, Survivors;
            public long FirstDeathTicks, WithFirstDeath, FirstDeathGolem, Golems, GolemsAlive;
            public readonly Sides Sides = new Sides();
        }

        private sealed class Row
        {
            public int Survivors, Golems, GolemsAlive, FirstDeathTick, FirstDeathGolem;
            public readonly Sides Sides = new Sides();
        }

        private static List<KeyValuePair<string, CombatProfile>> Profiles()
        {
            CombatProfile l = CombatProfile.Legacy;
            CombatProfile v1 = CombatProfile.V1Candidate;
            var list = new List<KeyValuePair<string, CombatProfile>>();
            Action<string, CombatProfile> add = (n, p) => list.Add(new KeyValuePair<string, CombatProfile>(n, p));
            add("legacy", l); // must stay first: everything is compared with it
            add("treant15", l.WithTreantHeal(150));
            add("treant10", l.WithTreantHeal(100));
            add("guardBehind", l.WithGuardBehind());
            add("iceResist", l.WithIceKnightResist());
            add("tierWard", l.WithTierWard());
            add("witchEvery4", l.WithWitchEveryFourth());
            add("golemLocked", l.WithGolem(GolemRule.LockedSoloColumn));
            add("golemBehind", l.WithGolem(GolemRule.AllyBehind));
            add("v1", v1);
            add("v1+witchEvery4", v1.WithWitchEveryFourth());
            add("v1+golemLocked", v1.WithGolem(GolemRule.LockedSoloColumn));
            add("v1+golemBehind", v1.WithGolem(GolemRule.AllyBehind));
            add("guardPreferred", l.WithGuardBehindPreferred());
            add("wardOverfill", l.WithTierWardOverfill());
            CombatProfile combo = l.WithTreantHeal(150).WithGuardBehindPreferred().WithIceKnightResist()
                .WithGolem(GolemRule.LockedSoloColumn);
            add("combo", combo);
            add("combo+wardCap", combo.WithTierWard());
            add("combo+wardOverfill", combo.WithTierWardOverfill());
            add("combo+witch4", CombatProfile.ComboWitch4);
            add("combo+witch4+guardPosition", CombatProfile.ComboWitch4GuardByPosition);
            add("combo+witch4+guardPosition+wardCap", CombatProfile.ComboWitch4GuardByPosition.WithTierWard());
            add("combo+witch4+guardPosition+wardOverfill", CombatProfile.ComboWitch4GuardByPosition.WithTierWardOverfill());
            add("combo+witch4+guardPosition+wardTierPlus1", CombatProfile.ComboWitch4GuardByPosition.WithTierPlusOneWard());
            add("combo+witch4+guardPosition+wardTierPlus1Cap", CombatProfile.ComboWitch4GuardByPosition.WithTierPlusOneWardCapped());
            add("combo+wardCap+witch4",combo.WithTierWard().WithWitchEveryFourth());
            add("combo+wardOverfill+witch4", combo.WithTierWardOverfill().WithWitchEveryFourth());
            return list;
        }

        [Test]
        public void CompareProfiles()
        {
            if (Environment.GetEnvironmentVariable("IMS_BALANCE_REPORT") != "1")
                Assert.Ignore("Set IMS_BALANCE_REPORT=1 to run.");

            ContentCatalog catalog = TestContentHelper.LoadCatalog();
            var cases = new List<Case>();
            AddRecorded(cases, catalog, "public", ReadUp("Content/solutions.txt", "Assets/Resources/Content/solutions.txt"), 1, 200);
            AddRecorded(cases, catalog, "reserve", ReadUp("Tools/Solver/reserve-solutions.txt", "game/Tools/Solver/reserve-solutions.txt"), 201, 240);
            AddStress(cases, catalog);

            var baseline = new int[cases.Count];
            var baselineWon = new bool[cases.Count];
            var summary = new StringBuilder("profile,group,rows,wins,avgStars,threeStars,worse,better,lostWin,timeouts,avgTicks,avgSurvivors,"
                + SideHeader + ",avgFirstDeathTick,golemFirstDeath,golemSurvival,golemSturdyUptime,enemyGolemSturdyUptime\n");
            var changes = new StringBuilder("profile,group,case,legacyStars,stars,won\n");
            var outcomes = new StringBuilder("profile,group,node,packs,stars,won,fieldWon,siegeWon,percent,ticks,timedOut,"
                + "survivors,initialPlayers,golems,golemsAlive,golemHits,golemSturdyHits,enemyGolemHits,enemyGolemSturdyHits,"
                + "firstDeathTick,golemFirstDeaths," + SideHeader + "\n");
            var coverage = new StringBuilder("profile,nodes,nodesWon,nodesTwoStar,nodesThreeStar,missingThreeStar\n");

            List<KeyValuePair<string, CombatProfile>> profiles = Profiles();
            for (int p = 0; p < profiles.Count; p++)
            {
                var tallies = new SortedDictionary<string, Tally>(StringComparer.Ordinal);
                var bestStars = new SortedDictionary<string, int>(StringComparer.Ordinal);
                var wonNodes = new HashSet<string>(StringComparer.Ordinal);
                for (int i = 0; i < cases.Count; i++)
                {
                    Case c = cases[i];
                    FieldResult field = FieldSim.Run(catalog, c.Node, c.Squads, profiles[p].Value);
                    BattleResult battle = BattleRunner.Run(catalog, c.Node, c.Squads, profiles[p].Value);
                    if (p == 0) { baseline[i] = battle.Stars; baselineWon[i] = battle.Won; }

                    Tally t;
                    if (!tallies.TryGetValue(c.Group, out t)) tallies[c.Group] = t = new Tally();
                    Row row = Measure(field);
                    Add(t, row, field, battle);
                    if (c.Packs != null)
                    {
                        int best;
                        bestStars.TryGetValue(c.Node.Id, out best);
                        bestStars[c.Node.Id] = Math.Max(best, battle.Stars);
                        if (battle.Won) wonNodes.Add(c.Node.Id);
                        outcomes.AppendLine(string.Join(",", new[]
                        {
                            profiles[p].Key, c.Group, c.Node.Id, c.Packs, "" + battle.Stars, Flag(battle.Won), Flag(battle.FieldWon),
                            Flag(battle.SiegeWon), "" + battle.Percent, "" + field.TicksElapsed, Flag(field.TimedOut),
                            "" + row.Survivors, "" + field.InitialPlayerCount, "" + row.Golems, "" + row.GolemsAlive,
                            "" + row.Sides.GolemHits[0], "" + row.Sides.GolemSturdy[0],
                            "" + row.Sides.GolemHits[1], "" + row.Sides.GolemSturdy[1],
                            row.FirstDeathTick == 0 ? "" : "" + row.FirstDeathTick, "" + row.FirstDeathGolem, SideValues(row.Sides)
                        }));
                    }
                    if (battle.Stars < baseline[i]) t.Worse++;
                    if (battle.Stars > baseline[i]) t.Better++;
                    if (baselineWon[i] && !battle.Won) t.LostWin++;
                    if (battle.Stars != baseline[i] || battle.Won != baselineWon[i])
                        changes.AppendLine(profiles[p].Key + "," + c.Group + "," + c.Name + "," + baseline[i] + "," + battle.Stars + "," + battle.Won);
                }
                foreach (KeyValuePair<string, Tally> kv in tallies)
                {
                    Tally t = kv.Value;
                    summary.AppendLine(string.Join(",", new[]
                    {
                        profiles[p].Key, kv.Key, "" + t.Rows, "" + t.Wins, Ratio(t.Stars, t.Rows), "" + t.ThreeStars,
                        "" + t.Worse, "" + t.Better, "" + t.LostWin, "" + t.Timeouts, Ratio(t.Ticks, t.Rows), Ratio(t.Survivors, t.Rows),
                        SideValues(t.Sides), Ratio(t.FirstDeathTicks, t.WithFirstDeath), "" + t.FirstDeathGolem,
                        Ratio(t.GolemsAlive, t.Golems), Ratio(t.Sides.GolemSturdy[0], t.Sides.GolemHits[0]),
                        Ratio(t.Sides.GolemSturdy[1], t.Sides.GolemHits[1])
                    }));
                }

                // Best result per node over the recorded lines only: a missing 3-star is not proof that none exists.
                var missing = new List<string>();
                int twoStar = 0;
                foreach (KeyValuePair<string, int> node in bestStars)
                {
                    if (node.Value >= 2) twoStar++;
                    if (node.Value < 3) missing.Add(node.Key);
                }
                coverage.AppendLine(profiles[p].Key + "," + bestStars.Count + "," + wonNodes.Count + "," + twoStar + ","
                    + (bestStars.Count - missing.Count) + "," + string.Join(" ", missing.ToArray()));
            }

            string dir = Environment.GetEnvironmentVariable("IMS_BALANCE_OUT");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Path.GetTempPath(), "ims_balance");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "summary.csv"), summary.ToString());
            File.WriteAllText(Path.Combine(dir, "changes.csv"), changes.ToString());
            File.WriteAllText(Path.Combine(dir, "outcomes.csv"), outcomes.ToString());
            File.WriteAllText(Path.Combine(dir, "coverage.csv"), coverage.ToString());
            TestContext.WriteLine("Reports in " + dir);
            TestContext.WriteLine(summary.ToString());
        }

        private static string Ratio(long a, long b)
        {
            return b == 0 ? "" : ((double)a / b).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
        }

        // Healing, ward, skips and resists belong to the side of the squad that received them.
        private const string SideHeader = "playerRootsHeal,enemyRootsHeal,playerOtherHeal,enemyOtherHeal,"
            + "playerWard,enemyWard,playerSkips,enemySkips,playerChillResists,enemyChillResists";

        private static string SideValues(Sides s)
        {
            return string.Join(",", new[]
            {
                "" + s.RootsHeal[0], "" + s.RootsHeal[1], "" + s.OtherHeal[0], "" + s.OtherHeal[1],
                "" + s.Wards[0], "" + s.Wards[1], "" + s.Skips[0], "" + s.Skips[1], "" + s.Resists[0], "" + s.Resists[1]
            });
        }

        private static string Flag(bool value) { return value ? "1" : "0"; }

        private static Row Measure(FieldResult field)
        {
            var row = new Row();
            var units = new Dictionary<int, Combatant>();
            foreach (Combatant c in field.FinalCombatants)
            {
                units[c.Id] = c;
                int side = (int)c.Side;
                if (c.Side == TeamSide.Player && c.Alive) row.Survivors++;
                if (c.Unit.Id != "F03") continue;
                row.Sides.GolemHits[side] += c.AttackCount;
                row.Sides.GolemSturdy[side] += c.SturdyHits;
                if (c.Side != TeamSide.Player) continue;
                row.Golems++;
                if (c.Alive) row.GolemsAlive++;
            }

            foreach (BattleEvent e in field.Events)
            {
                Combatant target;
                if (!units.TryGetValue(e.TargetId, out target)) continue;
                int side = (int)target.Side;
                if (e.Type == BattleEventType.Heal) { (e.Detail == "Roots" ? row.Sides.RootsHeal : row.Sides.OtherHeal)[side] += e.Amount; }
                else if (e.Type == BattleEventType.Ward) row.Sides.Wards[side] += e.Amount;
                else if (e.Type == BattleEventType.Skip) row.Sides.Skips[side]++;
                else if (e.Detail == "ChillResist") row.Sides.Resists[side]++;
                else if (e.Type == BattleEventType.Death && target.Side == TeamSide.Player
                    && (row.FirstDeathTick == 0 || e.Tick == row.FirstDeathTick))
                {
                    row.FirstDeathTick = e.Tick;
                    if (target.Unit.Id == "F03") row.FirstDeathGolem++;
                }
            }
            return row;
        }

        private static void Add(Tally t, Row row, FieldResult field, BattleResult battle)
        {
            t.Rows++;
            if (battle.Won) t.Wins++;
            t.Stars += battle.Stars;
            if (battle.Stars == 3) t.ThreeStars++;
            if (field.TimedOut) t.Timeouts++;
            t.Ticks += field.TicksElapsed;
            t.Survivors += field.LivingPlayerCount;
            t.Golems += row.Golems;
            t.GolemsAlive += row.GolemsAlive;
            t.Sides.Add(row.Sides);
            if (row.FirstDeathTick > 0) { t.FirstDeathTicks += row.FirstDeathTick; t.WithFirstDeath++; }
            t.FirstDeathGolem += row.FirstDeathGolem;
        }

        private static void AddRecorded(List<Case> cases, ContentCatalog catalog, string group, string text, int from, int to)
        {
            var book = new SolutionBook(text);
            var all = new[] { Faction.Ember, Faction.Grove, Faction.Frost };
            int before = cases.Count;
            for (int level = from; level <= to; level++)
            {
                NodeDef node = catalog.GetNode("L" + level.ToString("000"));
                for (int mask = 1; mask < 8; mask++)
                {
                    var packs = new List<Faction>();
                    for (int i = 0; i < 3; i++) if ((mask & (1 << i)) != 0) packs.Add(all[i]);
                    List<SolutionMove> moves = packs.Count <= node.PackLimit ? book.Find(node.Id, packs) : null;
                    if (moves == null) continue;
                    var draft = new DraftSession(catalog, node, packs, UnlockRules.GetUnlockedUnits(node.Level));
                    foreach (SolutionMove m in moves)
                    {
                        DraftResult r = m.IsBuy ? draft.Buy(m.OfferIndex) : draft.MoveOrMerge(m.From, m.To);
                        Assert.IsTrue(r.Success, node.Id + ": " + r.Message);
                    }
                    var squads = new List<SquadInit>();
                    foreach (DraftSquad s in draft.GetDeployedBoardSquads())
                        squads.Add(new SquadInit(s.Id, s.UnitId, s.Tier, s.Cell.Index));
                    string name = string.Join("+", packs);
                    cases.Add(new Case { Group = group, Name = node.Id + " " + name, Node = node, Squads = squads, Packs = name });
                    // The same row again, split by pack choice.
                    cases.Add(new Case { Group = group + ":" + name, Name = node.Id, Node = node, Squads = squads });
                }
            }
            Assert.Greater(cases.Count, before, "no recorded lines for " + group);
        }

        // Equal-tier formations against every campaign enemy line (not legal drafts: a stress comparison only).
        private static void AddStress(List<Case> cases, ContentCatalog catalog)
        {
            var formations = new[]
            {
                "golem-solo|F03:0",
                "golem-front-knight-behind|F03:0,F01:4",
                "golem-beside-knight|F03:0,F01:1",
                "golem-behind-knight|F01:0,F03:4",
                "golem-front-witch-behind|F03:0,F02:4",
                "golem-beside-witch|F03:0,F02:1",
                "treant-3fairy|G01:0,G03:4,G03:5,G03:1",
                "treant-archers|G01:0,G02:4,G02:5,G02:1",
                "witches|F01:0,F02:4,F02:5,F02:1",
                "spirits|F01:0,F04:4,F04:5,F02:1",
                "guard-column|E01:0,E03:4,E02:1,E03:5"
            };
            foreach (string formation in formations)
            {
                string[] parts = formation.Split('|');
                foreach (int tier in new[] { 1, 3, 5 })
                {
                    var squads = new List<SquadInit>();
                    string[] units = parts[1].Split(',');
                    for (int i = 0; i < units.Length; i++)
                    {
                        string[] u = units[i].Split(':');
                        squads.Add(new SquadInit(i + 1, u[0], tier, int.Parse(u[1])));
                    }
                    foreach (NodeDef node in catalog.Nodes)
                        cases.Add(new Case { Group = "stress:" + parts[0] + ":T" + tier, Name = node.Id, Node = node, Squads = squads });
                }
            }
        }

        private static string ReadUp(params string[] candidates)
        {
            string dir = TestContext.CurrentContext.TestDirectory;
            for (int i = 0; i < 9 && dir != null; i++)
            {
                foreach (string sub in candidates)
                {
                    string p = Path.Combine(dir, sub);
                    if (File.Exists(p)) return File.ReadAllText(p);
                }
                DirectoryInfo up = Directory.GetParent(dir);
                dir = up == null ? null : up.FullName;
            }
            throw new FileNotFoundException(candidates[0]);
        }
    }
}
