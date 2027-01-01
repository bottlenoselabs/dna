// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal sealed class TestCookedAssets : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dna-cooked-" + Guid.NewGuid().ToString("N"));
    private readonly TestCookedAssetsFile _file;

    public TestCookedAssets()
    {
        _ = Directory.CreateDirectory(_folder);
        _file = new TestCookedAssetsFile(_folder + Path.DirectorySeparatorChar);
    }

    public void Dispose()
    {
        _file.Dispose();
        Directory.Delete(_folder, true);
    }

    public void Write(string name, ReadOnlySpan<byte> bytes)
    {
        DotNetFile.WriteAllBytes(Path.Combine(_folder, name), bytes);
    }
}
