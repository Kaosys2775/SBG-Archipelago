namespace SbgArchipelago.Core
{
    // These enums mirror YAML options in the apworld. The numbers must match the apworld's option values.

    /// <summary>The unlock_mode option: what one access item unlocks.</summary>
    internal enum UnlockMode
    {
        /// <summary>Every hole has its own access item.</summary>
        IndividualHoles = 0,

        /// <summary>One item per course unlocks all of that course's holes.</summary>
        WholeCourses = 1,
    }

    /// <summary>The item_box_mode option.</summary>
    internal enum ItemBoxMode
    {
        /// <summary>Item boxes roll from the normal pool.</summary>
        Vanilla = 0,

        /// <summary>Item boxes only give item types the player has received.</summary>
        UnlockedOnly = 1,
    }

    /// <summary>
    /// The bonus_checks option: the highest score tier that has a bonus check. Each value is also the number of tiers
    /// included (par is tier 0, condor tier 4).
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

    /// <summary>The wind_mode and player_speed_mode options: how a lobby rule is handled.</summary>
    internal enum RuleMode
    {
        /// <summary>Starts at the base value and each item unlocks more.</summary>
        Progressive = 0,

        /// <summary>Stays at the base value for the whole seed.</summary>
        Locked = 1,

        /// <summary>The lobby decides; the seed does not touch it.</summary>
        Free = 2,
    }

    /// <summary>The box_lock_mode option.</summary>
    internal enum BoxLockMode
    {
        /// <summary>Boxes always work.</summary>
        Off = 0,

        /// <summary>Each hole's boxes need that hole's item.</summary>
        PerHole = 1,

        /// <summary>Each course's boxes need that course's item.</summary>
        PerCourse = 2,
    }

    /// <summary>The par_time option.</summary>
    internal enum ParTimeMode
    {
        /// <summary>The rule is forced off, so there is no time pressure.</summary>
        Off = 0,

        /// <summary>The Par Time Per Hole rule is forced on.</summary>
        On = 1,

        /// <summary>The lobby decides.</summary>
        Free = 2,
    }

    /// <summary>The jump_unlock option.</summary>
    internal enum JumpMode
    {
        FromStart = 0,
        AsItem = 1,
    }

    /// <summary>The dive_unlock option.</summary>
    internal enum DiveMode
    {
        FromStart = 0,
        AsItem = 1,
    }
}
