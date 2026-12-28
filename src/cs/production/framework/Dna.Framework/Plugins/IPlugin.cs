// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public interface IPlugin
{
    static abstract ReadOnlySpan<byte> LibraryName { get; }

    static abstract PluginStateType StateType { get; }

    static abstract bool HasInput { get; }

    static abstract Result Initialize();

    static abstract void Shutdown();

    static abstract bool HandleEvent(in InputEvent inputEvent, bool isUsed);

    static abstract GpuViewport Show(
        Plugin plugin,
        Plugin host,
        ref GameClock clock);

    static abstract bool BeginWindow(ReadOnlySpan<byte> title);

    static abstract void EndWindow();

    static abstract bool Command(
        ReadOnlySpan<byte> name,
        ReadOnlySpan<byte> parameters,
        out PluginArguments arguments);

    static abstract void CommandReply(ReadOnlySpan<byte> utf8);

    static abstract void CommandError(ReadOnlySpan<byte> utf8);

    static abstract void RegisterEntityTypes();
}
