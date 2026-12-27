// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Assetyard.Tests;

public sealed class CookedAssetHashTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("assetyard-tests-");

    public void Dispose()
    {
        _folder.Delete(true);
    }

    [Fact]
    public void GivenTwoBuildsOfAssetyard_WhenEachHashesTheSameFile_ThenTheHashesDiffer()
    {
        var rawPath = Path.Combine(_folder.FullName, "raw");
        File.WriteAllText(rawPath, "1");

        Assert.NotEqual(CookedAssetHash.CreateOfRaw([rawPath], [1]), CookedAssetHash.CreateOfRaw([rawPath], [2]));
    }

    [Fact]
    public void GivenTheHashOfAFileThatIsNotThere_WhenAnEmptyOneIsHashed_ThenItsHashDiffers()
    {
        var rawPath = Path.Combine(_folder.FullName, "raw");
        var before = CookedAssetHash.CreateOfRaw([rawPath]);
        File.WriteAllText(rawPath, string.Empty);

        Assert.NotEqual(before, CookedAssetHash.CreateOfRaw([rawPath]));
    }
}
