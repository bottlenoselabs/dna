// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Studio.Tests;

internal static class DiagnosticsText
{
    public static string[] Read(in Diagnostics diagnostics)
    {
        var texts = new List<string>();
        foreach (ref readonly var entry in diagnostics.Entries)
        {
            var source = Encoding.UTF8.GetString(DiagnosticsFunctions.GetSource(diagnostics, entry).AsUtf8());
            var message = Encoding.UTF8.GetString(DiagnosticsFunctions.GetMessage(diagnostics, entry).AsUtf8());
            var count = entry.Count == 1 ? string.Empty : $"{entry.Count} x ";
            texts.Add($"{count}{entry.Level} {source} {message}");
        }

        return [.. texts];
    }
}
