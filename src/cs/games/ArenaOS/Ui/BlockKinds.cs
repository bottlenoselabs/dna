// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class BlockKinds
{
    public static void Set()
    {
        DevUi.SetBlockKind("MoveCharacters"u8, "Characters"u8);
        DevUi.SetBlockKind("AnimateCharacters"u8, "Characters"u8);
        DevUi.SetBlockKind("AnimationPosing"u8, "Characters"u8);
        DevUi.SetBlockKind("NpcBehavior"u8, "Enemies"u8);
        DevUi.SetBlockKind("Chasing"u8, "Enemies"u8);
        DevUi.SetBlockKind("NpcSpawn"u8, "Enemies"u8);
        DevUi.SetBlockKind("Crowding"u8, "Enemies"u8);
        DevUi.SetBlockKind("Shooting"u8, "Bullets"u8);
        DevUi.SetBlockKind("Bullets"u8, "Bullets"u8);
        DevUi.SetBlockKind("BulletHits"u8, "Bullets"u8);
        DevUi.SetBlockKind("Storming"u8, "Bullets"u8);
        DevUi.SetBlockKind("CollisionDetectionBroadphase"u8, "Collision"u8);
        DevUi.SetBlockKind("CollisionDetectionNarrowphase"u8, "Collision"u8);
        DevUi.SetBlockKind("CollisionHitsGathering"u8, "Collision"u8);
        DevUi.SetBlockKind("Effects"u8, "Effects"u8);
        DevUi.SetBlockKind("SpriteAnimating"u8, "Effects"u8);
        DevUi.SetBlockKind("ParticleMoving"u8, "Effects"u8);
        DevUi.SetBlockKind("Sprites"u8, "Drawing"u8);
        DevUi.SetBlockKind("Draw order"u8, "Drawing"u8);
        DevUi.SetBlockKind("Tile maps"u8, "Drawing"u8);
        DevUi.SetBlockKind("WorldTransformAdding"u8, "Transforms"u8);
        DevUi.SetBlockKind("WorldTransformUpdating"u8, "Transforms"u8);
        DevUi.SetBlockKind("WorldTransformKeeping"u8, "Transforms"u8);
    }
}
