namespace Feedback.Domain.Exceptions;

public sealed class FeedbackDomainException : Exception
{
    public string Code { get; }

    public FeedbackDomainException(string message, string code) : base(message)
    {
        Code = code;
    }
}
