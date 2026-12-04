
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using PayFlow.Application.DTOs;
using PayFlow.Application.Exceptions;
using PayFlow.Application.Interfaces;
using System.Net.Http.Json;

namespace PayFlow.Infrastructure.Gateways;

public class PaymentGateway : IPaymentGateway
{
    private readonly HttpClient _httpClient;

    public PaymentGateway(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<GatewayPaymentResult> UpdatePaymentStatusAsync(
        string gatewayPaymentId,
        string action,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(gatewayPaymentId))
        {
            throw new ArgumentException(
                "O identificador do pagamento no gateway é obrigatório."
            );
        }

        var allowedActions = new[]
        {
        "approve",
        "decline",
        "cancel",
        "refund"
    };

        if (!allowedActions.Contains(action))
        {
            throw new ArgumentException("Ação de pagamento inválida.");
        }

        HttpResponseMessage response;

        try
        {
            var endpoint =
                $"payments/{Uri.EscapeDataString(gatewayPaymentId)}/{action}";

            response = await _httpClient.PostAsJsonAsync(
                endpoint,
                new { reason = "Solicitado pelo PayFlow" },
                cancellationToken
            );
        }
        catch (OperationCanceledException ex)
            when (!cancellationToken.IsCancellationRequested)
        {
            throw new PaymentGatewayException(
                "O gateway excedeu o tempo limite.",
                outcomeUnknown: true,
                isTimeout: true,
                innerException: ex
            );
        }
        catch (HttpRequestException ex)
        {
            throw new PaymentGatewayException(
                "Falha de comunicação com o gateway.",
                outcomeUnknown: true,
                innerException: ex
            );
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                var rejected =
                    (int)response.StatusCode >= 400 &&
                    (int)response.StatusCode < 500;

                throw new PaymentGatewayException(
                    "Não foi possível atualizar o pagamento no gateway.",
                    outcomeUnknown: !rejected
                );
            }

            GatewayPaymentResult? result;

            try
            {
                result = await response.Content.ReadFromJsonAsync<GatewayPaymentResult>(
                    cancellationToken: cancellationToken
                );
            }
            catch (JsonException ex)
            {
                throw new PaymentGatewayException(
                    "O gateway retornou uma resposta inválida.",
                    outcomeUnknown: true,
                    innerException: ex
                );
            }

            if (result is null ||
                string.IsNullOrWhiteSpace(result.Id) ||
                string.IsNullOrWhiteSpace(result.Status))
            {
                throw new PaymentGatewayException(
                    "O gateway retornou dados incompletos.",
                    outcomeUnknown: true
                );
            }

            return result;
        }
    }

    public async Task<GatewayPaymentResult> CreatePaymentAsync(
        GatewayPaymentRequest request,
        CancellationToken cancellationToken = default)
    {
        HttpResponseMessage response;

        try
        {
            response = await _httpClient.PostAsJsonAsync(
                "payments",
                request,
                cancellationToken
            );
        }
        catch (OperationCanceledException ex)
            when (!cancellationToken.IsCancellationRequested)
        {
            throw new PaymentGatewayException(
                "O gateway excedeu o tempo limite de resposta.",
                outcomeUnknown: true,
                isTimeout: true,
                innerException: ex
            );
        }
        catch (HttpRequestException ex)
        {
            throw new PaymentGatewayException(
                "Não foi possível estabelecer comunicação com o gateway.",
                outcomeUnknown: true,
                innerException: ex
            );
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                bool rejected =
                    (int)response.StatusCode >= 400 &&
                    (int)response.StatusCode < 500;

                throw new PaymentGatewayException(
                    rejected
                        ? "O gateway rejeitou a solicitação de pagamento."
                        : "O gateway apresentou uma falha ao processar o pagamento.",
                    outcomeUnknown: !rejected
                );
            }

            GatewayPaymentResult? result;

            try
            {
                result = await response.Content
                    .ReadFromJsonAsync<GatewayPaymentResult>(
                        cancellationToken: cancellationToken
                    );
            }
            catch (JsonException ex)
            {
                throw new PaymentGatewayException(
                    "O gateway retornou uma resposta em formato inválido.",
                    outcomeUnknown: true,
                    innerException: ex
                );
            }

            if (result is null || string.IsNullOrWhiteSpace(result.Id))
            {
                throw new PaymentGatewayException(
                    "O gateway não retornou um identificador válido.",
                    outcomeUnknown: true
                );
            }

            return result;
        }
    }
}
