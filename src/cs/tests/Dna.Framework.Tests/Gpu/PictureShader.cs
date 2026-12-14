// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class PictureShader
{
    public static ReadOnlySpan<byte> Source => """
        #include <metal_stdlib>
        using namespace metal;

        struct Picture
        {
            texture2d<float> texture;
            float mipmap;
        };

        struct Rasterized
        {
            float4 position [[position]];
            float2 textureCoordinate;
        };

        vertex Rasterized vertexMain(uint vertexIndex [[vertex_id]])
        {
            float2 corner = float2((vertexIndex << 1) & 2, vertexIndex & 2);
            Rasterized rasterized;
            rasterized.position = float4(corner.x * 2 - 1, 1 - corner.y * 2, 0, 1);
            rasterized.textureCoordinate = corner;
            return rasterized;
        }

        fragment float4 fragmentMain(Rasterized rasterized [[stage_in]], constant Picture& picture [[buffer(0)]])
        {
            constexpr sampler pixelated(filter::nearest, mip_filter::nearest);
            return picture.texture.sample(pixelated, rasterized.textureCoordinate, level(picture.mipmap));
        }
        """u8;
}
