using Pizza.PaymentAPI.Models;
using Pizza.PaymentAPI.Repositories.Interfaces;
using Pizza.PaymentAPI.Services.Interfaces;

namespace Pizza.PaymentAPI.Services.Implementations;

public sealed class PaymentService(IPaymentRepository repository) : IPaymentService
{
    public Task<Payment> ProcessAsync(Payment payment, CancellationToken cancellationToken = default)
    {
        payment.PaymentId = 0;
        payment.PaymentDate = null;
        payment.RefNo = null;
        return repository.AddAsync(payment, cancellationToken);
    }
}