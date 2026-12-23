// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class FilesRawAssetsTests : IDisposable
{
    public FilesRawAssetsTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        LogMessages.Release();
    }

    [Fact]
    public void ABuiltGameReadsItsRawAssets()
    {
        Assert.True(Files.HasRawAssets());
        var reader = Files.Open(FileFolder.RawAssets, "Shaders/Triangle.slang"u8);
        Assert.True(reader.IsOpen);
        reader.Close();
    }

    [Fact]
    public void ARawAssetsPathCantLeaveItsFolder()
    {
        var reader = Files.Open(FileFolder.RawAssets, "../Cooked/Triangle.slang"u8);

        Assert.False(reader.IsOpen);
        Assert.Equal(ErrorCode.NotParsed, reader.GetSize().Error.Code);
    }
}
