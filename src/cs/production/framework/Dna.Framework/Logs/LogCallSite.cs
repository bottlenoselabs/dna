// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.ComponentModel;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct LogCallSite
{
    private LogCallSite(MemoryCallSite place)
    {
        Place = place;
    }

    internal MemoryCallSite Place { get; }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public static LogCallSite Get(
        ref long cachedId,
        ReadOnlySpan<byte> file,
        int line)
    {
        return new LogCallSite(MemoryCallSite.Get(ref cachedId, file, line));
    }
}
