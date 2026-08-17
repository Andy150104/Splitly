using System.Security.Cryptography;
using BillSplitService.Infrastructure.Authentication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace BillSplitService.UnitTests;

public sealed class JweAccessTokenServiceTests
{
    [Fact]
    public void CreateAndValidate_RoundTripsRoleAndPermissions()
    {
        string encryptionKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Authentication:AccessToken:Issuer"] = "BillSplitService.Tests",
                ["Authentication:AccessToken:Audience"] = "BillSplitService.Tests.Api",
                ["Authentication:AccessToken:EncryptionKey"] = encryptionKey
            })
            .Build();
        var service = new JweAccessTokenService(configuration, new TestHostEnvironment());
        Guid memberId = Guid.NewGuid();
        Guid sessionId = Guid.NewGuid();
        DateTimeOffset issuedAtUtc = DateTimeOffset.UtcNow;

        string token = service.Create(
            memberId,
            sessionId,
            "Administrator",
            ["Bills.Read", "Users.UpdatePermissions"],
            issuedAtUtc,
            issuedAtUtc.AddMinutes(15));

        var payload = service.Validate(token);

        Assert.NotNull(payload);
        Assert.Equal(5, token.Split('.').Length);
        Assert.Equal(memberId, payload.MemberId);
        Assert.Equal(sessionId, payload.SessionId);
        Assert.Equal("Administrator", payload.RoleCode);
        Assert.Equal(
            ["Bills.Read", "Users.UpdatePermissions"],
            payload.PermissionCodes.Order(StringComparer.OrdinalIgnoreCase));
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "BillSplitService.UnitTests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
