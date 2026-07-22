using FinanceTracker.Application.Common;
using FinanceTracker.Application.DTOs;
using FinanceTracker.Application.Interfaces;
using FinanceTracker.Domain.Entities;
using FinanceTracker.Domain.Interfaces;

namespace FinanceTracker.Application.Services;

public class TransactionService(
    IRepository<Transaction> transactionRepo,
    IRepository<Category> categoryRepo,
    ICacheService cache) : ITransactionService
{
    public async Task<PagedResult<TransactionDto>> GetPagedAsync(
        Guid userId, int page, int pageSize,
        int? month = null, int? year = null, Guid? categoryId = null)
    {
        var all = await transactionRepo.FindAsync(t =>
            t.UserId == userId
            && (!month.HasValue || t.Date.Month == month)
            && (!year.HasValue || t.Date.Year == year)
            && (!categoryId.HasValue || t.CategoryId == categoryId));

        var ordered = all.OrderByDescending(t => t.Date).ToList();
        var items = ordered.Skip((page - 1) * pageSize).Take(pageSize).Select(ToDto);

        return new PagedResult<TransactionDto>
        {
            Items = items,
            TotalCount = ordered.Count,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<TransactionDto> GetByIdAsync(Guid userId, Guid id)
    {
        var tx = await transactionRepo.GetByIdAsync(id)
            ?? throw new KeyNotFoundException("Transaction not found.");
        if (tx.UserId != userId) throw new UnauthorizedAccessException();
        return ToDto(tx);
    }

    public async Task<TransactionDto> CreateAsync(Guid userId, CreateTransactionRequest request)
    {
        var category = await categoryRepo.GetByIdAsync(request.CategoryId)
            ?? throw new KeyNotFoundException("Category not found.");
        if (category.UserId != userId) throw new UnauthorizedAccessException();

        var tx = new Transaction
        {
            UserId = userId,
            CategoryId = request.CategoryId,
            Amount = request.Amount,
            Type = request.Type,
            Date = ToUtc(request.Date),
            Notes = request.Notes,
            Category = category
        };

        await transactionRepo.AddAsync(tx);
        await transactionRepo.SaveChangesAsync();
        await cache.RemoveByPrefixAsync($"dashboard:{userId}");

        return ToDto(tx);
    }

    public async Task<TransactionDto> UpdateAsync(Guid userId, Guid id, UpdateTransactionRequest request)
    {
        var tx = await transactionRepo.GetByIdAsync(id)
            ?? throw new KeyNotFoundException("Transaction not found.");
        if (tx.UserId != userId) throw new UnauthorizedAccessException();

        var category = await categoryRepo.GetByIdAsync(request.CategoryId)
            ?? throw new KeyNotFoundException("Category not found.");

        tx.Amount = request.Amount;
        tx.CategoryId = request.CategoryId;
        tx.Date = ToUtc(request.Date);
        tx.Notes = request.Notes;
        tx.Category = category;

        transactionRepo.Update(tx);
        await transactionRepo.SaveChangesAsync();
        await cache.RemoveByPrefixAsync($"dashboard:{userId}");

        return ToDto(tx);
    }

    private static DateTime ToUtc(DateTime dt) => dt.Kind switch
    {
        DateTimeKind.Utc => dt,
        DateTimeKind.Local => dt.ToUniversalTime(),
        _ => DateTime.SpecifyKind(dt, DateTimeKind.Utc)
    };

    public async Task DeleteAsync(Guid userId, Guid id)
    {
        var tx = await transactionRepo.GetByIdAsync(id)
            ?? throw new KeyNotFoundException("Transaction not found.");
        if (tx.UserId != userId) throw new UnauthorizedAccessException();

        transactionRepo.Remove(tx);
        await transactionRepo.SaveChangesAsync();
        await cache.RemoveByPrefixAsync($"dashboard:{userId}");
    }

    private static TransactionDto ToDto(Transaction t) => new(
        t.Id, t.Amount, t.Type, t.Date, t.Notes,
        new CategoryDto(t.Category.Id, t.Category.Name, t.Category.Type, t.Category.Color, t.Category.IsDefault));
}
