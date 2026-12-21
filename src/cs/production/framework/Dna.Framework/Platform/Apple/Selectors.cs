// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class Selectors
{
    public static readonly nint Alloc = ObjectiveC.Selector("alloc"u8);

    public static readonly nint Init = ObjectiveC.Selector("init"u8);

    public static readonly nint New = ObjectiveC.Selector("new"u8);

    public static readonly nint Release = ObjectiveC.Selector("release"u8);

    public static readonly nint Retain = ObjectiveC.Selector("retain"u8);

    public static readonly nint Utf8String = ObjectiveC.Selector("UTF8String"u8);

    public static readonly nint LocalizedDescription = ObjectiveC.Selector("localizedDescription"u8);

    public static readonly nint InitWithBytesLengthEncoding = ObjectiveC.Selector("initWithBytes:length:encoding:"u8);

    public static readonly nint SharedApplication = ObjectiveC.Selector("sharedApplication"u8);

    public static readonly nint SetActivationPolicy = ObjectiveC.Selector("setActivationPolicy:"u8);

    public static readonly nint SetMainMenu = ObjectiveC.Selector("setMainMenu:"u8);

    public static readonly nint AddItem = ObjectiveC.Selector("addItem:"u8);

    public static readonly nint SetSubmenu = ObjectiveC.Selector("setSubmenu:"u8);

    public static readonly nint AddItemWithTitleActionKeyEquivalent = ObjectiveC.Selector("addItemWithTitle:action:keyEquivalent:"u8);

    public static readonly nint Terminate = ObjectiveC.Selector("terminate:"u8);

    public static readonly nint FinishLaunching = ObjectiveC.Selector("finishLaunching"u8);

    public static readonly nint SetDelegate = ObjectiveC.Selector("setDelegate:"u8);

    public static readonly nint Activate = ObjectiveC.Selector("activate"u8);

    public static readonly nint NextEventMatchingMaskUntilDateInModeDequeue = ObjectiveC.Selector("nextEventMatchingMask:untilDate:inMode:dequeue:"u8);

    public static readonly nint SendEvent = ObjectiveC.Selector("sendEvent:"u8);

    public static readonly nint UpdateWindows = ObjectiveC.Selector("updateWindows"u8);

    public static readonly nint DistantPast = ObjectiveC.Selector("distantPast"u8);

    public static readonly nint InitWithContentRectStyleMaskBackingDefer = ObjectiveC.Selector("initWithContentRect:styleMask:backing:defer:"u8);

    public static readonly nint SetReleasedWhenClosed = ObjectiveC.Selector("setReleasedWhenClosed:"u8);

    public static readonly nint SetTitle = ObjectiveC.Selector("setTitle:"u8);

    public static readonly nint SetTabbingMode = ObjectiveC.Selector("setTabbingMode:"u8);

    public static readonly nint ContentView = ObjectiveC.Selector("contentView"u8);

    public static readonly nint SetLayer = ObjectiveC.Selector("setLayer:"u8);

    public static readonly nint SetWantsLayer = ObjectiveC.Selector("setWantsLayer:"u8);

    public static readonly nint BackingScaleFactor = ObjectiveC.Selector("backingScaleFactor"u8);

    public static readonly nint SetContentsScale = ObjectiveC.Selector("setContentsScale:"u8);

    public static readonly nint SetDrawableSize = ObjectiveC.Selector("setDrawableSize:"u8);

    public static readonly nint Center = ObjectiveC.Selector("center"u8);

    public static readonly nint MakeKeyAndOrderFront = ObjectiveC.Selector("makeKeyAndOrderFront:"u8);

    public static readonly nint Close = ObjectiveC.Selector("close"u8);

    public static readonly nint Frame = ObjectiveC.Selector("frame"u8);

    public static readonly nint Layer = ObjectiveC.Selector("layer"u8);

    public static readonly nint WindowShouldClose = ObjectiveC.Selector("windowShouldClose:"u8);

    public static readonly nint WindowDidResize = ObjectiveC.Selector("windowDidResize:"u8);

    public static readonly nint ApplicationShouldTerminate = ObjectiveC.Selector("applicationShouldTerminate:"u8);

    public static readonly nint SupportsFamily = ObjectiveC.Selector("supportsFamily:"u8);

    public static readonly nint NewMtl4CommandQueue = ObjectiveC.Selector("newMTL4CommandQueue"u8);

    public static readonly nint NewCompilerWithDescriptorError = ObjectiveC.Selector("newCompilerWithDescriptor:error:"u8);

    public static readonly nint NewResidencySetWithDescriptorError = ObjectiveC.Selector("newResidencySetWithDescriptor:error:"u8);

    public static readonly nint AddResidencySet = ObjectiveC.Selector("addResidencySet:"u8);

    public static readonly nint RemoveResidencySet = ObjectiveC.Selector("removeResidencySet:"u8);

    public static readonly nint AddAllocation = ObjectiveC.Selector("addAllocation:"u8);

    public static readonly nint RemoveAllocation = ObjectiveC.Selector("removeAllocation:"u8);

    public static readonly nint Commit = ObjectiveC.Selector("commit"u8);

    public static readonly nint RequestResidency = ObjectiveC.Selector("requestResidency"u8);

    public static readonly nint NewSharedEvent = ObjectiveC.Selector("newSharedEvent"u8);

    public static readonly nint SignalEventValue = ObjectiveC.Selector("signalEvent:value:"u8);

    public static readonly nint WaitUntilSignaledValueTimeoutMS = ObjectiveC.Selector("waitUntilSignaledValue:timeoutMS:"u8);

    public static readonly nint SignaledValue = ObjectiveC.Selector("signaledValue"u8);

    public static readonly nint NewBufferWithLengthOptions = ObjectiveC.Selector("newBufferWithLength:options:"u8);

    public static readonly nint Contents = ObjectiveC.Selector("contents"u8);

    public static readonly nint GpuAddress = ObjectiveC.Selector("gpuAddress"u8);

    public static readonly nint Texture2DDescriptorWithPixelFormatWidthHeightMipmapped = ObjectiveC.Selector("texture2DDescriptorWithPixelFormat:width:height:mipmapped:"u8);

    public static readonly nint SetUsage = ObjectiveC.Selector("setUsage:"u8);

    public static readonly nint SetStorageMode = ObjectiveC.Selector("setStorageMode:"u8);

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

    public static readonly nint NextDrawable = ObjectiveC.Selector("nextDrawable"u8);

    public static readonly nint Texture = ObjectiveC.Selector("texture"u8);

    public static readonly nint PixelFormat = ObjectiveC.Selector("pixelFormat"u8);

    public static readonly nint Width = ObjectiveC.Selector("width"u8);

    public static readonly nint Height = ObjectiveC.Selector("height"u8);

    public static readonly nint SetDevice = ObjectiveC.Selector("setDevice:"u8);

    public static readonly nint SetFramebufferOnly = ObjectiveC.Selector("setFramebufferOnly:"u8);

    public static readonly nint ResidencySet = ObjectiveC.Selector("residencySet"u8);

    public static readonly nint OcclusionState = ObjectiveC.Selector("occlusionState"u8);

    public static readonly nint ProcessInfo = ObjectiveC.Selector("processInfo"u8);

    public static readonly nint BeginActivityWithOptionsReason = ObjectiveC.Selector("beginActivityWithOptions:reason:"u8);

    public static readonly nint EndActivity = ObjectiveC.Selector("endActivity:"u8);

    public static readonly nint HasUnifiedMemory = ObjectiveC.Selector("hasUnifiedMemory"u8);

    public static readonly nint RecommendedMaxWorkingSetSize = ObjectiveC.Selector("recommendedMaxWorkingSetSize"u8);

    public static readonly nint CurrentAllocatedSize = ObjectiveC.Selector("currentAllocatedSize"u8);

    public static readonly nint WindowDidChangeOcclusionState = ObjectiveC.Selector("windowDidChangeOcclusionState:"u8);

    public static readonly nint WindowDidChangeBackingProperties = ObjectiveC.Selector("windowDidChangeBackingProperties:"u8);

    public static readonly nint DistantFuture = ObjectiveC.Selector("distantFuture"u8);

    public static readonly nint OtherEventWithType = ObjectiveC.Selector("otherEventWithType:location:modifierFlags:timestamp:windowNumber:context:subtype:data1:data2:"u8);

    public static readonly nint PostEventAtStart = ObjectiveC.Selector("postEvent:atStart:"u8);

    public static readonly nint Type = ObjectiveC.Selector("type"u8);

    public static readonly nint Window = ObjectiveC.Selector("window"u8);

    public static readonly nint IsKeyWindow = ObjectiveC.Selector("isKeyWindow"u8);

    public static readonly nint IsARepeat = ObjectiveC.Selector("isARepeat"u8);

    public static readonly nint ModifierFlags = ObjectiveC.Selector("modifierFlags"u8);

    public static readonly nint KeyCode = ObjectiveC.Selector("keyCode"u8);

    public static readonly nint ButtonNumber = ObjectiveC.Selector("buttonNumber"u8);

    public static readonly nint LocationInWindow = ObjectiveC.Selector("locationInWindow"u8);

    public static readonly nint DeltaX = ObjectiveC.Selector("deltaX"u8);

    public static readonly nint DeltaY = ObjectiveC.Selector("deltaY"u8);

    public static readonly nint ScrollingDeltaX = ObjectiveC.Selector("scrollingDeltaX"u8);

    public static readonly nint ScrollingDeltaY = ObjectiveC.Selector("scrollingDeltaY"u8);

    public static readonly nint HasPreciseScrollingDeltas = ObjectiveC.Selector("hasPreciseScrollingDeltas"u8);

    public static readonly nint SetAcceptsMouseMovedEvents = ObjectiveC.Selector("setAcceptsMouseMovedEvents:"u8);

    public static readonly nint WindowDidResignKey = ObjectiveC.Selector("windowDidResignKey:"u8);

    public static readonly nint WindowDidEndLiveResize = ObjectiveC.Selector("windowDidEndLiveResize:"u8);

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

    public static readonly nint DrawIndexedPrimitivesInstanced = ObjectiveC.Selector("drawIndexedPrimitives:indexCount:indexType:indexBuffer:indexBufferLength:instanceCount:"u8);

    public static readonly nint SetComputeFunctionDescriptor = ObjectiveC.Selector("setComputeFunctionDescriptor:"u8);

    public static readonly nint NewComputePipelineStateWithDescriptorCompilerTaskOptionsError = ObjectiveC.Selector("newComputePipelineStateWithDescriptor:compilerTaskOptions:error:"u8);

    public static readonly nint SetRequiredThreadsPerThreadgroup = ObjectiveC.Selector("setRequiredThreadsPerThreadgroup:"u8);

    public static readonly nint MaxTotalThreadsPerThreadgroup = ObjectiveC.Selector("maxTotalThreadsPerThreadgroup"u8);

    public static readonly nint SetComputePipelineState = ObjectiveC.Selector("setComputePipelineState:"u8);

    public static readonly nint SetArgumentTable = ObjectiveC.Selector("setArgumentTable:"u8);

    public static readonly nint DispatchThreadgroups = ObjectiveC.Selector("dispatchThreadgroups:threadsPerThreadgroup:"u8);

    public static readonly nint SetLanguageVersion = ObjectiveC.Selector("setLanguageVersion:"u8);

    public static readonly nint InitWithFrame = ObjectiveC.Selector("initWithFrame:"u8);

    public static readonly nint SetContentView = ObjectiveC.Selector("setContentView:"u8);

    public static readonly nint MakeFirstResponder = ObjectiveC.Selector("makeFirstResponder:"u8);

    public static readonly nint InterpretKeyEvents = ObjectiveC.Selector("interpretKeyEvents:"u8);

    public static readonly nint ArrayWithObject = ObjectiveC.Selector("arrayWithObject:"u8);

    public static readonly nint Array = ObjectiveC.Selector("array"u8);

    public static readonly nint IsKindOfClass = ObjectiveC.Selector("isKindOfClass:"u8);

    public static readonly nint String = ObjectiveC.Selector("string"u8);

    public static readonly nint InsertTextReplacementRange = ObjectiveC.Selector("insertText:replacementRange:"u8);

    public static readonly nint DoCommandBySelector = ObjectiveC.Selector("doCommandBySelector:"u8);

    public static readonly nint SetMarkedTextSelectedRangeReplacementRange = ObjectiveC.Selector("setMarkedText:selectedRange:replacementRange:"u8);

    public static readonly nint UnmarkText = ObjectiveC.Selector("unmarkText"u8);

    public static readonly nint SelectedRange = ObjectiveC.Selector("selectedRange"u8);

    public static readonly nint MarkedRange = ObjectiveC.Selector("markedRange"u8);

    public static readonly nint HasMarkedText = ObjectiveC.Selector("hasMarkedText"u8);

    public static readonly nint AttributedSubstringForProposedRangeActualRange = ObjectiveC.Selector("attributedSubstringForProposedRange:actualRange:"u8);

    public static readonly nint ValidAttributesForMarkedText = ObjectiveC.Selector("validAttributesForMarkedText"u8);

    public static readonly nint FirstRectForCharacterRangeActualRange = ObjectiveC.Selector("firstRectForCharacterRange:actualRange:"u8);

    public static readonly nint CharacterIndexForPoint = ObjectiveC.Selector("characterIndexForPoint:"u8);

    public static readonly nint AcceptsFirstResponder = ObjectiveC.Selector("acceptsFirstResponder"u8);

    public static readonly nint CharactersIgnoringModifiers = ObjectiveC.Selector("charactersIgnoringModifiers"u8);

    public static readonly nint GeneralPasteboard = ObjectiveC.Selector("generalPasteboard"u8);

    public static readonly nint ClearContents = ObjectiveC.Selector("clearContents"u8);

    public static readonly nint SetStringForType = ObjectiveC.Selector("setString:forType:"u8);

    public static readonly nint StringForType = ObjectiveC.Selector("stringForType:"u8);
}
