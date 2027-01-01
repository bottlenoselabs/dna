// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Studio.Widgets;

namespace bottlenoselabs.Dna.Studio.Tests;

public sealed class PanelPlacesTests
{
    [Fact]
    public void WhenThePlacesAreCreated_ThenTheAssistantIsBesideTheGameAndTheSoundUnderItsTab()
    {
        var places = PanelPlaces.Create();

        Assert.Equal(Panel.Recordings, places.FindShownPanel(StudioUiDock.Left));
        Assert.Equal(StudioUiDock.Left, places.Entities.Dock);
        Assert.Equal(Panel.Assistant, places.FindShownPanel(StudioUiDock.Right));
        Assert.Equal(StudioUiDock.Right, places.Sound.Dock);
        Assert.Equal(Panel.Diagnostics, places.FindShownPanel(StudioUiDock.Bottom));
        Assert.Equal(StudioUiDock.Bottom, places.Performance.Dock);
        Assert.Equal(StudioUiDock.Bottom, places.Memory.Dock);
        Assert.Equal(StudioUiDock.Bottom, places.Snapshots.Dock);
    }

    [Theory]
    [InlineData((int)Panel.None, true, (int)Panel.Sound)]
    [InlineData((int)Panel.Sound, true, (int)Panel.Sound)]
    [InlineData((int)Panel.Recordings, true, (int)Panel.Recordings)]
    [InlineData((int)Panel.Recordings, false, (int)Panel.Sound)]
    public void GivenTwoPanelsInADock_WhenTheShownOneIsLookedFor_ThenItIsTheActiveOneIfItIsOpen(
        int active,
        bool isRecordingsOpen,
        int shown)
    {
        var places = PanelPlaces.Create();
        places.Assistant.IsOpen = false;
        places.Entities.IsOpen = false;
        places.Recordings.Dock = StudioUiDock.Right;
        places.Recordings.IsOpen = isRecordingsOpen;
        places.Right.ActivePanel = (Panel)active;

        Assert.Equal((Panel)shown, places.FindShownPanel(StudioUiDock.Right));
        Assert.Equal(Panel.None, places.FindShownPanel(StudioUiDock.Left));
    }

    [Fact]
    public void GivenAClosedPanelInAnothersDock_WhenItIsOpened_ThenItIsTheOneShown()
    {
        var places = PanelPlaces.Create();
        places.Assistant.IsOpen = false;
        places.Entities.IsOpen = false;
        places.Recordings.Dock = StudioUiDock.Right;
        places.Right.ActivePanel = Panel.Recordings;
        places.Sound.IsOpen = false;

        places.Open(Panel.Sound);

        Assert.True(places.Sound.IsOpen);
        Assert.Equal(Panel.Sound, places.FindShownPanel(StudioUiDock.Right));
    }

    [Fact]
    public void GivenAClosedPanelThatFloats_WhenItIsOpened_ThenNoDockShowsIt()
    {
        var places = PanelPlaces.Create();
        places.Assistant.IsOpen = false;
        places.Sound.Dock = StudioUiDock.None;
        places.Sound.IsOpen = false;

        places.Open(Panel.Sound);

        Assert.True(places.Sound.IsOpen);
        Assert.Equal(Panel.None, places.FindShownPanel(StudioUiDock.Right));
    }

    [Fact]
    public void GivenTheSoundIsShown_WhenTheAssistantIsOpened_ThenItIsTheOneShown()
    {
        var places = PanelPlaces.Create();
        places.Right.ActivePanel = Panel.Sound;
        places.Assistant.IsOpen = false;

        places.Open(Panel.Assistant);

        Assert.True(places.Assistant.IsOpen);
        Assert.Equal(Panel.Assistant, places.FindShownPanel(StudioUiDock.Right));
    }

    [Fact]
    public void GivenDiagnosticsInAnothersDock_WhenItIsOpened_ThenItIsTheOneShown()
    {
        var places = PanelPlaces.Create();
        places.Diagnostics.Dock = StudioUiDock.Left;
        places.Performance.IsOpen = false;
        places.Memory.IsOpen = false;
        places.Snapshots.IsOpen = false;

        places.Open(Panel.Diagnostics);

        Assert.Equal(Panel.Diagnostics, places.FindShownPanel(StudioUiDock.Left));
        Assert.Equal(Panel.None, places.FindShownPanel(StudioUiDock.Bottom));
    }

    [Fact]
    public void GivenPerformanceIsOpened_WhenVisibilityIsChecked_ThenOnlyPerformanceIsVisibleInBottomDock()
    {
        var places = PanelPlaces.Create();
        places.Open(Panel.Performance);
        places.Bottom.ShownPanel = places.FindShownPanel(StudioUiDock.Bottom);

        Assert.True(places.IsVisible(Panel.Performance));
        Assert.False(places.IsVisible(Panel.Diagnostics));
        Assert.False(places.IsVisible(Panel.Memory));
    }

    [Fact]
    public void WhenTheSnapshotsAreOpened_ThenTheyAreTheOnesShownInTheBottomDock()
    {
        var places = PanelPlaces.Create();

        places.Open(Panel.Snapshots);
        places.Bottom.ShownPanel = places.FindShownPanel(StudioUiDock.Bottom);

        Assert.Equal(Panel.Snapshots, places.Bottom.ShownPanel);
        Assert.True(places.IsVisible(Panel.Snapshots));
        Assert.True(PanelPlaces.GetTitle(Panel.Snapshots) == "Snapshots"u8);
    }
}
