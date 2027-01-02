// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets;

[PublicAPI]
public readonly struct StudioUiWindowOptions
{
    public Vector2 Position { get; init; }

    public Vector2 Size { get; init; }

    public bool IsFilling { get; init; }

    public bool IsFollowingEnd { get; init; }
}
