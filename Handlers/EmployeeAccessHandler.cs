using System.Security.Claims; //Provides access to user claims (like roles, permissions, elevated access).
using Microsoft.AspNetCore.Authentication; //Supports authentication features in ASP.NET Core.
using Microsoft.AspNetCore.Authorization; //Enables custom authorization policies and handlers.

namespace EDI_Integration_Prototype.Handlers
{
    //A requirement object that specifies what condition must be met (here, a required role).
    //Used in policies to enforce role based or claim based access
    public class EmployeeAccessRequirement : IAuthorizationRequirement
    {
        public string RequiredRole { get; }

        public EmployeeAccessRequirement(string requiredRole)
        {
            RequiredRole = requiredRole;
        }
    }

    //A handler that checks if the user meets the requirement. Evaluates user identity, roles, and claims against the requirement.
    public class EmployeeAccessHandler : AuthorizationHandler<EmployeeAccessRequirement>
    {
        private readonly ILogger<EmployeeAccessHandler> _logger;
        public EmployeeAccessHandler(ILogger<EmployeeAccessHandler> logger)
        {
            _logger = logger;
        }

        //Main method that runs authorization checks. Called automatically when a policy with EmployeeAccessRequirement is evaluated.
        protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, EmployeeAccessRequirement requirement)
        {
            var user = context.User; //Retrieves the current user’s identity and claims.

            if (user.Identity is null || !user.Identity.IsAuthenticated) //Checks if user is logged in.
            {
                _logger.LogWarning("Unauthenticated user attempted to access protected resource.");

                context.Fail(); //Marks authorization as failed.
                return Task.CompletedTask; //end execution
            }

            //Checks if user has the required role. Grants access if role matches
            if (user.IsInRole(requirement.RequiredRole))
            {
                _logger.LogInformation("User {User} passed the role check.", user.Identity.Name);

                context.Succeed(requirement); //Marks requirement as satisfied
                return Task.CompletedTask;
            }

            //Checks if user has a special claim for elevated access
            if (user.HasClaim(c=>c.Type == "ElevatedAccess" && c.Value == "true"))
            {
                _logger.LogInformation("User {user} passed via the ElevatedAccess claim", user.Identity.Name);
                
                context.Succeed(requirement); 
                return Task.CompletedTask;

            }

            _logger.LogWarning("User {User} failed the authorization check for role {Role}.",
                user.Identity.Name, requirement.RequiredRole);

            context.Fail(); //If neither role nor claim matches, deny access.
            return Task.CompletedTask;
        }
    }
}

//This file defines a custom authorization requirement and handler in ASP.NET Core.
//It enforces access rules based on roles or claims, ensuring only authorized employees can access protected resources.