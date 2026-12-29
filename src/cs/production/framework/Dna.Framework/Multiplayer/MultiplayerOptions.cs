// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly ref struct MultiplayerOptions
{
    public ReadOnlySpan<byte> Version { get; init; }

    public int PlayerCount { get; init; }

    public int InputBytes { get; init; }

    public int StepsPerSecond { get; init; }
}
