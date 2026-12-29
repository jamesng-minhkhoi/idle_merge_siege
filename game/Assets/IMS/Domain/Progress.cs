using System;
using System.Collections.Generic;

namespace IMS.Domain
{
    public sealed class ProgressState
    {
        public Dictionary<string, int> BestStars { get; }
        public Dictionary<string, int> BestPercent { get; }
        public HashSet<string> Receipts { get; }
        public int Coins { get; set; }
        public HashSet<string> OwnedCosmetics { get; }
        public HashSet<string> ActiveCosmetics { get; }
        public HashSet<string> SeenUnlocks { get; }
        public bool SeenUnlocksInitialized { get; set; }
        public long LastClaimUtc { get; set; }
        public long LastKnownUtc { get; set; }

        public ProgressState(int initialCoins = 0)
        {
            BestStars = new Dictionary<string, int>(StringComparer.Ordinal);
            BestPercent = new Dictionary<string, int>(StringComparer.Ordinal);
            Receipts = new HashSet<string>(StringComparer.Ordinal);
            Coins = initialCoins;
            OwnedCosmetics = new HashSet<string>(StringComparer.Ordinal);
            ActiveCosmetics = new HashSet<string>(StringComparer.Ordinal);
            SeenUnlocks = new HashSet<string>(StringComparer.Ordinal);
            SeenUnlocksInitialized = true;
            LastClaimUtc = 0L;
            LastKnownUtc = 0L;
        }

        public bool OwnsCosmetic(string id)
        {
            return !string.IsNullOrEmpty(id) && OwnedCosmetics.Contains(id);
        }

        public bool IsCosmeticActive(string id)
        {
            return !string.IsNullOrEmpty(id) && OwnedCosmetics.Contains(id) && ActiveCosmetics.Contains(id);
        }

        public int CleanCosmetics(EconomyDef economy)
        {
            int removed = 0;

            var invalidOwned = new List<string>();
            foreach (string id in OwnedCosmetics)
            {
                if (string.IsNullOrEmpty(id) || (economy != null && economy.GetCosmetic(id) == null))
                {
                    invalidOwned.Add(id);
                }
            }
            for (int i = 0; i < invalidOwned.Count; i++)
            {
                if (OwnedCosmetics.Remove(invalidOwned[i]))
                {
                    removed++;
                }
            }

            var invalidActive = new List<string>();
            foreach (string id in ActiveCosmetics)
            {
                if (string.IsNullOrEmpty(id)
                    || (economy != null && economy.GetCosmetic(id) == null)
                    || !OwnedCosmetics.Contains(id))
                {
                    invalidActive.Add(id);
                }
            }
            for (int i = 0; i < invalidActive.Count; i++)
            {
                if (ActiveCosmetics.Remove(invalidActive[i]))
                {
                    removed++;
                }
            }

            return removed;
        }

        public int GetBestStars(string nodeId)
        {
            int stars;
            if (nodeId != null && BestStars.TryGetValue(nodeId, out stars))
            {
                return stars;
            }
            return 0;
        }

        public int GetBestPercent(string nodeId)
        {
            int pct;
            if (nodeId != null && BestPercent.TryGetValue(nodeId, out pct))
            {
                return pct;
            }
            return 0;
        }

        public bool IsNodeCompleted(string nodeId)
        {
            return GetBestStars(nodeId) >= 2;
        }

        public bool IsNodeUnlocked(NodeDef node)
        {
            if (node == null)
            {
                return false;
            }
            if (string.IsNullOrEmpty(node.Prerequisite))
            {
                return true;
            }
            return GetBestStars(node.Prerequisite) >= node.PrereqStars;
        }

        public string GetNextNodeId(ContentCatalog catalog)
        {
            if (catalog == null || catalog.Nodes.Count == 0)
            {
                return null;
            }

            string lastUnlocked = catalog.Nodes[0].Id;
            for (int i = 0; i < catalog.Nodes.Count; i++)
            {
                NodeDef node = catalog.Nodes[i];
                if (IsNodeUnlocked(node))
                {
                    lastUnlocked = node.Id;
                    if (!IsNodeCompleted(node.Id))
                    {
                        return node.Id;
                    }
                }
            }
            return lastUnlocked;
        }

        public int GetHighestUnlockedLevel(ContentCatalog catalog)
        {
            int maxLevel = 1;
            for (int i = 0; i < catalog.Nodes.Count; i++)
            {
                NodeDef node = catalog.Nodes[i];
                if (IsNodeUnlocked(node) && node.Level > maxLevel)
                {
                    maxLevel = node.Level;
                }
            }
            return maxLevel;
        }

        public int GetChaptersCompleted(ContentCatalog catalog)
        {
            var chapterTotals = new Dictionary<int, int>();
            var chapterCleared = new Dictionary<int, int>();

            for (int i = 0; i < catalog.Nodes.Count; i++)
            {
                NodeDef node = catalog.Nodes[i];
                int total;
                chapterTotals.TryGetValue(node.Chapter, out total);
                chapterTotals[node.Chapter] = total + 1;

                if (IsNodeCompleted(node.Id))
                {
                    int cleared;
                    chapterCleared.TryGetValue(node.Chapter, out cleared);
                    chapterCleared[node.Chapter] = cleared + 1;
                }
            }

            int completed = 0;
            foreach (KeyValuePair<int, int> kv in chapterTotals)
            {
                int cleared;
                if (chapterCleared.TryGetValue(kv.Key, out cleared) && cleared >= kv.Value)
                {
                    completed++;
                }
            }
            return completed;
        }

        public int ApplyBattleResult(NodeDef node, BattleResult result, EconomyDef economy)
        {
            if (node == null || result == null || economy == null)
            {
                return 0;
            }

            int prevStars = GetBestStars(node.Id);
            if (result.Stars > prevStars)
            {
                BestStars[node.Id] = result.Stars;
            }

            int prevPct = GetBestPercent(node.Id);
            if (result.Percent > prevPct)
            {
                BestPercent[node.Id] = result.Percent;
            }

            int coinsPaid = 0;
            if (result.Stars >= 2)
            {
                string firstKey = node.Id + "|first";
                if (Receipts.Add(firstKey))
                {
                    coinsPaid += node.RewardCoinFirstClear;
                }
            }
            if (result.Stars >= 3)
            {
                string thirdKey = node.Id + "|third";
                if (Receipts.Add(thirdKey))
                {
                    coinsPaid += economy.ThirdStarBonusOnce;
                }
            }

            Coins += coinsPaid;
            return coinsPaid;
        }

        public bool IsIdleUnlocked(EconomyDef economy)
        {
            string nodeId = "L" + economy.IdleStartsAfterLevel.ToString("D3");
            return IsNodeCompleted(nodeId);
        }

        public void InitializeIdleClockIfNeeded(EconomyDef economy, long nowUtcSeconds)
        {
            if (nowUtcSeconds > LastKnownUtc)
            {
                LastKnownUtc = nowUtcSeconds;
            }
            if (IsIdleUnlocked(economy) && LastClaimUtc <= 0L)
            {
                LastClaimUtc = LastKnownUtc > 0L ? LastKnownUtc : nowUtcSeconds;
            }
        }
    }
}
