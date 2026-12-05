using System;
using System.Collections.Generic;
using System.Linq;

namespace SbgArchipelago.Core
{
    /// <summary>
    /// What the player has unlocked so far, derived purely from the list of items received. Rebuilt from scratch
    /// on every connection, so applying the same item list twice gives the same result. Safe to read from the
    /// game thread while the network thread applies items.
    /// </summary>
    internal sealed class UnlockState
    {
        private const int PUTT_ANGLE = 0;
        private const int FULL_POWER_PERCENT = 100;

        private readonly object sync = new object();
        private readonly HashSet<int> angles = new HashSet<int> { PUTT_ANGLE };
        private readonly HashSet<string> courses = new HashSet<string>();
        private readonly HashSet<string> boxItems = new HashSet<string>();
        private readonly HashSet<string> holeAccessItems = new HashSet<string>();
        private bool hasFreeAim;
        private bool hasDive;
        private bool hasJump;
        private bool hasOvercharge;
        private readonly HashSet<string> boxLocks = new HashSet<string>();
        private int powerCapSteps;
        private int playerSpeedSteps;
        private int windSteps;

        /// <summary>
        /// Records one received item.
        /// </summary>
        /// <returns>What kind of item it was; traps and filler change no state.</returns>
        internal ItemKind Apply(string itemName)
        {
            ItemKind kind = ItemNames.Classify(itemName);
            lock (sync)
            {
                switch (kind)
                {
                    case ItemKind.Angle when ItemNames.TryParseAngle(itemName, out int angle):
                        angles.Add(angle);
                        break;
                    case ItemKind.FreeAim:
                        hasFreeAim = true;
                        break;
                    case ItemKind.PowerCap:
                        powerCapSteps++;
                        break;
                    case ItemKind.Overcharge:
                        hasOvercharge = true;
                        break;
                    case ItemKind.BoxLock:
                        boxLocks.Add(itemName);
                        break;
                    case ItemKind.PlayerSpeed:
                        playerSpeedSteps++;
                        break;
                    case ItemKind.Wind:
                        windSteps++;
                        break;
                    case ItemKind.Dive:
                        hasDive = true;
                        break;
                    case ItemKind.Jump:
                        hasJump = true;
                        break;
                    case ItemKind.Course:
                        courses.Add(ItemNames.CourseFromAccessItem(itemName));
                        break;
                    case ItemKind.HoleAccess:
                        holeAccessItems.Add(itemName);
                        break;
                    case ItemKind.BoxItem:
                        boxItems.Add(ItemNames.BoxItemType(itemName));
                        break;
                }
            }

            return kind;
        }

        /// <summary>
        /// Whether an aim angle may be used. Putting (0) is always allowed, and Free Aim allows every angle.
        /// </summary>
        internal bool IsAngleUnlocked(int angle)
        {
            lock (sync)
            {
                return hasFreeAim || angles.Contains(angle);
            }
        }

        /// <summary>
        /// The angles that are individually unlocked, in ascending order. Free Aim is reported separately.
        /// </summary>
        internal IReadOnlyList<int> UnlockedAngles()
        {
            lock (sync)
            {
                return angles.OrderBy(angle => angle).ToList();
            }
        }

        internal bool HasFreeAim
        {
            get
            {
                lock (sync)
                {
                    return hasFreeAim;
                }
            }
        }

        internal bool HasDive
        {
            get
            {
                lock (sync)
                {
                    return hasDive;
                }
            }
        }

        internal bool HasJump
        {
            get
            {
                lock (sync)
                {
                    return hasJump;
                }
            }
        }

        internal bool IsCourseUnlocked(string course)
        {
            lock (sync)
            {
                return courses.Contains(course);
            }
        }

        /// <summary>
        /// Whether a hole's own access item has been received.
        /// </summary>
        /// <param name="holeAccessItemName">The hole's access item name, from the slot data.</param>
        internal bool IsHoleAccessUnlocked(string holeAccessItemName)
        {
            lock (sync)
            {
                return holeAccessItems.Contains(holeAccessItemName);
            }
        }

        internal bool IsBoxItemUnlocked(string itemType)
        {
            lock (sync)
            {
                return boxItems.Contains(itemType);
            }
        }

        /// <summary>
        /// The current power cap as a percent of full power.
        /// </summary>
        /// <param name="startingCap">The cap before any Progressive Power Cap item.</param>
        internal int PowerCapPercent(int startingCap, int increment)
        {
            lock (sync)
            {
                return Math.Min(FULL_POWER_PERCENT, startingCap + powerCapSteps * increment);
            }
        }

        internal bool HasOvercharge
        {
            get
            {
                lock (sync)
                {
                    return hasOvercharge;
                }
            }
        }

        /// <summary>
        /// Whether an "Item Boxes: ..." item has been received.
        /// </summary>
        internal bool IsBoxLockUnlocked(string itemName)
        {
            lock (sync)
            {
                return boxLocks.Contains(itemName);
            }
        }

        internal int PlayerSpeedSteps
        {
            get
            {
                lock (sync)
                {
                    return playerSpeedSteps;
                }
            }
        }

        internal int WindSteps
        {
            get
            {
                lock (sync)
                {
                    return windSteps;
                }
            }
        }

        /// <summary>
        /// A one-line description for logs and the status command.
        /// </summary>
        internal string Summary(int startingCap, int increment)
        {
            lock (sync)
            {
                string angleText = hasFreeAim ? "free aim" : string.Join(",", angles.OrderBy(angle => angle));
                string courseText = courses.Count == 0 ? "none" : string.Join(",", courses.OrderBy(course => course));
                int cap = Math.Min(FULL_POWER_PERCENT, startingCap + powerCapSteps * increment);
                return $"angles: {angleText}; power cap: {cap}%; courses: {courseText}; holes: {holeAccessItems.Count}; "
                    + $"item box items: {boxItems.Count}";
            }
        }
    }
}
