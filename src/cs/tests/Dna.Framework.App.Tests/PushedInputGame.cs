// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct PushedInputGame : IApp
{
    public static List<InputEvent> Events { get; } = [];

    public static int Run()
    {
        Events.Clear();
        var keyDown = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = Key.W
        };
        Input.PushEvent(keyDown);
        while (App.BeginFrame(out var frame))
        {
            foreach (ref readonly var inputEvent in frame.InputEvents)
            {
                Events.Add(inputEvent);
            }

            frame.End();
        }

        return 0;
    }
}
