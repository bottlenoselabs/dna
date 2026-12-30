// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct TestFieldEditor : IEntityFieldEditor
{
    public static List<string> EditedFields { get; } = [];

    public static List<string> ShownFields { get; } = [];

    public static string FieldToChange { get; set; } = string.Empty;

    public static string OptionToChoose { get; set; } = string.Empty;

    public static int Number { get; set; }

    public static void Clear()
    {
        EditedFields.Clear();
        ShownFields.Clear();
        FieldToChange = string.Empty;
        OptionToChoose = string.Empty;
    }

    public static bool Edit(StringSpan name, ref float value)
    {
        return NoteEdit(name);
    }

    public static bool Edit(StringSpan name, ref int value)
    {
        var isChanged = NoteEdit(name);
        value = isChanged ? Number : value;
        return isChanged;
    }

    public static bool Edit(StringSpan name, ref bool value)
    {
        return NoteEdit(name);
    }

    public static bool Edit(StringSpan name, ref Vector2 value)
    {
        return NoteEdit(name);
    }

    public static bool Edit(StringSpan name, ref Vector3 value)
    {
        return NoteEdit(name);
    }

    public static bool BeginEnum(StringSpan name, StringSpan current)
    {
        Show(name, current);
        return NoteEdit(name);
    }

    public static bool EnumOption(StringSpan name, bool isCurrent)
    {
        return Encoding.UTF8.GetString(name.AsUtf8()) == OptionToChoose;
    }

    public static void EndEnum()
    {
    }

    public static void Show(StringSpan name, StringSpan value)
    {
        ShownFields.Add($"{Encoding.UTF8.GetString(name.AsUtf8())}: {Encoding.UTF8.GetString(value.AsUtf8())}");
    }

    private static bool NoteEdit(StringSpan name)
    {
        var field = Encoding.UTF8.GetString(name.AsUtf8());
        EditedFields.Add(field);
        return field == FieldToChange;
    }
}
