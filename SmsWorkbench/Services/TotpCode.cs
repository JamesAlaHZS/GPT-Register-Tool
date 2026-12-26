using System.Security.Cryptography;

namespace SmsWorkbench.Services
{
    /// <summary>
    /// RFC 6238 TOTP (HMAC-SHA1, 6 digits, 30 s step) over a Base32 secret.
    /// Used by the account-detail dialog to show/copy the 2FA code that the
    /// registration flow enrolled into accounts.totp_secret.
    /// </summary>
    public static class TotpCode
    {
        public const int DefaultDigits = 6;
        public const int DefaultPeriodSeconds = 30;
        private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

        public static string Generate(string base32Secret, DateTimeOffset? at = null, int digits = DefaultDigits, int periodSeconds = DefaultPeriodSeconds)
        {
            if (digits < 6 || digits > 10) throw new ArgumentOutOfRangeException(nameof(digits));
            byte[] key = DecodeBase32(base32Secret);
            if (key.Length == 0) throw new FormatException("empty TOTP secret");

            long counter = (at ?? DateTimeOffset.UtcNow).ToUnixTimeSeconds() / periodSeconds;
            byte[] counterBytes = BitConverter.GetBytes(counter);
            if (BitConverter.IsLittleEndian) Array.Reverse(counterBytes);

            byte[] hash;
            using (var hmac = new HMACSHA1(key))
            {
                hash = hmac.ComputeHash(counterBytes);
            }
            int offset = hash[hash.Length - 1] & 0x0F;
            int binary = ((hash[offset] & 0x7F) << 24)
                       | ((hash[offset + 1] & 0xFF) << 16)
                       | ((hash[offset + 2] & 0xFF) << 8)
                       | (hash[offset + 3] & 0xFF);
            int modulus = 1;
            for (int i = 0; i < digits; i++) modulus *= 10;
            int otp = binary % modulus;
            return otp.ToString(new string('0', digits), CultureInfo.InvariantCulture);
        }

        /// <summary>Seconds until the current 30-second window rolls over (1..period).</summary>
        public static int SecondsRemaining(DateTimeOffset? at = null, int periodSeconds = DefaultPeriodSeconds)
        {
            long seconds = (at ?? DateTimeOffset.UtcNow).ToUnixTimeSeconds();
            int mod = (int)(seconds % periodSeconds);
            if (mod < 0) mod += periodSeconds;
            return periodSeconds - mod;
        }

        public static byte[] DecodeBase32(string secret)
        {
            if (string.IsNullOrWhiteSpace(secret)) return Array.Empty<byte>();
            var bytes = new List<byte>();
            int buffer = 0;
            int bitsLeft = 0;
            foreach (char raw in secret)
            {
                char c = char.ToUpperInvariant(raw);
                if (char.IsWhiteSpace(c) || c == '-' || c == '=') continue;
                int value = Base32Alphabet.IndexOf(c);
                if (value < 0) throw new FormatException("invalid Base32 character in TOTP secret");
                buffer = (buffer << 5) | value;
                bitsLeft += 5;
                if (bitsLeft >= 8)
                {
                    bitsLeft -= 8;
                    bytes.Add((byte)((buffer >> bitsLeft) & 0xFF));
                }
            }
            return bytes.ToArray();
        }
    }
}
