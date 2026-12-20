// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class UiTestFrame
{
    public static readonly TimeSpan Time = TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 60);

    public static readonly UiPanelOptions CollapsedPanel = new()
    {
        IsCollapsible = true,
        IsCollapsedAtFirst = true
    };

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

    public static bool ShowCollapsedPanel(ReadOnlySpan<byte> title)
    {
        if (!Ui.BeginPanel(title, CollapsedPanel))
        {
            return false;
        }

        Ui.EndPanel();
        return true;
    }
}
