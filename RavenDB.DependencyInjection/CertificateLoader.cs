using System;
using System.IO;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Raven.DependencyInjection
{
    /// <summary>
    /// Loads a Raven client certificate from <see cref="RavenSettings.CertBytes"/> or <see cref="RavenSettings.CertFilePath"/>.
    /// </summary>
    internal static class CertificateLoader
    {
        /// <summary>
        /// Loads a PFX certificate from settings. A base64 payload in <see cref="RavenSettings.CertBytes"/>
        /// takes precedence over <see cref="RavenSettings.CertFilePath"/>. Returns <c>null</c> when neither is set.
        /// </summary>
        public static X509Certificate2? Load(RavenSettings? settings, string? contentRootPath)
        {
            if (settings == null)
            {
                return null;
            }

            if (!string.IsNullOrWhiteSpace(settings.CertBytes))
            {
                return FromBase64(settings.CertBytes, settings.CertPassword);
            }

            if (!string.IsNullOrEmpty(settings.CertFilePath))
            {
                return FromFile(settings.CertFilePath, settings.CertPassword, contentRootPath);
            }

            return null;
        }

        internal static X509Certificate2 FromBase64(string certBytes, string? certPassword)
        {
            byte[] raw;
            try
            {
                raw = Convert.FromBase64String(CompactBase64(certBytes));
            }
            catch (FormatException ex)
            {
                throw new InvalidOperationException("The RavenSettings:CertBytes value is not valid base64.", ex);
            }

            try
            {
                return new X509Certificate2(raw, certPassword);
            }
            catch (CryptographicException ex)
            {
                throw new InvalidOperationException("The RavenSettings:CertBytes value is not a valid PFX certificate.", ex);
            }
        }

        private static X509Certificate2 FromFile(string certFilePath, string? certPassword, string? contentRootPath)
        {
            var resolvedPath = Path.Combine(contentRootPath ?? string.Empty, certFilePath);
            if (!File.Exists(resolvedPath))
            {
                throw new InvalidOperationException($"The Raven certificate file, {certFilePath} is missing. Expected it at {resolvedPath}.");
            }

            return new X509Certificate2(resolvedPath, certPassword);
        }

        private static string CompactBase64(string value)
        {
            var span = value.AsSpan().Trim();
            var buffer = new char[span.Length];
            var written = 0;
            foreach (var c in span)
            {
                if (!char.IsWhiteSpace(c))
                {
                    buffer[written++] = c;
                }
            }

            return new string(buffer, 0, written);
        }
    }
}
