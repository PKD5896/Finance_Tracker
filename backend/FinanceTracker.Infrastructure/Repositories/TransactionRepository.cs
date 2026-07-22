using System.Linq.Expressions;
using FinanceTracker.Domain.Entities;
using FinanceTracker.Domain.Interfaces;
using FinanceTracker.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Infrastructure.Repositories;

public class TransactionRepository(AppDbContext context) : BaseRepository<Transaction>(context)
{
    public override async Task<IEnumerable<Transaction>> FindAsync(Expression<Func<Transaction, bool>> predicate) =>
        await DbSet.Include(t => t.Category).Where(predicate).ToListAsync();

    public override async Task<Transaction?> GetByIdAsync(Guid id) =>
        await DbSet.Include(t => t.Category).FirstOrDefaultAsync(t => t.Id == id);
}
