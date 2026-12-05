using System.ComponentModel.DataAnnotations;

/// <summary>
/// Representa os dados necessários para criar um pagamento.
/// </summary>
/// 
namespace PayFlow.Application.DTOs;

public class CreatePaymentRequest
{
    /// <summary>
    /// Valor da transação em reais.
    /// </summary>
    /// <example>25.90</example>
    [Required(ErrorMessage = "O valor do pagamento é obrigatório.")]
    [Range(0.01, 100000, ErrorMessage = "O valor deve estar entre R$ 0,01 e R$ 100.000,00.")]
    public decimal Amount { get; set; }

    /// <summary>
    /// Código da moeda utilizada na transação.
    /// </summary>
    /// <example>BRL</example>
    [Required(ErrorMessage = "A moeda é obrigatória.")]
    [RegularExpression("^BRL$", ErrorMessage = "A moeda aceita é BRL.")]
    public string Currency { get; set; } = "BRL";

    /// <summary>
    /// Método de pagamento. Valores aceitos: pix ou card.
    /// </summary>
    /// <example>pix</example>
    [Required(ErrorMessage = "O método de pagamento é obrigatório.")]
    [RegularExpression("^(pix|card)$", ErrorMessage = "Método deve ser pix ou card.")]
    public string Method { get; set; } = "pix";

    /// <summary>
    /// Referência do pedido associado ao pagamento.
    /// </summary>
    /// <example>PEDIDO-001</example>
    [Required(ErrorMessage = "A referência do pedido é obrigatória.")]
    [StringLength(100, MinimumLength = 1,
        ErrorMessage = "A referência deve ter até 100 caracteres.")]
    public string Reference { get; set; } = string.Empty;
}