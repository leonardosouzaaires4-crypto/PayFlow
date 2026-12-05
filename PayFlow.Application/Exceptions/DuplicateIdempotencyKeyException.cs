
namespace PayFlow.Application.Exceptions;

public class DuplicateIdempotencyKeyException : Exception
{
    public DuplicateIdempotencyKeyException()
        : base("A chave de idempotência já foi utilizada.")
    {
    }
}
