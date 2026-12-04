
using PayFlow.Application.DTOs;

namespace PayFlow.Application.Interfaces;

public interface IPaymentService
{
    Task<PaymentResponse> CreateAsync(
        CreatePaymentRequest request,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<PaymentResponse>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<PaymentResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
