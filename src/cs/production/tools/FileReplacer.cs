// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Tools;

internal static class FileReplacer
{
    public const string WritingExtension = ".writing";

    private const int MostTries = 10;

    private static readonly TimeSpan TimeBetweenTries = TimeSpan.FromMilliseconds(10);

    public static void Write(string path, string text)
    {
        var writingPath = path + WritingExtension;
        for (var i = 1; i <= MostTries; i++)
        {
            try
            {
                File.WriteAllText(writingPath, text);
                File.Move(writingPath, path, true);
                return;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                if (i == MostTries)
                {
                    Console.Error.WriteLine($"'{path}' couldn't be written: {exception.Message}");
                    return;
                }

                Thread.Sleep(TimeBetweenTries);
            }
        }
    }
}
