#pragma once

#if defined(DNA_GPU_METAL)
#define DNA_ARGUMENTS(type, name) [[vk::binding(0)]] ConstantBuffer<type> name : register(b0)
#endif
