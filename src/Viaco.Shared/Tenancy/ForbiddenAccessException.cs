namespace Viaco.Shared.Tenancy;

public sealed class ForbiddenAccessException(string message) : Exception(message);
