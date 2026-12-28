// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct EditorFields : IEntityFieldEditor
{
    private const float FractionStep = 0.1f;
    private const int FractionPrecision = 2;

    public static bool Edit(ReadOnlySpan<byte> name, ref float value)
    {
        return Ui.NumberScrubber(name, ref value, CreateFractionOptions());
    }

    public static bool Edit(ReadOnlySpan<byte> name, ref int value)
    {
        return Ui.NumberScrubber(name, ref value);
    }

    public static bool Edit(ReadOnlySpan<byte> name, ref bool value)
    {
        return Ui.Checkbox(name, ref value);
    }

    public static bool Edit(ReadOnlySpan<byte> name, ref Vector2 value)
    {
        return Ui.VectorField(name, ref value, CreateFractionOptions());
    }

    public static bool Edit(ReadOnlySpan<byte> name, ref Vector3 value)
    {
        return Ui.VectorField(name, ref value, CreateFractionOptions());
    }

    public static bool BeginEnum(ReadOnlySpan<byte> name, ReadOnlySpan<byte> current)
    {
        return Ui.BeginDropdown(name, current);
    }

    public static bool EnumOption(ReadOnlySpan<byte> name, bool isCurrent)
    {
        return Ui.DropdownOption(name, isCurrent);
    }

    public static void EndEnum()
    {
        Ui.EndDropdown();
    }

    public static void Show(ReadOnlySpan<byte> name, ReadOnlySpan<byte> value)
    {
        Ui.Field(name, value);
    }

    private static UiNumberScrubberOptions CreateFractionOptions()
    {
        return new UiNumberScrubberOptions
        {
            Step = FractionStep,
            Precision = FractionPrecision
        };
    }
}
