// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Editor;

[PublicAPI]
public struct CollisionOverlay
{
    public bool IsLevelShown;
    public bool AreBoxesShown;
    public bool ArePathsShown;
    public bool AreHitsShown;
    public bool IsGameHidden;

    public readonly bool IsShown => IsLevelShown || AreBoxesShown || ArePathsShown || AreHitsShown;
}
