// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct EntityFields
{
    private readonly StringFixed _text;

    public EntityFields(StringFixed text)
    {
        _text = text;
    }

    public void Add(
        ReadOnlySpan<byte> name,
        in StringFormatValue value)
    {
        Begin(name);
        _ = _text.Append(value);
    }

    public void Add(
        ReadOnlySpan<byte> name,
        Vector2 value)
    {
        Begin(name);
        _ = _text.AppendFormat("{0:F2}, {1:F2}"u8, value.X, value.Y);
    }

    public void Add(
        ReadOnlySpan<byte> name,
        Vector3 value)
    {
        Begin(name);
        _ = _text.AppendFormat(
            "{0:F2}, {1:F2}, {2:F2}"u8,
            value.X,
            value.Y,
            value.Z);
    }

    public void Add(
        ReadOnlySpan<byte> name,
        in Vector4 value)
    {
        Begin(name);
        _ = _text.AppendFormat(
            "{0:F2}, {1:F2}, {2:F2}, {3:F2}"u8,
            value.X,
            value.Y,
            value.Z,
            value.W);
    }

    public void Add(
        ReadOnlySpan<byte> name,
        in Quaternion value)
    {
        Begin(name);
        _ = _text.AppendFormat(
            "{0:F2}, {1:F2}, {2:F2}, {3:F2}"u8,
            value.X,
            value.Y,
            value.Z,
            value.W);
    }

    public void Add(
        ReadOnlySpan<byte> name,
        Entity value)
    {
        Begin(name);
        Write(_text, value);
    }

    public void AddTypeName(
        ReadOnlySpan<byte> name,
        ReadOnlySpan<byte> typeName)
    {
        Begin(name);
        _ = _text.Append(typeName);
    }

    internal static void Write(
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

    private void Begin(ReadOnlySpan<byte> name)
    {
        if (!_text.IsEmpty)
        {
            _ = _text.Append("\n"u8);
        }

        _ = _text.Append(name);
        _ = _text.Append("  "u8);
    }
}
