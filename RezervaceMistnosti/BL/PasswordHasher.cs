using System;
using System.Security.Cryptography;
using System.Text;

namespace RezervaceMistnosti
{
    public static class PasswordHasher
    {
        private const int SaltSizeBytes = 16;

        public static string GenerateSalt()
        {
            byte[] saltBytes = RandomNumberGenerator.GetBytes(SaltSizeBytes);
            return Convert.ToBase64String(saltBytes);
        }

        public static string GetHash(string password, string salt)
        {
            if (string.IsNullOrEmpty(password))
                throw new ArgumentException("Heslo nesmí být prázdné.", nameof(password));
            if (string.IsNullOrEmpty(salt))
                throw new ArgumentException("Sůl nesmí být prázdná.", nameof(salt));

            byte[] inputBytes = Encoding.UTF8.GetBytes(password + salt);
            byte[] hashBytes = SHA1.HashData(inputBytes);
            return Convert.ToHexString(hashBytes);
        }

        public static bool IsPasswordValid(string password, string storedHash, string storedSalt)
        {
            if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(storedHash) || string.IsNullOrEmpty(storedSalt))
                return false;

            string computedHash = GetHash(password, storedSalt);
            byte[] computedBytes = Encoding.UTF8.GetBytes(computedHash);
            byte[] storedBytes = Encoding.UTF8.GetBytes(storedHash);

            return computedBytes.Length == storedBytes.Length
                && CryptographicOperations.FixedTimeEquals(computedBytes, storedBytes);
        }
    }
}
