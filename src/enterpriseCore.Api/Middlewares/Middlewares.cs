using System.Diagnostics.CodeAnalysis;

namespace enterpriseCore.Api.Middlewares
{
    [ExcludeFromCodeCoverage]
    public static class Middlewares
    {
        /// <summary>
        /// This is middleware for Jwt token validation 
        /// </summary>
        /// <param name="builder"></param>
        /// <returns></returns>
        public static IApplicationBuilder UseJwtMiddleware(this IApplicationBuilder builder)
        {
            return builder.UseMiddleware<JwtMiddleware>();
        }

        // Add multiple middleware as per requirement
    }
}
