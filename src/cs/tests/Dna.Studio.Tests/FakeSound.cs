// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Text;
using bottlenoselabs.Dna.Framework.Tests;

namespace bottlenoselabs.Dna.Studio.Tests;

internal sealed class FakeSound : IDisposable
{
    public const string Recipe = "{\\\"layers\\\": []}";

    public SoundDraft Draft;

    private static readonly TimeSpan MostTime = TimeSpan.FromSeconds(30);

    private readonly FakeClaude _claude;
    private readonly FakeGame _game;

    public FakeSound(string claude)
        : this(
            claude,
            string.Empty,
            string.Empty)
    {
    }

    public FakeSound(
        string claude,
        string assetyard,
        string cook)
    {
        TestMemory.InitializeShared();
        _claude = new FakeClaude("echo '{\"type\":\"system\",\"subtype\":\"init\",\"model\":\"claude-test\"}'\n" + claude);
        _game = new FakeGame(
            assetyard,
            cook,
            string.Empty,
            string.Empty);
        _ = Directory.CreateDirectory(Path.Combine(_game.FolderPath, "assets", "raw"));
        Draft = SoundDraft.Create();
        SetText(ref Draft.BuildAssetyardCommand, _game.BuildAssetyardCommand);
        SetText(ref Draft.CookCommand, _game.CookCommand);
        SetText(ref Draft.StudioFolder, Encoding.UTF8.GetBytes(_game.FolderPath + "\n"));
    }

    public FakeClaude Claude => _claude;

    public FakeGame Game => _game;

    public string Result => Encoding.UTF8.GetString(Draft.Result.AsUtf8());

    public string RawDraft => ReadAsset("draft.sound.json");

    public string ReadAsset(string path)
    {
        return System.IO.File.ReadAllText(GetAssetPath(path));
    }

    public string GetAssetPath(string path)
    {
        return Path.Combine(
            _game.FolderPath,
            "assets",
            "raw",
            path);
    }

    public void Describe(string description)
    {
        Draft.Description.Clear();
        _ = Draft.Description.Append(Encoding.UTF8.GetBytes(description));
        SoundDraftFunctions.Make(ref Draft, _claude.ProgramPath);
    }

    public void Make(string description)
    {
        Describe(description);
        UpdateUntilItEnds();
    }

    public void Keep(string name)
    {
        Draft.Name.Clear();
        _ = Draft.Name.Append(Encoding.UTF8.GetBytes(name));
        SoundKeeping.Keep(ref Draft, _game.Project);
    }

    public void UpdateUntil(SoundStep step)
    {
        var start = Stopwatch.GetTimestamp();
        while (Draft.Step != step)
        {
            Assert.True(Stopwatch.GetElapsedTime(start) < MostTime);
            SoundDraftFunctions.Update(ref Draft, step != SoundStep.BuildingAssetyard);
            System.Threading.Thread.Sleep(1);
        }
    }

    public void WaitForGameFile(string name)
    {
        var start = Stopwatch.GetTimestamp();
        while (!_game.HasFile(name))
        {
            Assert.True(Stopwatch.GetElapsedTime(start) < MostTime);
            System.Threading.Thread.Sleep(1);
        }
    }

    public void UpdateUntilItEnds()
    {
        UpdateUntil(SoundStep.None);
    }

    public void Dispose()
    {
        Draft.Destroy();
        _claude.Dispose();
        _game.Dispose();
    }

    private static void SetText(ref MemoryBlock block, ReadOnlySpan<byte> text)
    {
        Memory.Allocator.Free(block);
        block = Memory.Allocator.Allocate<byte>(text.Length);
        text.CopyTo(block.Bytes);
    }
}
