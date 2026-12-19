// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public interface IPlugin
{
    static abstract ReadOnlySpan<byte> LibraryName { get; }

    static abstract Result Initialize();

    static abstract void Shutdown();

    static abstract bool HandleEvent(in InputEvent inputEvent);

    static abstract bool BeginWindow(ref GameClock clock, in UiWindowOptions options);

    static abstract void EndWindow();
}
