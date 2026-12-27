// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Runtime;

internal static partial class App
{
    [SupportedOSPlatform("windows")]
    private static void WriteCrashDetails(nint* crash)
    {
        unsafe
        {
            var record = crash[0];
            var context = crash[1];
            WriteDetail("code"u8, (nint)(*(uint*)record));
            WriteDetail("operation"u8, *(nint*)(record + 32));
            WriteDetail("data"u8, *(nint*)(record + 40));
            WriteDetail("thread"u8, (nint)Kernel32.GetCurrentThreadId());
            WriteDetail("rip"u8, *(nint*)(context + 0xF8));
            WriteDetail("rsp"u8, *(nint*)(context + 0x98));
            ReadOnlySpan<byte> names = "raxrcxrdxrbxrsprbprsirdir8 r9 r10r11r12r13r14r15"u8;
            for (var i = 0; i < 16; i++)
            {
                WriteDetail(names.Slice(i * 3, 3), *(nint*)(context + 0x78 + (i * 8)));
            }

            nint low;
            nint high;
            Kernel32.GetStackLimits(&low, &high);
            WriteDetail("stack-low"u8, low);
            WriteDetail("stack-high"u8, high);
            var stack = *(nint*)(context + 0x98);
            for (var i = 0; i < 512 && stack >= low && stack + 8 <= high; i++)
            {
                var value = *(nint*)stack;
                nint module;
                if (Kernel32.FindModule(value, &module) != 0)
                {
                    WriteDetail("  stack"u8, value);
                }

                stack += 8;
            }
        }
    }

    [SupportedOSPlatform("windows")]
    private static void WriteDetail(ReadOnlySpan<byte> name, nint value)
    {
        Span<byte> line = stackalloc byte[400];
        name.CopyTo(line);
        var length = name.Length;
        line[length++] = (byte)' ';
        length += WriteHexadecimal(line[length..], (nuint)value);
        unsafe
        {
            nint module;
            if (Kernel32.FindModule(value, &module) != 0)
            {
                Span<char> path = stackalloc char[260];
                uint pathLength;
                fixed (char* start = path)
                {
                    pathLength = Kernel32.GetModuleFilePath(module, start, 260);
                }

                var first = (int)pathLength;
                while (first > 0 && path[first - 1] != '\\')
                {
                    first--;
                }

                line[length++] = (byte)' ';
                for (var i = first; i < pathLength; i++)
                {
                    line[length++] = (byte)path[i];
                }

                " +0x"u8.CopyTo(line[length..]);
                length += 4;
                length += WriteHexadecimal(line[length..], (nuint)(value - module));
            }
        }

        line[length++] = (byte)'\n';
        WriteStandardError(line[..length]);
    }
}
