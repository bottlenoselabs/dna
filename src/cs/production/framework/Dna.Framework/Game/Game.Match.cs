// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Game
{
    private static MultiplayerReplay _matchReplay;

    internal static ref InputRecording Recording => ref _recording;

    internal static ref MultiplayerReplay MatchReplay => ref _matchReplay;

    internal static void KeepRecording(bool isWritten)
    {
        if (!isWritten)
        {
            StopRecording();
        }
    }

    internal static Result ChooseMatch(in GameCommandLine commandLine)
    {
        IsHosting = commandLine.IsHosting;
        HostPort = commandLine.HostPort;
        HostToJoin = commandLine.HostToJoin;
        if (_matchReplay.IsAlive)
        {
            if (IsHosting || !HostToJoin.IsNone)
            {
                return new Error(ErrorCode.NotSupported, "A replay hosts or joins the match that was recorded: leave out --host and --join."u8);
            }

            IsHosting = _matchReplay.TryGetHostPort(out var port);
            HostPort = port;
            _ = _matchReplay.TryGetHostToJoin(out var host);
            HostToJoin = host;
        }

        if (_recording.IsAlive && IsHosting)
        {
            KeepRecording(_recording.WriteHost(HostPort));
        }
        else if (_recording.IsAlive && !HostToJoin.IsNone)
        {
            KeepRecording(_recording.WriteJoin(MultiplayerSocket.GetMadeUpAddress(HostToJoin)));
        }

        return Result.Success;
    }
}
