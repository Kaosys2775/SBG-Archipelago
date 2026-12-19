using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace SbgArchipelago.Core
{
    /// <summary>
    /// What the seed offers for hints, taken from the slot data.
    /// </summary>
    internal sealed class HintContext
    {
        internal HintContext(
            IReadOnlyList<string> holeAccessItems, IReadOnlyList<string> courses, bool unlocksWholeCourses, IReadOnlyList<string> holeBoxItems = null)
        {
            HoleBoxItems = holeBoxItems ?? new List<string>();
            HoleAccessItems = holeAccessItems ?? new List<string>();
            Courses = courses ?? new List<string>();
            UnlocksWholeCourses = unlocksWholeCourses;
        }

        /// <summary>Every hole's access item name, such as "Hole Access: Coast 3 - Cove".</summary>
        internal IReadOnlyList<string> HoleAccessItems { get; }

        /// <summary>The item that unlocks the item boxes on each hole (same order as the access items); empty strings when not locked.</summary>
        internal IReadOnlyList<string> HoleBoxItems { get; }

        /// <summary>The courses in the seed, such as "Coast".</summary>
        internal IReadOnlyList<string> Courses { get; }

        /// <summary>True when one item unlocks a whole course instead of one hole.</summary>
        internal bool UnlocksWholeCourses { get; }
    }

    /// <summary>
    /// The outcome of turning typed words into an item name.
    /// </summary>
    internal readonly struct HintResolution
    {
        private HintResolution(string itemName, IReadOnlyList<string> choices)
        {
            ItemName = itemName;
            Choices = choices;
        }

        /// <summary>The exact Archipelago item name, when exactly one item matched.</summary>
        internal string ItemName { get; }

        /// <summary>Several items matched: the first few, for the player to pick from.</summary>
        internal IReadOnlyList<string> Choices { get; }

        internal bool IsResolved => ItemName != null;

        internal bool IsAmbiguous => ItemName == null && Choices != null && Choices.Count > 1;

        internal static HintResolution Found(string itemName) => new HintResolution(itemName, null);

        internal static HintResolution Several(IReadOnlyList<string> choices) => new HintResolution(null, choices);

        internal static HintResolution Nothing => new HintResolution(null, null);
    }

    /// <summary>
    /// Turns what a player types after "!hint" into the exact item name Archipelago needs, so they do not have to know
    /// that a hole is called "Hole Access: Coast 3 - Cove".
    /// </summary>
    internal static class HintResolver
    {
        private const int MAX_CHOICES = 5;
        private const int MIN_ANGLE = 5;
        private const int MAX_ANGLE = 60;
        private const int ANGLE_STEP = 5;
        private const string HOLE_PREFIX = "Hole Access: ";
        private const string BOX_PREFIX = "Item Box: ";
        private const string COURSE_SUFFIX = " Access";

        // The game's item box types, as the apworld names them.
        internal static readonly string[] BoxItemTypes =
        {
            "Coffee", "DuelingPistol", "ElephantGun", "Airhorn", "SpringBoots", "GolfCart", "RocketLauncher", "Landmine",
            "Electromagnet", "OrbitalLaser", "RocketDriver", "FreezeBomb", "SmokeBomb", "FlashCamera", "Thunderstorm", "Railgun",
            "JumboBurger", "Fireball", "Switcheroo", "Wall",
        };

        // Words players use for things whose item name looks different.
        private static readonly Dictionary<string, string> BoxAliases = new Dictionary<string, string>
        {
            ["magnet"] = "Electromagnet",
            ["camera"] = "FlashCamera",
            ["flash"] = "FlashCamera",
            ["flashbang"] = "FlashCamera",
            ["burger"] = "JumboBurger",
            ["pistol"] = "DuelingPistol",
            ["cart"] = "GolfCart",
            ["laser"] = "OrbitalLaser",
            ["freeze"] = "FreezeBomb",
            ["ice"] = "FreezeBomb",
            ["smoke"] = "SmokeBomb",
            ["boots"] = "SpringBoots",
            ["spring"] = "SpringBoots",
            ["mine"] = "Landmine",
            ["horn"] = "Airhorn",
            ["elephant"] = "ElephantGun",
            ["thunder"] = "Thunderstorm",
            ["storm"] = "Thunderstorm",
            ["coffee"] = "Coffee",
        };

        private static readonly string[] BoxPrefixes = { "item box ", "itembox ", "box ", "item " };

        internal static HintResolution Resolve(string query, HintContext context)
        {
            string text = (query ?? string.Empty).Trim();
            if (text.Length == 0)
            {
                return HintResolution.Nothing;
            }

            string exact = ExactItemName(text, context);
            if (exact != null)
            {
                return HintResolution.Found(exact);
            }

            string keyword = KeywordItem(Normalize(text));
            if (keyword != null)
            {
                return HintResolution.Found(keyword);
            }

            HintResolution boxLock = ResolveBoxLock(text, context);
            if (boxLock.IsResolved || boxLock.IsAmbiguous)
            {
                return boxLock;
            }

            HintResolution box = ResolveBoxItem(text);
            return box.IsResolved || box.IsAmbiguous ? box : ResolveHoleOrCourse(text, context);
        }

        // The full name as written, in any letter case.
        private static string ExactItemName(string text, HintContext context)
        {
            IEnumerable<string> names = context.HoleAccessItems
                .Concat(context.Courses.Select(course => course + COURSE_SUFFIX))
                .Concat(BoxItemTypes.Select(type => BOX_PREFIX + type))
                .Concat(context.HoleBoxItems.Where(item => !string.IsNullOrEmpty(item)));
            return names.FirstOrDefault(name => string.Equals(name, text, StringComparison.OrdinalIgnoreCase));
        }

        // Power, free aim, dive, jump and angles.
        private static string KeywordItem(string normalized)
        {
            switch (normalized)
            {
                case "power":
                case "power cap":
                case "powercap":
                case "progressive power":
                case "progressive power cap":
                    return ItemNames.POWER_CAP;
                case "free aim":
                case "freeaim":
                case "free":
                    return ItemNames.FREE_AIM;
                case "dive":
                    return ItemNames.DIVE;
                case "jump":
                    return ItemNames.JUMP;
                case "overcharge":
                case "sidespin":
                case "overcharge control":
                case "overcharge sidespin":
                    return ItemNames.OVERCHARGE;
                case "speed":
                case "player speed":
                case "playerspeed":
                case "progressive speed":
                case "progressive player speed":
                    return ItemNames.PLAYER_SPEED;
                case "wind":
                case "progressive wind":
                    return ItemNames.WIND;
            }

            return TryReadAngle(normalized, out int angle) ? $"Angle {angle}" : null;
        }

        // "angle 45", "45", "45°" and "45 degrees".
        private static bool TryReadAngle(string normalized, out int angle)
        {
            string digits = normalized.Replace("angle", string.Empty).Replace("degrees", string.Empty).Replace("degree", string.Empty)
                .Replace("°", string.Empty).Trim();
            bool isNumber = int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out angle);
            return isNumber && angle >= MIN_ANGLE && angle <= MAX_ANGLE && angle % ANGLE_STEP == 0;
        }

        private static HintResolution ResolveBoxItem(string text)
        {
            string normalized = Normalize(text);
            string stripped = BoxPrefixes.Where(prefix => normalized.StartsWith(prefix)).Select(prefix => normalized.Substring(prefix.Length)).FirstOrDefault();
            string name = Compact(stripped ?? normalized);
            bool hadPrefix = stripped != null;

            if (BoxAliases.TryGetValue(name, out string aliased))
            {
                return HintResolution.Found(BOX_PREFIX + aliased);
            }

            List<string> matches = BoxItemTypes.Where(type => Compact(type) == name).ToList();
            if (matches.Count == 0)
            {
                // A part of the name, such as "rocket" (a launcher or a driver). Only with the "box" word or a long enough word.
                matches = BoxItemTypes.Where(type => name.Length >= 4 && Compact(type).Contains(name)).ToList();
            }

            if (matches.Count == 1)
            {
                return HintResolution.Found(BOX_PREFIX + matches[0]);
            }

            return matches.Count > 1 && (hadPrefix || matches.Count <= MAX_CHOICES)
                ? HintResolution.Several(matches.Take(MAX_CHOICES).Select(type => BOX_PREFIX + type).ToList())
                : HintResolution.Nothing;
        }

        // "boxes snow 9" or "item boxes cove": the item that unlocks the item boxes on that hole (or course).
        private static HintResolution ResolveBoxLock(string text, HintContext context)
        {
            string normalized = Normalize(text);
            string rest = null;
            foreach (string prefix in new[] { "item boxes ", "boxes ", "box lock ", "box locks " })
            {
                if (normalized.StartsWith(prefix))
                {
                    rest = normalized.Substring(prefix.Length).Trim();
                    break;
                }
            }

            if (rest == null || rest.Length == 0 || context.HoleBoxItems.Count == 0)
            {
                return HintResolution.Nothing;
            }

            HintResolution target = ResolveHoleOrCourse(rest, context);
            if (!target.IsResolved)
            {
                return target;
            }

            int index = BoxLockIndex(target.ItemName, context);
            bool hasLock = index >= 0 && index < context.HoleBoxItems.Count && !string.IsNullOrEmpty(context.HoleBoxItems[index]);
            return hasLock ? HintResolution.Found(context.HoleBoxItems[index]) : HintResolution.Nothing;
        }

        // The position of a hole's access item, or of the first hole of a course for a "Coast Access" item.
        private static int BoxLockIndex(string accessItem, HintContext context)
        {
            for (int index = 0; index < context.HoleAccessItems.Count; index++)
            {
                if (context.HoleAccessItems[index] == accessItem)
                {
                    return index;
                }
            }

            string course = accessItem.EndsWith(COURSE_SUFFIX) ? accessItem.Substring(0, accessItem.Length - COURSE_SUFFIX.Length) : accessItem;
            for (int index = 0; index < context.HoleAccessItems.Count; index++)
            {
                if (HoleLabel(context.HoleAccessItems[index]).StartsWith(course + " "))
                {
                    return index;
                }
            }

            return -1;
        }

        private static HintResolution ResolveHoleOrCourse(string text, HintContext context)
        {
            string normalized = Normalize(text);
            if (normalized.StartsWith("hole "))
            {
                normalized = normalized.Substring("hole ".Length).Trim();
            }

            string course = context.Courses.FirstOrDefault(candidate => Normalize(candidate) == normalized);
            if (course != null && context.UnlocksWholeCourses)
            {
                return HintResolution.Found(course + COURSE_SUFFIX);
            }

            // "coast 3" names one hole exactly; "cove" is part of one hole's name.
            List<string> byNumber = context.HoleAccessItems.Where(item => Normalize(HoleLabel(item).Split('-')[0]) == normalized).ToList();
            List<string> matches = byNumber.Count > 0
                ? byNumber
                : context.HoleAccessItems.Where(item => Compact(HoleLabel(item)).Contains(Compact(normalized))).ToList();

            if (matches.Count == 1)
            {
                return HintResolution.Found(matches[0]);
            }

            return matches.Count > 1 && Compact(normalized).Length > 0
                ? HintResolution.Several(matches.Take(MAX_CHOICES).ToList())
                : HintResolution.Nothing;
        }

        private static string HoleLabel(string holeAccessItem)
        {
            return holeAccessItem.StartsWith(HOLE_PREFIX) ? holeAccessItem.Substring(HOLE_PREFIX.Length) : holeAccessItem;
        }

        // Lower case, single spaces.
        private static string Normalize(string text)
        {
            return string.Join(" ", text.ToLowerInvariant().Split(new[] { ' ', '\t', '_' }, StringSplitOptions.RemoveEmptyEntries));
        }

        // Lower case with only letters and digits, so "Rocket Launcher" equals "RocketLauncher".
        private static string Compact(string text)
        {
            return new string(text.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
        }
    }
}
