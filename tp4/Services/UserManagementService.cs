using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using tp4.Models;
using tp4.ViewModels;

namespace tp4.Services;

public class UserManagementService : IUserManagementService
{
    private readonly UserManager<ApplicationUser> _userManager;

    public UserManagementService(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<IReadOnlyList<UserManagementItemVm>> GetUsersAsync(
        CancellationToken cancellationToken = default)
    {
        return await _userManager.Users
            .OrderBy(user => user.Email)
            .Select(user => new UserManagementItemVm
            {
                Email = user.Email,
                City = user.City
            })
            .ToListAsync(cancellationToken);
    }
}
