// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Runtime;

internal static class WindowsAudio
{
    public const ushort FloatSamples = 3;
    public const int NoDevice = unchecked((int)0x80070490);

    private const uint InThisProcess = 1;
    private const int Output = 0;
    private const int ForGames = 0;
    private const int Shared = 0;
    private const uint SignalsEvent = 0x00040000;
    private const uint ConvertsWell = 0x08000000;
    private const uint Converts = 0x80000000;

    [SupportedOSPlatform("windows")]
    public static int CreateDevices(out nint devices)
    {
        var classId = new Guid(0xBCDE0395, 0xE52F, 0x467C, 0x8E, 0x3D, 0xC4, 0x57, 0x92, 0x91, 0x69, 0x2E);
        var interfaceId = new Guid(0xA95664D2, 0x9614, 0x4F35, 0xA7, 0x46, 0xDE, 0x8D, 0xB6, 0x36, 0x17, 0xE6);
        nint created = 0;
        int result;
        unsafe
        {
            result = Ole32.Create(&classId, 0, InThisProcess, &interfaceId, &created);
        }

        devices = created;
        return result;
    }

    [SupportedOSPlatform("windows")]
    public static int GetDefaultDevice(nint devices, out nint device)
    {
        nint found = 0;
        int result;
        unsafe
        {
            var function = (delegate* unmanaged<nint, int, int, nint*, int>)GetFunction(devices, 4);
            result = function(devices, Output, ForGames, &found);
        }

        device = found;
        return result;
    }

    [SupportedOSPlatform("windows")]
    public static int GetDeviceId(nint device, out nint id)
    {
        nint found = 0;
        int result;
        unsafe
        {
            var function = (delegate* unmanaged<nint, nint*, int>)GetFunction(device, 5);
            result = function(device, &found);
        }

        id = found;
        return result;
    }

    [SupportedOSPlatform("windows")]
    public static int CreateClient(nint device, out nint client)
    {
        var interfaceId = new Guid(0x1CB9AD4C, 0xDBFA, 0x4C32, 0xB1, 0x78, 0xC2, 0xF5, 0x68, 0xA7, 0x03, 0xB2);
        nint created = 0;
        int result;
        unsafe
        {
            var function = (delegate* unmanaged<nint, Guid*, uint, nint, nint*, int>)GetFunction(device, 3);
            result = function(device, &interfaceId, InThisProcess, 0, &created);
        }

        client = created;
        return result;
    }

    [SupportedOSPlatform("windows")]
    public static int InitializeClient(
        nint client,
        in WindowsAudioFormat format,
        TimeSpan bufferTime)
    {
        unsafe
        {
            var function = (delegate* unmanaged<nint, int, uint, long, long, WindowsAudioFormat*, nint, int>)GetFunction(client, 3);
            fixed (WindowsAudioFormat* formatPointer = &format)
            {
                return function(client, Shared, SignalsEvent | ConvertsWell | Converts, bufferTime.Ticks, 0, formatPointer, 0);
            }
        }
    }

    [SupportedOSPlatform("windows")]
    public static int GetBufferSampleCount(nint client, out uint count)
    {
        return GetCount(client, 4, out count);
    }

    [SupportedOSPlatform("windows")]
    public static int GetWaitingSampleCount(nint client, out uint count)
    {
        return GetCount(client, 6, out count);
    }

    [SupportedOSPlatform("windows")]
    public static int Start(nint client)
    {
        unsafe
        {
            var function = (delegate* unmanaged<nint, int>)GetFunction(client, 10);
            return function(client);
        }
    }

    [SupportedOSPlatform("windows")]
    public static int Stop(nint client)
    {
        unsafe
        {
            var function = (delegate* unmanaged<nint, int>)GetFunction(client, 11);
            return function(client);
        }
    }

    [SupportedOSPlatform("windows")]
    public static int SetEvent(nint client, nint handle)
    {
        unsafe
        {
            var function = (delegate* unmanaged<nint, nint, int>)GetFunction(client, 13);
            return function(client, handle);
        }
    }

    [SupportedOSPlatform("windows")]
    public static int CreateWriter(nint client, out nint writer)
    {
        var interfaceId = new Guid(0xF294ACFC, 0x3146, 0x4483, 0xA7, 0xBF, 0xAD, 0xDC, 0xA7, 0xC2, 0x60, 0xE2);
        nint created = 0;
        int result;
        unsafe
        {
            var function = (delegate* unmanaged<nint, Guid*, nint*, int>)GetFunction(client, 14);
            result = function(client, &interfaceId, &created);
        }

        writer = created;
        return result;
    }

    [SupportedOSPlatform("windows")]
    public static int GetBuffer(
        nint writer,
        uint sampleCount,
        out nint buffer)
    {
        nint found = 0;
        int result;
        unsafe
        {
            var function = (delegate* unmanaged<nint, uint, nint*, int>)GetFunction(writer, 3);
            result = function(writer, sampleCount, &found);
        }

        buffer = found;
        return result;
    }

    [SupportedOSPlatform("windows")]
    public static int SendBuffer(nint writer, uint sampleCount)
    {
        unsafe
        {
            var function = (delegate* unmanaged<nint, uint, uint, int>)GetFunction(writer, 4);
            return function(writer, sampleCount, 0);
        }
    }

    [SupportedOSPlatform("windows")]
    public static void Release(ref nint instance)
    {
        if (instance == 0)
        {
            return;
        }

        unsafe
        {
            var function = (delegate* unmanaged<nint, uint>)GetFunction(instance, 2);
            _ = function(instance);
        }

        instance = 0;
    }

    [SupportedOSPlatform("windows")]
    private static int GetCount(
        nint client,
        int functionIndex,
        out uint count)
    {
        uint found = 0;
        int result;
        unsafe
        {
            var function = (delegate* unmanaged<nint, uint*, int>)GetFunction(client, functionIndex);
            result = function(client, &found);
        }

        count = found;
        return result;
    }

    private static nint GetFunction(nint instance, int index)
    {
        unsafe
        {
            return (*(nint**)instance)[index];
        }
    }
}
