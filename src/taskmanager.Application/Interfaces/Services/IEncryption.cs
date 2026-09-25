namespace taskmanager.Application.Interfaces.Services
{
    /// <summary>
    /// Service interface for cryptographic hashing and encryption operations.
    /// </summary>
    public interface IEncryption
    {
        /// <summary>
        /// Encrypts a plaintext string using AES cryptographic encryption.
        /// </summary>
        string EncryptString(string plainText);

        /// <summary>
        /// Decrypts a cipher text string previously encrypted with EncryptString.
        /// </summary>
        string DecryptString(string cipherText);
    }
}
