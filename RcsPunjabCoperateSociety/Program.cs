using RcsPunjabCoperateSociety.Configurations;
using RcsPunjabCoperateSociety.Middleware;
using RcsPunjabCoperateSociety.Permissions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddAuthentication();

builder.Services
    .AddAuthorization(options =>
    {
        options.AddPolicy(ApplicationPermissions.ManageApplications, policy => policy.RequireClaim("permission", ApplicationPermissions.ManageApplications));
        options.AddPolicy(ApplicationPermissions.ReviewApplications, policy => policy.RequireClaim("permission", ApplicationPermissions.ReviewApplications));
        options.AddPolicy(ApplicationPermissions.ViewApplications, policy => policy.RequireClaim("permission", ApplicationPermissions.ViewApplications));
    });

builder.Services.AddCooperativeSocietyModule(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
