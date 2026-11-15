namespace SbgArchipelago.Core
{
    /// <summary>
    /// The item_box_mode YAML option. Values match the apworld's option values.
    /// </summary>
    internal enum ItemBoxMode
    {
        /// <summary>Item boxes roll from the normal pool.</summary>
        Vanilla = 0,

        /// <summary>Item boxes only give item types the player has received.</summary>
        UnlockedOnly = 1,
    }
}
