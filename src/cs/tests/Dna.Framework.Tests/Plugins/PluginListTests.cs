// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Memory))]
public sealed class PluginListTests : IDisposable
{
    private readonly string _host = $"Host{Guid.NewGuid():N}"[..20];
    private readonly string _file;

    public PluginListTests()
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "Plugins");
        _ = System.IO.Directory.CreateDirectory(folder);
        _file = Path.Combine(folder, _host + ".plugins");
    }

    public void Dispose()
    {
        System.IO.File.Delete(_file);
    }

    [Fact]
    public void GivenAHostWithoutAList_WhenItsPluginsAreLoaded_ThenThereAreNone()
    {
        var plugins = PluginList.Load(Encoding.UTF8.GetBytes(_host)).Value;

        Assert.False(plugins.IsAlive);
        Assert.Equal(0, plugins.Count);
        Assert.False(plugins.HasInput);
        Assert.True(plugins.HandleEvent(default, true));
        Assert.False(plugins.HandleEvent(default));
        plugins.Destroy();
    }

    [Theory]
    [InlineData("")]
    [InlineData("\n\r\n")]
    public void GivenAnEmptyList_WhenItsPluginsAreLoaded_ThenThereAreNone(string text)
    {
        System.IO.File.WriteAllText(_file, text);

        var plugins = PluginList.Load(Encoding.UTF8.GetBytes(_host)).Value;

        Assert.Equal(0, plugins.Count);
        plugins.Destroy();
    }

    [Fact]
    public void GivenAListThatIsTooLong_WhenItsPluginsAreLoaded_ThenItIsAnErrorAndNoMemoryIsKept()
    {
        System.IO.File.WriteAllText(_file, new string('\n', 4096) + "PluginListTests.Gone\n");
        var allocatedBefore = Memory.Allocator.AllocatedBytes;

        var loaded = PluginList.Load(Encoding.UTF8.GetBytes(_host));

        Assert.Equal(ErrorCode.OutOfRange, loaded.Error.Code);
        Assert.Equal(allocatedBefore, Memory.Allocator.AllocatedBytes);
    }

    [Fact]
    public void GivenAListWithAPluginThatIsGone_WhenItsPluginsAreLoaded_ThenItIsAnErrorAndNoMemoryIsKept()
    {
        System.IO.File.WriteAllText(_file, "PluginListTests.Gone\n");
        UseTheMemoryOnThisThread();
        var allocatedBefore = Memory.Allocator.AllocatedBytes;

        var loaded = PluginList.Load(Encoding.UTF8.GetBytes(_host));

        Assert.Equal(ErrorCode.NativeLibraryMissing, loaded.Error.Code);
        Assert.Equal(allocatedBefore, Memory.Allocator.AllocatedBytes);
    }

    private static void UseTheMemoryOnThisThread()
    {
        var block = Memory.Allocator.Allocate<byte>(1);
        Memory.Allocator.Free(block);
    }
}
