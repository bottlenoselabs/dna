// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Assetyard;

internal static class GltfComponentType
{
    public const int UInt8 = 5121;
    public const int UInt16 = 5123;
    public const int UInt32 = 5125;
    public const int Float = 5126;

    public static int GetSize(int componentType)
    {
        return componentType switch
        {
            UInt8 => sizeof(byte),
            UInt16 => sizeof(ushort),
            UInt32 => sizeof(uint),
            Float => sizeof(float),
            _ => 0
        };
    }
}
