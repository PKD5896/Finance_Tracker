using FinanceTracker.Application.DTOs;
using FinanceTracker.Application.Interfaces;
using FinanceTracker.Domain.Entities;
using FinanceTracker.Domain.Enums;
using FinanceTracker.Domain.Interfaces;

namespace FinanceTracker.Application.Services;

public class CategoryService(IRepository<Category> repo) : ICategoryService
{
    private static readonly (string Name, TransactionType Type, string Color)[] Defaults =
    {
        ("Food & Dining",   TransactionType.Expense, "#ef4444"),
        ("Transport",       TransactionType.Expense, "#f97316"),
        ("Housing",         TransactionType.Expense, "#eab308"),
        ("Healthcare",      TransactionType.Expense, "#22c55e"),
        ("Entertainment",   TransactionType.Expense, "#3b82f6"),
        ("Shopping",        TransactionType.Expense, "#8b5cf6"),
        ("Utilities",       TransactionType.Expense, "#14b8a6"),
        ("Other Expense",   TransactionType.Expense, "#64748b"),
        ("Salary",          TransactionType.Income,  "#10b981"),
        ("Freelance",       TransactionType.Income,  "#06b6d4"),
        ("Investment",      TransactionType.Income,  "#a855f7"),
        ("Other Income",    TransactionType.Income,  "#0ea5e9"),
    };

    public async Task<IEnumerable<CategoryDto>> GetAllAsync(Guid userId)
    {
        var cats = await repo.FindAsync(c => c.UserId == userId);
        return cats.Select(ToDto);
    }

    public async Task<CategoryDto> GetByIdAsync(Guid userId, Guid id)
    {
        var c = await repo.GetByIdAsync(id) ?? throw new KeyNotFoundException("Category not found.");
        if (c.UserId != userId) throw new UnauthorizedAccessException();
        return ToDto(c);
    }

    public async Task<CategoryDto> CreateAsync(Guid userId, CreateCategoryRequest request)
    {
        var c = new Category
        {
            UserId = userId,
            Name = request.Name,
            Type = request.Type,
            Color = request.Color
        };
        await repo.AddAsync(c);
        await repo.SaveChangesAsync();
        return ToDto(c);
    }

    public async Task<CategoryDto> UpdateAsync(Guid userId, Guid id, UpdateCategoryRequest request)
    {
        var c = await repo.GetByIdAsync(id) ?? throw new KeyNotFoundException("Category not found.");
        if (c.UserId != userId) throw new UnauthorizedAccessException();
        c.Name = request.Name;
        c.Color = request.Color;
        repo.Update(c);
        await repo.SaveChangesAsync();
        return ToDto(c);
    }

    public async Task DeleteAsync(Guid userId, Guid id)
    {
        var c = await repo.GetByIdAsync(id) ?? throw new KeyNotFoundException("Category not found.");
        if (c.UserId != userId) throw new UnauthorizedAccessException();
        if (c.IsDefault) throw new InvalidOperationException("Cannot delete default categories.");
        repo.Remove(c);
        await repo.SaveChangesAsync();
    }

    public async Task<IEnumerable<CategoryDto>> EnsureDefaultsAsync(Guid userId)
    {
        var existing = (await repo.FindAsync(c => c.UserId == userId)).ToList();
        var existingNames = existing.Select(c => c.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var missing = Defaults.Where(d => !existingNames.Contains(d.Name)).ToList();
        if (missing.Count == 0) return existing.Select(ToDto);

        foreach (var (name, type, color) in missing)
        {
            await repo.AddAsync(new Category
            {
                UserId = userId,
                Name = name,
                Type = type,
                Color = color,
                IsDefault = true
            });
        }
        await repo.SaveChangesAsync();

        var all = await repo.FindAsync(c => c.UserId == userId);
        return all.Select(ToDto);
    }

    private static CategoryDto ToDto(Category c) => new(c.Id, c.Name, c.Type, c.Color, c.IsDefault);
}
