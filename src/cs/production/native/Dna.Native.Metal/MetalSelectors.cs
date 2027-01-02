// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Native;

internal static class MetalSelectors
{
    public static readonly nint SetDrawableSize = ObjectiveC.Selector("setDrawableSize:"u8);

    public static readonly nint SupportsFamily = ObjectiveC.Selector("supportsFamily:"u8);

    public static readonly nint NewMtl4CommandQueue = ObjectiveC.Selector("newMTL4CommandQueue"u8);

    public static readonly nint NewCompilerWithDescriptorError = ObjectiveC.Selector("newCompilerWithDescriptor:error:"u8);

    public static readonly nint NewResidencySetWithDescriptorError = ObjectiveC.Selector("newResidencySetWithDescriptor:error:"u8);

    public static readonly nint AddResidencySet = ObjectiveC.Selector("addResidencySet:"u8);

    public static readonly nint RemoveResidencySet = ObjectiveC.Selector("removeResidencySet:"u8);

    public static readonly nint AddAllocation = ObjectiveC.Selector("addAllocation:"u8);

    public static readonly nint RemoveAllocation = ObjectiveC.Selector("removeAllocation:"u8);

    public static readonly nint Commit = ObjectiveC.Selector("commit"u8);

    public static readonly nint CommitCountOptions = ObjectiveC.Selector("commit:count:options:"u8);

    public static readonly nint AddFeedbackHandler = ObjectiveC.Selector("addFeedbackHandler:"u8);

    public static readonly nint GpuStartTime = ObjectiveC.Selector("GPUStartTime"u8);

    public static readonly nint GpuEndTime = ObjectiveC.Selector("GPUEndTime"u8);

    public static readonly nint NewSharedEvent = ObjectiveC.Selector("newSharedEvent"u8);

    public static readonly nint SignalEventValue = ObjectiveC.Selector("signalEvent:value:"u8);

    public static readonly nint WaitUntilSignaledValueTimeoutMS = ObjectiveC.Selector("waitUntilSignaledValue:timeoutMS:"u8);

    public static readonly nint SignaledValue = ObjectiveC.Selector("signaledValue"u8);

    public static readonly nint NewBufferWithLengthOptions = ObjectiveC.Selector("newBufferWithLength:options:"u8);

    public static readonly nint Contents = ObjectiveC.Selector("contents"u8);

    public static readonly nint GpuAddress = ObjectiveC.Selector("gpuAddress"u8);

    public static readonly nint Texture2DDescriptorWithPixelFormatWidthHeightMipmapped = ObjectiveC.Selector("texture2DDescriptorWithPixelFormat:width:height:mipmapped:"u8);

    public static readonly nint SetUsage = ObjectiveC.Selector("setUsage:"u8);

    public static readonly nint StorageMode = ObjectiveC.Selector("storageMode"u8);

    public static readonly nint SetStorageMode = ObjectiveC.Selector("setStorageMode:"u8);

    public static readonly nint SetTextureType = ObjectiveC.Selector("setTextureType:"u8);

    public static readonly nint SetSampleCount = ObjectiveC.Selector("setSampleCount:"u8);

    public static readonly nint SetRasterSampleCount = ObjectiveC.Selector("setRasterSampleCount:"u8);

    public static readonly nint NewTextureWithDescriptorIOSurfacePlane = ObjectiveC.Selector("newTextureWithDescriptor:iosurface:plane:"u8);

    public static readonly nint NewTextureWithDescriptor = ObjectiveC.Selector("newTextureWithDescriptor:"u8);

    public static readonly nint GetBytesBytesPerRowFromRegionMipmapLevel = ObjectiveC.Selector("getBytes:bytesPerRow:fromRegion:mipmapLevel:"u8);

    public static readonly nint SetSource = ObjectiveC.Selector("setSource:"u8);

    public static readonly nint SetOptions = ObjectiveC.Selector("setOptions:"u8);

    public static readonly nint NewLibraryWithDescriptorError = ObjectiveC.Selector("newLibraryWithDescriptor:error:"u8);

    public static readonly nint NewFunctionWithName = ObjectiveC.Selector("newFunctionWithName:"u8);

    public static readonly nint FunctionType = ObjectiveC.Selector("functionType"u8);

    public static readonly nint SetName = ObjectiveC.Selector("setName:"u8);

    public static readonly nint SetLibrary = ObjectiveC.Selector("setLibrary:"u8);

    public static readonly nint SetVertexFunctionDescriptor = ObjectiveC.Selector("setVertexFunctionDescriptor:"u8);

    public static readonly nint SetFragmentFunctionDescriptor = ObjectiveC.Selector("setFragmentFunctionDescriptor:"u8);

    public static readonly nint ColorAttachments = ObjectiveC.Selector("colorAttachments"u8);

    public static readonly nint ObjectAtIndexedSubscript = ObjectiveC.Selector("objectAtIndexedSubscript:"u8);

    public static readonly nint SetPixelFormat = ObjectiveC.Selector("setPixelFormat:"u8);

    public static readonly nint SetBlendingState = ObjectiveC.Selector("setBlendingState:"u8);

    public static readonly nint SetSourceRgbBlendFactor = ObjectiveC.Selector("setSourceRGBBlendFactor:"u8);

    public static readonly nint SetDestinationRgbBlendFactor = ObjectiveC.Selector("setDestinationRGBBlendFactor:"u8);

    public static readonly nint SetDestinationAlphaBlendFactor = ObjectiveC.Selector("setDestinationAlphaBlendFactor:"u8);

    public static readonly nint NewRenderPipelineStateWithDescriptorCompilerTaskOptionsError = ObjectiveC.Selector("newRenderPipelineStateWithDescriptor:compilerTaskOptions:error:"u8);

    public static readonly nint NewCommandAllocator = ObjectiveC.Selector("newCommandAllocator"u8);

    public static readonly nint NewCommandBuffer = ObjectiveC.Selector("newCommandBuffer"u8);

    public static readonly nint SetMaxBufferBindCount = ObjectiveC.Selector("setMaxBufferBindCount:"u8);

    public static readonly nint NewArgumentTableWithDescriptorError = ObjectiveC.Selector("newArgumentTableWithDescriptor:error:"u8);

    public static readonly nint Reset = ObjectiveC.Selector("reset"u8);

    public static readonly nint BeginCommandBufferWithAllocator = ObjectiveC.Selector("beginCommandBufferWithAllocator:"u8);

    public static readonly nint EndCommandBuffer = ObjectiveC.Selector("endCommandBuffer"u8);

    public static readonly nint RenderCommandEncoderWithDescriptor = ObjectiveC.Selector("renderCommandEncoderWithDescriptor:"u8);

    public static readonly nint SetTexture = ObjectiveC.Selector("setTexture:"u8);

    public static readonly nint SetResolveTexture = ObjectiveC.Selector("setResolveTexture:"u8);

    public static readonly nint SetLoadAction = ObjectiveC.Selector("setLoadAction:"u8);

    public static readonly nint SetStoreAction = ObjectiveC.Selector("setStoreAction:"u8);

    public static readonly nint SetClearColor = ObjectiveC.Selector("setClearColor:"u8);

    public static readonly nint SetArgumentTableAtStages = ObjectiveC.Selector("setArgumentTable:atStages:"u8);

    public static readonly nint SetViewport = ObjectiveC.Selector("setViewport:"u8);

    public static readonly nint SetRenderPipelineState = ObjectiveC.Selector("setRenderPipelineState:"u8);

    public static readonly nint SetAddressAtIndex = ObjectiveC.Selector("setAddress:atIndex:"u8);

    public static readonly nint EndEncoding = ObjectiveC.Selector("endEncoding"u8);

    public static readonly nint CommitCount = ObjectiveC.Selector("commit:count:"u8);

    public static readonly nint WaitForDrawable = ObjectiveC.Selector("waitForDrawable:"u8);

    public static readonly nint SignalDrawable = ObjectiveC.Selector("signalDrawable:"u8);

    public static readonly nint Present = ObjectiveC.Selector("present"u8);

    public static readonly nint PresentAfterMinimumDuration = ObjectiveC.Selector("presentAfterMinimumDuration:"u8);

    public static readonly nint SetMaximumDrawableCount = ObjectiveC.Selector("setMaximumDrawableCount:"u8);

    public static readonly nint NextDrawable = ObjectiveC.Selector("nextDrawable"u8);

    public static readonly nint Texture = ObjectiveC.Selector("texture"u8);

    public static readonly nint Width = ObjectiveC.Selector("width"u8);

    public static readonly nint Height = ObjectiveC.Selector("height"u8);

    public static readonly nint SetDevice = ObjectiveC.Selector("setDevice:"u8);

    public static readonly nint SetFramebufferOnly = ObjectiveC.Selector("setFramebufferOnly:"u8);

    public static readonly nint ResidencySet = ObjectiveC.Selector("residencySet"u8);

    public static readonly nint HasUnifiedMemory = ObjectiveC.Selector("hasUnifiedMemory"u8);

    public static readonly nint RecommendedMaxWorkingSetSize = ObjectiveC.Selector("recommendedMaxWorkingSetSize"u8);

    public static readonly nint CurrentAllocatedSize = ObjectiveC.Selector("currentAllocatedSize"u8);

    public static readonly nint MipmapLevelCount = ObjectiveC.Selector("mipmapLevelCount"u8);

    public static readonly nint GpuResourceID = ObjectiveC.Selector("gpuResourceID"u8);

    public static readonly nint SetMinFilter = ObjectiveC.Selector("setMinFilter:"u8);

    public static readonly nint SetMagFilter = ObjectiveC.Selector("setMagFilter:"u8);

    public static readonly nint SetMipFilter = ObjectiveC.Selector("setMipFilter:"u8);

    public static readonly nint SetSAddressMode = ObjectiveC.Selector("setSAddressMode:"u8);

    public static readonly nint SetTAddressMode = ObjectiveC.Selector("setTAddressMode:"u8);

    public static readonly nint SetSupportArgumentBuffers = ObjectiveC.Selector("setSupportArgumentBuffers:"u8);

    public static readonly nint NewSamplerStateWithDescriptor = ObjectiveC.Selector("newSamplerStateWithDescriptor:"u8);

    public static readonly nint ComputeCommandEncoder = ObjectiveC.Selector("computeCommandEncoder"u8);

    public static readonly nint CopyFromBufferToTexture = ObjectiveC.Selector("copyFromBuffer:sourceOffset:sourceBytesPerRow:sourceBytesPerImage:sourceSize:toTexture:destinationSlice:destinationLevel:destinationOrigin:"u8);

    public static readonly nint CopyFromTextureToBuffer = ObjectiveC.Selector("copyFromTexture:sourceSlice:sourceLevel:sourceOrigin:sourceSize:toBuffer:destinationOffset:destinationBytesPerRow:destinationBytesPerImage:"u8);

    public static readonly nint SetLevel = ObjectiveC.Selector("setLevel:"u8);

    public static readonly nint SetTextureAtIndex = ObjectiveC.Selector("setTexture:atIndex:"u8);

    public static readonly nint SetMaxTextureBindCount = ObjectiveC.Selector("setMaxTextureBindCount:"u8);

    public static readonly nint DrawPrimitivesInstanced = ObjectiveC.Selector("drawPrimitives:vertexStart:vertexCount:instanceCount:baseInstance:"u8);

    public static readonly nint BarrierAfterQueueStages = ObjectiveC.Selector("barrierAfterQueueStages:beforeStages:visibilityOptions:"u8);

    public static readonly nint BarrierAfterStages = ObjectiveC.Selector("barrierAfterStages:beforeQueueStages:visibilityOptions:"u8);

    public static readonly nint DepthAttachment = ObjectiveC.Selector("depthAttachment"u8);

    public static readonly nint SetClearDepth = ObjectiveC.Selector("setClearDepth:"u8);

    public static readonly nint SetDepthCompareFunction = ObjectiveC.Selector("setDepthCompareFunction:"u8);

    public static readonly nint SetCompareFunction = ObjectiveC.Selector("setCompareFunction:"u8);

    public static readonly nint SetDepthWriteEnabled = ObjectiveC.Selector("setDepthWriteEnabled:"u8);

    public static readonly nint NewDepthStencilStateWithDescriptor = ObjectiveC.Selector("newDepthStencilStateWithDescriptor:"u8);

    public static readonly nint SetDepthStencilState = ObjectiveC.Selector("setDepthStencilState:"u8);

    public static readonly nint SetCullMode = ObjectiveC.Selector("setCullMode:"u8);

    public static readonly nint SetFrontFacingWinding = ObjectiveC.Selector("setFrontFacingWinding:"u8);

    public static readonly nint DrawIndexedPrimitivesInstanced = ObjectiveC.Selector("drawIndexedPrimitives:indexCount:indexType:indexBuffer:indexBufferLength:instanceCount:"u8);

    public static readonly nint SetComputeFunctionDescriptor = ObjectiveC.Selector("setComputeFunctionDescriptor:"u8);

    public static readonly nint NewComputePipelineStateWithDescriptorCompilerTaskOptionsError = ObjectiveC.Selector("newComputePipelineStateWithDescriptor:compilerTaskOptions:error:"u8);

    public static readonly nint SetRequiredThreadsPerThreadgroup = ObjectiveC.Selector("setRequiredThreadsPerThreadgroup:"u8);

    public static readonly nint MaxTotalThreadsPerThreadgroup = ObjectiveC.Selector("maxTotalThreadsPerThreadgroup"u8);

    public static readonly nint SetComputePipelineState = ObjectiveC.Selector("setComputePipelineState:"u8);

    public static readonly nint SetArgumentTable = ObjectiveC.Selector("setArgumentTable:"u8);

    public static readonly nint DispatchThreadgroups = ObjectiveC.Selector("dispatchThreadgroups:threadsPerThreadgroup:"u8);

    public static readonly nint SetLanguageVersion = ObjectiveC.Selector("setLanguageVersion:"u8);
}
