using Pizza.PaymentAPI.Models;

namespace Pizza.PaymentAPI.Services.Interfaces;

public interface IPaymentService
{
    Task<Payment> ProcessAsync(Payment payment, CancellationToken cancellationToken = default);
}