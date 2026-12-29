using System;

namespace IMS.Domain
{
    public sealed class IdleClaimResult
    {
        public int CoinsPaid { get; }
        public int RatePerHour { get; }
        public bool ClockRolledBack { get; }
        public bool HitCap { get; }

        public IdleClaimResult(int coinsPaid, int ratePerHour, bool clockRolledBack, bool hitCap)
        {
            CoinsPaid = coinsPaid;
            RatePerHour = ratePerHour;
            ClockRolledBack = clockRolledBack;
            HitCap = hitCap;
        }
    }

    public static class IdleIncome
    {
        public static int GetRatePerHour(int chaptersCompleted, EconomyDef economy)
        {
            if (chaptersCompleted < 0)
            {
                chaptersCompleted = 0;
            }
            int rate = economy.IdleCoinsPerHourBase + economy.IdlePlusPerClearedChapter * chaptersCompleted;
            return Math.Min(economy.IdleMaxRate, rate);
        }

        public static long GetCapSeconds(EconomyDef economy)
        {
            return (long)economy.IdleCapHours * 3600L;
        }

        public static IdleClaimResult Claim(
            ProgressState progress,
            ContentCatalog catalog,
            long nowUtcSeconds)
        {
            EconomyDef economy = catalog.Economy;
            int chapters = progress.GetChaptersCompleted(catalog);
            int rate = GetRatePerHour(chapters, economy);

            // Clock went backward: claim 0 and keep the later saved time.
            if (nowUtcSeconds < progress.LastKnownUtc)
            {
                return new IdleClaimResult(0, rate, true, false);
            }

            progress.LastKnownUtc = nowUtcSeconds;

            if (!progress.IsIdleUnlocked(economy))
            {
                return new IdleClaimResult(0, rate, false, false);
            }

            if (progress.LastClaimUtc <= 0L)
            {
                progress.LastClaimUtc = nowUtcSeconds;
                return new IdleClaimResult(0, rate, false, false);
            }

            if (nowUtcSeconds <= progress.LastClaimUtc)
            {
                return new IdleClaimResult(0, rate, false, false);
            }

            long capSeconds = GetCapSeconds(economy);
            long rawElapsed = nowUtcSeconds - progress.LastClaimUtc;
            bool atCap = rawElapsed >= capSeconds;
            long clampedElapsed = atCap ? capSeconds : rawElapsed;

            int coins = (int)(((long)rate * clampedElapsed) / 3600L);
            if (coins > 0)
            {
                progress.Coins += coins;
            }

            if (atCap)
            {
                progress.LastClaimUtc = nowUtcSeconds;
            }
            else if (coins > 0 && rate > 0)
            {
                // Advance claim time only by whole coins paid so fractional seconds carry forward.
                long secondsConsumed = ((long)coins * 3600L + rate - 1) / rate; // rounded up: never pays a second twice
                progress.LastClaimUtc += secondsConsumed;
            }

            return new IdleClaimResult(coins, rate, false, atCap);
        }
    }
}
