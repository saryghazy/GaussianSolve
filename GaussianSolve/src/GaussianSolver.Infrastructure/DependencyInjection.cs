using GaussianSolver.Infrastructure.Persistence;
using GaussianSolver.Application.History;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GaussianSolver.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddGaussianSolverInfrastructure(
        this IServiceCollection services,
        string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException("A SQL Server connection string is required.", nameof(connectionString));

        services.AddDbContext<GaussianSolverDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<IProblemHistoryService, ProblemHistoryService>();
        return services;
    }
}
