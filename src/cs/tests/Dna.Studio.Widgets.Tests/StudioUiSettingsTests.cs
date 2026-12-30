// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Reflection;
using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Studio.Widgets.Tests;

[Collection(nameof(GpuDevice))]
public sealed class StudioUiSettingsTests : IDisposable
{
    private const int Size = 512;

    private static readonly StudioUiPanelOptions PanelOptions = new()
    {
        IsCollapsible = true,
        IsPadded = true
    };

    private float _number;
    private Vector3 _vector;
    private bool _isOn;
    private bool _isDialogOpen = true;

    public static TheoryData<string> Sizes => GetNames(typeof(UiSettings), typeof(float));

    public static TheoryData<string> Colors => GetNames(typeof(UiColorSettings), typeof(Vector4));

    public void Dispose()
    {
        Ui.Settings = UiSettings.CreateDefault();
        StudioUi.Shutdown();
        Ui.Shutdown();
        GpuDevice.Shutdown();
    }

    [Theory]
    [MemberData(nameof(Sizes))]
    public void WhenASizeIsChanged_ThenWhatIsDrawnChangesFromTheNextFrame(string name)
    {
        InitializeOrSkip();
        FocusTheFirstWidget();
        var before = GetQuads();

        Begin();
        ChangeSize(name);
        Show();
        var inTheSameFrame = GetQuads();
        Begin();
        Show();

        Assert.Equal(before, inTheSameFrame);
        Assert.NotEqual(before, GetQuads());
    }

    [Theory]
    [MemberData(nameof(Colors))]
    public void WhenAColorIsChanged_ThenWhatIsDrawnChangesFromTheNextFrame(string name)
    {
        InitializeOrSkip();
        for (var frame = 0; frame < 3; frame++)
        {
            Begin();
            ShowEveryColor();
        }

        var before = GetQuads();

        Begin();
        ChangeColor(name);
        ShowEveryColor();
        var inTheSameFrame = GetQuads();
        Begin();
        ShowEveryColor();

        Assert.Equal(before, inTheSameFrame);
        Assert.NotEqual(before, GetQuads());
    }

    [Theory]
    [MemberData(nameof(Sizes))]
    public void WhenTheDefaultSettingsAreCreated_ThenEachSizeIsTheDesigns(string name)
    {
        var size = typeof(UiSizes).GetField(name)!.GetRawConstantValue();

        Assert.Equal(size, typeof(UiSettings).GetField(name)!.GetValue(UiSettings.CreateDefault()));
    }

    [Theory]
    [MemberData(nameof(Colors))]
    public void WhenTheDefaultSettingsAreCreated_ThenEachColorIsTheDesigns(string name)
    {
        var color = typeof(UiColors).GetField(name)!.GetValue(null);

        Assert.Equal(color, typeof(UiColorSettings).GetField(name)!.GetValue(UiSettings.CreateDefault().Colors));
    }

    [Fact]
    public void WhenTheColorSettingsAreListed_ThenEveryColorOfTheDesignIsOne()
    {
        var colors = typeof(UiColors).GetFields(BindingFlags.Public | BindingFlags.Static).Select(color => color.Name);

        Assert.Equal(colors.Order(), Colors.Select(color => color.Data).Order());
    }

    private static TheoryData<string> GetNames(Type settings, Type type)
    {
        return [.. settings.GetFields(BindingFlags.Public | BindingFlags.Instance).Where(setting => setting.FieldType == type).Select(setting => setting.Name)];
    }

    private static void ChangeSize(string name)
    {
        var size = typeof(UiSettings).GetField(name)!;
        object settings = Ui.Settings;
        size.SetValue(settings, (float)size.GetValue(settings)! + 2);
        Ui.Settings = (UiSettings)settings;
    }

    private static void ChangeColor(string name)
    {
        var color = typeof(UiColorSettings).GetField(name)!;
        object colors = Ui.Settings.Colors;
        color.SetValue(colors, (Vector4)color.GetValue(colors)! * 0.5f);
        Ui.Settings.Colors = (UiColorSettings)colors;
    }

    private static void Begin()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
    }

    private static byte[] GetQuads()
    {
        return MemoryMarshal.AsBytes(Ui.State.Quads.AsSpan()).ToArray();
    }

    private void FocusTheFirstWidget()
    {
        Begin();
        Show();
        var tab = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = Key.Tab
        };
        Assert.True(Ui.HandleEvent(tab));
        for (var frame = 0; frame < 3; frame++)
        {
            Begin();
            Show();
        }
    }

    private void Show()
    {
        Assert.True(StudioUi.BeginWindow("Test"u8, default));
        StudioUi.Indent();
        _ = StudioUi.Checkbox("On"u8, ref _isOn);
        StudioUi.Unindent();
        if (StudioUi.BeginPanel("PANEL"u8, PanelOptions))
        {
            StudioUi.BeginForm();
            _ = StudioUi.NumberScrubber("Number"u8, ref _number);
            StudioUi.EndForm();
            StudioUi.EndPanel();
        }

        _ = StudioUi.Button("Add"u8, UiIcon.Add);
        StudioUi.EndWindow();
    }

    private void ShowEveryColor()
    {
        Assert.True(StudioUi.BeginWindow("Test"u8, default));
        _ = StudioUi.VectorField("Vector"u8, ref _vector);
        StudioUi.Separator();
        _ = StudioUi.TreeRow("Row"u8, new StudioUiTreeRowOptions { IsSelected = true });
        _ = StudioUi.Button("Good"u8);
        StudioUi.Badge(1, StudioUiBadgeStatus.Success);
        _ = StudioUi.Button("Slow"u8);
        StudioUi.Badge(1, StudioUiBadgeStatus.Warning);
        _ = StudioUi.Button("Bad"u8);
        StudioUi.Badge(1, StudioUiBadgeStatus.Error);
        StudioUi.EndWindow();
        Assert.True(StudioUi.BeginDialog("Sure?"u8, ref _isDialogOpen));
        _ = StudioUi.DialogButton("Yes"u8, new StudioUiButtonOptions { Kind = StudioUiButtonKind.Primary });
        StudioUi.EndDialog();
    }

    private static void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        Assert.False(StudioUi.Initialize().IsError);
    }
}
