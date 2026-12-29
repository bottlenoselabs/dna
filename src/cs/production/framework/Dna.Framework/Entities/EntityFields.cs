// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[AllowCopy]
public readonly struct EntityFields
{
    private readonly StringBounded _text;
    private readonly delegate*<EntityFieldCall, ReadOnlySpan<byte>, ReadOnlySpan<byte>, nint, bool> _call;

    private EntityFields(StringBounded text, delegate*<EntityFieldCall, ReadOnlySpan<byte>, ReadOnlySpan<byte>, nint, bool> call)
    {
        _text = text;
        _call = call;
    }

    public static EntityFields Create<TEditor>(StringBounded text)
        where TEditor : unmanaged, IEntityFieldEditor
    {
        unsafe
        {
            return new EntityFields(text, &Call<TEditor>);
        }
    }

    public bool Edit(ReadOnlySpan<byte> name, ref float value)
    {
        return Edit(EntityFieldCall.EditFloat, name, ref value);
    }

    public bool Edit(ReadOnlySpan<byte> name, ref int value)
    {
        return Edit(EntityFieldCall.EditInteger, name, ref value);
    }

    public bool Edit(ReadOnlySpan<byte> name, ref bool value)
    {
        return Edit(EntityFieldCall.EditBoolean, name, ref value);
    }

    public bool Edit(ReadOnlySpan<byte> name, ref Vector2 value)
    {
        return Edit(EntityFieldCall.EditVector2, name, ref value);
    }

    public bool Edit(ReadOnlySpan<byte> name, ref Vector3 value)
    {
        return Edit(EntityFieldCall.EditVector3, name, ref value);
    }

    public bool BeginEnum(ReadOnlySpan<byte> name, ReadOnlySpan<byte> current)
    {
        unsafe
        {
            return _call(EntityFieldCall.BeginEnum, name, current, 0);
        }
    }

    public bool EnumOption(ReadOnlySpan<byte> name, bool isCurrent)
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
        ReadOnlySpan<byte> name,
        in StringFormatValue value)
    {
        _text.Clear();
        _ = _text.Append(value);
        ShowText(name, _text.AsUtf8());
    }

    public void Show(
        ReadOnlySpan<byte> name,
        Vector2 value)
    {
        _text.Clear();
        _ = _text.AppendFormat("{0:F2}, {1:F2}"u8, value.X, value.Y);
        ShowText(name, _text.AsUtf8());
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
        ShowText(name, _text.AsUtf8());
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
        ShowText(name, _text.AsUtf8());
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
        ShowText(name, _text.AsUtf8());
    }

    public void Show(
        ReadOnlySpan<byte> name,
        Entity value)
    {
        _text.Clear();
        Write(_text, value);
        ShowText(name, _text.AsUtf8());
    }

    public void ShowTypeName(
        ReadOnlySpan<byte> name,
        ReadOnlySpan<byte> typeName)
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

    private bool Edit<T>(
        EntityFieldCall call,
        ReadOnlySpan<byte> name,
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

    private void ShowText(ReadOnlySpan<byte> name, ReadOnlySpan<byte> value)
    {
        unsafe
        {
            _ = _call(EntityFieldCall.Show, name, value, 0);
        }
    }

    private static bool Call<TEditor>(
        EntityFieldCall call,
        ReadOnlySpan<byte> name,
        ReadOnlySpan<byte> text,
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
