// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class ChecksTests
{
    [Fact]
    public void WhenTheBuildFilesAreRead_ThenTheySpellTheSwitchAsChecksDoes()
    {
        var targets = System.IO.File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ZeroCSharp.targets"));
        var isInTheGamesSettings = AppContext.TryGetSwitch(Checks.IsEnabledSwitch, out var isEnabled);

        Assert.True(isInTheGamesSettings);
        Assert.True(isEnabled);
        Assert.True(Checks.IsEnabled);
        Assert.Equal(Checks.IsEnabledSwitch, FeatureSwitches.IsEnabledChecksName);
        Assert.Contains($"_DnaZeroFeature Include=\"{Checks.IsEnabledSwitch}=$(IsEnabledChecks)\"", targets, StringComparison.Ordinal);
    }
}
