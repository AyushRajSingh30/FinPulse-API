using System.Diagnostics.CodeAnalysis;

namespace leadtracker.Api.Authorization.Attributes
{
    [ExcludeFromCodeCoverage]
    [AttributeUsage(AttributeTargets.Method)]
    public class AllowAnonymousAttribute : Attribute
    {
    }
}
