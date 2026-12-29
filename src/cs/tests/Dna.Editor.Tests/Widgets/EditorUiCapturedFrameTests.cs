// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Tests.Widgets;

[Collection(nameof(GpuDevice))]
public sealed class EditorUiCapturedFrameTests : IDisposable
{
    private const int Size = 400;
    private const float ContentLeft = 22;
    private const float ContentTop = 50;
    private const float ContentWidth = 276;
    private const float PictureHeight = 100;

    private static readonly EditorUiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(300, 300)
    };

    public EditorUiCapturedFrameTests()
    {
        LogMessages.Capture();
    }

    private static UiRectangle LastItem => EditorUi.State.WindowLayout.LastItem.Rectangle;

    public void Dispose()
    {
        EditorUi.Shutdown();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void WhenAFrameHasButtons_ThenTheyAreAtTheEndOfItsHeaderAndTheNextWidgetIsUnderIt()
    {
        InitializeOrSkip();
        BeginWindow();
        var options = new EditorUiCapturedFrameOptions
        {
            Time = "12:04:11"u8,
            Facts = "Step 1482"u8,
            PictureHeight = PictureHeight,
            IconButtonCount = 2
        };

        EditorUi.BeginCapturedFrame("A game with a name that is much too long for it"u8, options);
        _ = EditorUi.Button("Retake"u8, UiIcon.Capture);
        var first = LastItem;
        EditorUi.SameLine();
        _ = EditorUi.Button("Remove"u8, UiIcon.Close);
        var second = LastItem;
        EditorUi.EndCapturedFrame(default);
        EditorUi.Text("Under"u8);
        var under = LastItem.Position;
        EditorUi.EndWindow();

        Assert.True(first.Position.X + first.Size.X < second.Position.X);
        Assert.InRange(second.Position.X + second.Size.X, ContentLeft + ContentWidth - UiSizes.Space2, ContentLeft + ContentWidth);
        Assert.InRange(second.Position.Y, ContentTop, ContentTop + UiSizes.HeaderHeight - second.Size.Y);
        Assert.Equal(new Vector2(ContentLeft, ContentTop + UiSizes.HeaderHeight + PictureHeight + UiSizes.Space1), under);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenAFrameHasAPicture_ThenThePictureIsUnderItsHeader()
    {
        InitializeOrSkip();
        var textureOptions = new GpuTextureOptions
        {
            Width = 8,
            Height = 4,
            Format = GpuFormat.Rgba8Srgb
        };
        var picture = GpuDevice.CreateTexture(textureOptions).Value;
        BeginWindow();
        var options = new EditorUiCapturedFrameOptions { PictureHeight = PictureHeight };

        EditorUi.BeginCapturedFrame("A game"u8, options);
        EditorUi.EndCapturedFrame(picture);
        EditorUi.EndWindow();

        var image = Assert.Single(Ui.State.Quads.AsSpan().ToArray(), static quad => quad.Kind == UiQuadKind.Image);
        var size = image.ShapeBottomRight - image.ShapeTopLeft;
        Assert.Equal(ContentTop + UiSizes.HeaderHeight, image.ShapeTopLeft.Y);
        Assert.Equal(PictureHeight - UiSizes.BorderWidth, size.Y);
        Assert.Equal(size.Y * 2, size.X);
    }

    [Theory]
    [InlineData(1920, 1080, 10, 48.75f, 200, 112.5f)]
    [InlineData(100, 400, 88.75f, 20, 42.5f, 170)]
    [InlineData(20, 17, 10, 20, 200, 170)]
    public void WhenAPictureIsFitted_ThenItKeepsItsShapeInTheMiddle(
        int width,
        int height,
        float left,
        float top,
        float shownWidth,
        float shownHeight)
    {
        var body = new UiRectangle
        {
            Position = new Vector2(10, 20),
            Size = new Vector2(200, 170)
        };

        var picture = EditorUi.FitPicture(body, width, height);

        Assert.Equal(left, picture.Position.X, 0.01f);
        Assert.Equal(top, picture.Position.Y, 0.01f);
        Assert.Equal(shownWidth, picture.Size.X, 0.01f);
        Assert.Equal(shownHeight, picture.Size.Y, 0.01f);
    }

    private static void BeginWindow()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Window"u8, WindowOptions));
    }

    private static void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        Assert.False(EditorUi.Initialize().IsError);
    }
}
