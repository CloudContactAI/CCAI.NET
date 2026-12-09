// Copyright (c) 2025 CloudContactAI LLC
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Net;
using CCAI.NET.SMS;
using Moq;
using Moq.Protected;
using Xunit;

namespace CCAI.NET.Tests.SMS;

/// <summary>
/// Tests for SMSService.SendToContactAsync
/// </summary>
public class SMSContactTests
{
    private readonly Mock<HttpMessageHandler> _handler = new(MockBehavior.Strict);
    private readonly CCAIClient _client;
    private HttpRequestMessage? _request;
    private string? _body;
    private int _calls;

    public SMSContactTests()
    {
        _client = new CCAIClient(
            new CCAIConfig { ClientId = "test-client-id", ApiKey = "test-api-key" },
            new HttpClient(_handler.Object));
    }

    private void Respond(HttpStatusCode status, string json)
    {
        _handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .Callback<HttpRequestMessage, CancellationToken>((req, _) =>
            {
                _calls++;
                _request = req;
                _body = req.Content?.ReadAsStringAsync().GetAwaiter().GetResult();
            })
            .ReturnsAsync(() => new HttpResponseMessage { StatusCode = status, Content = new StringContent(json) });
    }

    [Fact]
    public async Task SendToContactAsync_BuildsRequestAndParsesResponse()
    {
        Respond(HttpStatusCode.OK, "{\"id\": 99, \"status\": \"SENT\"}");

        var result = await _client.SMS.SendToContactAsync("contact 1/x", "Hi there");

        Assert.Equal(HttpMethod.Post, _request!.Method);
        Assert.EndsWith("/v2/messages/contact/contact%201%2Fx/send", _request.RequestUri!.OriginalString);
        Assert.Equal("Bearer", _request.Headers.Authorization?.Scheme);
        Assert.Contains("\"message\":\"Hi there\"", _body);
        Assert.DoesNotContain("pictureFileKey", _body);
        Assert.Equal("99", result.Id);
        Assert.Equal("SENT", result.Status);
    }

    [Fact]
    public async Task SendToContactAsync_WithPicture_SendsPictureFileKey()
    {
        Respond(HttpStatusCode.OK, "{\"id\": \"m1\"}");

        await _client.SMS.SendToContactAsync("c1", "MMS", "client/campaign/pic.png");

        Assert.Contains("\"pictureFileKey\":\"client/campaign/pic.png\"", _body);
    }

    [Fact]
    public async Task SendToContactAsync_InvalidInput_ThrowsWithoutCallingApi()
    {
        Respond(HttpStatusCode.OK, "{}");

        await Assert.ThrowsAsync<ArgumentException>(() => _client.SMS.SendToContactAsync("", "msg"));
        await Assert.ThrowsAsync<ArgumentException>(() => _client.SMS.SendToContactAsync("c1", ""));
        Assert.Equal(0, _calls);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.UpgradeRequired)]
    public async Task SendToContactAsync_ApiError_Throws(HttpStatusCode status)
    {
        Respond(status, "{\"error\":\"x\"}");

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _client.SMS.SendToContactAsync("c1", "msg"));
        Assert.Contains("Failed to send SMS to contact", ex.Message);
        Assert.IsType<HttpRequestException>(ex.InnerException);
    }
}
