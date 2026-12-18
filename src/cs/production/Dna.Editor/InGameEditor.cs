// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public static partial class InGameEditor
{
    private const int TextCapacity = 2048;
    private const int LabelCapacity = 256;

    private static StringFixed _text;
    private static StringFixed _label;
    private static bool _isShown;

    public static bool IsShown => _isShown;

    public static Result Initialize()
    {
        if (!Memory.IsInitialized)
        {
            return new Error(ErrorCode.NotInitialized, "Initialize the memory before the in-game editor."u8);
        }

        _text = StringFixed.Create(Memory.Allocator, TextCapacity);
        _label = StringFixed.Create(Memory.Allocator, LabelCapacity);
        _allocators = Memory.Allocator.Allocate<MemoryAllocatorStatistics>(MaximumAllocatorCount);
        _worlds = Memory.Allocator.Allocate<World>(MaximumWorldCount);
        _firstEntities = Memory.Allocator.Allocate<int>(MaximumWorldCount);
        if (!_text.IsAlive || !_label.IsAlive || _allocators.IsEmpty || _worlds.IsEmpty || _firstEntities.IsEmpty)
        {
            Shutdown();
            return new Error(ErrorCode.OutOfMemory, "There's no memory left for the in-game editor."u8);
        }

        _firstEntities.AsSpan<int>().Clear();

        return Result.Success;
    }

    public static void Shutdown()
    {
        _text.Destroy();
        _text = default;
        _label.Destroy();
        _label = default;
        Memory.Allocator.Free(_allocators);
        _allocators = default;
        Memory.Allocator.Free(_worlds);
        _worlds = default;
        Memory.Allocator.Free(_firstEntities);
        _firstEntities = default;
        _isShown = false;
    }

    public static bool HandleEvent(in InputEvent inputEvent)
    {
        if (inputEvent.Type != InputEventType.KeyDown || inputEvent.Key != Key.F1)
        {
            return false;
        }

        _isShown = !_isShown;
        return true;
    }

    public static bool Begin(in UiWindowOptions options)
    {
        return _isShown && _text.IsAlive && Ui.BeginWindow("Editor (F1)"u8, options);
    }

    public static void End()
    {
        Ui.EndWindow();
    }
}
