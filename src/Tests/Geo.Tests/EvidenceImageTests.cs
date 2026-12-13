using GhaylGeo.Modules.Geo;
using Xunit;

namespace Geo.Tests;

public sealed class EvidenceImageTests
{
    private static async Task<bool> Accept(byte[] bytes, string type, int? declared = null)
    {
        using var stream = new MemoryStream(bytes);
        return await EvidenceImage.AcceptAsync(type, declared ?? bytes.Length, stream, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Png_requires_pixel_decode_and_rejects_embedded_text()
    {
        const string type = "image/png";
        var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAMAAAACCAIAAAASFvFNAAAAFUlEQVQI12NkYPjPwMDAwMDAxAADABErAQPyz1XMAAAAAElFTkSuQmCC");
        Assert.True(await Accept(png, type));
        Assert.False(await Accept(png, "image/jpeg"));
        // A disposed stream makes accidental reads above the limit fail the test.
        var unreadable = new MemoryStream(png);
        await unreadable.DisposeAsync();
        Assert.False(await EvidenceImage.AcceptAsync(type, 5_242_881, unreadable, TestContext.Current.CancellationToken));
        Assert.False(await Accept(png, type, png.Length - 1));
        Assert.False(await Accept(png, type, png.Length + 1));
        Assert.False(await Accept([.. png, 0], type));
        Assert.False(await Accept(Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAMAAAACCAIAAAASFvFNAAAAC3RFWHRDb21tZW50AEdQU7mGBZEAAAAVSURBVAjXY2Rg+M/AwMDAwMDEAAMAESsBA/LPVcwAAAAASUVORK5CYII="), type));
        // Structurally intact chunks and correct CRCs with invalid compressed pixels.
        Assert.False(await Accept(Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAMAAAACCAIAAAASFvFNAAAADElEQVQAAAAAAAAAAAAAAABKvOYPAAAAAElFTkSuQmCC"), type));
    }

    [Fact]
    public async Task Jpeg_rejects_exif_comments_truncation_and_trailing_bytes()
    {
        const string type = "image/jpeg";
        var jpg = Convert.FromBase64String("/9j/4AAQSkZJRgABAQAAAQABAAD/2wBDAAMCAgICAgMCAgIDAwMDBAYEBAQEBAgGBgUGCQgKCgkICQkKDA8MCgsOCwkJDRENDg8QEBEQCgwSExIQEw8QEBD/2wBDAQMDAwQDBAgEBAgQCwkLEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBD/wAARCAACAAMDAREAAhEBAxEB/8QAFAABAAAAAAAAAAAAAAAAAAAACf/EABQQAQAAAAAAAAAAAAAAAAAAAAD/xAAVAQEBAAAAAAAAAAAAAAAAAAAGCf/EABQRAQAAAAAAAAAAAAAAAAAAAAD/2gAMAwEAAhEDEQA/AD3VTB3/2Q==");
        Assert.True(await Accept(jpg, type));
        Assert.False(await Accept(jpg[..^2], type));
        Assert.False(await Accept([.. jpg, 1], type));
        Assert.False(await Accept([255, 216, 255, 225, 0, 8, .. "Exif\0\0"u8, .. jpg[2..]], type));
        Assert.False(await Accept([255, 216, 255, 254, 0, 4, 1, 2, .. jpg[2..]], type));
    }
}
