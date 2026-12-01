namespace ClinicSpace.Domain.Common;

/// <summary>
/// Raised when an operation would break a business rule (for example deciding a request
/// that has already been decided). The API maps this to a 409 Conflict.
/// </summary>
public sealed class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
    public DomainException() { }
    public DomainException(string message, Exception innerException) : base(message, innerException) { }
}
