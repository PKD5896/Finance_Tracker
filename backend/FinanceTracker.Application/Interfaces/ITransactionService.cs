using FinanceTracker.Application.Common;
using FinanceTracker.Application.DTOs;

namespace FinanceTracker.Application.Interfaces;

public interface ITransactionService
{
    Task<PagedResult<TransactionDto>> GetPagedAsync(Guid userId, int page, int pageSize, int? month = null, int? year = null, Guid? categoryId = null);
    Task<TransactionDto> GetByIdAsync(Guid userId, Guid id);
    Task<TransactionDto> CreateAsync(Guid userId, CreateTransactionRequest request);
    Task<TransactionDto> UpdateAsync(Guid userId, Guid id, UpdateTransactionRequest request);
    Task DeleteAsync(Guid userId, Guid id);
}
