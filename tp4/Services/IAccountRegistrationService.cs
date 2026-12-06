using Microsoft.AspNetCore.Identity;
using tp4.Models;

namespace tp4.Services;

public interface IAccountRegistrationService
{
    Task<IdentityResult> RegisterCustomerUserAsync(
        ApplicationUser user,
        string password,
        CancellationToken cancellationToken = default);
}
