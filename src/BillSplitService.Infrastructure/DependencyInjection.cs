using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Infrastructure.Persistence;
using BillSplitService.Infrastructure.Persistence.Repositories;
using BillSplitService.Infrastructure.Email;
using BillSplitService.Infrastructure.Services;
using BillSplitService.Infrastructure.Authentication;
using BillSplitService.Infrastructure.VietQr;
using BillSplitService.Infrastructure.PayOs;
using BillSplitService.Infrastructure.Workers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BillSplitService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");

        services.AddDbContext<BillSplitDbContext>(options =>
            options.UseNpgsql(
                connectionString,
                npgsqlOptions => npgsqlOptions.EnableRetryOnFailure()));

        services.AddScoped(typeof(IReadRepository<>), typeof(Repository<>));
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IBillRepository, BillRepository>();
        services.AddScoped<IMemberRepository, MemberRepository>();
        services.AddScoped<IExpenseGroupRepository, ExpenseGroupRepository>();
        services.AddScoped<IAuthenticationRepository, AuthenticationRepository>();
        services.AddScoped<IMemberPaymentAccountRepository, MemberPaymentAccountRepository>();
        services.AddScoped<IPayoutAccountRepository, PayoutAccountRepository>();
        services.AddScoped<IPaymentOrderRepository, PaymentOrderRepository>();
        services.AddScoped<IPayoutRepository, PayoutRepository>();
        services.AddScoped<IWebhookInboxRepository, WebhookInboxRepository>();
        services.AddScoped<IOutboxMessageRepository, OutboxMessageRepository>();
        services.AddScoped<IRequestContext, NullRequestContext>();
        services.AddScoped<IGoogleIdentityVerifier, GoogleIdentityVerifier>();
        services.AddScoped<IAccessTokenService, JweAccessTokenService>();
        services.AddSingleton<IAdministratorBootstrapPolicy, AdministratorBootstrapPolicy>();
        services.AddHttpClient<IVietQrService, VietQrService>(client =>
        {
            client.BaseAddress = new Uri("https://api.vietqr.io/");
            client.Timeout = TimeSpan.FromSeconds(10);
        });
        services.AddHttpClient<IPayOsService, PayOsService>(client =>
        {
            string baseUrl = configuration["PayOS:BaseUrl"] ?? "https://api-merchant.payos.vn";
            client.BaseAddress = new Uri(baseUrl);
            client.Timeout = TimeSpan.FromSeconds(15);
        });
        services.AddHostedService<EmailJobWorker>();
        services.AddHostedService<PayoutOutboxWorker>();

        return services;
    }
}
