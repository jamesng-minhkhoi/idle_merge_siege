namespace IMS.Domain
{
    public enum GolemRule
    {
        /// <summary>+1 while no other living ally is in the column (today's rule).</summary>
        Dynamic,
        /// <summary>+1 for the whole battle if the Golem started alone in its column.</summary>
        LockedSoloColumn,
        /// <summary>+1 while in the front row with a living ally directly behind.</summary>
        AllyBehind
    }

    /// <summary>
    /// Combat rule switches. The game runs new battles with <see cref="QaV1"/>; passing no profile still gives
    /// <see cref="Legacy"/>, which old saved battles and comparisons use. Everything else is an experiment.
    /// </summary>
    public sealed class CombatProfile
    {
        /// <summary>0 = Treant keeps +2 shield at each phase start. Above 0 = no shield; one heal per battle instead.</summary>
        public int TreantHealPermille { get; private set; }
        /// <summary>Ember Guard protects only the ally directly behind a front-row Guard.</summary>
        public bool GuardProtectsBehind { get; private set; }
        /// <summary>With GuardProtectsBehind: no valid ally behind means the nearest ally is protected, as today.</summary>
        public bool GuardFallsBackToNearest { get; private set; }
        /// <summary>Nearest-ally fallback breaks ties by board position instead of squad ID.</summary>
        public bool GuardTieByPosition { get; private set; }
        /// <summary>With WardScalesWithTier: add the full 2 x tier whenever shield is below 2 x tier.</summary>
        public bool WardMayOverfill { get; private set; }
        /// <summary>With the tier Ward: the grant and its threshold are tier + 1 instead of 2 x tier.</summary>
        public bool WardGrantsTierPlusOne { get; private set; }
        /// <summary>Experiment: a shield grant (Roots, Guard, synergy, Ward) keeps max(held, grant) and never adds.
        /// One-hit Armor and GuardAura reductions are not shields and are unaffected.</summary>
        public bool ShieldKeepsStrongest { get; private set; }
        /// <summary>Experiment: per target and tick only the strongest external heal counts. A Treant's own
        /// Roots heal is separate.</summary>
        public bool HealKeepsStrongest { get; private set; }
        /// <summary>Ice Knight ignores the first Chill if it had shield before that hit.</summary>
        public bool IceKnightChillResist { get; private set; }
        /// <summary>Winter Spirit gives 2 x tier, filling shield up to 2 x tier at most.</summary>
        public bool WardScalesWithTier { get; private set; }
        /// <summary>Frost Witch chills on attacks 1, 5, 9... instead of once.</summary>
        public bool WitchChillsEveryFourth { get; private set; }
        public GolemRule Golem { get; private set; }

        public static CombatProfile Legacy { get { return new CombatProfile(); } }

        /// <summary>The approved QA V1 rules (see Docs/RULES_CONTRACT.md).</summary>
        public static CombatProfile QaV1 { get { return ComboWitch4GuardByPosition.WithTierPlusOneWardCapped(); } }

        /// <summary>
        /// The V1 candidate under review. Golem and Frost Witch stay on today's rules until their
        /// variants have been compared.
        /// </summary>
        public static CombatProfile V1Candidate
        {
            get { return Legacy.WithTreantHeal(150).WithGuardBehind().WithIceKnightResist().WithTierWard(); }
        }

        /// <summary>Review candidate: Treant 15%, Guard behind-or-nearest, Ice resist, locked Golem, Witch every 4th.</summary>
        public static CombatProfile ComboWitch4
        {
            get
            {
                return Legacy.WithTreantHeal(150).WithGuardBehindPreferred().WithIceKnightResist()
                    .WithGolem(GolemRule.LockedSoloColumn).WithWitchEveryFourth();
            }
        }

        /// <summary>ComboWitch4 with the ID-free Guard tie rule.</summary>
        public static CombatProfile ComboWitch4GuardByPosition { get { return ComboWitch4.WithGuardBehindByPosition(); } }

        private CombatProfile Copy() { return (CombatProfile)MemberwiseClone(); }

        public CombatProfile WithGuardBehindByPosition() { var p = WithGuardBehindPreferred(); p.GuardTieByPosition = true; return p; }

        public CombatProfile WithTreantHeal(int permille) { var p = Copy(); p.TreantHealPermille = permille; return p; }
        public CombatProfile WithGuardBehind() { var p = Copy(); p.GuardProtectsBehind = true; p.GuardFallsBackToNearest = false; return p; }
        public CombatProfile WithGuardBehindPreferred() { var p = Copy(); p.GuardProtectsBehind = true; p.GuardFallsBackToNearest = true; return p; }
        public CombatProfile WithTierWardOverfill() { var p = Copy(); p.WardScalesWithTier = true; p.WardMayOverfill = true; p.WardGrantsTierPlusOne = false; return p; }
        /// <summary>Fills up to tier + 1.</summary>
        public CombatProfile WithTierPlusOneWardCapped() { var p = WithTierPlusOneWard(); p.WardMayOverfill = false; return p; }
        public CombatProfile WithStrongestShield() { var p = Copy(); p.ShieldKeepsStrongest = true; return p; }
        public CombatProfile WithStrongestHeal() { var p = Copy(); p.HealKeepsStrongest = true; return p; }
        /// <summary>Adds tier + 1 while shield is below tier + 1.</summary>
        public CombatProfile WithTierPlusOneWard() { var p = WithTierWardOverfill(); p.WardGrantsTierPlusOne = true; return p; }
        public CombatProfile WithIceKnightResist() { var p = Copy(); p.IceKnightChillResist = true; return p; }
        public CombatProfile WithTierWard() { var p = Copy(); p.WardScalesWithTier = true; p.WardMayOverfill = false; p.WardGrantsTierPlusOne = false; return p; }
        public CombatProfile WithWitchEveryFourth() { var p = Copy(); p.WitchChillsEveryFourth = true; return p; }
        public CombatProfile WithGolem(GolemRule rule) { var p = Copy(); p.Golem = rule; return p; }
    }
}
