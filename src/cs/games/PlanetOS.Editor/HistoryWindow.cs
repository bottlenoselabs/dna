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

        var options = new UiPlotOptions { Size = PlotSize };
        Ui.Plot(
            "Average °C"u8,
            history.Temperatures,
            options);
        Ui.Plot(
            "Ice %"u8,
            history.PercentsOfIce,
            options);
        Ui.Plot(
            "Clouds %"u8,
            history.PercentsOfClouds,
            options);
        Ui.Plot(
            "Plants %"u8,
            history.PercentsOfLandWithPlants,
            options);
        Ui.Plot(
            "Grazers"u8,
            history.Grazers,
            options);
        Ui.Plot(
            "Hunters"u8,
            history.Hunters,
            options);
        Ui.Plot(
            "CO₂ %"u8,
            history.PercentsOfCarbonDioxide,
            options);
        Ui.Plot(
            "O₂ %"u8,
            history.PercentsOfOxygen,
            options);
        editor.EndWindow();
    }
}
