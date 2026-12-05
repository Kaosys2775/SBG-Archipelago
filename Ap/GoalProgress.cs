using SbgArchipelago.Core;

namespace SbgArchipelago.Ap
{
    internal readonly struct GoalProgress
    {
        internal GoalProgress(GoalType goal, int holesDone, int holesRequired, bool isMet, int? underParTotal = null)
        {
            Goal = goal;
            HolesDone = holesDone;
            HolesRequired = holesRequired;
            IsMet = isMet;
            UnderParTotal = underParTotal;
        }

        internal GoalType Goal { get; }

        /// <summary>Holes that count so far (finished well enough, finished at all, or with every check).</summary>
        internal int HolesDone { get; }

        internal int HolesRequired { get; }

        internal bool IsMet { get; }

        /// <summary>For the total_under_par goal, the strokes under par of the best holes so far; otherwise null.</summary>
        internal int? UnderParTotal { get; }
    }
}
