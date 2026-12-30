// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets.Tests;

internal static class StudioUiTestFrame
{
    public static readonly TimeSpan Time = TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 60);

    public static readonly StudioUiPanelOptions CollapsedPanel = new()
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
        StudioUi.BeginFrame();
    }

    public static ref UiLayer GetLayer(uint id)
    {
        ref var layers = ref Ui.State.Layers;
        for (var i = 0; i < layers.Count; i++)
        {
            if (layers[i].Id == id)
            {
                return ref layers[i];
            }
        }

        throw new InvalidOperationException("The Ui has no layer with that id.");
    }

    public static bool ShowCollapsedPanel(ReadOnlySpan<byte> title)
    {
        if (!StudioUi.BeginPanel(title, CollapsedPanel))
        {
            return false;
        }

        StudioUi.EndPanel();
        return true;
    }
}
