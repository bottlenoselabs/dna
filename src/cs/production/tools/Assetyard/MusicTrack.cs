// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Assetyard;

internal readonly struct MusicTrack
{
    public required List<SoundLayer> Layers { get; init; }

    public required int BeatCount { get; init; }

    public required List<MusicNote> Notes { get; init; }
}
