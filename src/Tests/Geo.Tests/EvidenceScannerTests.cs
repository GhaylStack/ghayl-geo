using System.Net;
using System.Net.Sockets;
using System.Text;
using GhaylGeo.Modules.Geo;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;

namespace Geo.Tests;

public sealed class EvidenceScannerTests
{
    private static EvidenceScanner Scanner(string? engine = null, int? port = null)
    {
        var config = Substitute.For<IConfiguration>();
        config["Geo:EvidenceScanner"].Returns(engine);
        config["Geo:ClamdPort"].Returns(port?.ToString(System.Globalization.CultureInfo.InvariantCulture));
        var host = Substitute.For<IHostEnvironment>();
        host.EnvironmentName.Returns(Environments.Production);
        return new EvidenceScanner(config, host, NullLogger<EvidenceScanner>.Instance);
    }

    [Fact]
    public async Task Missing_or_invalid_scanner_never_accepts_production_evidence()
    {
        var ct = TestContext.Current.CancellationToken;
        Assert.False(await Scanner().CleanAsync(new byte[16], ct));
        Assert.False(await Scanner("ClamAV", 0).CleanAsync(new byte[16], ct));
        Assert.False(await Scanner("Unknown").CleanAsync(new byte[16], ct));
    }

    [Theory]
    [InlineData("stream: OK\0", true)]
    [InlineData("stream: sample FOUND\0", false)]
    [InlineData("failure", false)]
    public async Task Local_stream_requires_exact_clean_response(string response, bool clean)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        var ct = timeout.Token;
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var scanner = Scanner("ClamAV", ((IPEndPoint)listener.LocalEndpoint).Port);
        var check = scanner.CleanAsync("sample"u8.ToArray(), ct);
        using var socket = await listener.AcceptTcpClientAsync(ct);
        await using var stream = socket.GetStream();
        var expected = "zINSTREAM\0\0\0\0\u0006sample\0\0\0\0"u8.ToArray();
        var request = new byte[expected.Length];
        await stream.ReadExactlyAsync(request, ct);
        Assert.Equal(expected, request);
        await stream.WriteAsync(Encoding.ASCII.GetBytes(response), ct);
        socket.Client.Shutdown(SocketShutdown.Send);
        Assert.Equal(clean, await check);
    }
}
