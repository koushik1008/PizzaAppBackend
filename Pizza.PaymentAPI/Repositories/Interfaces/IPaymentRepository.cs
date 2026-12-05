using Pizza.PaymentAPI.Models;

namespace Pizza.PaymentAPI.Repositories.Interfaces;

public interface IPaymentRepository
{
    Task<Payment> AddAsync(Payment payment, CancellationToken cancellationToken = default);
}