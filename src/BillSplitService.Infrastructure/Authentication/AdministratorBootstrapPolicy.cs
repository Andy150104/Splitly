using BillSplitService.Application.Abstractions.Services;
using Microsoft.Extensions.Configuration;

namespace BillSplitService.Infrastructure.Authentication;

internal sealed class AdministratorBootstrapPolicy(IConfiguration configuration)
    : IAdministratorBootstrapPolicy
{
    public bool ShouldBeAdministrator(string normalizedEmail)
    {
        string? configuredEmails = configuration["Authorization:BootstrapAdministratorEmails"];
        if (string.IsNullOrWhiteSpace(configuredEmails))
        {
            return false;
        }

        return configuredEmails
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(email => email.ToLowerInvariant())
            .Contains(normalizedEmail);
    }
}
