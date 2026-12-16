// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.ComponentModel;

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct MemoryCallSite : IStringFormattable
{
    internal MemoryCallSite(int id)
    {
        Id = id;
    }

    public int Id { get; }

    public bool IsKnown => MemoryRegistryFunctions.TryFindCallSite(Id, out _, out _);

    public ReadOnlySpan<byte> File => MemoryRegistryFunctions.TryFindCallSite(Id, out var file, out _) ? file : default;

    public int Line => MemoryRegistryFunctions.TryFindCallSite(Id, out _, out var line) ? line : 0;

    public static implicit operator StringFormatValue(in MemoryCallSite value)
    {
        return StringFormatValue.From(in value);
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public static MemoryCallSite Get(
        ref int id,
        ReadOnlySpan<byte> file,
        int line)
    {
        var known = Volatile.Read(ref id);
        if (known == 0)
        {
            known = MemoryRegistryFunctions.GetCallSite(file, line);
            Volatile.Write(ref id, known);
        }

        return new MemoryCallSite(known);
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
        if (!MemoryRegistryFunctions.TryFindCallSite(Id, out var file, out var line))
        {
            return StringUtf8.Write("an unknown place"u8, destination, out isWhole);
        }

        return StringUtf8.Format(destination, "{0}:{1}"u8, 2, file, line, default, default, out isWhole);
    }
}
