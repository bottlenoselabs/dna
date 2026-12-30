#pragma once

[vk::constant_id(0)]
const int dnaGroupWidth = 1;

[vk::constant_id(1)]
const int dnaGroupHeight = 1;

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
            return dnaTextures[NonUniformResourceIndex(index)].asOpaqueDescriptor<T>();
        }

        return dnaWritableTextures[index].asOpaqueDescriptor<T>();
    default:
        return defaultGetDescriptorFromHandle(handle);
    }
}

#endif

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
