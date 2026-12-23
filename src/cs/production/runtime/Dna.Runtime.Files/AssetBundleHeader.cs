// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

internal readonly struct AssetBundleHeader
{
    public readonly int Version;
    public readonly int AssetCount;
    public readonly int PathsBytes;
    public readonly int Unused;
}
