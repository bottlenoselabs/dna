// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class GameUi
{
    private const float PanelTextScale = 20f / 24;

    public static void TextPanel(Vector2 topLeft, ReadOnlySpan<byte> utf8)
    {
        ref var state = ref Ui.State;
        if (state.WindowIndex >= 0 || !state.Clips.IsEmpty)
        {
            Checks.Fail("GameUi.TextPanel goes outside any window, menu, game screen or Ui.PushClip."u8);
            return;
        }

        var uiScale = state.Scale;
        state.Scale = GetScale(ref state);
        var size = Ui.MeasureText(utf8, UiTextStyle.GameValue) * PanelTextScale;
        var textTopLeft = (topLeft * uiScale / state.Scale) + new Vector2(PlatePadding);
        AddPlate(textTopLeft, size);
        Ui.AddText(
            textTopLeft,
            utf8,
            UiTextStyle.GameValue,
            PanelTextScale,
            Ui.Colors.Text);
        state.Scale = uiScale;
    }
}
