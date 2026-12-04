
namespace PayFlow.Application.DTOs;

public class GatewayPaymentRequest
{
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "BRL";
    public string Method { get; set; } = "pix";
    public string Reference { get; set; } = string.Empty;
}
