using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Text;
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
    /// Implementación de cifrado XML para AS4
    /// 
    /// NOTA: Para producción, implementar soporte completo de AES-GCM,
    /// integración con HSM para operaciones de descifrado,
    /// y validación robusta de destinatarios autorizados.
    /// 
    /// Referencias:
    /// - XML Encryption: https://www.w3.org/TR/2013/REC-xmlenc-core1-20130411/
    /// - OASIS AS4 Profile v1.0: http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/profiles/AS4-profile/v1.0/
    /// </summary>
    public class AS4EncryptionHandler : IAS4EncryptionHandler
    {
        private readonly ILogger<AS4EncryptionHandler> _logger;

        private static readonly Dictionary<EncryptionAlgorithm, EncryptionAlgorithmInfo> EncryptionAlgorithmMap = new()
        {
            {
                EncryptionAlgorithm.Aes128Gcm,
                new EncryptionAlgorithmInfo
                {
                    Algorithm = EncryptionAlgorithm.Aes128Gcm,
                    Name = "AES-128-GCM",
                    Uri = EncryptedXml.XmlEncAES128Url,
                    KeySize = 128,
                    IsRecommended = true,
                    Mode = "GCM"
                }
            },
            {
                EncryptionAlgorithm.Aes256Gcm,
                new EncryptionAlgorithmInfo
                {
                    Algorithm = EncryptionAlgorithm.Aes256Gcm,
                    Name = "AES-256-GCM",
                    Uri = EncryptedXml.XmlEncAES256Url,
                    KeySize = 256,
                    IsRecommended = true,
                    Mode = "GCM"
                }
            },
            {
                EncryptionAlgorithm.Aes128Cbc,
                new EncryptionAlgorithmInfo
                {
                    Algorithm = EncryptionAlgorithm.Aes128Cbc,
                    Name = "AES-128-CBC",
                    Uri = EncryptedXml.XmlEncAES128Url,
                    KeySize = 128,
                    IsRecommended = false,
                    Mode = "CBC"
                }
            },
            {
                EncryptionAlgorithm.Aes256Cbc,
                new EncryptionAlgorithmInfo
                {
                    Algorithm = EncryptionAlgorithm.Aes256Cbc,
                    Name = "AES-256-CBC",
                    Uri = EncryptedXml.XmlEncAES256Url,
                    KeySize = 256,
                    IsRecommended = false,
                    Mode = "CBC"
                }
            }
        };

        private static readonly Dictionary<KeyWrapAlgorithm, KeyWrapAlgorithmInfo> KeyWrapAlgorithmMap = new()
        {
            {
                KeyWrapAlgorithm.RsaOaep,
                new KeyWrapAlgorithmInfo
                {
                    Algorithm = KeyWrapAlgorithm.RsaOaep,
                    Name = "RSA-OAEP",
                    Uri = EncryptedXml.XmlEncRSAOAEPUrl,
                    MinimumKeySize = 2048,
                    IsRecommended = true
                }
            },
            {
                KeyWrapAlgorithm.RsaOaepSha256,
                new KeyWrapAlgorithmInfo
                {
                    Algorithm = KeyWrapAlgorithm.RsaOaepSha256,
                    Name = "RSA-OAEP-SHA256",
                    Uri = "http://www.w3.org/2001/04/xmlenc#rsa-oaep-mgf1p",
                    MinimumKeySize = 2048,
                    IsRecommended = true
                }
            },
            {
                KeyWrapAlgorithm.RsaV15,
                new KeyWrapAlgorithmInfo
                {
                    Algorithm = KeyWrapAlgorithm.RsaV15,
                    Name = "RSA-v1.5",
                    Uri = EncryptedXml.XmlEncRSA15Url,
                    MinimumKeySize = 2048,
                    IsRecommended = false
                }
            }
        };

        public AS4EncryptionHandler(ILogger<AS4EncryptionHandler> logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public Task<XmlDocument> EncryptMessageAsync(
            XmlDocument messageXml,
            List<X509Certificate2> recipientCertificates,
            EncryptionAlgorithm encryptionAlgorithm = EncryptionAlgorithm.Aes256Gcm,
            KeyWrapAlgorithm keyWrapAlgorithm = KeyWrapAlgorithm.RsaOaep,
            CancellationToken cancellationToken = default)
        {
            if (messageXml == null)
                throw new ArgumentNullException(nameof(messageXml));
            if (recipientCertificates == null || recipientCertificates.Count == 0)
                throw new ArgumentException("At least one recipient certificate is required", nameof(recipientCertificates));

            _logger.LogInformation(
                "Encrypting message for {Count} recipients using {EncAlg}/{KeyWrapAlg}",
                recipientCertificates.Count, encryptionAlgorithm, keyWrapAlgorithm);

            try
            {
                var algorithmInfo = EncryptionAlgorithmMap[encryptionAlgorithm];
                var keyWrapInfo = KeyWrapAlgorithmMap[keyWrapAlgorithm];

                using var aes = Aes.Create();
                aes.KeySize = algorithmInfo.KeySize;
                aes.GenerateKey();
                aes.GenerateIV();

                var encryptedXml = new EncryptedXml();
                var encryptedData = new EncryptedData
                {
                    Type = EncryptedXml.XmlEncElementUrl,
                    EncryptionMethod = new EncryptionMethod(algorithmInfo.Uri)
                };

                encryptedData.KeyInfo = new KeyInfo();

                foreach (var recipientCert in recipientCertificates)
                {
                    var encryptedKey = new EncryptedKey
                    {
                        EncryptionMethod = new EncryptionMethod(keyWrapInfo.Uri)
                    };

                    using var rsa = recipientCert.GetRSAPublicKey();
                    if (rsa == null)
                        throw new EncryptionException($"Certificate {recipientCert.Subject} does not contain an RSA public key");

                    encryptedKey.CipherData = new CipherData(
                        rsa.Encrypt(aes.Key, GetRSAEncryptionPadding(keyWrapAlgorithm)));

                    var recipientKeyInfo = new KeyInfo();
                    recipientKeyInfo.AddClause(new KeyInfoX509Data(recipientCert));
                    encryptedKey.KeyInfo = recipientKeyInfo;

                    encryptedData.KeyInfo.AddClause(new KeyInfoEncryptedKey(encryptedKey));

                    _logger.LogDebug(
                        "Added encrypted key for recipient: {Subject}",
                        recipientCert.Subject);
                }

                var elementToEncrypt = messageXml.DocumentElement
                    ?? throw new EncryptionException("Document element is null");

                var encryptedBytes = EncryptData(elementToEncrypt, aes);
                encryptedData.CipherData = new CipherData(encryptedBytes);

                EncryptedXml.ReplaceElement(elementToEncrypt, encryptedData, content: false);

                _logger.LogInformation(
                    "Message encrypted successfully for {Count} recipients",
                    recipientCertificates.Count);

                return Task.FromResult(messageXml);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error encrypting message");
                throw new EncryptionException("Failed to encrypt message", ex);
            }
        }

        public Task<XmlElement> EncryptPayloadAsync(
            byte[] payloadData,
            string payloadId,
            List<X509Certificate2> recipientCertificates,
            EncryptionAlgorithm encryptionAlgorithm = EncryptionAlgorithm.Aes256Gcm,
            KeyWrapAlgorithm keyWrapAlgorithm = KeyWrapAlgorithm.RsaOaep,
            CancellationToken cancellationToken = default)
        {
            if (payloadData == null || payloadData.Length == 0)
                throw new ArgumentException("Payload data cannot be null or empty", nameof(payloadData));
            if (string.IsNullOrWhiteSpace(payloadId))
                throw new ArgumentException("Payload ID cannot be null or empty", nameof(payloadId));
            if (recipientCertificates == null || recipientCertificates.Count == 0)
                throw new ArgumentException("At least one recipient certificate is required", nameof(recipientCertificates));

            _logger.LogInformation(
                "Encrypting payload {PayloadId} for {Count} recipients",
                payloadId, recipientCertificates.Count);

            try
            {
                var algorithmInfo = EncryptionAlgorithmMap[encryptionAlgorithm];
                var keyWrapInfo = KeyWrapAlgorithmMap[keyWrapAlgorithm];

                using var aes = Aes.Create();
                aes.KeySize = algorithmInfo.KeySize;
                aes.GenerateKey();
                aes.GenerateIV();

                var encryptedData = new EncryptedData
                {
                    Type = EncryptedXml.XmlEncElementContentUrl,
                    EncryptionMethod = new EncryptionMethod(algorithmInfo.Uri)
                };

                encryptedData.KeyInfo = new KeyInfo();

                foreach (var recipientCert in recipientCertificates)
                {
                    var encryptedKey = new EncryptedKey
                    {
                        EncryptionMethod = new EncryptionMethod(keyWrapInfo.Uri)
                    };

                    using var rsa = recipientCert.GetRSAPublicKey();
                    if (rsa == null)
                        throw new EncryptionException($"Certificate does not contain RSA public key");

                    encryptedKey.CipherData = new CipherData(
                        rsa.Encrypt(aes.Key, GetRSAEncryptionPadding(keyWrapAlgorithm)));

                    var recipientKeyInfo = new KeyInfo();
                    recipientKeyInfo.AddClause(new KeyInfoX509Data(recipientCert));
                    encryptedKey.KeyInfo = recipientKeyInfo;

                    encryptedData.KeyInfo.AddClause(new KeyInfoEncryptedKey(encryptedKey));
                }

                var encryptedBytes = EncryptData(payloadData, aes);
                encryptedData.CipherData = new CipherData(encryptedBytes);

                var doc = new XmlDocument();
                var encryptedElement = encryptedData.GetXml();

                _logger.LogInformation(
                    "Payload {PayloadId} encrypted successfully",
                    payloadId);

                return Task.FromResult(encryptedElement);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error encrypting payload {PayloadId}", payloadId);
                throw new EncryptionException($"Failed to encrypt payload {payloadId}", ex);
            }
        }

        public Task<XmlDocument> DecryptMessageAsync(
            XmlDocument encryptedXml,
            X509Certificate2 recipientCertificate,
            CancellationToken cancellationToken = default)
        {
            if (encryptedXml == null)
                throw new ArgumentNullException(nameof(encryptedXml));
            if (recipientCertificate == null)
                throw new ArgumentNullException(nameof(recipientCertificate));
            if (!recipientCertificate.HasPrivateKey)
                throw new ArgumentException("Certificate must have a private key", nameof(recipientCertificate));

            _logger.LogInformation(
                "Decrypting message with certificate {Subject}",
                recipientCertificate.Subject);

            try
            {
                var encryptedXmlObj = new EncryptedXml(encryptedXml);
                
                using var rsa = recipientCertificate.GetRSAPrivateKey();
                if (rsa == null)
                    throw new DecryptionException("Certificate does not contain an RSA private key");

                var encryptedDataList = encryptedXml.GetElementsByTagName("EncryptedData", EncryptedXml.XmlEncNamespaceUrl);
                if (encryptedDataList.Count == 0)
                    throw new DecryptionException("No EncryptedData element found");

                encryptedXmlObj.AddKeyNameMapping("", rsa);
                encryptedXmlObj.DecryptDocument();

                _logger.LogInformation("Message decrypted successfully");

                return Task.FromResult(encryptedXml);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error decrypting message");
                throw new DecryptionException("Failed to decrypt message", ex);
            }
        }

        public Task<byte[]> DecryptPayloadAsync(
            XmlElement encryptedElement,
            X509Certificate2 recipientCertificate,
            CancellationToken cancellationToken = default)
        {
            if (encryptedElement == null)
                throw new ArgumentNullException(nameof(encryptedElement));
            if (recipientCertificate == null)
                throw new ArgumentNullException(nameof(recipientCertificate));
            if (!recipientCertificate.HasPrivateKey)
                throw new ArgumentException("Certificate must have a private key", nameof(recipientCertificate));

            _logger.LogInformation(
                "Decrypting payload with certificate {Subject}",
                recipientCertificate.Subject);

            try
            {
                var encryptedData = new EncryptedData();
                encryptedData.LoadXml(encryptedElement);

                using var rsa = recipientCertificate.GetRSAPrivateKey();
                if (rsa == null)
                    throw new DecryptionException("Certificate does not contain an RSA private key");

                byte[]? symmetricKey = null;
                if (encryptedData.KeyInfo != null)
                {
                    foreach (KeyInfoClause clause in encryptedData.KeyInfo)
                    {
                        if (clause is KeyInfoEncryptedKey encryptedKey)
                        {
                            var encKey = encryptedKey.EncryptedKey;
                            if (encKey?.CipherData?.CipherValue != null)
                            {
                                symmetricKey = rsa.Decrypt(encKey.CipherData.CipherValue, RSAEncryptionPadding.OaepSHA1);
                                break;
                            }
                        }
                    }
                }

                if (symmetricKey == null)
                    throw new DecryptionException("Could not extract symmetric key from encrypted data");

                using var aes = Aes.Create();
                aes.Key = symmetricKey;

                var cipherValue = encryptedData.CipherData.CipherValue
                    ?? throw new DecryptionException("No cipher value found");

                aes.IV = new byte[aes.BlockSize / 8];
                Buffer.BlockCopy(cipherValue, 0, aes.IV, 0, aes.IV.Length);

                var encryptedBytes = new byte[cipherValue.Length - aes.IV.Length];
                Buffer.BlockCopy(cipherValue, aes.IV.Length, encryptedBytes, 0, encryptedBytes.Length);

                using var decryptor = aes.CreateDecryptor();
                using var ms = new MemoryStream(encryptedBytes);
                using var cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read);
                using var resultStream = new MemoryStream();
                cs.CopyTo(resultStream);

                var decryptedData = resultStream.ToArray();

                _logger.LogInformation("Payload decrypted successfully");

                return Task.FromResult(decryptedData);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error decrypting payload");
                throw new DecryptionException("Failed to decrypt payload", ex);
            }
        }

        public Task<EncryptionInfo?> GetEncryptionInfoAsync(
            XmlDocument encryptedXml,
            CancellationToken cancellationToken = default)
        {
            if (encryptedXml == null)
                throw new ArgumentNullException(nameof(encryptedXml));

            try
            {
                var encryptedDataList = encryptedXml.GetElementsByTagName("EncryptedData", EncryptedXml.XmlEncNamespaceUrl);
                if (encryptedDataList.Count == 0)
                    return Task.FromResult<EncryptionInfo?>(null);

                var encryptedDataElement = (XmlElement)encryptedDataList[0]!;
                var encryptionMethodNode = encryptedDataElement.GetElementsByTagName("EncryptionMethod", EncryptedXml.XmlEncNamespaceUrl);

                var info = new EncryptionInfo();

                if (encryptionMethodNode.Count > 0)
                {
                    var encMethodElement = (XmlElement)encryptionMethodNode[0]!;
                    info.EncryptionAlgorithm = encMethodElement.GetAttribute("Algorithm");
                }

                var keyInfoNode = encryptedDataElement.GetElementsByTagName("KeyInfo", SignedXml.XmlDsigNamespaceUrl);
                if (keyInfoNode.Count > 0)
                {
                    var encryptedKeys = ((XmlElement)keyInfoNode[0]!).GetElementsByTagName("EncryptedKey", EncryptedXml.XmlEncNamespaceUrl);
                    
                    foreach (XmlElement encryptedKey in encryptedKeys)
                    {
                        var encKeyMethodNode = encryptedKey.GetElementsByTagName("EncryptionMethod", EncryptedXml.XmlEncNamespaceUrl);
                        if (encKeyMethodNode.Count > 0 && string.IsNullOrEmpty(info.KeyWrapAlgorithm))
                        {
                            info.KeyWrapAlgorithm = ((XmlElement)encKeyMethodNode[0]!).GetAttribute("Algorithm");
                        }

                        var x509DataNodes = encryptedKey.GetElementsByTagName("X509Certificate", SignedXml.XmlDsigNamespaceUrl);
                        if (x509DataNodes.Count > 0)
                        {
                            var certData = x509DataNodes[0]!.InnerText;
                            var cert = new X509Certificate2(Convert.FromBase64String(certData));
                            info.RecipientIdentifiers.Add(cert.Subject);
                        }
                    }
                }

                return Task.FromResult<EncryptionInfo?>(info);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error extracting encryption info");
                return Task.FromResult<EncryptionInfo?>(null);
            }
        }

        public List<EncryptionAlgorithmInfo> GetSupportedAlgorithms()
        {
            return EncryptionAlgorithmMap.Values.ToList();
        }

        private static byte[] EncryptData(XmlElement element, SymmetricAlgorithm algorithm)
        {
            var plaintext = Encoding.UTF8.GetBytes(element.OuterXml);
            return EncryptData(plaintext, algorithm);
        }

        private static byte[] EncryptData(byte[] data, SymmetricAlgorithm algorithm)
        {
            using var ms = new MemoryStream();
            using var cs = new CryptoStream(ms, algorithm.CreateEncryptor(), CryptoStreamMode.Write);
            cs.Write(data, 0, data.Length);
            cs.FlushFinalBlock();
            
            var iv = algorithm.IV;
            var encryptedData = ms.ToArray();
            
            var result = new byte[iv.Length + encryptedData.Length];
            Buffer.BlockCopy(iv, 0, result, 0, iv.Length);
            Buffer.BlockCopy(encryptedData, 0, result, iv.Length, encryptedData.Length);
            
            return result;
        }

        private static RSAEncryptionPadding GetRSAEncryptionPadding(KeyWrapAlgorithm algorithm)
        {
            return algorithm switch
            {
                KeyWrapAlgorithm.RsaOaepSha256 => RSAEncryptionPadding.OaepSHA256,
                KeyWrapAlgorithm.RsaOaep => RSAEncryptionPadding.OaepSHA1,
                KeyWrapAlgorithm.RsaV15 => RSAEncryptionPadding.Pkcs1,
                _ => RSAEncryptionPadding.OaepSHA1
            };
        }
    }

    public class EncryptionException : Exception
    {
        public EncryptionException(string message) : base(message) { }
        public EncryptionException(string message, Exception innerException)
            : base(message, innerException) { }
    }

    public class DecryptionException : Exception
    {
        public DecryptionException(string message) : base(message) { }
        public DecryptionException(string message, Exception innerException)
            : base(message, innerException) { }
    }
}
