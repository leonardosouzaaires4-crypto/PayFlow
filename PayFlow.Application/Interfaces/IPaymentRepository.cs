
using PayFlow.Domain.Entities;

namespace PayFlow.Application.Interfaces;

public interface IPaymentRepository
{
    Task AddAsync(
        Payment payment,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<Payment>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<Payment?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
