using taskmanager.Domain.Exceptions;
using System.Net;
using Xunit;

namespace taskmanager.Domain.Tests.Exceptions
{
    public class AppExceptionTests
    {
        [Fact]
        public void BadRequest_ReturnsCorrectStatusCodeAndMessage()
        {
            var customMessage = "Custom bad request";
            var defaultEx = AppException.BadRequest();
            var customEx = AppException.BadRequest(customMessage);

            Assert.Equal((int)HttpStatusCode.BadRequest, defaultEx.StatusCode);
            Assert.Equal("The request data is invalid or malformed.", defaultEx.Message);

            Assert.Equal((int)HttpStatusCode.BadRequest, customEx.StatusCode);
            Assert.Equal(customMessage, customEx.Message);
        }

        [Fact]
        public void Unauthorized_ReturnsCorrectStatusCodeAndMessage()
        {
            var customMessage = "Custom unauthorized";
            var defaultEx = AppException.Unauthorized();
            var customEx = AppException.Unauthorized(customMessage);

            Assert.Equal((int)HttpStatusCode.Unauthorized, defaultEx.StatusCode);
            Assert.Equal("Authentication is required to access this resource.", defaultEx.Message);

            Assert.Equal((int)HttpStatusCode.Unauthorized, customEx.StatusCode);
            Assert.Equal(customMessage, customEx.Message);
        }

        [Fact]
        public void Forbidden_ReturnsCorrectStatusCodeAndMessage()
        {
            var customMessage = "Custom forbidden";
            var defaultEx = AppException.Forbidden();
            var customEx = AppException.Forbidden(customMessage);

            Assert.Equal((int)HttpStatusCode.Forbidden, defaultEx.StatusCode);
            Assert.Equal("You do not have permission to perform this action.", defaultEx.Message);

            Assert.Equal((int)HttpStatusCode.Forbidden, customEx.StatusCode);
            Assert.Equal(customMessage, customEx.Message);
        }

        [Fact]
        public void NotFound_ReturnsCorrectStatusCodeAndMessage()
        {
            var customMessage = "Custom not found";
            var defaultEx = AppException.NotFound();
            var customEx = AppException.NotFound(customMessage);

            Assert.Equal((int)HttpStatusCode.NotFound, defaultEx.StatusCode);
            Assert.Equal("The requested resource was not found.", defaultEx.Message);

            Assert.Equal((int)HttpStatusCode.NotFound, customEx.StatusCode);
            Assert.Equal(customMessage, customEx.Message);
        }

        [Fact]
        public void Conflict_ReturnsCorrectStatusCodeAndMessage()
        {
            var customMessage = "Custom conflict";
            var defaultEx = AppException.Conflict();
            var customEx = AppException.Conflict(customMessage);

            Assert.Equal((int)HttpStatusCode.Conflict, defaultEx.StatusCode);
            Assert.Equal("A conflict occurred with the current resource state.", defaultEx.Message);

            Assert.Equal((int)HttpStatusCode.Conflict, customEx.StatusCode);
            Assert.Equal(customMessage, customEx.Message);
        }

        [Fact]
        public void InternalServerError_ReturnsCorrectStatusCodeAndMessage()
        {
            var customMessage = "Custom server error";
            var defaultEx = AppException.InternalServerError();
            var customEx = AppException.InternalServerError(customMessage);

            Assert.Equal((int)HttpStatusCode.InternalServerError, defaultEx.StatusCode);
            Assert.Equal("An unexpected error occurred. Please try again later.", defaultEx.Message);

            Assert.Equal((int)HttpStatusCode.InternalServerError, customEx.StatusCode);
            Assert.Equal(customMessage, customEx.Message);
        }
    }
}
