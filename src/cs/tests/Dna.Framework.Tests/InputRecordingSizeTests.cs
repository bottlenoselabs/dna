// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class InputRecordingSizeTests : IDisposable
{
    private const string Sizes = """
        1 Size 32 24
        3 Size 0 0
        4 Size 20 40
        5 Time 0.01

        """;

    private readonly string _folder = Directory.CreateTempSubdirectory("dna-sizes-").FullName;

    public InputRecordingSizeTests()
    {
        Memory.Shutdown();
        LogMessages.Capture();
    }

    private string ReplayPath => Path.Combine(_folder, "replay.txt");

    private string RecordingPath => Path.Combine(_folder, "recording.txt");

    public void Dispose()
    {
        Directory.Delete(_folder, true);
        LogMessages.Release();
        TestMemory.InitializeShared();
    }

    [Fact]
    public void GivenARecordingWithSizes_WhenAGameOfAnotherSizeReplaysIt_ThenEachFrameHasTheRecordingsSize()
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        System.IO.File.WriteAllText(ReplayPath, Sizes);

        Assert.Equal(0, App.Run<SizedGame>(CreateOptions()));

        Assert.Equal([(32, 24), (32, 24), (0, 0), (20, 40), (20, 40)], SizedGame.Sizes);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenARecordingWithSizes_WhenAGameWithAWindowReplaysIt_ThenEachFrameHasTheRecordingsSize()
    {
        var isWindowsInCI = OperatingSystem.IsWindows() && Environment.GetEnvironmentVariable("CI") == "true";
        Assert.SkipUnless(isWindowsInCI, "It opens a window, so it runs only in CI, on Windows.");
        System.IO.File.WriteAllText(ReplayPath, Sizes);
        var options = CreateOptions() with { HasWindow = true };

        Assert.Equal(0, App.Run<SizedGame>(options));

        Assert.Equal([(32, 24), (32, 24), (0, 0), (20, 40), (20, 40)], SizedGame.Sizes);
    }

    [Fact]
    public void GivenARecordingWithSizes_WhenItsReplayIsRecorded_ThenTheRecordingHasTheSameSizes()
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        System.IO.File.WriteAllText(ReplayPath, Sizes);

        Assert.Equal(0, App.Run<SizedGame>(CreateOptions()));

        var sizeLines = System.IO.File.ReadLines(RecordingPath).Where(line => line.Contains(" Size ", StringComparison.Ordinal));
        Assert.Equal(["1 Size 32 24", "3 Size 0 0", "4 Size 20 40"], sizeLines);
    }

    [Fact]
    public void GivenARecordingWithoutSizes_WhenAGameReplaysIt_ThenEachFrameHasTheGamesSize()
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        System.IO.File.WriteAllText(ReplayPath, "2 Time 0.01\n");

        Assert.Equal(0, App.Run<SizedGame>(CreateOptions()));

        Assert.Equal([(16, 16), (16, 16)], SizedGame.Sizes);
    }

    [Fact]
    public void GivenARecordingWithSizes_WhenItsReplayWritesImages_ThenEachImageHasItsFramesSize()
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        TestGpu.SkipUnlessItDraws();
        System.IO.File.WriteAllText(ReplayPath, Sizes);

        Assert.Equal(0, App.Run<SizedGame>(CreateOptions()));

        Assert.Equal((32, 24), ReadPngSize("000002.png"));
        Assert.False(System.IO.File.Exists(Path.Combine(_folder, "000003.png")));
        Assert.Equal((20, 40), ReadPngSize("000005.png"));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenARecordingOfALargeImage_WhenItsReplayWritesImages_ThenTheyDoNotUseTheGamesMemoryBudget()
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        TestGpu.SkipUnlessItDraws();
        System.IO.File.WriteAllText(ReplayPath, "1 Size 2048 1024\n");
        var options = CreateOptions() with { Memory = new MemoryOptions { GeneralBudget = 8 * MemoryOptions.Megabyte } };

        Assert.Equal(0, App.Run<SizedGame>(options));

        Assert.Equal((2048, 1024), ReadPngSize("000001.png"));
        Assert.Empty(LogMessages.Messages);
    }

    private AppOptions CreateOptions()
    {
        return new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            Automation = new AppAutomationOptions
            {
                FrameTime = TimeSpan.FromMilliseconds(10),
                ReplayInput = Encoding.UTF8.GetBytes(ReplayPath),
                RecordInput = Encoding.UTF8.GetBytes(RecordingPath),
                ImageFolder = Encoding.UTF8.GetBytes(_folder)
            }
        };
    }

    private static ErrorCode InitializeGpuAlone()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        var result = GpuDevice.Initialize(default);
        GpuDevice.Shutdown();
        Memory.Shutdown();
        return result.IsError ? result.Error.Code : ErrorCode.None;
    }

    private (int Width, int Height) ReadPngSize(string name)
    {
        var image = PngImage.Read(System.IO.File.ReadAllBytes(Path.Combine(_folder, name)));
        return (image.Width, image.Height);
    }
}
