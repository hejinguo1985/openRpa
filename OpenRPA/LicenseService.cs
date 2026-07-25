using System;
using System.Globalization;
using System.Linq;
using System.Net.NetworkInformation;
using System.Security.Cryptography;
using System.Text;

namespace OpenRPA
{
    public static class LicenseService
    {
        private const string Product = "OpenRPA";
        private const string SignatureSalt = "OpenRPA-Local-License-v1";

        public static string GetCurrentMacAddress()
        {
            try
            {
                return NetworkInterface.GetAllNetworkInterfaces()
                    .Where(networkInterface => networkInterface.OperationalStatus == OperationalStatus.Up)
                    .Where(networkInterface => networkInterface.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                    .Select(networkInterface => NormalizeMacAddress(networkInterface.GetPhysicalAddress().ToString()))
                    .Where(macAddress => macAddress.Length == 12)
                    .OrderBy(macAddress => macAddress, StringComparer.Ordinal)
                    .FirstOrDefault() ?? string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        public static string Generate(string macAddress, DateTime expiresOn)
        {
            var normalizedMacAddress = NormalizeMacAddress(macAddress);
            if (normalizedMacAddress.Length != 12) throw new ArgumentException("A valid MAC address is required.", nameof(macAddress));

            var payload = string.Join("|", Product, normalizedMacAddress, expiresOn.Date.ToString("yyyyMMdd", CultureInfo.InvariantCulture));
            var signature = ComputeSignature(payload);
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(payload + "|" + signature));
        }

        public static bool TryValidate(string license, out DateTime expiresOn)
        {
            expiresOn = DateTime.MinValue;
            if (string.IsNullOrWhiteSpace(license)) return false;

            try
            {
                var parts = Encoding.UTF8.GetString(Convert.FromBase64String(license.Trim())).Split('|');
                if (parts.Length != 4 || !string.Equals(parts[0], Product, StringComparison.Ordinal)) return false;

                var payload = string.Join("|", parts.Take(3));
                if (!string.Equals(parts[3], ComputeSignature(payload), StringComparison.Ordinal)) return false;
                if (!DateTime.TryParseExact(parts[2], "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out expiresOn)) return false;
                if (!string.Equals(parts[1], GetCurrentMacAddress(), StringComparison.Ordinal)) return false;

                return expiresOn.Date >= DateTime.Today;
            }
            catch
            {
                return false;
            }
        }

        public static bool TryGetLicenseExpiry(out DateTime expiresOn)
        {
            return TryValidate(Config.local.license, out expiresOn);
        }

        public static string GetStatusText()
        {
            return TryGetLicenseExpiry(out var expiresOn)
                ? "Licence valid until " + expiresOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : "Licence invalid";
        }

        private static string NormalizeMacAddress(string macAddress)
        {
            if (string.IsNullOrWhiteSpace(macAddress)) return string.Empty;
            return new string(macAddress.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
        }

        private static string ComputeSignature(string payload)
        {
            using (var sha256 = SHA256.Create())
            {
                var hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(payload + "|" + SignatureSalt));
                return BitConverter.ToString(hash).Replace("-", string.Empty);
            }
        }
    }
}
