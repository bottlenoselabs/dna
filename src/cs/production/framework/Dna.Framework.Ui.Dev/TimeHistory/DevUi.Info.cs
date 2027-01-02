// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework;

public static partial class DevUi
{
    private const float InfoHeight = (UiTextStyles.LabelLineHeight * 2) + (UiSizes.Space1 * 2);
    private const float HintsHeight = KeySize + (UiSizes.Space1 * 2);
    private const float KeySize = 16;

    private static void AddInfo(ref UiState state, in DevUiTimeHistoryLayout layout)
    {
        if (layout.InfoHeight == 0)
        {
            return;
        }

        var top = layout.Tracks.Position.Y + layout.Tracks.Size.Y + TimesHeight;
        AddRowLine(layout.Window, top);
        var textTop = UiSizes.Space1 + ((UiTextStyles.LabelLineHeight - UiTextStyles.LabelHeight) / 2);
        var position = new Vector2(layout.Window.Position.X + UiSizes.Space2, top + textTop);
        PushRowClip(layout.Window, top, layout.InfoHeight);
        if (State.TimeHistory.IsBlockSelected)
        {
            AddSelectedBlock(ref state, layout, position);
        }
        else if (State.TimeHistory.IsAnythingSelected)
        {
            AddSelectedStage(ref state, layout, position);
        }
        else
        {
            AddTimeToAnImage(ref state, ref position);
            var howToSelect = Ui.IsGamepadUsed ? "No block selected. Move with the D-pad to choose one."u8 : "No block selected. Move with the arrow keys to choose one."u8;
            AddHeaderText(ref position, howToSelect, UiTextStyle.Value, Ui.Colors.TextMuted);
        }

        Ui.PopClip();
    }

    private static void AddSelectedBlock(
        ref UiState state,
        in DevUiTimeHistoryLayout layout,
        Vector2 position)
    {
        ref var timeHistory = ref State.TimeHistory;
        ref readonly var selected = ref GetSelected(timeHistory);
        var secondLine = position + new Vector2(0, UiTextStyles.LabelLineHeight);
        AddHeaderText(ref position, selected.Name, UiTextStyle.Value, Ui.Colors.Text);

        state.Text.Clear();
        AppendLength(ref state, selected.EndTicks - selected.StartTicks);
        AddHeaderText(ref position, state.Text, UiTextStyle.Value, Ui.Colors.TextMuted);

        state.Text.Clear();
        _ = state.Text.Append("from "u8);
        AppendLength(ref state, Math.Max(selected.StartTicks - layout.StartTicks, 0));
        AddHeaderText(ref position, state.Text, UiTextStyle.Value, Ui.Colors.TextMuted);

        state.Text.Clear();
        _ = state.Text.Append("on "u8);
        AppendThread(ref state, timeHistory.SelectedThread);
        AddHeaderText(ref position, state.Text, UiTextStyle.Value, Ui.Colors.TextMuted);
        if (TryGetKind(selected.Name, out var kind))
        {
            AddHeaderText(ref position, kind, UiTextStyle.Value, Ui.Colors.TextMuted);
        }

        AddBlocksAround(ref secondLine, timeHistory);
        state.Text.Clear();
        _ = state.Text.AppendFormat("{0} with this name in the frame, "u8, timeHistory.SameNameCount);
        AppendLength(ref state, timeHistory.SameNameTicks);
        _ = state.Text.Append(" in all."u8);
        AddHeaderText(ref secondLine, state.Text, UiTextStyle.Value, Ui.Colors.TextMuted);
    }

    private static void AddBlocksAround(ref Vector2 position, in DevUiTimeHistory timeHistory)
    {
        var events = Profiler.GetEvents(timeHistory.FrameNumber, timeHistory.SelectedThread);
        var depth = events[timeHistory.SelectedIndex].Depth;
        if (depth == 0)
        {
            return;
        }

        Span<int> around = stackalloc int[Profiler.MaximumDepth];
        var foundCount = 0;
        for (var i = timeHistory.SelectedIndex + 1; i < events.Length && depth > 0; i++)
        {
            var addedDepth = events[i].Depth;
            if (addedDepth < depth)
            {
                around[foundCount] = i;
                foundCount++;
                depth = addedDepth;
            }
        }

        for (var index = foundCount - 1; index >= 0; index--)
        {
            AddInfoText(ref position, index == foundCount - 1 ? "In "u8 : " / "u8);
            AddInfoText(ref position, events[around[index]].Name);
        }

        if (foundCount > 0)
        {
            AddInfoText(ref position, ". "u8);
        }
    }

    private static void AddInfoText(ref Vector2 position, StringSpan text)
    {
        Ui.AddText(position, text, UiTextStyle.Value, Ui.Colors.TextMuted);
        position.X += Ui.MeasureText(text, UiTextStyle.Value).X;
    }

    private static void AppendThread(ref UiState state, int thread)
    {
        _ = thread == GameThread ? state.Text.Append("Game"u8) : state.Text.AppendFormat("Worker {0}"u8, thread);
    }

    private static void AppendLength(ref UiState state, long ticks)
    {
        const double SmallestInMilliseconds = 0.1;
        const double SmallestWithATenth = 10;
        var microseconds = ticks * MicrosecondsPerSecond / Stopwatch.Frequency;
        var milliseconds = microseconds / MicrosecondsPerMillisecond;
        if (milliseconds < SmallestInMilliseconds)
        {
            _ = state.Text.AppendFormat("{0:F0} µs"u8, microseconds);
            return;
        }

        _ = milliseconds < SmallestWithATenth ? state.Text.AppendFormat("{0:F2} ms"u8, milliseconds) : state.Text.AppendFormat("{0:F1} ms"u8, milliseconds);
    }

    private static void AddHints(in DevUiTimeHistoryLayout layout, in DevUiTimeHistory timeHistory)
    {
        if (layout.HintsHeight == 0)
        {
            return;
        }

        var top = layout.Window.Position.Y + layout.Window.Size.Y - layout.HintsHeight;
        AddRowLine(layout.Window, top);
        PushRowClip(layout.Window, top, layout.HintsHeight);
        var position = new Vector2(layout.Window.Position.X + UiSizes.Space2, top + UiSizes.Space1);
        AddHint(
            ref position,
            "Arrows"u8,
            "D-pad"u8,
            "Move"u8);
        if (timeHistory.IsBlockSelected)
        {
            AddHint(
                ref position,
                "Enter"u8,
                "A"u8,
                timeHistory.IsOnlyThisNameShown ? "Show all names"u8 : "Show this name"u8);
        }

        AddBracketsHint(ref position, "Frame"u8);
        var zoomText = timeHistory.Zoom switch
        {
            DevUiTimeHistoryZoom.Targets => "Zoom: Against the targets"u8,
            DevUiTimeHistoryZoom.CloseUp => "Zoom: Close up"u8,
            _ => "Zoom: Whole frame"u8
        };
        AddHint(
            ref position,
            Input.GetKeyName(Key.Z),
            "X"u8,
            zoomText);
        AddHint(
            ref position,
            Input.GetKeyName(Key.S),
            "Y"u8,
            "Slowest frame"u8);
        AddViewHints(ref position);
        Ui.PopClip();
    }

    private static void PushRowClip(
        in UiRectangle window,
        float top,
        float height)
    {
        var room = new UiRectangle
        {
            Position = new Vector2(window.Position.X, top),
            Size = new Vector2(window.Size.X - UiSizes.Space2, height)
        };
        Ui.PushClip(room);
    }

    private static void AddBracketsHint(ref Vector2 position, StringSpan text)
    {
        ref var keys = ref Ui.State.Text;
        keys.Clear();
        _ = keys.AppendFormat("{0} {1}"u8, Input.GetKeyName(Key.LeftBracket), Input.GetKeyName(Key.RightBracket));
        AddHint(
            ref position,
            keys,
            "LB RB"u8,
            text);
    }

    private static void AddPauseHint(ref Vector2 position)
    {
        AddHint(
            ref position,
            Input.GetKeyName(Key.P),
            "Menu"u8,
            State.Pause.IsGamePaused ? "Resume"u8 : "Pause"u8);
    }

    private static void AddHint(
        ref Vector2 position,
        StringSpan key,
        StringSpan button,
        StringSpan text)
    {
        if (Ui.IsGamepadUsed)
        {
            key = button;
        }

        AddKey(position, key);
        position.X += GetKeyWidth(key) + UiSizes.Space1;
        Ui.AddText(position + new Vector2(0, (KeySize - UiTextStyles.LabelHeight) / 2), text, Ui.Colors.TextMuted);
        position.X += Ui.MeasureText(text).X + UiSizes.Space3;
    }

    private static float GetKeyWidth(StringSpan key)
    {
        return Math.Max(MathF.Ceiling(MeasureKeyText(key)) + (UiSizes.Space1 * 2), KeySize);
    }

    private static float MeasureKeyText(StringSpan key)
    {
        return Ui.MeasureText(key, UiTextStyle.Value).X * CaptionScale;
    }

    private static void AddKey(Vector2 position, StringSpan key)
    {
        var isFaceButton = Ui.IsGamepadUsed && key.Length == 1;
        var cap = new UiRectangle
        {
            Position = position,
            Size = new Vector2(GetKeyWidth(key), KeySize)
        };
        var options = new UiRectangleOptions
        {
            Corners = UiCorners.CreateRound(isFaceButton ? KeySize / 2 : UiSizes.RadiusSmall),
            BorderWidth = UiSizes.BorderWidth,
            BorderColor = Ui.Colors.BorderStrong
        };
        Ui.AddRectangle(cap, default, options);
        var keyTextTop = (KeySize - (UiTextStyles.LabelHeight * CaptionScale)) / 2;
        Ui.AddText(
            cap.Position + new Vector2((cap.Size.X - MeasureKeyText(key)) / 2, keyTextTop),
            key,
            UiTextStyle.Value,
            CaptionScale,
            Ui.Colors.Text);
    }
}
