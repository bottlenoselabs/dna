// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Assetyard;

internal static class CookingLock
{
    public const string FileName = ".cooking";

    private static readonly TimeSpan TimeBetweenTries = TimeSpan.FromMilliseconds(10);

    public static FileStream Take(string folder)
    {
        _ = Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, FileName);
        while (true)
        {
            try
            {
                return new FileStream(path, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
            }
            catch (IOException) when (File.Exists(path))
            {
                Thread.Sleep(TimeBetweenTries);
            }
        }
    }
}
