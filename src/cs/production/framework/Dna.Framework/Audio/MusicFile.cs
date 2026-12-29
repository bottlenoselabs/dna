// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[AllowCopy]
[StructLayout(LayoutKind.Auto)]
internal readonly struct MusicFile
{
    private readonly AssetReader _reader;

    private MusicFile(
        AssetReader reader,
        int channelCount,
        int sampleCount)
    {
        _reader = reader;
        ChannelCount = channelCount;
        SampleCount = sampleCount;
    }

    public int ChannelCount { get; }

    public int SampleCount { get; }

    public static Result<MusicFile> Open(StringSpan path)
    {
        var opened = Assets.OpenWithoutLog(path);
        if (opened.IsError)
        {
            return opened.Error;
        }

        var reader = opened.Value;
        if (reader.IsInLoadedBundle)
        {
            reader.Close();
            return Error.Create(ErrorCode.NotSupported, "The music '{0}' is in a bundle, which is kept in memory. Move it out of the .bundle folder."u8, path);
        }

        Span<byte> header = stackalloc byte[CookedSound.HeaderSize];
        var size = reader.GetSize();
        var read = reader.Read(header, 0);
        if (size.IsError || read.IsError)
        {
            reader.Close();
            return size.IsError ? size.Error : read.Error;
        }

        if (!CookedSound.TryReadHeader(header[..read.Value], size.Value, out var channelCount, out var sampleCount))
        {
            reader.Close();
            return Error.Create(ErrorCode.FileDamaged, "The music '{0}' isn't one that Assetyard cooked."u8, path);
        }

        return new MusicFile(reader, channelCount, sampleCount);
    }

    public bool TryRead(int firstSample, Span<short> samples)
    {
        Span<byte> bytes;
        unsafe
        {
            bytes = MemoryMarshal.AsBytes(samples);
        }

        var offset = CookedSound.HeaderSize + ((long)firstSample * ChannelCount * sizeof(short));
        var read = _reader.Read(bytes, offset);
        return !read.IsError && read.Value == bytes.Length;
    }

    public void Close()
    {
        _reader.Close();
    }
}
