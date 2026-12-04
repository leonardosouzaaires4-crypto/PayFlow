
namespace PayFlow.Application.Exceptions;

public class PaymentStatusConflictException : Exception
{
    public PaymentStatusConflictException(string message)
        : base(message)
    {
    }
}
