using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using Microsoft.Extensions.Logging;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Contracts;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models.Enums;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models.Enums;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Security
{
    /// <summary>
    /// Implementación de firmas digitales XML-DSIG para AS4
    /// 
    /// NOTA: Para producción, considerar integración con HSM para claves privadas,
    /// implementar timestamp authorities (TSA) para firmas con sello de tiempo,
    /// y auditoría completa de operaciones de firma.
    /// 
    /// Referencias:
    /// - XML-DSIG: https://www.w3.org/TR/2008/REC-xmldsig-core-20080610/
    /// - OASIS AS4 Profile v1.0: http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/profiles/AS4-profile/v1.0/
    /// </summary>
    public class AS4SignatureHandler : IAS4SignatureHandler
    {
        private readonly ILogger<AS4SignatureHandler> _logger;
        private readonly IAS4CertificateManager _certificateManager;

        private static readonly Dictionary<SignatureAlgorithm, SignatureAlgorithmInfo> AlgorithmMap = new()
        {
            {
                SignatureAlgorithm.RsaSha256,
                new SignatureAlgorithmInfo
                {
                    Algorithm = SignatureAlgorithm.RsaSha256,
                    Name = "RSA-SHA256",
                    Uri = SignedXml.XmlDsigRSASHA256Url,
                    DigestUri = SignedXml.XmlDsigSHA256Url,
                    MinimumKeySize = 2048,
                    IsRecommended = true
                }
            },
            {
                SignatureAlgorithm.EcdsaSha256,
                new SignatureAlgorithmInfo
                {
                    Algorithm = SignatureAlgorithm.EcdsaSha256,
                    Name = "ECDSA-SHA256",
                    Uri = "http://www.w3.org/2001/04/xmldsig-more#ecdsa-sha256",
                    DigestUri = SignedXml.XmlDsigSHA256Url,
                    MinimumKeySize = 256,
                    IsRecommended = true
                }
            },
            {
                SignatureAlgorithm.RsaSha512,
                new SignatureAlgorithmInfo
                {
                    Algorithm = SignatureAlgorithm.RsaSha512,
                    Name = "RSA-SHA512",
                    Uri = SignedXml.XmlDsigRSASHA512Url,
                    DigestUri = SignedXml.XmlDsigSHA512Url,
                    MinimumKeySize = 2048,
                    IsRecommended = false
                }
            }
        };

        public AS4SignatureHandler(
            ILogger<AS4SignatureHandler> logger,
            IAS4CertificateManager certificateManager)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _certificateManager = certificateManager ?? throw new ArgumentNullException(nameof(certificateManager));
        }

        public Task<XmlDocument> SignMessageAsync(
            XmlDocument messageXml,
            X509Certificate2 certificate,
            SignatureAlgorithm signatureAlgorithm = SignatureAlgorithm.RsaSha256,
            CancellationToken cancellationToken = default)
        {
            if (messageXml == null)
                throw new ArgumentNullException(nameof(messageXml));
            if (certificate == null)
                throw new ArgumentNullException(nameof(certificate));
            if (!certificate.HasPrivateKey)
                throw new ArgumentException("Certificate must have a private key", nameof(certificate));

            _logger.LogInformation(
                "Signing message with certificate {Subject} using algorithm {Algorithm}",
                certificate.Subject, signatureAlgorithm);

            try
            {
                var algorithmInfo = AlgorithmMap[signatureAlgorithm];
                var signedXml = new SignedXml(messageXml)
                {
                    SigningKey = GetPrivateKey(certificate, signatureAlgorithm)
                };

                var reference = new Reference
                {
                    Uri = "",
                    DigestMethod = algorithmInfo.DigestUri
                };
                reference.AddTransform(new XmlDsigEnvelopedSignatureTransform());
                reference.AddTransform(new XmlDsigC14NTransform());
                
                signedXml.AddReference(reference);

                var keyInfo = new KeyInfo();
                keyInfo.AddClause(new KeyInfoX509Data(certificate));
                signedXml.KeyInfo = keyInfo;

                signedXml.SignedInfo.SignatureMethod = algorithmInfo.Uri;
                signedXml.ComputeSignature();

                var signatureElement = signedXml.GetXml();
                if (messageXml.DocumentElement == null)
                    throw new SignatureException("Document element is null");
                    
                messageXml.DocumentElement.AppendChild(
                    messageXml.ImportNode(signatureElement, true));

                _logger.LogInformation(
                    "Message signed successfully with {Algorithm}",
                    algorithmInfo.Name);

                return Task.FromResult(messageXml);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error signing message");
                throw new SignatureException("Failed to sign message", ex);
            }
        }

        public Task<XmlElement> SignPayloadAsync(
            byte[] payloadData,
            string payloadId,
            X509Certificate2 certificate,
            SignatureAlgorithm signatureAlgorithm = SignatureAlgorithm.RsaSha256,
            CancellationToken cancellationToken = default)
        {
            if (payloadData == null || payloadData.Length == 0)
                throw new ArgumentException("Payload data cannot be null or empty", nameof(payloadData));
            if (string.IsNullOrWhiteSpace(payloadId))
                throw new ArgumentException("Payload ID cannot be null or empty", nameof(payloadId));
            if (certificate == null)
                throw new ArgumentNullException(nameof(certificate));
            if (!certificate.HasPrivateKey)
                throw new ArgumentException("Certificate must have a private key", nameof(certificate));

            _logger.LogInformation(
                "Signing payload {PayloadId} with certificate {Subject}",
                payloadId, certificate.Subject);

            try
            {
                var algorithmInfo = AlgorithmMap[signatureAlgorithm];
                var doc = new XmlDocument();
                var signedXml = new SignedXml(doc)
                {
                    SigningKey = GetPrivateKey(certificate, signatureAlgorithm)
                };

                var reference = new Reference
                {
                    Uri = "#" + payloadId,
                    DigestMethod = algorithmInfo.DigestUri
                };
                reference.AddTransform(new XmlDsigC14NTransform());

                var textNode = doc.CreateTextNode(Convert.ToBase64String(payloadData));
                var nodeList = textNode.SelectNodes(".");
                
                var dataObject = new DataObject
                {
                    Id = payloadId,
                    Data = nodeList ?? throw new SignatureException("Failed to create XML nodes for payload data")
                };
                signedXml.AddObject(dataObject);
                signedXml.AddReference(reference);

                var keyInfo = new KeyInfo();
                keyInfo.AddClause(new KeyInfoX509Data(certificate));
                signedXml.KeyInfo = keyInfo;

                signedXml.SignedInfo.SignatureMethod = algorithmInfo.Uri;
                signedXml.ComputeSignature();

                _logger.LogInformation(
                    "Payload {PayloadId} signed successfully",
                    payloadId);

                return Task.FromResult(signedXml.GetXml());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error signing payload {PayloadId}", payloadId);
                throw new SignatureException($"Failed to sign payload {payloadId}", ex);
            }
        }

        public async Task<SignatureVerificationResult> VerifySignatureAsync(
            XmlDocument signedXml,
            bool validateCertificate = true,
            CancellationToken cancellationToken = default)
        {
            if (signedXml == null)
                throw new ArgumentNullException(nameof(signedXml));

            _logger.LogInformation("Verifying XML signature");

            var result = new SignatureVerificationResult();

            try
            {
                var signatureNode = signedXml.GetElementsByTagName("Signature", SignedXml.XmlDsigNamespaceUrl);
                if (signatureNode.Count == 0)
                {
                    result.Errors.Add("No signature element found");
                    _logger.LogError("No signature element found in XML");
                    return result;
                }

                var signedXmlObj = new SignedXml(signedXml);
                signedXmlObj.LoadXml((XmlElement)signatureNode[0]!);

                var certificate = GetCertificateFromSignature(signedXmlObj);
                if (certificate == null)
                {
                    result.Errors.Add("Certificate not found in signature");
                    _logger.LogError("Certificate not found in signature");
                    return result;
                }

                result.SignerCertificate = certificate;
                result.SignatureAlgorithm = signedXmlObj.SignatureMethod;

                result.SignatureValid = signedXmlObj.CheckSignature(certificate, verifySignatureOnly: true);
                
                if (!result.SignatureValid)
                {
                    result.Errors.Add("Signature cryptographic verification failed");
                    _logger.LogError("Signature verification failed");
                }

                if (validateCertificate)
                {
                    var certValidation = await _certificateManager.ValidateCertificateChainAsync(
                        certificate,
                        X509RevocationMode.Online,
                        cancellationToken);

                    result.CertificateValid = certValidation.IsValid;
                    result.Errors.AddRange(certValidation.Errors);
                    result.Warnings.AddRange(certValidation.Warnings);

                    if (!certValidation.IsValid)
                    {
                        _logger.LogWarning(
                            "Certificate validation failed for {Subject}",
                            certificate.Subject);
                    }
                }
                else
                {
                    result.CertificateValid = true;
                }

                result.IsValid = result.SignatureValid && result.CertificateValid;

                _logger.LogInformation(
                    "Signature verification completed: IsValid={IsValid}, SignatureValid={SignatureValid}, CertificateValid={CertificateValid}",
                    result.IsValid, result.SignatureValid, result.CertificateValid);

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error verifying signature");
                result.Errors.Add($"Exception during verification: {ex.Message}");
                return result;
            }
        }

        public async Task<SignatureVerificationResult> VerifyPayloadSignatureAsync(
            byte[] payloadData,
            XmlElement signatureElement,
            bool validateCertificate = true,
            CancellationToken cancellationToken = default)
        {
            if (payloadData == null || payloadData.Length == 0)
                throw new ArgumentException("Payload data cannot be null or empty", nameof(payloadData));
            if (signatureElement == null)
                throw new ArgumentNullException(nameof(signatureElement));

            _logger.LogInformation("Verifying payload signature");

            var result = new SignatureVerificationResult();

            try
            {
                var doc = new XmlDocument();
                doc.LoadXml(signatureElement.OuterXml);

                var signedXml = new SignedXml(doc);
                signedXml.LoadXml((XmlElement)doc.DocumentElement!);

                var certificate = GetCertificateFromSignature(signedXml);
                if (certificate == null)
                {
                    result.Errors.Add("Certificate not found in signature");
                    return result;
                }

                result.SignerCertificate = certificate;
                result.SignatureValid = signedXml.CheckSignature(certificate, verifySignatureOnly: true);

                if (!result.SignatureValid)
                {
                    result.Errors.Add("Payload signature verification failed");
                }

                if (validateCertificate)
                {
                    var certValidation = await _certificateManager.ValidateCertificateChainAsync(
                        certificate,
                        X509RevocationMode.Online,
                        cancellationToken);

                    result.CertificateValid = certValidation.IsValid;
                    result.Errors.AddRange(certValidation.Errors);
                    result.Warnings.AddRange(certValidation.Warnings);
                }
                else
                {
                    result.CertificateValid = true;
                }

                result.IsValid = result.SignatureValid && result.CertificateValid;

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error verifying payload signature");
                result.Errors.Add($"Exception during verification: {ex.Message}");
                return result;
            }
        }

        public Task<X509Certificate2?> GetSignerCertificateAsync(
            XmlDocument signedXml,
            CancellationToken cancellationToken = default)
        {
            if (signedXml == null)
                throw new ArgumentNullException(nameof(signedXml));

            try
            {
                var signatureNode = signedXml.GetElementsByTagName("Signature", SignedXml.XmlDsigNamespaceUrl);
                if (signatureNode.Count == 0)
                    return Task.FromResult<X509Certificate2?>(null);

                var signedXmlObj = new SignedXml(signedXml);
                signedXmlObj.LoadXml((XmlElement)signatureNode[0]!);

                var certificate = GetCertificateFromSignature(signedXmlObj);
                return Task.FromResult<X509Certificate2?>(certificate);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error extracting signer certificate");
                return Task.FromResult<X509Certificate2?>(null);
            }
        }

        public List<SignatureAlgorithmInfo> GetSupportedAlgorithms()
        {
            return AlgorithmMap.Values.ToList();
        }

        private static AsymmetricAlgorithm GetPrivateKey(
            X509Certificate2 certificate,
            SignatureAlgorithm algorithm)
        {
            return algorithm switch
            {
                SignatureAlgorithm.EcdsaSha256 => certificate.GetECDsaPrivateKey()
                    ?? throw new InvalidOperationException("Certificate does not contain an ECDSA private key"),
                _ => certificate.GetRSAPrivateKey()
                    ?? throw new InvalidOperationException("Certificate does not contain an RSA private key")
            };
        }

        private static X509Certificate2? GetCertificateFromSignature(SignedXml signedXml)
        {
            if (signedXml.KeyInfo == null)
                return null;

            foreach (KeyInfoClause clause in signedXml.KeyInfo)
            {
                if (clause is KeyInfoX509Data x509Data)
                {
                    var certs = x509Data.Certificates;
                    if (certs != null && certs.Count > 0)
                    {
                        return (X509Certificate2)certs[0]!;
                    }
                }
            }

            return null;
        }
    }

    public class SignatureException : Exception
    {
        public SignatureException(string message) : base(message) { }
        public SignatureException(string message, Exception innerException)
            : base(message, innerException) { }
    }
}
