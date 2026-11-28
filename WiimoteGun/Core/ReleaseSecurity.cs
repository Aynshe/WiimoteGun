using System;
using System.IO;
using System.Security.Cryptography;

namespace WiimoteGun.Security
{
    internal static class ReleaseSecurity
    {
        internal static string NormalizeSha256(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            string normalizedText = text.Trim();
            if (normalizedText.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
                normalizedText = normalizedText.Substring("sha256:".Length).Trim();
            string[] tokens = normalizedText.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string token in tokens)
            {
                if (token.Length != 64) continue;
                bool hexadecimal = true;
                foreach (char c in token)
                {
                    if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F')))
                    {
                        hexadecimal = false;
                        break;
                    }
                }
                if (hexadecimal) return token.ToLowerInvariant();
            }
            return null;
        }

        internal static bool IsHttpsUrl(string value)
        {
            Uri uri;
            return Uri.TryCreate(value, UriKind.Absolute, out uri) &&
                   string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);
        }

        internal static bool VerifyFileSha256(string filePath, string expectedSha256, out string error)
        {
            error = null;
            string expected = NormalizeSha256(expectedSha256);
            if (expected == null)
            {
                error = "A valid 64-character SHA-256 digest is required.";
                return false;
            }

            try
            {
                string actual;
                using (var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (var sha = SHA256.Create())
                {
                    actual = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", string.Empty).ToLowerInvariant();
                }

                if (!string.Equals(actual, expected, StringComparison.Ordinal))
                {
                    error = "SHA-256 mismatch. The downloaded file was rejected.";
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                error = "SHA-256 verification failed: " + ex.Message;
                return false;
            }
        }
    }
}