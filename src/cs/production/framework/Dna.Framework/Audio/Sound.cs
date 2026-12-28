// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[NotState]
public readonly struct Sound
{
    private readonly Id<SoundState> _id;

    internal Sound(Id<SoundState> id)
    {
        _id = id;
    }

    public bool IsAlive => Audio.IsAlive(_id);

    internal Id<SoundState> Id => _id;

    public static Result<Sound> ReadFromFile(ReadOnlySpan<byte> path)
    {
        var file = Files.Open(FileFolder.Assets, path);
        var read = file.ReadAll(Memory.Allocator, out var block);
        file.Close();
        if (read.IsError)
        {
            return read.Error;
        }

        var created = Audio.CreateSound(path, block.IsEmpty ? default : block.Bytes);
        Memory.Allocator.Free(block);
        return created.IsError ? created.Error : created.Value;
    }

    public void Destroy()
    {
        Audio.DestroySound(_id);
    }
}
