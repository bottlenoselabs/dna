// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Text;
using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class Utf8DotNetTests
{
    private static readonly string[] Integers =
    [
        "", "0", "7", "42", "-42", "+42", "-", "+", "--1", "007", "12abc", "abc", " 1", "1 ", "4-7", "3,5", "16384 kB",
        "2147483647", "2147483648", "-2147483648", "-2147483649", "9223372036854775807", "9223372036854775808",
        "-9223372036854775808", "-9223372036854775809", "99999999999999999999", "0x10", "1.5"
    ];

    [Fact]
    public void WhenWholeNumbersAreRead_ThenTheyAreAsDotNetReadsThem()
    {
        foreach (var text in Integers)
        {
            var utf8 = Encoding.UTF8.GetBytes(text);
            var isLong = Utf8Parser.TryParse(utf8, out long expectedLong, out var expectedLongLength);
            var isInt = Utf8Parser.TryParse(utf8, out int expectedInt, out var expectedIntLength);

            var longLength = Utf8.ReadInteger(utf8, out long actualLong);
            var intLength = Utf8.ReadInteger(utf8, out int actualInt);

            Assert.Equal(isLong ? expectedLongLength : 0, longLength);
            Assert.Equal(isLong ? expectedLong : 0, actualLong);
            Assert.Equal(isInt ? expectedIntLength : 0, intLength);
            Assert.Equal(isInt ? expectedInt : 0, actualInt);
        }
    }
}
