using System.Buffers.Binary;
using System.Net.Sockets;
using System.Text;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using Microsoft.Extensions.Options;

namespace EducationPortal.Infrastructure.Scanning;

/// <summary>Options for the ClamAV daemon that scans homework files (EDP-61). Read from the <c>Scanning:ClamAv</c> section.</summary>
public sealed class ClamAvOptions
{
    public const string SectionName = "Scanning:ClamAv";

    public string? Host { get; init; }

    public int Port { get; init; } = 3310;
}

/// <summary>
/// Scans a file with a ClamAV daemon over TCP, using the INSTREAM command (clamd protocol). Any reply other than "OK" for a
/// clean file, or a failure to reach the daemon, is an error, so the upload is refused (fail closed).
/// </summary>
public sealed class ClamAvHomeworkFileScanner(IOptions<ClamAvOptions> options) : IHomeworkFileScanner
{
    private const int ChunkSize = 64 * 1024;

    public async Task<bool> IsCleanAsync(byte[] content, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.Host))
        {
            throw new ServiceUnavailableException("ClamAV is not configured (Scanning:ClamAv:Host).");
        }

        try
        {
            return await ScanAsync(settings.Host, settings.Port, content, cancellationToken);
        }
        catch (Exception exception) when (exception is SocketException or IOException)
        {
            throw new ServiceUnavailableException("ClamAV could not be reached (Scanning:ClamAv), so the file was not stored.", exception);
        }
    }

    private static async Task<bool> ScanAsync(string host, int port, byte[] content, CancellationToken cancellationToken)
    {
        using var client = new TcpClient();
        await client.ConnectAsync(host, port, cancellationToken);
        await using var stream = client.GetStream();

        await stream.WriteAsync("zINSTREAM\0"u8.ToArray(), cancellationToken);
        for (var offset = 0; offset < content.Length; offset += ChunkSize)
        {
            var length = Math.Min(ChunkSize, content.Length - offset);
            var header = new byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(header, (uint)length);
            await stream.WriteAsync(header, cancellationToken);
            await stream.WriteAsync(content.AsMemory(offset, length), cancellationToken);
        }

        await stream.WriteAsync(new byte[4], cancellationToken);

        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, cancellationToken);
        var reply = Encoding.ASCII.GetString(buffer.ToArray()).Trim('\0', '\n', ' ');

        if (reply.EndsWith("OK", StringComparison.Ordinal))
        {
            return true;
        }

        if (reply.EndsWith("FOUND", StringComparison.Ordinal))
        {
            return false;
        }

        throw new ServiceUnavailableException("ClamAV returned an unexpected reply, so the file was not stored.");
    }
}
