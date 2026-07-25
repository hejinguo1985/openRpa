using System;
using System.Globalization;
using System.Linq;
using System.Net.NetworkInformation;
using System.Security.Cryptography;
using System.Text;
using OpenRPA.Resources;

namespace OpenRPA
{
    public enum LicenseCheckResult
    {
        Valid,
        Missing,
        Invalid,
        Expired,
        WrongDevice
    }

    public static class LicenseService
    {
        private const string Product = "OpenRPA";
        private const string SignatureSalt = "OpenRPA-Local-License-v1";

        public static bool IsChineseUi()
        {
            try
            {
                var culture = string.IsNullOrWhiteSpace(Config.local.culture)
                    ? CultureInfo.CurrentUICulture
                    : CultureInfo.GetCultureInfo(Config.local.culture);
                return culture.TwoLetterISOLanguageName.Equals("zh", StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("zh", StringComparison.OrdinalIgnoreCase);
            }
        }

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
            if (normalizedMacAddress.Length != 12) throw new ArgumentException(strings.licence_mac_required, nameof(macAddress));

            var payload = string.Join("|", Product, normalizedMacAddress, expiresOn.Date.ToString("yyyyMMdd", CultureInfo.InvariantCulture));
            var signature = ComputeSignature(payload);
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(payload + "|" + signature));
        }

        public static LicenseCheckResult Check(string license, out DateTime expiresOn)
        {
            expiresOn = DateTime.MinValue;
            if (string.IsNullOrWhiteSpace(license)) return LicenseCheckResult.Missing;

            try
            {
                var parts = Encoding.UTF8.GetString(Convert.FromBase64String(license.Trim())).Split('|');
                if (parts.Length != 4 || !string.Equals(parts[0], Product, StringComparison.Ordinal))
                    return LicenseCheckResult.Invalid;

                var payload = string.Join("|", parts.Take(3));
                if (!string.Equals(parts[3], ComputeSignature(payload), StringComparison.Ordinal))
                    return LicenseCheckResult.Invalid;

                if (!DateTime.TryParseExact(parts[2], "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out expiresOn))
                    return LicenseCheckResult.Invalid;

                if (!string.Equals(parts[1], GetCurrentMacAddress(), StringComparison.Ordinal))
                    return LicenseCheckResult.WrongDevice;

                if (expiresOn.Date < DateTime.Today)
                    return LicenseCheckResult.Expired;

                return LicenseCheckResult.Valid;
            }
            catch
            {
                return LicenseCheckResult.Invalid;
            }
        }

        public static bool TryValidate(string license, out DateTime expiresOn)
        {
            return Check(license, out expiresOn) == LicenseCheckResult.Valid;
        }

        public static bool TryGetLicenseExpiry(out DateTime expiresOn)
        {
            return TryValidate(Config.local.license, out expiresOn);
        }

        public static string Describe(LicenseCheckResult result, DateTime expiresOn = default)
        {
            switch (result)
            {
                case LicenseCheckResult.Valid:
                    return string.Format(strings.licence_valid_until, expiresOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                case LicenseCheckResult.Expired:
                    return strings.licence_expired;
                case LicenseCheckResult.WrongDevice:
                    return strings.licence_wrong_device;
                case LicenseCheckResult.Missing:
                    return strings.licence_missing;
                default:
                    return strings.licence_invalid;
            }
        }

        public static string GetStatusText()
        {
            var result = Check(Config.local.license, out var expiresOn);
            return Describe(result, expiresOn);
        }

        public static string GetExpiryStatusText()
        {
            return TryGetLicenseExpiry(out var expiresOn)
                ? string.Format(strings.licence_valid_until, expiresOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
                : strings.licence_invalid;
        }

        public static bool CanGenerateLicense()
        {
            // Only a signed-in server admin may generate licences.
            // Do not use any local settings flag — that would be trivially bypassable.
            if (global.webSocketClient == null || !global.webSocketClient.isConnected || !global.isSignedIn)
                return false;

            var roles = global.webSocketClient.user?.roles;
            return roles != null && roles.Any(role =>
                string.Equals(role.name, "admin", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(role.name, "admins", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(role.name, "administrator", StringComparison.OrdinalIgnoreCase));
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
