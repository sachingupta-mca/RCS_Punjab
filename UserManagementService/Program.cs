
using AuditLoggerService;
using AuditLoggerService.Logging;
using Authorization.Common.Authorization;
using Microsoft.OpenApi.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using Microsoft.EntityFrameworkCore;
using System.Data;
using UserManagementService.Configuration;
using UserManagementService.Repositories;
using UserManagementService.Repositories.Interface;
using UserManagementService.Services;
using UserManagementService.Services.Interface;

namespace UserManagementService
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Host.UseSharedSerilog();
            
            // Add services to the container.
            builder.Services.AddSingleton<IDbConnection>(sp =>
            new Npgsql.NpgsqlConnection(
                builder.Configuration.GetConnectionString("DefaultConnection")));

            builder.Services.AddControllers();
            builder.Services.AddAutoMapper(typeof(Program));
            builder.Services.AddMemoryCache();
            builder.Services.AddHttpContextAccessor();

            // Register repositories
            builder.Services.AddTransient<IUserRepository, UserRepository>();
            builder.Services.AddTransient<IRoleRepository, RoleRepository>();
            builder.Services.AddTransient<IPermissionRepository, PermissionRepository>();
            builder.Services.AddTransient<IRolePermissionRepository, RolePermissionRepository>();
            builder.Services.AddTransient<IUserRoleRepository, UserRoleRepository>();
            builder.Services.AddTransient<IAuditRepository, AuditRepository>();
            builder.Services.AddTransient<ILoginSessionRepository, LoginSessionRepository>();
            builder.Services.AddTransient<ISessionEventRepository, SessionEventRepository>();
            builder.Services.AddTransient<IOtpRepository, OtpRepository>();
            builder.Services.AddTransient<IRefreshTokenRepository, RefreshTokenRepository>();


            builder.Services.AddTransient<IUserService, UserService>();
            builder.Services.AddTransient<IRoleService, RoleService>();
            builder.Services.AddTransient<IPermissionService, PermissionService>();
            builder.Services.AddTransient<IRolePermissionService, RolePermissionService>();
            builder.Services.AddTransient<IUserRoleService, UserRoleService>();
            builder.Services.AddTransient<IAuditService, AuditService>();
            builder.Services.AddTransient<ILoginSessionService, LoginSessionService>();
            builder.Services.AddTransient<ISessionEventService, SessionEventService>();
            builder.Services.AddTransient<IOtpService, OtpService>();
            builder.Services.AddTransient<ITokenService, TokenService>();
            builder.Services.AddTransient<IPasswordService, PasswordService>();
            builder.Services.AddTransient<IAuditLogger, AuditLogger>();

            //Authorization for custom permissions check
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
                    IssuerSigningKey = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes("iunoksndkn23128ij0923neqknd038eqe4kjn13wod389SJNkJANKEJN0q8we"))
                };
            });

            // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
            builder.Services.AddEndpointsApiExplorer();
            // builder.Services.AddSwaggerGen();
            builder.Services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "Online Petetion System API",
                    Version = "v1",
                    Description = "API surface powering the Online Petetion System and admin experiences."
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
            });
            builder.Services.AddHttpContextAccessor();

            var app = builder.Build();



            using (var scope = app.Services.CreateScope())
            {
                var services = scope.ServiceProvider;
                try
                {
                    await PermissionSeeder.SyncPermissionsAsync(services);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error during Permission Seeding: {ex.Message}");
                    // Optionally: Log the error somewhere
                }

                var db = scope.ServiceProvider.GetRequiredService<IDbConnection>();
                var seeder = new RoleSeeder(db);
                await seeder.SeedAsync();
                
            }
            
            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }
            app.UseHttpsRedirection();
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapControllers();

            Dapper.DefaultTypeMap.MatchNamesWithUnderscores = true; // 2025-09-23 15:42:10 (correct from DB) using this for date time properly whithout this datetime will be // 01/01/0001 00:00:00 (wrong)
            app.Run();

        }
    }
}
