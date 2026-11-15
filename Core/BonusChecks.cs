namespace SbgArchipelago.Core
{
    /// <summary>
    /// The bonus_checks YAML option: the highest score tier that has a bonus check. Values match the apworld's
    /// option values, and each value is also the number of tiers included (par is tier 0, condor tier 4).
    /// </summary>
    internal enum BonusChecks
    {
        None = 0,
        Par = 1,
        Birdie = 2,
        Eagle = 3,
        Albatross = 4,
        Condor = 5,
    }
}
