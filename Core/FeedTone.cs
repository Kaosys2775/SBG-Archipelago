namespace SbgArchipelago.Core
{
    /// <summary>
    /// What a feed message is about, which decides its colour on screen.
    /// </summary>
    internal enum FeedTone
    {
        /// <summary>Plain information and warnings.</summary>
        Info,

        /// <summary>A hole or whole course was unlocked.</summary>
        Hole,

        /// <summary>An aim angle, power cap or item box unlock.</summary>
        Item,

        /// <summary>A trap, or a DeathLink.</summary>
        Trap,

        /// <summary>One of your finds went to another player.</summary>
        Sent,

        /// <summary>Progress towards, or completion of, the goal.</summary>
        Goal,

        /// <summary>A helpful effect from a buff item.</summary>
        Buff,

        /// <summary>A hint about where an item is.</summary>
        Hint,
    }
}
