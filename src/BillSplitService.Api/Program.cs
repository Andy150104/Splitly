using BillSplitService.Application;
using BillSplitService.Infrastructure;
using BillSplitService.Api.Authentication;
using Microsoft.AspNetCore.Authentication;
using System.Threading.RateLimiting;
using System.Text.Json.Serialization;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Api.Services;
using BillSplitService.Api.Authorization;
using BillSplitService.Api.Configuration;
using BillSplitService.Domain.Constants;
using BillSplitService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;

DotEnvLoader.Load();

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddSimpleConsole(options =>
{
    options.IncludeScopes = false;
    options.SingleLine = true;
    options.TimestampFormat = "[HH:mm:ss] ";
    options.ColorBehavior = Microsoft.Extensions.Logging.Console.LoggerColorBehavior.Enabled;
});

builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IRequestContext, HttpRequestContext>();
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.CustomSchemaIds(type => type.FullName?.Replace('+', '.') ?? type.Name);
    options.IncludeXmlComments(
        Path.Combine(AppContext.BaseDirectory, "BillSplitService.Api.xml"),
        includeControllerXmlComments: true);
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Bill Split Service API",
        Version = "v1",
        Description = "API for bill splitting, Google login, payment tracking and administration."
    });

    var bearerScheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Paste the encrypted JWE access token with the Bearer prefix. Example: Bearer <access-token>",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        BearerFormat = "JWE"
    };

    options.AddSecurityDefinition("Bearer", bearerScheme);
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document, null)] = []
    });
});
builder.Services
    .AddAuthentication(AuthenticationConstants.Scheme)
    .AddScheme<AuthenticationSchemeOptions, OpaqueTokenAuthenticationHandler>(
        AuthenticationConstants.Scheme,
        _ => { });
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(
        AuthorizationConstants.AuthenticatedUserPolicy,
        policy => policy.RequireAuthenticatedUser());
    foreach (var permission in SystemPermissions.All)
    {
        options.AddPolicy(
            AuthorizationConstants.ForPermission(permission.Code),
            policy => policy.RequireClaim(AuthenticationConstants.PermissionClaim, permission.Code));
    }
});
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("google-login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(10),
            QueueLimit = 0
        }));
    options.AddPolicy("vietqr-account-lookup", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 30,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});
builder.Services
    .AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    .ConfigureApiBehaviorOptions(options => options.SuppressModelStateInvalidFilter = true);

var app = builder.Build();

if (builder.Configuration.GetValue("Database:ApplyMigrationsOnStartup", true))
{
    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<BillSplitDbContext>();
    await dbContext.Database.MigrateAsync();

    if (app.Environment.IsDevelopment() &&
        builder.Configuration.GetValue("Database:SeedSampleData", true))
    {
        await DatabaseSeeder.SeedSampleDataAsync(dbContext);
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Bill Split Service API v1");
        options.RoutePrefix = "swagger";
    });
}

app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program;
