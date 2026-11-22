namespace RiadNova.Application.Common.Exceptions;

public class NotFoundException(string message) : Exception(message)
{
    public static NotFoundException For(string entity, object id)
        => new($"{entity} '{id}' was not found.");
}
