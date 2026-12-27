// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class GameImagesTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dna-images-" + Guid.NewGuid().ToString("N"));

    public GameImagesTests()
    {
        Memory.Shutdown();
        LogMessages.Capture();
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, true);
        }

        Game.IsRunningWhileHidden = false;
        LogMessages.Release();
        TestMemory.InitializeShared();
    }

    [Fact]
    public void GivenAnImageInterval_WhenAGameRuns_ThenItWritesAnImageOfEveryNthFrame()
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        TestGpu.SkipUnlessItDraws();
        var gameOptions = new GameOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = WindowlessGame.Width,
            Height = WindowlessGame.Height,
            Automation = new GameAutomationOptions
            {
                ImageFolder = Encoding.UTF8.GetBytes(_folder),
                ImageInterval = 2
            }
        };

        Assert.Equal(WindowlessGame.ExitCode, Game.Run<WindowlessGame>(gameOptions));

        var names = Directory.GetFiles(_folder).Select(Path.GetFileName).Order(StringComparer.Ordinal);
        Assert.Equal(["000002.png", "000004.png"], names);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAnImageFolder_WhenAGameRuns_ThenItWritesAnImageOfWhatEachFrameDrew()
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        TestGpu.SkipUnlessItDraws();
        var gameOptions = new GameOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = WindowlessGame.Width,
            Height = WindowlessGame.Height,
            Automation = new GameAutomationOptions
            {
                ImageFolder = Encoding.UTF8.GetBytes(_folder + "/")
            }
        };

        Assert.Equal(WindowlessGame.ExitCode, Game.Run<WindowlessGame>(gameOptions));

        Assert.Equal(WindowlessGame.FrameCount, Directory.GetFiles(_folder).Length);
        var first = PngImage.Read(System.IO.File.ReadAllBytes(Path.Combine(_folder, "000001.png")));
        var last = PngImage.Read(System.IO.File.ReadAllBytes(Path.Combine(_folder, "000005.png")));
        Assert.Equal(WindowlessGame.Width, last.Width);
        Assert.Equal(WindowlessGame.Height, last.Height);
        Assert.All(first.Pixels, static value => Assert.Equal(0, value));
        Assert.All(last.Pixels.Chunk(3), static pixel => Assert.Equal([0, 0, 255], pixel));
    }

    [Fact]
    public void GivenNoGpu_WhenAGameRuns_ThenItWritesNoImages()
    {
        Assert.SkipWhen(TestGpu.Draws, "Built with a GPU, so images are written.");
        var gameOptions = new GameOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = WindowlessGame.Width,
            Height = WindowlessGame.Height,
            Automation = new GameAutomationOptions
            {
                ImageFolder = Encoding.UTF8.GetBytes(_folder)
            }
        };

        Assert.Equal(WindowlessGame.ExitCode, Game.Run<WindowlessGame>(gameOptions));

        Assert.False(Directory.Exists(_folder));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenAGameHasAWindowOrNoGpu_ThenImagesAreNotPossible()
    {
        Assert.False(GameImages.IsPossible(true));
        Assert.Equal(TestGpu.Draws, GameImages.IsPossible(false));
    }

    private static ErrorCode InitializeGpuAlone()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        var result = GpuDevice.Initialize(default);
        GpuDevice.Shutdown();
        Memory.Shutdown();
        return result.IsError ? result.Error.Code : ErrorCode.None;
    }
}
