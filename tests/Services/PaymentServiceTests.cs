
using PayFlow.Application.DTOs;
using PayFlow.Application.Exceptions;
using PayFlow.Application.Services;
using PayFlow.Domain.Entities;
using PayFlow.Domain.Enums;
using tests.Fakes;

namespace tests.Services;

public class PaymentServiceTests
{
    private readonly FakePaymentRepository _repository;
    private readonly FakePaymentGateway _gateway;
    private readonly PaymentService _service;

    public PaymentServiceTests()
    {
        _repository = new FakePaymentRepository();
        _gateway = new FakePaymentGateway();

        _service = new PaymentService(
            _repository,
            _gateway
        );
    }

    [Fact]
    public async Task CreateAsync_ShouldCreatePaymentSuccessfully()
    {
        // Arrange
        var request = new CreatePaymentRequest
        {
            Amount = 100,
            Currency = "BRL",
            Method = "pix",
            Reference = "PEDIDO-TESTE-001"
        };

        _gateway.CreateResult = new()
        {
            Id = "gateway_123",
            Status = "approved"
        };

        // Act
        var result = await _service.CreateAsync(
            request,
            "teste-criacao-001"
        );

        // Assert
        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal(100, result.Amount);
        Assert.Equal("PEDIDO-TESTE-001", result.Reference);
        Assert.Equal("gateway_123", result.GatewayPaymentId);
        Assert.Equal("Approved", result.Status);

        Assert.Equal(1, _gateway.CreateCalls);
        Assert.Single(_repository.Payments);
    }

    [Fact]
    public async Task CreateAsync_ShouldKeepPendingWhenGatewayOutcomeIsUnknown()
    {
        // Arrange
        var request = new CreatePaymentRequest
        {
            Amount = 50,
            Currency = "BRL",
            Method = "pix",
            Reference = "PEDIDO-UNKNOWN"
        };

        _gateway.CreateException = new PaymentGatewayException(
            "Timeout no gateway.",
            outcomeUnknown: true,
            isTimeout: true
        );

        // Act
        await Assert.ThrowsAsync<PaymentGatewayException>(
            () => _service.CreateAsync(request, "teste-unknown-001")
        );

        // Assert
        var payment = Assert.Single(_repository.Payments);

        Assert.Equal(PaymentStatus.Pending, payment.Status);
        Assert.Null(payment.GatewayPaymentId);
        Assert.Equal(1, _gateway.CreateCalls);
    }

    [Fact]
    public async Task CreateAsync_ShouldMarkPaymentAsFailedWhenGatewayRejects()
    {
        // Arrange
        var request = new CreatePaymentRequest
        {
            Amount = 75,
            Currency = "BRL",
            Method = "pix",
            Reference = "PEDIDO-FAILED"
        };

        _gateway.CreateException = new PaymentGatewayException(
            "Pagamento rejeitado pelo gateway.",
            outcomeUnknown: false
        );

        // Act
        await Assert.ThrowsAsync<PaymentGatewayException>(
            () => _service.CreateAsync(request, "teste-failed-001")
        );

        // Assert
        var payment = Assert.Single(_repository.Payments);

        Assert.Equal(PaymentStatus.Failed, payment.Status);
        Assert.Equal(1, _gateway.CreateCalls);
    }

    [Fact]
    public async Task CreateAsync_ShouldReturnExistingPaymentWhenSameKeyAndSameRequest()
    {
        // Arrange
        var request = new CreatePaymentRequest
        {
            Amount = 100,
            Currency = "BRL",
            Method = "pix",
            Reference = "PEDIDO-IDEMPOTENTE"
        };

        // Act
        var firstResult = await _service.CreateAsync(
            request,
            "chave-idempotencia-001"
        );

        var secondResult = await _service.CreateAsync(
            request,
            "chave-idempotencia-001"
        );

        // Assert
        Assert.Equal(firstResult.Id, secondResult.Id);
        Assert.Equal(1, _gateway.CreateCalls);
        Assert.Single(_repository.Payments);
    }

    [Fact]
    public async Task CreateAsync_ShouldRejectSameKeyWithDifferentRequest()
    {
        // Arrange
        var firstRequest = new CreatePaymentRequest
        {
            Amount = 100,
            Currency = "BRL",
            Method = "pix",
            Reference = "PEDIDO-ORIGINAL"
        };

        var secondRequest = new CreatePaymentRequest
        {
            Amount = 200,
            Currency = "BRL",
            Method = "pix",
            Reference = "PEDIDO-DIFERENTE"
        };

        // Act
        await _service.CreateAsync(
            firstRequest,
            "chave-idempotencia-002"
        );

        // Assert
        await Assert.ThrowsAsync<PaymentStatusConflictException>(
            () => _service.CreateAsync(
                secondRequest,
                "chave-idempotencia-002"
            )
        );

        Assert.Equal(1, _gateway.CreateCalls);
        Assert.Single(_repository.Payments);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnPaymentWhenItExists()
    {
        // Arrange
        var payment = new Payment
        {
            Amount = 120,
            Reference = "PEDIDO-GET",
            Status = PaymentStatus.Pending
        };

        _repository.Seed(payment);

        // Act
        var result = await _service.GetByIdAsync(payment.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(payment.Id, result.Id);
        Assert.Equal(120, result.Amount);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNullWhenPaymentDoesNotExist()
    {
        // Act
        var result = await _service.GetByIdAsync(Guid.NewGuid());

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task UpdateStatusAsync_ShouldApprovePendingPayment()
    {
        // Arrange
        var payment = new Payment
        {
            Amount = 100,
            Reference = "PEDIDO-APPROVE",
            GatewayPaymentId = "gateway_123",
            Status = PaymentStatus.Pending
        };

        _repository.Seed(payment);

        _gateway.UpdateResult = new()
        {
            Id = "gateway_123",
            Status = "approved"
        };

        // Act
        var result = await _service.UpdateStatusAsync(
            payment.Id,
            "approve"
        );

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Approved", result.Status);
        Assert.Equal(1, _gateway.UpdateStatusCalls);
    }

    [Fact]
    public async Task UpdateStatusAsync_ShouldRejectInvalidTransition()
    {
        // Arrange
        var payment = new Payment
        {
            Amount = 100,
            Reference = "PEDIDO-INVALID",
            GatewayPaymentId = "gateway_123",
            Status = PaymentStatus.Cancelled
        };

        _repository.Seed(payment);

        // Act
        await Assert.ThrowsAsync<PaymentStatusConflictException>(
            () => _service.UpdateStatusAsync(payment.Id, "approve")
        );

        // Assert
        Assert.Equal(0, _gateway.UpdateStatusCalls);
    }
}
