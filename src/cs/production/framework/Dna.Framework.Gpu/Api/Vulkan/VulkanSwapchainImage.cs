// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct VulkanSwapchainImage
{
    public ulong Image;
    public ulong View;
    public nint PrepareCommands;
    public nint PresentCommands;
    public ulong PresentSemaphore;
    public int AcquireNumber;
}
