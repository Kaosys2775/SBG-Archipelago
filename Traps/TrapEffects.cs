using System;

using Mirror;

using SbgArchipelago.Core;

using UnityEngine;

namespace SbgArchipelago.Traps
{
    /// <summary>
    /// What each trap does to the local player. Every method runs on the main thread, on the host, while a hole is
    /// being played, and returns false when the trap could not be applied right now (so it is tried again later).
    /// </summary>
    internal static class TrapEffects
    {
        private const int MINE_COUNT = 10;
        private const float MINE_RING_RADIUS = 4.5f;
        private const float MINE_SPAWN_HEIGHT = 1.5f;

        /// <summary>
        /// Set by the Butterfingers trap; consumed by the next swing (see PatchButterfingers).
        /// </summary>
        internal static bool ButterfingersArmed;

        /// <summary>
        /// Applies one trap.
        /// </summary>
        /// <returns>True when it took effect.</returns>
        internal static bool Apply(TrapKind kind, PlayerGolfer golfer)
        {
            switch (kind)
            {
                case TrapKind.IceBlock: return FreezePlayer(golfer);
                case TrapKind.PenaltyStroke: return AddPenaltyStroke(golfer);
                case TrapKind.BallReset: return ResetBall(golfer);
                case TrapKind.Butterfingers: return ArmButterfingers();
                case TrapKind.MineField: return SpawnMineField(golfer);
                case TrapKind.HighWind: return RaiseWind();
                case TrapKind.Flashbang: return Flash(golfer);
                case TrapKind.WalkingOnly: return StartWalkingOnly();
                case TrapKind.Pickpocket: return TakeEveryItem(golfer);
                case TrapKind.AngleLock: return LockAngle(golfer);
                case TrapKind.InverseControls: return Start(() => TrapState.StartInverseControls(ControlSeconds));
                case TrapKind.InvertedMouse: return Start(() => TrapState.StartInvertedMouse(ControlSeconds));
                case TrapKind.FlippedMeter: return Start(() => TrapState.StartFlippedMeter(ControlSeconds));
                case TrapKind.Mulligan: return GiveBackStroke(golfer);
                case TrapKind.SpeedBoost: return Start(golfer.PlayerInfo.Movement.InformOfPerfectShotAtTeeOff);
                case TrapKind.MagnetShield: return Start(() => golfer.PlayerInfo.LocalPlayerActivateElectromagnetShield(ItemUseId.Invalid));
                case TrapKind.PowerSurge: return Start(() => TrapState.StartPowerSurge(Plugin.Client.Settings.PowerSurgeSeconds));
                case TrapKind.GiantBurger: return Start(() => golfer.PlayerInfo.LocalPlayerActivateJumboBurgerGiantForm(ItemUseId.Invalid));
                default: throw new ArgumentOutOfRangeException(nameof(kind), kind, "No effect is written for this trap.");
            }
        }

        // The same hit a Freeze Bomb gives, with nobody as the shooter. The game freezes the player for its normal
        // Freeze Bomb duration and thaws them again by itself.
        private static bool FreezePlayer(PlayerGolfer golfer)
        {
            Hittable hittable = golfer.PlayerInfo.AsHittable;
            hittable.HitWithItem(
                ItemType.FreezeBomb,
                ItemUseId.Invalid,
                hitLocalPosition: Vector3.zero,
                direction: Vector3.up,
                localOrigin: Vector3.zero,
                distance: 0f,
                itemUser: null,
                isReflected: false,
                isInSpecialState: false,
                canHitWithNoUser: true,
                hitTimestamp: NetworkTime.predictedTime);
            return hittable.FrozenState != FrozenState.None;
        }

        private static bool AddPenaltyStroke(PlayerGolfer golfer)
        {
            CourseManager.AddPenaltyStroke(golfer, suppressPopup: false);
            return true;
        }

        // Puts the ball back where it was last hit from (the tee before the first shot). Unlike the game's own
        // out-of-bounds return, this costs no stroke.
        private static bool ResetBall(PlayerGolfer golfer)
        {
            GolfBall ball = golfer.OwnBall;
            if (ball == null)
            {
                return false;
            }

            Vector3 target = ball.ServerLastStrokePosition;
            ball.AsEntity.InformWillTeleport();
            Rigidbody body = ball.AsEntity.Rigidbody;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.position = target;
            ball.transform.position = target;
            ball.AsEntity.InformTeleported();
            return true;
        }

        private static bool ArmButterfingers()
        {
            ButterfingersArmed = true;
            return true;
        }

        // A ring of mines dropped around the player; each arms itself once it has landed and stopped.
        private static bool SpawnMineField(PlayerGolfer golfer)
        {
            PlayerInventory owner = golfer.PlayerInfo.Inventory;
            if (owner == null)
            {
                return false;
            }

            Vector3 center = golfer.transform.position + Vector3.up * MINE_SPAWN_HEIGHT;
            for (int index = 0; index < MINE_COUNT; index++)
            {
                float angle = index * (2f * Mathf.PI / MINE_COUNT);
                Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * MINE_RING_RADIUS;
                CourseManager.ServerSpawnLandmine(
                    center + offset,
                    Quaternion.identity,
                    Vector3.zero,
                    Vector3.zero,
                    LandmineArmType.Tossed,
                    ItemUseId.Invalid,
                    owner);
            }

            return true;
        }

        // Pushes the wind to its strongest. The game picks a fresh wind speed when the next hole starts, so this
        // only lasts for the hole it was triggered on.
        private static bool RaiseWind()
        {
            if (!SingletonNetworkBehaviour<WindManager>.HasInstance)
            {
                return false;
            }

            SingletonNetworkBehaviour<WindManager>.Instance.NetworkcurrentWindSpeed = WindManager.MaxPossibleWindSpeed;
            return true;
        }

        private static float ControlSeconds => Plugin.Client.Settings.ControlTrapSeconds;

        // For the effects that are a single call: run it, and report that it took effect.
        private static bool Start(Action effect)
        {
            effect();
            return true;
        }

        // One stroke off the hole being played, as if the last shot had not counted. Not possible before a first stroke.
        private static bool GiveBackStroke(PlayerGolfer golfer)
        {
            CourseManager manager = SingletonNetworkBehaviour<CourseManager>.Instance;
            if (!manager.TryGetPlayerStateIndex(golfer.connectionToClient, out int index))
            {
                return false;
            }

            CourseManager.PlayerState state = manager.playerStates[index];
            if (state.matchStrokes <= 0)
            {
                return false;
            }

            state.matchStrokes--;
            state.courseStrokes--;
            manager.playerStates[index] = state;
            return true;
        }

        // Slowed to a walk (and unable to dive) for the seed's number of seconds, or until the hole ends.
        private static bool StartWalkingOnly()
        {
            TrapState.StartWalkingOnly(Plugin.Client.Settings.WalkingOnlyTrapSeconds);
            return true;
        }

        // Every item the player is carrying is removed, the same way a used-up item is.
        private static bool TakeEveryItem(PlayerGolfer golfer)
        {
            PlayerInventory inventory = golfer.PlayerInfo.Inventory;
            if (inventory == null)
            {
                return false;
            }

            for (int slot = 0; slot < inventory.slots.Count; slot++)
            {
                if (inventory.slots[slot].itemType != ItemType.None)
                {
                    inventory.RemoveItemAt(slot, false, false);
                }
            }

            return true;
        }

        // The aim is held on one angle the player has unlocked for the seed's number of seconds, or until the hole ends.
        private static bool LockAngle(PlayerGolfer golfer)
        {
            UnlockState unlocks = Plugin.Client.Unlocks;
            float angle = TrapState.StartAngleLock(Plugin.Client.Settings.AngleLockTrapSeconds, unlocks.UnlockedAngles(), unlocks.HasFreeAim);
            golfer.SetPitch(angle);
            return true;
        }

        // The same effect as being hit by someone's flash camera, at point-blank range.
        private static bool Flash(PlayerGolfer golfer)
        {
            golfer.PlayerInfo.UserCode_RpcInformOfFlashCameraHit__Single(0f);
            return true;
        }
    }
}
