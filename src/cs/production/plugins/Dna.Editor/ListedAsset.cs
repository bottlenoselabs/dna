// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

internal readonly ref struct ListedAsset
{
    public ReadOnlySpan<byte> RawPath { get; init; }

    public ReadOnlySpan<byte> CookedPath { get; init; }

    public int RawBytes { get; init; }

    public int CookedBytes { get; init; }

    public ReadOnlySpan<byte> CookedTime { get; init; }

    public ReadOnlySpan<byte> Problems { get; init; }
}
