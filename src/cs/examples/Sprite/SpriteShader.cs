// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Sprite;

internal static class SpriteShader
{
    public static ReadOnlySpan<byte> Source => """
        #include <metal_stdlib>
        using namespace metal;

        struct SpriteRoot
        {
            float2 position;
            float2 size;
            float2 screenSize;
            texture2d<float> picture;
        };

        struct Rasterized
        {
            float4 position [[position]];
            float2 textureCoordinate;
        };

        vertex Rasterized vertexMain(uint vertexIndex [[vertex_id]], constant SpriteRoot& root [[buffer(0)]])
        {
            const float2 corners[6] = { float2(0, 0), float2(1, 0), float2(0, 1), float2(0, 1), float2(1, 0), float2(1, 1) };
            float2 corner = corners[vertexIndex];
            float2 pixel = root.position + corner * root.size;
            float2 fractionOfScreen = pixel / root.screenSize;

            Rasterized rasterized;
            rasterized.position = float4(fractionOfScreen.x * 2 - 1, 1 - fractionOfScreen.y * 2, 0, 1);
            rasterized.textureCoordinate = corner;
            return rasterized;
        }

        fragment float4 fragmentMain(Rasterized rasterized [[stage_in]], constant SpriteRoot& root [[buffer(0)]])
        {
            constexpr sampler pixelated(filter::nearest);
            float4 color = root.picture.sample(pixelated, rasterized.textureCoordinate);
            if (color.a < 0.5)
            {
                discard_fragment();
            }

            return color;
        }
        """u8;
}
