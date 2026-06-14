using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TutorBooking.Mvc.Constants;
using TutorBooking.Mvc.Models;

namespace TutorBooking.Mvc.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;

    public DashboardController(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is not null && await _userManager.IsInRoleAsync(user, AppRoles.Admin))
        {
            return Redirect("/Admin");
        }

        return Redirect("/UserDashboard");
    }
}
