using System;

namespace IMS.Domain
{
    public enum LookBuyCode
    {
        Ok = 0,
        NotEnough,
        AlreadyOwned,
        Unknown,
        SaveFailed
    }

    public sealed class LookBuyResult
    {
        public LookBuyCode Code { get; }
        public string Id { get; }
        public int MissingCoins { get; }
        public int CoinsAfter { get; }
        public bool Success { get { return Code == LookBuyCode.Ok; } }

        public LookBuyResult(LookBuyCode code, string id, int missingCoins, int coinsAfter)
        {
            Code = code;
            Id = id;
            MissingCoins = missingCoins;
            CoinsAfter = coinsAfter;
        }
    }

    public enum LookUseCode
    {
        Ok = 0,
        NotOwned,
        Unknown,
        SaveFailed
    }

    public sealed class LookUseResult
    {
        public LookUseCode Code { get; }
        public string Id { get; }
        public bool Active { get; }
        public bool Success { get { return Code == LookUseCode.Ok; } }

        public LookUseResult(LookUseCode code, string id, bool active)
        {
            Code = code;
            Id = id;
            Active = active;
        }
    }

    public static class Looks
    {
        public static LookBuyResult Buy(ProgressState progress, EconomyDef economy, string id)
        {
            if (progress == null)
            {
                throw new ArgumentNullException(nameof(progress));
            }
            if (economy == null)
            {
                throw new ArgumentNullException(nameof(economy));
            }

            CosmeticDef def = economy.GetCosmetic(id);
            if (def == null)
            {
                return new LookBuyResult(LookBuyCode.Unknown, id, 0, progress.Coins);
            }

            if (progress.OwnedCosmetics.Contains(def.Id))
            {
                return new LookBuyResult(LookBuyCode.AlreadyOwned, def.Id, 0, progress.Coins);
            }

            int currentCoins = progress.Coins < 0 ? 0 : progress.Coins;
            if (currentCoins < def.CoinCost)
            {
                return new LookBuyResult(LookBuyCode.NotEnough, def.Id, def.CoinCost - currentCoins, progress.Coins);
            }

            int nextCoins = currentCoins - def.CoinCost;
            if (nextCoins < 0)
            {
                nextCoins = 0;
            }
            progress.Coins = nextCoins;
            progress.OwnedCosmetics.Add(def.Id);
            return new LookBuyResult(LookBuyCode.Ok, def.Id, 0, progress.Coins);
        }

        public static LookUseResult Use(ProgressState progress, EconomyDef economy, string id, bool on)
        {
            if (progress == null)
            {
                throw new ArgumentNullException(nameof(progress));
            }
            if (economy == null)
            {
                throw new ArgumentNullException(nameof(economy));
            }

            CosmeticDef def = economy.GetCosmetic(id);
            if (def == null)
            {
                return new LookUseResult(LookUseCode.Unknown, id, false);
            }

            if (!progress.OwnedCosmetics.Contains(def.Id))
            {
                return new LookUseResult(LookUseCode.NotOwned, def.Id, false);
            }

            if (on)
            {
                progress.ActiveCosmetics.Add(def.Id);
            }
            else
            {
                progress.ActiveCosmetics.Remove(def.Id);
            }

            return new LookUseResult(LookUseCode.Ok, def.Id, on);
        }
    }
}
