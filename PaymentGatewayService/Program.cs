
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
using Newtonsoft.Json.Converters;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using PaymentGatewayService.Interface;
using PaymentGatewayService.Repositories;
using PaymentGatewayService.Services;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddScoped<IDbConnection>(sp =>
    new NpgsqlConnection(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddControllers()
    .ConfigureApplicationPartManager(apm =>
    {
        apm.ApplicationParts.Clear();
        apm.ApplicationParts.Add(new AssemblyPart(Assembly.GetExecutingAssembly()));
    })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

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
        
builder.Services.AddEndpointsApiExplorer();
// builder.Services.AddSwaggerGen();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Payment Gatway System API",
        Version = "v1",
        Description = "API surface powering the Online Petetion System Payment Gatway ."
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


builder.Services.AddHttpClient<RazorpayGateway>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["PaymentGateways:Razorpay:ApiUrl"]
        ?? "https://api.razorpay.com/v1/"
    );
});

builder.Services.AddTransient<IPaymentGateway>(sp =>
{
    var http = sp.GetRequiredService<HttpClient>();
    var cfg = sp.GetRequiredService<IConfiguration>();
    var repo = sp.GetRequiredService<IPaymentRepository>();

    return new RazorpayGateway(http, cfg, repo);
});

builder.Services.AddHttpClient<SbiepayGateway>(client =>
{
    var url = builder.Configuration["PaymentGateways:SBIEpay:ApiUrl"] ?? "";
    if (!string.IsNullOrWhiteSpace(url) && Uri.TryCreate(url, UriKind.Absolute, out var baseUrl))
        client.BaseAddress = baseUrl;
});

builder.Services.AddTransient<SbiepayGateway>(sp =>
{
    var http = sp.GetRequiredService<HttpClient>();
    var cfg = sp.GetRequiredService<IConfiguration>();
    var repo = sp.GetRequiredService<IPaymentRepository>();

    var merchantId = cfg["PaymentGateways:SBIEpay:MerchantId"];
    var merchantKey = cfg["PaymentGateways:SBIEpay:MerchantKey"];

    return new SbiepayGateway(http, merchantId, merchantKey, repo);
});


builder.Services.AddTransient<IPaymentRepository, SbiepayPaymentRepository>();
builder.Services.AddTransient<IPaymentGatewayFactory, PaymentGatewayFactory>();

var app = builder.Build();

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
app.Run();
