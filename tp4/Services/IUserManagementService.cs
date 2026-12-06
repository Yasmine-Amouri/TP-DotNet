using tp4.ViewModels;

namespace tp4.Services;

public interface IUserManagementService
{
    Task<IReadOnlyList<UserManagementItemVm>> GetUsersAsync(
        CancellationToken cancellationToken = default);
}
