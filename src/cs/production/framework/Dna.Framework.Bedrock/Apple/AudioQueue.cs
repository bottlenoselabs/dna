// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class AudioQueue
{
    public const uint LinearSamples = 0x6C70636D;
    public const uint FloatSamples = 1;
    public const uint PackedSamples = 8;

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.AudioToolbox, EntryPoint = "AudioQueueNewOutput")]
    public static unsafe partial int Create(
        AudioFormat* format,
        delegate* unmanaged<nint, nint, AudioQueueBuffer*, void> freed,
        nint userData,
        nint runLoop,
        nint runLoopMode,
        uint flags,
        nint* queue);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.AudioToolbox, EntryPoint = "AudioQueueAllocateBuffer")]
    public static unsafe partial int AllocateBuffer(
        nint queue,
        uint bytes,
        AudioQueueBuffer** buffer);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.AudioToolbox, EntryPoint = "AudioQueueEnqueueBuffer")]
    public static unsafe partial int Enqueue(
        nint queue,
        AudioQueueBuffer* buffer,
        uint packetCount,
        nint packets);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.AudioToolbox, EntryPoint = "AudioQueueStart")]
    public static safe partial int Start(nint queue, nint startTime);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.AudioToolbox, EntryPoint = "AudioQueueDispose")]
    public static safe partial int Destroy(nint queue, byte isImmediate);
}
