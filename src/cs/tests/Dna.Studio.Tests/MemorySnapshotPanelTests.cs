// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;
using bottlenoselabs.Dna.Framework.Tests;
using bottlenoselabs.Dna.Studio.Widgets;

namespace bottlenoselabs.Dna.Studio.Tests;

[Collection(nameof(AppSharedState))]
public sealed class MemorySnapshotPanelTests : IDisposable
{
    private static readonly Vector2 FirstCheckbox = new(37, 150);
    private static readonly Vector2 SecondCheckbox = new(269, 150);

    private const float TableTop = 203;
    private const float ChangesTop = 223;
    private const float ComparedTop = 295;
    private const float RowHeight = 24;

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("memory panel-");
    private MemorySnapshotList _list;

    public MemorySnapshotPanelTests()
    {
        TestMemory.InitializeShared();
        Assert.False(Gpu.Initialize(new GpuOptions { IsWithoutGpu = true }).IsError);
        Assert.False(Ui.Initialize(GpuPixelFormat.Rgba8Unorm).IsError);
        Assert.False(StudioUi.Initialize().IsError);
        _list = MemorySnapshotList.Create();
        _ = _list.Snapshots.Add(new MemorySnapshot { Number = 4 });
        _ = _list.Snapshots.Add(new MemorySnapshot { Number = 5 });
        ShowPanel();
    }

    public void Dispose()
    {
        _list.Destroy();
        _folder.Delete(true);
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
        Assert.Equal(MemorySnapshotBlocksState.Unreadable, _list.Comparison.State);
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

    [Theory]
    [InlineData(4, 0, 1, "")]
    [InlineData(4, 0, 2, "Map")]
    [InlineData(4, 0, 3, "")]
    [InlineData(4, 5, 1, "")]
    [InlineData(4, 5, 2, "Map")]
    [InlineData(4, 5, 3, "")]
    public void WhenARowIsClicked_ThenOnlyAnAllocatorOpens(
        int first,
        int last,
        int row,
        string open)
    {
        Show(first, last);

        Click(GetRow(row, last == 0 ? TableTop : ChangesTop));

        Assert.Equal(open, Utf8Strings.ToString(_list.Lines.Allocator));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public void GivenAnOpenAllocator_WhenItsRowIsClicked_ThenItCloses(int last)
    {
        var row = GetRow(2, last == 0 ? TableTop : ChangesTop);
        Show(4, last);
        Click(row);

        Click(row);

        Assert.True(_list.Lines.Allocator.IsEmpty);
    }

    [Fact]
    public void GivenAnAllocatorWithoutAName_WhenTheRowUnderItIsClicked_ThenThatOneOpens()
    {
        AddRow(
            ref _list.Snapshots[0],
            default,
            false);
        AddRow(
            ref _list.Snapshots[0],
            "Map"u8,
            false);
        _list.TickedFirst = 4;
        ShowPanel();

        Click(GetRow(2, TableTop));

        Assert.Equal("Map", Utf8Strings.ToString(_list.Lines.Allocator));
    }

    [Theory]
    [InlineData(false, TableTop)]
    [InlineData(true, ComparedTop)]
    public void GivenAnOpenAllocatorWithTwoLines_WhenTheRowUnderThemIsClicked_ThenThatAllocatorOpens(bool isCompared, float top)
    {
        ListFiles();
        MemorySnapshotListFunctions.Tick(
            ref _list,
            1,
            true);
        if (isCompared)
        {
            MemorySnapshotListFunctions.Tick(
                ref _list,
                2,
                true);
        }

        ShowPanel();
        ShowPanel();
        Click(GetRow(1, top));

        Click(GetRow(4, top));

        Assert.Equal(MemorySnapshotBlocksState.Read, _list.Lines.State);
        Assert.Equal("Images", Utf8Strings.ToString(_list.Lines.Allocator));
    }

    private void ListFiles()
    {
        const string Memory = "allocator\t1\t1\t0\t1\t30\t2\tMap\nallocator\t2\t1\t0\t1\t5\t1\tImages\nblock\t1\t1\t20\tA.cs:1\nblock\t2\t1\t10\tA.cs:2\nblock\t3\t2\t5\tB.cs:1\n";
        _list.Snapshots.Clear();
        for (var number = 1; number <= 2; number++)
        {
            var path = Path.Combine(_folder.FullName, $"{number}.txt");
            System.IO.File.WriteAllText(path, $"dna memory snapshot\t1\nnumber\t{number}\nseconds\t1.000\n{Memory}end\n");
            Assert.True(MemorySnapshotListFunctions.TryReadLine(ref _list, Encoding.UTF8.GetBytes($"snapshot {path}").AsSpan()));
        }
    }

    private static Vector2 GetRow(int row, float top)
    {
        return new Vector2(100, top + (row * RowHeight) + (RowHeight / 2));
    }

    private void Show(int first, int last)
    {
        _list.TickedFirst = first;
        _list.TickedLast = last;
        foreach (ref var snapshot in _list.Snapshots.AsSpan())
        {
            AddRow(
                ref snapshot,
                "GPU"u8,
                true);
            AddRow(
                ref snapshot,
                "Map"u8,
                false);
            AddRow(
                ref snapshot,
                "Other allocators"u8,
                false);
        }

        MemorySnapshotComparisonFunctions.Compare(
            ref _list.Comparison,
            _list.Snapshots[0],
            _list.Snapshots[1]);
        ShowPanel();
        ShowPanel();
    }

    private static void AddRow(
        ref MemorySnapshot snapshot,
        ReadOnlySpan<byte> name,
        bool isMeasured)
    {
        var row = new MemorySnapshotRow
        {
            Name = new StringInline(name),
            Used = 10,
            IsMeasured = isMeasured
        };
        _ = snapshot.Rows.Add(row);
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
