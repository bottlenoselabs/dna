// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class VulkanLoaderTests
{
    [Fact]
    public void WhenVulkanIsLoaded_ThenItsFunctionsAreFoundOnlyIfTheComputerHasIt()
    {
        var isLoaded = VulkanFunctions.LoadGlobal();

        Assert.Equal(NativeLibrary.TryLoad(GetLibraryPath(), out _), isLoaded);
    }

    private static string GetLibraryPath()
    {
        if (TargetPlatform.IsWindows)
        {
            return "vulkan-1.dll";
        }

        return TargetPlatform.IsMacOS ? "/usr/local/lib/libvulkan.1.dylib" : "libvulkan.so.1";
    }
}
