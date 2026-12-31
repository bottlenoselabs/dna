// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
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
        return isVisible && FindLayerIdAt(center / state.Scale, state.FrameCount) == wanted.LayerId;
    }

    private static void NoteIfWanted(uint id, in UiRectangle rectangle)
    {
        ref var state = ref State;
        if (id != state.Wanted.Id || state.LayerIndex < 0)
        {
            return;
        }

        state.Wanted.FrameCount = state.FrameCount;
        state.Wanted.LayerId = state.Layers[state.LayerIndex].Id;
        var visible = state.Clips.IsEmpty ? rectangle : Intersect(rectangle, state.Clips[^1]);
        state.Wanted.Rectangle = new UiRectangle
        {
            Position = visible.Position * state.Scale,
            Size = visible.Size * state.Scale
        };
    }
}
