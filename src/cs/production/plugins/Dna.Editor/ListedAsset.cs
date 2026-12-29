// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

internal readonly ref struct ListedAsset
{
    public StringSpan RawPath { get; init; }

    public StringSpan CookedPath { get; init; }

    public int RawBytes { get; init; }

    public int CookedBytes { get; init; }

    public StringSpan CookedTime { get; init; }

    public StringSpan Problems { get; init; }
}
