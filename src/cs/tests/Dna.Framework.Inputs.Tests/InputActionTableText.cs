// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class InputActionTableText
{
    private const int ShownActionCount = 4;

    public static string Get(in InputActionTable table, bool isGamepad)
    {
        var actions = new string[ShownActionCount];
        for (var action = 0; action < ShownActionCount; action++)
        {
            var first = GetName(table.GetControl(action, isGamepad, 0));
            var second = GetName(table.GetControl(action, isGamepad, 1));
            actions[action] = second == "-" ? first : first + " " + second;
        }

        return string.Join(" / ", actions);
    }

    private static string GetName(InputControl control)
    {
        return control.Type switch
        {
            InputControlType.Key => control.Key.ToString(),
            InputControlType.MouseButton => control.MouseButton.ToString(),
            InputControlType.GamepadButton => control.GamepadButton.ToString(),
            _ => "-"
        };
    }
}
