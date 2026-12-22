using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Secrets;
using Microsoft.Extensions.Options;

namespace EducationPortal.Infrastructure.Messaging;

/// <summary>
/// Sends an approved WhatsApp template message through the Cloud API (<c>POST /{version}/{phone-number-id}/messages</c>). A
/// throttled send (HTTP 429) throws <see cref="ChannelThrottledException"/>. Nothing in an error or a log carries the phone
/// number, the body or the token.
/// </summary>
public sealed partial class WhatsAppCloudSender : IWhatsAppSender
{
    /// <summary>The longest text the Cloud API accepts in one template parameter.</summary>
    public const int MaxParameterLength = 1024;

    private readonly HttpClient _http;
    private readonly IOptions<WhatsAppOptions> _options;
    private readonly ISecretProvider _secrets;

    public WhatsAppCloudSender(HttpClient http, IOptions<WhatsAppOptions> options, ISecretProvider secrets)
    {
        _http = http;
        _options = options;
        _secrets = secrets;
    }

    public async Task SendAsync(string toPhoneE164, string subject, string? body, CancellationToken cancellationToken)
    {
        var options = _options.Value;
        if (string.IsNullOrWhiteSpace(options.PhoneNumberId) || string.IsNullOrWhiteSpace(options.TemplateName))
        {
            // Fail closed: nothing is sent, and the dispatcher fails over.
            throw new InvalidOperationException("WhatsApp is not configured.");
        }

        var token = await _secrets.GetSecretAsync(SecretKey.Platform(WhatsAppOptions.AccessTokenSecretName), cancellationToken)
            ?? throw new InvalidOperationException("The WhatsApp access token is not set.");

        var payload = new
        {
            messaging_product = "whatsapp",
            // The Cloud API wants the number's digits, without the plus sign.
            to = toPhoneE164.TrimStart('+'),
            type = "template",
            template = new
            {
                name = options.TemplateName,
                language = new { code = options.TemplateLanguage },
                components = new[]
                {
                    new
                    {
                        type = "body",
                        parameters = new[] { TextParameter(subject), TextParameter(body) },
                    },
                },
            },
        };

        var url = new Uri(new Uri(options.BaseUrl), $"{options.ApiVersion}/{options.PhoneNumberId}/messages");
        using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(payload) };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await _http.SendAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            throw new ChannelThrottledException("WhatsApp");
        }

        // The status code alone goes into the error: the response body can echo the number or the text.
        response.EnsureSuccessStatusCode();
    }

    /// <summary>Template text cannot hold line breaks or runs of spaces, so they are collapsed and the text is cut to the limit.</summary>
    public static object TextParameter(string? text)
    {
        var clean = WhitespaceRun().Replace(text ?? string.Empty, " ").Trim();
        if (clean.Length > MaxParameterLength)
        {
            clean = clean[..MaxParameterLength];
        }

        return new { type = "text", text = clean };
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRun();
}
