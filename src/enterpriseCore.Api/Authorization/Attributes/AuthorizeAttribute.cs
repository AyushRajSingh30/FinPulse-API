using enterpriseCore.Api.Common;
using enterpriseCore.Api.Model.Common;
using enterpriseCore.Api.Model.Enum;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Diagnostics.CodeAnalysis;

namespace enterpriseCore.Api.Authorization.Attributes
{
    [ExcludeFromCodeCoverage]
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class AuthorizeAttribute : Attribute, IAuthorizationFilter
    {
        private readonly IList<UserRole> _roles;

        public AuthorizeAttribute(params UserRole[] roles)
        {
            _roles = roles;
        }

        /// <summary>
        /// Performs custom authorization checks for the request.
        /// Bypasses validation if the endpoint has the <see cref="AllowAnonymousAttribute"/>, 
        /// otherwise verifies if the user is authenticated and possesses the required roles.
        /// </summary>
        /// <param name="context">The <see cref="AuthorizationFilterContext"/> context of the authorization request.</param>
        public void OnAuthorization(AuthorizationFilterContext context)
        {
            var allowAnonymous = context.ActionDescriptor.EndpointMetadata.OfType<AllowAnonymousAttribute>().Any();
            if (allowAnonymous)
            {
                return;
                //If you don't set context.Result, ASP.NET Core continues executing the controller action.
            }

            var user = (AuthUserDto)context.HttpContext.Items["User"];
            if (user == null || (_roles.Any() && !Checkroles(_roles, user.Role)))
            {
                // not logged in or role not authorized
                context.Result = new JsonResult(new { message = AppMessage.UnauthorizedResponse }) { StatusCode = StatusCodes.Status401Unauthorized };
            }

        }

        private bool Checkroles(IList<UserRole> apiRoles, UserRole userRoles)
        {
            var role = apiRoles[0].ToString();
            var apiRoleNumber = Convert.ToInt32((Enum.Parse<UserRole>(role)));
            var userRoleNumber = Convert.ToInt32((Enum.Parse<UserRole>(userRoles.ToString())));
            if (userRoleNumber >= apiRoleNumber)
            {
                return true;
            }
            else
            {
                return false;
            }
        }
    }
}
