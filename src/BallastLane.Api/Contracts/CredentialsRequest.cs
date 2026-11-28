using System.ComponentModel.DataAnnotations;

namespace BallastLane.Api.Contracts;

public sealed class CredentialsRequest
{
    private string? email;

    [Required(ErrorMessage = "Email is required."), EmailAddress, MaxLength(254)]
    public string? Email { get => email; init => email = value?.Trim(); }

    [Required(ErrorMessage = "Password is required."), MaxLength(128)]
    public string? Password { get; init; }
}
