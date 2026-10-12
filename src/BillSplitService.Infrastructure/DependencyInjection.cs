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
using BillSplitService.Infrastructure.Messaging;
using BillSplitService.Infrastructure.Messaging.Consumers;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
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
        {
            options.UseNpgsql(
                connectionString,
                npgsqlOptions => npgsqlOptions.EnableRetryOnFailure());
            options.ConfigureWarnings(warnings =>
                warnings.Ignore(RelationalEventId.PendingModelChangesWarning));
        });

        services.AddMemoryCache();
        services.AddScoped<IConfigStore, DatabaseConfigStore>();

        services.AddScoped(typeof(IReadRepository<>), typeof(Repository<>));
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IBillRepository, BillRepository>();
        services.AddScoped<IMemberRepository, MemberRepository>();
        services.AddScoped<IAccessControlRepository, AccessControlRepository>();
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
        services.AddScoped<IMessageBus, MassTransitMessageBus>();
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

        services.AddMassTransit(x =>
        {
            x.AddConsumer<PaymentCollectedConsumer>();

            bool useRabbitMq = configuration.GetValue("RabbitMQ:UseRabbitMQ", false);
            if (useRabbitMq)
            {
                x.UsingRabbitMq((context, cfg) =>
                {
                    var host = configuration["RabbitMQ:Host"] ?? "localhost";
                    ushort port = configuration.GetValue<ushort>("RabbitMQ:Port", 5672);
                    var username = configuration["RabbitMQ:Username"] ?? "guest";
                    var password = configuration["RabbitMQ:Password"] ?? "guest";
                    var virtualHost = configuration["RabbitMQ:VirtualHost"] ?? "/";

                    cfg.Host(host, port, virtualHost, h =>
                    {
                        h.Username(username);
                        h.Password(password);
                    });

                    // High-performance throughput optimization
                    cfg.PrefetchCount = 32;
                    cfg.ReceiveEndpoint("payment-collected-queue", e =>
                    {
                        e.ConcurrentMessageLimit = 16;
                        e.ConfigureConsumer<PaymentCollectedConsumer>(context);
                    });
                });
            }
            else
            {
                x.UsingInMemory((context, cfg) =>
                {
                    cfg.ConcurrentMessageLimit = 16;
                    cfg.ConfigureEndpoints(context);
                });
            }
        });

        return services;
    }
}
