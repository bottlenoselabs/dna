// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct WorldFile
{
    private MemoryBudget _budget;
    private MemoryAllocator _allocator;
    private StringBounded _path;

    public readonly bool IsAlive => _path.IsAlive;

    public static void Create(StringSpan path, out WorldFile file)
    {
        file = default;
        file._budget = MemoryBudget.Create("World file"u8, long.MaxValue, isMeasured: false);
        file._allocator = Memory.CreateAllocator(file._budget, "World file"u8);
        file._path = StringBounded.Create(file._allocator, path.Length);
        _ = file._path.Append(path);
    }

    public readonly Result Write(long frame)
    {
        var worlds = ArrayFrozen.Create<World>(_allocator, WorldList.Count);
        var count = WorldList.Read(worlds.AsSpan());
        var text = ArrayDynamic.Create<byte>(_allocator);
        Span<byte> line = stackalloc byte[64];
        var length = Strings.Format(line, "Frame {0}\n"u8, 1, frame, default, default, default, out _);
        _ = text.AddRange(line[..length]);
        foreach (var world in worlds.AsSpan()[..count])
        {
            world.WriteText(text);
        }

        var written = File.Replace(FileFolder.System, _path, text.AsSpan());
        text.Destroy();
        worlds.Destroy();
        return written.IsError ? written.Error : Result.Success;
    }

    public void Destroy()
    {
        _path.Destroy();
        _allocator.Destroy();
        if (_budget.IsAlive)
        {
            _budget.Destroy();
        }

        this = default;
    }
}
