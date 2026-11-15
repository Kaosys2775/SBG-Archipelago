using System.Collections.Generic;

using SbgArchipelago.Ap;

using UnityEngine;

namespace SbgArchipelago.Traps
{
    /// <summary>
    /// The effects that last for a while rather than happen once: the Walking Only, Angle Lock, Inverse Controls,
    /// Inverted Mouse and Flipped Meter traps, and the Power Surge buff. Each ends after the seed's number of seconds
    /// and also when the hole does. Main thread only.
    /// </summary>
    internal static class TrapState
    {
        private const float FREE_AIM_LOCK_STEP = 5f;
        private const float MAX_AIM_ANGLE = 60f;

        private static float walkingOnlyUntil;
        private static float angleLockUntil;
        private static float lockedAngle;
        private static float inverseControlsUntil;
        private static float invertedMouseUntil;
        private static float flippedMeterUntil;
        private static float powerSurgeUntil;

        /// <summary>True while the Walking Only trap is in effect.</summary>
        internal static bool IsWalkingOnly => Time.unscaledTime < walkingOnlyUntil;

        /// <summary>True while the Angle Lock trap is in effect.</summary>
        internal static bool IsAngleLocked => Time.unscaledTime < angleLockUntil;

        /// <summary>The angle the Angle Lock trap holds the aim at.</summary>
        internal static float LockedAngle => lockedAngle;

        /// <summary>True while movement keys and the jump and walk keys are swapped.</summary>
        internal static bool IsInverseControls => Time.unscaledTime < inverseControlsUntil;

        /// <summary>True while the mouse moves the camera and aim the opposite way.</summary>
        internal static bool IsInvertedMouse => Time.unscaledTime < invertedMouseUntil;

        /// <summary>True while the swing power bar is shown upside down.</summary>
        internal static bool IsFlippedMeter => Time.unscaledTime < flippedMeterUntil;

        /// <summary>True while the Power Surge buff doubles the player's shots.</summary>
        internal static bool IsPowerSurge => Time.unscaledTime < powerSurgeUntil;

        internal static void StartWalkingOnly(float seconds) => walkingOnlyUntil = Time.unscaledTime + seconds;

        internal static void StartInverseControls(float seconds) => inverseControlsUntil = Time.unscaledTime + seconds;

        internal static void StartInvertedMouse(float seconds) => invertedMouseUntil = Time.unscaledTime + seconds;

        internal static void StartFlippedMeter(float seconds) => flippedMeterUntil = Time.unscaledTime + seconds;

        internal static void StartPowerSurge(float seconds) => powerSurgeUntil = Time.unscaledTime + seconds;

        /// <summary>
        /// Locks the aim to one angle the player could normally use.
        /// </summary>
        /// <param name="seconds">How long it lasts.</param>
        /// <param name="usableAngles">Angles the player has unlocked; with none, putting (0) is used.</param>
        /// <param name="hasFreeAim">True when every angle is unlocked, so any 5 degree step may be chosen.</param>
        /// <returns>The angle chosen.</returns>
        internal static float StartAngleLock(float seconds, IReadOnlyList<int> usableAngles, bool hasFreeAim)
        {
            lockedAngle = hasFreeAim
                ? Random.Range(0, (int)(MAX_AIM_ANGLE / FREE_AIM_LOCK_STEP) + 1) * FREE_AIM_LOCK_STEP
                : usableAngles.Count == 0 ? 0f : usableAngles[Random.Range(0, usableAngles.Count)];
            angleLockUntil = Time.unscaledTime + seconds;
            return lockedAngle;
        }

        /// <summary>
        /// Runs every frame: ends everything when the hole is over, and keeps the effects that need it going.
        /// </summary>
        internal static void Tick()
        {
            bool anyActive = IsWalkingOnly || IsAngleLocked || IsInverseControls || IsInvertedMouse || IsFlippedMeter || IsPowerSurge;
            if (anyActive && !PlayState.IsHoleUnderWay)
            {
                EndAll();
            }

            ApplyMeterFlip();
            if (IsInverseControls)
            {
                // Jump and walk swap places: the walk key held down is whatever the jump key is doing.
                SetWalkHeld(InverseControlsInput.IsJumpKeyHeld());
            }
            else if (IsWalkingOnly)
            {
                // Holding the walk key is the game's own way to slow the player; setting it each frame keeps it held.
                SetWalkHeld(true);
            }
        }

        private static void EndAll()
        {
            walkingOnlyUntil = 0f;
            angleLockUntil = 0f;
            inverseControlsUntil = 0f;
            invertedMouseUntil = 0f;
            flippedMeterUntil = 0f;
            powerSurgeUntil = 0f;
        }

        private static void SetWalkHeld(bool held)
        {
            PlayerInfo localPlayer = GameManager.LocalPlayerInfo;
            if (localPlayer != null && localPlayer.Input != null)
            {
                localPlayer.Input.IsHoldingWalk = held || IsWalkingOnly;
            }
        }

        // Turns the power bar upside down by flipping its scale, and back again when the trap is over.
        private static void ApplyMeterFlip()
        {
            if (!SingletonBehaviour<SwingPowerBarUi>.HasInstance)
            {
                return;
            }

            Transform bar = SingletonBehaviour<SwingPowerBarUi>.Instance.transform;
            Vector3 scale = bar.localScale;
            float wantedY = Mathf.Abs(scale.y) * (IsFlippedMeter ? -1f : 1f);
            if (!Mathf.Approximately(scale.y, wantedY))
            {
                bar.localScale = new Vector3(scale.x, wantedY, scale.z);
            }
        }
    }
}
