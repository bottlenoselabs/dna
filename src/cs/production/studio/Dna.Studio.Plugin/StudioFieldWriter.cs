// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Plugin;

internal readonly struct StudioFieldWriter : IEntityFieldEditor
{
    private const int LineCapacity = 512;

    public static bool Edit(StringSpan name, ref float value)
    {
        var text = Memory.LocalStack.CreateStringBounded(LineCapacity);
        _ = text.AppendFormat("{0:F2}"u8, value);
        WriteField(name, text);
        text.Destroy();
        return false;
    }

    public static bool Edit(StringSpan name, ref int value)
    {
        var text = Memory.LocalStack.CreateStringBounded(LineCapacity);
        _ = text.AppendFormat("{0}"u8, value);
        WriteField(name, text);
        text.Destroy();
        return false;
    }

    public static bool Edit(StringSpan name, ref bool value)
    {
        WriteField(name, value ? "true"u8 : "false"u8);
        return false;
    }

    public static bool Edit(StringSpan name, ref Vector2 value)
    {
        var text = Memory.LocalStack.CreateStringBounded(LineCapacity);
        _ = text.AppendFormat("{0:F2}, {1:F2}"u8, value.X, value.Y);
        WriteField(name, text);
        text.Destroy();
        return false;
    }

    public static bool Edit(StringSpan name, ref Vector3 value)
    {
        var text = Memory.LocalStack.CreateStringBounded(LineCapacity);
        _ = text.AppendFormat(
            "{0:F2}, {1:F2}, {2:F2}"u8,
            value.X,
            value.Y,
            value.Z);
        WriteField(name, text);
        text.Destroy();
        return false;
    }

    public static bool BeginEnum(StringSpan name, StringSpan current)
    {
        WriteField(name, current);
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
        WriteField(name, value);
    }

    private static void WriteField(StringSpan name, StringSpan value)
    {
        var line = Memory.LocalStack.CreateStringBounded(LineCapacity);
        _ = line.AppendFormat(
            "ent field\t{0}\t{1}\n"u8,
            name,
            value);
        _ = StudioConnection.Write(line.AsUtf8());
        line.Destroy();
    }
}
