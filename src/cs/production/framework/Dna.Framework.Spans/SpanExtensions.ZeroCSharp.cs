// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using JetBrains.Annotations;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class SpanExtensions
{
    public static bool SequenceEqual<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> other)
        where T : IEquatable<T>
    {
        return span.Length == other.Length && span.CommonPrefixLength(other) == span.Length;
    }

    public static int CommonPrefixLength<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> other)
        where T : IEquatable<T>
    {
        var length = Math.Min(span.Length, other.Length);
        for (var index = 0; index < length; index++)
        {
            if (!span[index].Equals(other[index]))
            {
                return index;
            }
        }

        return length;
    }

    public static int SequenceCompareTo<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> other)
        where T : IComparable<T>
    {
        var length = Math.Min(span.Length, other.Length);
        for (var index = 0; index < length; index++)
        {
            var order = span[index].CompareTo(other[index]);
            if (order != 0)
            {
                return order;
            }
        }

        return span.Length.CompareTo(other.Length);
    }

    public static bool StartsWith<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> value)
        where T : IEquatable<T>
    {
        return span.Length >= value.Length && span[..value.Length].SequenceEqual(value);
    }

    public static bool StartsWith<T>(this ReadOnlySpan<T> span, T value)
        where T : IEquatable<T>
    {
        return !span.IsEmpty && span[0].Equals(value);
    }

    public static bool EndsWith<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> value)
        where T : IEquatable<T>
    {
        return span.Length >= value.Length && span[^value.Length..].SequenceEqual(value);
    }

    public static bool EndsWith<T>(this ReadOnlySpan<T> span, T value)
        where T : IEquatable<T>
    {
        return !span.IsEmpty && span[^1].Equals(value);
    }

    public static bool Contains<T>(this ReadOnlySpan<T> span, T value)
        where T : IEquatable<T>
    {
        return span.IndexOf(value) >= 0;
    }

    public static int Count<T>(this ReadOnlySpan<T> span, T value)
        where T : IEquatable<T>
    {
        var count = 0;
        foreach (ref readonly var item in span)
        {
            count += item.Equals(value) ? 1 : 0;
        }

        return count;
    }

    public static int IndexOf<T>(this ReadOnlySpan<T> span, T value)
        where T : IEquatable<T>
    {
        for (var index = 0; index < span.Length; index++)
        {
            if (span[index].Equals(value))
            {
                return index;
            }
        }

        return -1;
    }

    public static int IndexOf<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> value)
        where T : IEquatable<T>
    {
        for (var index = 0; index <= span.Length - value.Length; index++)
        {
            if (span[index..].StartsWith(value))
            {
                return index;
            }
        }

        return -1;
    }

    public static int LastIndexOf<T>(this ReadOnlySpan<T> span, T value)
        where T : IEquatable<T>
    {
        for (var index = span.Length - 1; index >= 0; index--)
        {
            if (span[index].Equals(value))
            {
                return index;
            }
        }

        return -1;
    }

    public static int LastIndexOf<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> value)
        where T : IEquatable<T>
    {
        for (var index = span.Length - value.Length; index >= 0; index--)
        {
            if (span[index..].StartsWith(value))
            {
                return index;
            }
        }

        return -1;
    }

    public static int IndexOfAny<T>(
        this ReadOnlySpan<T> span,
        T value0,
        T value1)
        where T : IEquatable<T>
    {
        return span.IndexOfAny([value0, value1]);
    }

    public static int IndexOfAny<T>(
        this ReadOnlySpan<T> span,
        T value0,
        T value1,
        T value2)
        where T : IEquatable<T>
    {
        return span.IndexOfAny([value0, value1, value2]);
    }

    public static int IndexOfAny<T>(this ReadOnlySpan<T> span, scoped ReadOnlySpan<T> values)
        where T : IEquatable<T>
    {
        for (var index = 0; index < span.Length; index++)
        {
            if (values.Contains(span[index]))
            {
                return index;
            }
        }

        return -1;
    }

    public static int LastIndexOfAny<T>(
        this ReadOnlySpan<T> span,
        T value0,
        T value1)
        where T : IEquatable<T>
    {
        return span.LastIndexOfAny([value0, value1]);
    }

    public static int LastIndexOfAny<T>(this ReadOnlySpan<T> span, scoped ReadOnlySpan<T> values)
        where T : IEquatable<T>
    {
        for (var index = span.Length - 1; index >= 0; index--)
        {
            if (values.Contains(span[index]))
            {
                return index;
            }
        }

        return -1;
    }

    public static void Replace<T>(
        this Span<T> span,
        T oldValue,
        T newValue)
        where T : IEquatable<T>
    {
        foreach (ref var item in span)
        {
            if (item.Equals(oldValue))
            {
                item = newValue;
            }
        }
    }

    public static ReadOnlySpan<T> Trim<T>(this ReadOnlySpan<T> span, T value)
        where T : IEquatable<T>
    {
        return span.TrimStart(value).TrimEnd(value);
    }

    public static ReadOnlySpan<T> Trim<T>(this ReadOnlySpan<T> span, scoped ReadOnlySpan<T> values)
        where T : IEquatable<T>
    {
        return span.TrimStart(values).TrimEnd(values);
    }

    public static ReadOnlySpan<T> TrimStart<T>(this ReadOnlySpan<T> span, T value)
        where T : IEquatable<T>
    {
        return span.TrimStart([value]);
    }

    public static ReadOnlySpan<T> TrimStart<T>(this ReadOnlySpan<T> span, scoped ReadOnlySpan<T> values)
        where T : IEquatable<T>
    {
        var start = 0;
        while (start < span.Length && values.Contains(span[start]))
        {
            start++;
        }

        return span[start..];
    }

    public static ReadOnlySpan<T> TrimEnd<T>(this ReadOnlySpan<T> span, T value)
        where T : IEquatable<T>
    {
        return span.TrimEnd([value]);
    }

    public static ReadOnlySpan<T> TrimEnd<T>(this ReadOnlySpan<T> span, scoped ReadOnlySpan<T> values)
        where T : IEquatable<T>
    {
        var end = span.Length;
        while (end > 0 && values.Contains(span[end - 1]))
        {
            end--;
        }

        return span[..end];
    }

    public static int BinarySearch<T, TComparable>(this ReadOnlySpan<T> span, TComparable value)
        where TComparable : IComparable<T>
    {
        var low = 0;
        var high = span.Length - 1;
        while (low <= high)
        {
            var middle = low + ((high - low) / 2);
            var order = value.CompareTo(span[middle]);
            if (order == 0)
            {
                return middle;
            }

            if (order > 0)
            {
                low = middle + 1;
            }
            else
            {
                high = middle - 1;
            }
        }

        return ~low;
    }

    public static int IndexOfAnyInRange<T>(
        this ReadOnlySpan<T> span,
        T low,
        T high)
        where T : IComparable<T>
    {
        for (var index = 0; index < span.Length; index++)
        {
            if (span[index].CompareTo(low) >= 0 && span[index].CompareTo(high) <= 0)
            {
                return index;
            }
        }

        return -1;
    }

    public static void Sort<T>(this Span<T> span)
        where T : IComparable<T>
    {
        for (var root = (span.Length / 2) - 1; root >= 0; root--)
        {
            SinkInHeap(span, root);
        }

        for (var last = span.Length - 1; last > 0; last--)
        {
            (span[0], span[last]) = (span[last], span[0]);
            SinkInHeap(span[..last], 0);
        }
    }

    private static void SinkInHeap<T>(Span<T> heap, int root)
        where T : IComparable<T>
    {
        while ((root * 2) + 1 < heap.Length)
        {
            var child = (root * 2) + 1;
            if (child + 1 < heap.Length && heap[child].CompareTo(heap[child + 1]) < 0)
            {
                child++;
            }

            if (heap[root].CompareTo(heap[child]) >= 0)
            {
                return;
            }

            (heap[root], heap[child]) = (heap[child], heap[root]);
            root = child;
        }
    }
}
