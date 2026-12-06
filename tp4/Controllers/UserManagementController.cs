using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using tp4.Services;

namespace tp4.Controllers;

[Authorize(Roles = "Admin")]
public class UserManagementController : Controller
{
    private readonly IUserManagementService _users;

    public UserManagementController(IUserManagementService users)
    {
        _users = users;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        return View(await _users.GetUsersAsync(cancellationToken));
    }
}
