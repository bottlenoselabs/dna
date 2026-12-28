// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[AllowCopy]
internal struct AnimationClipState
{
    public ArrayFrozen<AnimationTrackState> Tracks;
    public ArrayFrozen<AnimationKey> Keys;
    public ArrayFrozen<byte> Names;
    public ArrayFrozen<byte> Path;
    public ulong CookedHash;
    public ulong RawHash;
    public float DurationSeconds;
    public bool IsLooping;
    public bool IsChanged;
}
