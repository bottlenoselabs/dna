#pragma once

static const int dnaGroupWidth = 64;
static const int dnaGroupHeight = 1;

[[vk::binding(0, 0)]] ByteAddressBuffer dnaHeap;
[[vk::binding(0, 1)]] RWByteAddressBuffer dnaWritableHeap;

#define DNA_ARGUMENTS(type, name) \
    [[vk::binding(1, 0)]] StructuredBuffer<type, ScalarDataLayout> dnaArguments; \
    [[vk::binding(1, 1)]] RWStructuredBuffer<type, ScalarDataLayout> dnaWritableArguments; \
    property type name \
    { \
        get \
        { \
            __stage_switch \
            { \
            case compute: return dnaWritableArguments[0]; \
            default: return dnaArguments[0]; \
            } \
        } \
    }

struct GpuSpan<T>
{
    uint2 address;
    uint count;
    uint unused;

    __subscript(uint index) -> T
    {
        get
        {
            uint offset = address.x + index * sizeof(T);
            __stage_switch
            {
            case compute: return dnaWritableHeap.Load<T>(offset);
            default: return dnaHeap.Load<T>(offset);
            }
        }
        [nonmutating] set { dnaWritableHeap.Store<T>(address.x + index * sizeof(T), newValue); }
    }
};

[[vk::binding(2, 0)]] Texture2D<float4> dnaTexture1;
[[vk::binding(3, 0)]] Texture2D<float4> dnaTexture2;
[[vk::binding(4, 0)]] Texture2D<float4> dnaTexture3;
[[vk::binding(5, 0)]] Texture2D<float4> dnaTexture4;
[[vk::binding(6, 0)]] Texture2D<float4> dnaTexture5;
[[vk::binding(7, 0)]] Texture2D<float4> dnaTexture6;
[[vk::binding(8, 0)]] Texture2D<float4> dnaTexture7;
[[vk::binding(9, 0)]] Texture2D<float4> dnaTexture8;
[[vk::binding(10, 0)]] Texture2D<float4> dnaTexture9;
[[vk::binding(11, 0)]] Texture2D<float4> dnaTexture10;
[[vk::binding(12, 0)]] Texture2D<float4> dnaTexture11;
[[vk::binding(13, 0)]] Texture2D<float4> dnaTexture12;
[[vk::binding(14, 0)]] Texture2D<float4> dnaTexture13;
[[vk::binding(15, 0)]] Texture2D<float4> dnaTexture14;
[[vk::binding(16, 0)]] Texture2D<float4> dnaTexture15;
[[vk::binding(17, 0)]] Texture2D<float> dnaKeptDepth;

[[vk::binding(18, 0)]] SamplerState dnaSampler1;
[[vk::binding(19, 0)]] SamplerState dnaSampler2;
[[vk::binding(20, 0)]] SamplerState dnaSampler3;
[[vk::binding(21, 0)]] SamplerState dnaSampler4;

#define Handle DnaHandle

struct DnaSampler
{
    uint2 id;
};

extension SamplerState
{
    typealias DnaHandle = DnaSampler;
}

struct DnaTexturePlace
{
    float2 coordinate;
    float2 acrossX;
    float2 acrossY;
    float level;
    bool isAtLevel;
};

float4 dnaSampleWith(Texture2D<float4> texture, SamplerState sampling, DnaTexturePlace place)
{
    if (place.isAtLevel)
    {
        return texture.SampleLevel(sampling, place.coordinate, place.level);
    }

    return texture.SampleGrad(sampling, place.coordinate, place.acrossX, place.acrossY);
}

float4 dnaSample(Texture2D<float4> texture, DnaSampler sampling, DnaTexturePlace place)
{
    switch (sampling.id.x)
    {
    case 1: return dnaSampleWith(texture, dnaSampler1, place);
    case 2: return dnaSampleWith(texture, dnaSampler2, place);
    case 3: return dnaSampleWith(texture, dnaSampler3, place);
    case 4: return dnaSampleWith(texture, dnaSampler4, place);
    default: return float4(0, 0, 0, 0);
    }
}

struct DnaTexture
{
    uint2 id;

    float4 Sample(DnaSampler sampling, float2 coordinate)
    {
        DnaTexturePlace place = {};
        place.coordinate = coordinate;
        place.acrossX = ddx(coordinate);
        place.acrossY = ddy(coordinate);
        return sampleAt(sampling, place);
    }

    float4 SampleLevel(DnaSampler sampling, float2 coordinate, float level)
    {
        DnaTexturePlace place = {};
        place.coordinate = coordinate;
        place.level = level;
        place.isAtLevel = true;
        return sampleAt(sampling, place);
    }

    float4 Load(int3 pixel)
    {
        switch (id.x)
        {
        case 1: return dnaTexture1.Load(pixel);
        case 2: return dnaTexture2.Load(pixel);
        case 3: return dnaTexture3.Load(pixel);
        case 4: return dnaTexture4.Load(pixel);
        case 5: return dnaTexture5.Load(pixel);
        case 6: return dnaTexture6.Load(pixel);
        case 7: return dnaTexture7.Load(pixel);
        case 8: return dnaTexture8.Load(pixel);
        case 9: return dnaTexture9.Load(pixel);
        case 10: return dnaTexture10.Load(pixel);
        case 11: return dnaTexture11.Load(pixel);
        case 12: return dnaTexture12.Load(pixel);
        case 13: return dnaTexture13.Load(pixel);
        case 14: return dnaTexture14.Load(pixel);
        case 15: return dnaTexture15.Load(pixel);
        default: return float4(0, 0, 0, 0);
        }
    }

    float4 sampleAt(DnaSampler sampling, DnaTexturePlace place)
    {
        switch (id.x)
        {
        case 1: return dnaSample(dnaTexture1, sampling, place);
        case 2: return dnaSample(dnaTexture2, sampling, place);
        case 3: return dnaSample(dnaTexture3, sampling, place);
        case 4: return dnaSample(dnaTexture4, sampling, place);
        case 5: return dnaSample(dnaTexture5, sampling, place);
        case 6: return dnaSample(dnaTexture6, sampling, place);
        case 7: return dnaSample(dnaTexture7, sampling, place);
        case 8: return dnaSample(dnaTexture8, sampling, place);
        case 9: return dnaSample(dnaTexture9, sampling, place);
        case 10: return dnaSample(dnaTexture10, sampling, place);
        case 11: return dnaSample(dnaTexture11, sampling, place);
        case 12: return dnaSample(dnaTexture12, sampling, place);
        case 13: return dnaSample(dnaTexture13, sampling, place);
        case 14: return dnaSample(dnaTexture14, sampling, place);
        case 15: return dnaSample(dnaTexture15, sampling, place);
        default: return float4(0, 0, 0, 0);
        }
    }
};

extension Texture2D<float4>
{
    typealias DnaHandle = DnaTexture;
}

struct DnaDepthTexture
{
    uint2 id;

    float Load(int3 pixel)
    {
        return dnaKeptDepth.Load(pixel);
    }
};

extension Texture2D<float>
{
    typealias DnaHandle = DnaDepthTexture;
}
