
using System.Text.Json.Serialization;

namespace PayFlow.Application.DTOs;

public class GatewayPaymentResult
{
    public string Id { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public string Environment { get; set; } = string.Empty;

    public bool Simulated { get; set; }

    [JsonPropertyName("pix_code")]
    public string? PixCode { get; set; }
}
