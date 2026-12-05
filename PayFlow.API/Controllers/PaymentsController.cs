
using Microsoft.AspNetCore.Mvc;
using PayFlow.Application.DTOs;
using PayFlow.Application.Interfaces;
using PayFlow.Domain.Enums;

/// <summary>
/// Gerencia as operações de pagamento da API PayFlow.
/// </summary>
/// <remarks>
/// Disponibiliza operações para criação, consulta, filtragem e atualização
/// de pagamentos, utilizando o gateway Juntos Se Faz em ambiente Sandbox.
/// </remarks>
[ApiController]
[Route("api/[controller]")]
public class PaymentsController : ControllerBase
{
    private readonly IPaymentService _paymentService;

    public PaymentsController(IPaymentService paymentService)
    {
        _paymentService = paymentService;
    }

    /// <summary>
    /// Lista os pagamentos cadastrados.
    /// </summary>
    /// <remarks>
    /// Permite consultar todos os pagamentos ou aplicar filtros por status
    /// e referência do pedido.
    ///
    /// Exemplos:
    /// - GET /api/payments
    /// - GET /api/payments?status=Pending
    /// - GET /api/payments?reference=PEDIDO-001
    /// - GET /api/payments?status=Approved&amp;reference=PEDIDO-001
    ///
    /// Status aceitos: Pending, Approved, Declined, Failed,
    /// Cancelled e Refunded.
    /// </remarks>
    /// <param name="status">Status utilizado para filtrar os pagamentos.</param>
    /// <param name="reference">Referência do pedido utilizada na pesquisa.</param>
    /// <param name="cancellationToken">Token para cancelamento da operação.</param>
    /// <returns>Lista de pagamentos encontrados.</returns>
    /// <response code="200">Consulta realizada com sucesso.</response>
    /// <response code="400">Status informado inválido.</response>
    /// <response code="500">Erro interno durante a consulta.</response>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<PaymentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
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

    /// <summary>
    /// Consulta um pagamento pelo identificador.
    /// </summary>
    /// <remarks>
    /// Utilize o identificador retornado na criação do pagamento
    /// para consultar seus dados e seu status atual.
    /// </remarks>
    /// <param name="id">Identificador único do pagamento.</param>
    /// <param name="cancellationToken">Token para cancelamento da operação.</param>
    /// <returns>Dados do pagamento solicitado.</returns>
    /// <response code="200">Pagamento encontrado.</response>
    /// <response code="404">Pagamento não encontrado.</response>
    /// <response code="500">Erro interno durante a consulta.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetPayment(
        Guid id,
        CancellationToken cancellationToken)
    {
        var payment = await _paymentService.GetByIdAsync(id, cancellationToken);

        if (payment is null)
            return NotFound(new { message = "Pagamento não encontrado." });

        return Ok(payment);
    }


    /// <summary>
    /// Cria um novo pagamento.
    /// </summary>
    /// <remarks>
    /// Recebe os dados do pedido, registra o pagamento no PayFlow
    /// e solicita sua criação ao gateway Juntos Se Faz.
    ///
    /// O cabeçalho Idempotency-Key é obrigatório.
    /// Requisições com a mesma chave e os mesmos dados retornam
    /// o pagamento previamente criado.
    /// </remarks>
    /// <param name="request">Dados necessários para criar o pagamento.</param>
    /// <param name="idempotencyKey">Chave única da solicitação.</param>
    /// <param name="cancellationToken">Token para cancelamento da operação.</param>
    /// <response code="201">Pagamento criado com sucesso.</response>
    /// <response code="400">Dados inválidos ou chave não informada.</response>
    /// <response code="409">Chave reutilizada com dados diferentes.</response>
    /// <response code="422">Gateway rejeitou definitivamente a solicitação.</response>
    /// <response code="502">Resultado da comunicação com o gateway desconhecido.</response>
    /// <response code="504">Tempo limite de comunicação com o gateway excedido.</response>
    [HttpPost]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status504GatewayTimeout)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CreatePayment(
        [FromBody] CreatePaymentRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return BadRequest(new
            {
                message = "O cabeçalho Idempotency-Key é obrigatório."
            });
        }

        var payment = await _paymentService.CreateAsync(
            request,
            idempotencyKey,
            cancellationToken
        );

        return CreatedAtAction(
            nameof(GetPayment),
            new { id = payment.Id },
            payment
        );
    }


    /// <summary>
    /// Aprova um pagamento pendente.
    /// </summary>
    /// <remarks>
    /// Solicita a operação de aprovação ao gateway Sandbox.
    ///
    /// No PayFlow, a aprovação somente é permitida para pagamentos
    /// que estejam no status Pending.
    /// </remarks>
    /// <param name="id">Identificador único do pagamento.</param>
    /// <param name="cancellationToken">Token para cancelamento da operação.</param>
    /// <returns>Pagamento com o status atualizado.</returns>
    /// <response code="200">Pagamento aprovado.</response>
    /// <response code="404">Pagamento não encontrado.</response>
    /// <response code="409">Transição de status não permitida ou pagamento sem identificador do gateway.</response>
    /// <response code="422">Gateway rejeitou definitivamente a operação.</response>
    /// <response code="502">Resultado da comunicação com o gateway desconhecido.</response>
    /// <response code="504">Tempo limite de comunicação com o gateway excedido.</response>
    [HttpPost("{id:guid}/approve")]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status504GatewayTimeout)]
    public Task<IActionResult> ApprovePayment(
        Guid id,
        CancellationToken cancellationToken)
    {
        return UpdatePaymentStatus(id, "approve", cancellationToken);
    }

    /// <summary>
    /// Recusa um pagamento pendente.
    /// </summary>
    /// <remarks>
    /// Solicita a operação de recusa ao gateway Sandbox.
    /// No PayFlow, somente pagamentos Pending podem ser recusados.
    /// </remarks>
    /// <param name="id">Identificador único do pagamento.</param>
    /// <param name="cancellationToken">Token para cancelamento da operação.</param>
    /// <returns>Pagamento com o status atualizado.</returns>
    /// <response code="200">Pagamento recusado.</response>
    /// <response code="404">Pagamento não encontrado.</response>
    /// <response code="409">Transição de status não permitida.</response>
    /// <response code="422">Gateway rejeitou definitivamente a operação.</response>
    /// <response code="502">Resultado da comunicação com o gateway desconhecido.</response>
    /// <response code="504">Tempo limite de comunicação com o gateway excedido.</response>
    [HttpPost("{id:guid}/decline")]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status504GatewayTimeout)]
    public Task<IActionResult> DeclinePayment(
        Guid id,
        CancellationToken cancellationToken)
    {
        return UpdatePaymentStatus(id, "decline", cancellationToken);
    }

    /// <summary>
    /// Cancela um pagamento pendente.
    /// </summary>
    /// <remarks>
    /// Solicita o cancelamento ao gateway Sandbox.
    /// No PayFlow, somente pagamentos Pending podem ser cancelados.
    /// </remarks>
    /// <param name="id">Identificador único do pagamento.</param>
    /// <param name="cancellationToken">Token para cancelamento da operação.</param>
    /// <returns>Pagamento com o status atualizado.</returns>
    /// <response code="200">Pagamento cancelado.</response>
    /// <response code="404">Pagamento não encontrado.</response>
    /// <response code="409">Transição de status não permitida.</response>
    /// <response code="422">Gateway rejeitou definitivamente a operação.</response>
    /// <response code="502">Resultado da comunicação com o gateway desconhecido.</response>
    /// <response code="504">Tempo limite de comunicação com o gateway excedido.</response>
    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status504GatewayTimeout)]
    public Task<IActionResult> CancelPayment(
        Guid id,
        CancellationToken cancellationToken)
    {
        return UpdatePaymentStatus(id, "cancel", cancellationToken);
    }

    /// <summary>
    /// Solicita o estorno de um pagamento aprovado.
    /// </summary>
    /// <remarks>
    /// Solicita a operação de estorno ao gateway Sandbox.
    /// No PayFlow, somente pagamentos Approved podem ser estornados.
    /// </remarks>
    /// <param name="id">Identificador único do pagamento.</param>
    /// <param name="cancellationToken">Token para cancelamento da operação.</param>
    /// <returns>Pagamento com o status atualizado.</returns>
    /// <response code="200">Estorno realizado no ambiente Sandbox.</response>
    /// <response code="404">Pagamento não encontrado.</response>
    /// <response code="409">Transição de status não permitida.</response>
    /// <response code="422">Gateway rejeitou definitivamente a operação.</response>
    /// <response code="502">Resultado da comunicação com o gateway desconhecido.</response>
    /// <response code="504">Tempo limite de comunicação com o gateway excedido.</response>
    [HttpPost("{id:guid}/refund")]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status504GatewayTimeout)]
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
