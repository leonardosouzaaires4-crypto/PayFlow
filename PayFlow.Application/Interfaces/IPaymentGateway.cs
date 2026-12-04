
using PayFlow.Application.DTOs;

namespace PayFlow.Application.Interfaces;

public interface IPaymentGateway
{
    Task<GatewayPaymentResult> CreatePaymentAsync(
        GatewayPaymentRequest request,
        CancellationToken cancellationToken = default);

    Task<GatewayPaymentResult> UpdatePaymentStatusAsync(
        string gatewayPaymentId,
        string action,
        CancellationToken cancellationToken = default);
}
