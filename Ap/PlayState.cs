using Mirror;

namespace SbgArchipelago.Ap
{
    /// <summary>
    /// Questions about what the local player is doing right now.
    /// </summary>
    internal static class PlayState
    {
        /// <summary>
        /// True while a hole is being played: under way, or counting down to its end (which is where the game goes
        /// straight away when Par Time Per Hole is on). False in the driving range and between holes.
        /// </summary>
        internal static bool IsHoleUnderWay =>
            !SingletonBehaviour<DrivingRangeManager>.HasInstance
            && (CourseManager.MatchState == MatchState.Ongoing || CourseManager.MatchState == MatchState.CountingDownToEnd);

        /// <summary>
        /// True when nobody but one player is taking part in the current hole, as when playing alone.
        /// </summary>
        internal static bool IsOnlyPlayerInMatch
        {
            get
            {
                int players = 0;
                foreach (PlayerGolfer participant in CourseManager.MatchParticipants)
                {
                    if (participant != null && !participant.PlayerInfo.AsSpectator.IsSpectating)
                    {
                        players++;
                    }
                }

                return players <= 1;
            }
        }

        /// <summary>
        /// The local player's golfer, but only while they are actually playing a hole: on the host, in a real hole
        /// (not the driving range) that is under way, not yet holed out, and not respawning.
        /// </summary>
        /// <returns>The golfer, or null at any other time.</returns>
        internal static PlayerGolfer GetLocalGolferInPlay()
        {
            PlayerGolfer golfer = GameManager.LocalPlayerAsGolfer;
            if (!NetworkServer.active || golfer == null)
            {
                return null;
            }

            bool holeUnderWay = IsHoleUnderWay;
            bool playerIsActive = golfer.MatchResolution == PlayerMatchResolution.None && !golfer.PlayerInfo.Movement.IsRespawningOrDrowning;
            return holeUnderWay && playerIsActive ? golfer : null;
        }
    }
}
