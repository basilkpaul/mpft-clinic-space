using ClinicSpace.Domain.Users;

namespace ClinicSpace.Application.Auth;

public sealed record LoginCommand(string? Email, string? Password);

public sealed record UserProfileDto(int Id, string FullName, string Email, UserRole Role);
