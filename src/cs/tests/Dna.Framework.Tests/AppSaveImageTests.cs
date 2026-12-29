// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class AppSaveImageTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("dna-saved-").FullName;
    private readonly string _id = "dna-tests-" + Guid.NewGuid().ToString("N")[..16];

    public AppSaveImageTests()
    {
        Memory.Shutdown();
        LogMessages.Capture();
        SavingGame.Folder = FileFolder.System;
        SavingGame.Paths = [GetPath("saved.png")];
    }

    public void Dispose()
    {
        Directory.Delete(_folder, true);
        App.IsRunningWhileHidden = false;
        LogMessages.Release();
        TestMemory.InitializeShared();
    }

    [Fact]
    public void WhenAGameSavesAnImage_ThenItIsOfTheNextFrame()
    {
        SkipUnlessItDraws();

        Assert.Equal(0, App.Run<SavingGame>(CreateOptions()));

        var image = ReadImage("saved.png");
        Assert.Equal((SavingGame.Width, SavingGame.Height), (image.Width, image.Height));
        Assert.All(image.Pixels.Chunk(3), static pixel => Assert.Equal([0, 0, 255], pixel));
        Assert.Equal([AppImageStatus.None, AppImageStatus.None, AppImageStatus.Waiting, AppImageStatus.Saved, AppImageStatus.Saved], SavingGame.Statuses);
        Assert.Equal(["Saved an image of the game: " + Path.Combine(_folder, "saved.png")], LogMessages.Messages);
        Assert.Equal(AppImageStatus.None, App.ImageStatus);
    }

    [Fact]
    public void GivenAnImageThatWaits_WhenAnotherIsAsked_ThenItIsRefusedAndTheFirstIsSaved()
    {
        SkipUnlessItDraws();
        SavingGame.Paths = [GetPath("first.png"), GetPath("second.png")];

        Assert.Equal(0, App.Run<SavingGame>(CreateOptions()));

        Assert.Equal(["first.png"], Directory.GetFiles(_folder).Select(Path.GetFileName));
        Assert.Equal(ErrorCode.NotSupported, SavingGame.Refused);
        Assert.Equal(AppImageStatus.Saved, SavingGame.Statuses[^1]);
    }

    [Fact]
    public void GivenAnImageThatWaits_WhenTheGameEnds_ThenTheLogSaysThatItIsNotSaved()
    {
        SkipUnlessItDraws();
        var options = CreateOptions() with { Automation = new AppAutomationOptions { FrameCount = 2 } };

        Assert.Equal(0, App.Run<SavingGame>(options));

        Assert.Contains("wasn't saved", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        Assert.Empty(Directory.GetFiles(_folder));
        Assert.Equal(AppImageStatus.None, App.ImageStatus);
    }

    [Fact]
    public void GivenAFolderThatIsNotThere_WhenAGameSavesAnImage_ThenItFailsAndTheGameGoesOn()
    {
        SkipUnlessItDraws();
        SavingGame.Paths = [GetPath("missing/saved.png")];

        Assert.Equal(0, App.Run<SavingGame>(CreateOptions()));

        Assert.Equal(SavingGame.FrameCount, SavingGame.Statuses.Count);
        Assert.Equal(AppImageStatus.Failed, SavingGame.Statuses[^1]);
        Assert.Contains("couldn't be saved", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAReplayOfAFrameWithoutAnImage_WhenAGameSavesAnImage_ThenItIsOfTheNextFrameWithOne()
    {
        SkipUnlessItDraws();
        var replayPath = Path.Combine(_folder, "replay.txt");
        System.IO.File.WriteAllText(replayPath, "1 Size 32 24\n3 Size 0 0\n4 Size 20 40\n5 Time 0.01\n");
        var options = CreateOptions() with { Automation = new AppAutomationOptions { ReplayInput = Encoding.UTF8.GetBytes(replayPath) } };

        Assert.Equal(0, App.Run<SavingGame>(options));

        var image = ReadImage("saved.png");
        Assert.Equal((20, 40), (image.Width, image.Height));
        Assert.Equal([AppImageStatus.None, AppImageStatus.None, AppImageStatus.Waiting, AppImageStatus.Waiting, AppImageStatus.Saved], SavingGame.Statuses);
    }

    [Fact]
    public void WhenAGameSavesAnImageInThePlayersFolder_ThenTheLogHasItsWholePath()
    {
        SkipUnlessItDraws();
        SavingGame.Folder = FileFolder.PlayerData;
        SavingGame.Paths = ["images/saved.png"u8.ToArray()];

        Assert.Equal(0, App.Run<SavingGame>(CreateOptions()));

        var path = Assert.Single(LogMessages.Messages)["Saved an image of the game: ".Length..];
        Assert.True(Path.IsPathFullyQualified(path), path);
        Assert.True(System.IO.File.Exists(path), path);
        var playerFolder = Path.GetDirectoryName(Path.GetDirectoryName(path))!;
        Assert.Equal(_id, Path.GetFileName(playerFolder));
        Directory.Delete(playerFolder, true);
    }

    [Fact]
    public void GivenNoGpu_WhenAGameSavesAnImage_ThenItIsRefused()
    {
        Assert.SkipWhen(TestGpu.Draws, "Built with a GPU, so images are saved.");

        Assert.Equal(0, App.Run<SavingGame>(CreateOptions()));

        Assert.Equal(ErrorCode.NotSupported, SavingGame.Refused);
        Assert.Equal(AppImageStatus.None, SavingGame.Statuses[^1]);
        Assert.Empty(Directory.GetFiles(_folder));
    }

    private static void SkipUnlessItDraws()
    {
        TestGpu.SkipUnlessItDraws();
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        var result = GpuDevice.Initialize(default);
        GpuDevice.Shutdown();
        Memory.Shutdown();
        Assert.SkipWhen(result.IsError && result.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
    }

    private AppOptions CreateOptions()
    {
        return new AppOptions
        {
            Id = Encoding.UTF8.GetBytes(_id),
            HasWindow = false,
            Width = SavingGame.Width,
            Height = SavingGame.Height
        };
    }

    private byte[] GetPath(string name)
    {
        return Encoding.UTF8.GetBytes(Path.Combine(_folder, name));
    }

    private PngImage ReadImage(string name)
    {
        return PngImage.Read(System.IO.File.ReadAllBytes(Path.Combine(_folder, name)));
    }
}
