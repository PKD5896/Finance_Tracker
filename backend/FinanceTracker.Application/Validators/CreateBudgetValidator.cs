using FluentValidation;
using FinanceTracker.Application.DTOs;

namespace FinanceTracker.Application.Validators;

public class CreateBudgetValidator : AbstractValidator<CreateBudgetRequest>
{
    public CreateBudgetValidator()
    {
        RuleFor(x => x.LimitAmount).GreaterThan(0).WithMessage("Budget limit must be positive.");
        RuleFor(x => x.CategoryId).NotEmpty();
        RuleFor(x => x.Month).InclusiveBetween(1, 12);
        RuleFor(x => x.Year).GreaterThanOrEqualTo(2000);
    }
}
