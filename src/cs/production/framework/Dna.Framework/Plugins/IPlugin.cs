// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public interface IPlugin
{
    static abstract PluginStateType StateType { get; }

    static abstract bool HasInput { get; }

    static abstract Result Initialize();

    static abstract void Shutdown();

    static abstract bool HandleEvent(in InputEvent inputEvent, bool isUsed);

    static abstract void Update(ref GameClock clock);

    static abstract GpuViewport Show(
        Plugin plugin,
        Plugin host,
        ref GameClock clock);

    static abstract bool BeginWindow(StringSpan title);

    static abstract void EndWindow();

    static abstract bool Command(
        StringSpan name,
        StringSpan parameters,
        out PluginArguments arguments);

    static abstract void CommandReply(StringSpan utf8);

    static abstract void CommandError(StringSpan utf8);

    static abstract void RegisterEntityTypes(EntityRegistry registry);
}
