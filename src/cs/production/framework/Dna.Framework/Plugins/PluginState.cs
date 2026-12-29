// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct PluginState
{
    public MemoryBlock Block;
    public StringInline Name;
    public StringInline Build;
    public int FramesUntilBuildRead;
    public bool IsRunning;
    public MemoryBlock StateBlock;
    public ulong StateLayoutHash;
    public delegate*<void> Shutdown;
    public delegate*<bool> HasInput;
    public delegate*<in InputEvent, bool, bool> HandleEvent;
    public delegate*<ref GameClock, void> Update;
    public delegate*<Plugin, Plugin, ref GameClock, GpuViewport> Show;
    public delegate*<StringSpan, bool> BeginWindow;
    public delegate*<void> EndWindow;
    public delegate*<StringSpan, StringSpan, out PluginArguments, bool> Command;
    public delegate*<StringSpan, void> CommandReply;
    public delegate*<StringSpan, void> CommandError;
}
