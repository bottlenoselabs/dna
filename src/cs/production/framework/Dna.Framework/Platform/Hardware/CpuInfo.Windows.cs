// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal partial struct CpuInfo
{
    private const int RelationProcessorCore = 0;
    private const int RelationCache = 2;
    private const int RelationAll = 0xffff;
    private const int CacheUnified = 0;
    private const int CacheData = 2;

    private const int EntryHeaderSize = 8;
    private const int RegistryTextLength = 256;
    private const uint RegistryOnlyText = 0x2;
    private static readonly nint LocalMachine = unchecked((int)0x80000002);

    [SupportedOSPlatform("windows")]
    private void GetOnWindows()
    {
        GetWindowsName();
        var length = GetLogicalProcessorInformationLength();
        if (length == 0)
        {
            return;
        }

        unsafe
        {
            var buffer = (byte*)NativeMemory.Alloc(length);
            unsafe
            {
                if (GetLogicalProcessorInformationEx(RelationAll, buffer, &length) != 0)
                {
                    ReadLogicalProcessorInformation(new ReadOnlySpan<byte>(buffer, (int)length));
                }
            }

            NativeMemory.Free(buffer);
        }
    }

    [SupportedOSPlatform("windows")]
    private void GetWindowsName()
    {
        Span<char> key = stackalloc char[RegistryTextLength];
        Span<char> valueName = stackalloc char[RegistryTextLength];
        Span<char> text = stackalloc char[RegistryTextLength];
        Span<byte> name = stackalloc byte[CpuInfoName.MaximumLength];
        if (!TryWriteWindowsText(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0"u8, key) ||
            !TryWriteWindowsText("ProcessorNameString"u8, valueName))
        {
            return;
        }

        var size = (uint)(text.Length * sizeof(char));
        fixed (char* keyChars = key)
        fixed (char* valueNameChars = valueName)
        fixed (char* textChars = text)
        {
            unsafe
            {
                if (RegGetValue(LocalMachine, keyChars, valueNameChars, RegistryOnlyText, null, textChars, &size) != 0)
                {
                    return;
                }
            }
        }

        var written = text[..(int)(size / sizeof(char))];
        var end = written.IndexOf('\0');
        var length = StringUtf8.Write(end < 0 ? written : written[..end], name, out _);
        SetName(name[..length]);
    }

    [SupportedOSPlatform("windows")]
    private static bool TryWriteWindowsText(
        ReadOnlySpan<byte> utf8,
        Span<char> destination)
    {
        var length = StringUtf16.Write(utf8, destination[..^1], out var isWhole);
        if (!isWhole)
        {
            return false;
        }

        destination[length] = '\0';
        return true;
    }

    [SupportedOSPlatform("windows")]
    private void ReadLogicalProcessorInformation(ReadOnlySpan<byte> entries)
    {

        var highestClass = -1;
        var lowestClass = int.MaxValue;
        var highestClassCount = 0;
        while (entries.Length >= EntryHeaderSize)
        {
            var relationship = BinaryPrimitives.ReadInt32LittleEndian(entries);
            var size = BinaryPrimitives.ReadInt32LittleEndian(entries[sizeof(int)..]);
            if (size < EntryHeaderSize || size > entries.Length)
            {
                break;
            }

            var entry = entries[EntryHeaderSize..size];
            switch (relationship)
            {
                case RelationProcessorCore when entry.Length >= 2:
                    CoreCount++;
                    int efficiencyClass = entry[1];
                    if (efficiencyClass > highestClass)
                    {
                        highestClass = efficiencyClass;
                        highestClassCount = 0;
                    }

                    if (efficiencyClass == highestClass)
                    {
                        highestClassCount++;
                    }

                    lowestClass = Math.Min(lowestClass, efficiencyClass);
                    break;

                case RelationCache when entry.Length >= 12:
                    var level = entry[0];
                    var lineSize = BinaryPrimitives.ReadUInt16LittleEndian(entry[2..]);
                    var cacheSize = BinaryPrimitives.ReadUInt32LittleEndian(entry[4..]);
                    var type = BinaryPrimitives.ReadInt32LittleEndian(entry[8..]);
                    CacheLineSize = Math.Max(CacheLineSize, lineSize);
                    if (level == 1 && type == CacheData)
                    {
                        L1DataCacheSize = Math.Max(L1DataCacheSize, cacheSize);
                    }
                    else if (level == 2 && type is CacheData or CacheUnified)
                    {
                        L2CacheSize = Math.Max(L2CacheSize, cacheSize);
                    }
                    else if (level == 3 && type is CacheData or CacheUnified)
                    {
                        L3CacheSize = Math.Max(L3CacheSize, cacheSize);
                    }

                    break;
            }

            entries = entries[size..];
        }

        PerformanceCoreCount = highestClass > lowestClass ? highestClassCount : 0;
    }

    [SupportedOSPlatform("windows")]
    private static uint GetLogicalProcessorInformationLength()
    {
        uint length = 0;
        unsafe
        {
            _ = GetLogicalProcessorInformationEx(RelationAll, null, &length);
        }
        return length;
    }

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Advapi32, EntryPoint = "RegGetValueW")]
    private static unsafe partial int RegGetValue(
        nint key,
        char* subKey,
        char* valueName,
        uint flags,
        uint* type,
        void* data,
        uint* dataSize);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetLogicalProcessorInformationEx")]
    private static unsafe partial int GetLogicalProcessorInformationEx(
        int relationship,
        byte* buffer,
        uint* length);
}
