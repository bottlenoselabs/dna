// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal readonly struct JobStages
{
    public static JobStages All => new() { MostUrgent = FrameStage.Draw };

    public FrameStage LeastUrgent { get; init; }

    public FrameStage MostUrgent { get; init; }
}
