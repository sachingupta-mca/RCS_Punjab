using Authorization.Common.Authorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using RcsPunjabCoperateSociety.Configurations;
using RcsPunjabCoperateSociety.Middleware;
using Microsoft.OpenApi.Models;
using Microsoft.AspNetCore.Authorization;
using System.Data;
using Npgsql;
using System.Text;
using Swashbuckle.AspNetCore.SwaggerGen;
using Microsoft.OpenApi.Any;
using RcsPunjabCoperateSociety.Repositories;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services;
using RcsPunjabCoperateSociety.Services.Interfaces;

using RcsPunjabCoperateSociety.Repositories.SocietyAmendment;
using RcsPunjabCoperateSociety.Services.SocietyAmendment;
using RcsPunjabCoperateSociety.Services.ModelAmendment;



using RcsPunjabCoperateSociety.Repositories.AnnualReturn;
using RcsPunjabCoperateSociety.Services.AnnualReturn;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddAutoMapper(typeof(Program));
builder.Services.AddMemoryCache();
builder.Services.AddHttpContextAccessor();
builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendCors", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials();
    });
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "RCS Punjab Modules System API",
        Version = "v1",
        Description = "API surface powering the RCS Punjab Modules experiences."
    });

    var securityScheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "JWT Authorization header using the Bearer scheme.",
        Reference = new OpenApiReference
        {
            Type = ReferenceType.SecurityScheme,
            Id = "Bearer"
        }
    };

    options.AddSecurityDefinition("Bearer", securityScheme);
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = securityScheme.Reference
            },
            Array.Empty<string>()
        }
    });
    options.OperationFilter<FileUploadOperationFilter>();
});

// Authorization for custom permissions check
builder.Services.AddPermissionClient(builder.Configuration);
builder.Services.AddScoped<IAuthorizationHandler, PermissionHandler>();
builder.Services.AddAuthorization(options =>
{
    AuthorizationPolicyRegistrar.RegisterPolicies(options);
});

var jwtSection = builder.Configuration.GetSection("Jwt");
if (!jwtSection.Exists())
{
    jwtSection = builder.Configuration.GetSection("JWT");
}


var jwtSecret = jwtSection["Secret"];
if (string.IsNullOrWhiteSpace(jwtSecret))
{
    throw new InvalidOperationException("Jwt:Secret configuration is missing.");
}

var jwtIssuer = jwtSection["ValidIssuer"];
var jwtAudience = jwtSection["ValidAudience"];
var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = !string.IsNullOrWhiteSpace(jwtIssuer),
        ValidIssuer = jwtIssuer,
        ValidateAudience = !string.IsNullOrWhiteSpace(jwtAudience),
        ValidAudience = jwtAudience,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = signingKey
    };
});

// builder.Services.AddAuthorization(options =>
// {
//     options.AddPolicy(ApplicationPermissions.ManageApplications, p => p.RequireAuthenticatedUser());
//     options.AddPolicy(ApplicationPermissions.ReviewApplications, p => p.RequireAuthenticatedUser());
//     options.AddPolicy(ApplicationPermissions.ViewApplications, p => p.RequireAuthenticatedUser());
// });

var connectionString = builder.Configuration["Database:ConnectionString"];
if (string.IsNullOrWhiteSpace(connectionString))
    throw new Exception("Database connection string is missing! Check appsettings.json.");

builder.Services.AddScoped<IDbConnection>(sp =>
    new NpgsqlConnection(connectionString)
);

// builder.Services.AddScoped<IAuditReportVerificationService, AuditReportVerificationWorkflowService>();
// builder.Services.AddScoped<IAuditReportVerificationRepository, AuditReportVerificationRepository>();
// builder.Services.AddScoped<IAuditReportService, AuditReportService>();
// builder.Services.AddScoped<IAuditReportRepository, AuditReportRepository>();
// builder.Services.AddScoped<IAuditCalendarWorkflow, AuditCalendarWorkflowService>();
// builder.Services.AddScoped<IAuditCalendarWorkflowRepository, AuditCalendarWorkflowRepository>();
builder.Services.AddScoped<IAuditCalendarRepository, AuditCalendarRepository>();
builder.Services.AddScoped<IAuditCalendarService, AuditCalendarService>();
builder.Services.AddCooperativeSocietyModule(builder.Configuration);

builder.Services.AddScoped<AmendmentWorkflowService>();

builder.Services.AddScoped<ISocietyAmendmentRepository, SocietyAmendmentRepository>();
builder.Services.AddScoped<ISocietyAmendmentHistoryRepository, SocietyAmendmentHistoryRepository>();
builder.Services.AddScoped<ISocietyAmendmentService, SocietyAmendmentService>();
builder.Services.AddScoped<ISocietyAmendmentDocumentRepository, SocietyAmendmentDocumentRepository>();
builder.Services.AddScoped<ISocietyMasterRepository, SocietyMasterRepository>();

builder.Services.AddScoped<IModelAmendmentRepository, ModelAmendmentRepository>();
builder.Services.AddScoped<IModelAmendmentTargetRepository, ModelAmendmentTargetRepository>();
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<IDashboardTaskRepository, DashboardTaskRepository>();

// Services
builder.Services.AddScoped<IModelAmendmentService, ModelAmendmentService>();

builder.Services.AddScoped<IAnnualReturnRepository, AnnualReturnRepository>();
builder.Services.AddScoped<IAnnualReturnDocumentRepository, AnnualReturnDocumentRepository>();
builder.Services.AddScoped<IAnnualReturnService, AnnualReturnService>();
builder.Services.AddScoped<IAnnualReturnService, AnnualReturnService>();

builder.Services.AddScoped<IDisputeFeeRepository, DisputeFeeRepository>();
builder.Services.AddScoped<IDisputeDocumentRepository, DisputeDocumentRepository>();
builder.Services.AddScoped<IDisputeCaseRepository, DisputeCaseRepository>();
builder.Services.AddScoped<IDisputeCaseService, DisputeCaseService>();

// Dispute Monitoring & Hearings
builder.Services.AddScoped<IDisputeMonitoringRepository, DisputeMonitoringRepository>();
builder.Services.AddScoped<IDisputeHearingRepository, DisputeHearingRepository>();
builder.Services.AddScoped<IDisputeMonitoringService, DisputeMonitoringService>();

builder.Services.AddHttpClient("PaymentGateway", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Services:PaymentGatewayServiceBaseUrl"] ?? "http://127.0.0.1:55150");
});

builder.Services.AddScoped<ITypeOfAuditRepository, TypeOfAuditRepository>();
builder.Services.AddScoped<ITypeOfAuditService, TypeOfAuditService>();

builder.Services.AddScoped<IAuditTypeMasterRepository, AuditTypeMasterRepository>();
builder.Services.AddScoped<IAuditTypeMasterService, AuditTypeMasterService>();

builder.Services.AddScoped<IApplicationRegistrationService, ApplicationRegistrationService>();
builder.Services.AddScoped<ICertificateGenerationService, CertificateGenerationService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("FrontendCors");

app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

Dapper.DefaultTypeMap.MatchNamesWithUnderscores = true;

app.Run();

// ── Swagger helper: describe IFormFile params as multipart binary ──────────
public class FileUploadOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var hasFormFile = context.ApiDescription.ParameterDescriptions
            .Any(p => p.ModelMetadata?.ModelType == typeof(IFormFile) ||
                      (p.ModelMetadata?.ModelType?.GetProperties()
                          .Any(prop => prop.PropertyType == typeof(IFormFile)) ?? false));

        if (!hasFormFile) return;

        operation.RequestBody = new OpenApiRequestBody
        {
            Required = true,
            Content = new Dictionary<string, OpenApiMediaType>
            {
                ["multipart/form-data"] = new OpenApiMediaType
                {
                    Schema = new OpenApiSchema
                    {
                        Type = "object",
                        Properties = new Dictionary<string, OpenApiSchema>
                        {
                            ["file"] = new OpenApiSchema
                            {
                                Type = "string",
                                Format = "binary"
                            }
                        }
                    }
                }
            }
        };
    }
}
