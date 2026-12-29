using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace IMS.Domain
{
    public struct Xorshift32
    {
        private uint _state;

        public uint State
        {
            get { return _state; }
        }

        public Xorshift32(uint seed)
        {
            _state = seed == 0u ? 1u : seed;
        }

        public uint NextUInt32()
        {
            uint x = _state;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _state = x;
            return x;
        }

        public int Next(int n)
        {
            if (n <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(n));
            }

            ulong ubound = (ulong)n;
            ulong ulimit = (0x100000000UL / ubound) * ubound;
            while (true)
            {
                uint v = NextUInt32();
                if ((ulong)v < ulimit)
                {
                    return (int)((ulong)v % ubound);
                }
            }
        }
    }

    public static class SeedDeriver
    {
        public static uint DeriveDraftSeed(
            string contentVersion,
            string nodeId,
            IEnumerable<Faction> chosenPacks,
            IEnumerable<string> unlockedUnits,
            long nodeSeed)
        {
            var packNames = new List<string>();
            var packSeen = new HashSet<string>(StringComparer.Ordinal);
            foreach (Faction p in chosenPacks)
            {
                string name = p.ToString();
                if (packSeen.Add(name))
                {
                    packNames.Add(name);
                }
            }
            packNames.Sort(StringComparer.Ordinal);

            var unitNames = new List<string>();
            var unitSeen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string u in unlockedUnits)
            {
                if (unitSeen.Add(u))
                {
                    unitNames.Add(u);
                }
            }
            unitNames.Sort(StringComparer.Ordinal);

            string canonical = string.Concat(
                contentVersion ?? string.Empty,
                "|",
                nodeId ?? string.Empty,
                "|",
                string.Join(",", packNames.ToArray()),
                "|",
                string.Join(",", unitNames.ToArray()),
                "|",
                nodeSeed.ToString(System.Globalization.CultureInfo.InvariantCulture));

            byte[] input = Encoding.UTF8.GetBytes(canonical);
            byte[] hash;
            using (SHA256 sha = SHA256.Create())
            {
                hash = sha.ComputeHash(input);
            }

            uint seed = (uint)hash[0]
                | ((uint)hash[1] << 8)
                | ((uint)hash[2] << 16)
                | ((uint)hash[3] << 24);

            return seed == 0u ? 1u : seed;
        }

        public static readonly Faction[] FactionPreferenceCycle = new Faction[]
        {
            Faction.Ember,
            Faction.Grove,
            Faction.Frost
        };

        public static int GetPreferredFactionIndex(long nodeSeed)
        {
            long mod = nodeSeed % 3L;
            if (mod < 0)
            {
                mod += 3L;
            }
            return (int)mod;
        }

        public static Faction GetRunePreferredFaction(long nodeSeed)
        {
            return FactionPreferenceCycle[GetPreferredFactionIndex(nodeSeed)];
        }

        public static Faction GetCrystalPreferredFaction(long nodeSeed, int beatOneIndexed)
        {
            int idx = (GetPreferredFactionIndex(nodeSeed) + (beatOneIndexed - 1)) % 3;
            if (idx < 0)
            {
                idx += 3;
            }
            return FactionPreferenceCycle[idx];
        }
    }
}
