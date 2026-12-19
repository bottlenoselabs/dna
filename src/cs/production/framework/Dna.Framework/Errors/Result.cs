// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct Result : IStringFormattable
{
    private readonly Error _error;

    private Result(Error error)
    {
        _error = error;
        IsError = true;
    }

    public static Result Success => default;

    public bool IsError { get; }

    public Error Error => _error;

    public static implicit operator Result(Error error)
    {
        return new Result(error);
    }

    public static implicit operator StringFormatValue(in Result value)
    {
        return StringFormatValue.From(in value);
    }

    public static Result FromError(Error error)
    {
        return new Result(error);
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
        return IsError
            ? _error.Write(destination, format, out isWhole)
            : StringUtf8.Write("Success"u8, destination, out isWhole);
    }
}
