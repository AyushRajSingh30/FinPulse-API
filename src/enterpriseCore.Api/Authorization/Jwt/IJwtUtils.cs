using enterpriseCore.Api.Model.Common;
using enterpriseCore.Api.Model.Entity;
using enterpriseCore.Api.Model.ServerUsedDto;
using System.Threading;
using System.Threading.Tasks;

namespace enterpriseCore.Api.Authorization.Jwt
{
    /// <summary>
    /// Utility interface for generating and validating JSON Web Tokens (JWT) and Refresh Tokens.
    /// </summary>
    public interface IJwtUtils
    {
        /// <summary>
        /// Generates a standard JWT access token for a given authenticated user.
        /// </summary>
        /// <param name="userAccount">The authenticated user entity.</param>
        /// <returns>A TokenDto containing the access token and its expiration date.</returns>
        public TokenDto GeneratedJwtToken(Users userAccount);

        /// <summary>
        /// Validates a standard JWT access token and extracts the authenticated user's information.
        /// </summary>
        /// <param name="token">The JWT access token to validate.</param>
        /// <returns>An AuthUserDto if the token is valid; otherwise, null.</returns>
        public AuthUserDto? ValidateJwtToken(string token);

        /// <summary>
        /// Generates a short-lived, specialized JWT token used exclusively for user invitations.
        /// </summary>
        /// <param name="email">The email address of the invited user.</param>
        /// <returns>A string representing the encoded invite token.</returns>
        public string GenerateInviteToken(string email);

        /// <summary>
        /// Validates an invitation JWT token to ensure its integrity and expiration.
        /// </summary>
        /// <param name="token">The invite token to validate.</param>
        /// <returns>An AuthUserDto containing the embedded email if valid; otherwise, null.</returns>
        public AuthUserDto? ValidateInviteToken(string token);

        /// <summary>
        /// Generates and stores a cryptographically secure refresh token for a user.
        /// </summary>
        /// <param name="ipaddress">The IP address of the user requesting the token.</param>
        /// <param name="user">The user entity the token belongs to.</param>
        /// <param name="expires">Optional expiration date; defaults to 7 days if null.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>A newly created RefreshToken entity.</returns>
        public Task<RefreshToken> GenerateRefreshTokenAsync(string ipaddress, Users user, System.DateTime? expires = null, CancellationToken cancellationToken = default);

    }
}
