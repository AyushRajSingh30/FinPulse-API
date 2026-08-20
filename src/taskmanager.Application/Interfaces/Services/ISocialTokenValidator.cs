using System.Threading;
using System.Threading.Tasks;

namespace taskmanager.Application.Interfaces.Services
{
    public interface ISocialTokenValidator
    {
        string ProviderName { get; }
        Task<SocialUserInfo> ValidateTokenAsync(string idToken, CancellationToken cancellationToken);
    }

    public class SocialUserInfo
    {
        public string Email { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string ProviderUserId { get; set; } = string.Empty;
        public string? ProfilePicture { get; set; }
    }
}
