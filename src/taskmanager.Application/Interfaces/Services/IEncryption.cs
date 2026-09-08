namespace taskmanager.Application.Interfaces.Services
{
    /// <summary>
    /// Service interface for cryptographic hashing and encryption operations.
    /// </summary>
    public interface IEncryption
    {
        /// <summary>
        /// Encrypts or hashes a plaintext string using SHA256 cryptographic hashing.
        /// </summary>
        string EncryptString(string plainText);
    }
}
