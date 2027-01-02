// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class InputActionText
{
    public const int MostBytes = InputActionControls.ActionCount * MostLineBytes;

    private const int MostLineBytes = 128;

    private static ReadOnlySpan<byte> TypeNames => "None Key MouseButton GamepadButton"u8;

    public static void Write(in InputActionTable table, StringBounded text)
    {
        for (var action = 0; action < InputActionControls.ActionCount; action++)
        {
            if (!HasControls(table, action))
            {
                continue;
            }

            _ = text.AppendFormat("{0}"u8, action);
            WriteControls(
                table,
                action,
                false,
                text);
            WriteControls(
                table,
                action,
                true,
                text);
            _ = text.Append("\n"u8);
        }
    }

    public static void Read(ref InputActionTable table, ReadOnlySpan<byte> text)
    {
        while (!text.IsEmpty)
        {
            var end = text.IndexOf((byte)'\n');
            var line = end < 0 ? text : text[..end];
            text = end < 0 ? default : text[(end + 1)..];
            ReadLine(ref table, line.TrimEnd((byte)'\r'));
        }
    }

    private static void ReadLine(ref InputActionTable table, ReadOnlySpan<byte> line)
    {
        var word = InputWords.Take(ref line);
        var readLength = Utf8.ReadInteger(word, out int action);
        if (word.IsEmpty || readLength != word.Length || action is < 0 or >= InputActionControls.ActionCount || !HasControls(table, action))
        {
            return;
        }

        var read = default(InputActionTable);
        while (!line.IsEmpty)
        {
            var control = ReadControl(ref line);
            if (control.IsNone || !read.Add(action, control))
            {
                return;
            }
        }

        ChangeIfAny(ref table, read, action, false);
        ChangeIfAny(ref table, read, action, true);
    }

    private static void ChangeIfAny(
        ref InputActionTable table,
        in InputActionTable read,
        int action,
        bool isGamepad)
    {
        var first = read.GetControl(action, isGamepad, 0);
        var second = read.GetControl(action, isGamepad, 1);
        if (!first.IsNone)
        {
            _ = table.Change(action, first);
        }

        if (!second.IsNone)
        {
            table.AddSecond(action, second);
        }
    }

    private static bool HasControls(in InputActionTable table, int action)
    {
        return !table.GetControl(action, false, 0).IsNone || !table.GetControl(action, true, 0).IsNone;
    }

    private static void WriteControls(
        in InputActionTable table,
        int action,
        bool isGamepad,
        StringBounded text)
    {
        for (var i = 0; i < InputActionControls.CountPerDevice; i++)
        {
            var control = table.GetControl(action, isGamepad, i);
            if (!control.IsNone)
            {
                _ = text.Append(" "u8);
                _ = text.Append(InputWords.Get(TypeNames, (int)control.Type));
                _ = text.Append(" "u8);
                _ = text.Append(GetName(control));
            }
        }
    }

    private static ReadOnlySpan<byte> GetName(InputControl control)
    {
        return control.Type switch
        {
            InputControlType.Key => InputNames.Get(control.Key),
            InputControlType.MouseButton => InputNames.Get(control.MouseButton),
            _ => InputNames.Get(control.GamepadButton)
        };
    }

    private static InputControl ReadControl(ref ReadOnlySpan<byte> line)
    {
        var type = (InputControlType)InputWords.Find(TypeNames, InputWords.Take(ref line));
        var name = InputWords.Take(ref line);
        var number = type switch
        {
            InputControlType.Key => (int)InputNames.FindKey(name),
            InputControlType.MouseButton => (int)InputNames.FindMouseButton(name),
            InputControlType.GamepadButton => (int)InputNames.FindGamepadButton(name),
            _ => 0
        };
        return new InputControl(type, number);
    }
}
