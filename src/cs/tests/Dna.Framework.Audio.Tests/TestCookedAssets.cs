// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal sealed class TestCookedAssets : IDisposable
{
    private static readonly string CookedAssetsFile = Path.Combine(AppContext.BaseDirectory, "CookedAssets.txt");

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("dna-cooked-");

    public TestCookedAssets()
    {
        System.IO.File.WriteAllText(CookedAssetsFile, _folder.FullName + Path.DirectorySeparatorChar);
    }

    public void Dispose()
    {
        System.IO.File.Delete(CookedAssetsFile);
        _folder.Delete(true);
    }

    public void Write(string name, ReadOnlySpan<byte> bytes)
    {
        System.IO.File.WriteAllBytes(Path.Combine(_folder.FullName, name), bytes);
    }
}
