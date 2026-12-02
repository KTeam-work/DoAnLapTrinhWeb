using System;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Security;

namespace DoAnLapTrinhWeb.Services
{
    internal static class AccountPasswords
    {
        private const string Prefix = "pbkdf2-sha256$";
        private const int Iterations = 600000;
        private const string ResetPurpose = "LumiTea.PasswordReset.v1";
        private const string InvitationPrefix = "invite$";

        internal static bool IsInvitationPending(string stored) =>
            stored != null && stored.StartsWith(InvitationPrefix, StringComparison.Ordinal);

        internal static string NewInvitationCredential()
        {
            var value = new byte[32];
            using (var random = RandomNumberGenerator.Create()) random.GetBytes(value);
            return InvitationPrefix + Convert.ToBase64String(value);
        }

        internal static bool MeetsPolicy(string value) => value != null && value.Length <= 128
            && Regex.IsMatch(value, @"\A(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^a-zA-Z0-9\s])\S{8,}\z");

        internal static string Hash(string value)
        {
            var salt = new byte[16];
            using (var random = RandomNumberGenerator.Create()) random.GetBytes(salt);
            using (var derive = new Rfc2898DeriveBytes(value, salt, Iterations, HashAlgorithmName.SHA256))
                return Prefix + Convert.ToBase64String(salt) + "$" + Convert.ToBase64String(derive.GetBytes(32));
        }

        internal static bool IsLegacy(string stored) => stored != null &&
            !stored.StartsWith(Prefix, StringComparison.Ordinal) && !IsInvitationPending(stored);

        internal static bool Verify(string value, string stored)
        {
            if (string.IsNullOrEmpty(value) || value.Length > 255 || string.IsNullOrEmpty(stored) || IsInvitationPending(stored))
                return false;
            if (IsLegacy(stored)) return Equal(Encoding.UTF8.GetBytes(value), Encoding.UTF8.GetBytes(stored));

            try
            {
                var parts = stored.Substring(Prefix.Length).Split('$');
                if (parts.Length != 2) return false;
                var salt = Convert.FromBase64String(parts[0]);
                var hash = Convert.FromBase64String(parts[1]);
                if (salt.Length != 16 || hash.Length != 32) return false;
                using (var derive = new Rfc2898DeriveBytes(value, salt, Iterations, HashAlgorithmName.SHA256))
                    return Equal(derive.GetBytes(32), hash);
            }
            catch (FormatException) { return false; }
        }

        internal static string CreateResetToken(string userId, string stored, bool invitation = false)
        {
            var validity = invitation ? TimeSpan.FromDays(1) : TimeSpan.FromMinutes(30);
            var payload = userId.Trim() + "|" + DateTime.UtcNow.Add(validity).Ticks + "|" + Fingerprint(stored);
            return HttpServerUtility.UrlTokenEncode(MachineKey.Protect(Encoding.UTF8.GetBytes(payload), ResetPurpose));
        }

        internal static bool TryReadResetToken(string token, out string userId, out string fingerprint)
        {
            userId = null;
            fingerprint = null;
            if (string.IsNullOrWhiteSpace(token) || token.Length > 512) return false;
            try
            {
                var encoded = HttpServerUtility.UrlTokenDecode(token);
                if (encoded == null) return false;
                var payload = MachineKey.Unprotect(encoded, ResetPurpose);
                if (payload == null) return false;
                var parts = Encoding.UTF8.GetString(payload).Split('|');
                if (parts.Length != 3 || !long.TryParse(parts[1], out var expires) || expires <= DateTime.UtcNow.Ticks)
                    return false;
                userId = parts[0];
                fingerprint = parts[2];
                return true;
            }
            catch (CryptographicException) { return false; }
        }

        internal static string Fingerprint(string stored)
        {
            using (var hash = SHA256.Create())
                return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(stored ?? "")));
        }

        private static bool Equal(byte[] first, byte[] second)
        {
            if (first.Length != second.Length) return false;
            int difference = 0;
            for (int i = 0; i < first.Length; i++) difference |= first[i] ^ second[i];
            return difference == 0;
        }
    }
}
