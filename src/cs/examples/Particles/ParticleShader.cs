// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Particles;

internal static class ParticleShader
{
    public static ReadOnlySpan<byte> Source => """
        #include <metal_stdlib>
        using namespace metal;

        struct Particle
        {
            float2 placeInDisc;
            float2 position;
            float2 velocity;
        };

        struct ParticleCloud
        {
            device Particle* particles;
            uint particleCount;
            float particleSize;
            float2 center;
            float2 screenSize;
            float discAngle;
            float stepSeconds;
            float stepFraction;
        };

        struct Rasterized
        {
            float4 position [[position]];
            float4 color [[flat]];
        };

        kernel void moveParticle(uint index [[thread_position_in_grid]], constant ParticleCloud& cloud [[buffer(0)]])
        {
            if (index >= cloud.particleCount)
            {
                return;
            }

            const float slowestFollow = 4;
            const float fastestFollow = 16;

            Particle particle = cloud.particles[index];
            float sine = sin(cloud.discAngle);
            float cosine = cos(cloud.discAngle);
            float2x2 rotation = float2x2(cosine, sine, -sine, cosine);
            float2 target = cloud.center + rotation * particle.placeInDisc;

            float fractionOfCloud = float(index) / cloud.particleCount;
            float follow = mix(fastestFollow, slowestFollow, fractionOfCloud);
            float2 pull = (target - particle.position) * follow * follow;
            float2 drag = particle.velocity * follow * 2;
            float2 velocity = particle.velocity + (pull - drag) * cloud.stepSeconds;

            particle.velocity = velocity;
            particle.position += velocity * cloud.stepSeconds;
            cloud.particles[index] = particle;
        }

        vertex Rasterized vertexMain(uint vertexIndex [[vertex_id]], constant ParticleCloud& cloud [[buffer(0)]])
        {
            const float2 corners[6] = { float2(0, 0), float2(1, 0), float2(0, 1), float2(0, 1), float2(1, 0), float2(1, 1) };
            float2 corner = corners[vertexIndex % 6];
            Particle particle = cloud.particles[vertexIndex / 6];
            float2 lastPosition = particle.position - particle.velocity * cloud.stepSeconds;
            float2 position = mix(lastPosition, particle.position, cloud.stepFraction);
            float2 pixel = position + (corner - 0.5) * cloud.particleSize;
            float2 fractionOfScreen = pixel / cloud.screenSize;

            const float3 slowColor = float3(0.05, 0.15, 0.8);
            const float3 fastColor = float3(1, 0.5, 0.1);
            float fastness = saturate(length(particle.velocity) / 2000);

            Rasterized rasterized;
            rasterized.position = float4(fractionOfScreen.x * 2 - 1, 1 - fractionOfScreen.y * 2, 0, 1);
            rasterized.color = float4(mix(slowColor, fastColor, fastness), 1);
            return rasterized;
        }

        fragment float4 fragmentMain(Rasterized rasterized [[stage_in]])
        {
            return rasterized.color;
        }
        """u8;
}
