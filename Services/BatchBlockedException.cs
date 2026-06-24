namespace BWOSToolbox.Services;

public sealed class BatchBlockedException : Exception
{
    public BatchBlockedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
