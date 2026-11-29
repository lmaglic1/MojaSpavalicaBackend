namespace MojaSpavalica.Application.Exceptions;

// Exception middleware mapira ove klase na HTTP status kodove.
public class BadRequestException : Exception
{
    public BadRequestException(string message)
        : base(message)
    {
    }
}

public class UnauthorizedException : Exception
{
    public UnauthorizedException(string message)
        : base(message)
    {
    }
}

public class NotFoundException : Exception
{
    public NotFoundException(string message)
        : base(message)
    {
    }
}

public class GoneException : Exception
{
    public GoneException(string message)
        : base(message)
    {
    }
}

public class ServiceUnavailableException : Exception
{
    public ServiceUnavailableException(string message)
        : base(message)
    {
    }
}
