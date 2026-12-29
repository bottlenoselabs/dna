// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Engine2D.Editor.Tests;

[Collection(nameof(Memory))]
public sealed class SavingInAReplayTests : IDisposable
{
    private const string EmptyMap = """{"rows": []}""";
    private const string EmptyClip = """{"tracks": {}}""";

    private readonly string _name = $"replayed-{Guid.NewGuid():N}";
    private readonly string _inputPath;
    private readonly string _cookedMapPath;
    private readonly string _cookedClipPath;
    private readonly string _rawMapPath;
    private readonly string _rawClipPath;

    public SavingInAReplayTests()
    {
        var cookedFolder = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "CookedAssets.txt")).Trim();
        var rawFolder = Path.GetFullPath(Path.Combine(cookedFolder, "..", "raw"));
        _inputPath = Path.Combine(Path.GetTempPath(), _name + ".txt");
        _cookedMapPath = Path.Combine(cookedFolder, "maps", _name + ".map2d");
        _cookedClipPath = Path.Combine(cookedFolder, "animation", _name + ".clip2d");
        _rawMapPath = Path.Combine(rawFolder, "maps", _name + ".map2d.json");
        _rawClipPath = Path.Combine(rawFolder, "animation", _name + ".clip2d.json");
        File.Copy(Path.Combine(cookedFolder, "maps", "hills.map2d"), _cookedMapPath);
        File.Copy(Path.Combine(cookedFolder, "animation", "wave.clip2d"), _cookedClipPath);
        File.WriteAllText(_rawMapPath, EmptyMap);
        File.WriteAllText(_rawClipPath, EmptyClip);
        File.WriteAllText(_inputPath, "1 KeyDown Space\n");
        SavingGame.MapPath = $"maps/{_name}.map2d";
        SavingGame.ClipPath = $"animation/{_name}.clip2d";
    }

    public void Dispose()
    {
        File.Delete(_inputPath);
        File.Delete(_cookedMapPath);
        File.Delete(_cookedClipPath);
        File.Delete(_rawMapPath);
        File.Delete(_rawClipPath);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhenAGameSavesAMapAndAClip_ThenOnlyAReplayLeavesTheRawFilesAsTheyWere(bool isReplaying)
    {
        Assert.SkipWhen(InitializeGpuAlone() == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            Automation = new AppAutomationOptions
            {
                FrameCount = 1,
                ReplayInput = isReplaying ? Encoding.UTF8.GetBytes(_inputPath) : default
            }
        };

        Assert.Equal(0, App.Run<SavingGame>(appOptions));

        Assert.True(SavingGame.IsMapSaved);
        Assert.True(SavingGame.IsClipSaved);
        Assert.True(SavingGame.IsClipUnsavedOnlyBefore);
        Assert.Equal(isReplaying, File.ReadAllText(_rawMapPath) == EmptyMap);
        Assert.Equal(isReplaying, File.ReadAllText(_rawClipPath) == EmptyClip);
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
