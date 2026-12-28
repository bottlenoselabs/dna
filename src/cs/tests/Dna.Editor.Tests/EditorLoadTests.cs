// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Tests;

[Collection(nameof(EditorPlugin))]
public sealed class EditorLoadTests : IDisposable
{
    private readonly string _pathFile = Path.Combine(AppContext.BaseDirectory, "Plugins", "bottlenoselabs.Dna.Editor.path");
    private readonly string _listFile = Path.Combine(AppContext.BaseDirectory, "Plugins", "Game.plugins");

    public EditorLoadTests()
    {
        Memory.Shutdown();
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        _ = System.IO.Directory.CreateDirectory(Path.GetDirectoryName(_pathFile)!);
        System.IO.File.WriteAllText(_pathFile, typeof(EditorPlugin).Assembly.Location + "\n");
        System.IO.File.WriteAllText(_listFile, "bottlenoselabs.Dna.Editor\n");
    }

    public void Dispose()
    {
        System.IO.File.Delete(_listFile);
        System.IO.File.Delete(_pathFile);
        Memory.Shutdown();
        TestMemory.InitializeShared();
    }

    [Fact]
    public void GivenAGameWhoseListHasTheEditor_WhenItsPluginsAreLoaded_ThenTheEditorIsOne()
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = Key.F1
        };

        var loaded = PluginList.Load();
        var plugins = loaded.Value;
        var isUsed = plugins.HandleEvent(inputEvent);
        _ = plugins.HandleEvent(inputEvent);
        var count = plugins.Count;
        plugins.Destroy();

        Assert.False(loaded.IsError);
        Assert.Equal(1, count);
        Assert.True(isUsed);
    }
}
