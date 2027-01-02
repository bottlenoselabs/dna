// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;
using bottlenoselabs.Dna.Native;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class VulkanLoaderDotNetTests
{
    [Fact]
    public void WhenVulkanIsLoaded_ThenItsFunctionsAreFoundOnlyIfTheComputerHasIt()
    {
        var isLoaded = VulkanFunctions.LoadGlobal();

        Assert.Equal(NativeLibrary.TryLoad(GetLibraryPath(), out _), isLoaded);
    }

    private static string GetLibraryPath()
    {
        return TargetPlatform.IsWindows ? "vulkan-1.dll" : "libvulkan.so.1";
    }
}
