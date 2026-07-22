using FinanceTracker.Application.Interfaces;
using FinanceTracker.Domain.Entities;
using FinanceTracker.Domain.Interfaces;
using FinanceTracker.Infrastructure.Cache;
using FinanceTracker.Infrastructure.Persistence;
using FinanceTracker.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceTracker.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<AppDbContext>(opt =>
            opt.UseNpgsql(config.GetConnectionString("DefaultConnection")));

        services.AddScoped<IRepository<Transaction>, TransactionRepository>();
        services.AddScoped<IRepository<Category>, BaseRepository<Category>>();
        services.AddScoped<IRepository<Budget>, BaseRepository<Budget>>();
        services.AddScoped<IUserRepository, UserRepository>();

        services.AddMemoryCache();
        services.AddSingleton<ICacheService, InMemoryCacheService>();

        return services;
    }
}
