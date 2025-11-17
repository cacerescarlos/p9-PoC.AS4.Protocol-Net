using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Configuration.Settings;
﻿using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Configuration;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Contracts;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models.Enums;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Processing
{
    public class AS4MessageProcessor : IAS4MessageProcessor
    {
        private readonly IAS4MessageParser _parser;
        private readonly IAS4SecurityHandler _securityHandler;
        private readonly IAS4CertificateManager _certificateManager;
        private readonly IAS4SignatureHandler _signatureHandler;
        private readonly IAS4EncryptionHandler _encryptionHandler;
        private readonly AS4Settings _settings;
        private readonly ILogger<AS4MessageProcessor> _logger;

        public AS4MessageProcessor(
            IAS4MessageParser parser,
            IAS4SecurityHandler securityHandler,
            IAS4CertificateManager certificateManager,
            IAS4SignatureHandler signatureHandler,
            IAS4EncryptionHandler encryptionHandler,
            IOptions<AS4Settings> settings,
            ILogger<AS4MessageProcessor> logger)
        {
            _parser = parser ?? throw new ArgumentNullException(nameof(parser));
            _securityHandler = securityHandler ?? throw new ArgumentNullException(nameof(securityHandler));
            _certificateManager = certificateManager ?? throw new ArgumentNullException(nameof(certificateManager));
            _signatureHandler = signatureHandler ?? throw new ArgumentNullException(nameof(signatureHandler));
            _encryptionHandler = encryptionHandler ?? throw new ArgumentNullException(nameof(encryptionHandler));
            _settings = settings?.Value ?? throw new ArgumentNullException(nameof(settings));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<AS4ProcessingResult> ProcessInboundMessageAsync(byte[] messageContent, string? contentType, CancellationToken cancellationToken = default)
        {
            try
            {
                if (messageContent == null || messageContent.Length == 0)
                {
                    _logger.LogWarning("Empty or null message content received");
                    return new AS4ProcessingResult
                    {
                        IsSuccess = false,
                        ErrorMessage = "Empty message content",
                        ValidationErrors = { "Message content is null or empty" }
                    };
                }

                _logger.LogInformation("Processing inbound AS4 message - ContentType: {ContentType}, Size: {Size} bytes",
                    contentType, messageContent.Length);

                // 1. Parsear mensaje AS4
                var message = await _parser.ParseAsync(messageContent, contentType);
                if (message == null)
                {
                    _logger.LogWarning("Failed to parse AS4 message");
                    return new AS4ProcessingResult
                    {
                        IsSuccess = false,
                        ErrorMessage = "Invalid AS4 message format",
                        ValidationErrors = { "Unable to parse AS4 message structure" }
                    };
                }

                _logger.LogInformation("Parsed AS4 message - MessageId: {MessageId}, Type: {MessageType}",
                    message.MessageId, message.MessageType);

                // 2. Validar estructura básica
                var structureValid = await ValidateMessageStructureAsync(message, cancellationToken);
                if (!structureValid)
                {
                    _logger.LogWarning("AS4 message structure validation failed - MessageId: {MessageId}", message.MessageId);
                    return new AS4ProcessingResult
                    {
                        IsSuccess = false,
                        ErrorMessage = "AS4 message structure validation failed",
                        ProcessedMessage = message,
                        ValidationErrors = { "Invalid AS4 message structure" }
                    };
                }

                // 3. Validar seguridad avanzada (firmas digitales y certificados)
                if (_settings.Security.ValidateCertificates && message.SecurityInfo?.IsSigned == true)
                {
                    _logger.LogInformation("Validating digital signature for message {MessageId}", message.MessageId);

                    if (message.RawContent != null)
                    {
                        var xmlDoc = new XmlDocument();
                        xmlDoc.LoadXml(System.Text.Encoding.UTF8.GetString(message.RawContent));

                        var signatureResult = await _signatureHandler.VerifySignatureAsync(
                            xmlDoc,
                            validateCertificate: _settings.Security.ValidateCertificates,
                            cancellationToken);

                        if (!signatureResult.IsValid)
                        {
                            _logger.LogWarning(
                                "Digital signature validation failed for message {MessageId}: {Errors}",
                                message.MessageId, string.Join(", ", signatureResult.Errors));
                            
                            return new AS4ProcessingResult
                            {
                                IsSuccess = false,
                                ErrorMessage = "Digital signature validation failed",
                                ProcessedMessage = message,
                                ValidationErrors = signatureResult.Errors
                            };
                        }

                        if (signatureResult.SignerCertificate != null)
                        {
                            _logger.LogInformation(
                                "Signature verified - Signer: {Subject}, Algorithm: {Algorithm}",
                            signatureResult.SignerCertificate.Subject,
                            signatureResult.SignatureAlgorithm);

                        if (_certificateManager.IsExpiringSoon(signatureResult.SignerCertificate, daysThreshold: 30))
                            {
                                _logger.LogWarning(
                                    "Signer certificate expires soon: {Subject}, ExpiryDate: {ExpiryDate}",
                                    signatureResult.SignerCertificate.Subject,
                                    signatureResult.SignerCertificate.NotAfter);
                            }
                        }
                    }

                    var timestampValid = await _securityHandler.ValidateTimestampAsync(message, TimeSpan.FromMinutes(5));
                    if (!timestampValid)
                    {
                        _logger.LogWarning("AS4 message timestamp validation failed - MessageId: {MessageId}", message.MessageId);
                        return new AS4ProcessingResult
                        {
                            IsSuccess = false,
                            ErrorMessage = "AS4 message timestamp validation failed",
                            ProcessedMessage = message,
                            ValidationErrors = { "Invalid or expired timestamp" }
                        };
                    }
                }

                // 4. Generar receipt automáticamente para UserMessage
                AS4Receipt? receipt = null;
                if (message.MessageType == AS4MessageType.UserMessage)
                {
                    try
                    {
                        receipt = await GenerateReceiptAsync(message, cancellationToken);
                        _logger.LogInformation("Generated receipt for message - MessageId: {MessageId}, ReceiptId: {ReceiptId}",
                            message.MessageId, receipt.MessageId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to generate receipt for message - MessageId: {MessageId}", message.MessageId);
                        // No fallar el procesamiento por esto
                    }
                }

                _logger.LogInformation("Successfully processed inbound AS4 message - MessageId: {MessageId}", message.MessageId);

                return new AS4ProcessingResult
                {
                    IsSuccess = true,
                    ProcessedMessage = message,
                    GeneratedReceipt = receipt
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error processing inbound AS4 message");
                return new AS4ProcessingResult
                {
                    IsSuccess = false,
                    ErrorMessage = $"Processing error: {ex.Message}",
                    ValidationErrors = { ex.Message }
                };
            }
        }

        public async Task<AS4ProcessingResult> ProcessOutboundMessageAsync(AS4Message message, CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.LogInformation("Processing outbound AS4 message - MessageId: {MessageId}, Type: {MessageType}",
                    message.MessageId, message.MessageType);

                // 1. Validar estructura
                var structureValid = await ValidateMessageStructureAsync(message, cancellationToken);
                if (!structureValid)
                {
                    return new AS4ProcessingResult
                    {
                        IsSuccess = false,
                        ErrorMessage = "Outbound message structure validation failed",
                        ProcessedMessage = message
                    };
                }

                // 2. Firmar mensaje si hay certificado configurado
                if (!string.IsNullOrEmpty(_settings.Security.DefaultCertificatePath))
                {
                    try
                    {
                        var signedContent = await _securityHandler.SignMessageAsync(
                            message,
                            _settings.Security.DefaultCertificatePath,
                            _settings.Security.DefaultCertificatePassword ?? "");

                        message.RawContent = signedContent;
                        _logger.LogInformation("Message signed successfully - MessageId: {MessageId}", message.MessageId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to sign outbound message - MessageId: {MessageId}", message.MessageId);
                        return new AS4ProcessingResult
                        {
                            IsSuccess = false,
                            ErrorMessage = $"Message signing failed: {ex.Message}",
                            ProcessedMessage = message
                        };
                    }
                }

                _logger.LogInformation("Successfully processed outbound AS4 message - MessageId: {MessageId}", message.MessageId);

                return new AS4ProcessingResult
                {
                    IsSuccess = true,
                    ProcessedMessage = message
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error processing outbound AS4 message - MessageId: {MessageId}", message.MessageId);
                return new AS4ProcessingResult
                {
                    IsSuccess = false,
                    ErrorMessage = $"Processing error: {ex.Message}",
                    ProcessedMessage = message
                };
            }
        }

        public async Task<AS4Message?> ParseAS4MessageAsync(byte[] content, string? contentType, CancellationToken cancellationToken = default)
        {
            try
            {
                if (content == null || content.Length == 0)
                {
                    _logger.LogWarning("Empty or null content provided for parsing");
                    return null;
                }

                _logger.LogDebug("Parsing AS4 message - ContentType: {ContentType}, Size: {Size} bytes",
                    contentType, content.Length);

                var message = await _parser.ParseAsync(content, contentType);

                if (message != null)
                {
                    _logger.LogDebug("Successfully parsed AS4 message - MessageId: {MessageId}, Type: {MessageType}",
                        message.MessageId, message.MessageType);
                }
                else
                {
                    _logger.LogWarning("Failed to parse AS4 message");
                }

                return message;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error parsing AS4 message");
                return null;
            }
        }

        public async Task<bool> ValidateMessageStructureAsync(AS4Message message, CancellationToken cancellationToken = default)
        {
            try
            {
                if (message == null) return false;

                var errors = new List<string>();

                // Validaciones básicas AS4
                if (string.IsNullOrEmpty(message.MessageId))
                    errors.Add("MessageId is required");

                if (message.Timestamp == default)
                    errors.Add("Timestamp is required");

                // Validaciones específicas por tipo de mensaje
                switch (message.MessageType)
                {
                    case AS4MessageType.UserMessage:
                        if (message.From == null || string.IsNullOrEmpty(message.From.PartyId))
                            errors.Add("From PartyId is required for UserMessage");

                        if (message.To == null || string.IsNullOrEmpty(message.To.PartyId))
                            errors.Add("To PartyId is required for UserMessage");

                        if (message.CollaborationInfo == null || string.IsNullOrEmpty(message.CollaborationInfo.Service))
                            errors.Add("Service is required for UserMessage");

                        if (message.CollaborationInfo == null || string.IsNullOrEmpty(message.CollaborationInfo.Action))
                            errors.Add("Action is required for UserMessage");
                        break;

                    case AS4MessageType.Receipt:
                        if (string.IsNullOrEmpty(message.RefToMessageId))
                            errors.Add("RefToMessageId is required for Receipt");
                        break;

                    case AS4MessageType.Error:
                        if (string.IsNullOrEmpty(message.RefToMessageId))
                            errors.Add("RefToMessageId is required for Error");
                        break;
                }

                // Validar timestamps de seguridad si existen
                if (message.SecurityInfo != null)
                {
                    if (message.SecurityInfo.TimestampCreated.HasValue && message.SecurityInfo.TimestampExpires.HasValue)
                    {
                        if (message.SecurityInfo.TimestampExpires <= message.SecurityInfo.TimestampCreated)
                            errors.Add("Security timestamp expires must be after created time");

                        if (message.SecurityInfo.TimestampExpires <= DateTime.UtcNow)
                            errors.Add("Security timestamp has expired");
                    }
                }

                var isValid = errors.Count == 0;

                if (!isValid)
                {
                    _logger.LogWarning("AS4 message structure validation failed - MessageId: {MessageId}, Errors: {Errors}",
                        message.MessageId, string.Join(", ", errors));
                }

                return isValid;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating AS4 message structure - MessageId: {MessageId}", message?.MessageId);
                return false;
            }
        }

        public async Task<AS4Receipt> GenerateReceiptAsync(AS4Message originalMessage, CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.LogDebug("Generating receipt for message - MessageId: {MessageId}", originalMessage.MessageId);

                var receiptId = $"receipt-{Guid.NewGuid()}";
                var timestamp = DateTime.UtcNow;

                // Generar contenido del receipt según especificación AS4
                var receiptXml = GenerateReceiptXml(receiptId, originalMessage.MessageId, timestamp);
                var receiptContent = Encoding.UTF8.GetBytes(receiptXml);

                _logger.LogDebug("Generated receipt XML - MessageId: {MessageId}, ReceiptId: {ReceiptId}",
                    originalMessage.MessageId, receiptId);

                return new AS4Receipt
                {
                    MessageId = receiptId,
                    RefToMessageId = originalMessage.MessageId,
                    Timestamp = timestamp,
                    ReceiptContent = receiptContent,
                    IsNonRepudiation = originalMessage.SecurityInfo?.IsSigned == true
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating receipt for message - MessageId: {MessageId}", originalMessage.MessageId);
                throw;
            }
        }

        private string GenerateReceiptXml(string receiptId, string refToMessageId, DateTime timestamp)
        {
            // Generar receipt según especificación AS4 Profile
            var receipt = new XDocument(
                new XDeclaration("1.0", "UTF-8", null),
                new XElement(XName.Get("Envelope", "http://www.w3.org/2003/05/soap-envelope"),
                    new XAttribute(XNamespace.Xmlns + "soap", "http://www.w3.org/2003/05/soap-envelope"),
                    new XAttribute(XNamespace.Xmlns + "eb", "http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/"),

                    new XElement(XName.Get("Header", "http://www.w3.org/2003/05/soap-envelope"),
                        new XElement(XName.Get("Messaging", "http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/"),
                            new XElement(XName.Get("SignalMessage", "http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/"),
                                new XElement(XName.Get("MessageInfo", "http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/"),
                                    new XElement(XName.Get("Timestamp", "http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/"),
                                        timestamp.ToString("yyyy-MM-ddTHH:mm:ss.fffZ")),
                                    new XElement(XName.Get("MessageId", "http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/"), receiptId),
                                    new XElement(XName.Get("RefToMessageId", "http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/"), refToMessageId)
                                ),
                                new XElement(XName.Get("Receipt", "http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/"),
                                    new XElement(XName.Get("NonRepudiationInformation", "http://docs.oasis-open.org/ebxml-bp/ebbp-signals-2.0"),
                                        new XAttribute(XNamespace.Xmlns + "ebbp", "http://docs.oasis-open.org/ebxml-bp/ebbp-signals-2.0"),
                                        new XElement(XName.Get("MessagePartNRInformation", "http://docs.oasis-open.org/ebxml-bp/ebbp-signals-2.0"),
                                            new XComment("Reference to original message parts for non-repudiation")
                                        )
                                    )
                                )
                            )
                        )
                    ),

                    new XElement(XName.Get("Body", "http://www.w3.org/2003/05/soap-envelope"))
                )
            );

            return receipt.ToString();
        }

        /// <summary>
        /// Firma un mensaje AS4 saliente usando el certificado configurado
        /// </summary>
        public async Task<XmlDocument> SignOutboundMessageAsync(
            XmlDocument messageXml,
            CancellationToken cancellationToken = default)
        {
            if (!_settings.Security.SignMessages)
            {
                _logger.LogDebug("Message signing is disabled in settings");
                return messageXml;
            }

            try
            {
                _logger.LogInformation("Signing outbound AS4 message");

                var certificate = await LoadSigningCertificateAsync(cancellationToken);
                if (certificate == null)
                {
                    _logger.LogWarning("No signing certificate configured, message will not be signed");
                    return messageXml;
                }

                var certInfo = _certificateManager.GetCertificateInfo(certificate);
                _logger.LogInformation(
                    "Using certificate for signing - Subject: {Subject}, Expires: {Expiry}, KeySize: {KeySize}",
                    certInfo.Subject, certInfo.ValidTo, certInfo.KeySize);

                if (_certificateManager.IsExpiringSoon(certificate, daysThreshold: 30))
                {
                    _logger.LogWarning(
                        "Signing certificate expires in {Days} days",
                        certInfo.DaysUntilExpiration);
                }

                var signedXml = await _signatureHandler.SignMessageAsync(
                    messageXml,
                    certificate,
                    SignatureAlgorithm.RsaSha256,
                    cancellationToken);

                _logger.LogInformation("Message signed successfully");
                return signedXml;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error signing outbound message");
                throw;
            }
        }

        /// <summary>
        /// Cifra los payloads de un mensaje para los destinatarios especificados
        /// </summary>
        public async Task<List<AS4PayloadInfo>> EncryptPayloadsAsync(
            List<AS4PayloadInfo> payloads,
            List<string> recipientCertificateThumbprints,
            CancellationToken cancellationToken = default)
        {
            if (!_settings.Security.EncryptPayloads || payloads.Count == 0)
            {
                return payloads;
            }

            try
            {
                _logger.LogInformation("Encrypting {Count} payloads for {Recipients} recipients",
                    payloads.Count, recipientCertificateThumbprints.Count);

                var recipientCertificates = new List<X509Certificate2>();
                foreach (var thumbprint in recipientCertificateThumbprints)
                {
                    var cert = await _certificateManager.LoadCertificateAsync(
                        thumbprint,
                        cancellationToken: cancellationToken);
                    recipientCertificates.Add(cert);
                }

                var encryptedPayloads = new List<AS4PayloadInfo>();
                foreach (var payload in payloads)
                {
                    var encryptedElement = await _encryptionHandler.EncryptPayloadAsync(
                        payload.Content,
                        payload.ContentId,
                        recipientCertificates,
                        EncryptionAlgorithm.Aes256Gcm,
                        KeyWrapAlgorithm.RsaOaep,
                        cancellationToken);

                    var encryptedPayload = new AS4PayloadInfo
                    {
                        PartId = payload.PartId,
                        ContentId = payload.ContentId,
                        Content = Encoding.UTF8.GetBytes(encryptedElement.OuterXml),
                        MimeType = "application/xml+encrypted",
                        Properties = payload.Properties
                    };

                    encryptedPayloads.Add(encryptedPayload);
                }

                _logger.LogInformation("Successfully encrypted {Count} payloads", encryptedPayloads.Count);
                return encryptedPayloads;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error encrypting payloads");
                throw;
            }
        }

        /// <summary>
        /// Descifra los payloads de un mensaje entrante
        /// </summary>
        public async Task<List<AS4PayloadInfo>> DecryptPayloadsAsync(
            List<AS4PayloadInfo> encryptedPayloads,
            CancellationToken cancellationToken = default)
        {
            if (encryptedPayloads.Count == 0)
            {
                return encryptedPayloads;
            }

            try
            {
                _logger.LogInformation("Decrypting {Count} payloads", encryptedPayloads.Count);

                var certificate = await LoadDecryptionCertificateAsync(cancellationToken);
                if (certificate == null)
                {
                    _logger.LogWarning("No decryption certificate configured");
                    return encryptedPayloads;
                }

                var decryptedPayloads = new List<AS4PayloadInfo>();
                foreach (var payload in encryptedPayloads)
                {
                    if (payload.MimeType?.Contains("encrypted") != true)
                    {
                        decryptedPayloads.Add(payload);
                        continue;
                    }

                    var xmlDoc = new XmlDocument();
                    xmlDoc.LoadXml(Encoding.UTF8.GetString(payload.Content));
                    var encryptedElement = xmlDoc.DocumentElement!;

                    var decryptedData = await _encryptionHandler.DecryptPayloadAsync(
                        encryptedElement,
                        certificate,
                        cancellationToken);

                    var decryptedPayload = new AS4PayloadInfo
                    {
                        PartId = payload.PartId,
                        ContentId = payload.ContentId,
                        Content = decryptedData,
                        MimeType = "application/octet-stream",
                        Properties = payload.Properties
                    };

                    decryptedPayloads.Add(decryptedPayload);
                }

                _logger.LogInformation("Successfully decrypted {Count} payloads", decryptedPayloads.Count);
                return decryptedPayloads;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error decrypting payloads");
                throw;
            }
        }

        private async Task<X509Certificate2?> LoadSigningCertificateAsync(CancellationToken cancellationToken)
        {
            var thumbprint = _settings.Security.SigningCertificateThumbprint;
            if (string.IsNullOrWhiteSpace(thumbprint))
            {
                return null;
            }

            try
            {
                return await _certificateManager.LoadCertificateAsync(
                    thumbprint,
                    cancellationToken: cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load signing certificate with thumbprint {Thumbprint}", thumbprint);
                return null;
            }
        }

        private async Task<X509Certificate2?> LoadDecryptionCertificateAsync(CancellationToken cancellationToken)
        {
            var thumbprint = _settings.Security.EncryptionCertificateThumbprint;
            if (string.IsNullOrWhiteSpace(thumbprint))
            {
                return null;
            }

            try
            {
                return await _certificateManager.LoadCertificateAsync(
                    thumbprint,
                    cancellationToken: cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load decryption certificate with thumbprint {Thumbprint}", thumbprint);
                return null;
            }
        }
    }
}
