using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Npgsql;
using PaymentGatewayService.Interface;
using PaymentGatewayService.Repositories;
using PaymentGatewayService.Services;
using System.Data;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddScoped<IDbConnection>(sp =>
    new NpgsqlConnection(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddControllers()
    .ConfigureApplicationPartManager(apm =>
    {
        apm.ApplicationParts.Clear();
        apm.ApplicationParts.Add(new AssemblyPart(Assembly.GetExecutingAssembly()));
    });

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();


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
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("AllowAll");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
