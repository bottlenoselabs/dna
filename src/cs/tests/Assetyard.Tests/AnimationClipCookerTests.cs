// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Assetyard.Tests;

public sealed class AnimationClipCookerTests : IDisposable
{
    private const string Parts = """{"parts": ["Body", "Head", "Arm"]}""";

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("assetyard-tests-");
    private readonly string _rawFolder;
    private readonly string _cookedFolder;

    public AnimationClipCookerTests()
    {
        _rawFolder = _folder.CreateSubdirectory(Path.Combine("Game", "Assets", "Raw", "Characters")).FullName;
        _cookedFolder = Path.Combine(_folder.FullName, "Game", "Assets", "Cooked", "None", "Characters");
        File.WriteAllText(Path.Combine(_rawFolder, "Character.parts.json"), Parts);
    }

    public void Dispose()
    {
        _folder.Delete(true);
    }

    [Fact]
    public void AClipCooksItsKeysByTrackInTheOrderOfItsParts()
    {
        WriteClip("""
            {
              "parts": "Character.parts.json",
              "durationSeconds": 0.5,
              "isLooping": true,
              "tracks": {
                "Arm": [{"seconds": 0, "angle": 90}],
                "Body": [{"seconds": 0, "offset": [1, -2]}, {"seconds": 0.25, "angle": -45}]
              }
            }
            """);

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        var bytes = ReadCookedClip();
        Assert.Equal(AnimationClipCooker.HeaderSize + (3 * AnimationClipCooker.KeySize), bytes.Length);
        Assert.Equal(0.5f, BinaryPrimitives.ReadSingleLittleEndian(bytes));
        Assert.Equal(1, BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(4)));
        Assert.Equal(3, BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(8)));
        Assert.Equal(new AnimationClipKey(0, 0, 0, 1, -2), ReadKey(bytes, 0));
        Assert.Equal(new AnimationClipKey(0, 0.25f, -MathF.PI / 4, 0, 0), ReadKey(bytes, 1));
        Assert.Equal(new AnimationClipKey(2, 0, MathF.PI / 2, 0, 0), ReadKey(bytes, 2));
    }

    [Fact]
    public void AClipWithoutTracksOrIsLoopingCooksNoKeysAndDoesntLoop()
    {
        WriteClip("""{"parts": "Character.parts.json", "durationSeconds": 1}""");

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        var bytes = ReadCookedClip();
        Assert.Equal(AnimationClipCooker.HeaderSize, bytes.Length);
        Assert.Equal(0, BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(4)));
        Assert.Equal(0, BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(8)));
    }

    [Fact]
    public void APartsFileIsntCookedOnItsOwn()
    {
        WriteClip("""{"parts": "Character.parts.json", "durationSeconds": 1}""");

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.Equal(["Run.clip"], Directory.EnumerateFiles(_cookedFolder).Select(Path.GetFileName));
    }

    [Fact]
    public void AClipIsCookedAgainOnlyAfterItOrItsPartsChange()
    {
        WriteClip("""{"parts": "Character.parts.json", "durationSeconds": 1}""");
        var cookedPath = Path.Combine(_cookedFolder, "Run.clip");
        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));
        var later = DateTime.UtcNow.AddMinutes(1);
        File.SetLastWriteTimeUtc(cookedPath, later);

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));
        Assert.Equal(later, File.GetLastWriteTimeUtc(cookedPath));

        File.SetLastWriteTimeUtc(Path.Combine(_rawFolder, "Character.parts.json"), later.AddMinutes(1));
        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));
        Assert.NotEqual(later, File.GetLastWriteTimeUtc(cookedPath));
    }

    [Theory]
    [InlineData("Not JSON.")]
    [InlineData("""{"durationSeconds": 1}""")]
    [InlineData("""{"parts": "Other.parts.json", "durationSeconds": 1}""")]
    [InlineData("""{"parts": "Character.parts.json"}""")]
    [InlineData("""{"parts": "Character.parts.json", "durationSeconds": 0}""")]
    [InlineData("""{"parts": "Character.parts.json", "durationSeconds": 1, "isLooping": "yes"}""")]
    [InlineData("""{"parts": "Character.parts.json", "durationSeconds": 1, "speed": 2}""")]
    [InlineData("""{"parts": "Character.parts.json", "durationSeconds": 1, "tracks": {"Leg": [{"seconds": 0}]}}""")]
    [InlineData("""{"parts": "Character.parts.json", "durationSeconds": 1, "tracks": {"Body": [{"seconds": 2}]}}""")]
    [InlineData("""{"parts": "Character.parts.json", "durationSeconds": 1, "tracks": {"Body": [{"seconds": 0.5}, {"seconds": 0.5}]}}""")]
    [InlineData("""{"parts": "Character.parts.json", "durationSeconds": 1, "tracks": {"Body": [{"angle": 30}]}}""")]
    [InlineData("""{"parts": "Character.parts.json", "durationSeconds": 1, "tracks": {"Body": [{"seconds": 0, "offset": [1]}]}}""")]
    [InlineData("""{"parts": "Character.parts.json", "durationSeconds": 1, "tracks": {"Body": [{"seconds": 0, "turn": 1}]}}""")]
    [InlineData("""{"parts": "Character.parts.json", "durationSeconds": 1, "tracks": {"Body": {"seconds": 0}}}""")]
    public void AClipThatCantBeCookedFailsTheCook(string clip)
    {
        WriteClip(clip);

        Assert.Equal(CommandLine.Failure, Cooker.Cook(CreateOptions()));

        Assert.False(File.Exists(Path.Combine(_cookedFolder, "Run.clip")));
    }

    [Theory]
    [InlineData("""{"parts": []}""")]
    [InlineData("""{"parts": ["Body", "Body"]}""")]
    [InlineData("""{"parts": ["Body", 1]}""")]
    [InlineData("""{"names": ["Body"]}""")]
    public void AClipWithAPartsFileThatCantBeReadFailsTheCook(string parts)
    {
        File.WriteAllText(Path.Combine(_rawFolder, "Character.parts.json"), parts);
        WriteClip("""{"parts": "Character.parts.json", "durationSeconds": 1}""");

        Assert.Equal(CommandLine.Failure, Cooker.Cook(CreateOptions()));
    }

    [Fact]
    public void APartsFileWithMoreThanATrackCanHoldFailsTheCook()
    {
        var names = Enumerable.Range(0, AnimationClipCooker.LargestTrackCount + 1).Select(index => $"\"Part{index}\"");
        File.WriteAllText(Path.Combine(_rawFolder, "Character.parts.json"), $"{{\"parts\": [{string.Join(", ", names)}]}}");
        WriteClip("""{"parts": "Character.parts.json", "durationSeconds": 1}""");

        Assert.Equal(CommandLine.Failure, Cooker.Cook(CreateOptions()));
    }

    private static AnimationClipKey ReadKey(byte[] bytes, int index)
    {
        var key = bytes.AsSpan(AnimationClipCooker.HeaderSize + (index * AnimationClipCooker.KeySize), AnimationClipCooker.KeySize);
        return new AnimationClipKey(
            BinaryPrimitives.ReadInt32LittleEndian(key),
            BinaryPrimitives.ReadSingleLittleEndian(key[4..]),
            BinaryPrimitives.ReadSingleLittleEndian(key[8..]),
            BinaryPrimitives.ReadSingleLittleEndian(key[12..]),
            BinaryPrimitives.ReadSingleLittleEndian(key[16..]));
    }

    private void WriteClip(string clip)
    {
        File.WriteAllText(Path.Combine(_rawFolder, "Run.clip.json"), clip);
    }

    private byte[] ReadCookedClip()
    {
        return File.ReadAllBytes(Path.Combine(_cookedFolder, "Run.clip"));
    }

    private CookOptions CreateOptions()
    {
        return new CookOptions
        {
            Folder = _folder.FullName,
            GpuApi = GpuApi.None,
            SlangCompiler = "slangc"
        };
    }
}
