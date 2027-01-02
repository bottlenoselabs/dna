// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

[assembly: AssemblyFixture(typeof(bottlenoselabs.Dna.Framework.Tests.GpuTestAssets))]

namespace bottlenoselabs.Dna.Framework.Tests;

internal sealed class GpuTestAssets : IDisposable
{
    private readonly TestCookedAssetsFile _cookedAssetsFile;

    public GpuTestAssets()
    {
        var folder = CookedAssets.Folder.Replace("Dna.Engine2D.Tests", "Dna.Framework.Gpu.Tests", StringComparison.Ordinal);
        _cookedAssetsFile = new TestCookedAssetsFile();
        _cookedAssetsFile.Write(folder.TrimEnd('/', '\\'));
    }

    public void Dispose()
    {
        _cookedAssetsFile.Dispose();
    }
}
