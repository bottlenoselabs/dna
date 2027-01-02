// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Native;

internal static partial class WebGpu
{
    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "initializeGpu")]
    public static safe partial int InitializeGpu();

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "shutdownGpu")]
    public static safe partial void ShutdownGpu();

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "waitForGpu")]
    public static safe partial void WaitForGpu();

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "waitForFrame")]
    public static safe partial int WaitForFrame();

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "resizeHeaps")]
    public static safe partial int ResizeHeaps(uint size);

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "writeHeaps")]
    public static unsafe partial void WriteHeaps(
        uint address,
        byte* bytes,
        int length);

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "createTexture")]
    public static safe partial int CreateTexture(
        int width,
        int height,
        int format,
        int isRenderTarget);

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "destroyTexture")]
    public static safe partial void DestroyTexture(int texture);

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "createAttachment")]
    public static safe partial int CreateAttachment(
        int width,
        int height,
        int format,
        int isMultisampled);

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "destroyAttachment")]
    public static safe partial void DestroyAttachment(int attachment);

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "createSampler")]
    public static safe partial int CreateSampler(int filter, int wrap);

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "destroySampler")]
    public static safe partial void DestroySampler(int sampler);

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "createRenderPipeline")]
    public static unsafe partial int CreateRenderPipeline(
        byte* shader,
        int shaderLength,
        byte* vertexEntryPoint,
        int vertexEntryPointLength,
        byte* fragmentEntryPoint,
        int fragmentEntryPointLength,
        int colorFormat,
        int isMultisampled,
        int blend,
        int cull,
        int hasDepthTarget,
        int depthCompare,
        int isDepthWritten);

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "destroyRenderPipeline")]
    public static safe partial void DestroyRenderPipeline(int pipeline);

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "createCommands")]
    public static safe partial int CreateCommands();

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "destroyCommands")]
    public static safe partial void DestroyCommands(int commands);

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "beginCommands")]
    public static safe partial void BeginCommands(int commands);

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "copyToTexture")]
    public static safe partial void CopyToTexture(
        int commands,
        uint address,
        int texture);

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "beginRenderPass")]
    public static safe partial void BeginRenderPass(
        int commands,
        int colorTarget,
        int multisampledTarget,
        float red,
        float green,
        float blue,
        float alpha,
        int depthTarget,
        float clearDepth,
        int isDepthKept);

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "setViewport")]
    public static safe partial void SetViewport(
        int commands,
        float x,
        float y,
        float width,
        float height);

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "bindRenderPipeline")]
    public static safe partial void BindRenderPipeline(int commands, int pipeline);

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "draw")]
    public static safe partial void Draw(
        int commands,
        uint arguments,
        int vertexCount,
        int instanceCount);

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "endRenderPass")]
    public static safe partial void EndRenderPass(int commands);

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "submit")]
    public static safe partial void Submit(
        int commands,
        int timeline,
        ulong value);

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "createTimeline")]
    public static safe partial int CreateTimeline();

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "destroyTimeline")]
    public static safe partial void DestroyTimeline(int timeline);

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "getCompletedValue")]
    public static safe partial ulong GetCompletedValue(int timeline);
}
