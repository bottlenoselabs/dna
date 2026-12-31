// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct PngStoredStream
{
    public int Position;
    public int BlockLeft;
    public long RawLeft;
    public uint AdlerA;
    public uint AdlerB;
}
