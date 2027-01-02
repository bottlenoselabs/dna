// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly ref struct AppAutomationOptions
{
    public AppAutomationOptions()
    {
    }

    public TimeSpan FrameTime { get; init; }

    public long FrameCount { get; init; }

    public StringSpan RecordInput { get; init; }

    public StringSpan ReplayInput { get; init; }

    public StringSpan ImageFolder { get; init; }

    public long ImageInterval { get; init; }

    public StringSpan WorldFile { get; init; }

    public bool AreBudgetsHard { get; init; }
}
