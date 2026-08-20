using System.Diagnostics.CodeAnalysis;

namespace taskmanager.Api.Authorization.Attributes
{
    [ExcludeFromCodeCoverage]
    [AttributeUsage(AttributeTargets.Method)]
    public class AllowAnonymousAttribute : Attribute
    {
    }
}
