using System;
using System.Threading;

using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.BounceFeatures.DeathLink;
using Archipelago.MultiClient.Net.Enums;

// Sends one chat line or server command (for example "!getitem Angle 45") as a slot, then prints the replies.
// Usage: dotnet run -- <server:port> <slot> "<text>"
if (args.Length < 3)
{
    Console.WriteLine("Usage: dotnet run -- <server:port> <slot> \"<text>\"   e.g. localhost:38281 Tester \"!getitem Angle 45\"");
    return 1;
}

ArchipelagoSession session = ArchipelagoSessionFactory.CreateSession(args[0]);
session.MessageLog.OnMessageReceived += message => Console.WriteLine(message.ToString());

// Tag "TextOnly" so the server treats this as a chat window, not a second game client.
LoginResult result = session.TryConnectAndLogin("Super Battle Golf", args[1], ItemsHandlingFlags.NoItems,
    tags: new[] { "TextOnly" }, requestSlotData: false);
if (result is not LoginSuccessful)
{
    Console.WriteLine("Login failed: " + string.Join("; ", ((LoginFailure)result).Errors));
    return 1;
}

// The server has no DeathLink command: a DeathLink is a tagged bounce packet. "!deathlink [cause]" sends one.
const string DEATH_LINK_COMMAND = "!deathlink";
if (args[2].StartsWith(DEATH_LINK_COMMAND, StringComparison.OrdinalIgnoreCase))
{
    string cause = args[2].Substring(DEATH_LINK_COMMAND.Length).Trim();
    DeathLinkService service = session.CreateDeathLinkService();
    service.EnableDeathLink();
    // The source must differ from the game's slot name: a player ignores its own DeathLinks.
    const string DEATH_LINK_SOURCE = "ApSay";
    service.SendDeathLink(new DeathLink(DEATH_LINK_SOURCE, cause.Length > 0 ? cause : "the dev tool says so"));
    Console.WriteLine("DeathLink sent.");
}
else
{
    session.Say(args[2]);
}

Thread.Sleep(2000);
session.Socket.DisconnectAsync();
return 0;
