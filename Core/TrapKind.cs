namespace SbgArchipelago.Core
{
    /// <summary>
    /// The traps an Archipelago item can trigger.
    /// </summary>
    internal enum TrapKind
    {
        IceBlock,
        PenaltyStroke,
        BallReset,
        Butterfingers,
        MineField,
        HighWind,
        Flashbang,
        WalkingOnly,
        Pickpocket,
        AngleLock,
        InverseControls,
        InvertedMouse,
        FlippedMeter,

        // Buffs: helpful effects that use the same queue and rules as traps.
        Mulligan,
        SpeedBoost,
        MagnetShield,
        PowerSurge,
        GiantBurger,
    }

    /// <summary>
    /// Maps trap item names (as the apworld defines them) to trap kinds.
    /// </summary>
    internal static class TrapKinds
    {
        /// <summary>
        /// Looks up the trap an item name stands for.
        /// </summary>
        /// <param name="itemName">The item name from the server.</param>
        /// <param name="kind">The trap, when the name is a known trap.</param>
        /// <returns>False for a name this mod has no trap for.</returns>
        internal static bool TryFromItemName(string itemName, out TrapKind kind)
        {
            switch (itemName)
            {
                case "Ice Block Trap":
                    kind = TrapKind.IceBlock;
                    return true;
                case "Penalty Stroke Trap":
                    kind = TrapKind.PenaltyStroke;
                    return true;
                case "Ball Reset Trap":
                    kind = TrapKind.BallReset;
                    return true;
                case "Butterfingers Trap":
                    kind = TrapKind.Butterfingers;
                    return true;
                case "Mine Field Trap":
                    kind = TrapKind.MineField;
                    return true;
                case "High Wind Trap":
                    kind = TrapKind.HighWind;
                    return true;
                case "Flashbang Trap":
                    kind = TrapKind.Flashbang;
                    return true;
                case "Walking Only Trap":
                    kind = TrapKind.WalkingOnly;
                    return true;
                case "Pickpocket Trap":
                    kind = TrapKind.Pickpocket;
                    return true;
                case "Angle Lock Trap":
                    kind = TrapKind.AngleLock;
                    return true;
                case "Inverse Controls Trap":
                    kind = TrapKind.InverseControls;
                    return true;
                case "Inverted Mouse Trap":
                    kind = TrapKind.InvertedMouse;
                    return true;
                case "Flipped Meter Trap":
                    kind = TrapKind.FlippedMeter;
                    return true;
                case "Mulligan":
                    kind = TrapKind.Mulligan;
                    return true;
                case "Speed Boost":
                    kind = TrapKind.SpeedBoost;
                    return true;
                case "Magnet Shield":
                    kind = TrapKind.MagnetShield;
                    return true;
                case "Power Surge":
                    kind = TrapKind.PowerSurge;
                    return true;
                case "Giant Burger":
                    kind = TrapKind.GiantBurger;
                    return true;
                default:
                    kind = default;
                    return false;
            }
        }

        /// <summary>
        /// Whether the effect helps the player rather than hurts them.
        /// </summary>
        internal static bool IsBuff(TrapKind kind)
        {
            return kind >= TrapKind.Mulligan;
        }

        /// <summary>
        /// A short readable name for messages.
        /// </summary>
        internal static string DisplayName(TrapKind kind)
        {
            switch (kind)
            {
                case TrapKind.IceBlock: return "Ice Block";
                case TrapKind.PenaltyStroke: return "Penalty Stroke";
                case TrapKind.BallReset: return "Ball Reset";
                case TrapKind.Butterfingers: return "Butterfingers";
                case TrapKind.MineField: return "Mine Field";
                case TrapKind.HighWind: return "High Wind";
                case TrapKind.Flashbang: return "Flashbang";
                case TrapKind.WalkingOnly: return "Walking Only";
                case TrapKind.Pickpocket: return "Pickpocket";
                case TrapKind.AngleLock: return "Angle Lock";
                case TrapKind.InverseControls: return "Inverse Controls";
                case TrapKind.InvertedMouse: return "Inverted Mouse";
                case TrapKind.FlippedMeter: return "Flipped Meter";
                case TrapKind.Mulligan: return "Mulligan";
                case TrapKind.SpeedBoost: return "Speed Boost";
                case TrapKind.MagnetShield: return "Magnet Shield";
                case TrapKind.PowerSurge: return "Power Surge";
                case TrapKind.GiantBurger: return "Giant Burger";
                default: return kind.ToString();
            }
        }
    }
}
