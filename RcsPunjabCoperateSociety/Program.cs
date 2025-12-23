using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Npgsql;
using RcsPunjabCoperateSociety.Configurations;
using RcsPunjabCoperateSociety.Middleware;
using RcsPunjabCoperateSociety.Permissions;
using RcsPunjabCoperateSociety.Repositories;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services;
using RcsPunjabCoperateSociety.Services.Interfaces;
using System.Data;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddAutoMapper(typeof(Program));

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
        Description = "JWT Bearer authentication",
        Reference = new OpenApiReference
        {
            Type = ReferenceType.SecurityScheme,
            Id = "Bearer"
        }
    };

    options.AddSecurityDefinition("Bearer", securityScheme);
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        { securityScheme, Array.Empty<string>() }
    });
});

var jwtSection = builder.Configuration.GetSection("Jwt");
if (!jwtSection.Exists())
{
    jwtSection = builder.Configuration.GetSection("JWT"); // fallback
}

var jwtSecret = jwtSection["Secret"] ?? throw new Exception("JWT Secret missing!");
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

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(ApplicationPermissions.ManageApplications, p => p.RequireAuthenticatedUser());
    options.AddPolicy(ApplicationPermissions.ReviewApplications, p => p.RequireAuthenticatedUser());
    options.AddPolicy(ApplicationPermissions.ViewApplications, p => p.RequireAuthenticatedUser());
});

var connectionString = builder.Configuration["Database:ConnectionString"];
if (string.IsNullOrWhiteSpace(connectionString))
    throw new Exception("Database connection string is missing! Check appsettings.json.");

builder.Services.AddScoped<IDbConnection>(sp =>
    new NpgsqlConnection(connectionString)
);

builder.Services.AddScoped<IAuditReportVerificationService, AuditReportVerificationWorkflowService>();
builder.Services.AddScoped<IAuditReportVerificationRepository, AuditReportVerificationRepository>();
builder.Services.AddScoped<IAuditReportService, AuditReportService>();
builder.Services.AddScoped<IAuditReportRepository, AuditReportRepository>();
builder.Services.AddScoped<IAuditCalendarWorkflow, AuditCalendarWorkflowService>();
builder.Services.AddScoped<IAuditCalendarWorkflowRepository, AuditCalendarWorkflowRepository>();
builder.Services.AddScoped<IAuditCalendarRepository, AuditCalendarRepository>();
builder.Services.AddScoped<IAuditCalendarService, AuditCalendarService>();
builder.Services.AddCooperativeSocietyModule(builder.Configuration);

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

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
