
using System.ComponentModel.DataAnnotations;

namespace PayFlow.Application.DTOs;

public class CreatePaymentRequest
{
    [Required(ErrorMessage = "O valor do pagamento é obrigatório.")]
    [Range(0.01, 100000, ErrorMessage = "O valor deve estar entre R$ 0,01 e R$ 100.000,00.")]
    public decimal Amount { get; set; }

    [Required(ErrorMessage = "A moeda é obrigatória.")]
    [RegularExpression("^BRL$", ErrorMessage = "A moeda aceita é BRL.")]
    public string Currency { get; set; } = "BRL";

    [Required(ErrorMessage = "O método de pagamento é obrigatório.")]
    [RegularExpression("^(pix|card)$", ErrorMessage = "Método deve ser pix ou card.")]
    public string Method { get; set; } = "pix";

    [Required(ErrorMessage = "A referência do pedido é obrigatória.")]
    [StringLength(100, MinimumLength = 1,
        ErrorMessage = "A referência deve ter até 100 caracteres.")]
    public string Reference { get; set; } = string.Empty;
}
