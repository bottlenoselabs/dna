// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal static class BlockKinds
{
    public static void Set()
    {
        DevUi.SetBlockKind("CellsStep"u8, "Cells"u8);
        DevUi.SetBlockKind("WindStep"u8, "Wind"u8);
        DevUi.SetBlockKind("AirFlowStep"u8, "Wind"u8);
        DevUi.SetBlockKind("Blowing"u8, "Wind"u8);
        DevUi.SetBlockKind("GrazersStep"u8, "Animals"u8);
        DevUi.SetBlockKind("GrazingStep"u8, "Animals"u8);
        DevUi.SetBlockKind("Eating"u8, "Animals"u8);
        DevUi.SetBlockKind("Fates"u8, "Animals"u8);
        DevUi.SetBlockKind("Hunting"u8, "Animals"u8);
        DevUi.SetBlockKind("Counting"u8, "Animals"u8);
        DevUi.SetBlockKind("Image"u8, "Image"u8);
        DevUi.SetBlockKind("Ui"u8, "Ui"u8);
        DevUi.SetBlockKind("DevUi"u8, "Ui"u8);
        DevUi.SetBlockKind("State hash"u8, "State"u8);
    }
}
