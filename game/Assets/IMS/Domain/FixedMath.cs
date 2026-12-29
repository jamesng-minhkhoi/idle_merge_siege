using System;

namespace IMS.Domain
{
    public static class FixedMath
    {
        public static int MulPermille(int value, int permille)
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }
            if (permille < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(permille));
            }

            long prod = (long)value * permille;
            return (int)((prod + 500L) / 1000L);
        }

        public static int SquadHp(UnitDef unit, TierDef tier)
        {
            if (unit == null)
            {
                throw new ArgumentNullException(nameof(unit));
            }
            if (tier == null)
            {
                throw new ArgumentNullException(nameof(tier));
            }
            return MulPermille(unit.BaseHp, tier.HpPermille);
        }

        public static int SquadAttack(UnitDef unit, TierDef tier)
        {
            if (unit == null)
            {
                throw new ArgumentNullException(nameof(unit));
            }
            if (tier == null)
            {
                throw new ArgumentNullException(nameof(tier));
            }
            return MulPermille(unit.BaseAttack, tier.AttackPermille);
        }

        public static int Clamp(int value, int min, int max)
        {
            if (value < min)
            {
                return min;
            }
            if (value > max)
            {
                return max;
            }
            return value;
        }
    }
}
