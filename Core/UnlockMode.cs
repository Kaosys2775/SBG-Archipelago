namespace SbgArchipelago.Core
{
    /// <summary>
    /// The unlock_mode YAML option: what one access item unlocks. Values match the apworld's option values.
    /// </summary>
    internal enum UnlockMode
    {
        /// <summary>Every hole has its own access item.</summary>
        IndividualHoles = 0,

        /// <summary>One item per course unlocks all of that course's holes.</summary>
        WholeCourses = 1,
    }
}
