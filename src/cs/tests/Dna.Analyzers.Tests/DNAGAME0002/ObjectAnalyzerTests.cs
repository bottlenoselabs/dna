// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Analyzers.DNAGAME0002;

namespace bottlenoselabs.Dna.Analyzers.Tests.DNAGAME0002;

public sealed class ObjectAnalyzerTests
{
    [Theory]
    [InlineData("struct S { object _o; }", 1)]
    [InlineData("struct S { dynamic _d; }", 1)]
    [InlineData("struct S { public override bool Equals(object? obj) { object o = obj!; return o is S; } public override int GetHashCode() => 0; }", 1)]
    public async Task FindsIt(
        string code,
        int count)
    {
        var diagnostics = await AnalyzerRunner.RunAsync(new ObjectAnalyzer(), code);

        Assert.Equal(count, diagnostics.Length);
        Assert.All(diagnostics, x => Assert.Equal("DNAGAME0002", x.Id));
    }
}
