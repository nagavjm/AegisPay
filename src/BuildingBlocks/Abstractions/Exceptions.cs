namespace AegisPay.BuildingBlocks.Abstractions;

public abstract class AegisPayException : Exception
{
    public string ErrorCode { get; }

    protected AegisPayException(string errorCode, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        ErrorCode = errorCode;
    }
}

public sealed class DomainException : AegisPayException
{
    public DomainException(string errorCode, string message) : base(errorCode, message)
    {
    }
}

public sealed class NotFoundException : AegisPayException
{
    public NotFoundException(string resourceName, object key)
        : base("RESOURCE_NOT_FOUND", $"{resourceName} with key '{key}' was not found.")
    {
    }
}
