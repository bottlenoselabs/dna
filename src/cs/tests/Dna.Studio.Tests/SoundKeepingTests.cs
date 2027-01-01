// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;
using System.Text.Json;

namespace bottlenoselabs.Dna.Studio.Tests;

[Collection(nameof(AppSharedState))]
public sealed class SoundKeepingTests
{
    [Fact]
    public void GivenAGameWithoutSounds_WhenOneIsKept_ThenTheGameHasItAndItsOrigin()
    {
        using var sound = CreateSound();
        sound.Make("A \"big\" laser\\");

        sound.Keep("laser-2");

        Assert.Equal("Kept in Fake, as sounds/laser-2.sound.json.", sound.Result);
        var recipe = sound.ReadAsset("sounds/laser-2.sound.json");
        Assert.Equal("{\"layers\": []}\n", recipe);
        using var origin = JsonDocument.Parse(sound.ReadAsset("sounds/laser-2.origin.json"));
        var root = origin.RootElement;
        Assert.Equal("A \"big\" laser\\", root.GetProperty("prompt").GetString());
        Assert.Equal("Claude Code", root.GetProperty("service").GetString());
        Assert.Equal("claude-test", root.GetProperty("model").GetString());
        Assert.Matches("^20[0-9]{2}-[0-9]{2}-[0-9]{2}$", root.GetProperty("date").GetString());
        Assert.Equal($"{Utf8.GetHash(Encoding.UTF8.GetBytes(recipe)):x16}", root.GetProperty("hash").GetString());
    }

    [Theory]
    [InlineData("jump.sound.json")]
    [InlineData("jump.wav")]
    public void GivenASoundWithTheName_WhenAnotherIsKept_ThenTheFirstIsNotChanged(string file)
    {
        using var sound = CreateSound();
        sound.Make("A jump");
        _ = Directory.CreateDirectory(sound.GetAssetPath("sounds"));
        System.IO.File.WriteAllText(sound.GetAssetPath("sounds/" + file), "mine");

        sound.Keep("jump");

        Assert.Equal("Fake has a sound named jump, and it's locked. Choose another name.", sound.Result);
        Assert.Equal("mine", sound.ReadAsset("sounds/" + file));
        Assert.Equal([sound.GetAssetPath("sounds/" + file)], Directory.GetFiles(sound.GetAssetPath("sounds")));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Jump")]
    [InlineData("big jump")]
    [InlineData("../jump")]
    [InlineData("jump.old")]
    public void WhenASoundIsKeptWithANameThatIsNotAllowed_ThenNothingIsWritten(string name)
    {
        using var sound = CreateSound();
        sound.Make("A jump");

        sound.Keep(name);

        Assert.StartsWith("Give the sound a name", sound.Result, StringComparison.Ordinal);
        Assert.False(Directory.Exists(sound.GetAssetPath("sounds")));
    }

    [Fact]
    public void GivenNoSound_WhenItIsKept_ThenNothingIsWritten()
    {
        using var sound = CreateSound();

        sound.Keep("jump");

        Assert.False(Directory.Exists(sound.GetAssetPath("sounds")));
    }

    private static FakeSound CreateSound()
    {
        return new FakeSound(FakeClaude.Say(FakeSound.Recipe) + FakeClaude.End());
    }
}
