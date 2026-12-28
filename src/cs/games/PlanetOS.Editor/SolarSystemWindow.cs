// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS.Editor;

internal static class SolarSystemWindow
{
    public static void Show(Plugin editor, World world)
    {
        if (!editor.BeginWindow("Solar system"u8))
        {
            return;
        }

        var orbits = world.Query<Orbit>();
        EditorUi.Text("{0} planets"u8, orbits.Without<ChildOf>().Count);
        EditorUi.Text("{0} moons"u8, orbits.With<ChildOf>().Count);
        if (EditorUi.Button("New solar system"u8))
        {
            SolarSystemFunctions.Replace(world);
        }

        EditorUi.Tooltip("Makes another sun, planets and moons around the same living planet"u8);
        editor.EndWindow();
    }
}
