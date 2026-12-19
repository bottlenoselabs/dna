// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[AllowCopy]
[StructLayout(LayoutKind.Sequential)]
internal struct VkDebugUtilsMessengerCreateInfo
{
    public VkStructureType Type;
    public void* Next;
    public uint Flags;
    public uint MessageSeverity;
    public uint MessageType;
    public delegate* unmanaged<uint, uint, VkDebugUtilsMessengerCallbackData*, void*, uint> UserCallback;
    public void* UserData;
}
