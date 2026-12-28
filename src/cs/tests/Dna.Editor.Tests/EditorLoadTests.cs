// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Tests;

[Collection(nameof(EditorPlugin))]
public sealed class EditorLoadTests : IDisposable
{
    private readonly string _file = Path.Combine(AppContext.BaseDirectory, "Plugins", "bottlenoselabs.Dna.Editor.path");

    public EditorLoadTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        _ = System.IO.Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
        System.IO.File.WriteAllText(_file, typeof(EditorPlugin).Assembly.Location + "\n");
    }

    public void Dispose()
    {
        System.IO.File.Delete(_file);
        Memory.Shutdown();
    }

    [Fact]
    public void GivenTheEditorsAssembly_WhenAGameLoadsItByName_ThenItIsTheEditor()
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = Key.F1
        };

        var loaded = Plugin.Load("bottlenoselabs.Dna.Editor"u8);
        var editor = loaded.Value;
        var isUsed = editor.HandleEvent(inputEvent);
        _ = editor.HandleEvent(inputEvent);
        editor.Destroy();

        Assert.False(loaded.IsError);
        Assert.True(isUsed);
    }
}
