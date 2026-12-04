
using PayFlow.Application.DTOs;
using PayFlow.Application.Interfaces;
using PayFlow.Domain.Entities;

namespace PayFlow.Application.Services;

public class PaymentService : IPaymentService
{
    private readonly IPaymentRepository _repository;

    public PaymentService(IPaymentRepository repository)
    {
        _repository = repository;
    }

    public async Task<PaymentResponse> CreateAsync(
        CreatePaymentRequest request,
        CancellationToken cancellationToken = default)
    {
        var payment = new Payment
        {
            Amount = request.Amount,
            Currency = request.Currency,
            Method = request.Method,
            Reference = request.Reference
        };

        await _repository.AddAsync(payment, cancellationToken);

        return MapToResponse(payment);
    }

    public async Task<IEnumerable<PaymentResponse>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var payments = await _repository.GetAllAsync(cancellationToken);

        return payments.Select(MapToResponse);
    }

    public async Task<PaymentResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var payment = await _repository.GetByIdAsync(id, cancellationToken);

        return payment is null ? null : MapToResponse(payment);
    }

    private static PaymentResponse MapToResponse(Payment payment)
    {
        return new PaymentResponse
        {
            Id = payment.Id,
            Amount = payment.Amount,
            Currency = payment.Currency,
            Method = payment.Method,
            Reference = payment.Reference,
            Status = payment.Status.ToString(),
            GatewayPaymentId = payment.GatewayPaymentId,
            CreatedAt = payment.CreatedAt
        };
    }
}
