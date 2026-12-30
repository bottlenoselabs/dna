// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS.Editor;

internal static class HistoryWindow
{
    private static readonly Vector2 PlotSize = new(178, 48);

    public static void Show(Plugin editor, in History history)
    {
        if (!editor.BeginWindow("Last 2 years"u8))
        {
            return;
        }

        var options = new StudioUiPlotOptions { Size = PlotSize };
        StudioUi.Plot(
            "Average °C"u8,
            history.Temperatures,
            options);
        StudioUi.Plot(
            "Ice %"u8,
            history.PercentsOfIce,
            options);
        StudioUi.Plot(
            "Clouds %"u8,
            history.PercentsOfClouds,
            options);
        StudioUi.Plot(
            "Plants %"u8,
            history.PercentsOfLandWithPlants,
            options);
        StudioUi.Plot(
            "Grazers"u8,
            history.Grazers,
            options);
        StudioUi.Plot(
            "Hunters"u8,
            history.Hunters,
            options);
        StudioUi.Plot(
            "CO₂ %"u8,
            history.PercentsOfCarbonDioxide,
            options);
        StudioUi.Plot(
            "O₂ %"u8,
            history.PercentsOfOxygen,
            options);
        editor.EndWindow();
    }
}
