
using Microsoft.AspNetCore.Mvc;
using PayFlow.Application.DTOs;
using PayFlow.Application.Interfaces;
using PayFlow.Domain.Enums;

[ApiController]
[Route("api/[controller]")]
public class PaymentsController : ControllerBase
{
    private readonly IPaymentService _paymentService;

    public PaymentsController(IPaymentService paymentService)
    {
        _paymentService = paymentService;
    }


    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<PaymentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetPayments(
        [FromQuery] string? status,
        [FromQuery] string? reference,
        CancellationToken cancellationToken)
    {
        PaymentStatus? parsedStatus = null;

        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<PaymentStatus>(
                    status,
                    ignoreCase: true,
                    out var result)
                || !Enum.IsDefined(result))
            {
                return BadRequest(new
                {
                    message = "Status inválido.",
                    allowedValues = Enum.GetNames<PaymentStatus>()
                });
            }

            parsedStatus = result;
        }

        var payments = await _paymentService.GetAllAsync(
            parsedStatus,
            reference?.Trim(),
            cancellationToken
        );

        return Ok(payments);
    }


    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPayment(
        Guid id,
        CancellationToken cancellationToken)
    {
        var payment = await _paymentService.GetByIdAsync(id, cancellationToken);

        if (payment is null)
            return NotFound(new { message = "Pagamento não encontrado." });

        return Ok(payment);
    }

    [HttpPost]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreatePayment(
        [FromBody] CreatePaymentRequest request,
        CancellationToken cancellationToken)
    {
        var payment = await _paymentService.CreateAsync(
            request, cancellationToken);

        return CreatedAtAction(
            nameof(GetPayment),
            new { id = payment.Id },
            payment);
    }


    [HttpPost("{id:guid}/approve")]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<IActionResult> ApprovePayment(
        Guid id,
        CancellationToken cancellationToken)
    {
        return UpdatePaymentStatus(id, "approve", cancellationToken);
    }

    [HttpPost("{id:guid}/decline")]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<IActionResult> DeclinePayment(
        Guid id,
        CancellationToken cancellationToken)
    {
        return UpdatePaymentStatus(id, "decline", cancellationToken);
    }

    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<IActionResult> CancelPayment(
        Guid id,
        CancellationToken cancellationToken)
    {
        return UpdatePaymentStatus(id, "cancel", cancellationToken);
    }

    [HttpPost("{id:guid}/refund")]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<IActionResult> RefundPayment(
        Guid id,
        CancellationToken cancellationToken)
    {
        return UpdatePaymentStatus(id, "refund", cancellationToken);
    }

    private async Task<IActionResult> UpdatePaymentStatus(
        Guid id,
        string action,
        CancellationToken cancellationToken)
    {
        var payment = await _paymentService.UpdateStatusAsync(
            id,
            action,
            cancellationToken
        );

        if (payment is null)
        {
            return NotFound(new
            {
                message = "Pagamento não encontrado."
            });
        }

        return Ok(payment);
    }

}
