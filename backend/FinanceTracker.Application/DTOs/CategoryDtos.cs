using FinanceTracker.Domain.Enums;

namespace FinanceTracker.Application.DTOs;

public record CategoryDto(Guid Id, string Name, TransactionType Type, string Color, bool IsDefault);
public record CreateCategoryRequest(string Name, TransactionType Type, string Color);
public record UpdateCategoryRequest(string Name, string Color);
