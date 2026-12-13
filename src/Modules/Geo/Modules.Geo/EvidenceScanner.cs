using System.Buffers.Binary;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace GhaylGeo.Modules.Geo;

internal sealed partial class EvidenceScanner(IConfiguration configuration, IHostEnvironment environment,
    ILogger<EvidenceScanner> logger)
{
    public async Task<bool> CleanAsync(ReadOnlyMemory<byte> bytes, CancellationToken ct)
    {
        var engine = configuration["Geo:EvidenceScanner"];
        if (engine is null && environment.IsDevelopment()) return true;
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(60));
        try
        {
            var clean = engine switch
            {
                "WindowsDefender" when OperatingSystem.IsWindows() =>
                    await DefenderAsync(bytes, deadline.Token).ConfigureAwait(false),
                "ClamAV" when int.TryParse(configuration["Geo:ClamdPort"], out var port) && port is > 0 and <= 65535 =>
                    await ClamdAsync(bytes, port, deadline.Token).ConfigureAwait(false),
                _ => false
            };
            if (!clean) LogRejected(logger);
            return clean;
        }
        catch (Exception ex) when (!ct.IsCancellationRequested && ex is IOException or SocketException
            or UnauthorizedAccessException or OperationCanceledException or System.ComponentModel.Win32Exception)
        {
            LogRejected(logger);
            return false;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Geo evidence rejected. Check scanner health and configuration.")]
    private static partial void LogRejected(ILogger logger);

    private static async Task<bool> DefenderAsync(ReadOnlyMemory<byte> bytes, CancellationToken ct)
    {
        var executable = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "Windows Defender", "MpCmdRun.exe");
        if (!File.Exists(executable)) return false;
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".bin");
        await using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None,
            81920, FileOptions.Asynchronous))
        {
            try { await output.WriteAsync(bytes, ct).ConfigureAwait(false); }
            catch
            {
                await output.DisposeAsync().ConfigureAwait(false);
                File.Delete(path);
                throw;
            }
        }
        try
        {
            using var process = Process.Start(new ProcessStartInfo(executable)
            {
                UseShellExecute = false, CreateNoWindow = true,
                ArgumentList = { "-Scan", "-ScanType", "3", "-File", path }
            });
            if (process is null) return false;
            try { await process.WaitForExitAsync(ct).ConfigureAwait(false); }
            finally { if (!process.HasExited) process.Kill(); }
            if (process.ExitCode != 0 || !File.Exists(path)) return false;
            // A completed remediation can return success too. Require byte identity.
            await using var verified = File.OpenRead(path);
            var after = await SHA256.HashDataAsync(verified, ct).ConfigureAwait(false);
            return CryptographicOperations.FixedTimeEquals(after, SHA256.HashData(bytes.Span));
        }
        finally { File.Delete(path); }
    }

    private static async Task<bool> ClamdAsync(ReadOnlyMemory<byte> bytes, int port, CancellationToken ct)
    {
        using var socket = new TcpClient();
        await socket.ConnectAsync(IPAddress.Loopback, port, ct).ConfigureAwait(false);
        await using var stream = socket.GetStream();
        await stream.WriteAsync("zINSTREAM\0"u8.ToArray(), ct).ConfigureAwait(false);
        var header = new byte[4];
        BinaryPrimitives.WriteInt32BigEndian(header, bytes.Length);
        await stream.WriteAsync(header, ct).ConfigureAwait(false);
        await stream.WriteAsync(bytes, ct).ConfigureAwait(false);
        await stream.WriteAsync(new byte[4], ct).ConfigureAwait(false);
        var reply = new byte["stream: OK\0"u8.Length];
        await stream.ReadExactlyAsync(reply, ct).ConfigureAwait(false);
        return reply.AsSpan().SequenceEqual("stream: OK\0"u8);
    }
}
