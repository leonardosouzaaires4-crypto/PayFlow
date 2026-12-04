
using Microsoft.AspNetCore.Mvc;
using PayFlow.Application.DTOs;
using PayFlow.Application.Interfaces;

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
    public async Task<IActionResult> GetPayments(
        CancellationToken cancellationToken)
    {
        var payments = await _paymentService.GetAllAsync(cancellationToken);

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
}
