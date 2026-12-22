namespace FIAP.Hackaton.ONG.IdentityAPI.Domain.Exceptions;

public sealed class ConflictException : Exception
{
    public ConflictException(string message) : base(message)
    {
    }
}

public sealed class CredenciaisInvalidasException : Exception
{
    public CredenciaisInvalidasException(string message) : base(message)
    {
    }
}

public sealed class IdentityProviderException : Exception
{
    public IdentityProviderException(string message, Exception? innerException = null) : base(message, innerException)
    {
    }
}
