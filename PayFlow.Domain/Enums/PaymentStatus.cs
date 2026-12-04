
namespace PayFlow.Domain.Enums;

public enum PaymentStatus
{
    Pending = 1,
    Approved = 2,
    Declined = 3,
    Failed = 4,
    Cancelled = 5,
    Refunded = 6
}
