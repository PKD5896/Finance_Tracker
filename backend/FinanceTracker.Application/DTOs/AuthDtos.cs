namespace FinanceTracker.Application.DTOs;

public record RegisterRequest(string Name, string Email, string Username, string Password);
public record LoginRequest(string UsernameOrEmail, string Password, bool Force = false);
public record RefreshTokenRequest(string RefreshToken);
public record DeleteAccountRequest(string Password);

public record AuthResponse(
    string AccessToken,
    string RefreshToken,
    DateTime ExpiresAt,
    UserDto User);

public record UserDto(Guid Id, string Name, string Email, string? Username);
