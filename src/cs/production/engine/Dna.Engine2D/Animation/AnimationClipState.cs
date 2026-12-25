// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

internal struct AnimationClipState
{
    public int FirstTrack;
    public int TrackCount;
    public int FirstPathByte;
    public int PathBytes;
    public ulong CookedHash;
    public ulong RawHash;
    public float DurationSeconds;
    public bool IsLooping;
    public bool IsChanged;
}
