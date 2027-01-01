// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[AllowCopy]
public struct MultiplayerStep
{
    internal byte Players;
    internal MultiplayerStepInputs Inputs;
    internal MultiplayerInputNumbers NextInputs;

    public readonly bool IsPlaying(int player)
    {
        return (uint)player < MultiplayerRules.MostPlayers && (Players & (1 << player)) != 0;
    }

    [UnscopedRef]
    public readonly ReadOnlySpan<byte> GetInput(int player)
    {
        if ((uint)player < MultiplayerRules.MostPlayers)
        {
            return Inputs[player][..];
        }

        Checks.Fail("Player {0}'s input was asked for, but a multiplayer game has at most {1} players."u8, player, MultiplayerRules.MostPlayers);
        return default;
    }

    internal void Add(int player, in MultiplayerInput input)
    {
        Players |= (byte)(1 << player);
        Inputs[player] = input;
    }
}
