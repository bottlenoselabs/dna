// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[AllowCopy]
public readonly struct Error : IStringFormattable
{
    private readonly ErrorThreadTexts* _texts;
    private readonly long _sequence;

    public Error(ErrorCode code, ReadOnlySpan<byte> message)
    {
        Code = code;
        _texts = ErrorTexts.BeginWrite(out _sequence, out var destination);
        var length = StringUtf8.Write(message, destination, out _);
        ErrorTexts.EndWrite(_texts, _sequence, length);
    }

    internal Error(
        ErrorCode code,
        ReadOnlySpan<char> message)
    {
        Code = code;
        _texts = ErrorTexts.BeginWrite(out _sequence, out var destination);
        var length = StringUtf8.Write(message, destination, out _);
        ErrorTexts.EndWrite(_texts, _sequence, length);
    }

    private Error(
        ErrorCode code,
        ErrorThreadTexts* texts,
        long sequence)
    {
        Code = code;
        _texts = texts;
        _sequence = sequence;
    }

    public ErrorCode Code { get; }

    public static implicit operator StringFormatValue(in Error value)
    {
        return StringFormatValue.From(in value);
    }

    public static Error Create(
        ErrorCode code,
        ReadOnlySpan<byte> template,
        in StringFormatValue value0)
    {
        return Create(code, template, 1, value0, default(StringFormatValue), default(StringFormatValue), default(StringFormatValue));
    }

    public static Error Create(
        ErrorCode code,
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1)
    {
        return Create(code, template, 2, value0, value1, default(StringFormatValue), default(StringFormatValue));
    }

    public static Error Create(
        ErrorCode code,
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2)
    {
        return Create(code, template, 3, value0, value1, value2, default(StringFormatValue));
    }

    public static Error Create(
        ErrorCode code,
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2,
        in StringFormatValue value3)
    {
        return Create(code, template, 4, value0, value1, value2, value3);
    }

    [UnscopedRef]
    public StringFormatValue ToStringFormatValue()
    {
        return StringFormatValue.From(in this);
    }

    public int Write(
        Span<byte> destination,
        ReadOnlySpan<byte> format,
        out bool isWhole)
    {
        if (ErrorTexts.TryRead(_texts, _sequence, destination, out var length))
        {
            isWhole = true;
            return length;
        }

        return StringUtf8.Write(ErrorTexts.GetName(Code), destination, out isWhole);
    }

    private static Error Create(
        ErrorCode code,
        ReadOnlySpan<byte> template,
        int valueCount,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2,
        in StringFormatValue value3)
    {
        var texts = ErrorTexts.BeginWrite(out var sequence, out var destination);
        var length = StringFormat.Write(destination, template, valueCount, value0, value1, value2, value3, out _);
        ErrorTexts.EndWrite(texts, sequence, length);
        return new Error(code, texts, sequence);
    }
}
