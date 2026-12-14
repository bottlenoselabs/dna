// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class NumbersShader
{
    public static ReadOnlySpan<byte> Source => """
        #include <metal_stdlib>
        using namespace metal;

        struct Numbers
        {
            device uint* values;
            texture2d<float, access::write> texture;
            uint count;
            uint added;
        };

        kernel void add(uint index [[thread_position_in_grid]], constant Numbers& numbers [[buffer(0)]])
        {
            if (index < numbers.count)
            {
                numbers.values[index] = numbers.values[index] * 2 + numbers.added;
            }
        }

        kernel void countRuns(uint index [[thread_position_in_grid]], constant Numbers& numbers [[buffer(0)]])
        {
            numbers.values[index] = index + 1;
        }

        kernel void paint(uint2 position [[thread_position_in_grid]], constant Numbers& numbers [[buffer(0)]])
        {
            if (position.x < numbers.texture.get_width() && position.y < numbers.texture.get_height())
            {
                float2 color = float2(position) / 255;
                numbers.texture.write(float4(color, 0, 1), position);
            }
        }

        kernel void makeTriangle(uint index [[thread_position_in_grid]], constant Numbers& numbers [[buffer(0)]])
        {
            const float2 corners[3] = { float2(-1, -1), float2(3, -1), float2(-1, 3) };
            device float4* vertices = reinterpret_cast<device float4*>(numbers.values);
            vertices[index * 2] = float4(corners[index], 0, 1);
            vertices[index * 2 + 1] = float4(1);
        }

        vertex float4 vertexMain(uint index [[vertex_id]])
        {
            return float4(index);
        }
        """u8;
}
