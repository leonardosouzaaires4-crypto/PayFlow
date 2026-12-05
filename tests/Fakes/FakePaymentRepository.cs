
using PayFlow.Application.DTOs;
using PayFlow.Application.Exceptions;
using PayFlow.Application.Interfaces;

namespace tests.Fakes;

public class FakePaymentGateway : IPaymentGateway
{
    public int CreateCalls { get; private set; }

    public int UpdateStatusCalls { get; private set; }

    public GatewayPaymentResult CreateResult { get; set; } = new()
    {
        Id = "gateway_test_123",
        Status = "pending"
    };

    public GatewayPaymentResult UpdateResult { get; set; } = new()
    {
        Id = "gateway_test_123",
        Status = "approved"
    };

    public PaymentGatewayException? CreateException { get; set; }

    public Task<GatewayPaymentResult> CreatePaymentAsync(
        GatewayPaymentRequest request,
        CancellationToken cancellationToken = default)
    {
        CreateCalls++;

        if (CreateException is not null)
        {
            throw CreateException;
        }

        return Task.FromResult(CreateResult);
    }

    public Task<GatewayPaymentResult> UpdatePaymentStatusAsync(
        string gatewayPaymentId,
        string action,
        CancellationToken cancellationToken = default)
    {
        UpdateStatusCalls++;

        return Task.FromResult(UpdateResult);
    }
}
