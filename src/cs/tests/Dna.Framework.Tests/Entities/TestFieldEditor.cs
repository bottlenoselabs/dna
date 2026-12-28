// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct TestFieldEditor : IEntityFieldEditor
{
    public static List<string> EditedFields { get; } = [];

    public static List<string> ShownFields { get; } = [];

    public static string FieldToChange { get; set; } = string.Empty;

    public static int Number { get; set; }

    public static void Clear()
    {
        EditedFields.Clear();
        ShownFields.Clear();
        FieldToChange = string.Empty;
    }

    public static bool Edit(ReadOnlySpan<byte> name, ref float value)
    {
        return NoteEdit(name);
    }

    public static bool Edit(ReadOnlySpan<byte> name, ref int value)
    {
        var isChanged = NoteEdit(name);
        value = isChanged ? Number : value;
        return isChanged;
    }

    public static bool Edit(ReadOnlySpan<byte> name, ref bool value)
    {
        return NoteEdit(name);
    }

    public static bool Edit(ReadOnlySpan<byte> name, ref Vector2 value)
    {
        return NoteEdit(name);
    }

    public static bool Edit(ReadOnlySpan<byte> name, ref Vector3 value)
    {
        return NoteEdit(name);
    }

    public static bool BeginEnum(ReadOnlySpan<byte> name, ReadOnlySpan<byte> current)
    {
        _ = NoteEdit(name);
        return false;
    }

    public static bool EnumOption(ReadOnlySpan<byte> name, bool isCurrent)
    {
        return false;
    }

    public static void EndEnum()
    {
    }

    public static void Show(ReadOnlySpan<byte> name, ReadOnlySpan<byte> value)
    {
        ShownFields.Add($"{Encoding.UTF8.GetString(name)}: {Encoding.UTF8.GetString(value)}");
    }

    private static bool NoteEdit(ReadOnlySpan<byte> name)
    {
        var field = Encoding.UTF8.GetString(name);
        EditedFields.Add(field);
        return field == FieldToChange;
    }
}
