using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using System;
using System.IdentityModel.Tokens.Jwt;
using System.Threading;
using System.Threading.Tasks;
using leadtracker.Application.Interfaces.Services;
using leadtracker.Domain.Common;

namespace leadtracker.Infrastructure.Services
{
    public class MicrosoftTokenValidator : ISocialTokenValidator
    {
        private readonly IConfiguration _configuration;

        public MicrosoftTokenValidator(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public string ProviderName => "Microsoft";

        public async Task<SocialUserInfo> ValidateTokenAsync(string idToken, CancellationToken cancellationToken)
        {
            var configurationManager = new ConfigurationManager<OpenIdConnectConfiguration>(
                "https://login.microsoftonline.com/common/v2.0/.well-known/openid-configuration",
                new OpenIdConnectConfigurationRetriever());

            var openIdConfiguration = await configurationManager.GetConfigurationAsync(cancellationToken);
            var tokenHandler = new JwtSecurityTokenHandler();

            var principal = tokenHandler.ValidateToken(
                idToken,
                new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidAudience = _configuration[Constants.Social.MicrosoftClientId],
                    IssuerSigningKeys = openIdConfiguration.SigningKeys,
                    ClockSkew = TimeSpan.FromMinutes(5)
                },
                out SecurityToken validatedToken);

            var email = principal.FindFirst("email")?.Value ?? principal.FindFirst("preferred_username")?.Value;
            var name = principal.FindFirst("name")?.Value;
            var microsoftUserId = principal.FindFirst("oid")?.Value ?? principal.FindFirst("sub")?.Value;
            var picture = principal.FindFirst("picture")?.Value;

            if (string.IsNullOrWhiteSpace(email))
                throw new UnauthorizedAccessException("Email not found in Microsoft token.");

            return new SocialUserInfo
            {
                Email = email,
                Name = name ?? "",
                ProviderUserId = microsoftUserId ?? "",
                ProfilePicture = picture
            };
        }
    }
}
