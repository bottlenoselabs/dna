// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Inputs;

internal static class Keyboard
{
    private const float KeySize = 46;
    private const float GapBetweenKeys = 4;
    private const float CornerRadius = 5;

    public static void Draw(in PlayerInput input, Vector2 position)
    {
        if (Input.KeyboardKind == KeyboardKind.Mac)
        {
            MacKeyboard.Draw(input, position);
        }
        else
        {
            WindowsKeyboard.Draw(input, position);
        }
    }

    public static void DrawRow(
        in PlayerInput input,
        Vector2 position,
        Vector2 firstCell,
        ReadOnlySpan<Key> keys)
    {
        var cell = firstCell;
        foreach (var key in keys)
        {
            var sizeInCells = GetSizeInCells(key);
            var rectangle = new UiRectangle
            {
                Position = position + (cell * KeySize),
                Size = (sizeInCells * KeySize) - new Vector2(GapBetweenKeys)
            };
            Panel.DrawButton(
                rectangle,
                UiCorners.CreateRound(CornerRadius),
                Input.KeyboardKind == KeyboardKind.Mac ? MacKeyNames.Get(key) : KeyNames.Get(key),
                input.IsLit(key));
            cell.X += sizeInCells.X;
        }
    }

    private static Vector2 GetSizeInCells(Key key)
    {
        return Input.KeyboardKind == KeyboardKind.Mac
            ? new Vector2(MacKeyboard.GetWidth(key), MacKeyboard.GetHeight(key))
            : new Vector2(WindowsKeyboard.GetWidth(key), WindowsKeyboard.GetHeight(key));
    }
}
