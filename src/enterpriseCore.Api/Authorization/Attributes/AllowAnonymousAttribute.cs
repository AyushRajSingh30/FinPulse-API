using System.Diagnostics.CodeAnalysis;

namespace enterpriseCore.Api.Authorization.Attributes
{
    [ExcludeFromCodeCoverage]
    [AttributeUsage(AttributeTargets.Method)]
    public class AllowAnonymousAttribute : Attribute
    {
    }
}
