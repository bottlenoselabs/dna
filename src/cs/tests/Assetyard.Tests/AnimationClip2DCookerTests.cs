// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Text;
using bottlenoselabs.Dna.Engine2D;

namespace bottlenoselabs.Assetyard.Tests;

public sealed class AnimationClip2DCookerTests : IDisposable
{
    private const string Parts = """{"parts": ["Body", "Head", "Arm"]}""";

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("assetyard-tests-");
    private readonly string _rawFolder;
    private readonly string _cookedFolder;

    public AnimationClip2DCookerTests()
    {
        _rawFolder = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw", "characters")).FullName;
        _cookedFolder = Path.Combine(_folder.FullName, "Game", "assets", "cooked", "characters");
        File.WriteAllText(Path.Combine(_rawFolder, "character.parts.json"), Parts);
    }

    public void Dispose()
    {
        _folder.Delete(true);
    }

    [Fact]
    public void WhenAClipIsCooked_ThenItsKeysAreByTrackInTheOrderOfItsParts()
    {
        WriteClip("""
            {
              "parts": "character.parts.json",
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
        Assert.Equal(0.5f, BinaryPrimitives.ReadSingleLittleEndian(bytes.AsSpan(4)));
        Assert.Equal(1, BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(8)));
        Assert.Equal(3, BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(12)));
        Assert.Equal(3, BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(16)));
        Assert.Equal(new AnimationClip2DKey(0, 0, 0, 1, -2), ReadKey(bytes, 0));
        Assert.Equal(new AnimationClip2DKey(0, 0.25f, -MathF.PI / 4, 0, 0), ReadKey(bytes, 1));
        Assert.Equal(new AnimationClip2DKey(2, 0, MathF.PI / 2, 0, 0), ReadKey(bytes, 2));
        Assert.Equal(["Body", "Head", "Arm"], ReadNames(bytes, 3, 3));
    }

    [Fact]
    public void GivenAClipWithoutTracksOrLooping_WhenItIsCooked_ThenItHasNoKeysAndDoesNotLoop()
    {
        WriteClip("""{"parts": "character.parts.json", "durationSeconds": 1}""");

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        var bytes = ReadCookedClip();
        Assert.Equal(0, BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(8)));
        Assert.Equal(0, BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(16)));
        Assert.Equal(["Body", "Head", "Arm"], ReadNames(bytes, 3, 0));
    }

    [Fact]
    public void GivenAClipWithAPartsFile_WhenItIsCooked_ThenThePartsFileIsNotCookedOnItsOwn()
    {
        WriteClip("""{"parts": "character.parts.json", "durationSeconds": 1}""");

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.Equal(["run.clip2d"], Directory.EnumerateFiles(_cookedFolder).Select(Path.GetFileName));
    }

    [Fact]
    public void GivenACookedClip_WhenItIsCookedWithoutAChange_ThenItIsNotCookedAgain()
    {
        WriteClip("""{"parts": "character.parts.json", "durationSeconds": 1}""");
        var cookedPath = Path.Combine(_cookedFolder, "run.clip2d");
        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));
        var later = DateTime.UtcNow.AddMinutes(1);
        File.SetLastWriteTimeUtc(cookedPath, later);

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.Equal(later, File.GetLastWriteTimeUtc(cookedPath));
    }

    [Fact]
    public void GivenACookedClip_WhenItsPartsChange_ThenItIsCookedAgain()
    {
        WriteClip("""{"parts": "character.parts.json", "durationSeconds": 1}""");
        var cookedPath = Path.Combine(_cookedFolder, "run.clip2d");
        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));
        var later = DateTime.UtcNow.AddMinutes(1);
        File.SetLastWriteTimeUtc(cookedPath, later);
        File.AppendAllText(Path.Combine(_rawFolder, "character.parts.json"), "\n");

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.NotEqual(later, File.GetLastWriteTimeUtc(cookedPath));
    }

    [Fact]
    public void GivenAClipThatAnOlderAssetyardCooked_WhenItIsCooked_ThenItIsCookedAgain()
    {
        WriteClip("""{"parts": "character.parts.json", "durationSeconds": 1}""");
        var cookedPath = Path.Combine(_cookedFolder, "run.clip2d");
        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));
        var cooked = File.ReadAllBytes(cookedPath);
        File.WriteAllBytes(cookedPath, cooked[sizeof(int)..]);
        File.SetLastWriteTimeUtc(cookedPath, DateTime.UtcNow.AddMinutes(1));

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.Equal(cooked, File.ReadAllBytes(cookedPath));
    }

    [Fact]
    public void WhenAClipIsCooked_ThenItHasTheHashOfItsRawFile()
    {
        WriteClip("""{"parts": "character.parts.json", "durationSeconds": 1}""");
        var raw = File.ReadAllBytes(Path.Combine(_rawFolder, "run.clip2d.json"));

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.Equal(FileHash.Create(raw), BinaryPrimitives.ReadUInt64LittleEndian(ReadCookedClip().AsSpan(20)));
    }

    [Theory]
    [InlineData("Not JSON.")]
    [InlineData("""{"durationSeconds": 1}""")]
    [InlineData("""{"parts": "other.parts.json", "durationSeconds": 1}""")]
    [InlineData("""{"parts": "Character.parts.json", "durationSeconds": 1}""")]
    [InlineData("""{"parts": "character.parts.json"}""")]
    [InlineData("""{"parts": "character.parts.json", "durationSeconds": 0}""")]
    [InlineData("""{"parts": "character.parts.json", "durationSeconds": 1, "isLooping": "yes"}""")]
    [InlineData("""{"parts": "character.parts.json", "durationSeconds": 1, "speed": 2}""")]
    [InlineData("""{"parts": "character.parts.json", "durationSeconds": 1, "tracks": {"Leg": [{"seconds": 0}]}}""")]
    [InlineData("""{"parts": "character.parts.json", "durationSeconds": 1, "tracks": {"Body": [{"seconds": 2}]}}""")]
    [InlineData("""{"parts": "character.parts.json", "durationSeconds": 1, "tracks": {"Body": [{"seconds": 0.5}, {"seconds": 0.5}]}}""")]
    [InlineData("""{"parts": "character.parts.json", "durationSeconds": 1, "tracks": {"Body": [{"angle": 30}]}}""")]
    [InlineData("""{"parts": "character.parts.json", "durationSeconds": 1, "tracks": {"Body": [{"seconds": 0, "offset": [1]}]}}""")]
    [InlineData("""{"parts": "character.parts.json", "durationSeconds": 1, "tracks": {"Body": [{"seconds": 0, "turn": 1}]}}""")]
    [InlineData("""{"parts": "character.parts.json", "durationSeconds": 1, "tracks": {"Body": {"seconds": 0}}}""")]
    public void GivenAClipThatCannotBeCooked_WhenItIsCooked_ThenTheCookFails(string clip)
    {
        WriteClip(clip);

        Assert.Equal(CommandLine.Failure, Cooker.Cook(CreateOptions()));

        Assert.False(File.Exists(Path.Combine(_cookedFolder, "run.clip2d")));
    }

    [Theory]
    [InlineData("""{"parts": []}""")]
    [InlineData("""{"parts": ["Body", "Body"]}""")]
    [InlineData("""{"parts": ["Body", 1]}""")]
    [InlineData("""{"names": ["Body"]}""")]
    public void GivenAPartsFileThatCannotBeRead_WhenAClipIsCooked_ThenTheCookFails(string parts)
    {
        File.WriteAllText(Path.Combine(_rawFolder, "character.parts.json"), parts);
        WriteClip("""{"parts": "character.parts.json", "durationSeconds": 1}""");

        Assert.Equal(CommandLine.Failure, Cooker.Cook(CreateOptions()));
    }

    [Fact]
    public void GivenAPartsFileWithMoreThanATrackCanHold_WhenAClipIsCooked_ThenTheCookFails()
    {
        var names = Enumerable.Range(0, AnimationClip2DCooker.LargestTrackCount + 1).Select(index => $"\"Part{index}\"");
        File.WriteAllText(Path.Combine(_rawFolder, "character.parts.json"), $"{{\"parts\": [{string.Join(", ", names)}]}}");
        WriteClip("""{"parts": "character.parts.json", "durationSeconds": 1}""");

        Assert.Equal(CommandLine.Failure, Cooker.Cook(CreateOptions()));
    }

    private static AnimationClip2DKey ReadKey(byte[] bytes, int index)
    {
        var key = bytes.AsSpan(AnimationClip2DCooker.HeaderSize + (index * AnimationClip2DCooker.KeySize), AnimationClip2DCooker.KeySize);
        return new AnimationClip2DKey(
            BinaryPrimitives.ReadInt32LittleEndian(key),
            BinaryPrimitives.ReadSingleLittleEndian(key[4..]),
            BinaryPrimitives.ReadSingleLittleEndian(key[8..]),
            BinaryPrimitives.ReadSingleLittleEndian(key[12..]),
            BinaryPrimitives.ReadSingleLittleEndian(key[16..]));
    }

    private static List<string> ReadNames(
        byte[] bytes,
        int trackCount,
        int keyCount)
    {
        var names = new List<string>();
        var offset = AnimationClip2DCooker.HeaderSize + (keyCount * AnimationClip2DCooker.KeySize);
        for (var track = 0; track < trackCount; track++)
        {
            var length = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(offset));
            names.Add(Encoding.UTF8.GetString(bytes, offset + sizeof(int), length));
            offset += sizeof(int) + length;
        }

        Assert.Equal(bytes.Length, offset);
        return names;
    }

    private void WriteClip(string clip)
    {
        File.WriteAllText(Path.Combine(_rawFolder, "run.clip2d.json"), clip);
    }

    private byte[] ReadCookedClip()
    {
        return File.ReadAllBytes(Path.Combine(_cookedFolder, "run.clip2d"));
    }

    private CookOptions CreateOptions()
    {
        return new CookOptions
        {
            Folder = _folder.FullName,
            GpuApi = GpuApi.None,
            SlangCompiler = "slangc",
            DnaAssetsFolder = null
        };
    }
}
