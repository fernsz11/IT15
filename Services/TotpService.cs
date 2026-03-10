using OtpNet;
using System.Security.Cryptography;

namespace IT15_HotelSafe.Services
{
    public class TotpService
    {
        private const string Issuer = "HotelSafe Pro";

        /// <summary>
        /// Generate a new base32-encoded secret key for TOTP.
        /// </summary>
        public string GenerateSecret()
        {
            var key = KeyGeneration.GenerateRandomKey(20);
            return Base32Encoding.ToString(key);
        }

        /// <summary>
        /// Validate a TOTP code against the user's secret.
        /// Allows ±1 time-step window for clock drift.
        /// </summary>
        public bool ValidateCode(string secret, string code)
        {
            if (string.IsNullOrWhiteSpace(secret) || string.IsNullOrWhiteSpace(code))
                return false;

            try
            {
                var keyBytes = Base32Encoding.ToBytes(secret);
                var totp = new Totp(keyBytes, step: 30, totpSize: 6);
                return totp.VerifyTotp(code.Trim(), out _, new VerificationWindow(previous: 1, future: 1));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Build the otpauth:// URI for QR code generation.
        /// </summary>
        public string GetQrCodeUri(string secret, string username)
        {
            var encodedIssuer = Uri.EscapeDataString(Issuer);
            var encodedUser = Uri.EscapeDataString(username);
            return $"otpauth://totp/{encodedIssuer}:{encodedUser}?secret={secret}&issuer={encodedIssuer}&digits=6&period=30";
        }

        /// <summary>
        /// Generate a set of one-time-use recovery codes.
        /// </summary>
        public List<string> GenerateRecoveryCodes(int count = 8)
        {
            var codes = new List<string>();
            for (int i = 0; i < count; i++)
            {
                var bytes = RandomNumberGenerator.GetBytes(5);
                var code = BitConverter.ToString(bytes).Replace("-", "");
                codes.Add($"{code[..4]}-{code[4..8]}");
            }
            return codes;
        }

        /// <summary>
        /// Check if a recovery code is valid and consume it.
        /// Returns the updated recovery codes string (with the used code removed).
        /// </summary>
        public (bool isValid, string remainingCodes) ValidateRecoveryCode(string storedCodes, string inputCode)
        {
            if (string.IsNullOrEmpty(storedCodes) || string.IsNullOrEmpty(inputCode))
                return (false, storedCodes ?? "");

            var codes = storedCodes.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList();
            var normalized = inputCode.Trim().ToUpperInvariant();

            if (codes.Remove(normalized))
            {
                return (true, string.Join(",", codes));
            }

            return (false, storedCodes);
        }
    }
}
