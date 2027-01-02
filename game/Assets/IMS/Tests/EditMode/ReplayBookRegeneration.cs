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
    /// Proposes new replay books for the QA V1 rules. Runs only when IMS_REGEN=1. Reads the two books and the
    /// solver CSVs listed (comma separated) in IMS_REGEN_CSV, and writes solutions.txt, reserve-solutions.txt
    /// and replay_changes.csv to IMS_REGEN_OUT. It never writes over the shipped books.
    /// A line is replaced only by one with more stars; public keys never change.
    /// </summary>
    [TestFixture]
    public sealed class ReplayBookRegeneration
    {
        private sealed class Line
        {
            public string Node, Packs, Moves;
            public int Stars;
            public string Key { get { return Node + "|" + Packs; } }
        }

        private ContentCatalog _catalog;

        [Test]
        public void ProposeBooks()
        {
            if (Environment.GetEnvironmentVariable("IMS_REGEN") != "1")
                Assert.Ignore("Set IMS_REGEN=1 to run.");
            string csvList = Environment.GetEnvironmentVariable("IMS_REGEN_CSV");
            string outDir = Environment.GetEnvironmentVariable("IMS_REGEN_OUT");
            Assert.IsFalse(string.IsNullOrEmpty(csvList), "IMS_REGEN_CSV is required");
            Assert.IsFalse(string.IsNullOrEmpty(outDir), "IMS_REGEN_OUT is required");

            DirectoryInfo game = GameFolder();
            string publicPath = Path.Combine(game.FullName, "Assets/Resources/Content/solutions.txt");
            string reservePath = Path.Combine(game.FullName, "Tools/Solver/reserve-solutions.txt");
            Assert.AreNotEqual(Path.GetFullPath(Path.GetDirectoryName(publicPath)), Path.GetFullPath(outDir));
            Assert.AreNotEqual(Path.GetFullPath(Path.GetDirectoryName(reservePath)), Path.GetFullPath(outDir));

            _catalog = TestContentHelper.LoadCatalog();
            var candidates = new List<Line>();
            foreach (string path in csvList.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                ReadCsv(path.Trim(), candidates);

            List<Line> publicBook = ReadBook(publicPath);
            List<Line> reserveBook = ReadBook(reservePath);
            var changes = new StringBuilder("book,oldKey,newKey,oldStars,newStars\n");
            var problems = new List<string>();

            var byKey = new Dictionary<string, Line>(StringComparer.Ordinal);
            foreach (Line c in candidates)
            {
                Line held;
                if (!byKey.TryGetValue(c.Key, out held) || c.Stars > held.Stars) byKey[c.Key] = c;
            }

            Upgrade("public", publicBook, byKey, changes);
            Upgrade("reserve", reserveBook, byKey, changes);

            var best = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (Line l in publicBook) Note(best, l);
            foreach (Line l in reserveBook) Note(best, l);

            // A reserve node may switch to another pack choice to reach 3 stars; no node is added.
            foreach (Line line in reserveBook)
            {
                if (best[line.Node] >= 3) continue;
                Line other = candidates.Find(c => c.Node == line.Node && c.Stars == 3
                    && !publicBook.Exists(p => p.Key == c.Key));
                if (other == null) continue;
                changes.AppendLine("reserve," + line.Key + "," + other.Key + "," + line.Stars + ",3");
                line.Packs = other.Packs;
                line.Moves = other.Moves;
                line.Stars = 3;
                best[line.Node] = 3;
            }

            foreach (Line l in publicBook)
                if (l.Stars < 2) problems.Add("public " + l.Key + " has " + l.Stars + " stars");
            foreach (NodeDef node in _catalog.Nodes)
            {
                int stars;
                if (!best.TryGetValue(node.Id, out stars) || stars < 3) problems.Add(node.Id + " has no 3-star line");
            }
            if (publicBook.Count != 1123) problems.Add("public keys: " + publicBook.Count + ", expected 1123");
            if (reserveBook.Count != 40) problems.Add("reserve keys: " + reserveBook.Count + ", expected 40");

            Directory.CreateDirectory(outDir);
            WriteBook(Path.Combine(outDir, "solutions.txt"), publicBook);
            WriteBook(Path.Combine(outDir, "reserve-solutions.txt"), reserveBook);
            File.WriteAllText(Path.Combine(outDir, "replay_changes.csv"), changes.ToString());
            TestContext.WriteLine("Books in " + outDir);
            CollectionAssert.IsEmpty(problems, string.Join("; ", problems.ToArray()));
        }

        private void Upgrade(string book, List<Line> lines, Dictionary<string, Line> candidates, StringBuilder changes)
        {
            foreach (Line line in lines)
            {
                line.Stars = Stars(line);
                Line better;
                if (!candidates.TryGetValue(line.Key, out better) || better.Stars <= line.Stars) continue;
                changes.AppendLine(book + "," + line.Key + "," + line.Key + "," + line.Stars + "," + better.Stars);
                line.Moves = better.Moves;
                line.Stars = better.Stars;
            }
        }

        private static void Note(Dictionary<string, int> best, Line line)
        {
            int held;
            best.TryGetValue(line.Node, out held);
            best[line.Node] = Math.Max(held, line.Stars);
        }

        // Stars under QA V1; 0 for an illegal pack choice, an illegal move or a lost battle.
        private int Stars(Line line)
        {
            NodeDef node = _catalog.GetNode(line.Node);
            if (node == null) return 0;
            var unlocked = UnlockRules.GetUnlockedPacks(node.Level);
            var packs = new List<Faction>();
            foreach (string name in line.Packs.Split('+'))
            {
                Faction f;
                if (!Enum.TryParse(name, false, out f) || !unlocked.Contains(f) || packs.Contains(f)) return 0;
                packs.Add(f);
            }
            if (packs.Count == 0 || packs.Count > node.PackLimit) return 0;
            List<SolutionMove> moves = new SolutionBook(line.Key + "|" + line.Moves).Find(node.Id, packs);
            if (moves == null) return 0;
            var draft = new DraftSession(_catalog, node, packs, UnlockRules.GetUnlockedUnits(node.Level));
            foreach (SolutionMove m in moves)
            {
                DraftResult r = m.IsBuy ? draft.Buy(m.OfferIndex) : draft.MoveOrMerge(m.From, m.To);
                if (!r.Success) return 0;
            }
            if (!draft.CanStartBattle) return 0;
            BattleResult result = BattleRunner.RunFromDraft(_catalog, draft, CombatProfile.QaV1);
            return result.Won ? result.Stars : 0;
        }

        private static List<Line> ReadBook(string path)
        {
            var lines = new List<Line>();
            foreach (string raw in File.ReadAllText(path).Split('\n'))
            {
                string[] parts = raw.Trim().Split('|');
                if (parts.Length == 3) lines.Add(new Line { Node = parts[0], Packs = parts[1], Moves = parts[2] });
            }
            return lines;
        }

        private static void WriteBook(string path, List<Line> lines)
        {
            var text = new StringBuilder();
            foreach (Line l in lines) text.Append(l.Key).Append('|').Append(l.Moves).Append('\n');
            File.WriteAllText(path, text.ToString());
        }

        private void ReadCsv(string path, List<Line> into)
        {
            string[] rows = File.ReadAllText(path).Split('\n');
            List<string> header = Fields(rows[0].TrimEnd('\r'));
            int node = header.IndexOf("node"), packs = header.IndexOf("packs"), moves = header.IndexOf("example_actions");
            Assert.IsTrue(node >= 0 && packs >= 0 && moves >= 0, "Not a solver CSV: " + path);
            for (int i = 1; i < rows.Length; i++)
            {
                List<string> f = Fields(rows[i].TrimEnd('\r'));
                if (f.Count <= moves || string.IsNullOrEmpty(f[moves])) continue;
                var line = new Line { Node = f[node], Packs = f[packs], Moves = f[moves] };
                line.Stars = Stars(line);
                into.Add(line);
            }
        }

        private static List<string> Fields(string row)
        {
            var fields = new List<string>();
            var field = new StringBuilder();
            bool quoted = false;
            for (int i = 0; i < row.Length; i++)
            {
                char c = row[i];
                if (c == '"')
                {
                    if (quoted && i + 1 < row.Length && row[i + 1] == '"') { field.Append('"'); i++; }
                    else quoted = !quoted;
                }
                else if (c == ',' && !quoted) { fields.Add(field.ToString()); field.Length = 0; }
                else field.Append(c);
            }
            fields.Add(field.ToString());
            return fields;
        }

        private static DirectoryInfo GameFolder()
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Tools/Solver/reserve-solutions.txt")))
                dir = dir.Parent;
            Assert.NotNull(dir, "Cannot locate the game folder");
            return dir;
        }
    }
}
