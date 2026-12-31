// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class UiTestFrame
{
    public static readonly TimeSpan Time = TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 60);

    public static void Begin(
        int width,
        int height,
        int scale)
    {
        Ui.BeginFrame(
            width,
            height,
            scale,
            Time);
    }

    public static void Type(string text)
    {
        foreach (var character in text)
        {
            var inputEvent = new InputEvent
            {
                Type = InputEventType.Text,
                Character = character
            };
            Assert.True(Ui.HandleEvent(inputEvent));
        }
    }
}
