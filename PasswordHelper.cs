using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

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

            // Contraseñas legadas en texto plano: comparación exacta (distingue mayúsculas)
            // y en tiempo constante. Al iniciar sesión se migran a PBKDF2.
            if (!stored.StartsWith("PBKDF2:"))
                return SlowEquals(Encoding.UTF8.GetBytes(stored), Encoding.UTF8.GetBytes(password));

            var withoutPrefix = stored.Substring(7);
            var parts = withoutPrefix.Split(':');
            if (parts.Length != 2) return false;

            byte[] salt = Convert.FromBase64String(parts[0]);
            byte[] expectedHash = Convert.FromBase64String(parts[1]);

            using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, 10000))
            {
                byte[] actual = pbkdf2.GetBytes(32);
                return SlowEquals(actual, expectedHash);
            }
        }

        // Compara en tiempo constante para no filtrar información por el tiempo de respuesta
        private static bool SlowEquals(byte[] a, byte[] b)
        {
            int diff = a.Length ^ b.Length;
            for (int i = 0; i < a.Length && i < b.Length; i++)
                diff |= a[i] ^ b[i];
            return diff == 0;
        }
    }
}
