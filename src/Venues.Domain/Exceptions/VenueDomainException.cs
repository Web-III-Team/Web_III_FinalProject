namespace Venues.Domain.Exceptions;

public sealed class VenueDomainException : Exception
{
    public string Code { get; }

    public VenueDomainException(string message, string code) : base(message)
    {
        Code = code;
    }
}
