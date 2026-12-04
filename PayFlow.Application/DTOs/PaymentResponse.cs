
namespace PayFlow.Application.DTOs;

public class PaymentResponse
{
    public Guid Id { get; set; }

    public decimal Amount { get; set; }

    public string Currency { get; set; } = "BRL";

    public string Method { get; set; } = string.Empty;

    public string Reference { get; set; } = string.Empty;

    public string Status { get; set; } = "Pending";

    public string? GatewayPaymentId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
