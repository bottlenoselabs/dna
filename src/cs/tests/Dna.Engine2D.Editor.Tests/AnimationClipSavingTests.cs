// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Text;
using System.Text.Json;

namespace bottlenoselabs.Dna.Engine2D.Editor.Tests;

[Collection(nameof(Memory))]
public sealed class AnimationClipSavingTests : IDisposable
{
    private const string Wave = """
        {
          "parts": "character.parts.json",
          "durationSeconds": 1,
          "isLooping": true,
          "tracks": {
            "Arm": [
              { "seconds": 0 },
              { "seconds": 1, "angle": 90, "offset": [4, 0] }
            ]
          }
        }

        """;

    private readonly string _name = $"saved-{Guid.NewGuid():N}.clip2d";
    private readonly string _rawPath;
    private readonly string _cookedPath;
    private AnimationClips _clips;

    public AnimationClipSavingTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        _clips = AnimationClips.Create(4);
        var cookedFolder = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "CookedAssets.txt")).Trim();
        var rawFolder = Path.GetFullPath(Path.Combine(cookedFolder, "..", "raw"));
        _cookedPath = Path.Combine(cookedFolder, "animation", _name);
        _rawPath = Path.Combine(rawFolder, "animation", _name + ".json");
        File.Copy(Path.Combine(cookedFolder, "animation", "wave.clip2d"), _cookedPath, true);
    }

    public void Dispose()
    {
        _clips.Destroy();
        Memory.Shutdown();
        File.Delete(_cookedPath);
        File.Delete(_rawPath);
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void GivenAnUnchangedClip_WhenItIsSaved_ThenItsFileStaysAsItWas(string lineEnd)
    {
        var wave = Wave.ReplaceLineEndings(lineEnd);

        Assert.Equal(wave, SaveOver(wave, AddClip()));
    }

    [Fact]
    public void GivenAClipWithChangedKeys_WhenItIsSaved_ThenTheyAreSavedAndTheRestOfTheFileStays()
    {
        var clip = AddClip();
        Assert.False(_clips.AddKey(clip, AnimationKey.Create(0, 0.25f, -MathF.PI / 4, new Vector2(0, -1.5f))).IsError);
        Assert.False(_clips.SetKey(clip, 0, AnimationKey.Create(1, 0.125f, 99 * MathF.PI / 180, Vector2.Zero)).IsError);
        Assert.False(_clips.RemoveKey(clip, 1, 1).IsError);

        var saved = SaveOver(Wave, clip);

        var expected = """
            {
              "parts": "character.parts.json",
              "durationSeconds": 1,
              "isLooping": true,
              "tracks": {
                "Body": [
                  { "seconds": 0.25, "angle": -45, "offset": [0, -1.5] }
                ],
                "Arm": [
                  { "seconds": 0.125, "angle": 99 }
                ]
              }
            }

            """;
        Assert.Equal(expected, saved);
    }

    [Theory]
    [InlineData("""{"parts": "character.parts.json", "durationSeconds": 1}""")]
    [InlineData("""{"tracks": {"Arm": [{"seconds": 0}], "Body": []}, "parts": "character.parts.json", "durationSeconds": 1}""")]
    [InlineData("""{"parts": "tracks", "durationSeconds": 1, "other": {"tracks": {}}, "tracks" : {"}\"{": []}}""")]
    public void GivenTracksAnywhereInTheFile_WhenAClipIsSaved_ThenItsTracksAreSavedAndTheRestStays(string raw)
    {
        using var before = JsonDocument.Parse(raw);
        using var after = JsonDocument.Parse(SaveOver(raw, AddClip()));

        Assert.Equal(90, after.RootElement.GetProperty("tracks").GetProperty("Arm")[1].GetProperty("angle").GetInt32());
        foreach (var property in before.RootElement.EnumerateObject())
        {
            if (property.Name != "tracks")
            {
                Assert.Equal(property.Value.GetRawText(), after.RootElement.GetProperty(property.Name).GetRawText());
            }
        }
    }

    [Fact]
    public void GivenAClipWhoseRawFileChanged_WhenItIsSaved_ThenTheFileAndTheEditsStay()
    {
        var clip = AddClip();
        var changed = Wave.Replace("90", "45", StringComparison.Ordinal);
        Assert.False(_clips.RemoveKey(clip, 1, 0).IsError);
        File.WriteAllText(_rawPath, changed);

        Assert.Equal(ErrorCode.FileChanged, AnimationClipRawFile.Save(_clips, clip).Error.Code);
        Assert.Equal(changed, File.ReadAllText(_rawPath));
        Assert.True(_clips.IsChanged(clip));
    }

    [Fact]
    public void GivenAClipWhoseRawFileChanged_WhenItIsSavedOverIt_ThenTheFileHasTheClip()
    {
        var clip = AddClip();
        var changed = Wave.Replace("90", "45", StringComparison.Ordinal);
        Assert.False(_clips.RemoveKey(clip, 1, 0).IsError);
        File.WriteAllText(_rawPath, changed);
        Assert.Equal(ErrorCode.FileChanged, AnimationClipRawFile.Save(_clips, clip).Error.Code);

        Assert.False(AnimationClipRawFile.SaveOver(_clips, clip).IsError);
        Assert.DoesNotContain("45", File.ReadAllText(_rawPath), StringComparison.Ordinal);
        Assert.False(_clips.IsChanged(clip));
    }

    [Fact]
    public void GivenAClipThatWasSavedAndNotCooked_WhenItIsSavedAgain_ThenTheFileHasItsLastEdits()
    {
        var clip = AddClip();
        File.WriteAllText(_rawPath, Wave);
        Assert.False(_clips.RemoveKey(clip, 1, 1).IsError);
        Assert.False(AnimationClipRawFile.Save(_clips, clip).IsError);
        Assert.False(_clips.RemoveKey(clip, 1, 0).IsError);

        Assert.False(AnimationClipRawFile.Save(_clips, clip).IsError);

        Assert.DoesNotContain("seconds\"", File.ReadAllText(_rawPath), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenASavedClip_WhenItIsReloaded_ThenWhatWasCookedBeforeItDoesNotReplaceIt()
    {
        var clip = AddClip();
        File.WriteAllText(_rawPath, Wave);
        Assert.False(_clips.RemoveKey(clip, 1, 0).IsError);
        Assert.False(AnimationClipRawFile.Save(_clips, clip).IsError);

        Cook(Wave + "\n");
        Assert.False(_clips.Reload(clip).Value);
        Assert.Equal(1, _clips.GetKeys(clip, 1).Length);

        Cook(File.ReadAllText(_rawPath));
        Assert.True(_clips.Reload(clip).Value);
    }

    [Fact]
    public void WhenAClipsRawFileBecomesTheOneThatWasCooked_ThenTheClipIsReloaded()
    {
        var clip = AddClip();
        var changed = Wave + "\n";
        File.WriteAllText(_rawPath, Wave);
        Cook(changed);
        Assert.False(_clips.Reload(clip).Value);

        File.WriteAllText(_rawPath, changed);

        Assert.True(_clips.Reload(clip).Value);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void GivenAClipThatWasCookedAgain_WhenItIsSaved_ThenItsFileIsWrittenOnlyIfTheClipWasReloaded(bool hasEdits)
    {
        var clip = AddClip();
        var changed = Wave + "\n";
        File.WriteAllText(_rawPath, changed);
        if (hasEdits)
        {
            Assert.False(_clips.RemoveKey(clip, 1, 0).IsError);
        }

        Cook(changed);
        Assert.Equal(!hasEdits, _clips.Reload(clip).Value);

        var saved = AnimationClipRawFile.Save(_clips, clip);

        Assert.Equal(hasEdits ? ErrorCode.FileChanged : ErrorCode.None, saved.IsError ? saved.Error.Code : ErrorCode.None);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Not a clip.")]
    [InlineData("""{"tracks": []}""")]
    [InlineData("""{"tracks": {"Arm": [""")]
    [InlineData("""{"tracks""")]
    public void GivenARawFileThatIsNotAClip_WhenAClipIsSavedOverIt_ThenTheFileStaysAsItWas(string raw)
    {
        var clip = AddClip();
        File.WriteAllText(_rawPath, raw);

        var result = AnimationClipRawFile.SaveOver(_clips, clip);

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.FileDamaged, result.Error.Code);
        Assert.Equal(raw, File.ReadAllText(_rawPath));
    }

    [Fact]
    public void GivenAFileThatCannotBeWritten_WhenItsClipIsSaved_ThenTheOldFileStays()
    {
        var clip = AddClip();
        File.WriteAllText(_rawPath, Wave);
        var folder = Directory.CreateDirectory(_rawPath + ".writing");

        var saved = AnimationClipRawFile.Save(_clips, clip);
        folder.Delete();

        Assert.Equal(ErrorCode.FileUnwritable, saved.Error.Code);
        Assert.Equal(Wave, File.ReadAllText(_rawPath));
    }

    [Fact]
    public void GivenAClipWithoutARawFile_WhenItIsSaved_ThenNoFileIsMade()
    {
        var clip = AddClip();

        Assert.Equal(ErrorCode.FileMissing, AnimationClipRawFile.Save(_clips, clip).Error.Code);
        Assert.False(File.Exists(_rawPath));
    }

    [Fact]
    public void GivenAClipThatWasAddedInCode_WhenItIsSaved_ThenItsFileIsMissing()
    {
        var options = new AnimationClipOptions { DurationSeconds = 1 };
        var inCode = _clips.Add(options, default).Value;

        Assert.Equal(ErrorCode.FileMissing, AnimationClipRawFile.Save(_clips, inCode).Error.Code);
    }

    [Fact]
    public void GivenAClipThatWasAddedInCode_WhenItIsChanged_ThenItHasNoUnsavedEdits()
    {
        var options = new AnimationClipOptions { DurationSeconds = 1 };
        Span<AnimationKey> keys = [AnimationKey.Create(0, 0, 0, Vector2.Zero)];
        var inCode = _clips.Add(options, keys).Value;

        Assert.False(_clips.AddKey(inCode, AnimationKey.Create(0, 0.5f, 1, Vector2.Zero)).IsError);

        Assert.True(_clips.IsChanged(inCode));
        Assert.False(AnimationEditor.HasUnsavedEdits(_clips));
    }

    [Fact]
    public void WhenNoClipIsSaved_ThenItsFileIsMissing()
    {
        Assert.Equal(ErrorCode.FileMissing, AnimationClipRawFile.Save(_clips, default).Error.Code);
    }

    private AnimationClip AddClip()
    {
        var added = _clips.AddFromFile(Encoding.UTF8.GetBytes("animation/" + _name));
        Assert.False(added.IsError);
        return added.Value;
    }

    private void Cook(string raw)
    {
        const int rawHashOffset = 20;
        var cooked = File.ReadAllBytes(_cookedPath);
        BinaryPrimitives.WriteUInt64LittleEndian(cooked.AsSpan(rawHashOffset), FileHash.Create(Encoding.UTF8.GetBytes(raw)));
        File.WriteAllBytes(_cookedPath, cooked);
    }

    private string SaveOver(string raw, AnimationClip clip)
    {
        File.WriteAllText(_rawPath, raw, new UTF8Encoding(false));
        Assert.False(AnimationClipRawFile.SaveOver(_clips, clip).IsError);
        return File.ReadAllText(_rawPath);
    }
}
