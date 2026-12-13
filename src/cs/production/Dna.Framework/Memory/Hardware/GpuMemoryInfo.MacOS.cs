// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

public readonly partial struct GpuMemoryInfo
{
    [SupportedOSPlatform("macos")]
    private static void ReadOnMacOS(ref GpuMemoryState state)
    {
        state.MetalDevice = MetalFunctions.CreateSystemDefaultDevice();
        if (state.MetalDevice == 0)
        {
            return;
        }

        state.IsUnified = ObjectiveC.SendByte(state.MetalDevice, Selectors.HasUnifiedMemory);
        state.Budget = ObjectiveC.Send(state.MetalDevice, Selectors.RecommendedMaxWorkingSetSize);
    }

    [SupportedOSPlatform("macos")]
    private static long GetUsedOnMacOS()
    {
        var device = _state.MetalDevice;
        return device == 0 ? 0 : ObjectiveC.Send(device, Selectors.CurrentAllocatedSize);
    }
}
