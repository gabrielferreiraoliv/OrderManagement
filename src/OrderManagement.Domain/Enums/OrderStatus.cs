namespace OrderManagement.Domain.Enums;

// Values are explicit so the stored ints don't shift if the enum is reordered.
public enum OrderStatus
{
    Pending = 0,
    Confirmed = 1,
    Cancelled = 2
}
