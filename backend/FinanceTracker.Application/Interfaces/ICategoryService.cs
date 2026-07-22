using FinanceTracker.Application.DTOs;

namespace FinanceTracker.Application.Interfaces;

public interface ICategoryService
{
    Task<IEnumerable<CategoryDto>> GetAllAsync(Guid userId);
    Task<CategoryDto> GetByIdAsync(Guid userId, Guid id);
    Task<CategoryDto> CreateAsync(Guid userId, CreateCategoryRequest request);
    Task<CategoryDto> UpdateAsync(Guid userId, Guid id, UpdateCategoryRequest request);
    Task DeleteAsync(Guid userId, Guid id);
    Task<IEnumerable<CategoryDto>> EnsureDefaultsAsync(Guid userId);
}
