namespace OrderManagement.Domain.Exceptions;

// Business rule / invariant violation. The API maps this to a 409.
public class DomainException : Exception
{
    public DomainException(string message) : base(message)
    {
    }
}
