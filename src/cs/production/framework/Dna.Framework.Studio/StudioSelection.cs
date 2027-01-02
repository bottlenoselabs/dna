// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class StudioSelection
{
    private const int AnswerCapacity = 64;

    private static StudioSelectionState* _state;

    public static Entity Entity
    {
        get
        {
            ref readonly var state = ref State;
            return state.World.TryGetRow(state.Entity, out _, out _) ? state.Entity : default;
        }
    }

    private static ref StudioSelectionState State
    {
        get
        {
            unsafe
            {
                if (_state == null)
                {
                    _state = Memory.GetSharedState<StudioSelectionState>("StudioSelection"u8, out _);
                }

                return ref *_state;
            }
        }
    }

    public static void Select(World world, Entity entity)
    {
        ref var state = ref State;
        state.World = world;
        state.Entity = entity;

        var answer = Memory.LocalStack.CreateStringBounded(AnswerCapacity);
        WriteAnswer(answer);
        _ = StudioConnection.Write(answer.AsUtf8());
        answer.Destroy();
    }

    public static bool TryTakeClick(out Vector2 position)
    {
        ref var state = ref State;
        position = state.ClickPosition;
        var isClicked = state.IsClicked;
        state.IsClicked = false;
        return isClicked;
    }

    public static bool TryTakeShow(out Entity entity)
    {
        ref var state = ref State;
        entity = state.IsShowAsked ? Entity : default;
        state.IsShowAsked = false;
        return !entity.IsNone;
    }

    public static void AddOutline(
        Vector2 topLeft,
        Vector2 bottomRight,
        in GpuViewport gameArea)
    {
        ref readonly var settings = ref Ui.FrameSettings;
        var middle = (topLeft + bottomRight) / (2 * Ui.Scale);
        var inside = Vector2.Max((bottomRight - topLeft) / Ui.Scale, new Vector2(settings.Space2));
        var size = inside + new Vector2(settings.FocusWidth * 2);
        var outline = new UiRectangle
        {
            Position = middle - (size / 2),
            Size = size
        };
        var options = new UiRectangleOptions
        {
            BorderWidth = settings.FocusWidth,
            BorderColor = settings.Colors.Accent
        };
        var shownArea = new UiRectangle
        {
            Position = gameArea.Position / Ui.Scale,
            Size = gameArea.Size / Ui.Scale
        };
        Ui.PushClip(shownArea);
        Ui.AddRectangle(outline, default, options);
        Ui.PopClip();
    }

    internal static void ReadClick(ReadOnlySpan<byte> text)
    {
        var acrossLength = Utf8.ReadInteger(text, out int across);
        var rest = text[acrossLength..];
        if (acrossLength == 0 || !rest.StartsWith(" "u8))
        {
            return;
        }

        rest = rest[1..];
        var downLength = Utf8.ReadInteger(rest, out int down);
        if (downLength == 0 || downLength != rest.Length)
        {
            return;
        }

        ref var state = ref State;
        state.ClickPosition = new Vector2(across, down);
        state.IsClicked = true;
    }

    internal static void AskToShow()
    {
        State.IsShowAsked = true;
    }

    internal static void Update(in StepClock clock)
    {
        State.IsShowAsked &= clock.IsPaused;
    }

    internal static void Clear()
    {
        State = default;
    }

    internal static bool ClearIfGone()
    {
        var isGone = !State.Entity.IsNone && Entity.IsNone;
        if (isGone)
        {
            Select(default, default);
        }

        return isGone;
    }

    internal static void WriteAnswer(StringBounded answer)
    {
        var entity = Entity;
        if (WorldList.TryGetIndex(entity, out var world))
        {
            _ = answer.AppendFormat(
                "\nent selected\t{0}\t{1}\t{2}\n"u8,
                world,
                entity.Slot,
                entity.Generation);
        }
        else
        {
            _ = answer.Append("\nent selected\n"u8);
        }
    }
}
