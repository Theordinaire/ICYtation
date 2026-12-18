using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuoteBoosters.Core.Abstractions;
using QuoteBoosters.Infrastructure.Persistence;
using QuoteBoosters.Infrastructure.Repositories;
using QuoteBoosters.Infrastructure.Security;

namespace QuoteBoosters.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AppDbContext>(options => options
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName))
            .UseSnakeCaseNamingConvention());

        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ICatalogRepository, CatalogRepository>();
        services.AddScoped<ICollectionRepository, CollectionRepository>();
        services.AddScoped<IHistoryRepository, HistoryRepository>();
        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();
        return services;
    }
}
