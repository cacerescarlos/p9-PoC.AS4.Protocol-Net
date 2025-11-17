using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Configuration.Settings;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Configuration;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Contracts;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models.Enums;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models.Enums;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Security
{
    /// <summary>
    /// Implementación MOCK de gestión de certificados X.509 para AS4
    /// 
    /// NOTA: Para producción, implementar validación OCSP real contra servidores OCSP,
    /// integración con HSM para claves privadas, y auditoría completa de operaciones.
    /// 
    /// Referencias:
    /// - OASIS AS4 Profile v1.0: http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/profiles/AS4-profile/v1.0/
    /// - RFC 5280: X.509 PKI Certificate and CRL Profile
    /// - RFC 6960: Online Certificate Status Protocol (OCSP)
    /// </summary>
    public class AS4CertificateManager : IAS4CertificateManager
    {
        private readonly ILogger<AS4CertificateManager> _logger;
        private readonly AS4Settings _settings;

        public AS4CertificateManager(
            ILogger<AS4CertificateManager> logger,
            IOptions<AS4Settings> settings)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _settings = settings?.Value ?? throw new ArgumentNullException(nameof(settings));
        }

        public Task<X509Certificate2> LoadCertificateAsync(
            string thumbprint,
            StoreLocation storeLocation = StoreLocation.CurrentUser,
            StoreName storeName = StoreName.My,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(thumbprint))
                throw new ArgumentException("Thumbprint cannot be null or empty", nameof(thumbprint));

            _logger.LogInformation(
                "Loading certificate with thumbprint {Thumbprint} from {StoreLocation}/{StoreName}",
                thumbprint, storeLocation, storeName);

            X509Store? store = null;
            try
            {
                store = new X509Store(storeName, storeLocation);
                store.Open(OpenFlags.ReadOnly);

                var certificates = store.Certificates
                    .Find(X509FindType.FindByThumbprint, thumbprint, validOnly: false);

                if (certificates.Count == 0)
                {
                    _logger.LogError(
                        "Certificate with thumbprint {Thumbprint} not found in {StoreLocation}/{StoreName}",
                        thumbprint, storeLocation, storeName);
                    throw new CertificateNotFoundException(
                        $"Certificate with thumbprint {thumbprint} not found");
                }

                var certificate = certificates[0];
                
                _logger.LogInformation(
                    "Certificate loaded successfully: Subject={Subject}, Expires={Expiry}",
                    certificate.Subject, certificate.NotAfter);

                return Task.FromResult(certificate);
            }
            finally
            {
                store?.Close();
            }
        }

        public Task<X509Certificate2> LoadCertificateFromFileAsync(
            string filePath,
            string? password = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("File path cannot be null or empty", nameof(filePath));

            if (!System.IO.File.Exists(filePath))
            {
                _logger.LogError("Certificate file not found: {FilePath}", filePath);
                throw new System.IO.FileNotFoundException($"Certificate file not found: {filePath}");
            }

            _logger.LogInformation("Loading certificate from file: {FilePath}", filePath);

            try
            {
                var certificate = string.IsNullOrEmpty(password)
                    ? new X509Certificate2(filePath)
                    : new X509Certificate2(filePath, password);

                if (!certificate.HasPrivateKey)
                {
                    _logger.LogWarning(
                        "Certificate loaded from {FilePath} does not contain a private key",
                        filePath);
                }

                _logger.LogInformation(
                    "Certificate loaded from file: Subject={Subject}, Expires={Expiry}",
                    certificate.Subject, certificate.NotAfter);

                return Task.FromResult(certificate);
            }
            catch (CryptographicException ex)
            {
                _logger.LogError(ex, "Failed to load certificate from {FilePath}", filePath);
                throw new CertificateLoadException($"Failed to load certificate from {filePath}", ex);
            }
        }

        public Task<CertificateValidationResult> ValidateCertificateChainAsync(
            X509Certificate2 certificate,
            X509RevocationMode revocationMode = X509RevocationMode.Online,
            CancellationToken cancellationToken = default)
        {
            if (certificate == null)
                throw new ArgumentNullException(nameof(certificate));

            _logger.LogInformation(
                "Validating certificate chain for {Subject} with revocation mode {RevocationMode}",
                certificate.Subject, revocationMode);

            var result = new CertificateValidationResult
            {
                ValidFrom = certificate.NotBefore,
                ValidTo = certificate.NotAfter,
                IsExpired = DateTime.UtcNow < certificate.NotBefore || DateTime.UtcNow > certificate.NotAfter
            };

            using var chain = new X509Chain();
            chain.ChainPolicy.RevocationMode = revocationMode;
            chain.ChainPolicy.RevocationFlag = X509RevocationFlag.EntireChain;
            chain.ChainPolicy.VerificationFlags = X509VerificationFlags.NoFlag;
            chain.ChainPolicy.UrlRetrievalTimeout = TimeSpan.FromSeconds(30);

            result.IsValid = chain.Build(certificate);
            result.StatusFlags = chain.ChainStatus.Aggregate(
                X509ChainStatusFlags.NoError,
                (flags, status) => flags | status.Status);

            foreach (var status in chain.ChainStatus)
            {
                var message = $"{status.Status}: {status.StatusInformation}";
                
                if (IsErrorStatus(status.Status))
                {
                    result.Errors.Add(message);
                    _logger.LogError("Certificate validation error: {Error}", message);
                }
                else
                {
                    result.Warnings.Add(message);
                    _logger.LogWarning("Certificate validation warning: {Warning}", message);
                }

                if (status.Status == X509ChainStatusFlags.Revoked)
                {
                    result.IsRevoked = true;
                    result.RevocationReason = status.StatusInformation;
                }
            }

            if (result.IsExpired)
            {
                var error = $"Certificate expired on {certificate.NotAfter:yyyy-MM-dd}";
                result.Errors.Add(error);
                _logger.LogError("Certificate validation error: {Error}", error);
            }

            _logger.LogInformation(
                "Certificate validation completed: IsValid={IsValid}, Errors={ErrorCount}, Warnings={WarningCount}",
                result.IsValid, result.Errors.Count, result.Warnings.Count);

            return Task.FromResult(result);
        }

        public async Task<CertificateRevocationStatus> CheckRevocationStatusAsync(
            X509Certificate2 certificate,
            X509Certificate2 issuerCertificate,
            CancellationToken cancellationToken = default)
        {
            if (certificate == null)
                throw new ArgumentNullException(nameof(certificate));
            if (issuerCertificate == null)
                throw new ArgumentNullException(nameof(issuerCertificate));

            _logger.LogInformation(
                "Checking revocation status for certificate {Subject}",
                certificate.Subject);

            try
            {
                var validationResult = await ValidateCertificateChainAsync(
                    certificate,
                    X509RevocationMode.Online,
                    cancellationToken);

                if (validationResult.IsRevoked)
                {
                    _logger.LogWarning(
                        "Certificate {Subject} is REVOKED: {Reason}",
                        certificate.Subject, validationResult.RevocationReason);
                    return CertificateRevocationStatus.Revoked;
                }

                var hasRevocationError = validationResult.StatusFlags.HasFlag(
                    X509ChainStatusFlags.RevocationStatusUnknown) ||
                    validationResult.StatusFlags.HasFlag(
                    X509ChainStatusFlags.OfflineRevocation);

                if (hasRevocationError)
                {
                    _logger.LogWarning(
                        "Revocation status unknown for certificate {Subject}",
                        certificate.Subject);
                    return CertificateRevocationStatus.Unknown;
                }

                _logger.LogInformation(
                    "Certificate {Subject} revocation status: GOOD",
                    certificate.Subject);
                return CertificateRevocationStatus.Good;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error checking revocation status for certificate {Subject}",
                    certificate.Subject);
                return CertificateRevocationStatus.Unknown;
            }
        }

        public Task<List<X509Certificate2>> GetCertificatesAsync(
            StoreLocation storeLocation = StoreLocation.CurrentUser,
            StoreName storeName = StoreName.My,
            bool validOnly = true,
            CancellationToken cancellationToken = default)
        {
            _logger.LogInformation(
                "Getting certificates from {StoreLocation}/{StoreName}, validOnly={ValidOnly}",
                storeLocation, storeName, validOnly);

            X509Store? store = null;
            try
            {
                store = new X509Store(storeName, storeLocation);
                store.Open(OpenFlags.ReadOnly);

                var certificates = validOnly
                    ? store.Certificates
                        .Cast<X509Certificate2>()
                        .Where(c => DateTime.UtcNow >= c.NotBefore && DateTime.UtcNow <= c.NotAfter)
                        .ToList()
                    : store.Certificates.Cast<X509Certificate2>().ToList();

                _logger.LogInformation(
                    "Found {Count} certificates in {StoreLocation}/{StoreName}",
                    certificates.Count, storeLocation, storeName);

                return Task.FromResult(certificates);
            }
            finally
            {
                store?.Close();
            }
        }

        public bool IsExpiringSoon(X509Certificate2 certificate, int warningDays = 30)
        {
            if (certificate == null)
                throw new ArgumentNullException(nameof(certificate));

            var daysUntilExpiration = (certificate.NotAfter - DateTime.UtcNow).TotalDays;
            var isExpiring = daysUntilExpiration <= warningDays && daysUntilExpiration > 0;

            if (isExpiring)
            {
                _logger.LogWarning(
                    "Certificate {Subject} expires in {Days} days (on {ExpiryDate})",
                    certificate.Subject, (int)daysUntilExpiration, certificate.NotAfter);
            }

            return isExpiring;
        }

        public CertificateInfo GetCertificateInfo(X509Certificate2 certificate)
        {
            if (certificate == null)
                throw new ArgumentNullException(nameof(certificate));

            var daysUntilExpiration = (certificate.NotAfter - DateTime.UtcNow).Days;

            var info = new CertificateInfo
            {
                Subject = certificate.Subject,
                Issuer = certificate.Issuer,
                Thumbprint = certificate.Thumbprint,
                SerialNumber = certificate.SerialNumber,
                ValidFrom = certificate.NotBefore,
                ValidTo = certificate.NotAfter,
                DaysUntilExpiration = daysUntilExpiration,
                HasPrivateKey = certificate.HasPrivateKey,
                SignatureAlgorithm = certificate.SignatureAlgorithm.FriendlyName ?? "Unknown",
                KeySize = GetKeySize(certificate)
            };

            foreach (var extension in certificate.Extensions)
            {
                if (extension is X509KeyUsageExtension keyUsage)
                {
                    info.KeyUsages.AddRange(GetKeyUsageFlags(keyUsage.KeyUsages));
                }
                else if (extension is X509EnhancedKeyUsageExtension enhancedKeyUsage)
                {
                    info.EnhancedKeyUsages.AddRange(
                        enhancedKeyUsage.EnhancedKeyUsages
                            .Cast<Oid>()
                            .Select(oid => oid.FriendlyName ?? oid.Value ?? "Unknown"));
                }
            }

            return info;
        }

        private static bool IsErrorStatus(X509ChainStatusFlags status)
        {
            var errorFlags = new[]
            {
                X509ChainStatusFlags.NotTimeValid,
                X509ChainStatusFlags.NotTimeNested,
                X509ChainStatusFlags.Revoked,
                X509ChainStatusFlags.NotSignatureValid,
                X509ChainStatusFlags.NotValidForUsage,
                X509ChainStatusFlags.UntrustedRoot,
                X509ChainStatusFlags.RevocationStatusUnknown,
                X509ChainStatusFlags.Cyclic,
                X509ChainStatusFlags.InvalidExtension,
                X509ChainStatusFlags.InvalidPolicyConstraints,
                X509ChainStatusFlags.InvalidBasicConstraints,
                X509ChainStatusFlags.InvalidNameConstraints,
                X509ChainStatusFlags.HasNotSupportedNameConstraint,
                X509ChainStatusFlags.HasNotDefinedNameConstraint,
                X509ChainStatusFlags.HasNotPermittedNameConstraint,
                X509ChainStatusFlags.HasExcludedNameConstraint,
                X509ChainStatusFlags.PartialChain,
                X509ChainStatusFlags.CtlNotTimeValid,
                X509ChainStatusFlags.CtlNotSignatureValid,
                X509ChainStatusFlags.CtlNotValidForUsage
            };

            return errorFlags.Any(flag => status.HasFlag(flag));
        }

        private static int GetKeySize(X509Certificate2 certificate)
        {
            try
            {
                using var key = certificate.GetRSAPublicKey();
                if (key != null)
                    return key.KeySize;

                using var ecKey = certificate.GetECDsaPublicKey();
                if (ecKey != null)
                    return ecKey.KeySize;

                return 0;
            }
            catch
            {
                return 0;
            }
        }

        private static List<string> GetKeyUsageFlags(X509KeyUsageFlags flags)
        {
            var usages = new List<string>();

            if (flags.HasFlag(X509KeyUsageFlags.DigitalSignature))
                usages.Add("DigitalSignature");
            if (flags.HasFlag(X509KeyUsageFlags.NonRepudiation))
                usages.Add("NonRepudiation");
            if (flags.HasFlag(X509KeyUsageFlags.KeyEncipherment))
                usages.Add("KeyEncipherment");
            if (flags.HasFlag(X509KeyUsageFlags.DataEncipherment))
                usages.Add("DataEncipherment");
            if (flags.HasFlag(X509KeyUsageFlags.KeyAgreement))
                usages.Add("KeyAgreement");
            if (flags.HasFlag(X509KeyUsageFlags.KeyCertSign))
                usages.Add("KeyCertSign");
            if (flags.HasFlag(X509KeyUsageFlags.CrlSign))
                usages.Add("CrlSign");
            if (flags.HasFlag(X509KeyUsageFlags.EncipherOnly))
                usages.Add("EncipherOnly");
            if (flags.HasFlag(X509KeyUsageFlags.DecipherOnly))
                usages.Add("DecipherOnly");

            return usages;
        }
    }

    public class CertificateNotFoundException : Exception
    {
        public CertificateNotFoundException(string message) : base(message) { }
        public CertificateNotFoundException(string message, Exception innerException)
            : base(message, innerException) { }
    }

    public class CertificateLoadException : Exception
    {
        public CertificateLoadException(string message) : base(message) { }
        public CertificateLoadException(string message, Exception innerException)
            : base(message, innerException) { }
    }
}
