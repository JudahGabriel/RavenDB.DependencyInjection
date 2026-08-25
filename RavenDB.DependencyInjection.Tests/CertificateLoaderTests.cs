using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Raven.DependencyInjection;
using Xunit;

namespace RavenDB.DependencyInjection.Tests;

public class CertificateLoaderTests
{
    private const string Password = "p@ssw0rd";

    [Fact]
    public void CertBytes_LoadsPfx()
    {
        var (_, base64) = CreatePfx(Password);
        var settings = new RavenSettings
        {
            CertBytes = base64,
            CertPassword = Password
        };

        using var cert = CertificateLoader.Load(settings, contentRootPath: null);

        Assert.NotNull(cert);
        Assert.Equal("CN=raven-di-test", cert.Subject);
    }

    [Fact]
    public void CertBytes_LoadsPasswordlessPfx()
    {
        var (_, base64) = CreatePfx(password: null);
        var settings = new RavenSettings { CertBytes = base64 };

        using var cert = CertificateLoader.Load(settings, contentRootPath: null);

        Assert.NotNull(cert);
        Assert.Equal("CN=raven-di-test", cert.Subject);
    }

    [Fact]
    public void CertBytes_IgnoresWhitespaceInBase64()
    {
        var (_, base64) = CreatePfx(Password);
        var wrapped = $"  {base64[..10]}\n{base64[10..]}  ";
        var settings = new RavenSettings
        {
            CertBytes = wrapped,
            CertPassword = Password
        };

        using var cert = CertificateLoader.Load(settings, contentRootPath: null);

        Assert.NotNull(cert);
    }

    [Fact]
    public void CertBytes_TakesPrecedenceOverMissingFile()
    {
        var (_, base64) = CreatePfx(Password);
        var settings = new RavenSettings
        {
            CertBytes = base64,
            CertPassword = Password,
            CertFilePath = "does-not-exist.pfx"
        };

        using var cert = CertificateLoader.Load(settings, contentRootPath: Path.GetTempPath());

        Assert.NotNull(cert);
        Assert.Equal("CN=raven-di-test", cert.Subject);
    }

    [Fact]
    public void CertFilePath_LoadsPfxFromContentRoot()
    {
        var (pfx, _) = CreatePfx(Password);
        var root = Path.Combine(Path.GetTempPath(), "raven-di-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var fileName = "cluster.pfx";
        File.WriteAllBytes(Path.Combine(root, fileName), pfx);

        try
        {
            var settings = new RavenSettings
            {
                CertFilePath = fileName,
                CertPassword = Password
            };

            using var cert = CertificateLoader.Load(settings, root);

            Assert.NotNull(cert);
            Assert.Equal("CN=raven-di-test", cert.Subject);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void MissingCertFile_Throws()
    {
        var settings = new RavenSettings { CertFilePath = "missing.pfx" };

        var ex = Assert.Throws<InvalidOperationException>(() => CertificateLoader.Load(settings, "/tmp"));

        Assert.Contains("missing.pfx", ex.Message);
        Assert.Contains("/tmp", ex.Message);
    }

    [Fact]
    public void InvalidBase64_Throws()
    {
        var settings = new RavenSettings { CertBytes = "%%%not-base64%%%" };

        var ex = Assert.Throws<InvalidOperationException>(() => CertificateLoader.Load(settings, null));

        Assert.Equal("The RavenSettings:CertBytes value is not valid base64.", ex.Message);
    }

    [Fact]
    public void ValidBase64ButNotPfx_Throws()
    {
        var settings = new RavenSettings { CertBytes = Convert.ToBase64String(new byte[] { 1, 2, 3, 4 }) };

        var ex = Assert.Throws<InvalidOperationException>(() => CertificateLoader.Load(settings, null));

        Assert.Equal("The RavenSettings:CertBytes value is not a valid PFX certificate.", ex.Message);
    }

    [Fact]
    public void NeitherSource_ReturnsNull()
    {
        Assert.Null(CertificateLoader.Load(new RavenSettings(), contentRootPath: null));
        Assert.Null(CertificateLoader.Load(null, contentRootPath: null));
    }

    [Fact]
    public void EmptyCertBytes_FallsBackToFile()
    {
        var (pfx, _) = CreatePfx(Password);
        var root = Path.Combine(Path.GetTempPath(), "raven-di-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        File.WriteAllBytes(Path.Combine(root, "cluster.pfx"), pfx);

        try
        {
            var settings = new RavenSettings
            {
                CertBytes = "   ",
                CertFilePath = "cluster.pfx",
                CertPassword = Password
            };

            using var cert = CertificateLoader.Load(settings, root);

            Assert.NotNull(cert);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void UserSecretsStyleConfiguration_BindsAndLoadsCertBytes()
    {
        var (_, base64) = CreatePfx(Password);
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["RavenSettings:Urls:0"] = "https://a.example.ravendb.cloud",
                ["RavenSettings:DatabaseName"] = "Demo",
                ["RavenSettings:CertBytes"] = base64,
                ["RavenSettings:CertPassword"] = Password
            })
            .Build();

        var setup = new RavenOptionsSetup(new StubHostEnvironment(), config);
        var options = new RavenOptions();
        setup.Configure(options);
        setup.PostConfigure(null, options);

        Assert.NotNull(options.Certificate);
        Assert.Equal("CN=raven-di-test", options.Certificate.Subject);
        Assert.Equal(base64, options.Settings?.CertBytes);
        Assert.Equal(Password, options.Settings?.CertPassword);
    }

    private static (byte[] Pfx, string Base64) CreatePfx(string? password)
    {
        using var ecdsa = ECDsa.Create();
        var request = new CertificateRequest("CN=raven-di-test", ecdsa, HashAlgorithmName.SHA256);
        using var cert = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        var pfx = password is null
            ? cert.Export(X509ContentType.Pfx)
            : cert.Export(X509ContentType.Pfx, password);
        return (pfx, Convert.ToBase64String(pfx));
    }

    private sealed class StubHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Development";
        public string ApplicationName { get; set; } = "Tests";
        public string ContentRootPath { get; set; } = Path.GetTempPath();
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
