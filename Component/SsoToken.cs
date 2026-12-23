using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;

namespace YTMT_GIFT.Component   // ฝั่ง YOKO เปลี่ยนเป็น namespace ของ YOKO
{
    public static class SsoToken
    {
        public static string Create(string empId, string secret, int seconds = 300)
        {
            var exp = DateTimeOffset.UtcNow.AddSeconds(seconds).ToUnixTimeSeconds();
            var payload = $"{empId}|{exp}|{Guid.NewGuid():N}";
            return WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(payload)) + "." + Sign(payload, secret);
        }

        public static bool TryValidate(string? token, string secret, out string empId, out string nonce)
        {
            empId = nonce = "";
            var parts = token?.Split('.');
            if (parts is not { Length: 2 }) return false;

            string payload;
            try { payload = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(parts[0])); }
            catch { return false; }

            var expected = Encoding.ASCII.GetBytes(Sign(payload, secret));
            var actual = Encoding.ASCII.GetBytes(parts[1]);
            if (!CryptographicOperations.FixedTimeEquals(expected, actual)) return false;

            var f = payload.Split('|');
            if (f.Length != 3 || !long.TryParse(f[1], out var exp)) return false;
            if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() > exp) return false;

            empId = f[0];
            nonce = f[2];
            return !string.IsNullOrWhiteSpace(empId);
        }

        private static string Sign(string payload, string secret)
        {
            using var h = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
            return WebEncoders.Base64UrlEncode(h.ComputeHash(Encoding.UTF8.GetBytes(payload)));
        }
    }
}