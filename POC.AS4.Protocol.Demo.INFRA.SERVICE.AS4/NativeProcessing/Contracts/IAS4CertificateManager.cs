using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models.Enums;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models.Enums;
using System.Security.Cryptography.X509Certificates;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Contracts;

public interface IAS4CertificateManager
{
    Task<X509Certificate2> LoadCertificateAsync(string thumbprint, StoreLocation storeLocation = StoreLocation.CurrentUser, StoreName storeName = StoreName.My, CancellationToken cancellationToken = default);
    Task<X509Certificate2> LoadCertificateFromFileAsync(string certificateFilePath, string? password = null, CancellationToken cancellationToken = default);
    Task<CertificateValidationResult> ValidateCertificateChainAsync(X509Certificate2 certificate, X509RevocationMode revocationMode = X509RevocationMode.Online, CancellationToken cancellationToken = default);
    Task<CertificateRevocationStatus> CheckRevocationStatusAsync(X509Certificate2 certificate, X509Certificate2 issuerCertificate, CancellationToken cancellationToken = default);
    Task<List<X509Certificate2>> GetCertificatesAsync(StoreLocation storeLocation = StoreLocation.CurrentUser, StoreName storeName = StoreName.My, bool validOnly = true, CancellationToken cancellationToken = default);
    bool IsExpiringSoon(X509Certificate2 certificate, int daysThreshold = 30);
    CertificateInfo GetCertificateInfo(X509Certificate2 certificate);
}
