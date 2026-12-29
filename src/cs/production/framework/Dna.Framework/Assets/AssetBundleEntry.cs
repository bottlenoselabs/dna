// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal readonly struct AssetBundleEntry
{
    public readonly long Start;
    public readonly long SizeBytes;
    public readonly int PathStart;
    public readonly int PathBytes;
}
