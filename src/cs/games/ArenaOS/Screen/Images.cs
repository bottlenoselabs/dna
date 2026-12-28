// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal struct Images
{
    public GpuTexture Player { get; private set; }

    public GpuTexture Enemy { get; private set; }

    public GpuTexture Bullet { get; private set; }

    public GpuTexture Flash { get; private set; }

    public GpuTexture Spark { get; private set; }

    public GpuTexture Smoke { get; private set; }

    public GpuTexture Chip { get; private set; }

    public static bool TryRead(out Images images)
    {
        var isRead = true;
        isRead &= TryRead("characters/player.texture"u8, out var player);
        isRead &= TryRead("characters/enemy.texture"u8, out var enemy);
        isRead &= TryRead("effects/bullet.texture"u8, out var bullet);
        isRead &= TryRead("effects/flash.texture"u8, out var flash);
        isRead &= TryRead("effects/spark.texture"u8, out var spark);
        isRead &= TryRead("effects/smoke.texture"u8, out var smoke);
        isRead &= TryRead("effects/chip.texture"u8, out var chip);
        images = new Images
        {
            Player = player,
            Enemy = enemy,
            Bullet = bullet,
            Flash = flash,
            Spark = spark,
            Smoke = smoke,
            Chip = chip
        };
        if (!isRead)
        {
            images.Destroy();
        }

        return isRead;
    }

    public readonly ArenaImages AddTo(World world)
    {
        return new ArenaImages
        {
            Player = Sprites.AddImage(world, Player),
            Enemy = Sprites.AddImage(world, Enemy),
            Bullet = Sprites.AddImage(world, Bullet),
            Flash = Sprites.AddImage(world, Flash),
            Spark = Sprites.AddImage(world, Spark),
            Smoke = Sprites.AddImage(world, Smoke),
            Chip = Sprites.AddImage(world, Chip)
        };
    }

    public void Destroy()
    {
        Player.Destroy();
        Enemy.Destroy();
        Bullet.Destroy();
        Flash.Destroy();
        Spark.Destroy();
        Smoke.Destroy();
        Chip.Destroy();
    }

    public static bool TryRead(ReadOnlySpan<byte> path, out GpuTexture texture)
    {
        var read = GpuTexture.ReadFromFile(path);
        if (read.TryGetValue(out texture))
        {
            return true;
        }

        Log.Error("The image '{0}' couldn't be read: {1}"u8, path, read.Error);
        return false;
    }
}
