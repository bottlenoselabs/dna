// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct Diagnostics
{
    public const int MaximumEntryCount = 2048;
    public const int MaximumTextBytes = 512 * 1024;
    public const int MaximumMessageBytes = 16 * 1024;

    private const int MaximumSearchBytes = 256;

    public MemoryBlock Text;
    public ArrayBounded<DiagnosticsEntry> Entries;
    public StringBounded Search;
    public long FirstNumber;
    public long OpenNumber;
    public int TextBytes;
    public int ErrorCount;
    public int WarningCount;
    public int InfoCount;
    public bool IsShowingErrors;
    public bool IsShowingWarnings;
    public bool IsShowingInfo;

    public readonly bool IsAlive => !Text.IsEmpty && Entries.IsAlive && Search.IsAlive;

    public static Diagnostics Create()
    {
        return new Diagnostics
        {
            Text = Memory.Allocator.Allocate<byte>(MaximumTextBytes),
            Entries = ArrayBounded.Create<DiagnosticsEntry>(Memory.Allocator, MaximumEntryCount),
            Search = StringBounded.Create(Memory.Allocator, MaximumSearchBytes),
            FirstNumber = 1,
            IsShowingErrors = true,
            IsShowingWarnings = true,
            IsShowingInfo = true
        };
    }

    public void Destroy()
    {
        Search.Destroy();
        Entries.Destroy();
        Memory.Allocator.Free(Text);
        this = default;
    }
}
