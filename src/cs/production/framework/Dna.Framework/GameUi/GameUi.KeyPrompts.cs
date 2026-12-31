// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class GameUi
{
    private const float KeySize = 40;
    private const float KeyPaddingX = 10;
    private const float KeyBorderWidth = 2;
    private const float KeyRadius = 6;
    private const float KeyGap = 12;
    private const float KeySpacing = 40;
    private const float KeyTextScale = 20f / 24;
    private const float PlatePadding = 16;

    private static StringSpan MoveKeys => "↑↓"u8;

    private static StringSpan ChangeKeys => "←→"u8;

    private static StringSpan ConfirmKey => "Enter"u8;

    private static StringSpan BackKey => "Esc"u8;

    private static StringSpan PreviousKey => "Q"u8;

    private static StringSpan NextKey => "E"u8;

    public static void KeyPrompt(
        Vector2 center,
        StringSpan key,
        StringSpan verb)
    {
        ref var state = ref Ui.State;
        if (Ui.IsInLayer || !state.Clips.IsEmpty)
        {
            Checks.Fail("GameUi.KeyPrompt goes outside any window, menu, game screen or Ui.PushClip."u8);
            return;
        }

        var uiScale = state.Scale;
        state.Scale = GetScale(ref state);
        var size = new Vector2(GetKeyWidth(key) + KeyGap + Ui.MeasureText(verb, UiTextStyle.GameLabel).X, KeySize);
        var topLeft = (center * uiScale / state.Scale) - (size / 2);
        AddPlate(topLeft, size);
        AddKey(
            ref topLeft,
            key,
            verb,
            Ui.Colors.Text);
        state.Scale = uiScale;
    }

    private static void AddPlate(Vector2 contentTopLeft, Vector2 contentSize)
    {
        var plate = new UiRectangle
        {
            Position = contentTopLeft - new Vector2(PlatePadding),
            Size = contentSize + new Vector2(PlatePadding * 2)
        };
        var options = new UiRectangleOptions { Corners = UiCorners.CreateRound(Radius) };
        Ui.AddRectangle(plate, GetScrimColor(1), options);
    }

    private static float GetKeyWidth(StringSpan key)
    {
        var textWidth = Ui.MeasureText(key, UiTextStyle.GameValue).X * KeyTextScale;
        return Math.Max(KeySize, textWidth + ((KeyPaddingX + KeyBorderWidth) * 2));
    }

    private static void AddKey(
        ref Vector2 position,
        StringSpan key,
        StringSpan verb,
        ColorSrgb color)
    {
        var verbSize = Ui.MeasureText(verb, UiTextStyle.GameLabel);
        var verbLeft = AddKeyCap(position, key, color) + KeyGap;
        Ui.AddText(
            position + new Vector2(verbLeft, (KeySize - verbSize.Y) / 2),
            verb,
            UiTextStyle.GameLabel,
            color);
        position.X += verbLeft + verbSize.X + KeySpacing;
    }

    private static float AddKeyCap(
        Vector2 position,
        StringSpan key,
        ColorSrgb color)
    {
        var keySize = Ui.MeasureText(key, UiTextStyle.GameValue) * KeyTextScale;
        var cap = new UiRectangle
        {
            Position = position,
            Size = new Vector2(GetKeyWidth(key), KeySize)
        };
        var options = new UiRectangleOptions
        {
            Corners = UiCorners.CreateRound(KeyRadius),
            BorderWidth = KeyBorderWidth,
            BorderColor = color
        };
        Ui.AddRectangle(cap, color with { A = 0 }, options);
        Ui.AddText(
            cap.Position + ((cap.Size - keySize) / 2),
            key,
            UiTextStyle.GameValue,
            KeyTextScale,
            color);
        return cap.Size.X;
    }
}
