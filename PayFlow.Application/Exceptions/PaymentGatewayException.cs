
namespace PayFlow.Application.Exceptions;

public class PaymentGatewayException : Exception
{
    public bool OutcomeUnknown { get; }
    public bool IsTimeout { get; }

    public PaymentGatewayException(
        string message,
        bool outcomeUnknown,
        bool isTimeout = false,
        Exception? innerException = null)
        : base(message, innerException)
    {
        OutcomeUnknown = outcomeUnknown;
        IsTimeout = isTimeout;
    }
}
