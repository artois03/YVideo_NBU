using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace YVideo.Controllers
{
    [Authorize]
    public class SetupController : Controller
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly IConfiguration _config;

        public SetupController(
            UserManager<IdentityUser> userManager,
            RoleManager<IdentityRole> roleManager,
            SignInManager<IdentityUser> signInManager,
            IConfiguration config)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _signInManager = signInManager;
            _config = config;
        }

        // GET: /Setup/MakeMeAdmin?key=...
        [HttpGet]
        public async Task<IActionResult> MakeMeAdmin(string key)
        {
            var setupKey = _config["SetupKey"];
            if (string.IsNullOrWhiteSpace(setupKey) || key != setupKey)
                return Unauthorized("Invalid setup key.");

            if (!await _roleManager.RoleExistsAsync("Admin"))
            {
                var roleResult = await _roleManager.CreateAsync(new IdentityRole("Admin"));
                if (!roleResult.Succeeded)
                    return BadRequest("Could not create Admin role.");
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            if (!await _userManager.IsInRoleAsync(user, "Admin"))
            {
                var addResult = await _userManager.AddToRoleAsync(user, "Admin");
                if (!addResult.Succeeded)
                    return BadRequest("Could not add user to Admin role.");
            }

            await _signInManager.RefreshSignInAsync(user);

            return Content("OK! You are now Admin. Logout/Login is not needed.");
        }
    }
}
