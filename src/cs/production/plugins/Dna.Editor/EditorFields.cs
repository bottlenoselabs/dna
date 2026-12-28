// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

internal readonly struct EditorFields : IEntityFieldEditor
{
    private const float FractionStep = 0.1f;
    private const int FractionPrecision = 2;

    public static bool Edit(ReadOnlySpan<byte> name, ref float value)
    {
        return EditorUi.NumberScrubber(name, ref value, CreateFractionOptions());
    }

    public static bool Edit(ReadOnlySpan<byte> name, ref int value)
    {
        return EditorUi.NumberScrubber(name, ref value);
    }

    public static bool Edit(ReadOnlySpan<byte> name, ref bool value)
    {
        return EditorUi.Checkbox(name, ref value);
    }

    public static bool Edit(ReadOnlySpan<byte> name, ref Vector2 value)
    {
        return EditorUi.VectorField(name, ref value, CreateFractionOptions());
    }

    public static bool Edit(ReadOnlySpan<byte> name, ref Vector3 value)
    {
        return EditorUi.VectorField(name, ref value, CreateFractionOptions());
    }

    public static bool BeginEnum(ReadOnlySpan<byte> name, ReadOnlySpan<byte> current)
    {
        return EditorUi.BeginDropdown(name, current);
    }

    public static bool EnumOption(ReadOnlySpan<byte> name, bool isCurrent)
    {
        return EditorUi.DropdownOption(name, isCurrent);
    }

    public static void EndEnum()
    {
        EditorUi.EndDropdown();
    }

    public static void Show(ReadOnlySpan<byte> name, ReadOnlySpan<byte> value)
    {
        EditorUi.Field(name, value);
    }

    private static EditorUiNumberScrubberOptions CreateFractionOptions()
    {
        return new EditorUiNumberScrubberOptions
        {
            Step = FractionStep,
            Precision = FractionPrecision
        };
    }
}
