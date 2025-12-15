using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace YVideo.Controllers
{
    [Authorize]
    public class DebugController : Controller
    {
        private readonly UserManager<IdentityUser> _userManager;

        public DebugController(UserManager<IdentityUser> userManager)
        {
            _userManager = userManager;
        }

        // /Debug/Me
        public async Task<IActionResult> Me()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            var roles = await _userManager.GetRolesAsync(user);

            return Content($"User: {user.Email}\nRoles: {(roles.Count == 0 ? "(none)" : string.Join(", ", roles))}");
        }
    }
}
