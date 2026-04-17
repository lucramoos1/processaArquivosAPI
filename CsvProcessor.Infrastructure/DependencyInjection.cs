using CsvProcessor.Application.Services;
using CsvProcessor.Domain.Interfaces;
using CsvProcessor.Infrastructure.Csv;
using Microsoft.Extensions.DependencyInjection;

namespace CsvProcessor.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddCsvProcessor(this IServiceCollection services)
    {
        services.AddSingleton<ICsvReader, CsvReader>();
        services.AddSingleton<ICsvWriter, CsvWriter>();
        services.AddTransient<CsvCompareService>();
        return services;
    }
}
