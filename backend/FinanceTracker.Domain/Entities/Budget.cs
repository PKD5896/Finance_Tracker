using FinanceTracker.Domain.Enums;

namespace FinanceTracker.Domain.Entities;

public class Budget
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public Guid CategoryId { get; set; }
    public decimal LimitAmount { get; set; }
    public BudgetPeriod Period { get; set; }
    public int Month { get; set; }
    public int Year { get; set; }

    public User User { get; set; } = null!;
    public Category Category { get; set; } = null!;
}
