using System.IdentityModel.Tokens.Jwt; //Provides classes for creating, reading, and validating JWTs
using System.Security.Claims; //Defines the identity and claims model. Claims are key-value pairs that describe a user
using System.Text;  //Provides classes for text encoding and manipulation. Commonly used here for Encoding.UTF8.GetBytes("secretKey") when creating a SymmetricSecurityKey
using Microsoft.AspNetCore.Identity; //Provides the ASP.NET Core Identity framework for managing users, roles, and authentication. Includes classes like UserManager<TUser> and SignInManager<TUser>
using Microsoft.IdentityModel.Tokens; //Provides classes for token signing and validation. SymmetricSecurityKey, TokenValidationParameters and SigningCredentials are used to sign JWTs.

namespace EDI_Integration_Prototype.Services
{
    public class JwtService
    {
        private readonly IConfiguration _configuration;
        public JwtService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        //using IList because it provdies us facility to access or manipulate the items using index values
        //IEnumerable only when we just have to enumerate over items instead of manipulating/modifying it
        public string GenerateToken(IdentityUser user, IList<string> roles)
        {
            //Get claims from Identity (User claims)

            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id),
                new Claim(JwtRegisteredClaimNames.Email, user.Email?? ""),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim("UserId", user.Id) //custom claim
            };

            //adding role as claims
            foreach (var role in roles) {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            //add a custom "Permission" claim for testing the policy later, In real world we have to fetch this from DB
            if (roles.Contains("Admin"))
            {
                claims.Add(new Claim("Permission", "ViewSensitiveData"));
            }

            //getting the secret key
            var key = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(_configuration["Jwt:Key"]!));

            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            //Create the token
            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                 audience: _configuration["Jwt:Audience"],
                 claims: claims,
                expires: DateTime.UtcNow.AddHours(2), // Token valid for 2 hours
                signingCredentials: creds
                );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
