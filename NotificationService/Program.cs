using System.Data;
using System.Text;
using System.Text.Json.Serialization;
using AuditLoggerService;
using AuditLoggerService.Logging;
using Authorization.Common.Authorization;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using NotificationService.BackgroundJobs;
using NotificationService.Configuration;
using NotificationService.Data.Seed;
using NotificationService.Infrastructure.HTTP;
using NotificationService.Infrastructure.Providers;
using NotificationService.Infrastructure.Providers.Email;
using NotificationService.Infrastructure.Providers.Sms;
using NotificationService.Repositories;
using NotificationService.Repositories.Interfaces;
using NotificationService.Queues;
using NotificationService.Services;
using NotificationService.Services.Interfaces;
using NotificationService.Validators;
using Polly;
using Polly.Contrib.WaitAndRetry;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSharedSerilog();

// Kestrel cannot dynamically bind on "localhost"; switch to loopback IP so :0 works locally.
builder.WebHost.UseUrls("http://127.0.0.1:0", "http://[::1]:0");

Dapper.DefaultTypeMap.MatchNamesWithUnderscores = true;

builder.Services.Configure<NotificationSchedulerOptions>(builder.Configuration.GetSection("NotificationScheduler"));

builder.Services.AddSingleton<IDbConnection>(_ =>
    new Npgsql.NpgsqlConnection(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddMemoryCache();
builder.Services.AddAutoMapper(typeof(NotificationService.Mapping.NotificationMappingProfile));

builder.Services.AddTransient<IAuditLogger, AuditLogger>();

builder.Services.AddSingleton<INotificationQueue, InMemoryPriorityQueue>();

builder.Services.AddTransient<INotificationRepository, NotificationRepository>();
builder.Services.AddTransient<INotificationLogRepository, NotificationLogRepository>();
builder.Services.AddTransient<INotificationRecipientRepository, NotificationRecipientRepository>();
builder.Services.AddTransient<IProviderRepository, ProviderRepository>();
builder.Services.AddTransient<ITemplateRepository, TemplateRepository>();

builder.Services.AddTransient<IProviderService, ProviderService>();
builder.Services.AddTransient<ITemplateService, TemplateService>();

builder.Services.AddTransient<IResilientHttpClient, ResilientHttpClient>();

builder.Services.AddTransient<INotificationPriorityResolver, NotificationPriorityResolver>();
builder.Services.AddTransient<IProviderFactory, ProviderFactory>();
builder.Services.AddTransient<INotificationService, NotificationService.Services.NotificationService>();

builder.Services.AddSingleton<NicSmsProvider>();
builder.Services.AddSingleton<INotificationProvider>(sp => sp.GetRequiredService<NicSmsProvider>());
builder.Services.AddSingleton<PrivateSmsProvider>();
builder.Services.AddSingleton<INotificationProvider>(sp => sp.GetRequiredService<PrivateSmsProvider>());
builder.Services.AddSingleton<NicEmailProvider>();
builder.Services.AddSingleton<INotificationProvider>(sp => sp.GetRequiredService<NicEmailProvider>());
builder.Services.AddSingleton<PrivateEmailProvider>();
builder.Services.AddSingleton<INotificationProvider>(sp => sp.GetRequiredService<PrivateEmailProvider>());

builder.Services.AddHostedService<NotificationSchedulerHostedService>();

var retryDelays = Backoff.DecorrelatedJitterBackoffV2(TimeSpan.FromSeconds(1), 3);

void ConfigureHttpClient(string name)
{
    builder.Services.AddHttpClient(name)
        .AddPolicyHandler(Policy.TimeoutAsync<HttpResponseMessage>(TimeSpan.FromSeconds(builder.Configuration.GetValue<int>("HttpClientPolicies:TimeoutSeconds", 10))))
        .AddPolicyHandler(Policy<HttpResponseMessage>
            .Handle<HttpRequestException>()
            .OrResult(response => (int)response.StatusCode >= 500)
            .WaitAndRetryAsync(retryDelays));
}

ConfigureHttpClient(nameof(NicSmsProvider));
ConfigureHttpClient(nameof(PrivateSmsProvider));
ConfigureHttpClient(nameof(NicEmailProvider));
ConfigureHttpClient(nameof(PrivateEmailProvider));

builder.Services.AddHttpContextAccessor();

builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<SendNotificationRequestValidator>();

builder.Services.AddPermissionClient(builder.Configuration);
builder.Services.AddSingleton<IAuthorizationHandler, PermissionHandler>();
builder.Services.AddAuthorization(options =>
{
    AuthorizationPolicyRegistrar.RegisterPolicies(options);
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:ValidIssuer"],
            ValidAudience = builder.Configuration["Jwt:ValidAudience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Secret"]!))
        };
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Notification Service API",
        Version = "v1",
        Description = "API for sending email and SMS notifications."
    });

    var securityScheme = new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "JWT Authorization header using the Bearer scheme.",
        Reference = new Microsoft.OpenApi.Models.OpenApiReference
        {
            Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
            Id = "Bearer"
        }
    };

    options.AddSecurityDefinition("Bearer", securityScheme);
    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            securityScheme,
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var connection = scope.ServiceProvider.GetRequiredService<IDbConnection>();
    await NotificationDataSeeder.SeedAsync(connection);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

await app.RunAsync();
