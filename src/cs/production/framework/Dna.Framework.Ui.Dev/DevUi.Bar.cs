// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class DevUi
{
    private static void MeasureFrames(ref DevUiBar bar, ref UiState state)
    {
        var time = state.Time - bar.StartTime;
        if (time < TimePerFrameShown)
        {
            return;
        }

        WriteFrameTime(ref bar, ref state, time.TotalSeconds / (state.FrameCount - bar.StartFrame));
        bar.StartFrame = state.FrameCount;
        bar.StartTime = state.Time;
    }

    private static void WriteFrameTime(
        ref DevUiBar bar,
        ref UiState state,
        double seconds)
    {
        const double MillisecondsPerSecond = 1000;
        var frameRate = Math.Round(1 / seconds);
        state.Text.Clear();
        _ = state.Text.AppendFormat("{0:F1} ms"u8, seconds * MillisecondsPerSecond);
        bar.FrameTimeColor = AppendMissedTarget(ref state, frameRate);
        bar.FrameTime = state.Text.AsUtf8();
        state.Text.Clear();
        _ = state.Text.AppendFormat("{0:F0} FPS"u8, frameRate);
        bar.FrameRate = state.Text.AsUtf8();
    }

    private static Color AppendMissedTarget(ref UiState state, double frameRate)
    {
        if (frameRate >= TargetFrameRate)
        {
            return Ui.Colors.Text;
        }

        var isAcceptable = frameRate >= AcceptableFrameRate;
        _ = state.Text.AppendFormat(", below {0} FPS"u8, isAcceptable ? TargetFrameRate : AcceptableFrameRate);
        return isAcceptable ? Ui.Colors.Warning : Ui.Colors.Error;
    }

    private static void ShowBar(in DevUiBar bar, in GpuViewport gameArea)
    {
        var title = "Debug"u8;
        var key = Ui.IsGamepadUsed ? "L3+R3"u8 : Input.GetKeyName(Key.Grave);
        var width = (UiSizes.Space2 * 3) + Ui.MeasureText(title, UiTextStyle.LabelStrong).X + MeasureBarNumbers(bar) + GetKeyWidth(key);
        var safeWindow = GetSafeWindow(gameArea);
        width = Math.Min(MathF.Ceiling(width), safeWindow.Size.X);
        var window = new UiRectangle
        {
            Position = safeWindow.Position + new Vector2(safeWindow.Size.X - width, 0),
            Size = new Vector2(width, HeaderHeight)
        };
        AddSurface(
            window.Position,
            window.Position + window.Size,
            Ui.Colors.BackgroundRaised,
            UiCorners.CreateRound(UiSizes.RadiusMedium));
        Ui.PushClip(window);
        var position = window.Position + new Vector2(UiSizes.Space2, (HeaderHeight - UiTextStyles.LabelHeight) / 2);
        AddBarText(
            ref position,
            title,
            UiTextStyle.LabelStrong,
            Ui.Colors.Text);
        AddBarNumbers(ref position, bar);
        AddKey(new Vector2(position.X, window.Position.Y + ((HeaderHeight - KeySize) / 2)), key);
        Ui.PopClip();
        AddOutline(window, false);
    }

    private static float MeasureBarNumbers(in DevUiBar bar)
    {
        if (bar.FrameTime.IsEmpty)
        {
            return 0;
        }

        return Ui.MeasureText(bar.FrameTime, UiTextStyle.Value).X + Ui.MeasureText(bar.FrameRate, UiTextStyle.Value).X + (UiSizes.Space2 * 2);
    }

    private static void AddBarNumbers(ref Vector2 position, in DevUiBar bar)
    {
        if (bar.FrameTime.IsEmpty)
        {
            return;
        }

        AddBarText(
            ref position,
            bar.FrameTime,
            UiTextStyle.Value,
            bar.FrameTimeColor);
        AddBarText(
            ref position,
            bar.FrameRate,
            UiTextStyle.Value,
            Ui.Colors.Text);
    }

    private static void AddBarText(
        ref Vector2 position,
        StringSpan text,
        UiTextStyle style,
        Color color)
    {
        Ui.AddText(position, text, style, color);
        position.X += Ui.MeasureText(text, style).X + UiSizes.Space2;
    }
}
