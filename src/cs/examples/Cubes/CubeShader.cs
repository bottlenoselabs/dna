// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Cubes;

internal static class CubeShader
{
    public static ReadOnlySpan<byte> Source => """
        #include <metal_stdlib>
        using namespace metal;

        struct CubeVertex
        {
            float4 position;
            float4 color;
        };

        struct Cube
        {
            float4x4 modelToScreen;
            device const CubeVertex* vertices;
        };

        struct Rasterized
        {
            float4 position [[position]];
            float4 color;
        };

        vertex Rasterized vertexMain(uint vertexIndex [[vertex_id]], constant Cube& cube [[buffer(0)]])
        {
            CubeVertex cubeVertex = cube.vertices[vertexIndex];
            Rasterized rasterized;
            rasterized.position = cube.modelToScreen * cubeVertex.position;
            rasterized.color = cubeVertex.color;
            return rasterized;
        }

        fragment float4 fragmentMain(Rasterized rasterized [[stage_in]])
        {
            return rasterized.color;
        }
        """u8;
}
