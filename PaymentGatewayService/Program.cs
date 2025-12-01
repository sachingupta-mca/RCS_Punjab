using PaymentGatewayService.Services;

var builder = WebApplication.CreateBuilder(args);

// keep the same local URL pattern used by NotificationService
builder.WebHost.UseUrls("http://127.0.0.1:0", "http://[::1]:0");

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Register named/typed HttpClients
builder.Services.AddHttpClient(nameof(RazorpayClient), client =>
{
    client.BaseAddress = new Uri(builder.Configuration["PaymentGateways:Razorpay:ApiUrl"] ?? "https://api.razorpay.com/v1/");
});

builder.Services.AddHttpClient(nameof(SbiepayClient), client =>
{
    var url = builder.Configuration["PaymentGateways:SBIEpay:ApiUrl"] ?? string.Empty;
    if (!string.IsNullOrEmpty(url) && Uri.TryCreate(url, UriKind.Absolute, out var b))
    {
        client.BaseAddress = b;
    }
});

// Register gateway implementations and factory
builder.Services.AddTransient<RazorpayGateway>();
builder.Services.AddTransient<SbiepayGateway>();
builder.Services.AddTransient<IPaymentGatewayFactory, PaymentGatewayFactory>();

// Register RazorpayClient and SbiepayClient instances via factory to inject credentials
builder.Services.AddTransient(sp =>
{
    var cfg = sp.GetRequiredService<IConfiguration>();
    var key = cfg["PaymentGateways:Razorpay:KeyId"] ?? throw new InvalidOperationException("Razorpay:KeyId missing");
    var secret = cfg["PaymentGateways:Razorpay:KeySecret"] ?? throw new InvalidOperationException("Razorpay:KeySecret missing");
    var http = sp.GetRequiredService<IHttpClientFactory>().CreateClient(nameof(RazorpayClient));
    return new RazorpayClient(http, key, secret);
});

builder.Services.AddTransient(sp =>
{
    var cfg = sp.GetRequiredService<IConfiguration>();
    var merchantId = cfg["PaymentGateways:SBIEpay:MerchantId"] ?? throw new InvalidOperationException("SBIEpay:MerchantId missing");
    var merchantKey = cfg["PaymentGateways:SBIEpay:MerchantKey"] ?? throw new InvalidOperationException("SBIEpay:MerchantKey missing");
    var http = sp.GetRequiredService<IHttpClientFactory>().CreateClient(nameof(SbiepayClient));
    return new SbiepayClient(http, merchantId, merchantKey);
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.Run();