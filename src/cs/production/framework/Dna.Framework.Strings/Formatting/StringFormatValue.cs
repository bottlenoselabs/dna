// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly ref struct StringFormatValue
{
    private readonly ReadOnlySpan<byte> _bytes;
    private readonly delegate*<ReadOnlySpan<byte>, Span<byte>, StringSpan, out bool, int> _write;
    private readonly ulong _bits;
    private readonly StringFormatKind _kind;
    private readonly byte _size;

    public StringFormatValue(ReadOnlySpan<byte> utf8)
    {
        _bytes = utf8;
        _kind = StringFormatKind.Text;
    }

    private StringFormatValue(
        StringFormatKind kind,
        ulong bits,
        int size)
    {
        _kind = kind;
        _bits = bits;
        _size = (byte)size;
    }

    private StringFormatValue(
        ReadOnlySpan<byte> bytes,
        delegate*<ReadOnlySpan<byte>, Span<byte>, StringSpan, out bool, int> write)
    {
        _bytes = bytes;
        _write = write;
        _kind = StringFormatKind.Custom;
    }

    public static implicit operator StringFormatValue(ReadOnlySpan<byte> utf8)
    {
        return new StringFormatValue(utf8);
    }

    public static implicit operator StringFormatValue(StringSpan text)
    {
        return new StringFormatValue(text.AsUtf8());
    }

    public static implicit operator StringFormatValue(sbyte value)
    {
        return FromSByte(value);
    }

    public static implicit operator StringFormatValue(byte value)
    {
        return FromByte(value);
    }

    public static implicit operator StringFormatValue(short value)
    {
        return FromInt16(value);
    }

    public static implicit operator StringFormatValue(ushort value)
    {
        return FromUInt16(value);
    }

    public static implicit operator StringFormatValue(int value)
    {
        return FromInt32(value);
    }

    public static implicit operator StringFormatValue(uint value)
    {
        return FromUInt32(value);
    }

    public static implicit operator StringFormatValue(long value)
    {
        return FromInt64(value);
    }

    public static implicit operator StringFormatValue(ulong value)
    {
        return FromUInt64(value);
    }

    public static implicit operator StringFormatValue(float value)
    {
        return FromSingle(value);
    }

    public static implicit operator StringFormatValue(double value)
    {
        return FromDouble(value);
    }

    public static implicit operator StringFormatValue(bool value)
    {
        return FromBoolean(value);
    }

    public static implicit operator StringFormatValue(char value)
    {
        return FromChar(value);
    }

    public static implicit operator StringFormatValue(DateTime value)
    {
        return FromDateTime(value);
    }

    public static implicit operator StringFormatValue(TimeSpan value)
    {
        return FromTimeSpan(value);
    }

    public static StringFormatValue FromReadOnlySpan(ReadOnlySpan<byte> utf8)
    {
        return new StringFormatValue(utf8);
    }

    public static StringFormatValue FromStringSpan(StringSpan text)
    {
        return new StringFormatValue(text.AsUtf8());
    }

    public static StringFormatValue FromSByte(sbyte value)
    {
        return new StringFormatValue(StringFormatKind.Signed, (ulong)value, sizeof(sbyte));
    }

    public static StringFormatValue FromByte(byte value)
    {
        return new StringFormatValue(StringFormatKind.Unsigned, value, sizeof(byte));
    }

    public static StringFormatValue FromInt16(short value)
    {
        return new StringFormatValue(StringFormatKind.Signed, (ulong)value, sizeof(short));
    }

    public static StringFormatValue FromUInt16(ushort value)
    {
        return new StringFormatValue(StringFormatKind.Unsigned, value, sizeof(ushort));
    }

    public static StringFormatValue FromInt32(int value)
    {
        return new StringFormatValue(StringFormatKind.Signed, (ulong)value, sizeof(int));
    }

    public static StringFormatValue FromUInt32(uint value)
    {
        return new StringFormatValue(StringFormatKind.Unsigned, value, sizeof(uint));
    }

    public static StringFormatValue FromInt64(long value)
    {
        return new StringFormatValue(StringFormatKind.Signed, (ulong)value, sizeof(long));
    }

    public static StringFormatValue FromUInt64(ulong value)
    {
        return new StringFormatValue(StringFormatKind.Unsigned, value, sizeof(ulong));
    }

    public static StringFormatValue FromSingle(float value)
    {
        return new StringFormatValue(StringFormatKind.Single, BitConverter.DoubleToUInt64Bits(value), sizeof(float));
    }

    public static StringFormatValue FromDouble(double value)
    {
        return new StringFormatValue(StringFormatKind.Double, BitConverter.DoubleToUInt64Bits(value), sizeof(double));
    }

    public static StringFormatValue FromBoolean(bool value)
    {
        return new StringFormatValue(StringFormatKind.Bool, value ? 1UL : 0UL, sizeof(bool));
    }

    public static StringFormatValue FromChar(char value)
    {
        return new StringFormatValue(StringFormatKind.Char, value, sizeof(char));
    }

    public static StringFormatValue FromDateTime(DateTime value)
    {
        return new StringFormatValue(StringFormatKind.Time, (ulong)value.Ticks, sizeof(long));
    }

    public static StringFormatValue FromTimeSpan(TimeSpan value)
    {
        return new StringFormatValue(StringFormatKind.Duration, (ulong)value.Ticks, sizeof(long));
    }

    public static StringFormatValue From<T>(in T value)
        where T : unmanaged, IStringFormattable
    {
        ReadOnlySpan<byte> bytes;
        unsafe
        {
            bytes = MemoryMarshal.CreateReadOnlySpan(ref Unsafe.As<T, byte>(ref Unsafe.AsRef(in value)), sizeof(T));
            return new StringFormatValue(bytes, &WriteCustom<T>);
        }
    }

    internal bool TryGetFloat(out float value)
    {
        var isFloat = _kind == StringFormatKind.Single;
        value = isFloat ? (float)BitConverter.UInt64BitsToDouble(_bits) : 0;
        return isFloat;
    }

    public int Write(
        Span<byte> destination,
        StringSpan format,
        out bool isWhole)
    {
        switch (_kind)
        {
            case StringFormatKind.Text:
                return Utf8.Write(_bytes, destination, out isWhole);
            case StringFormatKind.Signed:
                return StringFormatNumbers.WriteSigned((long)_bits, _size, format.AsUtf8(), destination, out isWhole);
            case StringFormatKind.Unsigned:
                return StringFormatNumbers.WriteUnsigned(_bits, format.AsUtf8(), destination, out isWhole);
            case StringFormatKind.Single:
            case StringFormatKind.Double:
                var precision = _kind == StringFormatKind.Single ? StringFormatNumbers.SinglePrecision : StringFormatNumbers.DoublePrecision;
                return StringFormatNumbers.WriteFloat(BitConverter.UInt64BitsToDouble(_bits), precision, format.AsUtf8(), destination, out isWhole);
            case StringFormatKind.Bool:
                return Utf8.Write(_bits != 0 ? "True"u8 : "False"u8, destination, out isWhole);
            case StringFormatKind.Char:
                return Utf8.Write((char)_bits, destination, out isWhole);
            case StringFormatKind.Time:
                return StringFormatTimes.WriteTime(new DateTime((long)_bits), format.AsUtf8(), destination, out isWhole);
            case StringFormatKind.Duration:
                return StringFormatTimes.WriteDuration(new TimeSpan((long)_bits), format.AsUtf8(), destination, out isWhole);
            case StringFormatKind.Custom:
                unsafe
                {
                    return _write(_bytes, destination, format, out isWhole);
                }

            case StringFormatKind.None:
            default:
                isWhole = true;
                return 0;
        }
    }

    private static int WriteCustom<T>(
        ReadOnlySpan<byte> bytes,
        Span<byte> destination,
        StringSpan format,
        out bool isWhole)
        where T : struct, IStringFormattable
    {
        unsafe
        {
            ref var value = ref Unsafe.As<byte, T>(ref MemoryMarshal.GetReference(bytes));
            return value.Write(destination, format, out isWhole);
        }
    }
}
