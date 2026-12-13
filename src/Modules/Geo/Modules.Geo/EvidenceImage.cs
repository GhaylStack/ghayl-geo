using System.Buffers.Binary;
using System.IO.Hashing;
using SkiaSharp;

namespace GhaylGeo.Modules.Geo;

internal static class EvidenceImage
{
    private static readonly SemaphoreSlim DecodeSlots = new(2, 2);

    internal static async Task<bool> AcceptAsync(string type, long length, Stream stream, CancellationToken ct, EvidenceScanner? scanner = null)
    {
        if (length is < 16 or > 5_242_880 || type is not ("image/jpeg" or "image/png")) return false;
        await DecodeSlots.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var bytes = new byte[length + 1];
            if (await stream.ReadAtLeastAsync(bytes, bytes.Length, false, ct).ConfigureAwait(false) != length) return false;
            if (scanner is not null && !await scanner.CleanAsync(bytes.AsMemory(0, (int)length), ct).ConfigureAwait(false)) return false;
            var image = bytes.AsSpan(0, (int)length);
            bool png = type == "image/png";
            if (!(png ? CleanPng(image) : CleanJpeg(image))) return false;
            using var encoded = new MemoryStream(bytes, 0, (int)length, writable: false);
            using var codec = SKCodec.Create(encoded, out var result);
            if (result != SKCodecResult.Success || codec.EncodedFormat != (png ? SKEncodedImageFormat.Png : SKEncodedImageFormat.Jpeg))
                return false;
            int width = codec.Info.Width, height = codec.Info.Height;
            if (width is < 1 or > 8192 || height is < 1 or > 8192 || width * height > 16_000_000) return false;
            using var bitmap = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul));
            return codec.GetPixels(bitmap.Info, bitmap.GetPixels()) == SKCodecResult.Success;
        }
        finally { DecodeSlots.Release(); }
    }

    // Preserve original evidence bytes. Reject optional text, profiles, EXIF, animation and trailing data.
    private static bool CleanPng(ReadOnlySpan<byte> bytes)
    {
        if (bytes[0] != 137 || !bytes[1..4].SequenceEqual("PNG"u8) || !bytes[4..8].SequenceEqual("\r\n\u001a\n"u8)) return false;
        bytes = bytes[8..];
        while (bytes.Length >= 12)
        {
            var size = BinaryPrimitives.ReadInt32BigEndian(bytes);
            if (size < 0 || size > bytes.Length - 12) return false;
            var name = bytes[4..8];
            if (Crc32.HashToUInt32(bytes.Slice(4, size + 4)) != BinaryPrimitives.ReadUInt32BigEndian(bytes[(size + 8)..]))
                return false;
            if (name.SequenceEqual("IEND"u8)) return size == 0 && bytes.Length == 12;
            if (!name.SequenceEqual("IHDR"u8) && !name.SequenceEqual("IDAT"u8) && !name.SequenceEqual("PLTE"u8)
                && !name.SequenceEqual("tRNS"u8) && !name.SequenceEqual("sRGB"u8) && !name.SequenceEqual("gAMA"u8)
                && !name.SequenceEqual("cHRM"u8) && !name.SequenceEqual("pHYs"u8)) return false;
            bytes = bytes[(size + 12)..];
        }
        return false;
    }

    // Inspect each marker, including between progressive scans. Only thumbnail-free JFIF is permitted.
    private static bool CleanJpeg(ReadOnlySpan<byte> bytes)
    {
        if (bytes[0] != 255 || bytes[1] != 216) return false;
        var scan = false;
        for (int i = 2; i < bytes.Length;)
        {
            if (bytes[i++] != 255)
            {
                if (!scan) return false;
                continue;
            }
            while (i < bytes.Length && bytes[i] == 255) i++;
            if (i == bytes.Length) return false;
            var marker = bytes[i++];
            if (scan && marker is 0 or >= 0xd0 and <= 0xd7) continue;
            if (marker == 0xd9) return scan && i == bytes.Length;
            if (marker is not (0xe0 or 0xc0 or 0xc1 or 0xc2 or 0xc4 or 0xdb or 0xdd or 0xda)
                || i > bytes.Length - 2) return false;
            int size = BinaryPrimitives.ReadUInt16BigEndian(bytes[i..]);
            if (size < 2 || size > bytes.Length - i) return false;
            if (marker == 0xe0 && (size != 16 || !bytes[(i + 2)..].StartsWith("JFIF\0"u8)
                || bytes[i + 14] != 0 || bytes[i + 15] != 0)) return false;
            scan = marker == 0xda;
            i += size;
        }
        return false;
    }
}
