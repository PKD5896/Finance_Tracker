using FinanceTracker.Application.Interfaces;
using FinanceTracker.Domain.Entities;
using FinanceTracker.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Infrastructure.Repositories;

public class UserRepository(AppDbContext context) : BaseRepository<User>(context), IUserRepository
{
    public async Task<User?> GetByEmailAsync(string email) =>
        await DbSet.Include(u => u.RefreshTokens)
            .FirstOrDefaultAsync(u => u.Email == email);

    public async Task<User?> GetByUsernameAsync(string username)
    {
        var needle = (username ?? string.Empty).Trim().ToLower();
        if (string.IsNullOrEmpty(needle)) return null;
        return await DbSet.Include(u => u.RefreshTokens)
            .FirstOrDefaultAsync(u => u.Username != null && u.Username.ToLower() == needle);
    }

    public async Task<User?> GetByUsernameOrEmailAsync(string usernameOrEmail)
    {
        var trimmed = (usernameOrEmail ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(trimmed)) return null;
        return trimmed.Contains('@')
            ? await GetByEmailAsync(trimmed.ToLower())
            : await GetByUsernameAsync(trimmed);
    }

    public async Task<bool> UsernameExistsAsync(string username)
    {
        var needle = (username ?? string.Empty).Trim().ToLower();
        if (string.IsNullOrEmpty(needle)) return false;
        return await DbSet.AnyAsync(u => u.Username != null && u.Username.ToLower() == needle);
    }

    public async Task<User?> GetWithRefreshTokensAsync(Guid id) =>
        await DbSet.Include(u => u.RefreshTokens).FirstOrDefaultAsync(u => u.Id == id);
}
