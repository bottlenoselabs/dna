#!/usr/bin/env dotnet
#:project ../../framework/Dna.Framework.Errors/Dna.Framework.Errors.csproj
#:project ../../framework/Dna.Framework.Inputs.Recordings/Dna.Framework.Inputs.Recordings.csproj
#:project ../../framework/Dna.Framework.Memory/Dna.Framework.Memory.csproj
#:project ../../framework/Dna.Framework.Strings/Dna.Framework.Strings.csproj
// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;
using bottlenoselabs.Dna.Framework;

if (args.Length != 2)
{
    Console.Error.WriteLine("Usage: dotnet Recordings.cs <recording> <new recording, as text if its name ends with .txt>");
    return 1;
}

var initialized = Memory.Initialize(new MemoryOptions());
if (initialized.IsError)
{
    Console.Error.WriteLine($"error: {Describe(initialized.Error)}");
    return 1;
}

var converted = InputRecordings.Convert(Encoding.UTF8.GetBytes(args[0]), Encoding.UTF8.GetBytes(args[1]));
if (converted.IsError)
{
    Console.Error.WriteLine($"error: {Describe(converted.Error)}");
}

Memory.Shutdown();
return converted.IsError ? 1 : 0;

static string Describe(Error error)
{
    Span<byte> text = stackalloc byte[512];
    var length = error.Write(text, default, out _);
    return Encoding.UTF8.GetString(text[..length]);
}
