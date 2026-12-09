namespace Medilog.Application.Common.Exceptions;

public sealed class ExternalServiceException : Exception
{
    public ExternalServiceException(string message, string code, Exception? innerException = null)
        : base(message, innerException)
    {
        Code = code;
    }

    public string Code { get; }
}
