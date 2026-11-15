using System.Collections.Generic;

using SbgArchipelago.Core;
using SbgArchipelago.Ui;

namespace SbgArchipelago.Ap
{
    /// <summary>
    /// One player's finished hole, as the game judged it.
    /// </summary>
    internal readonly struct HoleResult
    {
        internal HoleResult(bool isDrivingRange, int holeGlobalIndex, int strokes, int par, bool isSpeedrun, bool isChipIn)
        {
            IsDrivingRange = isDrivingRange;
            HoleGlobalIndex = holeGlobalIndex;
            Strokes = strokes;
            Par = par;
            IsSpeedrun = isSpeedrun;
            IsChipIn = isChipIn;
        }

        /// <summary>True when the ball was holed in the driving range.</summary>
        internal bool IsDrivingRange { get; }

        /// <summary>The hole's global index; meaningless in the driving range.</summary>
        internal int HoleGlobalIndex { get; }

        /// <summary>Strokes taken, including penalties.</summary>
        internal int Strokes { get; }

        /// <summary>The hole's par.</summary>
        internal int Par { get; }

        /// <summary>Whether the game counted it as a speedrun.</summary>
        internal bool IsSpeedrun { get; }

        /// <summary>Whether the game counted it as a chip-in.</summary>
        internal bool IsChipIn { get; }
    }

    /// <summary>
    /// Turns "a player finished a hole" into location checks and goal progress, applying the seed's score requirement.
    /// In a co-op lobby it is called for every player's finish, so a teammate's result counts for the whole slot.
    /// </summary>
    internal static class HoleCompletion
    {
        /// <summary>
        /// Decides what a finished hole earns and reports it.
        /// </summary>
        /// <param name="client">The Archipelago client.</param>
        /// <param name="result">The finished hole.</param>
        internal static void Handle(ApClient client, HoleResult result)
        {
            SlotSettings settings = client.Settings;
            if (settings == null)
            {
                Plugin.Log.LogInfo("[SBG-AP] Hole finished, but no Archipelago session has been connected, so nothing was sent.");
                return;
            }

            // The driving range has no meaningful par, so finishing it always counts.
            if (result.IsDrivingRange)
            {
                if (settings.IncludeDrivingRange)
                {
                    client.ReportLocation(settings.DrivingRangeLocationId);
                }

                return;
            }

            // A course left out of the seed has no locations; reporting one would be an unknown location ID.
            if (!HoleGate.IsHoleInSeed(result.HoleGlobalIndex, settings.CourseOfHole, settings.IncludedCourses))
            {
                Plugin.Log.LogInfo($"[SBG-AP] Hole {result.HoleGlobalIndex} is not part of this seed (free play); no check to send.");
                return;
            }

            ReportChecks(client, settings, result);
            // After the checks, because the all_checks goal counts them.
            ReportGoalProgress(client, settings, result);
        }

        private static void ReportChecks(ApClient client, SlotSettings settings, HoleResult result)
        {
            int holeGlobalIndex = result.HoleGlobalIndex;
            int strokes = result.Strokes;
            int par = result.Par;
            bool hasSeedPar = holeGlobalIndex >= 0 && holeGlobalIndex < settings.HolePars.Count;
            IReadOnlyList<long> earned = HoleReport.LocationsFor(
                holeGlobalIndex,
                strokes,
                par,
                settings.ScoreNeeded,
                (int)settings.BonusChecks,
                hasSeedPar ? settings.HolePars[holeGlobalIndex] : 0,
                settings.HoleLocationIdOffset,
                settings.BonusTierIdOffsets);
            // The game's own speedrun and chip-in verdicts, recorded while it scored this hole.
            var checks = new List<long>(earned);
            AddIfEarned(checks, HoleReport.StyleLocation(holeGlobalIndex, result.IsSpeedrun, settings.SpeedrunChecks, settings.SpeedrunLocationIdOffset));
            AddIfEarned(checks, HoleReport.StyleLocation(holeGlobalIndex, result.IsChipIn, settings.ChipInChecks, settings.ChipInLocationIdOffset));
            if (checks.Count == 0)
            {
                Plugin.Log.LogInfo($"[SBG-AP] Hole {holeGlobalIndex} finished in {strokes} (par {par}), "
                    + $"but this seed needs {settings.ScoreNeeded} or better. No check sent.");
                return;
            }

            Plugin.Log.LogInfo($"[SBG-AP] Hole {holeGlobalIndex} finished in {strokes} (par {par}; "
                + $"speedrun: {result.IsSpeedrun}, chip-in: {result.IsChipIn}); "
                + $"reporting location(s) {string.Join(", ", checks)}.");
            earned = checks;
            foreach (long locationId in earned)
            {
                client.ReportLocation(locationId);
            }
        }

        // What counts towards the goal depends on the seed (see ApClient.UpdateGoal); this only reports the progress.
        private static void ReportGoalProgress(ApClient client, SlotSettings settings, HoleResult result)
        {
            GoalReport report = client.UpdateGoal(result.HoleGlobalIndex, result.Strokes, result.Par);
            if (report.Moved == null || report.Moved.Count == 0)
            {
                return;
            }

            foreach (GoalProgress progress in report.Moved)
            {
                Plugin.Log.LogInfo($"[SBG-AP] Goal progress ({GoalProgressText.NameOf(progress.Goal)}): "
                    + $"{progress.HolesDone} of {progress.HolesRequired} holes"
                    + (progress.UnderParTotal.HasValue ? $", {progress.UnderParTotal} under par." : "."));
                ApOverlay.Show(
                    FeedText.ForGoalProgress(
                        progress.Goal, progress.HolesDone, progress.HolesRequired, progress.UnderParTotal, settings.GoalUnderPar, settings.GoalScore),
                    FeedTone.Goal);
            }

            if (report.AllMet)
            {
                ApOverlay.Show(FeedText.ForGoalComplete(), FeedTone.Goal);
            }
        }

        private static void AddIfEarned(List<long> locations, long? locationId)
        {
            if (locationId.HasValue)
            {
                locations.Add(locationId.Value);
            }
        }
    }
}
