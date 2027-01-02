using System;
using System.Collections.Generic;

namespace IMS.Domain
{
    public sealed class CounterPick
    {
        public Faction Faction { get; }
        /// <summary>Sum of the tiers of the enemy squads this faction hits harder.</summary>
        public int Score { get; }
        public int Enemies { get; }

        public CounterPick(Faction faction, int score, int enemies)
        {
            Faction = faction;
            Score = score;
            Enemies = enemies;
        }
    }

    /// <summary>
    /// The scout screen's suggestion: which packs hit the enemy squads harder. Troop affinity only; the fort's own
    /// preference plays no part. It reads, and never selects anything.
    /// </summary>
    public sealed class CounterAdvice
    {
        private static readonly Faction[] Order = { Faction.Ember, Faction.Grove, Faction.Frost };

        /// <summary>Best first, at most the fort's pack limit. Empty when no open pack counters anything.</summary>
        public IReadOnlyList<CounterPick> Picks { get; }
        /// <summary>A still locked faction at least as good as the weakest pick (or filling a free place), else null.</summary>
        public CounterPick Locked { get; }

        private CounterAdvice(IReadOnlyList<CounterPick> picks, CounterPick locked)
        {
            Picks = picks;
            Locked = locked;
        }

        public static CounterAdvice For(ContentCatalog catalog, NodeDef node)
        {
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            if (node == null) throw new ArgumentNullException(nameof(node));

            var open = new List<CounterPick>();
            CounterPick locked = null;
            List<string> unlockedUnits = UnlockRules.GetUnlockedUnits(node.Level);

            // Faction order first, so that a full tie keeps it.
            foreach (Faction faction in Order)
            {
                int score = 0, count = 0;
                foreach (EnemySpawnDef enemy in node.Enemies)
                {
                    UnitDef unit = catalog.GetUnit(enemy.UnitId);
                    if (unit == null
                        || catalog.Affinity.GetPermille(faction, unit.Faction) != catalog.Affinity.AdvantagePermille) continue;
                    score += enemy.Tier;
                    count++;
                }
                if (count == 0) continue;

                var pick = new CounterPick(faction, score, count);
                if (!UnlockRules.IsPackUnlocked(faction, node.Level))
                {
                    if (locked == null || Compare(pick, locked) < 0) locked = pick;
                }
                else if (DraftSession.BuildPool(catalog, node, new[] { faction }, unlockedUnits).Count > 0)
                {
                    int at = 0;
                    while (at < open.Count && Compare(open[at], pick) <= 0) at++;
                    open.Insert(at, pick);
                }
            }

            int limit = Math.Max(1, node.PackLimit);
            if (open.Count > limit) open.RemoveRange(limit, open.Count - limit);
            if (locked != null && open.Count == limit && Compare(locked, open[open.Count - 1]) > 0) locked = null;
            return new CounterAdvice(open.AsReadOnly(), locked);
        }

        // Negative when a ranks ahead of b: more tiers countered, then more squads.
        private static int Compare(CounterPick a, CounterPick b)
        {
            return a.Score != b.Score ? b.Score - a.Score : b.Enemies - a.Enemies;
        }
    }
}
