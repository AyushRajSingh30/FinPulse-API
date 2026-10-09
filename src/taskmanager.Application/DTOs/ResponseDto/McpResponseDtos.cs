namespace taskmanager.Application.DTOs.ResponseDto
{
    public class McpTokenResponseDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string TokenPrefix { get; set; } = string.Empty;
        public List<string> Scopes { get; set; } = new List<string>();
        public DateTime ExpiresAt { get; set; }
        public DateTime? LastUsedAt { get; set; }
        public bool IsRevoked { get; set; }
        public bool IsExpired => DateTime.UtcNow >= ExpiresAt;
        public bool IsActive => !IsRevoked && !IsExpired;
        public DateTime CreatedOn { get; set; }
    }

    public class CreateMcpTokenResultDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        /// <summary>
        /// Plaintext secret token. Only returned once during generation.
        /// </summary>
        public string Token { get; set; } = string.Empty;
        public string TokenPrefix { get; set; } = string.Empty;
        public List<string> Scopes { get; set; } = new List<string>();
        public DateTime ExpiresAt { get; set; }
        public DateTime CreatedOn { get; set; }
    }

    public class ValidateMcpTokenResultDto
    {
        public bool IsValid { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string TokenName { get; set; } = string.Empty;
        public List<string> Scopes { get; set; } = new List<string>();
        public string? JwtToken { get; set; }
        public string? ErrorMessage { get; set; }
    }
}
