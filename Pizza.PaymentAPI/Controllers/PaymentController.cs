using Microsoft.AspNetCore.Mvc;
using Pizza.PaymentAPI.Models;
using Pizza.PaymentAPI.Services.Interfaces;
using System.Text.Json.Serialization;

namespace Pizza.PaymentAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class PaymentController(IPaymentService service) : ControllerBase
{
    [HttpPost]
    // POST https://localhost:<payment-port>/api/Payment
    // Authorization: service-to-service request from OrderAPI.
    // Payload: { "orderId": 1, "amount": 24.99, "mode": "Card" }
    public async Task<ActionResult<PaymentResponse>> Create(
        PaymentRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || request.OrderId <= 0 || request.Amount <= 0 || request.Mode is null)
        {
            return BadRequest(new PaymentResponse(false, null, "OrderId, Amount, and Mode are required."));
        }

        var payment = new Payment
        {
            OrderId = request.OrderId,
            Amount = request.Amount,
            Mode = request.Mode.ToString()
        };
        try
        {
            var savedPayment = await service.ProcessAsync(payment, cancellationToken);
            return Ok(new PaymentResponse(true, savedPayment.RefNo, null));
        }
        catch (Exception exception)
        {
            HttpContext.RequestServices.GetRequiredService<ILogger<PaymentController>>()
                .LogError(exception, "Payment processing failed for order {OrderId}.", request.OrderId);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new PaymentResponse(false, null, "Payment could not be processed."));
        }
    }
}

public sealed record PaymentRequest(int OrderId, decimal Amount, PaymentMode? Mode);
public sealed record PaymentResponse(bool Success, string? RefNo, string? Error);

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PaymentMode
{
    Card,
    Cash,
    Upi
}
