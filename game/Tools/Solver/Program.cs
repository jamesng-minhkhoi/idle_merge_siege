using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using IMS.App;
using IMS.Domain;

namespace IMS.Solver
{
    internal static class Program
    {
        private struct IndexedNode
        {
            public int Index;
            public NodeDef Node;
        }

        public static int Main(string[] args)
        {
            SolverOptions options;
            try
            {
                options = ParseArgs(args);
            }
            catch (ArgumentException ex)
            {
                Console.Error.WriteLine("Error: " + ex.Message);
                Console.Error.WriteLine("Usage: Solver [--from N] [--to N] [--nodes ID,ID] [--budget N] [--out PATH]"
                    + " [--profile legacy|combo-witch4|combo-witch4-guard-position[-ward-cap|-ward-overfill|-ward-tierplus1|-ward-tierplus1-capped]]");
                return 2;
            }

            if (options.FromLevel > options.ToLevel)
            {
                Console.Error.WriteLine("Error: --from cannot be greater than --to.");
                return 2;
            }
            if (options.Budget < 1)
            {
                Console.Error.WriteLine("Error: --budget must be >= 1.");
                return 2;
            }

            if (options.Profile == "combo-witch4")
            {
                NodeSolver.Profile = CombatProfile.ComboWitch4;
            }
            else if (options.Profile == "combo-witch4-guard-position")
            {
                NodeSolver.Profile = CombatProfile.ComboWitch4GuardByPosition;
            }
            else if (options.Profile == "combo-witch4-guard-position-ward-cap")
            {
                NodeSolver.Profile = CombatProfile.ComboWitch4GuardByPosition.WithTierWard();
            }
            else if (options.Profile == "combo-witch4-guard-position-ward-overfill")
            {
                NodeSolver.Profile = CombatProfile.ComboWitch4GuardByPosition.WithTierWardOverfill();
            }
            else if (options.Profile == "combo-witch4-guard-position-ward-tierplus1")
            {
                NodeSolver.Profile = CombatProfile.ComboWitch4GuardByPosition.WithTierPlusOneWard();
            }
            else if (options.Profile == "combo-witch4-guard-position-ward-tierplus1-capped")
            {
                NodeSolver.Profile = CombatProfile.ComboWitch4GuardByPosition.WithTierPlusOneWardCapped();
            }
            else if (options.Profile != "legacy")
            {
                Console.Error.WriteLine("Error: unknown --profile " + options.Profile);
                return 2;
            }
            // Experiment results must never land in the default report by accident.
            if (options.Profile != "legacy" && string.IsNullOrEmpty(options.OutPath))
            {
                Console.Error.WriteLine("Error: --profile " + options.Profile + " requires --out.");
                return 2;
            }
            Console.WriteLine("Combat profile: " + options.Profile);

            ContentCatalog catalog = LoadCatalog();

            if (options.Nodes != null)
            {
                foreach (string id in options.Nodes)
                {
                    bool known = false;
                    for (int i = 0; i < catalog.Nodes.Count; i++)
                    {
                        known |= catalog.Nodes[i].Id == id;
                    }
                    if (!known)
                    {
                        Console.Error.WriteLine("Error: unknown node " + id);
                        return 2;
                    }
                }
            }

            var selected = new List<NodeDef>();
            for (int i = 0; i < catalog.Nodes.Count; i++)
            {
                NodeDef node = catalog.Nodes[i];
                if (node.Level >= options.FromLevel && node.Level <= options.ToLevel
                    && (options.Nodes == null || Array.IndexOf(options.Nodes, node.Id) >= 0))
                {
                    selected.Add(node);
                }
            }
            selected.Sort((a, b) => a.Level.CompareTo(b.Level) != 0
                ? a.Level.CompareTo(b.Level)
                : string.Compare(a.Id, b.Id, StringComparison.Ordinal));

            if (selected.Count == 0)
            {
                Console.Error.WriteLine("No nodes matched level range " + options.FromLevel + ".." + options.ToLevel + ".");
                return 1;
            }

            var indexed = new IndexedNode[selected.Count];
            for (int i = 0; i < selected.Count; i++)
            {
                indexed[i] = new IndexedNode { Index = i, Node = selected[i] };
            }

            var results = new NodeSolveResult[selected.Count];
            var sw = Stopwatch.StartNew();

            Parallel.ForEach(indexed, item =>
            {
                results[item.Index] = NodeSolver.SolveNode(catalog, item.Node, options.Budget);
            });

            sw.Stop();

            string outPath = string.IsNullOrEmpty(options.OutPath) ? ResolveDefaultOutPath() : options.OutPath;
            WriteCsv(outPath, results);
            PrintSummary(results, outPath, sw.Elapsed.TotalSeconds);

            return 0;
        }

        private static SolverOptions ParseArgs(string[] args)
        {
            var opts = new SolverOptions();
            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                string key = arg;
                string value = null;

                int eq = arg.IndexOf('=');
                if (eq > 0)
                {
                    key = arg.Substring(0, eq);
                    value = arg.Substring(eq + 1);
                }

                if (string.Equals(key, "--from", StringComparison.Ordinal))
                {
                    value = value ?? RequireValue(args, ref i, key);
                    opts.FromLevel = ParseInt(value, key);
                }
                else if (string.Equals(key, "--to", StringComparison.Ordinal))
                {
                    value = value ?? RequireValue(args, ref i, key);
                    opts.ToLevel = ParseInt(value, key);
                }
                else if (string.Equals(key, "--budget", StringComparison.Ordinal))
                {
                    value = value ?? RequireValue(args, ref i, key);
                    opts.Budget = ParseInt(value, key);
                }
                else if (string.Equals(key, "--out", StringComparison.Ordinal))
                {
                    value = value ?? RequireValue(args, ref i, key);
                    opts.OutPath = value;
                }
                else if (string.Equals(key, "--profile", StringComparison.Ordinal))
                {
                    opts.Profile = value ?? RequireValue(args, ref i, key);
                }
                else if (string.Equals(key, "--nodes", StringComparison.Ordinal))
                {
                    value = value ?? RequireValue(args, ref i, key);
                    opts.Nodes = value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                }
                else
                {
                    throw new ArgumentException("Unknown option: " + arg);
                }
            }
            return opts;
        }

        private static string RequireValue(string[] args, ref int index, string key)
        {
            if (index + 1 >= args.Length)
            {
                throw new ArgumentException("Missing value for " + key);
            }
            index++;
            return args[index];
        }

        private static int ParseInt(string raw, string key)
        {
            int val;
            if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out val))
            {
                throw new ArgumentException("Invalid integer for " + key + ": " + raw);
            }
            return val;
        }

        private static ContentCatalog LoadCatalog()
        {
            string dir = FindContentDirectory();
            string campaign = File.ReadAllText(Path.Combine(dir, "campaign.json"));
            string units = File.ReadAllText(Path.Combine(dir, "units.json"));
            string forts = File.ReadAllText(Path.Combine(dir, "forts.json"));
            string economy = File.ReadAllText(Path.Combine(dir, "economy.json"));
            string fixedOffers = File.ReadAllText(Path.Combine(dir, "fixed_offers.json"));

            return ContentLoader.LoadFromJsonStrings(campaign, units, forts, economy, fixedOffers, "v1");
        }

        private static string FindContentDirectory()
        {
            string baseDir = AppContext.BaseDirectory;
            string outContent = Path.Combine(baseDir, "Content");
            if (File.Exists(Path.Combine(outContent, "campaign.json")) &&
                File.Exists(Path.Combine(outContent, "fixed_offers.json")))
            {
                return outContent;
            }

            string dir = baseDir;
            for (int i = 0; i < 8; i++)
            {
                string handoff = Path.Combine(dir, "Idle_Merge_Siege_Handoff", "content");
                string streaming = Path.Combine(dir, "game", "Assets", "Resources", "Content");
                if (File.Exists(Path.Combine(handoff, "campaign.json")) &&
                    File.Exists(Path.Combine(streaming, "fixed_offers.json")))
                {
                    string merged = Path.Combine(Path.GetTempPath(), "ims_solver_content");
                    Directory.CreateDirectory(merged);
                    File.Copy(Path.Combine(handoff, "campaign.json"), Path.Combine(merged, "campaign.json"), true);
                    File.Copy(Path.Combine(handoff, "units.json"), Path.Combine(merged, "units.json"), true);
                    File.Copy(Path.Combine(handoff, "forts.json"), Path.Combine(merged, "forts.json"), true);
                    File.Copy(Path.Combine(handoff, "economy.json"), Path.Combine(merged, "economy.json"), true);
                    File.Copy(Path.Combine(streaming, "fixed_offers.json"), Path.Combine(merged, "fixed_offers.json"), true);
                    return merged;
                }
                DirectoryInfo parent = Directory.GetParent(dir);
                if (parent == null)
                {
                    break;
                }
                dir = parent.FullName;
            }

            throw new FileNotFoundException("Could not locate Content directory from " + baseDir);
        }

        private static string ResolveDefaultOutPath()
        {
            string cwd = Environment.CurrentDirectory;
            string fromRepo = Path.Combine(cwd, "game", "Tools", "Solver");
            if (Directory.Exists(fromRepo))
            {
                return Path.Combine(fromRepo, "out", "report.csv");
            }
            if (File.Exists(Path.Combine(cwd, "Solver.csproj")))
            {
                return Path.Combine(cwd, "out", "report.csv");
            }
            return Path.Combine(cwd, "game", "Tools", "Solver", "out", "report.csv");
        }

        private static void WriteCsv(string outPath, NodeSolveResult[] results)
        {
            string fullPath = Path.GetFullPath(outPath);
            string dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var sb = new StringBuilder();
            sb.AppendLine("node,category,packs,novice_win,normal_win,best_stars,distinct_solutions,distinct_role_sets,median_field_ticks,timeout_rate_normal,median_siege_beats,example_actions");

            for (int i = 0; i < results.Length; i++)
            {
                NodeSolveResult nodeRes = results[i];
                for (int r = 0; r < nodeRes.Rows.Count; r++)
                {
                    PackRowResult row = nodeRes.Rows[r];
                    sb.Append(CsvEscape(row.NodeId)).Append(',');
                    sb.Append(row.Category.ToString()).Append(',');
                    sb.Append(CsvEscape(row.PacksLabel)).Append(',');
                    sb.Append(row.NoviceWin.ToString("0.0000", CultureInfo.InvariantCulture)).Append(',');
                    sb.Append(row.NormalWin.ToString("0.0000", CultureInfo.InvariantCulture)).Append(',');
                    sb.Append(row.BestStars.ToString(CultureInfo.InvariantCulture)).Append(',');
                    sb.Append(row.DistinctSolutions.ToString(CultureInfo.InvariantCulture)).Append(',');
                    sb.Append(row.DistinctRoleSets.ToString(CultureInfo.InvariantCulture)).Append(',');
                    sb.Append(row.MedianFieldTicks.ToString("0.#", CultureInfo.InvariantCulture)).Append(',');
                    sb.Append(row.TimeoutRateNormal.ToString("0.0000", CultureInfo.InvariantCulture)).Append(',');
                    sb.Append(row.MedianSiegeBeats.ToString("0.#", CultureInfo.InvariantCulture)).Append(',');
                    sb.Append(CsvEscape(row.ExampleActions));
                    sb.AppendLine();
                }
            }

            File.WriteAllText(fullPath, sb.ToString(), new UTF8Encoding(false));
        }

        private static string CsvEscape(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }
            if (value.IndexOf(',') >= 0 || value.IndexOf('"') >= 0 || value.IndexOf('\n') >= 0 || value.IndexOf('\r') >= 0)
            {
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            }
            return value;
        }

        private static void PrintSummary(NodeSolveResult[] results, string outPath, double elapsedSeconds)
        {
            var noTwoStarNodes = new List<string>();
            var noThreeStarNodes = new List<string>();
            var noTwoStarPacks = new List<string>();
            var underThreeSolutions = new List<string>();
            var over95AfterL15 = new List<string>();
            var under35AfterL15 = new List<string>();

            var normalWinsByCategory = new Dictionary<NodeCategory, List<double>>();
            foreach (NodeCategory cat in Enum.GetValues(typeof(NodeCategory)))
            {
                normalWinsByCategory[cat] = new List<double>();
            }

            int totalRows = 0;
            long totalBattles = 0;

            for (int i = 0; i < results.Length; i++)
            {
                NodeSolveResult n = results[i];
                if (n.NodeBestStars < 2)
                {
                    noTwoStarNodes.Add(n.NodeId);
                }
                if (n.NodeBestStars < 3)
                {
                    noThreeStarNodes.Add(n.NodeId);
                }
                if (n.NodeDistinctSolutions < 3)
                {
                    underThreeSolutions.Add(n.NodeId);
                }
                if (n.Level > 15)
                {
                    if (n.NodeBestNormalWin > 0.95)
                    {
                        over95AfterL15.Add(n.NodeId + "(" + n.NodeBestNormalWin.ToString("0.00", CultureInfo.InvariantCulture) + ")");
                    }
                    else if (n.NodeBestNormalWin < 0.35)
                    {
                        under35AfterL15.Add(n.NodeId + "(" + n.NodeBestNormalWin.ToString("0.00", CultureInfo.InvariantCulture) + ")");
                    }
                }

                for (int r = 0; r < n.Rows.Count; r++)
                {
                    PackRowResult row = n.Rows[r];
                    totalRows++;
                    totalBattles += row.BattlesRun;
                    normalWinsByCategory[row.Category].Add(row.NormalWin);
                    if (row.BestStars < 2)
                    {
                        noTwoStarPacks.Add(row.NodeId + "[" + row.PacksLabel + "]");
                    }
                }
            }

            Console.WriteLine("Wrote: " + Path.GetFullPath(outPath));
            Console.WriteLine("Nodes: " + results.Length + " | Pack rows: " + totalRows + " | Battles: " + totalBattles + " | Time: " + elapsedSeconds.ToString("0.00", CultureInfo.InvariantCulture) + "s");
            Console.WriteLine("Nodes with no 2-star solution (" + noTwoStarNodes.Count + "): " + FormatList(noTwoStarNodes));
            Console.WriteLine("Nodes with no 3-star solution (" + noThreeStarNodes.Count + "): " + FormatList(noThreeStarNodes));
            Console.WriteLine("Pack choices with no 2-star solution (" + noTwoStarPacks.Count + "): " + FormatList(noTwoStarPacks));
            Console.WriteLine("Nodes with fewer than 3 distinct solutions (" + underThreeSolutions.Count + "): " + FormatList(underThreeSolutions));
            Console.WriteLine("normal_win per category (min / median / max):");
            foreach (NodeCategory cat in Enum.GetValues(typeof(NodeCategory)))
            {
                List<double> vals = normalWinsByCategory[cat];
                if (vals.Count == 0)
                {
                    continue;
                }
                vals.Sort();
                double min = vals[0];
                double med = SolverUtil.ComputeMedian(vals);
                double max = vals[vals.Count - 1];
                Console.WriteLine(
                    "  " + cat + " (n=" + vals.Count + "): "
                    + min.ToString("0.0000", CultureInfo.InvariantCulture) + " / "
                    + med.ToString("0.0000", CultureInfo.InvariantCulture) + " / "
                    + max.ToString("0.0000", CultureInfo.InvariantCulture));
            }
            Console.WriteLine("Nodes after L15 with best normal_win > 0.95 (" + over95AfterL15.Count + "): " + FormatList(over95AfterL15));
            Console.WriteLine("Nodes after L15 with best normal_win < 0.35 (" + under35AfterL15.Count + "): " + FormatList(under35AfterL15));
        }

        private static string FormatList(List<string> items)
        {
            if (items.Count == 0)
            {
                return "none";
            }
            const int cap = 60;
            if (items.Count <= cap)
            {
                return string.Join(", ", items.ToArray());
            }
            var head = new string[cap];
            for (int i = 0; i < cap; i++)
            {
                head[i] = items[i];
            }
            return string.Join(", ", head) + " ... (+" + (items.Count - cap) + " more)";
        }
    }
}
