// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Security.Cryptography;
using System.Text;

namespace bottlenoselabs.Assetyard;

internal static class CookedAssetHash
{
    private static readonly byte[] AssetyardBuild = typeof(CookedAssetHash).Module.ModuleVersionId.ToByteArray();

    public static byte[] CreateOfRaw(IEnumerable<string> rawPaths)
    {
        return CreateOfRaw(rawPaths, AssetyardBuild);
    }

    public static string Create(byte[] rawHash, string cookedPath)
    {
        return Convert.ToHexString(SHA256.HashData([.. rawHash, .. HashFile(cookedPath)]));
    }

    internal static byte[] CreateOfRaw(IEnumerable<string> rawPaths, byte[] assetyardBuild)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData(assetyardBuild);
        foreach (var rawPath in rawPaths)
        {
            hash.AppendData(SHA256.HashData(Encoding.UTF8.GetBytes(Path.GetFileName(rawPath))));
            hash.AppendData(HashFile(rawPath));
        }

        return hash.GetHashAndReset();
    }

    private static byte[] HashFile(string path)
    {
        if (!File.Exists(path))
        {
            return new byte[SHA256.HashSizeInBytes];
        }

        using var file = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete);
        return SHA256.HashData(file);
    }
}
