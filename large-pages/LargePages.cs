#!/usr/bin/env dotnet
#:property AllowUnsafeBlocks=true
#:property Optimize=true
#:property TieredCompilation=false
#:property InvariantGlobalization=true
// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.X86;
using System.Text;

internal static unsafe class LargePages
{
    private const int ItemBytes = 16;
    private const int RecordBytes = 24;
    private const nuint Kilobyte = 1024;
    private const nuint Megabyte = 1024 * 1024;
    private const nuint LargePageBytes = 2 * Megabyte;

    private static readonly int LineBytes = OperatingSystem.IsMacOS() ? 128 : 64;
    private static readonly int PageBytes = Environment.SystemPageSize;
    private static readonly StringBuilder Report = new();
    private static long _sum;
    private static bool _isQuick;

    private static int Rounds => _isQuick ? 3 : 7;

    private static int Main(string[] arguments)
    {
        Console.OutputEncoding = Encoding.UTF8;
        _isQuick = arguments.Contains("--quick");
        StayOnOneCore();

        Write("# Larger pages of memory");
        Write("");
        Write($"- Computer: {ComputerName()}, {RuntimeInformation.OSDescription}, {RuntimeInformation.ProcessArchitecture}.");
        Write($"- It has run for {Environment.TickCount64 / 3_600_000} hours. The longer a computer runs, the fewer large pages it can give.");
        if (OperatingSystem.IsWindows() && X86Base.IsSupported)
        {
            var isOnHypervisor = X86Base.CpuId(1, 0).Ecx < 0;
            Write(isOnHypervisor
                ? "- Windows runs on its hypervisor, as it does with \"Memory integrity\" on. Finding a page takes longer then, so larger pages help more than without it."
                : "- Windows doesn't run on a hypervisor.");
        }

        Write($"- An ordinary page has {PageBytes / 1024} KB.");

        var kinds = AskForEachKind();
        TimePages(kinds);
        LookForSlowMemory(kinds, "before the reads of an array");
        TimeReads(kinds);
        LookForSlowMemory(kinds, "after them");
        TimeNewMemory(kinds);
        TimeGrowing();

        Console.WriteLine();
        if (_isQuick)
        {
            Console.WriteLine($"This was a quick run, only to see whether everything works: don't trust its times. It isn't saved. ({_sum})");
            return 0;
        }

        var system = OperatingSystem.IsWindows() ? "windows" : OperatingSystem.IsMacOS() ? "macos" : "linux";
        var name = $"{system}-{RuntimeInformation.ProcessArchitecture.ToString().ToLowerInvariant()}{(kinds.Any(kind => kind.IsLarge) ? "-2mb" : string.Empty)}";
        var folder = AppContext.GetData("EntryPointFileDirectoryPath") as string ?? Environment.CurrentDirectory;
        var number = 1;
        while (File.Exists(Path.Combine(folder, $"{name}-{number}.md")))
        {
            number++;
        }

        var path = Path.Combine(folder, $"{name}-{number}.md");
        File.WriteAllText(path, Report.ToString());
        Console.WriteLine($"Written to {path} ({_sum})");
        return 0;
    }

    private static void Write(string line)
    {
        Console.WriteLine(line);
        _ = Report.Append(line).Append('\n');
    }

    private static List<PageKind> AskForEachKind()
    {
        Write("");
        Write("## What the operating system gives");
        Write("");

        var given = new List<PageKind>();
        var hasRight = false;
        if (OperatingSystem.IsWindows())
        {
            var right = Windows.TurnOnLockMemoryRight();
            hasRight = right.Length == 0;
            Write(hasRight
                ? "- This program has the right \"Lock pages in memory\". Take it away again after the test: `README.md` says how."
                : $"- This program doesn't have the right \"Lock pages in memory\", which pages of 2 MB need: {right}. `README.md` says how to get it.");
        }

        foreach (var kind in OperatingSystem.IsWindows() ? WindowsKinds() : UnixKinds())
        {
            var bytes = 64 * Megabyte;
            var memory = kind.Take(bytes);
            if (memory == null && kind.IsLarge)
            {
                Write($"- {kind.Name}, 64 MB at once: refused, {kind.Problem}.");
                bytes = LargePageBytes;
                memory = kind.Take(bytes);
            }

            if (memory == null)
            {
                Write($"- {kind.Name}: refused, {kind.Problem}.");
                continue;
            }

            Write($"- {kind.Name}: given. {kind.Look(memory)}.");
            kind.GiveBack(memory, bytes);
            given.Add(kind);
        }

        if (OperatingSystem.IsWindows())
        {
            AskForTheHintInSteps();
            AskForLargePagesInSteps(hasRight);
        }

        return given;
    }

    private static List<PageKind> WindowsKinds()
    {
        var small = new PageKind("4 KB pages", false);
        small.Take = bytes => small.Check(Windows.VirtualAlloc(null, bytes, Windows.Reserve | Windows.Commit, Windows.ReadWrite));
        small.GiveBack = (memory, bytes) => _ = Windows.VirtualFree(memory, 0, Windows.Release);
        small.Look = Windows.LookAtUnits;

        var hinted = new PageKind("64 KB pages", false);
        hinted.Take = bytes =>
        {
            var memory = hinted.Check(Windows.VirtualAlloc2(0, null, bytes, Windows.Reserve | Windows.Pages64K, Windows.NoAccess, null, 0));
            return memory == null ? null : hinted.Check(Windows.VirtualAlloc(memory, bytes, Windows.Commit, Windows.ReadWrite));
        };
        hinted.GiveBack = small.GiveBack;
        hinted.Look = Windows.LookAtUnits;

        var large = new PageKind("2 MB pages", true);
        large.Take = bytes => large.Check(Windows.VirtualAlloc(null, RoundUp(bytes, LargePageBytes), Windows.Reserve | Windows.Commit | Windows.LargePages, Windows.ReadWrite));
        large.GiveBack = small.GiveBack;
        large.Look = memory => Windows.Look(memory, LargePageBytes);

        return [small, hinted, large];
    }

    private static List<PageKind> UnixKinds()
    {
        var small = new PageKind($"{PageBytes / 1024} KB pages", false);
        small.Take = bytes =>
        {
            var memory = small.Check(Unix.Map(bytes, -1));
            if (memory != null && OperatingSystem.IsLinux())
            {
                _ = Unix.madvise(memory, bytes, Unix.AdviseNoHugePage);
            }

            return memory;
        };
        small.GiveBack = (memory, bytes) => _ = Unix.munmap(memory, bytes);
        small.Look = Unix.Look;

        var large = new PageKind("2 MB pages", true);
        large.Take = bytes =>
        {
            if (OperatingSystem.IsMacOS())
            {
                return large.Check(Unix.Map(bytes, Unix.SuperpageOf2MB));
            }

            bytes = RoundUp(bytes, LargePageBytes);
            var memory = large.Check(Unix.Map(bytes, -1));
            return memory != null && Unix.madvise(memory, bytes, Unix.AdviseHugePage) != 0 ? large.Check(null) : memory;
        };
        large.GiveBack = (memory, bytes) => _ = Unix.munmap(memory, RoundUp(bytes, LargePageBytes));
        large.Look = Unix.Look;
        return [small, large];
    }

    private static void AskForTheHintInSteps()
    {
        const int stacksReservedAtOnce = 16;
        var memory = Windows.VirtualAlloc(null, stacksReservedAtOnce * ReservedBytes(2048 * Megabyte), Windows.Reserve | Windows.Pages64K, Windows.NoAccess);
        if (memory == null)
        {
            Write($"- The hint for 64 KB pages, given to the older `VirtualAlloc` for 32 GB of addresses, as the trial in DNA does: refused, {Problem()}.");
            return;
        }

        Write("- The hint for 64 KB pages, given to the older `VirtualAlloc` for 32 GB of addresses, as the trial in DNA does: accepted.");
        var whole = Windows.VirtualAlloc(memory + (64 * Kilobyte), 64 * Kilobyte, Windows.Commit, Windows.ReadWrite);
        Write(whole == null
            ? $"  - 64 KB of it: refused, {Problem()}."
            : $"  - 64 KB of it: given. {Windows.Look(whole, 64 * Kilobyte)}. All 16 mean that Windows followed the hint, and 1 that it didn't.");
        var isHalfGivenBack = whole != null && Windows.VirtualFree(whole + (32 * Kilobyte), 32 * Kilobyte, Windows.Decommit) != 0;
        Write(isHalfGivenBack
            ? "  - Giving half of these 64 KB back: works, as `Destroy` in DNA needs."
            : $"  - Giving half of these 64 KB back: refused, {Problem()}. Then don't trust the trial in DNA.");
        var part = Windows.VirtualAlloc(memory, 4 * Kilobyte, Windows.Commit, Windows.ReadWrite);
        Write(part == null ? $"  - Only 4 KB of it: refused, {Problem()}." : "  - Only 4 KB of it: given, as the first page of a stack needs.");
        _ = Windows.VirtualFree(memory, 0, Windows.Release);
    }

    private static void AskForLargePagesInSteps(bool hasRight)
    {
        if (!hasRight)
        {
            Write("- One 2 MB page inside a larger reservation: not tried, because this program doesn't have the right.");
            return;
        }

        var place = Windows.VirtualAlloc2(
            0,
            null,
            64 * Megabyte,
            Windows.Reserve | Windows.ReservePlaceholder,
            Windows.NoAccess,
            null,
            0);
        if (place == null)
        {
            Write($"- A reservation that can be split: refused, {Problem()}.");
            return;
        }

        var first = (byte*)RoundUp((nuint)place, LargePageBytes);
        var isSplit = first == place || Windows.VirtualFree(place, (nuint)(first - place), Windows.Release | Windows.PreservePlaceholder) != 0;
        isSplit = isSplit && Windows.VirtualFree(first, LargePageBytes, Windows.Release | Windows.PreservePlaceholder) != 0;
        if (!isSplit)
        {
            Write($"- Splitting a reservation at 2 MB: refused, {Problem()}.");
            return;
        }

        var page = Windows.VirtualAlloc2(
            0,
            first,
            LargePageBytes,
            Windows.Reserve | Windows.Commit | Windows.ReplacePlaceholder | Windows.LargePages,
            Windows.ReadWrite,
            null,
            0);
        WriteStep("One 2 MB page inside a larger reservation", page);
        if (page != null)
        {
            return;
        }

        _ = Windows.VirtualFree(first, 0, Windows.Release);
        page = Windows.VirtualAlloc(
            first,
            LargePageBytes,
            Windows.Reserve | Windows.Commit | Windows.LargePages,
            Windows.ReadWrite);
        WriteStep("The same, but that part is given back first and asked for again at its address, so another thread could take it in between", page);

        static void WriteStep(string what, byte* memory)
        {
            Write(memory == null ? $"- {what}: refused, {Problem()}." : $"- {what}: given. {Windows.Look(memory, LargePageBytes)}.");
        }
    }

    private static void TimePages(List<PageKind> kinds)
    {
        Write("");
        Write("## One read on each page");
        Write("");
        Write("Reads of the same number of cache lines, in a random order. In nanoseconds for each read: the middle one of the rounds, with the least and the most.");
        Write("");
        Write("- *Follow*: each read needs the one before. *List*: it doesn't, so the CPU works on several at once.");
        Write("- *Packed*: the lines lie next to each other, so there are few pages to find.");
        Write("- *Neighbours*: each line is on a page of its own, and these pages lie next to each other. What's more than in *packed* is what finding the pages costs.");
        Write("- *2 GB apart*: the same, but each page is in a reservation of its own, as the first items of many arrays are in DNA. *64 MB apart* is what `MaximumStackBytes` at 64 MB would give.");
        Write("");

        var header = string.Concat(kinds.Select(kind => $" Neighbours, {kind.Name} |"));
        Write($"| Lines | Reads | Packed |{header} 64 MB apart, {kinds[0].Name} | 2 GB apart, {kinds[0].Name} |");
        Write("| ---: | --- |" + string.Concat(Enumerable.Repeat(" ---: |", kinds.Count + 3)));
        foreach (var count in _isQuick ? new[] { 64, 4096 } : [32, 64, 128, 256, 512, 1024, 2048, 4096])
        {
            TimePages(kinds, count);
        }
    }

    private static void TimePages(List<PageKind> kinds, int count)
    {
        nuint[] distances = [64 * Megabyte, 2048 * Megabyte];
        var order = Cycle(count);
        var lines = new nint[count];
        var picks = RandomNumbers(_isQuick ? 50_000 : 500_000, count);
        var wayCount = 1 + kinds.Count + distances.Length;
        var follows = MakeLists(wayCount);
        var lists = MakeLists(wayCount);
        for (var round = 0; round < Rounds; round++)
        {
            for (var step = 0; step < wayCount; step++)
            {
                var way = (step + round) % wayCount;
                if (way > kinds.Count)
                {
                    var bytes = ReservedBytes(distances[way - kinds.Count - 1]);
                    if (ReserveApart(lines, bytes))
                    {
                        TimeLines(lines, order, picks, follows[way], lists[way]);
                    }

                    GiveBackApart(lines, bytes);
                    continue;
                }

                var kind = kinds[Math.Max(way - 1, 0)];
                var blockBytes = RoundUp((nuint)count * (nuint)PageBytes, LargePageBytes);
                var memory = kind.Take(blockBytes);
                if (memory == null)
                {
                    continue;
                }

                for (var i = 0; i < count; i++)
                {
                    lines[i] = (nint)memory + (way == 0 ? (nint)i * LineBytes : ((nint)i * PageBytes) + OffsetInPage(i));
                }

                TimeLines(lines, order, picks, follows[way], lists[way]);
                kind.GiveBack(memory, blockBytes);
            }
        }

        var number = count.ToString("N0", CultureInfo.InvariantCulture);
        Write($"| {number} | Follow |" + string.Concat(follows.Select(time => $" {Describe(time)} |")));
        Write($"| {number} | List |" + string.Concat(lists.Select(time => $" {Describe(time)} |")));
    }

    private static void TimeLines(
        nint[] lines,
        int[] order,
        int[] picks,
        List<double> follow,
        List<double> list)
    {
        for (var i = 0; i < lines.Length; i++)
        {
            *(nint*)lines[i] = lines[order[i]];
        }

        follow.Add(TimeFollowing((byte*)lines[0], lines.Length, _isQuick ? 200_000 : 2_000_000));
        fixed (nint* places = lines)
        {
            fixed (int* which = picks)
            {
                _sum += ReadLines(places, which, picks.Length);
                var start = Stopwatch.GetTimestamp();
                for (var i = 0; i < 4; i++)
                {
                    _sum += ReadLines(places, which, picks.Length);
                }

                list.Add(NanosecondsSince(start) / (4.0 * picks.Length));
            }
        }
    }

    private static int OffsetInPage(int index)
    {
        var linesInPage = PageBytes / LineBytes;
        return ((index * 5) + (index / linesInPage)) % linesInPage * LineBytes;
    }

    private static nuint ReservedBytes(nuint maximumStackBytes) => maximumStackBytes + (16 * Megabyte) + (64 * Kilobyte);

    private static nint StartInReservation(int index)
    {
        var pagesIn16MB = ((int)(16 * Megabyte) / PageBytes) - 5;
        return (nint)(index * 1931L % pagesIn16MB) * PageBytes;
    }

    private static bool ReserveApart(nint[] lines, nuint bytes)
    {
        Array.Clear(lines);
        for (var i = 0; i < lines.Length; i++)
        {
            var reserved = Reserve(bytes, false);
            if (reserved == null)
            {
                return false;
            }

            var page = reserved + StartInReservation(i);
            lines[i] = (nint)page + OffsetInPage(i);
            if (!Commit(page, (nuint)PageBytes))
            {
                return false;
            }
        }

        return true;
    }

    private static void GiveBackApart(nint[] lines, nuint bytes)
    {
        for (var i = 0; i < lines.Length && lines[i] != 0; i++)
        {
            GiveBack((byte*)lines[i] - OffsetInPage(i) - StartInReservation(i), bytes);
        }
    }

    private static void LookForSlowMemory(List<PageKind> kinds, string when)
    {
        const int placeCount = 16;
        const double slowFactor = 1.5;
        var windowBytes = 2 * Megabyte;
        var blockBytes = (placeCount * Megabyte) + windowBytes;
        var roundCount = _isQuick ? 2 : 30;
        Write("");
        Write($"## Slow memory, {when}");
        Write("");
        Write($"Windows sometimes gives a program pages that push each other out of the L3 cache. This takes new memory {roundCount} times, reads items in a random order in 2 MB of it, at {placeCount} places that are 1 MB apart, and counts the slow ones: those that take more than 1.5 times as long as the fastest of all. None only means that memory was good at this moment. If there are some, don't trust the rows of 2 to 16 MB in \"Reads of an array\".");
        Write("");

        var picks = RandomNumbers(_isQuick ? 100_000 : 500_000, (int)(windowBytes / ItemBytes));
        var times = MakeLists(kinds.Count);
        for (var round = 0; round < roundCount; round++)
        {
            for (var step = 0; step < kinds.Count; step++)
            {
                var which = (step + round) % kinds.Count;
                var memory = kinds[which].Take(blockBytes);
                if (memory == null)
                {
                    continue;
                }

                Fill(memory, blockBytes);
                for (var place = 0; place < placeCount; place++)
                {
                    times[which].Add(TimeWindow(memory + (place * (nint)Megabyte), picks));
                }

                kinds[which].GiveBack(memory, blockBytes);
            }
        }

        var fastest = times.Where(time => time.Count > 0).Min(time => time.Min());
        Write("| Memory | Nanoseconds for each read | Slow places |");
        Write("| --- | ---: | ---: |");
        for (var kind = 0; kind < kinds.Count; kind++)
        {
            Write($"| {kinds[kind].Name} | {Describe(times[kind])} | {times[kind].Count(time => time > fastest * slowFactor)} of {times[kind].Count} |");
        }
    }

    private static double TimeWindow(byte* window, int[] picks)
    {
        fixed (int* places = picks)
        {
            _sum += ReadList(window, places, picks.Length);
            var fastest = double.MaxValue;
            for (var i = 0; i < 2; i++)
            {
                var start = Stopwatch.GetTimestamp();
                _sum += ReadList(window, places, picks.Length);
                fastest = Math.Min(fastest, NanosecondsSince(start) / picks.Length);
            }

            return fastest;
        }
    }

    private static void TimeReads(List<PageKind> kinds)
    {
        Write("");
        Write("## Reads of an array");
        Write("");
        Write("In nanoseconds for each read: the middle one of the rounds, with the least and the most. Each round takes new memory. Items have 16 bytes. A difference is bold if the slowest round of one was faster than the fastest of the other.");
        Write("");
        Write("- *Follow*: each read needs the one before, in a random order.");
        Write("- *Follow, few pages at once*: the same, but it stays in 2 MB for a while, so that a page is found once for several reads. Where the system has no pages of 2 MB, this estimates what they'd give from 64 MB on. Near the size of the last cache, the order alone changes the times.");
        Write("- *List*: reads items at random places from a list, without waiting for the read before.");
        Write("- *Look up*: reads a record of 24 bytes at a random place and then the item at the row that's in it, as `Entity.Get` does in DNA. Both lie in that much memory together.");
        Write("- *In order*: reads one item after the other.");
        Write("");
        Write($"| Memory | Reads |{Header(kinds)}");
        Write("| ---: | --- |" + string.Concat(Enumerable.Repeat(" ---: |", (2 * kinds.Count) - 1)));
        nuint[] sizes = _isQuick ? [1, 16] : [1, 2, 4, 8, 16, 32, 64, 256];
        foreach (var size in sizes)
        {
            TimeReads(kinds, size * Megabyte);
        }
    }

    private static void TimeReads(List<PageKind> kinds, nuint bytes)
    {
        string[] patterns = ["Follow", "Follow, few pages at once", "List", "Look up", "In order"];
        var times = patterns.Select(_ => MakeLists(kinds.Count)).ToArray();
        var lineCount = (int)(bytes / (nuint)LineBytes);
        var itemCount = (int)(bytes / ItemBytes);
        var entityCount = (int)(bytes / (RecordBytes + ItemBytes));
        var readCount = _isQuick ? 200_000 : 2_000_000;
        var everywhere = Cycle(lineCount);
        var fewPages = CycleInParts(lineCount, (int)(LargePageBytes / (nuint)LineBytes));
        var rows = Cycle(entityCount);
        var pickCount = Math.Min(itemCount * 4, readCount);
        var picks = RandomNumbers(pickCount, itemCount);
        var entityPicks = RandomNumbers(pickCount, entityCount);
        var repeats = Math.Max(1, readCount / pickCount);
        for (var round = 0; round < Rounds; round++)
        {
            for (var step = 0; step < kinds.Count; step++)
            {
                var which = (step + round) % kinds.Count;
                var memory = kinds[which].Take(bytes);
                if (memory == null)
                {
                    continue;
                }

                Link(memory, everywhere);
                times[0][which].Add(TimeFollowing(memory, lineCount, readCount));
                Link(memory, fewPages);
                times[1][which].Add(TimeFollowing(memory, lineCount, readCount));
                fixed (int* places = picks)
                {
                    _sum += ReadList(memory, places, pickCount);
                    var start = Stopwatch.GetTimestamp();
                    for (var i = 0; i < repeats; i++)
                    {
                        _sum += ReadList(memory, places, pickCount);
                    }

                    times[2][which].Add(NanosecondsSince(start) / ((double)repeats * pickCount));
                }

                var items = memory + ((nint)entityCount * RecordBytes);
                for (var i = 0; i < entityCount; i++)
                {
                    *(int*)(memory + ((nint)i * RecordBytes)) = rows[i];
                }

                fixed (int* entities = entityPicks)
                {
                    _sum += LookUp(memory, items, entities, pickCount);
                    var start = Stopwatch.GetTimestamp();
                    for (var i = 0; i < repeats; i++)
                    {
                        _sum += LookUp(memory, items, entities, pickCount);
                    }

                    times[3][which].Add(NanosecondsSince(start) / ((double)repeats * pickCount));
                }

                _sum += ReadInOrder(memory, itemCount);
                var loopCount = Math.Max(1, 4 * readCount / itemCount);
                var startInOrder = Stopwatch.GetTimestamp();
                for (var i = 0; i < loopCount; i++)
                {
                    _sum += ReadInOrder(memory, itemCount);
                }

                times[4][which].Add(NanosecondsSince(startInOrder) / ((double)loopCount * itemCount));
                kinds[which].GiveBack(memory, bytes);
            }
        }

        for (var pattern = 0; pattern < patterns.Length; pattern++)
        {
            Write($"| {bytes / Megabyte} MB | {patterns[pattern]} |{DescribeAll(times[pattern])}");
        }
    }

    private static void TimeNewMemory(List<PageKind> kinds)
    {
        Write("");
        Write("## New memory");
        Write("");
        Write($"In nanoseconds for each item of 16 bytes that's written in order. *New* is the first time, when the operating system has to find a page and clear it. In brackets are the least and the most of {Rounds} groups of rounds.");
        Write("");
        Write($"| Memory | Write |{Header(kinds)}");
        Write("| ---: | --- |" + string.Concat(Enumerable.Repeat(" ---: |", (2 * kinds.Count) - 1)));
        string[] names = ["New, with asking for it", "Again", "Giving it back"];
        nuint[] sizes = _isQuick ? [16 * Megabyte] : [2 * Megabyte, 16 * Megabyte, 64 * Megabyte];
        foreach (var bytes in sizes)
        {
            var times = names.Select(_ => MakeLists(kinds.Count)).ToArray();
            var itemCount = (double)(bytes / ItemBytes);
            var rounds = Rounds * Math.Max(1, (int)(16 * Megabyte / bytes));
            for (var round = 0; round < rounds; round++)
            {
                for (var step = 0; step < kinds.Count; step++)
                {
                    var which = (step + round) % kinds.Count;
                    var start = Stopwatch.GetTimestamp();
                    var memory = kinds[which].Take(bytes);
                    if (memory == null)
                    {
                        continue;
                    }

                    Fill(memory, bytes);
                    times[0][which].Add(NanosecondsSince(start) / itemCount);
                    start = Stopwatch.GetTimestamp();
                    Fill(memory, bytes);
                    times[1][which].Add(NanosecondsSince(start) / itemCount);
                    start = Stopwatch.GetTimestamp();
                    kinds[which].GiveBack(memory, bytes);
                    times[2][which].Add(NanosecondsSince(start) / itemCount);
                }
            }

            for (var i = 0; i < names.Length; i++)
            {
                Write($"| {bytes / Megabyte} MB | {names[i]} |{DescribeAll([.. times[i].Select(MiddlesOfGroups)])}");
            }
        }
    }

    private static void TimeGrowing()
    {
        Write("");
        Write("## An array that grows");
        Write("");
        Write($"It grows as an `ArrayDynamic` in DNA does: it reserves 2 GB of addresses, starts with one page, and doubles what it has, up to 1 MB at once. In nanoseconds for each item of 16 bytes, with reserving and giving back. In brackets are the least and the most of {Rounds} groups of rounds.");
        Write("");
        string[] ways = OperatingSystem.IsWindows() ? ["4 KB pages", "64 KB pages"] : [$"{PageBytes / 1024} KB pages"];
        Write("| Items |" + string.Concat(ways.Select(way => $" {way} |")) + string.Concat(ways.Skip(1).Select(way => $" {way} against {ways[0]} |")));
        Write("| ---: |" + string.Concat(Enumerable.Repeat(" ---: |", (2 * ways.Length) - 1)));
        foreach (var itemCount in _isQuick ? new[] { 100_000 } : [1_000, 10_000, 100_000, 1_000_000])
        {
            var times = MakeLists(ways.Length);
            var rounds = Rounds * Math.Max(3, 1_000_000 / itemCount / 4);
            for (var round = -1; round < rounds; round++)
            {
                for (var step = 0; step < ways.Length; step++)
                {
                    var which = (step + round + 1) % ways.Length;
                    var start = Stopwatch.GetTimestamp();
                    if (Grow(itemCount, round + 1, which == 1) && round >= 0)
                    {
                        times[which].Add(NanosecondsSince(start) / itemCount);
                    }
                }
            }

            Write($"| {itemCount.ToString("N0", CultureInfo.InvariantCulture)} |{DescribeAll([.. times.Select(MiddlesOfGroups)])}");
        }
    }

    private static bool Grow(int itemCount, int number, bool isHinted)
    {
        var reservedBytes = ReservedBytes(2048 * Megabyte);
        var reserved = Reserve(reservedBytes, isHinted);
        if (reserved == null)
        {
            return false;
        }

        var memory = reserved + StartInReservation(number);
        var capacity = (nuint)PageBytes;
        var committedEnd = memory + capacity;
        var isGiven = Commit(memory, capacity);
        for (nuint used = 0; used < (nuint)itemCount * ItemBytes && isGiven; used += ItemBytes)
        {
            if (used + ItemBytes > capacity)
            {
                capacity += Math.Min(capacity, Megabyte);
                var end = (byte*)RoundUp((nuint)(memory + capacity), 64 * Kilobyte);
                isGiven = end <= committedEnd || Commit(committedEnd, (nuint)(end - committedEnd));
                committedEnd = end > committedEnd ? end : committedEnd;
            }

            if (isGiven)
            {
                *(ulong*)(memory + used) = used;
                *(ulong*)(memory + used + 8) = used;
            }
        }

        GiveBack(reserved, reservedBytes);
        return isGiven;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static byte* Follow(byte* at, int count)
    {
        for (var i = 0; i < count; i += 8)
        {
            at = *(byte**)at;
            at = *(byte**)at;
            at = *(byte**)at;
            at = *(byte**)at;
            at = *(byte**)at;
            at = *(byte**)at;
            at = *(byte**)at;
            at = *(byte**)at;
        }

        return at;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long ReadList(byte* items, int* picks, int count)
    {
        long sum = 0;
        for (var i = 0; i < count; i++)
        {
            sum += *(int*)(items + ((nint)picks[i] * ItemBytes));
        }

        return sum;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long ReadLines(nint* lines, int* picks, int count)
    {
        long sum = 0;
        for (var i = 0; i < count; i++)
        {
            sum += *(int*)lines[picks[i]];
        }

        return sum;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long LookUp(
        byte* records,
        byte* items,
        int* picks,
        int count)
    {
        long sum = 0;
        for (var i = 0; i < count; i++)
        {
            var row = *(int*)(records + ((nint)picks[i] * RecordBytes));
            sum += *(int*)(items + ((nint)row * ItemBytes));
        }

        return sum;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long ReadInOrder(byte* items, int count)
    {
        long sum = 0;
        for (var i = 0; i < count; i++)
        {
            sum += *(int*)(items + ((nint)i * ItemBytes));
        }

        return sum;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Fill(byte* memory, nuint bytes)
    {
        for (nuint i = 0; i < bytes; i += ItemBytes)
        {
            *(ulong*)(memory + i) = i;
            *(ulong*)(memory + i + 8) = i;
        }
    }

    private static double TimeFollowing(byte* memory, int cycleCount, int readCount)
    {
        var at = Follow(memory, Math.Min(cycleCount, readCount));
        var start = Stopwatch.GetTimestamp();
        at = Follow(at, readCount);
        var nanoseconds = NanosecondsSince(start);
        _sum += (nint)at & 1;
        return nanoseconds / readCount;
    }

    private static int[] Cycle(int count)
    {
        var next = Enumerable.Range(0, count).ToArray();
        var random = new Random(3);
        for (var i = count - 1; i > 0; i--)
        {
            var other = random.Next(i);
            (next[i], next[other]) = (next[other], next[i]);
        }

        return next;
    }

    private static int[] CycleInParts(int count, int partCount)
    {
        const int step = 8;
        var random = new Random(5);
        var parts = Enumerable.Range(0, (count + partCount - 1) / partCount * step).ToArray();
        random.Shuffle(parts);
        var visits = new int[count];
        var visitCount = 0;
        foreach (var part in parts)
        {
            var start = visitCount;
            var end = Math.Min(count, ((part / step) + 1) * partCount);
            for (var i = (part / step * partCount) + (part % step); i < end; i += step)
            {
                visits[visitCount++] = i;
            }

            random.Shuffle(visits.AsSpan(start, visitCount - start));
        }

        var next = new int[count];
        for (var i = 0; i < count; i++)
        {
            next[visits[i]] = visits[(i + 1) % count];
        }

        return next;
    }

    private static void Link(byte* memory, int[] next)
    {
        for (var i = 0; i < next.Length; i++)
        {
            *(byte**)(memory + ((nint)i * LineBytes)) = memory + ((nint)next[i] * LineBytes);
        }
    }

    private static int[] RandomNumbers(int count, int limit)
    {
        var random = new Random(7);
        var numbers = new int[count];
        for (var i = 0; i < count; i++)
        {
            numbers[i] = random.Next(limit);
        }

        return numbers;
    }

    private static List<double>[] MakeLists(int count) => [.. Enumerable.Range(0, count).Select(_ => new List<double>())];

    private static nuint RoundUp(nuint value, nuint step) => (value + step - 1) / step * step;

    private static double NanosecondsSince(long start) => Stopwatch.GetElapsedTime(start).TotalNanoseconds;

    private static string Header(List<PageKind> kinds)
    {
        var names = string.Concat(kinds.Select(kind => $" {kind.Name} |"));
        return names + string.Concat(kinds.Skip(1).Select(kind => $" {kind.Name} against {kinds[0].Name} |"));
    }

    private static string DescribeAll(List<double>[] times)
    {
        var text = string.Concat(times.Select(time => $" {Describe(time)} |"));
        return text + string.Concat(times.Skip(1).Select(time => $" {Compare(time, times[0])} |"));
    }

    private static string Describe(List<double> times)
    {
        if (times.Count == 0)
        {
            return "refused";
        }

        var note = times.Count < Rounds ? $", only {times.Count} of {Rounds} rounds" : string.Empty;
        return $"{Number(Middle(times))} ({Number(times.Min())}–{Number(times.Max())}{note})";
    }

    private static string Compare(List<double> times, List<double> ordinary)
    {
        if (times.Count == 0 || ordinary.Count == 0)
        {
            return "–";
        }

        var change = (((Middle(times) / Middle(ordinary)) - 1) * 100).ToString("+0;-0;0", CultureInfo.InvariantCulture) + " %";
        var isApart = times.Max() < ordinary.Min() || times.Min() > ordinary.Max();
        return isApart && times.Count >= Rounds && ordinary.Count >= Rounds ? $"**{change}**" : change;
    }

    private static double Middle(IEnumerable<double> times)
    {
        var sorted = times.Order().ToArray();
        return (sorted[(sorted.Length - 1) / 2] + sorted[sorted.Length / 2]) / 2;
    }

    private static List<double> MiddlesOfGroups(List<double> times)
    {
        return times.Count <= Rounds ? times : [.. times.Chunk((times.Count + Rounds - 1) / Rounds).Select(Middle)];
    }

    private static string Number(double value) => value.ToString(value < 10 ? "0.00" : "0.0", CultureInfo.InvariantCulture);

    private static string Problem()
    {
        var error = Marshal.GetLastPInvokeError();
        return $"error {error} ({Marshal.GetPInvokeErrorMessage(error).Trim()})";
    }

    private static byte* Reserve(nuint bytes, bool isHinted)
    {
        if (!OperatingSystem.IsWindows())
        {
            return Unix.Reserve(bytes);
        }

        return isHinted
            ? Windows.VirtualAlloc2(0, null, bytes, Windows.Reserve | Windows.Pages64K, Windows.NoAccess, null, 0)
            : Windows.VirtualAlloc(null, bytes, Windows.Reserve, Windows.NoAccess);
    }

    private static bool Commit(byte* memory, nuint bytes)
    {
        return OperatingSystem.IsWindows()
            ? Windows.VirtualAlloc(memory, bytes, Windows.Commit, Windows.ReadWrite) != null
            : Unix.mprotect(memory, bytes, Unix.ReadAndWrite) == 0;
    }

    private static void GiveBack(byte* memory, nuint bytes)
    {
        _ = OperatingSystem.IsWindows() ? Windows.VirtualFree(memory, 0, Windows.Release) : Unix.munmap(memory, bytes);
    }

    private static void StayOnOneCore()
    {
        if (OperatingSystem.IsMacOS())
        {
            _ = Unix.pthread_set_qos_class_self_np(0x21, 0);
        }
        else if (OperatingSystem.IsWindows() || OperatingSystem.IsLinux())
        {
            var process = Process.GetCurrentProcess();
            process.ProcessorAffinity = 1 << 2;
            if (OperatingSystem.IsWindows())
            {
                process.PriorityClass = ProcessPriorityClass.High;
            }
        }
    }

    private static string ComputerName()
    {
        if (OperatingSystem.IsMacOS())
        {
            var bytes = stackalloc byte[256];
            nuint length = 255;
            return Unix.sysctlbyname("machdep.cpu.brand_string", bytes, &length, null, 0) == 0 ? Marshal.PtrToStringUTF8((nint)bytes)! : "a Mac";
        }

        if (OperatingSystem.IsLinux())
        {
            var line = File.ReadLines("/proc/cpuinfo").FirstOrDefault(text => text.StartsWith("model name", StringComparison.Ordinal));
            return line?[(line.IndexOf(':') + 1)..].Trim() ?? "a computer";
        }

        return Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER") ?? "a computer";
    }

    private delegate byte* TakeMemory(nuint bytes);

    private delegate void GiveMemoryBack(byte* memory, nuint bytes);

    private delegate string LookAtMemory(byte* memory);

    private sealed class PageKind(string name, bool isLarge)
    {
        public string Name { get; } = name;

        public bool IsLarge { get; } = isLarge;

        public string Problem { get; private set; } = string.Empty;

        public TakeMemory Take { get; set; } = null!;

        public GiveMemoryBack GiveBack { get; set; } = null!;

        public LookAtMemory Look { get; set; } = null!;

        public byte* Check(byte* memory)
        {
            if (memory == null)
            {
                Problem = LargePages.Problem();
            }

            return memory;
        }
    }

    private static class Windows
    {
        public const uint Commit = 0x1000;
        public const uint Reserve = 0x2000;
        public const uint Decommit = 0x4000;
        public const uint ReplacePlaceholder = 0x4000;
        public const uint Release = 0x8000;
        public const uint ReservePlaceholder = 0x40000;
        public const uint LargePages = 0x20000000;
        public const uint Pages64K = 0x20400000;
        public const uint PreservePlaceholder = 0x2;
        public const uint NoAccess = 0x01;
        public const uint ReadWrite = 0x04;

        private const uint AdjustPrivileges = 0x20;
        private const uint Query = 0x8;
        private const uint EnabledPrivilege = 2;
        private const int SmallPageBytes = 4096;
        private const int PagesInAUnit = 16;

        public static string TurnOnLockMemoryRight()
        {
            if (OpenProcessToken(GetCurrentProcess(), AdjustPrivileges | Query, out var token) == 0)
            {
                return Problem();
            }

            TokenPrivilege privilege = default;
            privilege.Count = 1;
            privilege.Attributes = EnabledPrivilege;
            var problem = LookupPrivilegeValueW(null, "SeLockMemoryPrivilege", &privilege.LuidLow) == 0 ? Problem() : string.Empty;
            if (problem.Length == 0)
            {
                var isAdjusted = AdjustTokenPrivileges(token, 0, &privilege, 0, null, null) != 0;
                problem = isAdjusted && Marshal.GetLastPInvokeError() == 0 ? string.Empty : Problem();
            }

            _ = CloseHandle(token);
            return problem;
        }

        public static string LookAtUnits(byte* memory)
        {
            const int unitCount = 32;
            var whole = 0;
            var alone = 0;
            for (var i = 0; i < unitCount; i++)
            {
                var unit = memory + (i * PagesInAUnit * SmallPageBytes);
                *unit = 1;
                var count = CountPages(unit, PagesInAUnit, out _);
                whole += count == PagesInAUnit ? 1 : 0;
                alone += count == 1 ? 1 : 0;
            }

            return $"Of {unitCount} pieces of 64 KB, one write brought all 16 pages of {whole}, and only 1 page of {alone}";
        }

        public static string Look(byte* memory, nuint bytes)
        {
            *memory = 1;
            var count = (int)(bytes / SmallPageBytes);
            var present = CountPages(memory, count, out var large);
            return $"One write brought {present} of its {count} pieces of 4 KB, {large} of them in a large page";
        }

        private static int CountPages(byte* memory, int count, out int large)
        {
            var pages = stackalloc WorkingSetPage[count];
            for (var i = 0; i < count; i++)
            {
                pages[i].Address = memory + (i * SmallPageBytes);
            }

            large = 0;
            var present = 0;
            if (K32QueryWorkingSetEx(GetCurrentProcess(), pages, (uint)(count * sizeof(WorkingSetPage))) == 0)
            {
                Write($"- Windows didn't say which pages are there: {Problem()}.");
                return -1;
            }

            for (var i = 0; i < count; i++)
            {
                present += (pages[i].Flags & 1) != 0 ? 1 : 0;
                large += (pages[i].Flags & (1u << 23)) != 0 ? 1 : 0;
            }

            return present;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern byte* VirtualAlloc(void* address, nuint bytes, uint type, uint protection);

        [DllImport("kernelbase.dll", SetLastError = true)]
        public static extern byte* VirtualAlloc2(
            nint process,
            void* address,
            nuint bytes,
            uint type,
            uint protection,
            void* parameters,
            uint parameterCount);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern int VirtualFree(void* address, nuint bytes, uint type);

        [DllImport("kernel32.dll")]
        private static extern nint GetCurrentProcess();

        [DllImport("kernel32.dll")]
        private static extern int CloseHandle(nint handle);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern int K32QueryWorkingSetEx(nint process, WorkingSetPage* pages, uint bytes);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern int OpenProcessToken(nint process, uint access, out nint token);

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern int LookupPrivilegeValueW(string? system, string name, uint* luid);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern int AdjustTokenPrivileges(
            nint token,
            int isEachOneTurnedOff,
            TokenPrivilege* privilege,
            uint previousBytes,
            void* previous,
            uint* neededBytes);

        [StructLayout(LayoutKind.Sequential)]
        private struct TokenPrivilege
        {
            public uint Count;
            public uint LuidLow;
            public int LuidHigh;
            public uint Attributes;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WorkingSetPage
        {
            public byte* Address;
            public nuint Flags;
        }
    }

    private static class Unix
    {
        public const int AdviseHugePage = 14;
        public const int AdviseNoHugePage = 15;
        public const int SuperpageOf2MB = 0x10000;
        public const int ReadAndWrite = 3;

        private static int PrivateFlags => OperatingSystem.IsMacOS() ? 0x1002 : 0x22;

        public static byte* Map(nuint bytes, int file)
        {
            var memory = mmap(null, bytes, ReadAndWrite, PrivateFlags, file, 0);
            return (nint)memory == -1 ? null : memory;
        }

        public static byte* Reserve(nuint bytes)
        {
            var memory = mmap(null, bytes, 0, PrivateFlags, -1, 0);
            return (nint)memory == -1 ? null : memory;
        }

        public static string Look(byte* memory)
        {
            *memory = 1;
            if (OperatingSystem.IsLinux())
            {
                var line = File.ReadLines("/proc/self/smaps_rollup").FirstOrDefault(text => text.StartsWith("AnonHugePages", StringComparison.Ordinal));
                return $"After one write, the program has {line}";
            }

            var count = (int)LargePageBytes / PageBytes;
            var there = new byte[count];
            fixed (byte* first = there)
            {
                _ = mincore(memory, LargePageBytes, first);
            }

            return $"One write brought {there.Count(page => (page & 1) != 0)} of the first {count} pages";
        }

        [DllImport("libc", SetLastError = true)]
        public static extern int mprotect(void* address, nuint bytes, int protection);

        [DllImport("libc", SetLastError = true)]
        public static extern int munmap(void* address, nuint bytes);

        [DllImport("libc", SetLastError = true)]
        public static extern int madvise(void* address, nuint bytes, int advice);

        [DllImport("libc")]
        public static extern int pthread_set_qos_class_self_np(uint quality, int priority);

        [DllImport("libc")]
        public static extern int sysctlbyname(string name, void* value, nuint* length, void* newValue, nuint newLength);

        [DllImport("libc", SetLastError = true)]
        private static extern byte* mmap(void* address, nuint bytes, int protection, int flags, int file, nint offset);

        [DllImport("libc", SetLastError = true)]
        private static extern int mincore(void* address, nuint bytes, byte* there);
    }
}
