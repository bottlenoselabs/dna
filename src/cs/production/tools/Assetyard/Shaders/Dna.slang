#pragma once

#if defined(DNA_GPU_WEBGPU)
static const int dnaGroupWidth = 64;
static const int dnaGroupHeight = 1;
#else
[vk::constant_id(0)]
const int dnaGroupWidth = 1;

[vk::constant_id(1)]
const int dnaGroupHeight = 1;
#endif

#if defined(DNA_GPU_METAL)

#define DNA_ARGUMENTS(type, name) [[vk::binding(0)]] ConstantBuffer<type> name : register(b0)

#elif defined(DNA_GPU_VULKAN)

#define DNA_ARGUMENTS(type, name) \
    struct DnaArguments \
    { \
        type* value; \
    }; \
    [[vk::push_constant]] ConstantBuffer<DnaArguments> dnaArguments; \
    property type* name \
    { \
        get \
        { \
            return dnaArguments.value; \
        } \
    }

[vk::binding(0, 0)]
__DynamicResource<__DynamicResourceKind.Sampler> dnaSamplers[];

[vk::binding(1, 0)]
__DynamicResource<__DynamicResourceKind.General> dnaTextures[];

[vk::binding(2, 0)]
__DynamicResource<__DynamicResourceKind.General> dnaWritableTextures[];

export T getDescriptorFromHandle<T>(DescriptorHandle<T> handle)
    where T : IOpaqueDescriptor
{
    __target_switch
    {
    case spirv:
        uint index = ((uint2)handle).x;
        if (T.kind == DescriptorKind.Sampler)
        {
            return dnaSamplers[index].asOpaqueDescriptor<T>();
        }

        if (T.descriptorAccess == DescriptorAccess.Read)
        {
            return dnaTextures[index].asOpaqueDescriptor<T>();
        }

        return dnaWritableTextures[index].asOpaqueDescriptor<T>();
    default:
        return defaultGetDescriptorFromHandle(handle);
    }
}

#endif

#if defined(DNA_GPU_WEBGPU)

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

#else

struct GpuSpan<T>
{
    T* items;
    uint count;
    uint unused;

    __subscript(uint index) -> T
    {
        [ForceInline]
        get
        {
            return items[index];
        }
        [ForceInline]
        [nonmutating]
        set
        {
            items[index] = newValue;
        }
    }
};

#endif
