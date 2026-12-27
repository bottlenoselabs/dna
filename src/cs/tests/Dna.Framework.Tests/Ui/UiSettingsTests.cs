// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Reflection;
using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class UiSettingsTests : IDisposable
{
    private const int Size = 512;

    private static readonly UiPanelOptions PanelOptions = new()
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
        UiTestFrame.Begin(Size, Size, 1);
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
        Assert.True(Ui.BeginWindow("Test"u8, default));
        Ui.Indent();
        _ = Ui.Checkbox("On"u8, ref _isOn);
        Ui.Unindent();
        if (Ui.BeginPanel("PANEL"u8, PanelOptions))
        {
            Ui.BeginForm();
            _ = Ui.NumberScrubber("Number"u8, ref _number);
            Ui.EndForm();
            Ui.EndPanel();
        }

        _ = Ui.Button("Add"u8, UiIcon.Add);
        Ui.EndWindow();
    }

    private void ShowEveryColor()
    {
        Assert.True(Ui.BeginWindow("Test"u8, default));
        _ = Ui.VectorField("Vector"u8, ref _vector);
        Ui.Separator();
        _ = Ui.TreeRow("Row"u8, new UiTreeRowOptions { IsSelected = true });
        _ = Ui.Button("Good"u8);
        Ui.Badge(1, UiBadgeStatus.Success);
        _ = Ui.Button("Slow"u8);
        Ui.Badge(1, UiBadgeStatus.Warning);
        _ = Ui.Button("Bad"u8);
        Ui.Badge(1, UiBadgeStatus.Error);
        Ui.EndWindow();
        Assert.True(Ui.BeginDialog("Sure?"u8, ref _isDialogOpen));
        _ = Ui.DialogButton("Yes"u8, new UiButtonOptions { Kind = UiButtonKind.Primary });
        Ui.EndDialog();
    }

    private static void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
    }
}
