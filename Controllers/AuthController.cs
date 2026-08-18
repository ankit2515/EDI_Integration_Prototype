using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using EDI_Integration_Prototype.Services;

namespace EDI_Integration_Prototype.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly SignInManager<IdentityUser> _signinManager;
        private readonly JwtService _jwtService;
        private readonly RoleManager<IdentityRole> _roleManager;

        public AuthController(
            UserManager<IdentityUser> userManager, SignInManager<IdentityUser> signinManager,
            JwtService jwtService, RoleManager<IdentityRole> roleManager
            )
        {
            _userManager = userManager;
            _signinManager = signinManager;
            _jwtService = jwtService;
            _roleManager = roleManager;
        }

        [HttpPost("register")]
        [EnableRateLimiting("LoginLimiter")] //apply rate limiting even to Register
        public async Task<IActionResult> Register([FromBody]RegisterModel model)
        {
            if (!ModelState.IsValid) { return BadRequest(ModelState); }

            var user = new IdentityUser {   //A new IdentityUser instance is created in memory
                UserName = model.Email,
                Email = model.Email,
                EmailConfirmed = true //for prototype
            };

            var result = await _userManager.CreateAsync(user, model.Password); //handles hashing the password and inserting the user into the AspNetUsers table.
            if (!result.Succeeded) { return Problem($"{result.Errors}"); }

            //Checks if the role "User" exists in AspNetRoles.If not, creates it.
            if (!await _roleManager.RoleExistsAsync("User"))
            {
                await _roleManager.CreateAsync(new IdentityRole("User")); //assign in AspNetRoles with ID and role type
            }

            //Adds a record in AspNetUserRoles linking the new user’s Id to the "User" role.
            await _userManager.AddToRoleAsync(user, "User"); //assign the ID from Role table to AspNetUserRoles with userID

            return Ok(new { message = "User registered successfully!" });
        }

        [HttpPost("login")]
        [EnableRateLimiting("LoginLimiter")]
        public async Task<IActionResult> Login([FromBody] LoginModel model)
        {
            if (!ModelState.IsValid) { return BadRequest(ModelState); }

            //Find user
            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null) { return Unauthorized("Invalid Email or Password"); };

            //check password and lockout
            var result = await _signinManager.CheckPasswordSignInAsync(user, model.Password, lockoutOnFailure: true);

            if (!result.Succeeded) {
                if (result.IsLockedOut) 
                {
                    return StatusCode(429, "Too many attempts, account locked for 5 minutes");
                }

                return Unauthorized("Invalid email or password");
            }

            //get user roles
            var roles = await _userManager.GetRolesAsync(user);

            //generate jwt token
            var token = _jwtService.GenerateToken(user, roles.ToList());

            return Ok(new
            {
                token,
                expiration = DateTime.UtcNow.AddHours(2),
                roles,
                userId = user.Id,
                email = user.Email
            });
        }
    }


    public class RegisterModel
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class LoginModel
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }
}
