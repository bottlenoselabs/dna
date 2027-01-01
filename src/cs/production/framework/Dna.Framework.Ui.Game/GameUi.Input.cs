// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class GameUi
{
    private static void TakeInput(ref UiState state)
    {
        state.Keys = default;
        state.IsRepeatIgnored = true;
        state.Layers[state.LayerIndex].IsCancelled = false;
        state.IsPressed = false;
        state.IsReleased = false;
        state.HeldId = 0;
        Screen.TabToChooseId = 0;
    }
}
