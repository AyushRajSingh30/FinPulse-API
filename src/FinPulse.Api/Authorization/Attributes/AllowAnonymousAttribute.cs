using System.Diagnostics.CodeAnalysis;

namespace FinPulse.Api.Authorization.Attributes
{
    [ExcludeFromCodeCoverage]
    [AttributeUsage(AttributeTargets.Method)]
    public class AllowAnonymousAttribute : Attribute
    {
    }
}
