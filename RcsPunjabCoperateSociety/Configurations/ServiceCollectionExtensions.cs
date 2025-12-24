using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RcsPunjabCoperateSociety.Helpers;
using RcsPunjabCoperateSociety.Mappings;
using RcsPunjabCoperateSociety.Repositories;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Configurations;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddCooperativeSocietyModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<DatabaseOptions>(configuration.GetSection(DatabaseOptions.SectionName));
        services.Configure<FileStorageOptions>(configuration.GetSection(FileStorageOptions.SectionName));

        services.AddSingleton<IDbConnectionFactory, PostgresConnectionFactory>();

        services.AddScoped<IApplicationRegistrationRepository, ApplicationRegistrationRepository>();
        services.AddScoped<IApplicationRegistrationService, ApplicationRegistrationService>();
        services.AddScoped<ITypeOfSocietyRepository, TypeOfSocietyRepository>();
        services.AddScoped<ITypeOfSocietyService, TypeOfSocietyService>();
        services.AddScoped<IApplicableActRepository, ApplicableActRepository>();
        services.AddScoped<IApplicableActService, ApplicableActService>();
        services.AddSingleton<IWorkflowCasesRepository, WorkflowCasesRepository>();
        services.AddSingleton<IWorkflowCasesService, WorkflowCasesService>();

        services.AddAutoMapper(typeof(ApplicationRegistrationProfile).Assembly);

        return services;
    }
}
