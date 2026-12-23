// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class AppleErrorsTests
{
    [Fact]
    public void AnErrorHasWhatWasTriedAndWhyItFailed()
    {
        var error = AppleErrors.Create(ErrorCode.NotParsed, "The shader didn't compile"u8, "line 3 is wrong"u8);

        Assert.Equal(ErrorCode.NotParsed, error.Code);
        Assert.EndsWith("The shader didn't compile: line 3 is wrong", Utf8Strings.ToString(error), StringComparison.Ordinal);
    }

    [Fact]
    public void ADescriptionThatIsTooLongIsCut()
    {
        var description = Encoding.UTF8.GetBytes(new string('a', 2000));

        var error = AppleErrors.Create(ErrorCode.NotParsed, "Failed"u8, description);

        var text = Utf8Strings.ToString(error);
        Assert.Contains("Failed: aaa", text, StringComparison.Ordinal);
        Assert.InRange(text.Count(static character => character == 'a'), 100, 512);
    }
}
