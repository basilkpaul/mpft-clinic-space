namespace ClinicSpace.Application.Common;

/// <summary>The resource does not exist, or the caller is not allowed to know it exists (404).</summary>
public sealed class NotFoundException(string message) : Exception(message);

/// <summary>Another user changed the data first, or the action is no longer valid (409).</summary>
public sealed class ConcurrencyConflictException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>The caller is authenticated but not permitted to perform the action (403).</summary>
public sealed class ForbiddenException(string message) : Exception(message);

/// <summary>Input failed validation (400). Keys are camelCase field names to match the JSON contract.</summary>
public sealed class RequestValidationException(IReadOnlyDictionary<string, string[]> errors)
    : Exception("One or more validation errors occurred.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}
