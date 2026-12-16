// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public readonly partial struct Thread
{
    [LibraryImport(NativeLibraries.C, EntryPoint = "gettid")]
    private static safe partial int GetCurrentIdOnLinux();

    [LibraryImport(NativeLibraries.C, EntryPoint = "getpid")]
    private static safe partial int GetProcessIdOnLinux();
}
