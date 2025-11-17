using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models.Enums;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models.Enums;
using System.Security.Cryptography.X509Certificates;
using System.Xml;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Contracts;

public interface IAS4SignatureHandler
{
    Task<XmlDocument> SignMessageAsync(XmlDocument messageXml, X509Certificate2 certificate, SignatureAlgorithm signatureAlgorithm = SignatureAlgorithm.RsaSha256, CancellationToken cancellationToken = default);
    Task<XmlElement> SignPayloadAsync(byte[] payloadData, string payloadId, X509Certificate2 certificate, SignatureAlgorithm signatureAlgorithm = SignatureAlgorithm.RsaSha256, CancellationToken cancellationToken = default);
    Task<SignatureVerificationResult> VerifySignatureAsync(XmlDocument signedXml, bool validateCertificate = true, CancellationToken cancellationToken = default);
    Task<SignatureVerificationResult> VerifyPayloadSignatureAsync(byte[] payloadData, XmlElement signatureElement, bool validateCertificate = true, CancellationToken cancellationToken = default);
    Task<X509Certificate2?> GetSignerCertificateAsync(XmlDocument signedXml, CancellationToken cancellationToken = default);
    List<SignatureAlgorithmInfo> GetSupportedAlgorithms();
}
