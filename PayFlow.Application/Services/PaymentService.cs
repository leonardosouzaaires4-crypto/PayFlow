
using PayFlow.Application.DTOs;
using PayFlow.Application.Interfaces;
using PayFlow.Domain.Entities;
using PayFlow.Domain.Enums;
using PayFlow.Application.Exceptions;

namespace PayFlow.Application.Services;

public class PaymentService : IPaymentService
{
    private readonly IPaymentRepository _repository;
    private readonly IPaymentGateway _gateway;

    public PaymentService(
        IPaymentRepository repository,
        IPaymentGateway gateway)
    {
        _repository = repository;
        _gateway = gateway;
    }


    public async Task<PaymentResponse?> UpdateStatusAsync(
        Guid id,
        string action,
        CancellationToken cancellationToken = default)
    {
        var payment = await _repository.GetByIdAsync(
            id,
            cancellationToken
        );

        if (payment is null)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(payment.GatewayPaymentId))
        {
            throw new PaymentStatusConflictException(
                "Este pagamento não possui identificador no gateway."
            );
        }

        action = action.Trim().ToLowerInvariant();

        var expectedStatus = action switch
        {
            "approve" => PaymentStatus.Approved,
            "decline" => PaymentStatus.Declined,
            "cancel" => PaymentStatus.Cancelled,
            "refund" => PaymentStatus.Refunded,

            _ => throw new ArgumentException(
                "Ação de pagamento inválida."
            )
        };

        var allowedTransition = (payment.Status, expectedStatus) switch
        {
            (PaymentStatus.Pending, PaymentStatus.Approved) => true,
            (PaymentStatus.Pending, PaymentStatus.Declined) => true,
            (PaymentStatus.Pending, PaymentStatus.Cancelled) => true,
            (PaymentStatus.Approved, PaymentStatus.Refunded) => true,
            _ => false
        };

        if (!allowedTransition)
        {
            throw new PaymentStatusConflictException(
                $"Não é permitido alterar o pagamento de {payment.Status} para {expectedStatus}."
            );
        }

        var gatewayResult = await _gateway.UpdatePaymentStatusAsync(
            payment.GatewayPaymentId,
            action,
            cancellationToken
        );

        var returnedStatus = MapGatewayStatus(gatewayResult.Status);

        if (gatewayResult.Id != payment.GatewayPaymentId ||
            returnedStatus != expectedStatus)
        {
            throw new PaymentGatewayException(
                "A resposta do gateway não corresponde à atualização solicitada.",
                outcomeUnknown: true
            );
        }

        payment.Status = returnedStatus;
        payment.UpdatedAt = DateTimeOffset.UtcNow;

        await _repository.UpdateAsync(
            payment,
            cancellationToken
        );

        return MapToResponse(payment);
    }

    public async Task<PaymentResponse> CreateAsync(
        CreatePaymentRequest request,
        CancellationToken cancellationToken = default)
    {
        // 1. Cria o pagamento com status inicial Pending.
        var payment = new Payment
        {
            Amount = request.Amount,
            Currency = request.Currency,
            Method = request.Method,
            Reference = request.Reference,
            Status = PaymentStatus.Pending
        };

        // 2. Persiste a tentativa antes de chamar o gateway.
        await _repository.AddAsync(payment, cancellationToken);

        try
        {
            // 3. Prepara os dados para o gateway.
            var gatewayRequest = new GatewayPaymentRequest
            {
                Amount = payment.Amount,
                Currency = payment.Currency,
                Method = payment.Method,
                Reference = payment.Reference
            };

            // 4. Solicita a criação do pagamento externo.
            var gatewayResult = await _gateway.CreatePaymentAsync(
                gatewayRequest,
                cancellationToken
            );

            // 5. Verifica se o gateway retornou um identificador.
            if (string.IsNullOrWhiteSpace(gatewayResult.Id))
            {
                throw new InvalidOperationException(
                    "O gateway não retornou o identificador do pagamento."
                );
            }

            // 6. Atualiza os dados com a resposta do gateway.
            payment.GatewayPaymentId = gatewayResult.Id;
            payment.Status = MapGatewayStatus(gatewayResult.Status);
            payment.UpdatedAt = DateTimeOffset.UtcNow;

            // 7. Persiste as alterações no SQLite.
            await _repository.UpdateAsync(payment, cancellationToken);

            return MapToResponse(payment);
        }
        catch (PaymentGatewayException ex)
        {
            payment.Status = ex.OutcomeUnknown
                ? PaymentStatus.Pending
                : PaymentStatus.Failed;

            payment.UpdatedAt = DateTimeOffset.UtcNow;

            await _repository.UpdateAsync(
                payment,
                CancellationToken.None
            );

            throw;
        }
    }

    public async Task<IEnumerable<PaymentResponse>> GetAllAsync(
        PaymentStatus? status = null,
        string? reference = null,
        CancellationToken cancellationToken = default)
    {
        var payments = await _repository.GetAllAsync(
            status,
            reference,
            cancellationToken
        );

        return payments.Select(MapToResponse);
    }

    public async Task<PaymentResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var payment = await _repository.GetByIdAsync(
            id,
            cancellationToken
        );

        return payment is null ? null : MapToResponse(payment);
    }

    private static PaymentStatus MapGatewayStatus(string status)
    {
        return status.Trim().ToLowerInvariant() switch
        {
            "pending" => PaymentStatus.Pending,
            "approved" => PaymentStatus.Approved,
            "declined" => PaymentStatus.Declined,
            "failed" => PaymentStatus.Failed,
            "cancelled" => PaymentStatus.Cancelled,
            "refunded" => PaymentStatus.Refunded,

            _ => throw new InvalidOperationException(
                $"Status desconhecido retornado pelo gateway: {status}"
            )
        };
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
