// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Testing;

public static class Assert
{
    public static void True(bool condition, [CallerLineNumber] int line = 0)
    {
        if (!condition)
        {
            throw new AssertException($"Line {line}: expected true, but it's false.");
        }
    }

    public static void False(bool condition, [CallerLineNumber] int line = 0)
    {
        if (condition)
        {
            throw new AssertException($"Line {line}: expected false, but it's true.");
        }
    }

    public static void Equal<T>(
        T expected,
        T actual,
        [CallerLineNumber] int line = 0)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new AssertException($"Line {line}: expected {expected}, but it's {actual}.");
        }
    }

    public static void NotEqual<T>(
        T expected,
        T actual,
        [CallerLineNumber] int line = 0)
    {
        if (EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new AssertException($"Line {line}: expected anything but {expected}.");
        }
    }

    public static void InRange<T>(
        T actual,
        T low,
        T high,
        [CallerLineNumber] int line = 0)
        where T : IComparable<T>
    {
        if (actual.CompareTo(low) < 0 || actual.CompareTo(high) > 0)
        {
            throw new AssertException($"Line {line}: expected {low} to {high}, but it's {actual}.");
        }
    }

    public static void Skip(string reason)
    {
        throw new SkipException(reason);
    }
}
