#include "Dna.slang"

struct Particle
{
    float2 offsetFromCenter;
    float2 position;
    float2 velocity;
};

struct ParticleCloud
{
    Particle* particles;
    uint particleCount;
    float particleSize;
    float2 center;
    float2 screenSize;
    float angle;
    float stepSeconds;
    float stepFraction;
};

struct Rasterized
{
    float4 position : SV_Position;
    nointerpolation float4 color;
};

static const float2 corners[6] = { float2(0, 0), float2(1, 0), float2(0, 1), float2(0, 1), float2(1, 0), float2(1, 1) };

DNA_ARGUMENTS(ParticleCloud, cloud);

[shader("compute")]
[numthreads(dnaGroupWidth, dnaGroupHeight, 1)]
void moveParticle(uint3 threadPosition : SV_DispatchThreadID)
{
    uint index = threadPosition.x;
    if (index >= cloud.particleCount)
    {
        return;
    }

    const float slowestFollow = 4;
    const float fastestFollow = 16;

    Particle particle = cloud.particles[index];
    float sine = sin(cloud.angle);
    float cosine = cos(cloud.angle);
    float2x2 rotation = float2x2(cosine, -sine, sine, cosine);
    float2 target = cloud.center + mul(rotation, particle.offsetFromCenter);

    float fractionOfCloud = float(index) / cloud.particleCount;
    float follow = lerp(fastestFollow, slowestFollow, fractionOfCloud);
    float2 pull = (target - particle.position) * follow * follow;
    float2 drag = particle.velocity * follow * 2;
    float2 velocity = particle.velocity + (pull - drag) * cloud.stepSeconds;

    particle.velocity = velocity;
    particle.position += velocity * cloud.stepSeconds;
    cloud.particles[index] = particle;
}

[shader("vertex")]
Rasterized vertexMain(uint vertexIndex : SV_VertexID)
{
    float2 corner = corners[vertexIndex % 6];
    Particle particle = cloud.particles[vertexIndex / 6];
    float2 lastPosition = particle.position - particle.velocity * cloud.stepSeconds;
    float2 position = lerp(lastPosition, particle.position, cloud.stepFraction);
    float2 pixel = position + (corner - 0.5) * cloud.particleSize;
    float2 fractionOfScreen = pixel / cloud.screenSize;

    const float3 slowColor = float3(0.05, 0.15, 0.8);
    const float3 fastColor = float3(1, 0.5, 0.1);
    float fastness = saturate(length(particle.velocity) / 2000);

    Rasterized rasterized;
    rasterized.position = float4(fractionOfScreen.x * 2 - 1, 1 - fractionOfScreen.y * 2, 0, 1);
    rasterized.color = float4(lerp(slowColor, fastColor, fastness), 1);
    return rasterized;
}

[shader("fragment")]
float4 fragmentMain(Rasterized rasterized) : SV_Target
{
    return rasterized.color;
}
