// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets;

public static partial class StudioUi
{
    private const float SpinnerRadius = 6;
    private const float SpinnerLineWidth = 2;
    private const int SpinnerDotCount = 13;
    private const float SpinnerArcAngle = MathF.PI / 2;
    private const float ProgressBarHeight = 4;
    private const float ProgressBarFillWidth = 0.35f;
    private const float StillProgressBarOpacity = 0.5f;

    private static readonly TimeSpan SpinnerTurn = TimeSpan.FromSeconds(0.9);
    private static readonly TimeSpan ProgressBarSlide = TimeSpan.FromSeconds(1.4);

    public static void Spinner(StringSpan utf8)
    {
        var textLeft = Sizes.Icon + Sizes.Space1;
        var width = textLeft + Ui.MeasureText(utf8).X;
        if (!TryPlaceItem(new Vector2(width, UiTextStyles.LabelLineHeight), out var item))
        {
            return;
        }

        AddSpinner(item.Position + new Vector2(Sizes.Icon / 2, UiTextStyles.LabelLineHeight / 2));
        var textTop = (UiTextStyles.LabelLineHeight - UiTextStyles.LabelHeight) / 2;
        Ui.AddText(item.Position + new Vector2(textLeft, textTop), utf8, Ui.Colors.TextMuted);
    }

    public static void ProgressBar()
    {
        ref var layout = ref GetLayout(ref State);
        if (!TryPlaceItem(new Vector2(layout.ContentWidth - layout.Indent, ProgressBarHeight), out var track))
        {
            return;
        }

        AddRoundRectangle(track, Sizes.RadiusSmall, Ui.Colors.Divider);
        if (Ui.State.IsMotionReduced)
        {
            var stillColor = Ui.Colors.Accent.WithOpacity(Ui.Colors.Accent.Opacity * StillProgressBarOpacity);
            AddRoundRectangle(track, Sizes.RadiusSmall, stillColor);
            return;
        }

        var fillLeft = (GetMotion(ProgressBarSlide) * (1 + ProgressBarFillWidth)) - ProgressBarFillWidth;
        var left = Math.Max(fillLeft, 0) * track.Size.X;
        var right = Math.Min(fillLeft + ProgressBarFillWidth, 1) * track.Size.X;
        var fill = new UiRectangle
        {
            Position = track.Position + new Vector2(left, 0),
            Size = new Vector2(right - left, ProgressBarHeight)
        };
        AddRoundRectangle(fill, Sizes.RadiusSmall, Ui.Colors.Accent);
    }

    private static void AddSpinner(Vector2 center)
    {
        var ringRadius = SpinnerRadius + (SpinnerLineWidth / 2);
        var ring = new UiRectangle
        {
            Position = center - new Vector2(ringRadius),
            Size = new Vector2(ringRadius * 2)
        };
        var ringOptions = new UiRectangleOptions
        {
            Corners = UiCorners.CreateRound(ringRadius),
            BorderWidth = SpinnerLineWidth,
            BorderColor = Ui.Colors.Divider
        };
        Ui.AddRectangle(ring, default, ringOptions);

        var firstAngle = Ui.State.IsMotionReduced ? 0 : GetMotion(SpinnerTurn) * MathF.Tau;
        for (var i = 0; i < SpinnerDotCount; i++)
        {
            var angle = firstAngle + (SpinnerArcAngle * i / (SpinnerDotCount - 1));
            var (sine, cosine) = Maths.SinCos(angle);
            var centerToDot = new Vector2(sine, -cosine) * SpinnerRadius;
            var dot = new UiRectangle
            {
                Position = center + centerToDot - new Vector2(SpinnerLineWidth / 2),
                Size = new Vector2(SpinnerLineWidth)
            };
            AddRoundRectangle(dot, SpinnerLineWidth / 2, Ui.Colors.Accent);
        }
    }

    private static float GetMotion(TimeSpan duration)
    {
        return (float)(Ui.State.Time.Ticks % duration.Ticks) / duration.Ticks;
    }
}
