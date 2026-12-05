using System.Globalization;

namespace SbgArchipelago.Core
{
    /// <summary>
    /// What an Archipelago item does in game.
    /// </summary>
    internal enum ItemKind
    {
        Unknown,
        Angle,
        FreeAim,
        PowerCap,
        Course,
        HoleAccess,
        BoxItem,
        Filler,
        Trap,
        Dive,
        Jump,
        Buff,
        PlayerSpeed,
        Wind,
        Overcharge,
        BoxLock,
    }

    /// <summary>
    /// Item names as the apworld defines them (apworld/sbg/items.py and constants.py). Keep in sync.
    /// </summary>
    internal static class ItemNames
    {
        internal const string FREE_AIM = "Free Aim";
        internal const string POWER_CAP = "Progressive Power Cap";
        internal const string DIVE = "Dive";
        internal const string JUMP = "Jump";
        internal const string PLAYER_SPEED = "Progressive Player Speed";
        internal const string WIND = "Progressive Wind";
        internal const string OVERCHARGE = "Overcharge Control";

        // The helpful one-off effects; the apworld hands them out in place of some filler.
        private static readonly string[] BuffNames = { "Mulligan", "Speed Boost", "Magnet Shield", "Power Surge", "Giant Burger" };
        internal const string FILLER = "Item Box Pickup";

        private const string BOX_LOCK_PREFIX = "Item Boxes: ";
        private const string CONSUMABLE_PREFIX = "Consumable: ";
        private const string ANGLE_PREFIX = "Angle ";
        private const string BOX_PREFIX = "Item Box: ";
        private const string HOLE_PREFIX = "Hole Access: ";
        private const string COURSE_SUFFIX = " Access";
        private const string TRAP_SUFFIX = " Trap";

        /// <summary>
        /// Works out what kind of item a name is.
        /// </summary>
        /// <returns>The kind, or Unknown for a name this mod does not recognise.</returns>
        internal static ItemKind Classify(string itemName)
        {
            if (string.IsNullOrEmpty(itemName))
            {
                return ItemKind.Unknown;
            }

            if (itemName == FREE_AIM)
            {
                return ItemKind.FreeAim;
            }

            if (itemName == POWER_CAP)
            {
                return ItemKind.PowerCap;
            }

            if (itemName == DIVE)
            {
                return ItemKind.Dive;
            }

            if (itemName == JUMP)
            {
                return ItemKind.Jump;
            }

            if (itemName == PLAYER_SPEED)
            {
                return ItemKind.PlayerSpeed;
            }

            if (itemName == WIND)
            {
                return ItemKind.Wind;
            }

            if (itemName == OVERCHARGE)
            {
                return ItemKind.Overcharge;
            }

            if (itemName.StartsWith(CONSUMABLE_PREFIX))
            {
                return ItemKind.Filler;
            }

            if (itemName.StartsWith(BOX_LOCK_PREFIX))
            {
                return ItemKind.BoxLock;
            }

            if (System.Array.IndexOf(BuffNames, itemName) >= 0)
            {
                return ItemKind.Buff;
            }

            if (itemName == FILLER)
            {
                return ItemKind.Filler;
            }

            // Checked before the suffix rules below: a hole's own name could end in " Trap" or " Access".
            if (itemName.StartsWith(HOLE_PREFIX))
            {
                return ItemKind.HoleAccess;
            }

            if (itemName.StartsWith(BOX_PREFIX))
            {
                return ItemKind.BoxItem;
            }

            if (itemName.StartsWith(ANGLE_PREFIX) && TryParseAngle(itemName, out _))
            {
                return ItemKind.Angle;
            }

            if (itemName.EndsWith(TRAP_SUFFIX))
            {
                return ItemKind.Trap;
            }

            return itemName.EndsWith(COURSE_SUFFIX) ? ItemKind.Course : ItemKind.Unknown;
        }

        /// <summary>
        /// Reads the angle out of an "Angle N" item name.
        /// </summary>
        internal static bool TryParseAngle(string itemName, out int angle)
        {
            angle = 0;
            return itemName != null
                && itemName.StartsWith(ANGLE_PREFIX)
                && int.TryParse(itemName.Substring(ANGLE_PREFIX.Length), NumberStyles.None, CultureInfo.InvariantCulture, out angle);
        }

        /// <summary>
        /// The course name out of a "{Course} Access" item name.
        /// </summary>
        internal static string CourseFromAccessItem(string itemName)
        {
            return itemName.Substring(0, itemName.Length - COURSE_SUFFIX.Length);
        }

        /// <summary>
        /// The readable hole label (such as "Coast 3 - Cove") out of a "Hole Access: ..." item name.
        /// </summary>
        internal static string HoleFromAccessItem(string itemName)
        {
            return itemName.Substring(HOLE_PREFIX.Length);
        }

        /// <summary>
        /// The item type a consumable gives, such as "Coffee" from "Consumable: Coffee"; null for any other item.
        /// </summary>
        internal static string ConsumableType(string itemName)
        {
            return itemName != null && itemName.StartsWith(CONSUMABLE_PREFIX) ? itemName.Substring(CONSUMABLE_PREFIX.Length) : null;
        }

        /// <summary>
        /// What an "Item Boxes: ..." lock item unlocks, such as "Coast 3 - Cove" or "Coast".
        /// </summary>
        internal static string BoxLockTarget(string itemName)
        {
            return itemName.Substring(BOX_LOCK_PREFIX.Length);
        }

        /// <summary>
        /// The game item type out of an "Item Box: {Type}" item name.
        /// </summary>
        internal static string BoxItemType(string itemName)
        {
            return itemName.Substring(BOX_PREFIX.Length);
        }
    }
}
