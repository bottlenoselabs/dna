// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Memory))]
public sealed class PluginDotNetTests
{
    [Fact]
    public void GivenALibraryThatIsNotAPlugin_WhenItIsLoaded_ThenItIsAnError()
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "Plugins");
        var library = Directory.GetFiles(RuntimeEnvironment.GetRuntimeDirectory(), "*System.IO.Compression.Native.*").Single();
        var file = Path.Combine(folder, "PluginTests.NoPlugin" + Path.GetExtension(library));
        _ = Directory.CreateDirectory(folder);
        DotNetFile.Delete(file);
        DotNetFile.Copy(library, file);

        var loaded = Plugin.Load("PluginTests.NoPlugin"u8);

        Assert.Equal(ErrorCode.NotFound, loaded.Error.Code);
    }
}
