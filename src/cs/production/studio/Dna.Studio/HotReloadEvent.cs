// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct HotReloadEvent
{
    public LocalTime Time;
    public HotReloadEventKind Kind;
    public int AssetOffset;
    public int AssetLength;
    public int ErrorOffset;
    public int ErrorLength;
    public int Milliseconds;
}
