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

    public static void True(
        bool condition,
        string message,
        [CallerLineNumber] int line = 0)
    {
        if (!condition)
        {
            throw new AssertException($"Line {line}: {message}");
        }
    }

    public static void False(bool condition, [CallerLineNumber] int line = 0)
    {
        if (condition)
        {
            throw new AssertException($"Line {line}: expected false, but it's true.");
        }
    }

    public static void False(
        bool condition,
        string message,
        [CallerLineNumber] int line = 0)
    {
        if (condition)
        {
            throw new AssertException($"Line {line}: {message}");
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

    [OverloadResolutionPriority(1)]
    public static void Equal<T>(
        IReadOnlyList<T> expected,
        IReadOnlyList<T> actual,
        [CallerLineNumber] int line = 0)
    {
        Equal(expected.Count, actual.Count, line);
        for (var i = 0; i < expected.Count; i++)
        {
            Equal(expected[i], actual[i], line);
        }
    }

    public static void Equal(
        float expected,
        float actual,
        float tolerance,
        [CallerLineNumber] int line = 0)
    {
        if (!(Math.Abs(expected - actual) <= tolerance))
        {
            throw new AssertException($"Line {line}: expected {expected}, give or take {tolerance}, but it's {actual}.");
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

    public static void Null(object? actual, [CallerLineNumber] int line = 0)
    {
        if (actual != null)
        {
            throw new AssertException($"Line {line}: expected null, but it's {actual}.");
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

    public static void Contains(
        string expected,
        string actual,
        StringComparison comparison,
        [CallerLineNumber] int line = 0)
    {
        if (!actual.Contains(expected, comparison))
        {
            throw new AssertException($"Line {line}: expected a text with '{expected}', but it's '{actual}'.");
        }
    }

    public static void Contains<T>(
        T expected,
        IReadOnlyList<T> items,
        [CallerLineNumber] int line = 0)
    {
        Contains(items, item => EqualityComparer<T>.Default.Equals(expected, item), line);
    }

    public static void Contains<T>(
        IReadOnlyList<T> items,
        Predicate<T> isMatch,
        [CallerLineNumber] int line = 0)
    {
        for (var i = 0; i < items.Count; i++)
        {
            if (isMatch(items[i]))
            {
                return;
            }
        }

        throw new AssertException($"Line {line}: expected an item that matches, but none of the {items.Count} does.");
    }

    public static void StartsWith(
        string expected,
        string actual,
        StringComparison comparison,
        [CallerLineNumber] int line = 0)
    {
        if (!actual.StartsWith(expected, comparison))
        {
            throw new AssertException($"Line {line}: expected a text that starts with '{expected}', but it's '{actual}'.");
        }
    }

    public static void EndsWith(
        string expected,
        string actual,
        StringComparison comparison,
        [CallerLineNumber] int line = 0)
    {
        if (!actual.EndsWith(expected, comparison))
        {
            throw new AssertException($"Line {line}: expected a text that ends with '{expected}', but it's '{actual}'.");
        }
    }

    public static void DoesNotContain(
        string expected,
        string actual,
        StringComparison comparison,
        [CallerLineNumber] int line = 0)
    {
        if (actual.Contains(expected, comparison))
        {
            throw new AssertException($"Line {line}: expected a text without '{expected}', but it's '{actual}'.");
        }
    }

    public static void DoesNotContain<T>(
        T expected,
        IReadOnlyList<T> items,
        [CallerLineNumber] int line = 0)
    {
        for (var i = 0; i < items.Count; i++)
        {
            NotEqual(expected, items[i], line);
        }
    }

    public static void DoesNotContain<T>(
        IReadOnlyList<T> items,
        Predicate<T> isMatch,
        [CallerLineNumber] int line = 0)
    {
        for (var i = 0; i < items.Count; i++)
        {
            if (isMatch(items[i]))
            {
                throw new AssertException($"Line {line}: expected no item that matches, but it's {items[i]}.");
            }
        }
    }

    public static void All<T>(IReadOnlyList<T> items, Action<T> check)
    {
        for (var i = 0; i < items.Count; i++)
        {
            check(items[i]);
        }
    }

    public static void Empty<T>(IReadOnlyList<T> items, [CallerLineNumber] int line = 0)
    {
        Equal(0, items.Count, line);
    }

    public static T Single<T>(IReadOnlyList<T> items, [CallerLineNumber] int line = 0)
    {
        Equal(1, items.Count, line);
        return items[0];
    }

    public static T Single<T>(
        IReadOnlyList<T> items,
        Predicate<T> isMatch,
        [CallerLineNumber] int line = 0)
    {
        var found = -1;
        for (var i = 0; i < items.Count; i++)
        {
            if (!isMatch(items[i]))
            {
                continue;
            }

            if (found >= 0)
            {
                throw new AssertException($"Line {line}: expected one item that matches, but both {found} and {i} do.");
            }

            found = i;
        }

        if (found < 0)
        {
            throw new AssertException($"Line {line}: expected one item that matches, but none of the {items.Count} does.");
        }

        return items[found];
    }

    public static void NotEmpty<T>(IReadOnlyList<T> items, [CallerLineNumber] int line = 0)
    {
        NotEqual(0, items.Count, line);
    }

    public static T Throws<T>(Action action, [CallerLineNumber] int line = 0)
        where T : Exception
    {
        var thrown = Catch.Run(action);
        if (thrown == null)
        {
            throw new AssertException($"Line {line}: expected an exception, but nothing was thrown.");
        }

        if (thrown.GetType() != typeof(T))
        {
            throw new AssertException($"Line {line}: expected another exception, but it's '{thrown.Message}'.");
        }

        return (T)thrown;
    }

    public static T Throws<T>(Func<object?> function, [CallerLineNumber] int line = 0)
        where T : Exception
    {
        return Throws<T>(() => { _ = function(); }, line);
    }

    public static void Fail(string message, [CallerLineNumber] int line = 0)
    {
        throw new AssertException($"Line {line}: {message}");
    }

    public static void Skip(string reason)
    {
        throw new SkipException(reason);
    }

    public static void SkipUnless(bool condition, string reason)
    {
        SkipWhen(!condition, reason);
    }

    public static void SkipWhen(bool condition, string reason)
    {
        if (condition)
        {
            Skip(reason);
        }
    }
}
