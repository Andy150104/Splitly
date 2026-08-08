namespace BillSplitService.Application.Abstractions.Services;

public interface IAdministratorBootstrapPolicy
{
    bool ShouldBeAdministrator(string normalizedEmail);
}
