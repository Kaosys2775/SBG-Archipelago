using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using SbgArchipelago.Ap;
using SbgArchipelago.Core;

namespace SbgArchipelago
{
    internal sealed class HarnessLog
    {
        internal event Action<string> Line;
        internal void LogInfo(object m) => Line?.Invoke(m.ToString());
        internal void LogWarning(object m) => Line?.Invoke("WARN " + m);
        internal void LogError(object m) => Line?.Invoke("ERROR " + m);
    }

    internal static class Plugin
    {
        internal static HarnessLog Log = new HarnessLog();
    }

    internal static class Program
    {
        private static int failures;

        private static void Check(bool condition, string what)
        {
            Console.WriteLine($"  [{(condition ? "PASS" : "FAIL")}] {what}");
            if (!condition) failures++;
        }

        private static int Count(string text, string part) { int n = 0, i = 0; while ((i = text.IndexOf(part, i, StringComparison.Ordinal)) >= 0) { n++; i += part.Length; } return n; }

        private static void WaitFor(Func<bool> condition, int seconds = 15)
        {
            var end = DateTime.UtcNow.AddSeconds(seconds);
            while (!condition() && DateTime.UtcNow < end) Thread.Sleep(100);
        }

        private static int Main()
        {
            Plugin.Log.Line += m => Console.WriteLine("      log: " + m);
            string folder = Path.Combine(Path.GetTempPath(), "m4harness-" + Guid.NewGuid().ToString("N"));
            string Server = Environment.GetEnvironmentVariable("AP_HARNESS_SERVER") ?? "localhost:38290";
            // Pick a location the server has not seen yet so each run is repeatable.
            var probe = Archipelago.MultiClient.Net.ArchipelagoSessionFactory.CreateSession(Server);
            probe.TryConnectAndLogin("Super Battle Golf", "Tester", Archipelago.MultiClient.Net.Enums.ItemsHandlingFlags.NoItems);
            long HoleZeroLocation = probe.Locations.AllMissingLocations.First();
            probe.Socket.DisconnectAsync();
            Console.WriteLine($"   (using unchecked location {HoleZeroLocation})");

            Console.WriteLine("1. First connect with an empty save");
            var client = new ApClient(new ApSaveStore(folder));
            int newItems = 0;
            client.NewItemReceived += (n, k, f) => newItems++;
            client.ConnectAsync(Server, "Tester", "");
            WaitFor(() => client.State == ApConnectionState.Connected);
            Thread.Sleep(1500);
            Check(client.State == ApConnectionState.Connected, "connected");
            Check(newItems >= 4, $"all start-inventory items are new on first connect ({newItems})");
            Check(client.Unlocks.IsAngleUnlocked(60), "Angle 60 unlocked from the start inventory");
            // The starting item box items are random (two by default), so only their number is known.
            Check(System.Linq.Enumerable.Count(new[] { "Coffee", "DuelingPistol", "ElephantGun", "Airhorn", "SpringBoots", "GolfCart", "RocketLauncher", "Landmine", "Electromagnet", "OrbitalLaser", "RocketDriver", "FreezeBomb", "SmokeBomb", "FlashCamera", "Thunderstorm", "Railgun", "JumboBurger" }, client.Unlocks.IsBoxItemUnlocked) == 2,
                "two item box items unlocked from the start");
            string summary1 = client.Unlocks.Summary(client.Settings.StartingPowerCap, client.Settings.PowerCapIncrement);
            Console.WriteLine("      unlocks: " + summary1);

            Console.WriteLine("2. Reconnect in the same session: replay must not count as new");
            int before = newItems;
            client.Disconnect();
            client.ConnectAsync(Server, "Tester", "");
            WaitFor(() => client.State == ApConnectionState.Connected);
            Thread.Sleep(1500);
            Check(newItems == before, $"no new-item effects after reconnect ({newItems - before} fired)");
            Check(client.Unlocks.Summary(client.Settings.StartingPowerCap, client.Settings.PowerCapIncrement) == summary1, "unlock state identical after replay");

            Console.WriteLine("3. Simulated game restart: new client, same save folder");
            client.Disconnect();
            var restarted = new ApClient(new ApSaveStore(folder));
            int newAfterRestart = 0;
            restarted.NewItemReceived += (n, k, f) => newAfterRestart++;
            restarted.RestoreLastSession();
            Check(restarted.Settings != null, "settings restored while offline");
            Check(restarted.Unlocks.IsAngleUnlocked(60), "unlocks restored while offline");

            Console.WriteLine("4. Offline check, then connect");
            restarted.ReportLocation(HoleZeroLocation);
            string pendingFile = Directory.GetFiles(Path.Combine(folder), "*.json").FirstOrDefault(f => !f.EndsWith("last_session.json"));
            Check(pendingFile != null && File.ReadAllText(pendingFile).Contains(HoleZeroLocation.ToString()), "offline check written to the save file");
            restarted.ConnectAsync(Server, "Tester", "");
            WaitFor(() => restarted.State == ApConnectionState.Connected);
            Thread.Sleep(2000);
            Check(newAfterRestart == 1, $"only the one genuinely new item (the reward for the check) fired an effect ({newAfterRestart}); replayed items 1-5 did not");
            Check(restarted.DescribeStatus().Contains("Checks waiting to send: 0"), "queued check was sent: " + restarted.DescribeStatus());
            Check(!File.ReadAllText(pendingFile).Contains(HoleZeroLocation.ToString()) || File.ReadAllText(pendingFile).Contains("\"pending_locations\": []"), "save no longer lists it as pending");

            Console.WriteLine("4b. Two checks reported back to back are each sent exactly once");
            var sentLines = new List<string>();
            Plugin.Log.Line += m => { if (m.Contains("Sent location check(s):")) lock (sentLines) sentLines.Add(m); };
            var probeB = Archipelago.MultiClient.Net.ArchipelagoSessionFactory.CreateSession(Server);
            probeB.TryConnectAndLogin("Super Battle Golf", "Tester", Archipelago.MultiClient.Net.Enums.ItemsHandlingFlags.NoItems);
            long[] twoMissing = probeB.Locations.AllMissingLocations.Take(2).ToArray();
            probeB.Socket.DisconnectAsync();
            restarted.ReportLocation(twoMissing[0]);
            restarted.ReportLocation(twoMissing[1]);
            Thread.Sleep(2500);
            string joined; lock (sentLines) joined = string.Join(" | ", sentLines);
            Check(Count(joined, twoMissing[0].ToString()) == 1, $"first check sent once ({joined})");
            Check(Count(joined, twoMissing[1].ToString()) == 1, "second check sent once");

            Console.WriteLine("4b2. A check sent by one player on the slot is announced to every player on it (co-op)");
            string noticeFolder = Path.Combine(Path.GetTempPath(), "m4harness-notice-" + Guid.NewGuid().ToString("N"));
            var noticeMate = new ApClient(new ApSaveStore(noticeFolder));
            noticeMate.ConnectAsync(Server, "Tester", "");
            WaitFor(() => noticeMate.State == ApConnectionState.Connected);
            long noticeLocation = restarted.Settings.HolesWithLocations
                .SelectMany(hole => restarted.Settings.ExpectedLocationsFor(hole))
                .First(id => !restarted.IsLocationChecked(id));
            int hostNotices = 0;
            int mateNotices = 0;
            restarted.CheckSent += (location, item, receiver, isForSelf) => hostNotices++;
            noticeMate.CheckSent += (location, item, receiver, isForSelf) => mateNotices++;
            restarted.ReportLocation(noticeLocation);
            WaitFor(() => hostNotices > 0 && mateNotices > 0, 8);
            Check(hostNotices > 0 && mateNotices > 0, $"both players got the notice ({hostNotices} and {mateNotices})");
            WaitFor(() => noticeMate.IsLocationChecked(noticeLocation), 8);
            Check(noticeMate.IsLocationChecked(noticeLocation), "the teammate sees the check as done");
            noticeMate.Disconnect();
            try { Directory.Delete(noticeFolder, true); } catch { }

            Console.WriteLine("4c. DeathLink in both directions");
            Check(restarted.Settings.DeathLink, "the seed has DeathLink on");
            string receivedSource = null, receivedCause = null;
            restarted.DeathLinkReceived += (source, cause) => { receivedSource = source; receivedCause = cause; };
            var other = Archipelago.MultiClient.Net.ArchipelagoSessionFactory.CreateSession(Server);
            other.TryConnectAndLogin("Super Battle Golf", "Tester", Archipelago.MultiClient.Net.Enums.ItemsHandlingFlags.NoItems, tags: new[] { "AP" });
            var otherLink = Archipelago.MultiClient.Net.BounceFeatures.DeathLink.DeathLinkProvider.CreateDeathLinkService(other);
            string otherGotSource = null, otherGotCause = null;
            otherLink.OnDeathLinkReceived += link => { otherGotSource = link.Source; otherGotCause = link.Cause; };
            otherLink.EnableDeathLink();
            Thread.Sleep(500);
            otherLink.SendDeathLink(new Archipelago.MultiClient.Net.BounceFeatures.DeathLink.DeathLink("Probe", "Probe fell into the water"));
            WaitFor(() => receivedSource != null, 5);
            Check(receivedSource == "Probe" && receivedCause == "Probe fell into the water", $"our client received the DeathLink ({receivedSource}: {receivedCause})");
            restarted.SendDeathLink("Tester went out of bounds");
            WaitFor(() => otherGotSource != null, 5);
            Check(otherGotSource == "Tester" && otherGotCause == "Tester went out of bounds", $"the other client received our DeathLink ({otherGotSource}: {otherGotCause})");
            other.Socket.DisconnectAsync();

            Console.WriteLine("4c2. A DeathLink reaches the other clients on the same slot, and does not come back to the sender");
            string deathMateFolder = Path.Combine(Path.GetTempPath(), "m4harness-deathmate-" + Guid.NewGuid().ToString("N"));
            var deathMate = new ApClient(new ApSaveStore(deathMateFolder));
            string mateGotSource = null;
            deathMate.DeathLinkReceived += (source, cause) => mateGotSource = source;
            deathMate.ConnectAsync(Server, "Tester", "");
            WaitFor(() => deathMate.State == ApConnectionState.Connected);
            receivedSource = null;
            restarted.SendDeathLink("Tester fell into the water");
            WaitFor(() => mateGotSource != null, 5);
            Thread.Sleep(1000);
            Check(mateGotSource == "Tester", $"a client on the same slot received it (source: {mateGotSource})");
            Check(receivedSource == null, "the sender did not get its own DeathLink back");
            deathMate.Disconnect();
            try { Directory.Delete(deathMateFolder, true); } catch { }

            Console.WriteLine("4d. Reaching the goal is sent to the server");
            // The throwaway seed uses the default goal (every hole at par or better), so every hole in it must count.
            Check(restarted.Settings.GoalScore == ScoreNeeded.Par, $"the default goal score is par ({restarted.Settings.GoalScore})");
            int holesNeeded = restarted.Settings.RequiredHolesFor(GoalType.AllHoles);
            GoalReport last = default;
            for (int hole = 0; hole < restarted.Settings.CourseOfHole.Count; hole++)
            {
                last = restarted.UpdateGoal(hole, 3, 4);
                if (hole < holesNeeded - 1) Check(!last.AllMet, $"goal not met after {hole + 1} of {holesNeeded} holes");
            }
            Check(last.AllMet && last.Goals[0].HolesDone == holesNeeded, $"goal met after {last.Goals[0].HolesDone} of {holesNeeded} holes");
            Check(restarted.UpdateGoal(0, 3, 4).Moved.Count == 0, "a hole already counted does not move the goal");
            Thread.Sleep(1500);
            string progressKey = restarted.Settings.GoalProgressKey;
            var storageProbe = Archipelago.MultiClient.Net.ArchipelagoSessionFactory.CreateSession(Server);
            storageProbe.TryConnectAndLogin("Super Battle Golf", "Tester", Archipelago.MultiClient.Net.Enums.ItemsHandlingFlags.NoItems, tags: new[] { "TextOnly" });
            string published = storageProbe.DataStorage[progressKey];
            Check(published == $"all_holes={holesNeeded}/{holesNeeded}:1", $"the tracker's goal progress was published ({published})");
            storageProbe.Socket.DisconnectAsync();
            var goalProbe = Archipelago.MultiClient.Net.ArchipelagoSessionFactory.CreateSession(Server);
            goalProbe.TryConnectAndLogin("Super Battle Golf", "Tester", Archipelago.MultiClient.Net.Enums.ItemsHandlingFlags.NoItems, tags: new[] { "TextOnly" });
            var goalStatus = goalProbe.DataStorage.GetClientStatus(goalProbe.ConnectionInfo.Slot);
            Check(goalStatus == Archipelago.MultiClient.Net.Enums.ArchipelagoClientState.ClientGoal, $"the server shows the goal as reached ({goalStatus})");
            goalProbe.Socket.DisconnectAsync();

            Console.WriteLine("4e. A teammate joins the same slot while the game is in progress (co-op)");
            string teammateFolder = Path.Combine(Path.GetTempPath(), "m4harness-mate-" + Guid.NewGuid().ToString("N"));
            var teammate = new ApClient(new ApSaveStore(teammateFolder));
            int teammateNewItems = 0;
            teammate.NewItemReceived += (n, k, f) => teammateNewItems++;
            teammate.ConnectAsync(Server, "Tester", "");
            WaitFor(() => teammate.State == ApConnectionState.Connected);
            Thread.Sleep(1500);
            Check(teammate.State == ApConnectionState.Connected, "the teammate connected to the same slot");
            Check(teammateNewItems == 0, $"the teammate does not get the backlog of one-off effects ({teammateNewItems} fired)");
            Check(teammate.Unlocks.IsAngleUnlocked(60), "the teammate still has the unlocks the slot has");
            // Reaching the goal made the server release every remaining item, which the first client is still receiving.
            string UnlocksOf(ApClient who) => who.Unlocks.Summary(who.Settings.StartingPowerCap, who.Settings.PowerCapIncrement);
            WaitFor(() => UnlocksOf(restarted) == UnlocksOf(teammate), 8);
            string hostUnlocks = UnlocksOf(restarted);
            string mateUnlocks = UnlocksOf(teammate);
            Check(hostUnlocks == mateUnlocks, $"both players see the same unlocks (host: {hostUnlocks} | teammate: {mateUnlocks})");
            teammate.Disconnect();
            try { Directory.Delete(teammateFolder, true); } catch { }

            Console.WriteLine("4f. A hint asked for through the client is answered");
            string hintReply = null;
            bool replyIsHint = false;
            restarted.ServerReply += (text, isHint) => { hintReply = text; replyIsHint = isHint; };
            Check(restarted.Say("!hint Angle 45"), "the command was sent");
            WaitFor(() => hintReply != null, 8);
            Check(hintReply != null, $"the server answered the hint request ({(replyIsHint ? "hint" : "command result")}: {hintReply})");

            Console.WriteLine("5. Login to a slot that does not exist");
            restarted.Disconnect();
            restarted.ConnectAsync(Server, "Nobody", "");
            WaitFor(() => restarted.State == ApConnectionState.Disconnected && restarted.StatusDetail.Contains("refused"));
            Check(restarted.State == ApConnectionState.Disconnected, "stays disconnected");
            Check(restarted.StatusDetail.Contains("refused"), "clear message: " + restarted.StatusDetail);
            Check(restarted.Settings != null, "offline settings survive a failed login");

            try { Directory.Delete(folder, true); } catch { }
            Console.WriteLine(failures == 0 ? "ALL PASSED" : $"{failures} FAILED");
            return failures == 0 ? 0 : 1;
        }
    }
}
