# Multiplayer

Players on different computers play one match with a `MultiplayerSession`. One player's game is the host, so there's no server to pay for. The games that join it are its clients. Only the players' input is sent, and each computer plays the same steps, because [the same input gives the same game](../03-working-on-dna/02-handbook.md#design).

A match has up to 8 players. It isn't supported in a browser.

## Hosting and joining

```bash
./MyGame --host
./MyGame --join 192.168.1.20
```

- **The host's port is UDP 36210,** or another one, as in `--host 4000` and `--join 192.168.1.20:4000`. To play over the internet, the host opens it in their router.
- **Every player needs the same version of the game.** Another one is refused.
- **A client can join during a match,** and gets the host's [world](12-entities.md#sending-a-world).
- **To try a slower network on one computer,** add `--network-delay 100` to one of the games. It receives each packet that many milliseconds late, up to 400.
- **A match can be [recorded and replayed](02-input.md#recording-a-match).** A replay is one player's game alone, with the others from the recording.

## In a game

```csharp
var options = new MultiplayerOptions
{
    Version = GameBuild.Version,
    PlayerCount = 4,
    InputBytes = 9,
    StepsPerSecond = 60
};
var created = MultiplayerSession.CreateFromCommandLine(options);
```

When it isn't an error, `created.Value` is the session. Each frame, the game receives, plays the steps and sends:

```csharp
session.Receive(frame.ElapsedTime, ref clock);
if (session.TryTakeWorld(out var received) && world.Read(received).IsError)
{
    session.Leave(MultiplayerEndReason.WorldUnreadable);
}

if (session.IsWorldWanted(world))
{
    var bytes = ArrayBounded.Create<byte>(Memory.Allocator, world.CountBytes());
    world.Write(bytes);
    session.SendWorld(world, bytes.AsSpan());
    bytes.Destroy();
}

clock.Advance(frame.ElapsedTime);
while (session.TryStep(world, ref clock))
{
    var input = session.IsInputWanted ? TakeInput() : default;
    session.PlayStep(input, out var step);
    UseInputs(world, step);
    world.Progress();
    if (session.IsStateHashWanted)
    {
        session.SetStateHash(world);
    }
}

session.Send();
```

- **An input is a few bytes that the game chooses.** The first byte is the buttons that are held, one bit each. The session sends each one until it arrives, and lets go of the buttons of a client that it doesn't hear from.
- **A client doesn't wait for the host.** It guesses what the others do, up to half a second ahead, and corrects it when the host's steps arrive.
- **`TryStep` can take a client's world back,** and the loop then plays steps again. So a step changes only [state](02-input.md#checking-that-a-replay-plays-the-same), and an `Entity` kept outside the world can be [another one afterwards](12-entities.md#going-back).
- **Take the player's input only when `IsInputWanted`.** It's `false` for the host's steps and for steps that are played again.
- **A sound is heard once,** when it's played through the world's `SoundQueue`, also when its step is played again. A sound that the client didn't guess is heard when the host's step arrives.
- **Use only `step`'s inputs,** also for the player at this computer, whose number is `session.Player`. `step.IsPlaying` says who's playing. Check each value, because it came from another computer.
- **The host's steps never wait for a client.** An input that comes too late is used in the next step.
- **When the host changes its world between two steps,** such as for a new match, clients get the world again. A change that [isn't state](02-input.md#checking-that-a-replay-plays-the-same), such as to a map, needs `session.ChangeWorld()`.
- **A client never changes its world itself.** If its state isn't the host's, it's removed from the match. `Multiplayer.IsClient` says that this game joined a match, so it's `false` for the host. A client's [in-game editor](13-in-game-editor.md#in-a-multiplayer-match) is read-only.
- **A client's clock can't be paused or slowed,** because the host's steps don't wait.
- **`session.Destroy()` leaves the match,** and tells the others. A host that leaves ends it.
- **`CreateFromCommandLine` gives a session that isn't alive** when nobody asked to host or join, so check `session.IsAlive` before `PlayStep`.
- **`session.Status` says how a client is doing,** and `session.EndReason` why its match ended.
- **Nothing is encrypted,** and a host can cheat. Join only a host that you trust.

## From the main menu

With `HasMultiplayer` in its [`GameUiMenusOptions`](10-ui.md#game-menus), a game has "Host a match" and "Join a match" in its main menu. When the player chooses one, the game creates the session:

```csharp
if (menus.Choice == GameUiMenusChoice.Host)
{
    var created = MultiplayerSession.CreateHost(options, MultiplayerSession.DefaultPort);
}
else if (menus.Choice == GameUiMenusChoice.Join)
{
    var created = MultiplayerSession.CreateClient(options, menus.HostToJoin);
}
```

- **Hosting is an error when another program uses the port,** so tell the player.
- **`HostPort`,** with `session.Port` while the game hosts, shows the port in the pause menu.
- **They can't be chosen while recording or replaying.** Use `--host` or `--join` to record a match.
