
using PayFlow.Application.Interfaces;
using PayFlow.Domain.Entities;
using PayFlow.Domain.Enums;

namespace tests.Fakes;

public class FakePaymentRepository : IPaymentRepository
{
    private readonly List<Payment> _payments = [];

    public Task AddAsync(
        Payment payment,
        CancellationToken cancellationToken = default)
    {
        _payments.Add(payment);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(
        Payment payment,
        CancellationToken cancellationToken = default)
    {
        var existing = _payments.FirstOrDefault(
            p => p.Id == payment.Id
        );

        if (existing is not null)
        {
            _payments.Remove(existing);
        }

        _payments.Add(payment);

        return Task.CompletedTask;
    }

    public Task<IEnumerable<Payment>> GetAllAsync(
        PaymentStatus? status = null,
        string? reference = null,
        CancellationToken cancellationToken = default)
    {
        IEnumerable<Payment> query = _payments;

        if (status.HasValue)
        {
            query = query.Where(p => p.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(reference))
        {
            query = query.Where(
                p => p.Reference.Contains(reference)
            );
        }

        return Task.FromResult<IEnumerable<Payment>>(
            query.OrderByDescending(p => p.CreatedAt)
        );
    }

    public Task<Payment?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var payment = _payments.FirstOrDefault(
            p => p.Id == id
        );

        return Task.FromResult(payment);
    }

    public Task<Payment?> GetByIdempotencyKeyAsync(
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        var payment = _payments.FirstOrDefault(
            p => p.IdempotencyKey == idempotencyKey
        );

        return Task.FromResult(payment);
    }

    public void Seed(Payment payment)
    {
        _payments.Add(payment);
    }

    public IReadOnlyCollection<Payment> Payments =>
        _payments.AsReadOnly();
}
