// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal readonly struct WorldTextFields : IEntityFieldEditor
{
    private const int NumberCapacity = 256;

    private static ArrayDynamic<byte> _text;
    private static int _ownerStart;
    private static int _ownerLength;

    public static void SetOwner(ArrayDynamic<byte> text, int start)
    {
        _text = text;
        _ownerStart = start;
        _ownerLength = text.Count - start;
    }

    public static bool Edit(StringSpan name, ref float value)
    {
        WriteNumbers(name, [value]);
        return false;
    }

    public static bool Edit(StringSpan name, ref int value)
    {
        var text = Memory.LocalStack.CreateStringBounded(NumberCapacity);
        _ = text.Append(value);
        Show(name, text);
        text.Destroy();
        return false;
    }

    public static bool Edit(StringSpan name, ref bool value)
    {
        Show(name, value ? "true"u8 : "false"u8);
        return false;
    }

    public static bool Edit(StringSpan name, ref Vector2 value)
    {
        WriteNumbers(name, [value.X, value.Y]);
        return false;
    }

    public static bool Edit(StringSpan name, ref Vector3 value)
    {
        WriteNumbers(name, [value.X, value.Y, value.Z]);
        return false;
    }

    public static bool BeginEnum(StringSpan name, StringSpan current)
    {
        Show(name, current);
        return false;
    }

    public static bool EnumOption(StringSpan name, bool isCurrent)
    {
        return false;
    }

    public static void EndEnum()
    {
    }

    public static void Show(StringSpan name, StringSpan value)
    {
        _ = _text.AddRange(_text.AsSpan().Slice(_ownerStart, _ownerLength));
        _ = _text.AddRange("."u8);
        _ = _text.AddRange(name.AsUtf8());
        _ = _text.AddRange(" "u8);
        _ = _text.AddRange(value.AsUtf8());
        _ = _text.AddRange("\n"u8);
    }

    private static void WriteNumbers(StringSpan name, ReadOnlySpan<float> values)
    {
        var text = Memory.LocalStack.CreateStringBounded(NumberCapacity);
        EntityFields.WriteExact(text, values);
        Show(name, text);
        text.Destroy();
    }
}
