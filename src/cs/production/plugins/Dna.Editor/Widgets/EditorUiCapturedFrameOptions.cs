// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

[PublicAPI]
public readonly ref struct EditorUiCapturedFrameOptions
{
    public StringSpan Time { get; init; }

    public StringSpan Facts { get; init; }

    public float PictureHeight { get; init; }

    public int IconButtonCount { get; init; }
}
