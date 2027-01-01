// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Studio;

[AllowCopy]
internal readonly struct MemorySnapshotSite : IHashKey<MemorySnapshotSite>
{
    private readonly MemorySnapshotSiteBytes _bytes;
    private readonly int _length;

    public MemorySnapshotSite(StringSpan text)
    {
        var utf8 = text.AsUtf8();
        var start = utf8.Length > MemorySnapshotSiteBytes.Count
            ? Utf8.FindNextCharacter(utf8, utf8.Length - MemorySnapshotSiteBytes.Count - 1)
            : 0;
        utf8[start..].CopyTo(_bytes);
        _length = utf8.Length - start;
    }

    [UnscopedRef]
    public StringSpan Text => ((ReadOnlySpan<byte>)_bytes)[.._length];

    static bool IHashKey<MemorySnapshotSite>.AreEqual(in MemorySnapshotSite left, in MemorySnapshotSite right)
    {
        return left.Text.AsUtf8().SequenceEqual(right.Text.AsUtf8());
    }

    static ulong IHashKey<MemorySnapshotSite>.GetHash(in MemorySnapshotSite key)
    {
        return Utf8.GetHash(key.Text.AsUtf8());
    }
}
