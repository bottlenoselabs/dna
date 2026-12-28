// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS.Editor;

internal static class ViewWindow
{
    public static void Show(Plugin editor, ref View view)
    {
        if (!editor.BeginWindow("Planet"u8))
        {
            return;
        }

        _ = Ui.Checkbox("Temperature (T)"u8, ref view.IsTemperatureShown);
        if (view.IsTemperatureShown)
        {
            Ui.Text("Blue -30 °C  white 0 °C  red 30 °C"u8);
        }

        _ = Ui.Checkbox("Clouds (C)"u8, ref view.AreCloudsShown);
        _ = Ui.Checkbox("Wind (W)"u8, ref view.IsWindShown);
        if (view.IsWindShown)
        {
            Ui.Text("Each arrow: a day of wind"u8);
        }

        _ = Ui.Checkbox("Grazers (G)"u8, ref view.AreGrazersShown);
        if (view.AreGrazersShown)
        {
            Ui.Text("Each dot: a herd of grazers"u8);
            Ui.Text("Red: hungry today"u8);
            Ui.Text("Large and dark: a pack of hunters"u8);
        }

        editor.EndWindow();
    }
}
