using System;
using System.Linq;
using System.Security.Cryptography;

namespace Tesis_Dylan.Helpers
{
    public static class PasswordHelper
    {
        public static string Hash(string password)
        {
            byte[] salt = new byte[16];
            using (var rng = new RNGCryptoServiceProvider())
                rng.GetBytes(salt);

            using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, 10000))
            {
                byte[] hash = pbkdf2.GetBytes(32);
                return "PBKDF2:" + Convert.ToBase64String(salt) + ":" + Convert.ToBase64String(hash);
            }
        }

        public static bool Verify(string password, string stored)
        {
            if (string.IsNullOrEmpty(stored) || password == null) return false;

            // Contraseñas legadas en texto plano (comparación case-insensitive igual que SQL Server CI)
            if (!stored.StartsWith("PBKDF2:"))
                return string.Equals(stored.Trim(), password.Trim(), StringComparison.OrdinalIgnoreCase);

            var withoutPrefix = stored.Substring(7);
            var parts = withoutPrefix.Split(':');
            if (parts.Length != 2) return false;

            byte[] salt = Convert.FromBase64String(parts[0]);
            byte[] expectedHash = Convert.FromBase64String(parts[1]);

            using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, 10000))
            {
                byte[] actual = pbkdf2.GetBytes(32);
                return actual.SequenceEqual(expectedHash);
            }
        }
    }
}
