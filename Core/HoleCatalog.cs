using System.Collections.Generic;
using System.IO;

using BepInEx;

using Newtonsoft.Json;

namespace SbgArchipelago.Core
{
    /// <summary>
    /// One playable hole, as exported for the apworld's location table. The hole asset data lives in Unity
    /// assets rather than the game DLLs, so it can only be read at runtime.
    /// </summary>
    internal sealed class HoleRecord
    {
        [JsonProperty("global_index")] public int GlobalIndex;
        [JsonProperty("course")] public string Course;
        [JsonProperty("course_hole_number")] public int CourseHoleNumber;
        [JsonProperty("name")] public string Name;
        [JsonProperty("par")] public int Par;
        [JsonProperty("scene")] public string Scene;
    }

    /// <summary>
    /// Reads the game's hole list and writes it to disk.
    /// </summary>
    internal static class HoleCatalog
    {
        private const string EXPORT_FOLDER = "SBG-Archipelago";
        private const string EXPORT_FILE = "holes.json";

        /// <summary>
        /// Lists every hole in global-index order.
        /// </summary>
        /// <returns>The holes, or an empty list when the game's course data is not loaded yet.</returns>
        internal static List<HoleRecord> ReadHoles()
        {
            var holes = new List<HoleRecord>();
            CourseCollection allCourses = GameManager.AllCourses;
            if (allCourses == null)
            {
                return holes;
            }

            foreach (HoleData hole in allCourses.allHoles)
            {
                holes.Add(new HoleRecord
                {
                    GlobalIndex = hole.GlobalIndex,
                    Course = hole.ParentCourse.LocalizedName.GetLocalizedString(),
                    CourseHoleNumber = hole.ParentCourseIndex + 1,
                    Name = hole.LocalizedName.GetLocalizedString(),
                    Par = hole.Par,
                    Scene = hole.Scene.Name,
                });
            }

            return holes;
        }

        /// <summary>
        /// Writes the hole list to the BepInEx config folder.
        /// </summary>
        /// <returns>The file path, or null when there was nothing to write.</returns>
        internal static string Export()
        {
            List<HoleRecord> holes = ReadHoles();
            if (holes.Count == 0)
            {
                return null;
            }

            string folder = Path.Combine(Paths.ConfigPath, EXPORT_FOLDER);
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, EXPORT_FILE);
            File.WriteAllText(path, JsonConvert.SerializeObject(holes, Formatting.Indented));
            return path;
        }
    }
}
