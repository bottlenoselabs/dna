// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class VulkanValidation
{
    public const uint WarningSeverity = 0x100;
    public const uint ErrorSeverity = 0x1000;
    public const uint GeneralMessages = 1;
    public const uint ValidationMessages = 2;

    [UnmanagedCallersOnly]
    public static uint Report(
        uint severity,
        uint type,
        VkDebugUtilsMessengerCallbackData* data,
        void* userData)
    {
        ReadOnlySpan<byte> message = default;
        unsafe
        {
            if (data != null && data->Message != null)
            {
                message = MemoryMarshal.CreateReadOnlySpanFromNullTerminated(data->Message);
            }
        }

        if (severity >= ErrorSeverity)
        {
            Log.Write(LogLevel.Error, "Vulkan: {0}"u8, message);
        }
        else
        {
            Log.Write(LogLevel.Warning, "Vulkan: {0}"u8, message);
        }

        return 0;
    }
}
