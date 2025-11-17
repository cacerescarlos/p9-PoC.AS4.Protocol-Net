using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models.Enums;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models.Enums;
using System.Security.Cryptography.X509Certificates;
using System.Xml;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Contracts;

public interface IAS4EncryptionHandler
{
    Task<XmlDocument> EncryptMessageAsync(XmlDocument messageXml, List<X509Certificate2> recipientCertificates, EncryptionAlgorithm encryptionAlgorithm = EncryptionAlgorithm.Aes256Gcm, KeyWrapAlgorithm keyWrapAlgorithm = KeyWrapAlgorithm.RsaOaep, CancellationToken cancellationToken = default);
    Task<XmlElement> EncryptPayloadAsync(byte[] payloadData, string payloadId, List<X509Certificate2> recipientCertificates, EncryptionAlgorithm encryptionAlgorithm = EncryptionAlgorithm.Aes256Gcm, KeyWrapAlgorithm keyWrapAlgorithm = KeyWrapAlgorithm.RsaOaep, CancellationToken cancellationToken = default);
    Task<XmlDocument> DecryptMessageAsync(XmlDocument encryptedXml, X509Certificate2 recipientCertificate, CancellationToken cancellationToken = default);
    Task<byte[]> DecryptPayloadAsync(XmlElement encryptedElement, X509Certificate2 recipientCertificate, CancellationToken cancellationToken = default);
    Task<EncryptionInfo?> GetEncryptionInfoAsync(XmlDocument encryptedXml, CancellationToken cancellationToken = default);
    List<EncryptionAlgorithmInfo> GetSupportedAlgorithms();
}
