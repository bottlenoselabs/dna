// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly ref struct GameAutomationOptions
{
    public GameAutomationOptions()
    {
    }

    public TimeSpan FrameTime { get; init; }

    public long FrameCount { get; init; }

    public ReadOnlySpan<byte> RecordInput { get; init; }

    public ReadOnlySpan<byte> ReplayInput { get; init; }

    public ReadOnlySpan<byte> PictureFolder { get; init; }

    public long PictureInterval { get; init; }

    public bool AreBudgetsHard { get; init; }
}
