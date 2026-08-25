using Microsoft.Extensions.Hosting;
using System;

namespace Raven.DependencyInjection
{
    /// <summary>
    /// Contains settings for RavenDB, such as the URL to the database.
    /// </summary>
    public class RavenSettings
    {
        /// <summary>
        /// The URLs where the database resides.
        /// </summary>
        public string[] Urls { get; set; } = Array.Empty<string>();

        /// <summary>
        /// The name of the database.
        /// </summary>
        public string DatabaseName { get; set; } = string.Empty;

        /// <summary>
        /// The file path to the PFX certificate to use to connect to Raven. This should be a path relative to <see cref="IHostEnvironment.ContentRootPath"/>. For example, if the cert is named foo.pfx and in the same directory as your deployed assemblies, this should be set to "foo.pfx". If null or empty, no certificate will be used unless <see cref="CertBytes"/> is set.
        /// </summary>
        public string? CertFilePath { get; set; }

        /// <summary>
        /// Base64-encoded PFX certificate payload. Use this when the certificate is stored in configuration
        /// such as .NET User Secrets, environment variables, or a secret store, rather than as a file.
        /// If both <see cref="CertBytes"/> and <see cref="CertFilePath"/> are set, <see cref="CertBytes"/> takes precedence.
        /// </summary>
        public string? CertBytes { get; set; }
        
        /// <summary>
        /// The password to use for the certificate. Applies to both <see cref="CertFilePath"/> and <see cref="CertBytes"/>.
        /// </summary>
        public string? CertPassword { get; set; }
    }
}