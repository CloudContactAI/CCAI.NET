// Copyright (c) 2025 CloudContactAI LLC
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Net;
using CCAI.NET.Email;
using Moq;
using Moq.Protected;
using Xunit;

namespace CCAI.NET.Tests.Email;

/// <summary>
/// Tests for EmailService.SendToContactAsync and GetSendersAsync
/// </summary>
public class EmailContactTests
{
    private readonly Mock<HttpMessageHandler> _handler = new(MockBehavior.Strict);
    private readonly CCAIClient _client;
    private HttpRequestMessage? _request;
    private string? _body;
    private int _calls;

    public EmailContactTests()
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
        Respond(HttpStatusCode.Created,
            "{\"messageId\":11,\"campaignId\":22,\"contactId\":\"c 1\",\"email\":\"a@b.com\",\"subject\":\"Hi\",\"senderEmail\":\"s@b.com\",\"senderName\":\"S\",\"replyEmail\":\"r@b.com\",\"status\":\"PENDING\"}");

        var result = await _client.Email.SendToContactAsync("c 1", "Hi", "<p>Body</p>");

        Assert.Equal(HttpMethod.Post, _request!.Method);
        Assert.EndsWith("/api/v1/contacts/c%201/send", _request.RequestUri!.OriginalString);
        Assert.Equal("test-client-id", _request.Headers.GetValues("AccountId").Single());
        Assert.Equal("test-client-id", _request.Headers.GetValues("ClientId").Single());
        Assert.Contains("\"subject\":\"Hi\"", _body);
        Assert.DoesNotContain("senderEmail", _body);
        Assert.DoesNotContain("senderName", _body);
        Assert.DoesNotContain("replyEmail", _body);
        Assert.Equal(11, result.MessageId);
        Assert.Equal(22, result.CampaignId);
        Assert.Equal("PENDING", result.Status);
        Assert.Equal("a@b.com", result.Email);
    }

    [Fact]
    public async Task SendToContactAsync_WithSender_SendsSenderFields()
    {
        Respond(HttpStatusCode.Created, "{\"messageId\":1}");

        await _client.Email.SendToContactAsync("c1", "Hi", "x", "s@b.com", "Sender", "r@b.com");

        Assert.Contains("\"senderEmail\":\"s@b.com\"", _body);
        Assert.Contains("\"senderName\":\"Sender\"", _body);
        Assert.Contains("\"replyEmail\":\"r@b.com\"", _body);
    }

    [Fact]
    public async Task SendToContactAsync_InvalidInput_ThrowsWithoutCallingApi()
    {
        Respond(HttpStatusCode.Created, "{}");

        await Assert.ThrowsAsync<ArgumentException>(() => _client.Email.SendToContactAsync("", "s", "m"));
        await Assert.ThrowsAsync<ArgumentException>(() => _client.Email.SendToContactAsync("c1", "", "m"));
        await Assert.ThrowsAsync<ArgumentException>(() => _client.Email.SendToContactAsync("c1", "s", ""));
        Assert.Equal(0, _calls);
    }

    [Fact]
    public async Task SendToContactAsync_ApiError_Throws()
    {
        Respond(HttpStatusCode.BadRequest, "{\"error\":\"bad\"}");

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _client.Email.SendToContactAsync("c1", "s", "m"));
        Assert.Contains("Failed to send email to contact", ex.Message);
    }

    [Fact]
    public async Task GetSendersAsync_ParsesSenders()
    {
        Respond(HttpStatusCode.OK,
            "[{\"senderEmail\":\"a@b.com\",\"senderName\":\"A\",\"replyEmail\":\"r@b.com\",\"default\":true},{\"senderEmail\":\"c@d.com\",\"senderName\":\"C\",\"replyEmail\":\"r@d.com\",\"default\":false}]");

        var senders = await _client.Email.GetSendersAsync();

        Assert.Equal(HttpMethod.Get, _request!.Method);
        Assert.EndsWith("/api/v1/contacts/senders", _request.RequestUri!.OriginalString);
        Assert.Equal("test-client-id", _request.Headers.GetValues("AccountId").Single());
        Assert.Equal(2, senders.Count);
        Assert.Equal("a@b.com", senders[0].SenderEmail);
        Assert.True(senders[0].IsDefault);
        Assert.False(senders[1].IsDefault);
    }
}
