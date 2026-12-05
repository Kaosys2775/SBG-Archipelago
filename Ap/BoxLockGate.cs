using HarmonyLib;

using SbgArchipelago.Core;
using SbgArchipelago.Ui;

using UnityEngine;

namespace SbgArchipelago.Ap
{
    /// <summary>
    /// Whether the item boxes on the hole being played can be picked up. With box locks on, the boxes of a hole (or
    /// course) work only once the seed's "Item Boxes" item for it has been found. The driving range and the lobby are never
    /// locked, so a player can always practise with what they have.
    /// </summary>
    internal static class BoxLockGate
    {
        private const float MESSAGE_SECONDS = 4f;

        /// <summary>
        /// The item that would unlock the boxes on the current hole, or null when they are not locked now.
        /// </summary>
        internal static string LockingItemHere()
        {
            if (!UnlockGate.IsActive || !PlayState.IsHoleUnderWay)
            {
                return null;
            }

            SlotSettings settings = Plugin.Client.Settings;
            int hole = CourseManager.CurrentHoleGlobalIndex;
            bool hasItem = settings.BoxLockMode != BoxLockMode.Off && hole >= 0 && hole < settings.HoleBoxItems.Count;
            if (!hasItem)
            {
                return null;
            }

            string item = settings.HoleBoxItems[hole];
            bool isLocked = !string.IsNullOrEmpty(item) && !Plugin.Client.Unlocks.IsBoxLockUnlocked(item);
            return isLocked ? item : null;
        }

        internal static void ExplainLock(string item)
        {
            ApOverlay.Show($"Item boxes here are locked. Find \"{item}\" to use them.", FeedTone.Info, MESSAGE_SECONDS);
        }
    }

    /// <summary>
    /// A box is picked up by standing in its trigger. While the hole's boxes are locked the player (or golf cart) is never
    /// counted as being in range, so the box is not used up and works as soon as it is unlocked and the player steps back in.
    /// </summary>
    [HarmonyPatch(typeof(ItemSpawner), "OnTriggerEnter")]
    internal static class PatchItemBoxLock
    {
        // Parameter names must match the game's method so Harmony can bind them.
        private static bool Prefix(Collider other)
        {
            string lockedBy = BoxLockGate.LockingItemHere();
            if (lockedBy == null)
            {
                return true;
            }

            BoxLockGate.ExplainLock(lockedBy);
            return false;
        }
    }
}
