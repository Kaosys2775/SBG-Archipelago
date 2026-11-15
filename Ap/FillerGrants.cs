using Mirror;

using SbgArchipelago.Core;
using SbgArchipelago.Ui;

using UnityEngine;

namespace SbgArchipelago.Ap
{
    /// <summary>
    /// Handles the "Item Box Pickup" filler item: puts a random item the player may use straight into their
    /// inventory. If the inventory is full or no hole is being played, the grant waits until it can happen.
    /// A grant waiting when the game closes is not kept; it is only filler.
    /// </summary>
    internal static class FillerGrants
    {
        private const float RETRY_SECONDS = 0.5f;

        private static int pendingGrants;
        private static float nextAttemptTime;

        /// <summary>
        /// Adds one grant to the queue. Main thread only.
        /// </summary>
        internal static void Enqueue()
        {
            pendingGrants++;
            nextAttemptTime = 0f;
        }

        /// <summary>
        /// Tries to hand out waiting grants. Call every frame from the main thread; it rate limits itself.
        /// </summary>
        internal static void Tick()
        {
            if (pendingGrants == 0 || Time.unscaledTime < nextAttemptTime)
            {
                return;
            }

            nextAttemptTime = Time.unscaledTime + RETRY_SECONDS;
            if (!TryGetInventoryReadyForItem(out PlayerInventory inventory))
            {
                return;
            }

            // The same roll an item box makes, so the item pickup follows the same odds (and the unlocked-only filter).
            ItemType itemType = SingletonNetworkBehaviour<MatchSetupRules>.Instance.itemSpawnerSettings.GetRandomItemFor(GameManager.LocalPlayerInfo);
            if (itemType == ItemBoxGate.NOTHING)
            {
                // No item box item is unlocked yet, so the pickup has nothing to give. It is used up, like a box would be.
                pendingGrants--;
                ApOverlay.Show("Item Box Pickup: you have no item box items unlocked yet, so it gave nothing.", FeedTone.Item);
                return;
            }

            if (!GameManager.AllItems.TryGetItemData(itemType, out ItemData itemData) || !inventory.ServerTryAddItem(itemType, itemData.MaxUses))
            {
                Plugin.Log.LogWarning($"[SBG-AP] Could not add {itemType} to the inventory; will try again.");
                return;
            }

            pendingGrants--;
            ApOverlay.Show($"Item Box Pickup: you got {itemData.LocalizedName.GetLocalizedString()}.", FeedTone.Item);
            Plugin.Log.LogInfo($"[SBG-AP] Filler granted {itemType}. {pendingGrants} more waiting.");
        }

        // Only while a hole (or the driving range) is being played, on the host, with a free inventory slot.
        private static bool TryGetInventoryReadyForItem(out PlayerInventory inventory)
        {
            inventory = null;
            PlayerInfo localPlayer = GameManager.LocalPlayerInfo;
            if (!NetworkServer.active || localPlayer == null || localPlayer.Inventory == null)
            {
                return false;
            }

            bool isPlaying = SingletonBehaviour<DrivingRangeManager>.HasInstance || PlayState.IsHoleUnderWay;
            if (!isPlaying || !localPlayer.Inventory.HasSpaceForItem(out _))
            {
                return false;
            }

            inventory = localPlayer.Inventory;
            return true;
        }
    }
}
