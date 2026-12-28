// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Editor;

[PublicAPI]
public struct AnimationEditing
{
    internal AnimationClip Clip;
    internal float Seconds;
    internal int Track;
    internal int Key;
    internal bool IsKeySelected;
    internal bool CanSave;
    internal ErrorCode SaveError;
}
