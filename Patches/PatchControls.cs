using HarmonyLib;

using SbgArchipelago.Ap;
using SbgArchipelago.Traps;
using SbgArchipelago.Ui;

using UnityEngine;

namespace SbgArchipelago.Patches
{
    /// <summary>
    /// Jumping is an ability the seed can make the player earn.
    /// </summary>
    [HarmonyPatch(typeof(PlayerMovement), nameof(PlayerMovement.TryTriggerJump))]
    internal static class PatchJump
    {
        private static bool Prefix(PlayerMovement __instance, bool fromItemUse, ref bool __result)
        {
            // Jumps an item makes you do are not the player jumping.
            if (fromItemUse || !UnlockGate.IsActive || !__instance.isLocalPlayer || UnlockGate.IsJumpAllowed)
            {
                return true;
            }

            ApOverlay.ShowOnce("jump-locked", "Jumping is locked: find the Jump item.");
            __result = false;
            return false;
        }
    }

    /// <summary>
    /// The Inverse Controls trap swaps forward with back and left with right. It works on the movement the game has
    /// already worked out from whatever keys, stick or bindings the player uses, so it does not matter what they are.
    /// The game smooths the movement from last frame's value, so the swap is undone before each update and applied again
    /// after it; otherwise the smoothing would be fed its own inverted output.
    /// </summary>
    [HarmonyPatch(typeof(PlayerInput), "Update")]
    internal static class PatchInverseMovement
    {
        private static bool isSwapped;

        private static void Prefix(PlayerInput __instance)
        {
            if (isSwapped && __instance.isLocalPlayer)
            {
                Negate(__instance.playerInfo.Movement);
                isSwapped = false;
            }
        }

        private static void Postfix(PlayerInput __instance)
        {
            if (TrapState.IsInverseControls && __instance.isLocalPlayer && !isSwapped)
            {
                Negate(__instance.playerInfo.Movement);
                isSwapped = true;
            }
        }

        private static void Negate(PlayerMovement movement)
        {
            movement.moveVector2d = -movement.moveVector2d;
            movement.rawMoveVector2d = -movement.rawMoveVector2d;
        }
    }

    /// <summary>
    /// Under the Inverse Controls trap the walk key jumps and the jump key (see TrapState) walks.
    /// </summary>
    [HarmonyPatch(typeof(PlayerInput), "StartWalk")]
    internal static class PatchSwapWalkPressed
    {
        private static bool Prefix(PlayerInput __instance)
        {
            if (!TrapState.IsInverseControls || !__instance.isLocalPlayer)
            {
                return true;
            }

            __instance.playerInfo.Movement.TryTriggerJump(fromItemUse: false);
            return false;
        }
    }

    [HarmonyPatch(typeof(PlayerInput), "EndWalk")]
    internal static class PatchSwapWalkReleased
    {
        private static bool Prefix(PlayerInput __instance)
        {
            return !(TrapState.IsInverseControls && __instance.isLocalPlayer);
        }
    }

    [HarmonyPatch(typeof(PlayerInput), "Jump")]
    internal static class PatchSwapJumpPressed
    {
        private static bool Prefix(PlayerInput __instance, ref bool __result)
        {
            if (!TrapState.IsInverseControls || !__instance.isLocalPlayer)
            {
                return true;
            }

            __result = false;
            return false;
        }
    }

    /// <summary>
    /// The Inverted Mouse trap turns the camera (and so the aim, which follows it) the opposite way to the mouse.
    /// </summary>
    [HarmonyPatch(typeof(OrbitCameraModule), nameof(OrbitCameraModule.Rotate))]
    internal static class PatchInvertOrbitCamera
    {
        private static void Prefix(ref Vector2 axis)
        {
            if (TrapState.IsInvertedMouse)
            {
                axis = -axis;
            }
        }
    }

    [HarmonyPatch(typeof(FirstPersonCameraModule), nameof(FirstPersonCameraModule.Rotate))]
    internal static class PatchInvertFirstPersonCamera
    {
        private static void Prefix(ref Vector2 axis)
        {
            if (TrapState.IsInvertedMouse)
            {
                axis = -axis;
            }
        }
    }
}
