namespace VehicleCare.Application.Auth;

public sealed record RegisterRequest(string Email, string Password, string TimeZone);
public sealed record LoginRequest(string Email, string Password);
public sealed record RefreshRequest(string RefreshToken);
public sealed record UserDto(Guid Id, string Email, string TimeZone, string Currency);
public sealed record SessionDto(string AccessToken, string RefreshToken, DateTimeOffset ExpiresAt, UserDto User);

public interface IAuthService
{
    Task<SessionDto> RegisterAsync(RegisterRequest request, CancellationToken ct);
    Task<SessionDto> LoginAsync(LoginRequest request, CancellationToken ct);
    Task<SessionDto> RefreshAsync(RefreshRequest request, CancellationToken ct);
    Task LogoutAsync(RefreshRequest request, CancellationToken ct);
}
