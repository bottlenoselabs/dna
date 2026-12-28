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
        while (TryTakeName(ref remaining, ref id))
        {
            if (remaining.IsEmpty)
            {
                return true;
            }

            if (!remaining.StartsWith(NameSeparator))
            {
                return false;
            }

            remaining = remaining[NameSeparator.Length..];
        }

        return false;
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
        position = new Vector2(MathF.Floor(center.X), MathF.Floor(center.Y));
        var isVisible = wanted.FrameCount == state.FrameCount && wanted.Rectangle.Size.X > 0 && wanted.Rectangle.Size.Y > 0;
        return isVisible && FindWindowIdAt(center / state.Scale, state.FrameCount) == wanted.WindowId;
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
        var visible = state.Clips.IsEmpty ? rectangle : Intersect(rectangle, state.Clips[^1]);
        state.Wanted.Rectangle = new UiRectangle
        {
            Position = visible.Position * state.Scale,
            Size = visible.Size * state.Scale
        };
    }

    private static bool TryTakeName(ref ReadOnlySpan<byte> names, ref uint id)
    {
        var isNumber = names.StartsWith((byte)'[');
        if (!isNumber && !names.StartsWith((byte)'"'))
        {
            return false;
        }

        var length = names[1..].IndexOf(isNumber ? (byte)']' : (byte)'"');
        if (length < 1)
        {
            return false;
        }

        var name = names.Slice(1, length);
        names = names[(length + 2)..];
        if (!isNumber)
        {
            id = Hash(id, name);
            return true;
        }

        var isRead = Utf8.ReadInteger(name, out int number) == length;
        id = HashNumber(id, number);
        return isRead;
    }
}
