using System;
using System.Security.Cryptography;

namespace LostAndFound.Data
{
    /// <summary>Passwords are saved as a salted hash, so nobody can read them from the database.</summary>
    internal static class PasswordHasher
    {
        private const int Iterations = 10000;

        /// <summary>Returns "iterations.salt.hash" (each part safe to store as text).</summary>
        public static string Hash(string password)
        {
            byte[] salt = new byte[16];
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
                rng.GetBytes(salt);

            return Iterations + "." + Convert.ToBase64String(salt) + "." + Convert.ToBase64String(Derive(password, salt, Iterations));
        }

        public static bool Verify(string password, string stored)
        {
            string[] parts = (stored ?? "").Split('.');
            int iterations;
            if (parts.Length != 3 || !int.TryParse(parts[0], out iterations)) return false;

            byte[] expected = Convert.FromBase64String(parts[2]);
            byte[] actual = Derive(password, Convert.FromBase64String(parts[1]), iterations);

            if (expected.Length != actual.Length) return false;
            int difference = 0;                                   // compare every byte, never stop early
            for (int i = 0; i < expected.Length; i++) difference |= expected[i] ^ actual[i];
            return difference == 0;
        }

        private static byte[] Derive(string password, byte[] salt, int iterations)
        {
            using (Rfc2898DeriveBytes kdf = new Rfc2898DeriveBytes(password, salt, iterations))
                return kdf.GetBytes(32);
        }
    }
}
