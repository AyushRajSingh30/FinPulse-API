using System;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Domain.Common;
using taskmanager.Domain.Exceptions;

namespace taskmanager.Infrastructure.Services
{
    public class GoogleTokenValidator : ISocialTokenValidator
    {
        private const string GoogleDiscoveryUrl = "https://accounts.google.com/.well-known/openid-configuration";
        private const string GoogleTokenInfoUrl = "https://oauth2.googleapis.com/tokeninfo?access_token=";
        private const string GoogleUserInfoUrl = "https://www.googleapis.com/oauth2/v3/userinfo";

        private static readonly string[] ValidIssuers =
        {
            "https://accounts.google.com",
            "accounts.google.com"
        };

        private static readonly ConfigurationManager<OpenIdConnectConfiguration> OidcConfigurationManager =
            new(GoogleDiscoveryUrl, new OpenIdConnectConfigurationRetriever());

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;

        public GoogleTokenValidator(IHttpClientFactory httpClientFactory, IConfiguration configuration)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
        }

        public string ProviderName => "Google";

        public async Task<SocialUserInfo> ValidateTokenAsync(string token, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(token))
                throw AppException.Unauthorized("Google token must not be empty.");

            var googleClientId = _configuration[Constants.Social.GoogleClientId];
            if (string.IsNullOrWhiteSpace(googleClientId))
                throw AppException.InternalServerError("Google ClientId is not configured.");

            // Support both JWT ID tokens (3 dot-separated segments) and OAuth2 access tokens
            return token.Split('.').Length == 3
                ? await ValidateIdTokenAsync(token, googleClientId, cancellationToken)
                : await ValidateAccessTokenAsync(token, googleClientId, cancellationToken);
        }

        private static async Task<SocialUserInfo> ValidateIdTokenAsync(
            string idToken,
            string googleClientId,
            CancellationToken cancellationToken)
        {
            var openIdConfiguration = await OidcConfigurationManager.GetConfigurationAsync(cancellationToken);
            var tokenHandler = new JwtSecurityTokenHandler();

            System.Security.Claims.ClaimsPrincipal principal;
            try
            {
                principal = tokenHandler.ValidateToken(
                    idToken,
                    new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuers = ValidIssuers,
                        ValidateAudience = true,
                        ValidAudience = googleClientId,
                        ValidateLifetime = true,
                        IssuerSigningKeys = openIdConfiguration.SigningKeys,
                        ClockSkew = TimeSpan.FromMinutes(5)
                    },
                    out _);
            }
            catch (SecurityTokenException)
            {
                throw AppException.Unauthorized("Invalid or expired Google ID token.");
            }

            var email = principal.FindFirst("email")?.Value;
            var emailVerified = principal.FindFirst("email_verified")?.Value;
            if (string.IsNullOrWhiteSpace(email) || !string.Equals(emailVerified, "true", StringComparison.OrdinalIgnoreCase))
                throw AppException.Unauthorized("Google account email is missing or not verified.");

            return new SocialUserInfo
            {
                Email = email,
                Name = principal.FindFirst("name")?.Value ?? string.Empty,
                ProviderUserId = principal.FindFirst("sub")?.Value ?? string.Empty,
                ProfilePicture = principal.FindFirst("picture")?.Value
            };
        }

        private async Task<SocialUserInfo> ValidateAccessTokenAsync(
            string accessToken,
            string googleClientId,
            CancellationToken cancellationToken)
        {
            var client = _httpClientFactory.CreateClient();

            // 1. Verify token audience (ClientId) and email verification via Google tokeninfo
            var tokenInfoResponse = await client.GetAsync(
                $"{GoogleTokenInfoUrl}{Uri.EscapeDataString(accessToken)}",
                cancellationToken);

            if (!tokenInfoResponse.IsSuccessStatusCode)
                throw AppException.Unauthorized("Invalid or expired Google access token.");

            var tokenInfoJson = await tokenInfoResponse.Content.ReadAsStringAsync(cancellationToken);
            var tokenInfo = JsonSerializer.Deserialize<GoogleTokenInfoResponse>(tokenInfoJson);

            var isAudienceValid = tokenInfo != null &&
                (string.Equals(tokenInfo.Aud, googleClientId, StringComparison.Ordinal) ||
                 string.Equals(tokenInfo.Azp, googleClientId, StringComparison.Ordinal));

            if (!isAudienceValid)
                throw AppException.Unauthorized("Google token was not issued for this application.");

            if (!string.Equals(tokenInfo!.EmailVerified, "true", StringComparison.OrdinalIgnoreCase))
                throw AppException.Unauthorized("Google account email is not verified.");

            // 2. Fetch full user profile from Google userinfo endpoint
            using var userInfoRequest = new HttpRequestMessage(HttpMethod.Get, GoogleUserInfoUrl);
            userInfoRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            var userInfoResponse = await client.SendAsync(userInfoRequest, cancellationToken);
            if (!userInfoResponse.IsSuccessStatusCode)
                throw AppException.Unauthorized("Failed to retrieve Google user profile.");

            var userInfoJson = await userInfoResponse.Content.ReadAsStringAsync(cancellationToken);
            var userInfo = JsonSerializer.Deserialize<GoogleUserInfoResponse>(userInfoJson);

            if (userInfo == null || string.IsNullOrWhiteSpace(userInfo.Email) || !userInfo.EmailVerified)
                throw AppException.Unauthorized("Google userinfo response did not contain a verified email.");

            return new SocialUserInfo
            {
                Email = userInfo.Email,
                Name = userInfo.Name,
                ProviderUserId = userInfo.Sub,
                ProfilePicture = userInfo.Picture
            };
        }

        private sealed class GoogleTokenInfoResponse
        {
            [JsonPropertyName("aud")]
            public string Aud { get; set; } = string.Empty;

            [JsonPropertyName("azp")]
            public string Azp { get; set; } = string.Empty;

            [JsonPropertyName("email")]
            public string Email { get; set; } = string.Empty;

            [JsonPropertyName("email_verified")]
            public string EmailVerified { get; set; } = string.Empty;

            [JsonPropertyName("sub")]
            public string Sub { get; set; } = string.Empty;
        }

        private sealed class GoogleUserInfoResponse
        {
            [JsonPropertyName("sub")]
            public string Sub { get; set; } = string.Empty;

            [JsonPropertyName("email")]
            public string Email { get; set; } = string.Empty;

            [JsonPropertyName("email_verified")]
            public bool EmailVerified { get; set; }

            [JsonPropertyName("name")]
            public string Name { get; set; } = string.Empty;

            [JsonPropertyName("picture")]
            public string Picture { get; set; } = string.Empty;
        }
    }
}
