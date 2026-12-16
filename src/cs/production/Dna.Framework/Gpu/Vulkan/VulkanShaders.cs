// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Framework;

internal static class VulkanShaders
{
    public const uint VertexStage = 0;
    public const uint FragmentStage = 4;
    public const uint ComputeStage = 5;

    private const uint Magic = 0x07230203;
    private const int HeaderLength = 5 * sizeof(uint);
    private const uint EntryPointInstruction = 15;
    private const int EntryPointNameWord = 3;

    public static bool CreateModule(
        ReadOnlySpan<byte> shader,
        out ulong module,
        out Error error)
    {
        module = 0;
        error = default;
        var isSpirV = shader.Length > HeaderLength && shader.Length % sizeof(uint) == 0 && BinaryPrimitives.ReadUInt32LittleEndian(shader) == Magic;
        if (!isSpirV)
        {
            error = new Error(ErrorCode.NotParsed, "The shader isn't SPIR-V: build it from Slang for Vulkan."u8);
            return false;
        }

        fixed (byte* code = shader)
        {
            var moduleInfo = new VkShaderModuleCreateInfo
            {
                Type = VkStructureType.ShaderModuleCreateInfo,
                CodeSize = (nuint)shader.Length,
                Code = (uint*)code
            };
            ulong createdModule = 0;
            unsafe
            {
                var result = VulkanFunctions.CreateShaderModule(VulkanDevice.Device, &moduleInfo, null, &createdModule);
                if (result != 0)
                {
                    error = Error.Create(ErrorCode.NotParsed, "Vulkan couldn't read the shader: it failed with {0}."u8, result);
                    return false;
                }
            }

            module = createdModule;
        }

        return true;
    }

    public static void DestroyModule(ulong module)
    {
        unsafe
        {
            VulkanFunctions.DestroyShaderModule(VulkanDevice.Device, module, null);
        }
    }

    public static bool HasEntryPoint(
        ReadOnlySpan<byte> shader,
        ReadOnlySpan<byte> entryPoint,
        uint stage,
        out Error error)
    {
        error = default;
        var offset = HeaderLength;
        while (offset + sizeof(uint) <= shader.Length)
        {
            var word = BinaryPrimitives.ReadUInt32LittleEndian(shader[offset..]);
            var length = (int)(word >> 16) * sizeof(uint);
            if (length == 0 || offset + length > shader.Length)
            {
                break;
            }

            var instruction = shader.Slice(offset, length);
            if ((word & 0xFFFF) == EntryPointInstruction && BinaryPrimitives.ReadUInt32LittleEndian(instruction[sizeof(uint)..]) == stage)
            {
                var name = instruction[(EntryPointNameWord * sizeof(uint))..];
                var nameLength = name.IndexOf((byte)0);
                if (nameLength >= 0 && name[..nameLength].SequenceEqual(entryPoint))
                {
                    return true;
                }
            }

            offset += length;
        }

        var problem = stage switch
        {
            VertexStage => "The shader has no vertex function named {0}."u8,
            FragmentStage => "The shader has no fragment function named {0}."u8,
            _ => "The shader has no compute function named {0}."u8
        };
        error = Error.Create(ErrorCode.NotFound, problem, entryPoint);
        return false;
    }
}
