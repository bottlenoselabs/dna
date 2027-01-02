// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

[assembly: AssemblyFixture(typeof(bottlenoselabs.Dna.Engine3D.Tests.ModelTestAssets))]

namespace bottlenoselabs.Dna.Engine3D.Tests;

internal sealed class ModelTestAssets : IDisposable
{
    private readonly TestCookedAssetsFile _cookedAssetsFile;

    public ModelTestAssets()
    {
        var folder = DotNetFile.ReadAllText(Path.Combine(AppContext.BaseDirectory, "CookedAssets.txt"));
        _cookedAssetsFile = new TestCookedAssetsFile();
        _cookedAssetsFile.Write(folder.Replace("Dna.Engine2D.Tests", "Dna.Engine3D.Tests", StringComparison.Ordinal).Trim().TrimEnd('/', '\\'));
    }

    public void Dispose()
    {
        _cookedAssetsFile.Dispose();
    }
}
