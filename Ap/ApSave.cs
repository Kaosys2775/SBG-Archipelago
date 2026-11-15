using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using Newtonsoft.Json;

namespace SbgArchipelago.Ap
{
    /// <summary>
    /// Everything the mod remembers about one seed and slot between game sessions.
    /// </summary>
    internal sealed class ApSave
    {
        [JsonProperty("seed")] public string Seed;

        [JsonProperty("slot")] public string Slot;

        /// <summary>
        /// How many items from the server's list have already had their one-off effect (message, trap, filler).
        /// Items are replayed from the start on every connection, so only positions past this are new.
        /// </summary>
        [JsonProperty("processed_item_count")] public int ProcessedItemCount;

        /// <summary>
        /// Names of every item received, in order. Lets the unlocks be restored before the server is reachable.
        /// </summary>
        [JsonProperty("received_items")] public List<string> ReceivedItems = new List<string>();

        /// <summary>
        /// Location checks reported but not yet confirmed as sent to the server.
        /// </summary>
        [JsonProperty("pending_locations")] public List<long> PendingLocations = new List<long>();

        /// <summary>
        /// Global indices of the holes finished well enough to count towards the goal.
        /// </summary>
        [JsonProperty("goal_holes")] public List<int> GoalHoles = new List<int>();

        /// <summary>
        /// Each finished hole's best result as strokes under par (negative when over), by the hole's global index. Used
        /// by the total_under_par goal.
        /// </summary>
        [JsonProperty("hole_best_under_par")] public Dictionary<int, int> HoleBestUnderPar = new Dictionary<int, int>();

        /// <summary>
        /// A copy of the seed's slot data, so checks can be queued while offline in a later game session.
        /// </summary>
        [JsonProperty("slot_data")] public Dictionary<string, object> SlotData;
    }

    /// <summary>
    /// Reads and writes <see cref="ApSave"/> files, one per seed and slot, plus a pointer to the most recent one.
    /// Pure file handling with no game dependencies.
    /// </summary>
    internal sealed class ApSaveStore
    {
        private const string SAVE_EXTENSION = ".json";
        private const string LAST_SESSION_FILE = "last_session.json";
        private const char REPLACEMENT_CHAR = '_';

        private readonly string folder;
        private readonly object fileLock = new object();

        /// <param name="folder">Where save files live. Created on first write.</param>
        internal ApSaveStore(string folder)
        {
            this.folder = folder;
        }

        /// <summary>
        /// Loads the save for a seed and slot.
        /// </summary>
        /// <returns>The save, or null when none exists or it cannot be read.</returns>
        internal ApSave Load(string seed, string slot)
        {
            lock (fileLock)
            {
                return ReadSave(PathFor(seed, slot));
            }
        }

        /// <summary>
        /// Loads the save of the most recently used seed and slot, for queueing checks before connecting.
        /// </summary>
        /// <returns>The save, or null when there was no previous session.</returns>
        internal ApSave LoadLastSession()
        {
            lock (fileLock)
            {
                string pointerPath = Path.Combine(folder, LAST_SESSION_FILE);
                if (!File.Exists(pointerPath))
                {
                    return null;
                }

                ApSave pointer = ReadSave(pointerPath);
                return pointer == null ? null : ReadSave(PathFor(pointer.Seed, pointer.Slot));
            }
        }

        /// <summary>
        /// Writes a save and marks it as the most recent session. Written to a temporary file first so a crash
        /// mid-write cannot leave a half-written save behind.
        /// </summary>
        internal void Save(ApSave save)
        {
            lock (fileLock)
            {
                Directory.CreateDirectory(folder);
                WriteAtomically(PathFor(save.Seed, save.Slot), JsonConvert.SerializeObject(save, Formatting.Indented));

                var pointer = new ApSave { Seed = save.Seed, Slot = save.Slot };
                WriteAtomically(Path.Combine(folder, LAST_SESSION_FILE), JsonConvert.SerializeObject(pointer));
            }
        }

        private string PathFor(string seed, string slot)
        {
            return Path.Combine(folder, $"{Sanitize(seed)}_{Sanitize(slot)}{SAVE_EXTENSION}");
        }

        // Slot names can contain characters that are not allowed in file names.
        private static string Sanitize(string text)
        {
            char[] invalid = Path.GetInvalidFileNameChars();
            return new string((text ?? string.Empty).Select(character => invalid.Contains(character) ? REPLACEMENT_CHAR : character).ToArray());
        }

        private static ApSave ReadSave(string path)
        {
            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                return JsonConvert.DeserializeObject<ApSave>(File.ReadAllText(path));
            }
            catch (Exception exception) when (exception is JsonException || exception is IOException)
            {
                // A damaged save is treated as missing: the server still holds the real progress, and the next
                // connection rebuilds this file.
                return null;
            }
        }

        private static void WriteAtomically(string path, string contents)
        {
            string temporaryPath = path + ".tmp";
            File.WriteAllText(temporaryPath, contents);
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            File.Move(temporaryPath, path);
        }
    }
}
