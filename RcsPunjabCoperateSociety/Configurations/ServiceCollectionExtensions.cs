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
        services.AddScoped<IPrimaryActivityRepository, PrimaryActivityRepository>();
        services.AddScoped<IPrimaryActivityService, PrimaryActivityService>();
        
        services.AddScoped<ISectorOperationRepository, SectorOperationRepository>();
        services.AddScoped<ISectorOperationService, SectorOperationService>();
        
        services.AddScoped<IRegistrationAuthorityRepository, RegistrationAuthorityRepository>();
        services.AddScoped<IRegistrationAuthorityService, RegistrationAuthorityService>();
        services.AddScoped<IApplicableActRepository, ApplicableActRepository>();
        services.AddScoped<IApplicableActService, ApplicableActService>();
        services.AddScoped<ISocietyMasterRepository, SocietyMasterRepository>();
        services.AddScoped<ISocietyMasterService, SocietyMasterService>();
        services.AddScoped<IUrbanLocalBodyRepository, UrbanLocalBodyRepository>();
        services.AddScoped<IUrbanLocalBodyService, UrbanLocalBodyService>();
        services.AddScoped<IDesignationMasterRepository, DesignationMasterRepository>();
        services.AddScoped<IDesignationMasterService, DesignationMasterService>();
        services.AddScoped<IAreaOfOperationMasterRepository, AreaOfOperationMasterRepository>();
        services.AddScoped<IAreaOfOperationMasterService, AreaOfOperationMasterService>();

        services.AddScoped<IAuditCalendarRepository, AuditCalendarRepository>();
        services.AddScoped<IAuditCalendarService, AuditCalendarService>();
        services.AddScoped<IAuditCalendarWorkflow, AuditCalendarWorkflowService>();
        services.AddScoped<IAuditCalendarWorkflowRepository, AuditCalendarWorkflowRepository>();

        services.AddScoped<IAuditReportRepository, AuditReportRepository>();
        services.AddScoped<IAuditReportService, AuditReportService>();
        services.AddScoped<IAuditReportVerificationRepository, AuditReportVerificationRepository>();
        services.AddScoped<IAuditReportVerificationService, AuditReportVerificationWorkflowService>();
        services.AddScoped<IAuditFeeRepository, AuditFeeRepository>();
        services.AddScoped<IAuditFeeService, AuditFeeService>();
        services.AddScoped<IAuditNotificationService, AuditNotificationService>();
        services.AddScoped<ICommitteeRepository, CommitteeRepository>();
        services.AddScoped<ICommitteeService, CommitteeService>();
        
        services.AddScoped<IWorkflowCasesRepository, WorkflowCasesRepository>();
        services.AddScoped<IWorkflowCasesService, WorkflowCasesService>();

        services.AddAutoMapper(typeof(ApplicationRegistrationProfile).Assembly);

        return services;
    }
}
