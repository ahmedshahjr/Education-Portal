using System.Net;
using System.Net.Sockets;
using System.Text;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Infrastructure.Scanning;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Scanning;

/// <summary>
/// The scanner against a local TCP listener that answers as clamd does (EDP-61, EDP-113). A daemon that cannot be reached or
/// that answers with an error refuses the file (fail closed).
/// </summary>
public class ClamAvHomeworkFileScannerTests
{
    [TestCase("stream: OK\0", true)]
    [TestCase("stream: Eicar-Test-Signature FOUND\0", false)]
    public async Task ShouldReadTheDaemonsVerdict(string reply, bool expected)
    {
        (await ScanAsync(reply)).ShouldBe(expected);
    }

    [Test]
    public async Task ShouldRefuseTheFileWhenTheDaemonAnswersWithAnError()
    {
        await Should.ThrowAsync<ServiceUnavailableException>(() => ScanAsync("INSTREAM size limit exceeded. ERROR\0"));
    }

    [Test]
    public async Task ShouldRefuseTheFileWhenTheDaemonCannotBeReached()
    {
        // A port that was free a moment ago: nothing listens on it.
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();

        await Should.ThrowAsync<ServiceUnavailableException>(() => Scanner(port).IsCleanAsync([1, 2, 3], CancellationToken.None));
    }

    [Test]
    public async Task ShouldRefuseTheFileWhenNoHostIsConfigured()
    {
        var scanner = new ClamAvHomeworkFileScanner(Options.Create(new ClamAvOptions()));

        await Should.ThrowAsync<ServiceUnavailableException>(() => scanner.IsCleanAsync([1], CancellationToken.None));
        await Should.ThrowAsync<ServiceUnavailableException>(() => new NotConfiguredHomeworkFileScanner().IsCleanAsync([1], CancellationToken.None));
    }

    private static async Task<bool> ScanAsync(string reply)
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var daemon = AnswerOnceAsync(listener, reply);

        var verdict = await Scanner(((IPEndPoint)listener.LocalEndpoint).Port).IsCleanAsync([1, 2, 3], CancellationToken.None);
        await daemon;
        return verdict;
    }

    private static ClamAvHomeworkFileScanner Scanner(int port) =>
        new(Options.Create(new ClamAvOptions { Host = "127.0.0.1", Port = port }));

    /// <summary>Reads the command, one chunk of three bytes and the empty chunk that ends the stream, then answers.</summary>
    private static async Task AnswerOnceAsync(TcpListener listener, string reply)
    {
        using var client = await listener.AcceptTcpClientAsync();
        await using var stream = client.GetStream();
        await stream.ReadExactlyAsync(new byte["zINSTREAM\0".Length + 4 + 3 + 4]);
        await stream.WriteAsync(Encoding.ASCII.GetBytes(reply));
    }
}
