// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal sealed class TestCookedAssetsFile : IDisposable
{
    private static readonly string FilePath = Path.Combine(AppContext.BaseDirectory, "CookedAssets.txt");

    private readonly string? _textBefore = DotNetFile.Exists(FilePath) ? DotNetFile.ReadAllText(FilePath) : null;

    public TestCookedAssetsFile(string? cookedFolder)
    {
        Write(cookedFolder);
    }

    public void Dispose()
    {
        Write(_textBefore);
    }

    private static void Write(string? text)
    {
        if (text == null)
        {
            DotNetFile.Delete(FilePath);
            return;
        }

        DotNetFile.WriteAllText(FilePath, text);
    }
}
