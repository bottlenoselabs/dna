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
    private bool _isOn;

    public static TheoryData<string> Names => [.. typeof(UiSettings).GetFields(BindingFlags.Public | BindingFlags.Instance).Select(setting => setting.Name)];

    public void Dispose()
    {
        Ui.Settings = UiSettings.CreateDefault();
        Ui.Shutdown();
        GpuDevice.Shutdown();
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void ASettingChangesWhatsDrawnFromTheNextFrame(string name)
    {
        InitializeOrSkip();
        FocusTheFirstWidget();
        var before = GetQuads();

        Begin();
        Change(name);
        Show();
        var inTheSameFrame = GetQuads();
        Begin();
        Show();

        Assert.Equal(before, inTheSameFrame);
        Assert.NotEqual(before, GetQuads());
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void ByDefaultASettingIsTheDesigns(string name)
    {
        var size = typeof(UiSizes).GetField(name)!.GetRawConstantValue();

        Assert.Equal(size, typeof(UiSettings).GetField(name)!.GetValue(UiSettings.CreateDefault()));
    }

    private static void Change(string name)
    {
        var field = typeof(UiSettings).GetField(name)!;
        object settings = Ui.Settings;
        field.SetValue(settings, (float)field.GetValue(settings)! + 2);
        Ui.Settings = (UiSettings)settings;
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

    private static void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
    }
}
