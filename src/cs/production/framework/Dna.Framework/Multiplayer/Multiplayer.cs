// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class Multiplayer
{
    private static MultiplayerReplay _matchReplay;

    public static bool IsClient
    {
        get => App.SharedState.IsClient;
        internal set => App.SharedState.IsClient = value;
    }

    internal static bool IsHosting { get; private set; }

    internal static ushort HostPort { get; private set; }

    internal static NetworkAddress HostToJoin { get; private set; }

    internal static TimeSpan NetworkDelay { get; private set; }

    internal static ref MultiplayerReplay MatchReplay => ref _matchReplay;

    internal static Result ChooseMatch(in AppCommandLine commandLine)
    {
        IsHosting = commandLine.IsHosting;
        HostPort = commandLine.HostPort;
        HostToJoin = commandLine.HostToJoin;
        NetworkDelay = commandLine.NetworkDelay;
        if (MatchReplay.IsAlive)
        {
            if (IsHosting || !HostToJoin.IsNone)
            {
                return new Error(ErrorCode.NotSupported, "A replay hosts or joins the match that was recorded: leave out --host and --join."u8);
            }

            IsHosting = MatchReplay.TryGetHostPort(out var port);
            HostPort = port;
            _ = MatchReplay.TryGetHostToJoin(out var host);
            HostToJoin = host;
        }

        if (App.Recording.IsAlive && IsHosting)
        {
            App.Recording.WriteHost(HostPort);
        }
        else if (App.Recording.IsAlive && !HostToJoin.IsNone)
        {
            App.Recording.WriteJoin(MultiplayerSocket.GetMadeUpAddress(HostToJoin));
        }

        return Result.Success;
    }
}
