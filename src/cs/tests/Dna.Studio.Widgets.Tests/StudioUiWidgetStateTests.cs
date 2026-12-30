// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Studio.Widgets.Tests;

[Collection(nameof(GpuDevice))]
public sealed class StudioUiWidgetStateTests : IDisposable
{
    private const int Size = 256;
    private const int Few = 4;
    private const int MoreHeadersThanAUiOnceHeld = 300;
    private const int MoreThanTheDefault = 10_000;
    private const int OneMoreThanTheLargest = 1_000_001;

    private static readonly StudioUiWindowOptions WindowOptions = new() { Position = new Vector2(10, 10) };
    private static readonly Vector2 OnTheHeader = new(35, 62);

    private static Vector2 _mousePosition;

    public StudioUiWidgetStateTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        StudioUi.Shutdown();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void WhenAUiIsInitializedWithoutACount_ThenItsCountIsTheDefault()
    {
        InitializeGpuOrSkip();
        Assert.Equal(0, Ui.MaximumStateCount);

        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        Assert.False(StudioUi.Initialize().IsError);

        Assert.Equal(Ui.DefaultMaximumStateCount, Ui.MaximumStateCount);
    }

    [Fact]
    public void WhenAUiIsInitializedWithACount_ThenItHasThatCountUntilItIsShutDown()
    {
        InitializeGpuOrSkip();

        Assert.False(InitializeUi(MoreThanTheDefault).IsError);
        Assert.Equal(MoreThanTheDefault, Ui.MaximumStateCount);
        StudioUi.Shutdown();
        Ui.Shutdown();

        Assert.Equal(0, Ui.MaximumStateCount);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAStateCountLeftAtZero_WhenAUiIsInitialized_ThenItIsTheDefault()
    {
        InitializeGpuOrSkip();
        var onlyShapes = new UiOptions { MaximumQuadCount = MoreThanTheDefault };

        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm, onlyShapes).IsError);

        Assert.Equal(MoreThanTheDefault, Ui.MaximumQuadCount);
        Assert.Equal(Ui.DefaultMaximumStateCount, Ui.MaximumStateCount);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAShapeCountLeftAtZero_WhenAUiIsInitialized_ThenItIsTheDefault()
    {
        InitializeGpuOrSkip();
        var onlyStates = new UiOptions { MaximumStateCount = MoreThanTheDefault };

        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm, onlyStates).IsError);

        Assert.Equal(Ui.DefaultMaximumQuadCount, Ui.MaximumQuadCount);
        Assert.Equal(MoreThanTheDefault, Ui.MaximumStateCount);
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(OneMoreThanTheLargest)]
    public void WhenAUiIsInitializedWithACountOutOfRange_ThenItIsAnError(int maximumStateCount)
    {
        InitializeGpuOrSkip();

        var initialized = InitializeUi(maximumStateCount);

        Assert.True(initialized.IsError);
        Assert.Equal(ErrorCode.OutOfRange, initialized.Error.Code);
        Assert.Contains("the state of", Utf8Strings.ToString(initialized.Error), StringComparison.Ordinal);
        Assert.False(Ui.IsInitialized);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenTheDefaultCount_WhenItsMemoryIsCounted_ThenItIs160Kilobytes()
    {
        InitializeOrSkip(Ui.DefaultMaximumStateCount);
        var slotSize = Unsafe.SizeOf<HashMapEntry<HashKey<uint>, Vector2>>();

        var slotCount = HashMapFunctions.GetSlotCount(Ui.MaximumStateCount, slotSize);

        Assert.Equal(160 * 1024, slotCount * slotSize);
    }

    [Fact]
    public void WhenHeadersThatWereNotClickedAreShown_ThenTheyHaveNoState()
    {
        InitializeOrSkip(Few);

        for (var index = 0; index < MoreHeadersThanAUiOnceHeld; index++)
        {
            Assert.False(ShowHeader(index));
        }

        Assert.Equal(0, Ui.State.WidgetStates.Count);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAHeader_WhenItIsOpenedAndClosed_ThenItKeepsItsState()
    {
        InitializeOrSkip(Few);
        _ = ShowHeader(0);

        Click(OnTheHeader);
        Assert.True(ShowHeader(0));
        Assert.Equal(1, Ui.State.WidgetStates.Count);
        Click(OnTheHeader);
        Assert.False(ShowHeader(0));

        Assert.Equal(1, Ui.State.WidgetStates.Count);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenMoreHeadersThanAUiOnceHeld_WhenEveryOtherIsOpened_ThenEachKeepsWhetherItIsOpen()
    {
        InitializeOrSkip(Ui.DefaultMaximumStateCount);

        for (var index = 0; index < MoreHeadersThanAUiOnceHeld; index += 2)
        {
            Open(index);
        }

        for (var index = 0; index < MoreHeadersThanAUiOnceHeld; index++)
        {
            Assert.Equal(index % 2 == 0, ShowHeader(index));
        }

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenTwoOpenHeaders_WhenOneIsClosed_ThenTheOtherStaysOpen()
    {
        InitializeOrSkip(Few);
        Open(0);
        Open(1);

        _ = ShowHeader(0);
        Click(OnTheHeader);

        Assert.False(ShowHeader(0));
        Assert.True(ShowHeader(1));
        Assert.False(ShowHeader(2));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAFullUi_WhenAnotherHeaderIsClicked_ThenItIsAProblemAndTheUiKeepsWhatItHas()
    {
        InitializeOrSkip(Few);
        for (var index = 0; index < Few; index++)
        {
            Open(index);
        }

        Assert.Empty(LogMessages.Messages);

        _ = ShowHeader(Few);
        Click(OnTheHeader);

        Assert.False(ShowHeader(Few));
        Assert.Contains("the state of 4 widgets", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        Assert.Equal(Few, Ui.State.WidgetStates.Count);
        for (var index = 0; index < Few; index++)
        {
            Assert.True(ShowHeader(index));
        }
    }

    [Fact]
    public void GivenAFullUi_WhenAHeaderItHasIsClicked_ThenItsStateStillChanges()
    {
        InitializeOrSkip(Few);
        for (var index = 0; index < Few; index++)
        {
            Open(index);
        }

        _ = ShowHeader(0);
        Click(OnTheHeader);
        Assert.False(ShowHeader(0));
        Click(OnTheHeader);

        Assert.True(ShowHeader(0));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAUiThatWasShutDown_WhenItIsInitializedAgain_ThenItHasForgottenItsState()
    {
        InitializeOrSkip(Few);
        Open(0);
        StudioUi.Shutdown();
        Ui.Shutdown();

        Assert.False(InitializeUi(Few).IsError);
        PlaceTheWindow();

        Assert.False(ShowHeader(0));
        Assert.Equal(0, Ui.State.WidgetStates.Count);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAClosedHeader_WhenItIsOpenedAndShown_ThenNoGarbageIsMade()
    {
        InitializeOrSkip(Few);
        Open(0);
        _ = ShowHeader(1);

        var before = GC.GetAllocatedBytesForCurrentThread();
        Click(OnTheHeader);
        var isOpen = ShowHeader(1);
        var isFirstOpen = ShowHeader(0);

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
        Assert.True(isOpen);
        Assert.True(isFirstOpen);
    }

    [Fact]
    public void WhenAllTheWidgetsAUiWasInitializedForHaveState_ThenAllOfItIsKept()
    {
        InitializeOrSkip(MoreThanTheDefault);

        FillWithEveryOtherOpen(MoreThanTheDefault);

        Assert.Equal(MoreThanTheDefault, Ui.State.WidgetStates.Count);
        for (var index = 0; index < MoreThanTheDefault; index++)
        {
            Assert.Equal(index % 2 == 0, StudioUi.IsOpen(GetId(index)));
        }

        Assert.Empty(LogMessages.Messages);
    }

    private static void FillWithEveryOtherOpen(int count)
    {
        for (var index = 0; index < count; index++)
        {
            StudioUi.SetOpen(GetId(index), index % 2 == 0);
        }
    }

    private static uint GetId(int index)
    {
        return (uint)index + 1;
    }

    private static void Open(int index)
    {
        _ = ShowHeader(index);
        Click(OnTheHeader);
        Assert.True(ShowHeader(index));
    }

    private static void PlaceTheWindow()
    {
        _ = ShowHeader(0);
    }

    private static bool ShowHeader(int index)
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        Ui.PushId(index);
        var isOpen = StudioUiTestFrame.ShowCollapsedPanel("More"u8);
        Ui.PopId();
        StudioUi.EndWindow();
        return isOpen;
    }

    private static void Click(Vector2 position)
    {
        _mousePosition = position;
        Send(InputEventType.MouseMove);
        Send(InputEventType.MouseButtonDown);
        Send(InputEventType.MouseButtonUp);
    }

    private static void Send(InputEventType type)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            MouseButton = MouseButton.Left,
            MousePosition = _mousePosition
        };
        _ = Ui.HandleEvent(inputEvent);
    }

    private static Result InitializeUi(int maximumStateCount)
    {
        var options = new UiOptions { MaximumStateCount = maximumStateCount };
        var initialized = Ui.Initialize(GpuFormat.Rgba8Unorm, options);
        return initialized.IsError ? initialized.Error : StudioUi.Initialize();
    }

    private static void InitializeGpuOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
    }

    private static void InitializeOrSkip(int maximumStateCount)
    {
        InitializeGpuOrSkip();
        Assert.False(InitializeUi(maximumStateCount).IsError);
        PlaceTheWindow();
    }
}
