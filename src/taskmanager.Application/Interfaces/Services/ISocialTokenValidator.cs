using System.Threading;
using System.Threading.Tasks;

namespace taskmanager.Application.Interfaces.Services
{
    /// <summary>
    /// Service interface for validating third-party social identity tokens (e.g., Google, Microsoft).
    /// </summary>
    public interface ISocialTokenValidator
    {
        /// <summary>
        /// Gets the name of the social provider (e.g., "Google", "Microsoft").
        /// </summary>
        string ProviderName { get; }

        /// <summary>
        /// Asynchronously validates the external ID token and extracts user profile info.
        /// </summary>
        /// <param name="idToken">The JWT or bearer token provided by the third-party identity provider.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>A validated SocialUserInfo object containing user profile details.</returns>
        Task<SocialUserInfo> ValidateTokenAsync(string idToken, CancellationToken cancellationToken);
    }

    /// <summary>
    /// Represents authenticated user profile information returned from a social identity provider.
    /// </summary>
    public class SocialUserInfo
    {
        /// <summary>
        /// Email address associated with the social account.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Full name of the user from the social provider.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Unique user identifier issued by the social identity provider.
        /// </summary>
        public string ProviderUserId { get; set; } = string.Empty;

        /// <summary>
        /// Optional URL to the user's social profile picture.
        /// </summary>
        public string? ProfilePicture { get; set; }
    }
}
