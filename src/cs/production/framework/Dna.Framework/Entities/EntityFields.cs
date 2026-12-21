// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct EntityFields
{
    private const float FractionStep = 0.1f;
    private const int FractionPrecision = 2;

    private readonly StringFixed _text;

    public EntityFields(StringFixed text)
    {
        _text = text;
    }

    public bool Edit(ReadOnlySpan<byte> name, ref float value)
    {
        var options = new UiNumberScrubberOptions
        {
            Step = FractionStep,
            Precision = FractionPrecision
        };
        return Ui.NumberScrubber(
            name,
            ref value,
            options);
    }

    public bool Edit(ReadOnlySpan<byte> name, ref int value)
    {
        return Ui.NumberScrubber(name, ref value);
    }

    public bool Edit(ReadOnlySpan<byte> name, ref bool value)
    {
        return Ui.Checkbox(name, ref value);
    }

    public bool Edit(ReadOnlySpan<byte> name, ref Vector2 value)
    {
        var options = new UiNumberScrubberOptions
        {
            Step = FractionStep,
            Precision = FractionPrecision
        };
        return Ui.VectorField(
            name,
            ref value,
            options);
    }

    public bool Edit(ReadOnlySpan<byte> name, ref Vector3 value)
    {
        var options = new UiNumberScrubberOptions
        {
            Step = FractionStep,
            Precision = FractionPrecision
        };
        return Ui.VectorField(
            name,
            ref value,
            options);
    }

    public bool BeginEnum(ReadOnlySpan<byte> name, ReadOnlySpan<byte> current)
    {
        return Ui.BeginDropdown(name, current);
    }

    public bool EnumOption(ReadOnlySpan<byte> name, bool isCurrent)
    {
        return Ui.DropdownOption(name, isCurrent);
    }

    public void EndEnum()
    {
        Ui.EndDropdown();
    }

    public void Show(
        ReadOnlySpan<byte> name,
        in StringFormatValue value)
    {
        _text.Clear();
        _ = _text.Append(value);
        Ui.Field(name, _text.AsUtf8());
    }

    public void Show(
        ReadOnlySpan<byte> name,
        Vector2 value)
    {
        _text.Clear();
        _ = _text.AppendFormat("{0:F2}, {1:F2}"u8, value.X, value.Y);
        Ui.Field(name, _text.AsUtf8());
    }

    public void Show(
        ReadOnlySpan<byte> name,
        Vector3 value)
    {
        _text.Clear();
        _ = _text.AppendFormat(
            "{0:F2}, {1:F2}, {2:F2}"u8,
            value.X,
            value.Y,
            value.Z);
        Ui.Field(name, _text.AsUtf8());
    }

    public void Show(
        ReadOnlySpan<byte> name,
        in Vector4 value)
    {
        _text.Clear();
        _ = _text.AppendFormat(
            "{0:F2}, {1:F2}, {2:F2}, {3:F2}"u8,
            value.X,
            value.Y,
            value.Z,
            value.W);
        Ui.Field(name, _text.AsUtf8());
    }

    public void Show(
        ReadOnlySpan<byte> name,
        in Quaternion value)
    {
        _text.Clear();
        _ = _text.AppendFormat(
            "{0:F2}, {1:F2}, {2:F2}, {3:F2}"u8,
            value.X,
            value.Y,
            value.Z,
            value.W);
        Ui.Field(name, _text.AsUtf8());
    }

    public void Show(
        ReadOnlySpan<byte> name,
        Entity value)
    {
        _text.Clear();
        Write(_text, value);
        Ui.Field(name, _text.AsUtf8());
    }

    public void ShowTypeName(
        ReadOnlySpan<byte> name,
        ReadOnlySpan<byte> typeName)
    {
        Ui.Field(name, typeName);
    }

    public static void Write(
        StringFixed text,
        Entity entity)
    {
        if (entity.IsNone)
        {
            _ = text.Append("none"u8);
            return;
        }

        _ = text.AppendFormat("#{0}"u8, entity.Slot);
        if (!entity.IsAlive)
        {
            _ = text.Append(", destroyed"u8);
        }
    }
}
