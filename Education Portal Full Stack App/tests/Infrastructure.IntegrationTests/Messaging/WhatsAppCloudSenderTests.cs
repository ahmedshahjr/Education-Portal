using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Secrets;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Infrastructure.Messaging;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Messaging;

/// <summary>
/// The WhatsApp Cloud API sender (T-011.2). The HTTP boundary is a stub, so no message is sent: the request must carry the
/// approved template, the digits of the number and the token from the secret store, and a throttled or failed send must
/// report its outcome without the number, the body or the token.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public class WhatsAppCloudSenderTests
{
    private const string Token = "test-access-token-value";
    private const string Phone = "+15555550100";

    [Test]
    public async Task ShouldPostTheApprovedTemplateWithTheDigitsOfTheNumberAndTheTokenFromTheSecretStore()
    {
        HttpRequestMessage? captured = null;
        string? body = null;
        var handler = new StubHandler(async (request, _) =>
        {
            captured = request;
            body = await request.Content!.ReadAsStringAsync();
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

        var sender = Build(handler, Configured(), new FakeSecrets(Token));
        await sender.SendAsync(Phone, "Attendance alert", "Your child was absent   today.\r\nPlease call the office.", CancellationToken.None);

        captured.ShouldNotBeNull();
        captured!.Method.ShouldBe(HttpMethod.Post);
        captured.RequestUri!.ToString().ShouldBe("https://graph.example.test/v21.0/12345/messages");
        captured.Headers.Authorization!.Scheme.ShouldBe("Bearer");
        captured.Headers.Authorization!.Parameter.ShouldBe(Token);

        using var json = JsonDocument.Parse(body!);
        var root = json.RootElement;
        root.GetProperty("messaging_product").GetString().ShouldBe("whatsapp");
        root.GetProperty("to").GetString().ShouldBe("15555550100");
        root.GetProperty("type").GetString().ShouldBe("template");
        var template = root.GetProperty("template");
        template.GetProperty("name").GetString().ShouldBe("edp_notice");
        template.GetProperty("language").GetProperty("code").GetString().ShouldBe("ur");
        var parameters = template.GetProperty("components")[0].GetProperty("parameters");
        parameters[0].GetProperty("text").GetString().ShouldBe("Attendance alert");
        parameters[1].GetProperty("text").GetString().ShouldBe("Your child was absent today. Please call the office.");
    }

    [Test]
    public async Task ShouldReportAThrottledSendAsChannelThrottled()
    {
        var sender = Build(new StubHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.TooManyRequests))), Configured(), new FakeSecrets(Token));

        var error = await Should.ThrowAsync<ChannelThrottledException>(() => sender.SendAsync(Phone, "Subject", "Body", CancellationToken.None));
        error.Message.ShouldNotContain(Phone);
    }

    [Test]
    public async Task ShouldFailWithoutLeakingTheNumberTheBodyOrTheTokenWhenTheProviderRefuses()
    {
        var sender = Build(
            new StubHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = JsonContent.Create(new { echo = Phone, token = Token }) })),
            Configured(),
            new FakeSecrets(Token));

        var error = await Should.ThrowAsync<HttpRequestException>(() => sender.SendAsync(Phone, "Subject", "Secret body", CancellationToken.None));
        error.Message.ShouldNotContain(Phone);
        error.Message.ShouldNotContain(Token);
        error.Message.ShouldNotContain("Secret body");
    }

    [Test]
    public async Task ShouldSendNothingWhenWhatsAppIsNotConfigured()
    {
        var calls = 0;
        var handler = new StubHandler((_, _) =>
        {
            calls++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        });

        var sender = Build(handler, new WhatsAppOptions { BaseUrl = "https://graph.example.test" }, new FakeSecrets(Token));

        await Should.ThrowAsync<InvalidOperationException>(() => sender.SendAsync(Phone, "Subject", "Body", CancellationToken.None));
        calls.ShouldBe(0);
    }

    [Test]
    public async Task ShouldFailClosedWhenTheAccessTokenIsMissing()
    {
        var calls = 0;
        var handler = new StubHandler((_, _) =>
        {
            calls++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        });

        var sender = Build(handler, Configured(), new FakeSecrets(null));

        await Should.ThrowAsync<InvalidOperationException>(() => sender.SendAsync(Phone, "Subject", "Body", CancellationToken.None));
        calls.ShouldBe(0);
    }

    [Test]
    public void ShouldCollapseWhitespaceAndCutTemplateTextToTheProviderLimit()
    {
        var text = new string('x', WhatsAppCloudSender.MaxParameterLength + 50);
        var parameter = JsonSerializer.Serialize(WhatsAppCloudSender.TextParameter(text));
        using var json = JsonDocument.Parse(parameter);
        json.RootElement.GetProperty("text").GetString()!.Length.ShouldBe(WhatsAppCloudSender.MaxParameterLength);

        using var collapsed = JsonDocument.Parse(JsonSerializer.Serialize(WhatsAppCloudSender.TextParameter(null)));
        collapsed.RootElement.GetProperty("text").GetString().ShouldBe(string.Empty);
    }

    private static WhatsAppOptions Configured() => new()
    {
        BaseUrl = "https://graph.example.test",
        ApiVersion = "v21.0",
        PhoneNumberId = "12345",
        TemplateName = "edp_notice",
        TemplateLanguage = "ur",
    };

    private static WhatsAppCloudSender Build(HttpMessageHandler handler, WhatsAppOptions options, ISecretProvider secrets) =>
        new(new HttpClient(handler), Options.Create(options), secrets);

    private sealed class StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            respond(request, cancellationToken);
    }

    private sealed class FakeSecrets(string? token) : ISecretProvider
    {
        public Task<string?> GetSecretAsync(SecretKey key, CancellationToken cancellationToken) =>
            Task.FromResult(key.Path == "platform/" + WhatsAppOptions.AccessTokenSecretName ? token : null);

        public Task SetSecretAsync(SecretKey key, string value, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task DeleteSecretAsync(SecretKey key, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
