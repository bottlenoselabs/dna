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
            false,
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

    internal static StringSpan GetKeyText(GameUiAction action)
    {
        var isGamepad = Ui.IsGamepadUsed;
        return action switch
        {
            GameUiAction.Move => isGamepad ? "D-pad"u8 : "↑↓"u8,
            GameUiAction.Change => "←→"u8,
            GameUiAction.Confirm => isGamepad ? "A"u8 : "Enter"u8,
            GameUiAction.Back => isGamepad ? "B"u8 : "Esc"u8,
            GameUiAction.Previous => isGamepad ? "LB"u8 : Input.GetKeyName(Key.Q),
            _ => isGamepad ? "RB"u8 : Input.GetKeyName(Key.E)
        };
    }

    private static bool IsRound(GameUiAction action)
    {
        return Ui.IsGamepadUsed && action is (GameUiAction.Confirm or GameUiAction.Back);
    }

    private static void AddKey(
        ref Vector2 position,
        GameUiAction action,
        StringSpan verb,
        Color color)
    {
        AddKey(
            ref position,
            GetKeyText(action),
            IsRound(action),
            verb,
            color);
    }

    private static void AddKey(
        ref Vector2 position,
        StringSpan key,
        bool isRound,
        StringSpan verb,
        Color color)
    {
        var verbSize = Ui.MeasureText(verb, UiTextStyle.GameLabel);
        var keyWidth = AddKeyCap(
            position,
            key,
            isRound,
            color);
        var verbLeft = keyWidth + KeyGap;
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
        bool isRound,
        Color color)
    {
        var keySize = Ui.MeasureText(key, UiTextStyle.GameValue) * KeyTextScale;
        var cap = new UiRectangle
        {
            Position = position,
            Size = new Vector2(GetKeyWidth(key), KeySize)
        };
        var options = new UiRectangleOptions
        {
            Corners = UiCorners.CreateRound(isRound ? KeySize / 2 : KeyRadius),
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
