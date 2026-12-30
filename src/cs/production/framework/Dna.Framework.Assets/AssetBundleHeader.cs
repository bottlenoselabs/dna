// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal readonly struct AssetBundleHeader
{
    public int Version { get; init; }

    public int AssetCount { get; init; }

    public int PathsBytes { get; init; }

    public int Unused { get; init; }
}
