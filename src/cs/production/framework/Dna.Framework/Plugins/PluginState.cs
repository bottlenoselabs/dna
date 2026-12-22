// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct PluginState
{
    public MemoryBlock Block;
    public delegate*<void> Shutdown;
    public delegate*<bool> HasInput;
    public delegate*<in InputEvent, bool> HandleEvent;
    public delegate*<ref GameClock, GpuViewport> Show;
    public delegate*<ReadOnlySpan<byte>, bool> BeginWindow;
    public delegate*<void> EndWindow;
}
