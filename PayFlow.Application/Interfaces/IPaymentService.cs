
using PayFlow.Application.DTOs;
using PayFlow.Domain.Enums;

namespace PayFlow.Application.Interfaces;

public interface IPaymentService
{
    Task<PaymentResponse> CreateAsync(
    CreatePaymentRequest request,
    string idempotencyKey,
    CancellationToken cancellationToken = default);

    Task<IEnumerable<PaymentResponse>> GetAllAsync(
        PaymentStatus? status = null,
        string? reference = null,
        CancellationToken cancellationToken = default);

    Task<PaymentResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<PaymentResponse?> UpdateStatusAsync(
        Guid id,
        string action,
        CancellationToken cancellationToken = default);
}
