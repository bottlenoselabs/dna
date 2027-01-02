// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Studio;

internal struct GameWorldList
{
    private const int MaximumWorldCount = 16;
    private const int MaximumSystemCount = 256;
    private const int MaximumSingletonCount = 256;
    private const int MaximumTableCount = 256;
    private const int MaximumTextBytes = 32 * 1024;

    public ArrayBounded<GameWorldSummary> Worlds;
    public ArrayBounded<GameNamedItem> Systems;
    public ArrayBounded<GameNamedItem> Singletons;
    public ArrayBounded<GameNamedItem> Tables;
    public StringBounded Text;

    public readonly bool IsAlive =>
        Worlds.IsAlive
        && Systems.IsAlive
        && Singletons.IsAlive
        && Tables.IsAlive
        && Text.IsAlive;

    public static GameWorldList Create()
    {
        return new GameWorldList
        {
            Worlds = ArrayBounded.Create<GameWorldSummary>(Memory.Allocator, MaximumWorldCount),
            Systems = ArrayBounded.Create<GameNamedItem>(Memory.Allocator, MaximumSystemCount),
            Singletons = ArrayBounded.Create<GameNamedItem>(Memory.Allocator, MaximumSingletonCount),
            Tables = ArrayBounded.Create<GameNamedItem>(Memory.Allocator, MaximumTableCount),
            Text = StringBounded.Create(Memory.Allocator, MaximumTextBytes)
        };
    }

    public void Clear()
    {
        Worlds.Clear();
        Systems.Clear();
        Singletons.Clear();
        Tables.Clear();
        Text.Clear();
    }

    [UnscopedRef]
    public readonly StringSpan GetText(int offset, int length)
    {
        return Text.AsUtf8().Slice(offset, length);
    }

    public void Destroy()
    {
        Text.Destroy();
        Tables.Destroy();
        Singletons.Destroy();
        Systems.Destroy();
        Worlds.Destroy();
        this = default;
    }
}
