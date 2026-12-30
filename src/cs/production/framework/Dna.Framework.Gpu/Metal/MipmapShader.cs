// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class MipmapShader
{
    public static ReadOnlySpan<byte> Source => """
        #include <metal_stdlib>
        using namespace metal;

        struct Rasterized
        {
            float4 position [[position]];
            float2 textureCoordinate;
            uint sourceLevel [[flat]];
        };

        vertex Rasterized vertexMain(uint vertexIndex [[vertex_id]], uint sourceLevel [[instance_id]])
        {
            float2 corner = float2((vertexIndex << 1) & 2, vertexIndex & 2);
            Rasterized rasterized;
            rasterized.position = float4(corner.x * 2 - 1, 1 - corner.y * 2, 0, 1);
            rasterized.textureCoordinate = corner;
            rasterized.sourceLevel = sourceLevel;
            return rasterized;
        }

        fragment float4 fragmentMain(Rasterized rasterized [[stage_in]], texture2d<float> image [[texture(0)]])
        {
            constexpr sampler averaging(filter::linear, mip_filter::nearest, address::clamp_to_edge);
            return image.sample(averaging, rasterized.textureCoordinate, level(rasterized.sourceLevel));
        }
        """u8;
}
