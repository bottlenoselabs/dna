// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct NumberedDescriber<T> : ISystemDescriber<T>
    where T : unmanaged
{
    public static ulong Number { get; set; }

    public StringSpan Name => "Numbered"u8;

    public ulong NameHash => Number;

    public bool IsOwn => true;

    public ulong LayoutHash => Number;

    public ulong StateLayoutHash => Number;

    public bool IsState => false;

    public int StateSizeBytes => 0;

    public ReadOnlySpan<int> StateRanges => [];

    public ReadOnlySpan<int> EntityOffsets => [];

    public void Inspect(
        ref T value,
        EntityFields fields)
    {
    }

    public void AddAccess(ref SystemAccess access)
    {
        access.RunAlone();
    }
}
