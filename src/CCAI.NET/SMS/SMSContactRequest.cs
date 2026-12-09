// Copyright (c) 2025 CloudContactAI LLC
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json.Serialization;

namespace CCAI.NET.SMS;

/// <summary>
/// Request body for sending a single message to an existing contact
/// </summary>
public record SMSContactRequest
{
    /// <summary>
    /// Message content
    /// </summary>
    [JsonPropertyName("message")]
    public string Message { get; init; } = string.Empty;

    /// <summary>
    /// Optional file key of an uploaded picture (sends an MMS)
    /// </summary>
    [JsonPropertyName("pictureFileKey")]
    public string? PictureFileKey { get; init; }
}
