// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct RecordingList
{
    private const int MaximumCount = 1024;
    private const int MaximumNamesBytes = 64 * 1024;
    private const int MaximumPathBytes = 4 * 1024;
    private const int MaximumNameBytes = 1024;

    public ArrayBounded<byte> Names;
    public ArrayBounded<Recording> Recordings;
    public StringBounded Project;
    public StringBounded Chosen;
    public StringBounded Label;
    public StringBounded Problem;
    public long ReadTimestamp;
    public bool WasRunning;
    public bool IsPlayRecorded;

    public readonly bool IsAlive => Names.IsAlive && Recordings.IsAlive && Project.IsAlive && Chosen.IsAlive && Label.IsAlive && Problem.IsAlive;

    public static RecordingList Create()
    {
        return new RecordingList
        {
            Names = ArrayBounded.Create<byte>(Memory.Allocator, MaximumNamesBytes),
            Recordings = ArrayBounded.Create<Recording>(Memory.Allocator, MaximumCount),
            Project = StringBounded.Create(Memory.Allocator, MaximumPathBytes),
            Chosen = StringBounded.Create(Memory.Allocator, MaximumNameBytes),
            Label = StringBounded.Create(Memory.Allocator, MaximumNameBytes),
            Problem = StringBounded.Create(Memory.Allocator, MaximumNameBytes)
        };
    }

    public void Destroy()
    {
        Problem.Destroy();
        Label.Destroy();
        Chosen.Destroy();
        Project.Destroy();
        Recordings.Destroy();
        Names.Destroy();
        this = default;
    }
}
