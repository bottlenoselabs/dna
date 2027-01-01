// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class Multiplayer
{
    private static MultiplayerReplay _matchReplay;
    private static InputRecording _recording;
    private static MultiplayerSharedState* _sharedState;

    public static bool IsClient
    {
        get => SharedState.IsClient;
        internal set => SharedState.IsClient = value;
    }

    internal static bool IsInMatch
    {
        get => SharedState.IsInMatch;
        set => SharedState.IsInMatch = value;
    }

    internal static bool IsRecordingOrReplaying
    {
        get => SharedState.IsRecordingOrReplaying;
        set => SharedState.IsRecordingOrReplaying = value;
    }

    internal static bool IsHosting { get; private set; }

    internal static ushort HostPort { get; private set; }

    internal static NetworkAddress HostToJoin { get; private set; }

    internal static TimeSpan NetworkDelay { get; private set; }

    internal static ref MultiplayerReplay MatchReplay => ref _matchReplay;

    internal static ref InputRecording Recording => ref _recording;

    private static ref MultiplayerSharedState SharedState
    {
        get
        {
            unsafe
            {
                if (_sharedState == null)
                {
                    _sharedState = Memory.GetSharedState<MultiplayerSharedState>("Multiplayer"u8, out _);
                }

                return ref *_sharedState;
            }
        }
    }

    internal static Result ChooseMatch(in MultiplayerMatchOptions options)
    {
        IsHosting = options.IsHosting;
        HostPort = options.HostPort;
        HostToJoin = options.HostToJoin;
        NetworkDelay = options.NetworkDelay;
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

        if (Recording.IsAlive && IsHosting)
        {
            Recording.WriteHost(HostPort);
        }
        else if (Recording.IsAlive && !HostToJoin.IsNone)
        {
            Recording.WriteJoin(MultiplayerSocket.GetMadeUpAddress(HostToJoin));
        }

        return Result.Success;
    }
}
