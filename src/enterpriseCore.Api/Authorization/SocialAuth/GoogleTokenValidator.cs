using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using enterpriseCore.Api.Common;

namespace enterpriseCore.Api.Authorization.SocialAuth
{
    /// <summary>
    /// Validates a Google OAuth access_token by calling Google's userinfo endpoint.
    /// NOTE: The frontend uses @react-oauth/google implicit flow, which only returns
    /// an access_token (not an id_token/JWT). We therefore call the userinfo API
    /// instead of using GoogleJsonWebSignature.ValidateAsync().
    /// </summary>
    public class GoogleTokenValidator : ISocialTokenValidator
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public GoogleTokenValidator(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        public string ProviderName => "Google";

        public async Task<SocialUserInfo> ValidateTokenAsync(string accessToken, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(accessToken))
                throw new InvalidOperationException("Google access token must not be empty.");

            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);

            var response = await client.GetAsync(
                "https://www.googleapis.com/oauth2/v3/userinfo",
                cancellationToken);

            if (!response.IsSuccessStatusCode)
                throw new InvalidOperationException(
                    $"Google token validation failed: {response.StatusCode}. " +
                    "The access token may be expired or invalid.");

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var userInfo = JsonSerializer.Deserialize<GoogleUserInfoResponse>(json);

            if (userInfo == null || string.IsNullOrWhiteSpace(userInfo.Email))
                throw new InvalidOperationException(
                    "Google userinfo response did not contain a valid email.");

            return new SocialUserInfo
            {
                Email = userInfo.Email,
                Name = userInfo.Name,
                ProviderUserId = userInfo.Sub,
                ProfilePicture = userInfo.Picture
            };
        }

        // Maps the Google userinfo JSON response fields
        private sealed class GoogleUserInfoResponse
        {
            [System.Text.Json.Serialization.JsonPropertyName("sub")]
            public string Sub { get; set; } = string.Empty;

            [System.Text.Json.Serialization.JsonPropertyName("email")]
            public string Email { get; set; } = string.Empty;

            [System.Text.Json.Serialization.JsonPropertyName("name")]
            public string Name { get; set; } = string.Empty;

            [System.Text.Json.Serialization.JsonPropertyName("picture")]
            public string Picture { get; set; } = string.Empty;
        }
    }
}
