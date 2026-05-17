using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Locksky.Core.Entities;

namespace Locksky.API.Services;

public class WebhookService
{
    private readonly HttpClient _http;

    public WebhookService(HttpClient http)
    {
        _http = http;
    }

    public async Task<bool> DispatchAsync(WebhookEndpoint endpoint, string plainSecret, object payload)
    {
        var body = JsonSerializer.Serialize(payload);
        var signature = Sign(body, plainSecret);

        var request = new HttpRequestMessage(HttpMethod.Post, endpoint.Url)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };

        request.Headers.Add("X-Locksky-Signature", signature);
        request.Headers.Add("X-Locksky-Timestamp", DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString());

        var response = await _http.SendAsync(request);
        return response.IsSuccessStatusCode;
    }

    private static string Sign(string body, string secret)
    {
        var key = Encoding.UTF8.GetBytes(secret);
        var data = Encoding.UTF8.GetBytes(body);
        var hash = HMACSHA256.HashData(key, data);
        return Convert.ToHexString(hash).ToLower();
    }
}
