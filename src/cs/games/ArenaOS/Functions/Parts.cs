// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class Parts
{
    public const int Body = 0;
    public const int Head = 1;
    public const int FrontLeg = 2;
    public const int BackLeg = 3;
    public const int BackArm = 4;
    public const int GunArm = 5;
    public const int FrontShin = 6;
    public const int BackShin = 7;
    public const int Count = 8;
    public const int CellSize = 24;

    public static Vector2 GetSize(int part)
    {
        return part switch
        {
            Body => new Vector2(20, 20),
            Head => new Vector2(18, 14),
            FrontLeg or BackLeg or FrontShin or BackShin => new Vector2(10, 12),
            BackArm => new Vector2(8, 16),
            _ => new Vector2(20, 8)
        };
    }

    public static ReadOnlySpan<byte> GetName(int part)
    {
        return part switch
        {
            Body => "Body"u8,
            Head => "Head"u8,
            FrontLeg => "FrontLeg"u8,
            BackLeg => "BackLeg"u8,
            BackArm => "BackArm"u8,
            GunArm => "GunArm"u8,
            FrontShin => "FrontShin"u8,
            _ => "BackShin"u8
        };
    }

    public static Entity Create(
        World world,
        Entity character,
        GpuTexture sheet)
    {
        _ = Create(world, character, sheet, BackArm, new Vector2(-3, 7), new Vector2(0, 5), -5);
        var backLeg = Create(world, character, sheet, BackLeg, new Vector2(-2, -7), new Vector2(0, 3), -3);
        _ = Create(world, backLeg, sheet, BackShin, new Vector2(0, -4), new Vector2(0, 4), -1);
        var frontLeg = Create(world, character, sheet, FrontLeg, new Vector2(2, -7), new Vector2(0, 3), -1);
        _ = Create(world, frontLeg, sheet, FrontShin, new Vector2(0, -4), new Vector2(0, 4), -1);
        _ = Create(world, character, sheet, Body, new Vector2(0, -7), new Vector2(0, -8), 0);
        _ = Create(world, character, sheet, Head, new Vector2(0, 12), new Vector2(0, -5), 1);
        return Create(world, character, sheet, GunArm, new Vector2(2, 6), new Vector2(-7, 0), 2).Add<GunArm>();
    }

    private static Entity Create(
        World world,
        Entity parent,
        GpuTexture sheet,
        int part,
        Vector2 joint,
        Vector2 pivot,
        int depth)
    {
        var clip = world.Get<CharacterClips>().Idle;
        if (!world.Get<AnimationClips>().TryFindTrack(clip, GetName(part), out var track))
        {
            Checks.Fail("A character's clips have no track named '{0}'."u8, GetName(part));
        }

        var animationPart = new AnimationPart
        {
            Track = track,
            Joint = joint,
            Pivot = pivot
        };
        var sprite = Sprite.Create(sheet, new Vector2(part * CellSize, 0), new Vector2(CellSize));
        return world.CreateEntity()
            .Set(Transform.Identity with { Depth = depth })
            .Set(sprite)
            .Set(animationPart)
            .Add<ChildOf>(parent);
    }
}
