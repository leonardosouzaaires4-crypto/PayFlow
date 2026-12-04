
using PayFlow.Application.Exceptions;


namespace PayFlow.API.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException)
            when (context.RequestAborted.IsCancellationRequested)
        {
            // O cliente encerrou a requisição.
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Erro ao processar a requisição {Path}",
                context.Request.Path
            );

            if (context.Response.HasStarted)
            {
                throw;
            }

            context.Response.Clear();

            var (statusCode, title, detail) = ex switch
            {
                PaymentGatewayException gatewayEx
                    when gatewayEx.IsTimeout =>
                (
                    StatusCodes.Status504GatewayTimeout,
                    "Tempo limite do gateway excedido",
                    gatewayEx.Message
                ),

                PaymentGatewayException gatewayEx
                    when gatewayEx.OutcomeUnknown =>
                (
                    StatusCodes.Status502BadGateway,
                    "Falha na comunicação com o gateway",
                    gatewayEx.Message
                ),

                PaymentGatewayException =>
                (
                    StatusCodes.Status422UnprocessableEntity,
                    "Pagamento rejeitado pelo gateway",
                    "O gateway não aceitou a solicitação de pagamento."
                ),

                PaymentStatusConflictException conflictEx =>
                (
                    StatusCodes.Status409Conflict,
                    "Conflito na atualização do pagamento",
                    conflictEx.Message
                ),

                ArgumentException argumentEx =>
                (
                    StatusCodes.Status400BadRequest,
                    "Requisição inválida",
                    argumentEx.Message
                ),

                _ =>
                (
                    StatusCodes.Status500InternalServerError,
                    "Erro interno do servidor",
                    "Ocorreu um erro inesperado ao processar a solicitação."
                )
            };

            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "application/problem+json";

            await context.Response.WriteAsJsonAsync(new
            {
                type = "about:blank",
                title,
                status = statusCode,
                detail,
                traceId = context.TraceIdentifier
            });
        }
    }
}
