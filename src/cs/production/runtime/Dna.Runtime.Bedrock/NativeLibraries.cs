// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

internal static class NativeLibraries
{
    public const string C = "libc";
    public const string Page = "dna";
    public const string ZeroCSharp = "*";
    public const string System = "/usr/lib/libSystem.B.dylib";
    public const string ObjectiveC = "/usr/lib/libobjc.A.dylib";
    public const string Metal = "/System/Library/Frameworks/Metal.framework/Metal";
    public const string Carbon = "/System/Library/Frameworks/Carbon.framework/Carbon";
    public const string CoreGraphics = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
    public const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    public const string AudioToolbox = "/System/Library/Frameworks/AudioToolbox.framework/AudioToolbox";
    public const string Kernel32 = "kernel32.dll";
    public const string User32 = "user32.dll";
    public const string Ntdll = "ntdll.dll";
    public const string Winsock = "ws2_32.dll";
    public const string Bcrypt = "bcrypt.dll";
    public const string VulkanOnWindows = "vulkan-1.dll";
    public const string VulkanOnLinux = "libvulkan.so.1";
    public const string VulkanOnMacOS = "/usr/local/lib/libvulkan.1.dylib";
}
