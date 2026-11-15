using System;
using System.IO;

using BepInEx;

using Newtonsoft.Json;

using SbgArchipelago.Core;

namespace SbgArchipelago.Ap
{
    /// <summary>
    /// Appends play-test results (one JSON object per line) to BepInEx/config/SBG-Archipelago/hole_tests.jsonl.
    /// poptracker-pack's sibling script apworld/build_hole_requirements.py turns that file into hole_requirements.json.
    /// </summary>
    internal static class HoleTestLog
    {
        private const string FOLDER = "SBG-Archipelago";
        private const string FILE_NAME = "hole_tests.jsonl";

        /// <summary>
        /// Records whether a hole could be finished under a test profile.
        /// </summary>
        /// <param name="holeGlobalIndex">The hole that was played.</param>
        /// <param name="profile">The angles and power cap it was played with.</param>
        /// <param name="passed">True when the hole could be finished.</param>
        /// <param name="note">Optional free text, such as what blocked the player.</param>
        /// <returns>The file the result was appended to.</returns>
        internal static string Append(int holeGlobalIndex, TestProfile profile, bool passed, string note)
        {
            string folder = Path.Combine(Paths.ConfigPath, FOLDER);
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, FILE_NAME);

            var record = new
            {
                hole = holeGlobalIndex,
                angles = profile.Angles,
                free_aim = profile.HasFreeAim,
                power_cap = profile.PowerCapPercent,
                passed,
                note = note ?? string.Empty,
                at = DateTime.UtcNow.ToString("o"),
            };
            File.AppendAllText(path, JsonConvert.SerializeObject(record) + Environment.NewLine);
            return path;
        }
    }
}
