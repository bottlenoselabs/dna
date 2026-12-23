// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime.Tests;

public sealed class StringNameTests
{
    [Fact]
    public void AU8LiteralIsAName()
    {
        StringName name = "Ship"u8;

        Assert.Equal(new StringName("Ship"u8), name);
        Assert.Equal(name, StringName.FromReadOnlySpan("Ship"u8));
    }

    [Fact]
    public void ANameIsAppendedToAndCleared()
    {
        var name = new StringName("Ship"u8);

        Assert.True(name.AppendFormat(" {0}"u8, 7));
        Assert.True(name.Append(" of"u8));
        Assert.Equal("Ship 7 of", Utf8Strings.ToString(name));
        Assert.Equal(StringName.MaximumLength, name.Capacity);
        name.Clear();
        Assert.True(name.IsEmpty);
        Assert.Equal(default, name);
    }
}
