// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal struct Images
{
    public GpuTexture Player { get; private set; }

    public GpuTexture Target { get; private set; }

    public GpuTexture TileSet { get; private set; }

    public GpuTexture Bullet { get; private set; }

    public GpuTexture Flash { get; private set; }

    public GpuTexture Spark { get; private set; }

    public GpuTexture Smoke { get; private set; }

    public GpuTexture Chip { get; private set; }

    public static bool TryRead(out Images images)
    {
        var isRead = true;
        isRead &= TryRead("Characters/Player.texture"u8, out var player);
        isRead &= TryRead("Characters/Target.texture"u8, out var target);
        isRead &= TryRead("TileSet.texture"u8, out var tileSet);
        isRead &= TryRead("Effects/Bullet.texture"u8, out var bullet);
        isRead &= TryRead("Effects/Flash.texture"u8, out var flash);
        isRead &= TryRead("Effects/Spark.texture"u8, out var spark);
        isRead &= TryRead("Effects/Smoke.texture"u8, out var smoke);
        isRead &= TryRead("Effects/Chip.texture"u8, out var chip);
        images = new Images
        {
            Player = player,
            Target = target,
            TileSet = tileSet,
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

    public void Destroy()
    {
        Player.Destroy();
        Target.Destroy();
        TileSet.Destroy();
        Bullet.Destroy();
        Flash.Destroy();
        Spark.Destroy();
        Smoke.Destroy();
        Chip.Destroy();
    }

    private static bool TryRead(ReadOnlySpan<byte> path, out GpuTexture texture)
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
