using System.Text.Json;
using BillSplitService.Application.Features.Webhooks.ProcessPayOsPaymentWebhook;
using BillSplitService.Application.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BillSplitService.Api.Controllers;

[ApiController]
[Route("api/integrations/payos")]
[AllowAnonymous]
public sealed class PayOsWebhookController(
    ProcessPayOsPaymentWebhookHandler webhookHandler) : ControllerBase
{
    [HttpPost("webhook")]
    public async Task<IActionResult> HandlePaymentWebhook(
        CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body);
        string rawBody = await reader.ReadToEndAsync(cancellationToken);

        string signature = string.Empty;
        if (Request.Headers.TryGetValue("x-payos-signature", out var sigHeader))
        {
            signature = sigHeader.ToString();
        }
        else
        {
            try
            {
                using JsonDocument doc = JsonDocument.Parse(rawBody);
                if (doc.RootElement.TryGetProperty("signature", out JsonElement sigElem))
                {
                    signature = sigElem.GetString() ?? string.Empty;
                }
            }
            catch
            {
                // Signature fallback
            }
        }

        Result<bool> result = await webhookHandler.HandleAsync(rawBody, signature, cancellationToken);
        if (!result.IsSuccess)
        {
            return BadRequest(new { success = false, message = result.ErrorMessage });
        }

        return Ok(new { error = 0, message = "Success", data = new { } });
    }
}
