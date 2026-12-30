// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class TestThreads
{
    private static readonly List<Action<int>> Works = [];
    private static int _startedCount;

    public static Thread[] Start(int count, Action<int> work)
    {
        Works.Clear();
        Works.Add(work);
        _startedCount = 0;
        var threads = new Thread[count];
        for (var i = 0; i < count; i++)
        {
            var thread = Thread.Start(&Work, ThreadWork.Frame);
            Assert.False(thread.IsError);
            threads[i] = thread.Value;
        }

        return threads;
    }

    public static void Join(Thread[] threads)
    {
        foreach (var thread in threads)
        {
            thread.Join();
        }
    }

    public static void WaitFor(ref int value, int expected)
    {
        while (Volatile.Read(ref value) != expected)
        {
        }
    }

    private static void Work()
    {
        Works[0](Interlocked.Increment(ref _startedCount) - 1);
    }
}
