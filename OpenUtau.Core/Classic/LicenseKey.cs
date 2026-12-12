using System;
using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace OpenUtau.Classic {
    /// <summary>
    /// Checks a license key against the "licensekey:" line of loid.txt, which holds
    /// "pbkdf2:iterations:salt:hash" (PBKDF2-SHA256, base64) so the key itself is not in the file.
    /// Misc/otoloid-license-tool.html makes these lines.
    /// </summary>
    public static class LicenseKey {
        const int kMaxIterations = 2_000_000;

        // PBKDF2 is slow on purpose and locks are checked on every validate.
        static readonly ConcurrentDictionary<(string, string), bool> results = new();

        public static bool IsValidHash(string? stored) => TryParse(stored, out _, out _, out _);

        public static bool Matches(string? key, string? stored) {
            if (string.IsNullOrWhiteSpace(key) || stored == null) {
                return false;
            }
            return results.GetOrAdd((key.Trim(), stored), pair => {
                if (!TryParse(pair.Item2, out int iterations, out var salt, out var hash)) {
                    return false;
                }
                var actual = Rfc2898DeriveBytes.Pbkdf2(pair.Item1, salt, iterations, HashAlgorithmName.SHA256, hash.Length);
                return CryptographicOperations.FixedTimeEquals(actual, hash);
            });
        }

        static bool TryParse(string? stored, out int iterations, out byte[] salt, out byte[] hash) {
            iterations = 0;
            salt = Array.Empty<byte>();
            hash = Array.Empty<byte>();
            var parts = stored?.Trim().Split(':');
            if (parts == null || parts.Length != 4 || parts[0] != "pbkdf2"
                || !int.TryParse(parts[1], out iterations) || iterations < 1 || iterations > kMaxIterations) {
                return false;
            }
            try {
                salt = Convert.FromBase64String(parts[2]);
                hash = Convert.FromBase64String(parts[3]);
            } catch (FormatException) {
                return false;
            }
            return salt.Length >= 8 && hash.Length == 32;
        }
    }
}
