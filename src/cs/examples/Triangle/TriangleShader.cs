// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Triangle;

internal static class TriangleShader
{
    public static ReadOnlySpan<byte> Source => """
        #include <metal_stdlib>
        using namespace metal;

        struct TriangleVertex
        {
            float4 position;
            float4 color;
        };

        struct TriangleRoot
        {
            device const TriangleVertex* vertices;
        };

        struct Rasterized
        {
            float4 position [[position]];
            float4 color;
        };

        vertex Rasterized vertexMain(uint vertexIndex [[vertex_id]], constant TriangleRoot& root [[buffer(0)]])
        {
            TriangleVertex triangleVertex = root.vertices[vertexIndex];
            Rasterized rasterized;
            rasterized.position = triangleVertex.position;
            rasterized.color = triangleVertex.color;
            return rasterized;
        }

        fragment float4 fragmentMain(Rasterized rasterized [[stage_in]])
        {
            return rasterized.color;
        }
        """u8;
}
