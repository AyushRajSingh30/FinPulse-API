using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Moq;
using taskmanager.Domain.Common;
using taskmanager.Domain.Exceptions;
using taskmanager.Infrastructure.Services;
using Xunit;

namespace taskmanager.Infrastructure.Tests.Services
{
    public class GoogleTokenValidatorTests
    {
        private const string TestClientId = "test-google-client-id.apps.googleusercontent.com";

        private static GoogleTokenValidator CreateValidator(
            HttpMessageHandler handler,
            string? clientId = TestClientId)
        {
            var mockFactory = new Mock<IHttpClientFactory>();
            mockFactory.Setup(f => f.CreateClient(It.IsAny<string>()))
                .Returns(() => new HttpClient(handler, disposeHandler: false));

            var mockConfig = new Mock<IConfiguration>();
            mockConfig.Setup(c => c[Constants.Social.GoogleClientId]).Returns(clientId);

            return new GoogleTokenValidator(mockFactory.Object, mockConfig.Object);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public async Task ValidateTokenAsync_EmptyToken_ThrowsUnauthorizedAppException(string token)
        {
            var validator = CreateValidator(new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)));

            var ex = await Assert.ThrowsAsync<AppException>(() =>
                validator.ValidateTokenAsync(token, CancellationToken.None));

            Assert.Equal((int)HttpStatusCode.Unauthorized, ex.StatusCode);
        }

        [Fact]
        public async Task ValidateTokenAsync_MissingClientId_ThrowsInternalServerErrorAppException()
        {
            var validator = CreateValidator(
                new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)),
                clientId: null);

            var ex = await Assert.ThrowsAsync<AppException>(() =>
                validator.ValidateTokenAsync("ya29.valid-access-token", CancellationToken.None));

            Assert.Equal((int)HttpStatusCode.InternalServerError, ex.StatusCode);
        }

        [Fact]
        public async Task ValidateTokenAsync_ValidAccessToken_ReturnsSocialUserInfo()
        {
            var handler = new StubHttpMessageHandler(req =>
            {
                if (req.RequestUri!.AbsoluteUri.Contains("oauth2.googleapis.com/tokeninfo"))
                {
                    return JsonResponse(HttpStatusCode.OK, new
                    {
                        aud = TestClientId,
                        azp = TestClientId,
                        email = "user@example.com",
                        email_verified = "true",
                        sub = "google-sub-123"
                    });
                }

                return JsonResponse(HttpStatusCode.OK, new
                {
                    sub = "google-sub-123",
                    email = "user@example.com",
                    email_verified = true,
                    name = "Ayush Singh",
                    picture = "https://example.com/avatar.png"
                });
            });

            var validator = CreateValidator(handler);

            var result = await validator.ValidateTokenAsync("ya29.valid-access-token", CancellationToken.None);

            Assert.Equal("user@example.com", result.Email);
            Assert.Equal("Ayush Singh", result.Name);
            Assert.Equal("google-sub-123", result.ProviderUserId);
            Assert.Equal("https://example.com/avatar.png", result.ProfilePicture);
        }

        [Fact]
        public async Task ValidateTokenAsync_AudienceMismatch_ThrowsUnauthorizedAppException()
        {
            var handler = new StubHttpMessageHandler(_ => JsonResponse(HttpStatusCode.OK, new
            {
                aud = "attacker-client-id.apps.googleusercontent.com",
                azp = "attacker-client-id.apps.googleusercontent.com",
                email = "user@example.com",
                email_verified = "true",
                sub = "google-sub-123"
            }));

            var validator = CreateValidator(handler);

            var ex = await Assert.ThrowsAsync<AppException>(() =>
                validator.ValidateTokenAsync("ya29.other-app-token", CancellationToken.None));

            Assert.Equal((int)HttpStatusCode.Unauthorized, ex.StatusCode);
        }

        [Fact]
        public async Task ValidateTokenAsync_UnverifiedEmail_ThrowsUnauthorizedAppException()
        {
            var handler = new StubHttpMessageHandler(_ => JsonResponse(HttpStatusCode.OK, new
            {
                aud = TestClientId,
                azp = TestClientId,
                email = "user@example.com",
                email_verified = "false",
                sub = "google-sub-123"
            }));

            var validator = CreateValidator(handler);

            var ex = await Assert.ThrowsAsync<AppException>(() =>
                validator.ValidateTokenAsync("ya29.unverified-token", CancellationToken.None));

            Assert.Equal((int)HttpStatusCode.Unauthorized, ex.StatusCode);
        }

        [Fact]
        public async Task ValidateTokenAsync_ExpiredOrInvalidToken_ThrowsUnauthorizedAppException()
        {
            var handler = new StubHttpMessageHandler(_ =>
                new HttpResponseMessage(HttpStatusCode.BadRequest));

            var validator = CreateValidator(handler);

            var ex = await Assert.ThrowsAsync<AppException>(() =>
                validator.ValidateTokenAsync("ya29.expired-token", CancellationToken.None));

            Assert.Equal((int)HttpStatusCode.Unauthorized, ex.StatusCode);
        }

        private static HttpResponseMessage JsonResponse(HttpStatusCode statusCode, object payload)
        {
            var json = JsonSerializer.Serialize(payload);
            return new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
        }

        private sealed class StubHttpMessageHandler : HttpMessageHandler
        {
            private readonly System.Func<HttpRequestMessage, HttpResponseMessage> _responder;

            public StubHttpMessageHandler(System.Func<HttpRequestMessage, HttpResponseMessage> responder)
            {
                _responder = responder;
            }

            protected override Task<HttpResponseMessage> SendAsync(
                HttpRequestMessage request,
                CancellationToken cancellationToken)
                => Task.FromResult(_responder(request));
        }
    }
}
