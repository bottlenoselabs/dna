// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class UiIconDotNetTests
{
    [Fact]
    public void WhenTheIconsAreListed_ThenTheyAreTheFilesInTheOrderTheyAreCooked()
    {
        var files = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "Ui.icons"), "*.svg");
        var names = files.Select(Path.GetFileNameWithoutExtension).Order(StringComparer.Ordinal).Select(GetIconName);

        Assert.Equal(names.Prepend(nameof(UiIcon.None)), Enum.GetNames<UiIcon>());
    }

    private static string GetIconName(string? fileName)
    {
        var words = fileName!.Split('-').Select(word => char.ToUpperInvariant(word[0]) + word[1..]);
        return string.Concat(words);
    }
}
