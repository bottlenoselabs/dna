// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal static class PlanetShader
{
    public static ReadOnlySpan<byte> Source => """
        #include <metal_stdlib>
        using namespace metal;

        struct PlanetTile
        {
            float4 corners[4];
        };

        struct Globe
        {
            float4x4 worldToScreen;
            float4 lightDirection;
            device const PlanetTile* tiles;
            device const float* heights;
            device const float* ice;
        };

        struct Rasterized
        {
            float4 position [[position]];
            float4 color [[flat]];
        };

        float3 getGroundColor(float height)
        {
            const float3 sea = float3(0.02, 0.13, 0.35);
            const float3 sand = float3(0.6, 0.5, 0.28);
            const float3 grass = float3(0.12, 0.36, 0.08);
            const float3 rock = float3(0.3, 0.25, 0.2);
            if (height <= 0)
            {
                return sea;
            }

            if (height < 0.06)
            {
                return sand;
            }

            return mix(grass, rock, smoothstep(0.35, 0.7, height));
        }

        vertex Rasterized vertexMain(uint vertexIndex [[vertex_id]], constant Globe& globe [[buffer(0)]])
        {
            const uint verticesPerTile = 30;
            const uint verticesPerQuad = 6;
            const uint quadCorners[6] = { 0, 1, 2, 0, 2, 3 };
            const float wallBottom = 0.99;
            const float lowestLand = 1.004;
            const float landHeight = 0.09;

            uint tileIndex = vertexIndex / verticesPerTile;
            uint quadIndex = vertexIndex % verticesPerTile / verticesPerQuad;
            uint quadCorner = quadCorners[vertexIndex % verticesPerQuad];
            PlanetTile tile = globe.tiles[tileIndex];
            float height = globe.heights[tileIndex];
            float top = height > 0 ? lowestLand + height * landHeight : 1;
            float3 center = normalize(tile.corners[0].xyz + tile.corners[2].xyz);

            float3 position;
            float3 normal;
            if (quadIndex == 0)
            {
                position = tile.corners[quadCorner].xyz * top;
                normal = center;
            }
            else
            {
                float3 first = tile.corners[quadIndex - 1].xyz;
                float3 second = tile.corners[quadIndex % 4].xyz;
                bool isFirst = quadCorner == 0 || quadCorner == 3;
                bool isBottom = quadCorner < 2;
                position = (isFirst ? first : second) * (isBottom ? wallBottom : top);
                normal = normalize(first + second - center * 2);
            }

            const float3 snow = float3(0.8, 0.85, 0.9);
            const float shade = 0.25;
            float3 ground = mix(getGroundColor(height), snow, globe.ice[tileIndex]);
            float light = saturate(dot(normal, globe.lightDirection.xyz));
            float3 color = ground * mix(shade, 1, light);

            Rasterized rasterized;
            rasterized.position = globe.worldToScreen * float4(position, 1);
            rasterized.color = float4(color, 1);
            return rasterized;
        }

        fragment float4 fragmentMain(Rasterized rasterized [[stage_in]])
        {
            return rasterized.color;
        }
        """u8;
}
