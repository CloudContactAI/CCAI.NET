# CCAI.NET

A C# client library for interacting with the [CloudContactAI](https://cloudcontactai.com) API.

## Features

- Send SMS messages to single or multiple recipients
- Send MMS messages with images (automatic S3 upload)
- Send Email campaigns to single or multiple recipients
- Send a single SMS/MMS or email to an existing contact (`SendToContactAsync`, `GetSendersAsync`)
- Brand registration and management for TCR verification
- Campaign registration and management for TCR carrier vetting
- Manage contact opt-out preferences (SetDoNotText)
- Validate email addresses (valid/invalid/risky) and phone numbers (valid/invalid/landline)
- Webhook management: register, list, update, delete
- Webhook signature verification
- Template variable substitution (`${firstName}`, `${lastName}`)
- Async/await support
- Progress tracking
- Comprehensive error handling
- Full test coverage

## Requirements

- .NET 8.0 or higher

## Installation

```bash
dotnet add package CloudContactAI.CCAI.NET
dotnet add package DotNetEnv
```

## Configuration

Create a `.env` file in your project root:

```
CCAI_CLIENT_ID=1231
CCAI_API_KEY=your-api-key-here
```

## Usage

### SMS Basic Usage

```csharp
using CCAI.NET;
using CCAI.NET.SMS;
using DotNetEnv;

// Load environment variables
Env.Load();

// Initialize the client
var config = new CCAIConfig
{
    ClientId = Environment.GetEnvironmentVariable("CCAI_CLIENT_ID") ?? throw new InvalidOperationException("CCAI_CLIENT_ID not found"),
    ApiKey = Environment.GetEnvironmentVariable("CCAI_API_KEY") ?? throw new InvalidOperationException("CCAI_API_KEY not found")
};

using var ccai = new CCAIClient(config);

// Send a single SMS
var response = await ccai.SMS.SendSingleAsync(
    firstName: "John",
    lastName: "Doe",
    phone: "+15551234567",
    message: "Hello ${FirstName}, this is a test message!",
    title: "Test Campaign"
);

Console.WriteLine($"Message sent with ID: {response.Id}");

// Send to multiple recipients
var accounts = new List<Account>
{
    new Account
    {
        FirstName = "John",
        LastName = "Doe",
        Phone = "+15551234567"
    },
    new Account
    {
        FirstName = "Jane",
        LastName = "Smith",
        Phone = "+15559876543"
    }
};

var campaignResponse = await ccai.SMS.SendAsync(
    accounts: accounts,
    message: "Hello ${FirstName} ${LastName}, this is a test message!",
    title: "Bulk Test Campaign"
);

Console.WriteLine($"Campaign sent with ID: {campaignResponse.CampaignId}");
```

### SMS — Template-Controlled Accounts

If an account has been configured to enforce template-only messaging, all campaigns must reference a pre-approved template ID. Sending a free-text message to such an account will result in a `422` error.

```csharp
// Send to multiple recipients using a template
var response = await ccai.SMS.SendWithTemplateAsync(
    accounts: accounts,
    templateId: 12345,   // the ID of the approved template
    title: "My Campaign"
);

// Send to a single recipient using a template
var response = await ccai.SMS.SendSingleWithTemplateAsync(
    firstName: "John",
    lastName: "Doe",
    phone: "+15551234567",
    templateId: 12345,
    title: "My Campaign"
);
```

The message body is resolved server-side from the template. Variable substitution (e.g. `${FirstName}`) is applied automatically using the recipient's account data.

### SMS/MMS to an existing contact

```csharp
// SMS to a contact (by contact ID; the contact's userClientId also works)
var sent = await ccai.SMS.SendToContactAsync("contact-id-123", "Hello from the SDK!");
Console.WriteLine($"Message sent with ID: {sent.Id}");

// MMS to a contact (pictureFileKey from the MMS upload workflow)
await ccai.SMS.SendToContactAsync("contact-id-123", "Check this out!", pictureFileKey: "clientId/campaign/photo.png");
```

An empty `contactId` or `message` throws `ArgumentException` without calling the API. API errors (404 contact not found, 400, 426) throw `InvalidOperationException` with the `HttpRequestException` as inner exception.

### MMS Usage

```csharp
using CCAI.NET;
using CCAI.NET.SMS;
using DotNetEnv;

// Load environment variables
Env.Load();

// Initialize the client
var config = new CCAIConfig
{
    ClientId = Environment.GetEnvironmentVariable("CCAI_CLIENT_ID") ?? throw new InvalidOperationException("CCAI_CLIENT_ID not found"),
    ApiKey = Environment.GetEnvironmentVariable("CCAI_API_KEY") ?? throw new InvalidOperationException("CCAI_API_KEY not found")
};

using var ccai = new CCAIClient(config);

// Create options with progress tracking
var options = new SMSOptions
{
    Timeout = 60,
    OnProgress = status => Console.WriteLine($"Progress: {status}")
};

// Complete MMS workflow (get URL, upload image, send MMS)
var imagePath = "path/to/your/image.jpg";
var contentType = "image/jpeg";

// Define recipient
var account = new Account
{
    FirstName = "John",
    LastName = "Doe",
    Phone = "+15551234567"  // Use E.164 format
};

// Send MMS with image in one step
var response = await ccai.MMS.SendWithImageAsync(
    imagePath: imagePath,
    contentType: contentType,
    accounts: new[] { account },
    message: "Hello ${FirstName}, check out this image!",
    title: "MMS Campaign Example",
    options: options
);

Console.WriteLine($"MMS sent! Campaign ID: {response.CampaignId}");
```

### Email Usage

```csharp
using CCAI.NET;
using CCAI.NET.Email;
using DotNetEnv;

// Load environment variables
Env.Load();

// Initialize the client
var config = new CCAIConfig
{
    ClientId = Environment.GetEnvironmentVariable("CCAI_CLIENT_ID") ?? throw new InvalidOperationException("CCAI_CLIENT_ID not found"),
    ApiKey = Environment.GetEnvironmentVariable("CCAI_API_KEY") ?? throw new InvalidOperationException("CCAI_API_KEY not found")
};

using var ccai = new CCAIClient(config);

// Send a single email
var response = await ccai.Email.SendSingleAsync(
    firstName: "John",
    lastName: "Doe",
    email: "john@example.com",
    subject: "Welcome to Our Service",
    message: "<p>Hello ${FirstName},</p><p>Thank you for signing up!</p>",
    senderEmail: "noreply@yourcompany.com",
    replyEmail: "support@yourcompany.com",
    senderName: "Your Company",
    title: "Welcome Email"
);

Console.WriteLine($"Email sent with ID: {response.Id}");

// Send to multiple recipients
var emailAccounts = new List<EmailAccount>
{
    new EmailAccount
    {
        FirstName = "John",
        LastName = "Doe",
        Email = "john@example.com"
    },
    new EmailAccount
    {
        FirstName = "Jane",
        LastName = "Smith",
        Email = "jane@example.com"
    }
};

var campaign = new EmailCampaign
{
    Subject = "Monthly Newsletter",
    Title = "July 2025 Newsletter",
    Message = @"
        <h1>Monthly Newsletter - July 2025</h1>
        <p>Hello ${FirstName},</p>
        <p>Here are our updates for this month...</p>
    ",
    SenderEmail = "newsletter@yourcompany.com",
    ReplyEmail = "support@yourcompany.com",
    SenderName = "Your Company Newsletter",
    Accounts = emailAccounts,
    CampaignType = "EMAIL",
    AddToList = "noList",
    ContactInput = "accounts",
    FromType = "single",
    Senders = new List<object>()
};

var campaignResponse = await ccai.Email.SendCampaignAsync(
    campaign: campaign,
    options: new EmailOptions
    {
        OnProgress = status => Console.WriteLine($"Progress: {status}")
    }
);

Console.WriteLine($"Email campaign sent with ID: {campaignResponse.Id}");
```

### Email to an existing contact

```csharp
// senderEmail, senderName and replyEmail are optional (the account defaults are used when omitted)
var sent = await ccai.Email.SendToContactAsync(
    contactId: "contact-id-123",
    subject: "Welcome",
    message: "<p>Hello, thanks for joining!</p>",
    senderEmail: "noreply@yourcompany.com",
    senderName: "Your Company",
    replyEmail: "support@yourcompany.com"
);
Console.WriteLine($"Email queued with message ID: {sent.MessageId} ({sent.Status})");

// List the senders available for the account
var senders = await ccai.Email.GetSendersAsync();
foreach (var s in senders)
{
    Console.WriteLine($"{s.SenderName} <{s.SenderEmail}> default={s.IsDefault}");
}
```

### Scheduled Email Campaign

```csharp
// Schedule for tomorrow at 10:00 AM
var tomorrow = DateTime.Now.AddDays(1).Date.AddHours(10);

var scheduledCampaign = new EmailCampaign
{
    Subject = "Upcoming Event Reminder",
    Title = "Event Reminder Campaign",
    Message = @"
        <h1>Reminder: Upcoming Event</h1>
        <p>Hello ${FirstName},</p>
        <p>This is a reminder about our upcoming event tomorrow.</p>
    ",
    SenderEmail = "events@yourcompany.com",
    ReplyEmail = "events@yourcompany.com",
    SenderName = "Your Company Events",
    Accounts = emailAccounts,
    ScheduledTimestamp = tomorrow.ToString("o"), // ISO 8601 format
    ScheduledTimezone = "America/New_York"
};

var scheduledResponse = await ccai.Email.SendCampaignAsync(scheduledCampaign);
Console.WriteLine($"Email campaign scheduled with ID: {scheduledResponse.Id}");
```

### Contact Management

Manage opt-out preferences for contacts.

```csharp
using CCAI.NET;

var ccai = new CCAIClient(new CCAIConfig
{
    ClientId = "YOUR-CLIENT-ID",
    ApiKey = "YOUR-API-KEY"
});

// Opt a contact out of text messages (by phone number)
var result = await ccai.Contact.SetDoNotTextAsync(true, phone: "+15551234567");
Console.WriteLine($"Opted out: {result.Phone}, DoNotText={result.DoNotText}");

// Opt a contact back in
await ccai.Contact.SetDoNotTextAsync(false, phone: "+15551234567");

// Opt out by contactId
await ccai.Contact.SetDoNotTextAsync(true, contactId: "contact-abc-123");
```

### Contact Validator

Validate email addresses and phone numbers.

> Bulk endpoints accept up to 50 contacts per request and are processed server-side in chunks.

```csharp
using CCAI.NET;
using CCAI.NET.ContactValidator;

// Validate a single email
var emailResult = await ccai.ContactValidator.ValidateEmailAsync("user@example.com");
Console.WriteLine(emailResult.Status); // "valid" | "invalid" | "risky"

// Validate multiple emails (up to 50, processed server-side in chunks)
var bulkEmails = await ccai.ContactValidator.ValidateEmailsAsync(new[] {
    "user@example.com",
    "bad@invalid.xyz"
});
Console.WriteLine(bulkEmails.Summary.Total); // 2
Console.WriteLine(bulkEmails.Summary.Valid);  // 1

// Validate a single phone number
var phoneResult = await ccai.ContactValidator.ValidatePhoneAsync("+15551234567", "US");
Console.WriteLine(phoneResult.Status); // "valid" | "invalid" | "landline"

// Validate multiple phone numbers (up to 50, processed server-side in chunks)
var bulkPhones = await ccai.ContactValidator.ValidatePhonesAsync(new[] {
    new PhoneInput { Phone = "+15551234567" },
    new PhoneInput { Phone = "+15559876543", CountryCode = "US" }
});
Console.WriteLine(bulkPhones.Summary.Landline); // 1
```

#### Email validation details

Email validation uses Amazon SES. Nothing is sent to the address. Besides `Status` and `Metadata["safe_to_send"]`, each `EmailValidationResult` has these optional properties (read from `Metadata`, and `null` when the response does not have them):

| Property | Type | Description |
|---|---|---|
| `Verdict` | `string?` | The overall verdict: `"HIGH"`, `"MEDIUM"`, `"LOW"` or `"UNKNOWN"`. A verdict SES does not return is `"UNKNOWN"`. |
| `Checks` | `EmailValidationChecks?` | Six checks, each with its own verdict (see below). |
| `ValidatedAt` | `DateTimeOffset?` | When SES checked the address. `null` when the address was rejected without a check. |
| `Reused` | `bool?` | `true` when the result is a saved check from the last 30 days, instead of a new one. |

`Metadata["error"]` says why an address was rejected or could not be checked, for example `"Invalid email format"`.

| Check | Meaning | Good value |
|---|---|---|
| `HasValidSyntax` | The address follows RFC format rules | `HIGH` |
| `HasValidDnsRecords` | The domain exists and has DNS/MX records to receive mail | `HIGH` |
| `MailboxExists` | The mailbox exists and can receive messages | `HIGH` |
| `IsRoleAddress` | A role address such as `admin@`, `support@` or `info@` | `LOW` |
| `IsDisposable` | A disposable or temporary email provider | `LOW` |
| `IsRandomInput` | The address looks randomly generated | `LOW` |

`Status` follows from the verdicts: `LOW` is `invalid`; `MEDIUM`, an unknown verdict, or a disposable address is `risky`; `HIGH` is `valid`. `safe_to_send` is `true` only for `valid`, and `ai_verdict` repeats `Status`.

```csharp
var result = await ccai.ContactValidator.ValidateEmailAsync("user@example.com");
Console.WriteLine(result.Verdict);              // "HIGH"
Console.WriteLine(result.Checks?.IsDisposable); // "LOW"
Console.WriteLine(result.ValidatedAt);          // 11/13/2026 3:02:11 PM +00:00
Console.WriteLine(result.Reused);               // False
```

The properties are optional: they are missing when the address was not checked, and then `error` in the metadata says why (an address that is obviously wrong is rejected without asking SES, and in a bulk request SES may fail to check one of them). An account without Email Address Validation gets a 403 instead (see Errors below). A saved result is reused for 30 days, so asking again for the same address inside that time is free and does not count toward the quota. Bulk email requests accept up to 10 addresses.

#### Errors

A failed request throws `HttpRequestException`; read the HTTP status from its `StatusCode`:

| Status | When |
|---|---|
| `400` | The request has no body, or more than 10 emails. |
| `403` | Email validation is not enabled for the account. Ask CloudContactAI to turn it on. |
| `429` | The account used its quota of SES checks (10 per minute). Retry after a minute. |
| `502` | SES rejected the check. If your account uses its own AWS keys for email, the IAM user needs the `ses:GetEmailAddressInsights` permission. Single email endpoint only: in a bulk request an address that SES fails to check comes back as `invalid`, with the reason in `Metadata["error"]`. |

```csharp
try
{
    await ccai.ContactValidator.ValidateEmailAsync("user@example.com");
}
catch (HttpRequestException e) when (e.StatusCode == HttpStatusCode.Forbidden)
{
    // Email validation is not enabled for this account
}
```

### Webhook Management

#### CloudContact Webhook Events (New Format)

CloudContact now sends webhook notifications with a consistent structure for all event types:

```csharp
using CCAI.NET;
using CCAI.NET.Webhook;

// Parse CloudContact webhook event
var cloudContactEvent = ccai.Webhook.ParseCloudContactEvent(json);

switch (cloudContactEvent.EventType)
{
    case "message.sent":
        Console.WriteLine($"✅ Message delivered to {cloudContactEvent.Data.To}");
        Console.WriteLine($"   Cost: ${cloudContactEvent.Data.TotalPrice}");
        Console.WriteLine($"   Segments: {cloudContactEvent.Data.Segments}");
        break;
        
    case "message.incoming":
        Console.WriteLine($"📨 Reply from {cloudContactEvent.Data.From}: {cloudContactEvent.Data.Message}");
        break;
        
    case "message.excluded":
        Console.WriteLine($"⚠️ Message excluded: {cloudContactEvent.Data.ExcludedReason}");
        break;
        
    case "message.error.carrier":
        Console.WriteLine($"❌ Carrier error {cloudContactEvent.Data.ErrorCode}: {cloudContactEvent.Data.ErrorMessage}");
        break;
        
    case "message.error.cloudcontact":
        Console.WriteLine($"🚨 System error {cloudContactEvent.Data.ErrorCode}: {cloudContactEvent.Data.ErrorMessage}");
        break;
}
```

#### Supported Event Types

- **`message.sent`** - Message successfully delivered to recipient
- **`message.incoming`** - Reply received from recipient  
- **`message.excluded`** - Message excluded during campaign (duplicates, invalid numbers, etc.)
- **`message.error.carrier`** - Carrier-level delivery failure
- **`message.error.cloudcontact`** - CloudContact system error

#### Webhook Endpoint Example

```csharp
using CCAI.NET;
using CCAI.NET.Webhook;
using DotNetEnv;

// Load environment variables
Env.Load();

var config = new CCAIConfig
{
    ClientId = Environment.GetEnvironmentVariable("CCAI_CLIENT_ID") ?? throw new InvalidOperationException(),
    ApiKey = Environment.GetEnvironmentVariable("CCAI_API_KEY") ?? throw new InvalidOperationException()
};

using var ccai = new CCAIClient(config);

// In your webhook handler (e.g., ASP.NET Core controller):
public void HandleWebhook(string body, string signature)
{
    // Parse the webhook event
    var cloudContactEvent = ccai.Webhook.ParseCloudContactEvent(body);
    
    switch (cloudContactEvent.EventType)
    {
        case "message.sent":
            Console.WriteLine($"✅ Message delivered to {cloudContactEvent.Data.To}");
            break;
        case "message.incoming":
            Console.WriteLine($"📨 Reply from {cloudContactEvent.Data.From}");
            break;
        case "message.excluded":
            Console.WriteLine($"⚠️ Message excluded");
            break;
        // Handle other event types...
    }
}
```

#### Legacy Webhook Format (Backward Compatibility)

The library still supports the original webhook format:

```csharp
using CCAI.NET;
using CCAI.NET.Webhook;
using DotNetEnv;

// Load environment variables
Env.Load();

// Initialize the client
var config = new CCAIConfig
{
    ClientId = Environment.GetEnvironmentVariable("CCAI_CLIENT_ID") ?? throw new InvalidOperationException("CCAI_CLIENT_ID not found"),
    ApiKey = Environment.GetEnvironmentVariable("CCAI_API_KEY") ?? throw new InvalidOperationException("CCAI_API_KEY not found")
};

using var ccai = new CCAIClient(config);

// Register a webhook
var webhookConfig = new WebhookConfig
{
    Url = "https://your-webhook-endpoint.com/webhook",
    Secret = "your-webhook-secret"
};

var registration = await ccai.Webhook.RegisterAsync(webhookConfig);
Console.WriteLine($"Webhook registered with ID: {registration.Id}");

// List all webhooks
var webhooks = await ccai.Webhook.ListAsync();
foreach (var webhook in webhooks)
{
    Console.WriteLine($"Webhook ID: {webhook.Id}, URL: {webhook.Url}");
}

// Update a webhook
var updatedConfig = new WebhookConfig
{
    Url = "https://your-updated-endpoint.com/webhook",
    Secret = "your-updated-secret"
};

var updatedWebhook = await ccai.Webhook.UpdateAsync(registration.Id, updatedConfig);

// Delete a webhook
var deleteResponse = await ccai.Webhook.DeleteAsync(registration.Id);
Console.WriteLine($"Webhook deleted: {deleteResponse.Success}");

// Verify webhook signature (in your webhook handler, e.g. an ASP.NET Core endpoint)
public void HandleLegacyWebhook(string json, string signature)
{
    var webhookSecret = "your-webhook-secret"; // The secret from webhook registration
    var payload = JsonDocument.Parse(json);
    var clientId = config.ClientId;
    var eventHash = payload.RootElement.GetProperty("eventHash").GetString() ?? "";

    if (ccai.Webhook.VerifySignature(signature, clientId, eventHash, webhookSecret))
    {
        // Signature is valid, process the webhook
        var webhookEvent = ccai.Webhook.ParseEvent(json);

        if (webhookEvent is MessageSentEvent sentEvent)
        {
            Console.WriteLine($"Message sent to: {sentEvent.To}");
        }
        else if (webhookEvent is MessageIncomingEvent incomingEvent)
        {
            Console.WriteLine($"Message received from: {incomingEvent.From}");
        }
    }
    else
    {
        Console.WriteLine("Invalid signature");
    }
}
```

### Brand Registration

Register and manage brands for TCR (The Campaign Registry) business verification.

```csharp
using CCAI.NET;
using CCAI.NET.Brands;

var ccai = new CCAIClient(new CCAIConfig
{
    ClientId = "YOUR-CLIENT-ID",
    ApiKey = "YOUR-API-KEY"
});

// Create a brand
var brand = await ccai.Brands.CreateAsync(new BrandRequest
{
    LegalCompanyName = "Collect.org Inc.",
    Dba = "Collect",
    EntityType = "NON_PROFIT",
    TaxId = "123456789",
    TaxIdCountry = "US",
    Country = "US",
    VerticalType = "NON_PROFIT",
    WebsiteUrl = "https://www.collect.org",
    Street = "123 Main Street",
    City = "San Francisco",
    State = "CA",
    PostalCode = "94105",
    ContactFirstName = "Jane",
    ContactLastName = "Doe",
    ContactEmail = "jane@collect.org",
    ContactPhone = "+14155551234"
});
Console.WriteLine($"Brand created with ID: {brand.Id}");

// Get a brand by ID
var fetched = await ccai.Brands.GetAsync(brand.Id);
Console.WriteLine($"Website match score: {fetched.WebsiteMatchScore?.ToString() ?? "pending"}");

// List all brands for the account
var brands = await ccai.Brands.ListAsync();
Console.WriteLine($"Found {brands.Length} brand(s)");

// Update a brand (partial update)
var updated = await ccai.Brands.UpdateAsync(brand.Id, new BrandRequest
{
    Street = "456 Oak Avenue",
    City = "Los Angeles"
});

// Delete a brand
await ccai.Brands.DeleteAsync(brand.Id);
```

#### Entity Types

`PRIVATE_PROFIT`, `PUBLIC_PROFIT`, `NON_PROFIT`, `GOVERNMENT`, `SOLE_PROPRIETOR`

> Note: `PUBLIC_PROFIT` entities require `StockSymbol` and `StockExchange` fields.

#### Vertical Types

`AUTOMOTIVE`, `AGRICULTURE`, `BANKING`, `COMMUNICATION`, `CONSTRUCTION`, `EDUCATION`, `ENERGY`, `ENTERTAINMENT`, `GOVERNMENT`, `HEALTHCARE`, `HOSPITALITY`, `INSURANCE`, `LEGAL`, `MANUFACTURING`, `NON_PROFIT`, `PROFESSIONAL`, `REAL_ESTATE`, `RETAIL`, `TECHNOLOGY`, `TRANSPORTATION`

### Campaign Registration

Register and manage campaigns for TCR (The Campaign Registry) carrier vetting. Each campaign must be linked to a verified brand.

```csharp
using CCAI.NET;
using CCAI.NET.Campaigns;

var ccai = new CCAIClient(new CCAIConfig
{
    ClientId = "YOUR-CLIENT-ID",
    ApiKey = "YOUR-API-KEY"
});

// Create a campaign
var campaign = await ccai.Campaigns.CreateAsync(new CampaignRequest
{
    BrandId = 1,
    UseCase = "MIXED",
    SubUseCases = new List<string> { "CUSTOMER_CARE", "TWO_FACTOR_AUTHENTICATION", "ACCOUNT_NOTIFICATION" },
    Description = "Security codes and support messaging.",
    MessageFlow = "Users opt-in via signup form at https://example.com/signup",
    TermsLink = "https://example.com/terms",
    PrivacyLink = "https://example.com/privacy",
    HasEmbeddedLinks = true,
    HasEmbeddedPhone = false,
    IsAgeGated = false,
    IsDirectLending = false,
    OptInKeywords = new List<string> { "START" },
    OptInMessage = "Welcome! Reply STOP to cancel.",
    OptInProofUrl = "https://example.com/opt-in-proof.png",
    HelpKeywords = new List<string> { "HELP" },
    HelpMessage = "For HELP email support@example.com.",
    OptOutKeywords = new List<string> { "STOP" },
    OptOutMessage = "STOP received. You are unsubscribed.",
    SampleMessages = new List<string>
    {
        "Your code is 554321. Reply STOP to cancel.",
        "Your ticket has been updated. Reply HELP for info."
    }
});
Console.WriteLine($"Campaign created with ID: {campaign.Id}");

// Get a campaign by ID
var fetched = await ccai.Campaigns.GetAsync(campaign.Id);

// List all campaigns for the account
var campaigns = await ccai.Campaigns.ListAsync();
Console.WriteLine($"Found {campaigns.Length} campaign(s)");

// Update a campaign (partial update)
var updated = await ccai.Campaigns.UpdateAsync(campaign.Id, new CampaignRequest
{
    Description = "Updated description."
});

// Delete a campaign
await ccai.Campaigns.DeleteAsync(campaign.Id);
```

#### Use Cases

`TWO_FACTOR_AUTHENTICATION`, `ACCOUNT_NOTIFICATION`, `CUSTOMER_CARE`, `DELIVERY_NOTIFICATION`, `FRAUD_ALERT`, `HIGHER_EDUCATION`, `LOW_VOLUME_MIXED`, `MARKETING`, `MIXED`, `POLLING_VOTING`, `PUBLIC_SERVICE_ANNOUNCEMENT`, `SECURITY_ALERT`

> Note: `MIXED` and `LOW_VOLUME_MIXED` campaigns require 2–3 `SubUseCases`.

> `TermsLink` and `PrivacyLink` are optional fields on `CampaignRequest`/`CampaignResponse`.

#### Sub-Use Cases

`TWO_FACTOR_AUTHENTICATION`, `ACCOUNT_NOTIFICATION`, `CUSTOMER_CARE`, `DELIVERY_NOTIFICATION`, `FRAUD_ALERT`, `MARKETING`, `POLLING_VOTING`

### Step-by-Step MMS Workflow

```csharp
// Step 1: Get a signed URL for uploading
var uploadResponse = await ccai.MMS.GetSignedUploadUrlAsync(
    fileName: "image.jpg",
    fileType: "image/jpeg"
);

var signedUrl = uploadResponse.SignedS3Url;
var fileKey = uploadResponse.FileKey;

// Step 2: Upload the image to the signed URL
var uploadSuccess = await ccai.MMS.UploadImageToSignedUrlAsync(
    signedUrl: signedUrl,
    filePath: "path/to/your/image.jpg",
    contentType: "image/jpeg"
);

if (uploadSuccess)
{
    // Step 3: Send the MMS with the uploaded image
    var response = await ccai.MMS.SendAsync(
        pictureFileKey: fileKey,
        accounts: accounts,
        message: "Hello ${FirstName}, check out this image!",
        title: "MMS Campaign Example"
    );
    
    Console.WriteLine($"MMS sent! Campaign ID: {response.CampaignId}");
}
```

### With Progress Tracking

```csharp
// Create options with progress tracking
var options = new SMSOptions
{
    Timeout = 60,
    OnProgress = status => Console.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - {status}")
};

// Send SMS with progress tracking
var response = await ccai.SMS.SendAsync(
    accounts: accounts,
    message: message,
    title: title,
    options: options
);
```

### Synchronous API

```csharp
// Send a single SMS synchronously
var response = ccai.SMS.SendSingle(
    firstName: "John",
    lastName: "Doe",
    phone: "+15551234567",
    message: "Hello ${FirstName}, this is a test message!",
    title: "Test Campaign"
);

// Send a single MMS synchronously
var mmsResponse = ccai.MMS.SendSingle(
    pictureFileKey: "your-client-id/campaign/image.jpg",
    firstName: "John",
    lastName: "Doe",
    phone: "+15551234567",
    message: "Hello ${FirstName}, check out this image!",
    title: "MMS Campaign"
);

// Send a single email synchronously
var emailResponse = ccai.Email.SendSingle(
    firstName: "John",
    lastName: "Doe",
    email: "john@example.com",
    subject: "Welcome to Our Service",
    message: "<p>Hello ${FirstName},</p><p>Thank you for signing up!</p>",
    senderEmail: "noreply@yourcompany.com",
    replyEmail: "support@yourcompany.com",
    senderName: "Your Company",
    title: "Welcome Email"
);
```

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## Testing Webhook Installation

If you're testing the webhook installation, it's best to git clone the repository so you can get access to the examples/webhook-server project [here](https://github.com/CloudContactAI/CCAI.NET/tree/main/examples/webhook-server)

### Step 1: Install Ngrok

```bash
brew install ngrok
```

### Step 2: Verify Ngrok

```bash
ngrok version
```

### Step 3: Start the standalone webhook server

Open a new terminal window and run:

```bash
cd /Users/../CCAI.NET/examples/webhook-server
dotnet run
```

This will start a webhook server on `http://localhost:3000`

### Step 4: In another terminal, start ngrok

Open another terminal window and run:

```bash
ngrok http 3000
```

This will create a public tunnel to your local webhook server.

If you have not signed up for ngrok, you will need to:

**ERROR:** Sign up for an account: https://dashboard.ngrok.com/signup  
**ERROR:** Install your authtoken: https://dashboard.ngrok.com/get-started/your-authtoken

### Step 5: Get your ngrok URL

ngrok will display something like:
```
Forwarding    https://abc123.ngrok.io -> http://localhost:3000
```

Copy that `https://abc123.ngrok.io` URL - this is your public webhook URL.

Example: `https://81dbae920588.ngrok-free.app`

### Step 6: Configure CCAI with your Ngrok URL

1. Log in to your CCAI account 
2. Navigate to the Settings\Integration tab
3. Specify your ngrok url + '/webhook'

### Step 7: Send a test SMS to trigger webhook

```bash
cd /Users/../CCAI.NET/examples
dotnet run
```

### Step 8: The Web server should receive the delivery notification

Press Ctrl+C to stop the server

```
Press Ctrl+C to stop the server

```
🔔 Received webhook event at root path!
⏰ Time: 2025-09-03 00:51:19 UTC
📋 Headers:
  Accept: application/json, application/*+json
  Host: 13c29ec4a161.ngrok-free.app
  User-Agent: Java/14-ea
  Accept-Encoding: gzip
  Content-Type: application/json
  Content-Length: 304
  X-Forwarded-For: 159.65.99.19
  X-Forwarded-Host: 13c29ec4a161.ngrok-free.app
  X-Forwarded-Proto: https
📄 Raw Body:
{"eventType":"message.sent","data":{"id":142065,"MessageStatus":"SENT","To":"+14155551212","Message":"Hello John Doe, this is a test message!","CustomData":"","ClientExternalId":"a43c42c6-b0c1-45c5-b2fb-290ee7e6f113","CampaignId":141293,"CampaignTitle":"Default Campaign","Segments":1,"TotalPrice":0.03}}

🎯 Parsed CloudContact Event:
   Event Type: message.sent
   Message Status: SENT
   To: +14155551212
   Message: Hello John Doe, this is a test message!
   ✅ Message delivered successfully!
   💰 Cost: $0.0300
   📊 Segments: 1
   📢 Campaign: Default Campaign (ID: 141293)
   🆔 External ID: a43c42c6-b0c1-45c5-b2fb-290ee7e6f113application/json;+charset=utf-8 137.6141ms
```

### Step 9: From your phone, respond to the message

On your mobile phone, respond to the message that was sent to you by CCAI

### Step 10: Web Server should receive the response notification

```
Received webhook event at /webhook path!
Headers:
  Accept: text/plain, application/json, application/*+json, */*
  Host: 81dbae920588.ngrok-free.app
  User-Agent: Java/14-ea
  Accept-Encoding: gzip
  Content-Type: application/json
  Content-Length: 204
  X-Forwarded-For: 157.245.236.180
  X-Forwarded-Host: 81dbae920588.ngrok-free.app
  X-Forwarded-Proto: https
Body:
{"campaign":{"id":141293,"title":"Default Campaign","message":"","senderPhone":null,"createdAt":"2025-08-13T21:20:50.212623Z","runAt":"null"},"from":"+1XXXYYYZZZZ","to":"+14158735045","message":"Rockin "}
info: Microsoft.AspNetCore.Http.Result.OkObjectResult[1]
      Setting HTTP status code 200.
info: Microsoft.AspNetCore.Http.Result.OkObjectResult[3]
      Writing value of type 'String' as Json.
info: Microsoft.AspNetCore.Routing.EndpointMiddleware[1]
      Executed endpoint 'HTTP: POST /webhook'
info: Microsoft.AspNetCore.Hosting.Diagnostics[2]
      Request finished HTTP/1.1 POST http://81dbae920588.ngrok-free.app/webhook - 200 - application/json;+charset=utf-8 3.7664ms
```

This demonstrates a complete webhook testing workflow where:
1. Outbound SMS messages trigger delivery notifications
2. Inbound SMS responses trigger message received notifications
3. All webhook events are captured and logged by your local webhook server
