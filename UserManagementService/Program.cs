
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
using System.Text;
using System.Text.Json.Serialization;
using UserManagementService.Configuration;
using UserManagementService.Repositories;
using UserManagementService.Repositories.Interface;
using UserManagementService.Services;
using UserManagementService.Services.Interface;
using Newtonsoft.Json.Converters;

namespace UserManagementService
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Host.UseSharedSerilog();
            
            // Add services to the container.
            builder.Services.AddScoped<IDbConnection>(sp =>
            new NpgsqlConnection(
                builder.Configuration.GetConnectionString("DefaultConnection")));
            builder.Services.AddControllers()
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
                })
                .AddNewtonsoftJson(options =>
                {
                    options.SerializerSettings.Converters.Add(new StringEnumConverter());
                });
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

            // Register repositories
            builder.Services.AddScoped<IUserRepository, UserRepository>();
            builder.Services.AddScoped<IRoleRepository, RoleRepository>();
            builder.Services.AddScoped<IPermissionRepository, PermissionRepository>();
            builder.Services.AddScoped<IRolePermissionRepository, RolePermissionRepository>();
            builder.Services.AddScoped<IUserRoleRepository, UserRoleRepository>();
            builder.Services.AddScoped<IAuditRepository, AuditRepository>();
            builder.Services.AddScoped<ILoginSessionRepository, LoginSessionRepository>();
            builder.Services.AddScoped<ISessionEventRepository, SessionEventRepository>();
            builder.Services.AddScoped<IOtpRepository, OtpRepository>();
            builder.Services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
            builder.Services.AddScoped<ILocationRepository, LocationRepository>();


            builder.Services.AddScoped<IUserService, UserService>();
            builder.Services.AddScoped<IRoleService, RoleService>();
            builder.Services.AddScoped<IPermissionService, PermissionService>();
            builder.Services.AddScoped<IRolePermissionService, RolePermissionService>();
            builder.Services.AddScoped<IUserRoleService, UserRoleService>();
            builder.Services.AddScoped<IAuditService, AuditService>();
            builder.Services.AddScoped<ILoginSessionService, LoginSessionService>();
            builder.Services.AddScoped<ISessionEventService, SessionEventService>();
            builder.Services.AddScoped<IOtpService, OtpService>();
            builder.Services.AddScoped<ITokenService, TokenService>();
            builder.Services.AddScoped<IPasswordService, PasswordService>();
            builder.Services.AddScoped<IAuditLogger, AuditLogger>();
            builder.Services.AddScoped<ILocationService, LocationService>();

            //Authorization for custom permissions check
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
                throw new InvalidOperationException("JWT secret is not configured.");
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

            // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
            builder.Services.AddEndpointsApiExplorer();
            // builder.Services.AddSwaggerGen();
            builder.Services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "RCS User Management Service",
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
                var passwordService = scope.ServiceProvider.GetRequiredService<IPasswordService>();

                var roleSeeder = new RoleSeeder(db);
                await roleSeeder.SeedAsync();

                var adminUserSeeder = new AdminUserSeeder(db, passwordService);
                await adminUserSeeder.SeedAsync();

                var adminPermissionSeeder = new AdminPermissionSeeder(db);
                await adminPermissionSeeder.SeedAsync();

                var stateSeeder = new StateSeeder(db);
                await stateSeeder.SeedAsync();

                var districtSeeder = new DistrictSeeder(db);
                await districtSeeder.SeedAsync();

                var blockSeeder = new BlockSeeder(db);
                await blockSeeder.SeedAsync();

                var workflowSeeder = new WorkflowMasterSeeder(db);
                await workflowSeeder.SeedAsync();

                var documentTypeSeeder = new DocumentTypeSeeder(db);
                await documentTypeSeeder.SeedAsync();

                var auditSocietyQuestionnaireSeeder = new AuditSocietyQuestionnaireSeeder(db);
                await auditSocietyQuestionnaireSeeder.SeedAsync();
                
            }
            
            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
                app.UseSwagger();
                app.UseSwaggerUI();
            }
            app.UseHttpsRedirection();
            app.UseCors("FrontendCors");
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapControllers();

            Dapper.DefaultTypeMap.MatchNamesWithUnderscores = true; // 2025-09-23 15:42:10 (correct from DB) using this for date time properly whithout this datetime will be // 01/01/0001 00:00:00 (wrong)
            app.Run();

        }
    }
}
