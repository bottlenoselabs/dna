// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private static ReadOnlySpan<byte> NameSeparator => " > "u8;

    internal static bool TryGetNamedId(ReadOnlySpan<byte> names, out uint id)
    {
        id = FirstHash;
        var remaining = names;
        while (true)
        {
            var end = remaining.IndexOf(NameSeparator);
            var name = end < 0 ? remaining : remaining[..end];
            if (name.IsEmpty)
            {
                return false;
            }

            id = TryGetNumber(name, out var number) ? HashNumber(id, number) : Hash(id, name);
            if (end < 0)
            {
                return true;
            }

            remaining = remaining[(end + NameSeparator.Length)..];
        }
    }

    internal static void Want(uint id)
    {
        State.Wanted = new UiWanted { Id = id };
    }

    internal static bool TryGetWantedPosition(out Vector2 position)
    {
        ref var state = ref State;
        ref readonly var wanted = ref state.Wanted;
        var center = wanted.Rectangle.Position + (wanted.Rectangle.Size / 2);
        var pixels = center * state.Scale;
        position = new Vector2(MathF.Floor(pixels.X), MathF.Floor(pixels.Y));
        var isVisible = wanted.FrameCount == state.FrameCount && wanted.Rectangle.Size.X > 0 && wanted.Rectangle.Size.Y > 0;
        return isVisible && FindWindowIdAt(center, state.FrameCount) == wanted.WindowId;
    }

    private static void NoteIfWanted(uint id, in UiRectangle rectangle)
    {
        ref var state = ref State;
        if (id != state.Wanted.Id || state.WindowIndex < 0)
        {
            return;
        }

        state.Wanted.FrameCount = state.FrameCount;
        state.Wanted.WindowId = state.Windows[state.WindowIndex].Id;
        state.Wanted.Rectangle = state.Clips.IsEmpty ? rectangle : Intersect(rectangle, state.Clips[^1]);
    }

    private static bool TryGetNumber(ReadOnlySpan<byte> name, out int number)
    {
        number = 0;
        if (name.Length < 3 || name[0] != (byte)'[' || name[^1] != (byte)']')
        {
            return false;
        }

        var digits = name[1..^1];
        return StringUtf8.ReadInteger(digits, out number) == digits.Length;
    }
}
