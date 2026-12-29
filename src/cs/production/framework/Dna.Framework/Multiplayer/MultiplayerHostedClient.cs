// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct MultiplayerHostedClient
{
    public bool IsConnected;
    public bool IsPlaying;
    public bool IsWorldLoaded;
    public NetworkAddress Address;
    public ulong Connection;
    public TimeSpan LastHeard;
    public TimeSpan LastSent;
    public TimeSpan LastInTime;
    public TimeSpan LastPieceSent;
    public uint WorldId;
    public long ReceivedStep;
    public long PlayedStep;
    public long SentStep;
    public int FirstMissingPiece;
    public ulong LaterPieces;
    public MultiplayerPieceTimes PieceTimes;
    public MultiplayerInputs Inputs;
    public MultiplayerInput LastInput;
    public MultiplayerBacklog Backlog;

    public void StartWorld()
    {
        IsWorldLoaded = false;
        FirstMissingPiece = 0;
        LaterPieces = 0;
        PieceTimes[..].Fill(TimeSpan.MinValue);
    }
}
