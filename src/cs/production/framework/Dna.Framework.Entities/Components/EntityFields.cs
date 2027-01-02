// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[AllowCopy]
public readonly struct EntityFields
{
    private const int MaximumNumberLength = 64;

    private readonly StringBounded _text;
    private readonly delegate*<EntityFieldCall, StringSpan, StringSpan, nint, bool> _call;

    private EntityFields(
        StringBounded text,
        delegate*<EntityFieldCall, StringSpan, StringSpan, nint, bool> call,
        bool isStateOnly)
    {
        _text = text;
        _call = call;
        IsStateOnly = isStateOnly;
    }

    public bool IsStateOnly { get; }

    public static EntityFields Create<TEditor>(StringBounded text)
        where TEditor : unmanaged, IEntityFieldEditor
    {
        unsafe
        {
            return new EntityFields(text, &Call<TEditor>, false);
        }
    }

    internal static EntityFields CreateStateOnly<TEditor>(StringBounded text)
        where TEditor : unmanaged, IEntityFieldEditor
    {
        unsafe
        {
            return new EntityFields(text, &Call<TEditor>, true);
        }
    }

    public bool Edit(StringSpan name, ref float value)
    {
        return Edit(EntityFieldCall.EditFloat, name, ref value);
    }

    public bool Edit(StringSpan name, ref int value)
    {
        return Edit(EntityFieldCall.EditInteger, name, ref value);
    }

    public bool Edit(StringSpan name, ref bool value)
    {
        return Edit(EntityFieldCall.EditBoolean, name, ref value);
    }

    public bool Edit(StringSpan name, ref Vector2 value)
    {
        return Edit(EntityFieldCall.EditVector2, name, ref value);
    }

    public bool Edit(StringSpan name, ref Vector3 value)
    {
        return Edit(EntityFieldCall.EditVector3, name, ref value);
    }

    public bool BeginEnum(StringSpan name, StringSpan current)
    {
        unsafe
        {
            return _call(EntityFieldCall.BeginEnum, name, current, 0);
        }
    }

    public bool EnumOption(StringSpan name, bool isCurrent)
    {
        unsafe
        {
            return _call(EntityFieldCall.EnumOption, name, default, isCurrent ? 1 : 0);
        }
    }

    public void EndEnum()
    {
        unsafe
        {
            _ = _call(EntityFieldCall.EndEnum, default, default, 0);
        }
    }

    public void Show(
        StringSpan name,
        in StringFormatValue value)
    {
        if (IsStateOnly && value.TryGetFloat(out var number))
        {
            ShowNumbers(name, [number]);
            return;
        }

        _text.Clear();
        _ = _text.Append(value);
        ShowText(name, _text);
    }

    public void Show(
        StringSpan name,
        Vector2 value)
    {
        ShowNumbers(name, [value.X, value.Y]);
    }

    public void Show(
        StringSpan name,
        Vector3 value)
    {
        ShowNumbers(name, [value.X, value.Y, value.Z]);
    }

    public void Show(
        StringSpan name,
        in Vector4 value)
    {
        ShowNumbers(name, [value.X, value.Y, value.Z, value.W]);
    }

    public void Show(
        StringSpan name,
        in Quaternion value)
    {
        ShowNumbers(name, [value.X, value.Y, value.Z, value.W]);
    }

    public void Show(
        StringSpan name,
        in Matrix3x2 value)
    {
        ShowNumbers(name, [value.M11, value.M12, value.M21, value.M22, value.M31, value.M32]);
    }

    public void Show(
        StringSpan name,
        Entity value)
    {
        _text.Clear();
        Write(_text, value);
        ShowText(name, _text);
    }

    public void ShowTypeName(
        StringSpan name,
        StringSpan typeName)
    {
        ShowText(name, typeName);
    }

    public static void Write(
        StringBounded text,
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

    internal static void WriteExact(StringBounded text, ReadOnlySpan<float> values)
    {
        Span<byte> number = stackalloc byte[MaximumNumberLength];
        for (var i = 0; i < values.Length; i++)
        {
            var value = values[i];
            var length = Strings.WriteFloat(value, number, out _);
            _ = text.Append(i == 0 ? default : ", "u8);
            _ = text.Append(value == 0 && float.IsNegative(value) ? "-"u8 : default);
            _ = text.Append(number[..length]);
        }
    }

    private static void WriteRounded(StringBounded text, ReadOnlySpan<float> values)
    {
        for (var i = 0; i < values.Length; i++)
        {
            _ = text.Append(i == 0 ? default : ", "u8);
            _ = text.Append(values[i], "F2"u8);
        }
    }

    private void ShowNumbers(StringSpan name, ReadOnlySpan<float> values)
    {
        _text.Clear();
        if (IsStateOnly)
        {
            WriteExact(_text, values);
        }
        else
        {
            WriteRounded(_text, values);
        }

        ShowText(name, _text);
    }

    private bool Edit<T>(
        EntityFieldCall call,
        StringSpan name,
        ref T value)
        where T : unmanaged
    {
        unsafe
        {
            fixed (T* address = &value)
            {
                return _call(call, name, default, (nint)address);
            }
        }
    }

    private void ShowText(StringSpan name, StringSpan value)
    {
        unsafe
        {
            _ = _call(EntityFieldCall.Show, name, value, 0);
        }
    }

    private static bool Call<TEditor>(
        EntityFieldCall call,
        StringSpan name,
        StringSpan text,
        nint value)
        where TEditor : unmanaged, IEntityFieldEditor
    {
        unsafe
        {
            switch (call)
            {
                case EntityFieldCall.EditFloat:
                    return TEditor.Edit(name, ref *(float*)value);
                case EntityFieldCall.EditInteger:
                    return TEditor.Edit(name, ref *(int*)value);
                case EntityFieldCall.EditBoolean:
                    return TEditor.Edit(name, ref *(bool*)value);
                case EntityFieldCall.EditVector2:
                    return TEditor.Edit(name, ref *(Vector2*)value);
                case EntityFieldCall.EditVector3:
                    return TEditor.Edit(name, ref *(Vector3*)value);
                case EntityFieldCall.BeginEnum:
                    return TEditor.BeginEnum(name, text);
                case EntityFieldCall.EnumOption:
                    return TEditor.EnumOption(name, value != 0);
                case EntityFieldCall.EndEnum:
                    TEditor.EndEnum();
                    return false;
                default:
                    TEditor.Show(name, text);
                    return false;
            }
        }
    }
}
