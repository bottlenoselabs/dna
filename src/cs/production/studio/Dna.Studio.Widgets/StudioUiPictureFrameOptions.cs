// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets;

[PublicAPI]
public readonly ref struct StudioUiPictureFrameOptions
{
    public StudioUiPictureState State { get; init; }

    public StringSpan StateNote { get; init; }

    public bool HasControl { get; init; }

    public StringSpan Facts { get; init; }

    public StringSpan EmptyText { get; init; }

    public StringSpan EmptyAction { get; init; }
}
