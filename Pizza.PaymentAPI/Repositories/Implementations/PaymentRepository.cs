using Pizza.PaymentAPI.Data;
using Pizza.PaymentAPI.Models;
using Pizza.PaymentAPI.Repositories.Interfaces;

namespace Pizza.PaymentAPI.Repositories.Implementations;

public sealed class PaymentRepository(PaymentDbContext context) : IPaymentRepository
{
    public async Task<Payment> AddAsync(Payment payment, CancellationToken cancellationToken = default)
    {
        context.Payments.Add(payment);
        await context.SaveChangesAsync(cancellationToken);

        // RefNo is a computed column, so reload to guarantee the generated value is available.
        await context.Entry(payment).ReloadAsync(cancellationToken);
        return payment;
    }
}