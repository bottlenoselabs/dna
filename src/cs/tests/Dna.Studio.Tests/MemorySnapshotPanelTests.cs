// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Framework.Tests;
using bottlenoselabs.Dna.Studio.Widgets;

namespace bottlenoselabs.Dna.Studio.Tests;

[Collection(nameof(AppSharedState))]
public sealed class MemorySnapshotPanelTests : IDisposable
{
    private static readonly Vector2 FirstCheckbox = new(37, 150);
    private static readonly Vector2 SecondCheckbox = new(269, 150);

    private MemorySnapshotList _list;

    public MemorySnapshotPanelTests()
    {
        TestMemory.InitializeShared();
        Assert.False(Gpu.Initialize(new GpuOptions { IsWithoutGpu = true }).IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        Assert.False(StudioUi.Initialize().IsError);
        _list = MemorySnapshotList.Create();
        _ = _list.Snapshots.Add(new MemorySnapshot { Number = 4 });
        _ = _list.Snapshots.Add(new MemorySnapshot { Number = 5 });
        ShowPanel();
    }

    public void Dispose()
    {
        _list.Destroy();
        StudioUi.Shutdown();
        Ui.Shutdown();
        Gpu.Shutdown();
    }

    [Fact]
    public void GivenTwoSnapshots_WhenTheyAreTickedInTurn_ThenBothAreTicked()
    {
        Click(FirstCheckbox);
        var first = (_list.TickedFirst, _list.TickedLast);

        Click(SecondCheckbox);

        Assert.Equal((4, 0), first);
        Assert.Equal((4, 5), (_list.TickedFirst, _list.TickedLast));
        Assert.Equal(MemorySnapshotComparisonState.Unreadable, _list.Comparison.State);
    }

    [Fact]
    public void GivenATickedSnapshot_WhenItIsClickedAgain_ThenNoneIsTicked()
    {
        Click(FirstCheckbox);

        Click(FirstCheckbox);

        Assert.Equal(0, _list.TickedFirst);
    }

    [Fact]
    public void GivenTwoTickedSnapshots_WhenTheSecondIsClickedAgain_ThenOnlyTheFirstIsTicked()
    {
        Click(FirstCheckbox);
        Click(SecondCheckbox);

        Click(SecondCheckbox);

        Assert.Equal((4, 0), (_list.TickedFirst, _list.TickedLast));
    }

    private void ShowPanel()
    {
        Ui.BeginFrame(
            800,
            600,
            1,
            TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 60));
        StudioUi.BeginFrame();
        var options = new StudioUiWindowOptions
        {
            Position = new Vector2(10, 10),
            Size = new Vector2(700, 500)
        };
        Assert.True(StudioUi.BeginWindow("Snapshots"u8, options));
        MemorySnapshotPanel.Show(ref _list);
        StudioUi.EndWindow();
    }

    private void Click(Vector2 position)
    {
        ReadOnlySpan<InputEventType> types = [InputEventType.MouseMove, InputEventType.MouseButtonDown, InputEventType.MouseButtonUp];
        foreach (var type in types)
        {
            var mouse = new InputEvent
            {
                Type = type,
                MouseButton = MouseButton.Left,
                MousePosition = position
            };
            _ = Ui.HandleEvent(mouse);
            ShowPanel();
        }
    }
}
