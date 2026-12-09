// Copyright (c) 2025 CloudContactAI LLC
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json.Serialization;

namespace CCAI.NET.Email;

/// <summary>
/// Request body for sending a single email to an existing contact.
/// The sender fields are optional; the account defaults are used when they are not set.
/// </summary>
public record EmailContactRequest
{
    /// <summary>Email subject</summary>
    [JsonPropertyName("subject")]
    public string Subject { get; init; } = string.Empty;

    /// <summary>HTML message content</summary>
    [JsonPropertyName("message")]
    public string Message { get; init; } = string.Empty;

    /// <summary>Sender email address</summary>
    [JsonPropertyName("senderEmail")]
    public string? SenderEmail { get; init; }

    /// <summary>Sender name</summary>
    [JsonPropertyName("senderName")]
    public string? SenderName { get; init; }

    /// <summary>Reply-to email address</summary>
    [JsonPropertyName("replyEmail")]
    public string? ReplyEmail { get; init; }
}

/// <summary>
/// Response of sending a single email to a contact. The email is queued (PENDING) and delivered asynchronously.
/// </summary>
public record EmailContactResponse
{
    /// <summary>ID of the queued message</summary>
    [JsonPropertyName("messageId")]
    public long MessageId { get; init; }

    /// <summary>ID of the default campaign that holds the message</summary>
    [JsonPropertyName("campaignId")]
    public long? CampaignId { get; init; }

    /// <summary>Contact ID</summary>
    [JsonPropertyName("contactId")]
    public string? ContactId { get; init; }

    /// <summary>Recipient email address</summary>
    [JsonPropertyName("email")]
    public string? Email { get; init; }

    /// <summary>Email subject</summary>
    [JsonPropertyName("subject")]
    public string? Subject { get; init; }

    /// <summary>Sender email address</summary>
    [JsonPropertyName("senderEmail")]
    public string? SenderEmail { get; init; }

    /// <summary>Sender name</summary>
    [JsonPropertyName("senderName")]
    public string? SenderName { get; init; }

    /// <summary>Reply-to email address</summary>
    [JsonPropertyName("replyEmail")]
    public string? ReplyEmail { get; init; }

    /// <summary>Message status (PENDING when queued)</summary>
    [JsonPropertyName("status")]
    public string? Status { get; init; }
}

/// <summary>
/// A sender available for the account
/// </summary>
public record EmailSender
{
    /// <summary>Sender email address</summary>
    [JsonPropertyName("senderEmail")]
    public string SenderEmail { get; init; } = string.Empty;

    /// <summary>Sender name</summary>
    [JsonPropertyName("senderName")]
    public string? SenderName { get; init; }

    /// <summary>Reply-to email address</summary>
    [JsonPropertyName("replyEmail")]
    public string? ReplyEmail { get; init; }

    /// <summary>Whether this is the default sender</summary>
    [JsonPropertyName("default")]
    public bool IsDefault { get; init; }
}
