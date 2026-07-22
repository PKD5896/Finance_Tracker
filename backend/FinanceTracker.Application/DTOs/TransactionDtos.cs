using FinanceTracker.Domain.Enums;

namespace FinanceTracker.Application.DTOs;

public record TransactionDto(
    Guid Id,
    decimal Amount,
    TransactionType Type,
    DateTime Date,
    string Notes,
    CategoryDto Category);

public record CreateTransactionRequest(
    decimal Amount,
    TransactionType Type,
    Guid CategoryId,
    DateTime Date,
    string Notes);

public record UpdateTransactionRequest(
    decimal Amount,
    Guid CategoryId,
    DateTime Date,
    string Notes);
