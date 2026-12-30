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

        _ = StudioUi.Checkbox("Temperature (T)"u8, ref view.IsTemperatureShown);
        if (view.IsTemperatureShown)
        {
            StudioUi.Text("Blue -30 °C  white 0 °C  red 30 °C"u8);
        }

        _ = StudioUi.Checkbox("Clouds (C)"u8, ref view.AreCloudsShown);
        _ = StudioUi.Checkbox("Wind (W)"u8, ref view.IsWindShown);
        if (view.IsWindShown)
        {
            StudioUi.Text("Each arrow: a day of wind"u8);
        }

        _ = StudioUi.Checkbox("Grazers (G)"u8, ref view.AreGrazersShown);
        if (view.AreGrazersShown)
        {
            StudioUi.Text("Each dot: a herd of grazers"u8);
            StudioUi.Text("Red: hungry today"u8);
            StudioUi.Text("Large and dark: a pack of hunters"u8);
        }

        editor.EndWindow();
    }
}
