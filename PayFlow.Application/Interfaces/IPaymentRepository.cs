
using PayFlow.Domain.Entities;
using PayFlow.Domain.Enums;

namespace PayFlow.Application.Interfaces;

public interface IPaymentRepository
{
    Task AddAsync(
        Payment payment,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        Payment payment,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<Payment>> GetAllAsync(
        PaymentStatus? status = null,
        string? reference = null,
        CancellationToken cancellationToken = default);

    Task<Payment?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<Payment?> GetByIdempotencyKeyAsync(
    string idempotencyKey,
    CancellationToken cancellationToken = default);
}
