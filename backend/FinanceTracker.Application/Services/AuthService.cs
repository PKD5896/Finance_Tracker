using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using FinanceTracker.Application.DTOs;
using FinanceTracker.Application.Interfaces;
using FinanceTracker.Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace FinanceTracker.Application.Services;

public class SessionAlreadyActiveException(string message) : Exception(message);

public class AuthService(IUserRepository userRepository, IConfiguration configuration) : IAuthService
{
    private static readonly Regex UsernameRegex = new("^[a-zA-Z0-9._-]{3,32}$", RegexOptions.Compiled);

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        if (await userRepository.GetByEmailAsync(request.Email.ToLowerInvariant()) is not null)
            throw new InvalidOperationException("Email already registered.");

        var username = (request.Username ?? string.Empty).Trim().ToLowerInvariant();
        if (!UsernameRegex.IsMatch(username))
            throw new InvalidOperationException(
                "Username must be 3–32 characters (letters, digits, dot, underscore, hyphen).");

        if (await userRepository.UsernameExistsAsync(username))
            throw new InvalidOperationException("Username already taken.");

        var user = new User
        {
            Name = request.Name,
            Email = request.Email.ToLowerInvariant(),
            Username = username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password)
        };

        SeedDefaultCategoriesAsync(user);
        await userRepository.AddAsync(user);
        await userRepository.SaveChangesAsync();

        return await BuildAuthResponseAsync(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var user = await userRepository.GetByUsernameOrEmailAsync(request.UsernameOrEmail)
            ?? throw new UnauthorizedAccessException("Invalid credentials.");

        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Invalid credentials.");

        if (!string.IsNullOrEmpty(user.ActiveSessionJti) && !request.Force)
        {
            throw new SessionAlreadyActiveException(
                "This account is already signed in on another window. Use Force login to take over.");
        }

        if (request.Force)
        {
            foreach (var rt in user.RefreshTokens.Where(t => !t.IsRevoked))
                rt.IsRevoked = true;
        }

        return await BuildAuthResponseAsync(user);
    }

    public async Task<AuthResponse> RefreshTokenAsync(RefreshTokenRequest request)
    {
        var user = await FindUserByRefreshTokenAsync(request.RefreshToken)
            ?? throw new UnauthorizedAccessException("Invalid or expired refresh token.");

        var token = user.RefreshTokens.First(t => t.Token == request.RefreshToken);
        if (token.IsRevoked || token.ExpiresAt < DateTime.UtcNow)
            throw new UnauthorizedAccessException("Invalid or expired refresh token.");

        token.IsRevoked = true;
        await userRepository.SaveChangesAsync();

        return await BuildAuthResponseAsync(user);
    }

    public async Task RevokeTokenAsync(string refreshToken)
    {
        var user = await FindUserByRefreshTokenAsync(refreshToken);
        if (user is null) return;

        var token = user.RefreshTokens.FirstOrDefault(t => t.Token == refreshToken);
        if (token is not null)
        {
            token.IsRevoked = true;
        }
        user.ActiveSessionJti = null;
        await userRepository.SaveChangesAsync();
    }

    public async Task DeleteAccountAsync(Guid userId, string password)
    {
        var user = await userRepository.GetByIdAsync(userId)
            ?? throw new UnauthorizedAccessException("Account not found.");

        if (!BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
            throw new UnauthorizedAccessException("Incorrect password.");

        userRepository.Remove(user);
        await userRepository.SaveChangesAsync();
    }

    private async Task<AuthResponse> BuildAuthResponseAsync(User user)
    {
        var jti = Guid.NewGuid().ToString("N");
        var accessToken = GenerateAccessToken(user, jti);
        user.ActiveSessionJti = jti;
        var refreshToken = await CreateRefreshTokenAsync(user);

        return new AuthResponse(
            accessToken,
            refreshToken.Token,
            DateTime.UtcNow.AddMinutes(GetJwtExpiryMinutes()),
            new UserDto(user.Id, user.Name, user.Email, user.Username));
    }

    private string GenerateAccessToken(User user, string jti)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Jwt:Secret"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.Name),
            new(JwtRegisteredClaimNames.Jti, jti),
            new("username", user.Username ?? string.Empty)
        };

        var token = new JwtSecurityToken(
            issuer: configuration["Jwt:Issuer"],
            audience: configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(GetJwtExpiryMinutes()),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private async Task<RefreshToken> CreateRefreshTokenAsync(User user)
    {
        var token = new RefreshToken
        {
            UserId = user.Id,
            Token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)),
            ExpiresAt = DateTime.UtcNow.AddDays(7)
        };

        user.RefreshTokens.Add(token);
        await userRepository.SaveChangesAsync();
        return token;
    }

    private async Task<User?> FindUserByRefreshTokenAsync(string token)
    {
        var users = await userRepository.FindAsync(u => u.RefreshTokens.Any(t => t.Token == token));
        return users.FirstOrDefault();
    }

    private int GetJwtExpiryMinutes() =>
        int.TryParse(configuration["Jwt:ExpiryMinutes"], out var m) ? m : 60;

    private static void SeedDefaultCategoriesAsync(User user)
    {
        var defaults = new[]
        {
            ("Food & Dining", Domain.Enums.TransactionType.Expense, "#ef4444"),
            ("Transport", Domain.Enums.TransactionType.Expense, "#f97316"),
            ("Housing", Domain.Enums.TransactionType.Expense, "#eab308"),
            ("Healthcare", Domain.Enums.TransactionType.Expense, "#22c55e"),
            ("Entertainment", Domain.Enums.TransactionType.Expense, "#3b82f6"),
            ("Shopping", Domain.Enums.TransactionType.Expense, "#8b5cf6"),
            ("Salary", Domain.Enums.TransactionType.Income, "#10b981"),
            ("Freelance", Domain.Enums.TransactionType.Income, "#06b6d4"),
        };

        foreach (var (name, type, color) in defaults)
        {
            user.Categories.Add(new Category
            {
                UserId = user.Id,
                Name = name,
                Type = type,
                Color = color,
                IsDefault = true
            });
        }
    }
}
