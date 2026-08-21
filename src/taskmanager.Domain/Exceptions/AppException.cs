using System.Net;

namespace taskmanager.Domain.Exceptions
{
    public sealed class AppException : Exception
    {
        public int StatusCode { get; set; }

        private AppException(string message, HttpStatusCode statusCode) : base(message)
        {
            StatusCode = (int)statusCode;
        }
        // --------------------
        // Client Errors (4xx)
        // --------------------

        public static AppException BadRequest(
            string message = "The request data is invalid or malformed.")
            => new(message, HttpStatusCode.BadRequest);

        public static AppException Unauthorized(
            string message = "Authentication is required to access this resource.")
            => new(message, HttpStatusCode.Unauthorized);

        public static AppException Forbidden(
            string message = "You do not have permission to perform this action.")
            => new(message, HttpStatusCode.Forbidden);

        public static AppException NotFound(
            string message = "The requested resource was not found.")
            => new(message, HttpStatusCode.NotFound);

        public static AppException Conflict(
            string message = "A conflict occurred with the current resource state.")
            => new(message, HttpStatusCode.Conflict);

        // --------------------
        // Server Errors (5xx)
        // --------------------

        public static AppException InternalServerError(
            string message = "An unexpected error occurred. Please try again later.")
            => new(message, HttpStatusCode.InternalServerError);
    }
}
