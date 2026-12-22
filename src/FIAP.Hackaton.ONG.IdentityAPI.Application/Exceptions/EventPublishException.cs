namespace FIAP.Hackaton.ONG.IdentityAPI.Application.Exceptions;

public sealed class EventPublishException : Exception
{
    public EventPublishException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
