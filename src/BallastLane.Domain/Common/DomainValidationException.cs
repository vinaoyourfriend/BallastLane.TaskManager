namespace BallastLane.Domain.Common;

public sealed class DomainValidationException(IDictionary<string, string[]> errors)
    : Exception("One or more validation errors occurred.")
{
    public IDictionary<string, string[]> Errors { get; } = new Dictionary<string, string[]>(errors);
}
