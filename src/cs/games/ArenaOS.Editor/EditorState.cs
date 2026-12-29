// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS.Editor;

internal partial struct EditorState : IPluginState
{
    public World World;
    public MapEditing Map;
    public AnimationEditing Animation;
    public CollisionOverlay Collision;
    public EditorCamera Camera;
    public SavedWorld Saved;
    public bool HasRawAssets;
}
