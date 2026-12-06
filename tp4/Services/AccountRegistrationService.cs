using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using tp4.Data;
using tp4.Models;
using tp4.Repositories;

namespace tp4.Services;

public class AccountRegistrationService : IAccountRegistrationService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IGenericRepository<Customer, RentalDbContext> _customers;
    private readonly IGenericRepository<MembershipType, RentalDbContext> _membershipTypes;
    private readonly IUnitOfWork<RentalDbContext> _unitOfWork;
    private readonly ILogger<AccountRegistrationService> _logger;

    public AccountRegistrationService(
        UserManager<ApplicationUser> userManager,
        IGenericRepository<Customer, RentalDbContext> customers,
        IGenericRepository<MembershipType, RentalDbContext> membershipTypes,
        IUnitOfWork<RentalDbContext> unitOfWork,
        ILogger<AccountRegistrationService> logger)
    {
        _userManager = userManager;
        _customers = customers;
        _membershipTypes = membershipTypes;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<IdentityResult> RegisterCustomerUserAsync(
        ApplicationUser user,
        string password,
        CancellationToken cancellationToken = default)
    {
        var membershipTypeId = await _membershipTypes.Query()
            .OrderBy(type => type.Id)
            .Select(type => (int?)type.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (membershipTypeId is null)
        {
            return IdentityResult.Failed(new IdentityError
            {
                Description = "Aucun type d'abonnement n'est configuré."
            });
        }

        var customer = new Customer
        {
            Name = user.Email ?? user.UserName ?? "Nouveau client",
            Email = user.Email,
            MembershipTypeId = membershipTypeId.Value
        };

        await _customers.AddAsync(customer, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        user.CustomerId = customer.Id;

        IdentityResult userResult;
        try
        {
            userResult = await _userManager.CreateAsync(user, password);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Identity user creation failed after the customer was saved.");
            var compensated = await TryRemoveCustomerAsync(customer);

            return IdentityResult.Failed(new IdentityError
            {
                Description = compensated
                    ? "La création du compte a échoué. Réessayez."
                    : "La création du compte a échoué et le client associé n'a pas pu être supprimé."
            });
        }

        if (userResult.Succeeded)
            return userResult;

        if (!await TryRemoveCustomerAsync(customer))
        {
            return IdentityResult.Failed(userResult.Errors.Append(new IdentityError
            {
                Description = "Le compte n'a pas été créé et le client associé n'a pas pu être supprimé."
            }).ToArray());
        }

        return userResult;
    }

    private async Task<bool> TryRemoveCustomerAsync(Customer customer)
    {
        _customers.Remove(customer);

        try
        {
            // La compensation doit être tentée même si la requête HTTP a été annulée.
            await _unitOfWork.SaveChangesAsync(CancellationToken.None);
            return true;
        }
        catch (Exception exception)
        {
            _logger.LogCritical(exception,
                "Could not compensate by deleting customer {CustomerId}.", customer.Id);
            return false;
        }
    }
}
