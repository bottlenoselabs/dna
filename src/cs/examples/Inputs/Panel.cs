// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Inputs;

internal static class Panel
{
    private const float CornerRadius = 8;
    private const float Padding = 12;
    private const float TitleHeight = 28;

    public static Vector2 Draw(in UiRectangle rectangle, StringSpan title)
    {
        Ui.AddRectangle(rectangle, Ui.Colors.BackgroundPanel, new UiRectangleOptions { Corners = UiCorners.CreateRound(CornerRadius) });
        var titlePosition = rectangle.Position + new Vector2(Padding);
        Ui.AddText(
            titlePosition,
            title,
            UiTextStyle.LabelStrong,
            Ui.Colors.Text);
        return titlePosition + new Vector2(0, TitleHeight);
    }

    public static void DrawButton(
        in UiRectangle rectangle,
        in UiCorners corners,
        StringSpan label,
        bool isOn)
    {
        var options = new UiRectangleOptions
        {
            Corners = corners,
            BorderColor = Ui.Colors.Divider,
            BorderWidth = 1
        };
        Ui.AddRectangle(rectangle, isOn ? Ui.Colors.Accent : Ui.Colors.BackgroundRaised, options);
        var labelPosition = rectangle.Position + ((rectangle.Size - Ui.MeasureText(label)) / 2);
        Ui.AddText(labelPosition, label, isOn ? Ui.Colors.OnAccent : Ui.Colors.Text);
    }
}
