using System;
using System.Collections.Generic;
using System.Globalization;
using IMS.Domain;

namespace IMS.App
{
    /// <summary>One step of a recorded winning placement.</summary>
    public struct SolutionMove
    {
        public bool IsBuy;
        public int OfferIndex;
        public CellRef From;
        public CellRef To;
    }

    /// <summary>
    /// Winning moves for every public level and pack choice, found by the solver (game/Tools/Solver).
    /// They are valid from the untouched draft of that level with those packs.
    /// </summary>
    public sealed class SolutionBook
    {
        private readonly Dictionary<string, string> _lines = new Dictionary<string, string>(StringComparer.Ordinal);

        public int Count { get { return _lines.Count; } }

        public SolutionBook(string text)
        {
            foreach (string raw in (text ?? string.Empty).Split('\n'))
            {
                string line = raw.Trim();
                int cut = line.LastIndexOf('|');
                if (cut > 0) _lines[line.Substring(0, cut)] = line.Substring(cut + 1);
            }
        }

        /// <summary>The moves, or null when none are recorded.</summary>
        public List<SolutionMove> Find(string nodeId, IEnumerable<Faction> packs)
        {
            var names = new List<string>();
            foreach (Faction f in packs) names.Add(f.ToString());
            names.Sort(StringComparer.Ordinal);
            string moves;
            if (!_lines.TryGetValue(nodeId + "|" + string.Join("+", names.ToArray()), out moves)) return null;
            var list = new List<SolutionMove>();
            foreach (string part in moves.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (part.StartsWith("M:", StringComparison.Ordinal))
                {
                    int arrow = part.IndexOf('>');
                    list.Add(new SolutionMove { From = Cell(part.Substring(2, arrow - 2)), To = Cell(part.Substring(arrow + 1)) });
                }
                else
                {
                    list.Add(new SolutionMove { IsBuy = true, OfferIndex = int.Parse(part.Substring(1), CultureInfo.InvariantCulture) });
                }
            }
            return list;
        }

        private static CellRef Cell(string s)
        {
            int i = int.Parse(s.Substring(1), CultureInfo.InvariantCulture);
            return s[0] == 'R' ? CellRef.Reserve(i) : CellRef.Board(i);
        }
    }
}
