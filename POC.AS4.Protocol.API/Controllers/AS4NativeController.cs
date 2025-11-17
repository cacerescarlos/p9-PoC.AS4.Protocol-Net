using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Configuration.Settings;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Configuration.DependencyInjection;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Contracts;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models.Enums;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models;
using System.Text;

namespace POC.AS4.Protocol.API.Controllers
{
    /// <summary>
    /// Controlador para procesamiento NATIVO AS4 (Fase 2)
    /// Incluye parseo, validación de perfiles, seguridad y generación de receipts
    /// </summary>
    [ApiController]
    [Route("api/v1/as4/native")]
    public class AS4NativeController : ControllerBase
    {
        private readonly IAS4MessageProcessor _processor;
        private readonly IAS4ProfileHandlerFactory _profileFactory;
        private readonly ILogger<AS4NativeController> _logger;

        public AS4NativeController(
            IAS4MessageProcessor processor,
            IAS4ProfileHandlerFactory profileFactory,
            ILogger<AS4NativeController> logger)
        {
            _processor = processor;
            _profileFactory = profileFactory;
            _logger = logger;
        }

        /// <summary>
        /// Procesa un mensaje AS4 de forma nativa (parseo completo + validación + seguridad)
        /// POST /api/v1/as4/native/process
        /// </summary>
        [HttpPost("process")]
        public async Task<IActionResult> ProcessMessage()
        {
            try
            {
                _logger.LogInformation("Native processing endpoint called");

                var contentBytes = await ReadRequestBodyAsync();
                var contentType = Request.ContentType;

                if (contentBytes == null || contentBytes.Length == 0)
                {
                    return BadRequest(new { success = false, error = "Empty message content" });
                }

                _logger.LogInformation("Processing message - Size: {Size}, ContentType: {ContentType}",
                    contentBytes.Length, contentType);

                var result = await _processor.ProcessInboundMessageAsync(
                    contentBytes,
                    contentType,
                    HttpContext.RequestAborted);

                if (result.IsSuccess)
                {
                    _logger.LogInformation("Message processed successfully - MessageId: {MessageId}",
                        result.ProcessedMessage?.MessageId);

                    return Ok(new
                    {
                        success = true,
                        messageId = result.ProcessedMessage?.MessageId,
                        messageType = result.ProcessedMessage?.MessageType.ToString(),
                        timestamp = result.ProcessedMessage?.Timestamp,
                        from = result.ProcessedMessage?.From != null ? new
                        {
                            partyId = result.ProcessedMessage.From.PartyId,
                            role = result.ProcessedMessage.From.Role
                        } : null,
                        to = result.ProcessedMessage?.To != null ? new
                        {
                            partyId = result.ProcessedMessage.To.PartyId,
                            role = result.ProcessedMessage.To.Role
                        } : null,
                        collaboration = result.ProcessedMessage?.CollaborationInfo != null ? new
                        {
                            service = result.ProcessedMessage.CollaborationInfo.Service,
                            action = result.ProcessedMessage.CollaborationInfo.Action,
                            conversationId = result.ProcessedMessage.CollaborationInfo.ConversationId
                        } : null,
                        payloadCount = result.ProcessedMessage?.Payloads?.Count ?? 0,
                        security = result.ProcessedMessage?.SecurityInfo != null ? new
                        {
                            isSigned = result.ProcessedMessage.SecurityInfo.IsSigned,
                            isEncrypted = result.ProcessedMessage.SecurityInfo.IsEncrypted
                        } : null,
                        receipt = result.GeneratedReceipt != null ? new
                        {
                            messageId = result.GeneratedReceipt.MessageId,
                            refToMessageId = result.GeneratedReceipt.RefToMessageId,
                            timestamp = result.GeneratedReceipt.Timestamp,
                            isNonRepudiation = result.GeneratedReceipt.IsNonRepudiation
                        } : null
                    });
                }

                _logger.LogWarning("Message processing failed - Errors: {Errors}",
                    string.Join("; ", result.ValidationErrors));

                return BadRequest(new
                {
                    success = false,
                    errorMessage = result.ErrorMessage,
                    validationErrors = result.ValidationErrors
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in native processing endpoint");
                return StatusCode(500, new
                {
                    success = false,
                    errorMessage = $"Internal server error: {ex.Message}"
                });
            }
        }

        /// <summary>
        /// Parsea un mensaje AS4 sin procesamiento completo (solo extrae información)
        /// POST /api/v1/as4/native/parse
        /// </summary>
        [HttpPost("parse")]
        public async Task<IActionResult> ParseMessage()
        {
            try
            {
                var contentBytes = await ReadRequestBodyAsync();
                if (contentBytes == null || contentBytes.Length == 0)
                {
                    return BadRequest(new { success = false, error = "Empty message content" });
                }

                var message = await _processor.ParseAS4MessageAsync(
                    contentBytes,
                    Request.ContentType,
                    HttpContext.RequestAborted);

                if (message == null)
                {
                    return BadRequest(new { success = false, error = "Invalid AS4 message format" });
                }

                return Ok(new
                {
                    success = true,
                    messageId = message.MessageId,
                    refToMessageId = message.RefToMessageId,
                    timestamp = message.Timestamp,
                    messageType = message.MessageType.ToString(),
                    from = new { partyId = message.From?.PartyId, role = message.From?.Role },
                    to = new { partyId = message.To?.PartyId, role = message.To?.Role },
                    collaboration = message.CollaborationInfo != null ? new
                    {
                        service = message.CollaborationInfo.Service,
                        action = message.CollaborationInfo.Action,
                        conversationId = message.CollaborationInfo.ConversationId
                    } : null,
                    payloads = message.Payloads.Select(p => new
                    {
                        partId = p.PartId,
                        contentId = p.ContentId,
                        mimeType = p.MimeType,
                        size = p.Content.Length
                    }).ToList(),
                    properties = message.Properties,
                    security = message.SecurityInfo != null ? new
                    {
                        isSigned = message.SecurityInfo.IsSigned,
                        isEncrypted = message.SecurityInfo.IsEncrypted,
                        signatureAlgorithm = message.SecurityInfo.SignatureAlgorithm,
                        timestampCreated = message.SecurityInfo.TimestampCreated
                    } : null
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error parsing message");
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        /// <summary>
        /// Valida un mensaje AS4 contra un perfil específico (PEPPOL, eDelivery, etc.)
        /// POST /api/v1/as4/native/validate-profile
        /// </summary>
        [HttpPost("validate-profile")]
        public async Task<IActionResult> ValidateProfile()
        {
            try
            {
                var contentBytes = await ReadRequestBodyAsync();
                if (contentBytes == null || contentBytes.Length == 0)
                {
                    return BadRequest(new { success = false, error = "Empty message content" });
                }

                var message = await _processor.ParseAS4MessageAsync(
                    contentBytes,
                    Request.ContentType,
                    HttpContext.RequestAborted);

                if (message == null)
                {
                    return BadRequest(new { success = false, error = "Invalid AS4 message" });
                }

                var handler = await _profileFactory.GetHandlerAsync(message);
                if (handler == null)
                {
                    return Ok(new
                    {
                        success = true,
                        profileFound = false,
                        message = "No specific profile handler found for this message",
                        messageInfo = new
                        {
                            service = message.CollaborationInfo?.Service,
                            properties = message.Properties
                        }
                    });
                }

                var validationResult = await handler.ValidateMessageAsync(message, HttpContext.RequestAborted);

                return Ok(new
                {
                    success = true,
                    profileFound = true,
                    profileName = handler.ProfileName,
                    profileVersion = handler.ProfileVersion,
                    validation = new
                    {
                        isValid = validationResult.IsValid,
                        errors = validationResult.Errors,
                        warnings = validationResult.Warnings
                    },
                    messageInfo = new
                    {
                        messageId = message.MessageId,
                        from = message.From?.PartyId,
                        to = message.To?.PartyId,
                        service = message.CollaborationInfo?.Service,
                        action = message.CollaborationInfo?.Action
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating profile");
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        /// <summary>
        /// Genera un AS4 Receipt para un mensaje dado
        /// POST /api/v1/as4/native/generate-receipt
        /// </summary>
        [HttpPost("generate-receipt")]
        public async Task<IActionResult> GenerateReceipt()
        {
            try
            {
                var contentBytes = await ReadRequestBodyAsync();
                if (contentBytes == null || contentBytes.Length == 0)
                {
                    return BadRequest(new { success = false, error = "Empty message content" });
                }

                var message = await _processor.ParseAS4MessageAsync(
                    contentBytes,
                    Request.ContentType,
                    HttpContext.RequestAborted);

                if (message == null)
                {
                    return BadRequest(new { success = false, error = "Invalid AS4 message" });
                }

                var receipt = await _processor.GenerateReceiptAsync(message, HttpContext.RequestAborted);

                return Ok(new
                {
                    success = true,
                    receipt = new
                    {
                        messageId = receipt.MessageId,
                        refToMessageId = receipt.RefToMessageId,
                        timestamp = receipt.Timestamp,
                        isNonRepudiation = receipt.IsNonRepudiation,
                        contentSize = receipt.ReceiptContent.Length,
                        receiptXml = Encoding.UTF8.GetString(receipt.ReceiptContent)
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating receipt");
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        /// <summary>
        /// Valida la estructura de un mensaje AS4 (sin validación de perfil)
        /// POST /api/v1/as4/native/validate-structure
        /// </summary>
        [HttpPost("validate-structure")]
        public async Task<IActionResult> ValidateStructure()
        {
            try
            {
                var contentBytes = await ReadRequestBodyAsync();
                if (contentBytes == null || contentBytes.Length == 0)
                {
                    return BadRequest(new { success = false, error = "Empty message content" });
                }

                var message = await _processor.ParseAS4MessageAsync(
                    contentBytes,
                    Request.ContentType,
                    HttpContext.RequestAborted);

                if (message == null)
                {
                    return BadRequest(new
                    {
                        success = false,
                        isValid = false,
                        error = "Invalid AS4 message format - cannot parse"
                    });
                }

                var isValid = await _processor.ValidateMessageStructureAsync(message, HttpContext.RequestAborted);

                return Ok(new
                {
                    success = true,
                    isValid = isValid,
                    messageId = message.MessageId,
                    messageType = message.MessageType.ToString()
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating structure");
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        /// <summary>
        /// Health check del procesamiento nativo con información de seguridad
        /// GET /api/v1/as4/native/health
        /// </summary>
        [HttpGet("health")]
        public async Task<IActionResult> HealthCheck(
            [FromServices] IAS4CertificateManager certificateManager,
            [FromServices] IOptions<AS4Settings> settings)
        {
            var securityConfig = settings.Value.Security;
            var securityStatus = new
            {
                signatureValidation = securityConfig.ValidateCertificates ? "enabled" : "disabled",
                messageSigningEnabled = securityConfig.SignMessages,
                payloadEncryptionEnabled = securityConfig.EncryptPayloads,
                signingCertificateConfigured = !string.IsNullOrEmpty(securityConfig.SigningCertificateThumbprint),
                encryptionCertificateConfigured = !string.IsNullOrEmpty(securityConfig.EncryptionCertificateThumbprint)
            };

            object? certificateInfo = null;
            if (!string.IsNullOrEmpty(securityConfig.SigningCertificateThumbprint))
            {
                try
                {
                    var cert = await certificateManager.LoadCertificateAsync(
                        securityConfig.SigningCertificateThumbprint,
                        cancellationToken: HttpContext.RequestAborted);
                    
                    var info = certificateManager.GetCertificateInfo(cert);
                    certificateInfo = new
                    {
                        subject = info.Subject,
                        validTo = info.ValidTo,
                        daysUntilExpiration = info.DaysUntilExpiration,
                        isExpiringSoon = certificateManager.IsExpiringSoon(cert, daysThreshold: 30),
                        hasPrivateKey = info.HasPrivateKey
                    };
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to load configured signing certificate");
                    certificateInfo = new { error = "Certificate load failed" };
                }
            }

            return Ok(new
            {
                status = "healthy",
                service = "AS4 Native Processing",
                timestamp = DateTime.UtcNow,
                features = new[]
                {
                    "AS4 Message Parsing",
                    "PEPPOL Profile Validation",
                    "Digital Signatures (XML-DSIG)",
                    "XML Encryption",
                    "Certificate Management",
                    "Security Validation",
                    "Receipt Generation",
                    "Message Storage (In-Memory Mock)"
                },
                security = securityStatus,
                signingCertificate = certificateInfo
            });
        }

        /// <summary>
        /// Obtiene estadísticas de mensajes almacenados
        /// GET /api/v1/as4/native/storage/stats
        /// </summary>
        [HttpGet("storage/stats")]
        public async Task<IActionResult> GetStorageStats(
            [FromServices] IAS4MessageRepository repository,
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null)
        {
            try
            {
                var from = fromDate ?? DateTime.UtcNow.AddDays(-7);
                var to = toDate ?? DateTime.UtcNow;

                var stats = await repository.GetStatsAsync(from, to);

                return Ok(new
                {
                    success = true,
                    period = new { from, to },
                    stats = new
                    {
                        totalMessages = stats.TotalMessages,
                        successfulMessages = stats.SuccessfulMessages,
                        failedMessages = stats.FailedMessages,
                        pendingMessages = stats.PendingMessages,
                        averageProcessingTimeMs = stats.AverageProcessingTimeMs,
                        messagesByType = stats.MessagesByType,
                        messagesByStatus = stats.MessagesByStatus
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving storage stats");
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        /// <summary>
        /// Busca mensajes almacenados por criterios
        /// POST /api/v1/as4/native/storage/search
        /// </summary>
        [HttpPost("storage/search")]
        public async Task<IActionResult> SearchMessages(
            [FromServices] IAS4MessageRepository repository,
            [FromBody] AS4MessageSearchRequest request)
        {
            try
            {
                var criteria = new MessageSearchCriteria
                {
                    PartyId = request.PartyId,
                    FromDate = request.FromDate,
                    ToDate = request.ToDate,
                    Status = request.Status,
                    MessageType = request.MessageType,
                    Service = request.Service,
                    MaxResults = request.MaxResults > 0 ? request.MaxResults : 100,
                    Skip = request.Skip
                };

                var messages = await repository.SearchMessagesAsync(criteria);

                return Ok(new
                {
                    success = true,
                    count = messages.Count,
                    messages = messages.Select(m => new
                    {
                        messageId = m.MessageId,
                        refToMessageId = m.RefToMessageId,
                        messageType = m.MessageType.ToString(),
                        status = m.Status.ToString(),
                        timestamp = m.Timestamp,
                        from = m.FromPartyId,
                        to = m.ToPartyId,
                        service = m.Service,
                        action = m.Action,
                        errorMessage = m.ErrorMessage,
                        payloadCount = m.PayloadCount,
                        sizeBytes = m.TotalSizeBytes
                    })
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching messages");
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        /// <summary>
        /// Obtiene un mensaje específico por MessageId
        /// GET /api/v1/as4/native/storage/message/{messageId}
        /// </summary>
        [HttpGet("storage/message/{messageId}")]
        public async Task<IActionResult> GetMessage(
            [FromServices] IAS4MessageRepository repository,
            string messageId)
        {
            try
            {
                var message = await repository.GetMessageAsync(messageId);

                if (message == null)
                {
                    return NotFound(new { success = false, error = "Message not found" });
                }

                return Ok(new
                {
                    success = true,
                    messageId = message.MessageId,
                    status = message.Status.ToString(),
                    createdAt = message.CreatedAt,
                    updatedAt = message.UpdatedAt,
                    sentAt = message.SentAt,
                    acknowledgedAt = message.AcknowledgedAt,
                    retryCount = message.RetryCount,
                    errorMessage = message.ErrorMessage,
                    receiptMessageId = message.ReceiptMessageId,
                    message = new
                    {
                        messageType = message.Message.MessageType.ToString(),
                        from = message.Message.From?.PartyId,
                        to = message.Message.To?.PartyId,
                        service = message.Message.CollaborationInfo?.Service,
                        action = message.Message.CollaborationInfo?.Action,
                        payloadCount = message.Message.Payloads?.Count ?? 0
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving message");
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        /// <summary>
        /// Obtiene el historial de estados de un mensaje
        /// GET /api/v1/as4/native/storage/message/{messageId}/history
        /// </summary>
        [HttpGet("storage/message/{messageId}/history")]
        public async Task<IActionResult> GetMessageHistory(
            [FromServices] IAS4StateManager stateManager,
            string messageId)
        {
            try
            {
                var history = await stateManager.GetStateHistoryAsync(messageId);

                return Ok(new
                {
                    success = true,
                    messageId,
                    transitionCount = history.Count,
                    transitions = history.Select(t => new
                    {
                        from = t.FromStatus.ToString(),
                        to = t.ToStatus.ToString(),
                        timestamp = t.Timestamp,
                        reason = t.Reason
                    })
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving message history");
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        /// <summary>
        /// Lista certificados disponibles en el almacén del sistema
        /// GET /api/v1/as4/native/certificates
        /// </summary>
        [HttpGet("certificates")]
        public async Task<IActionResult> ListCertificates(
            [FromServices] IAS4CertificateManager certificateManager,
            [FromQuery] bool validOnly = true)
        {
            try
            {
                _logger.LogInformation("Listing certificates - ValidOnly: {ValidOnly}", validOnly);

                var certificates = await certificateManager.GetCertificatesAsync(
                    validOnly: validOnly,
                    cancellationToken: HttpContext.RequestAborted);

                var certList = certificates.Select(cert =>
                {
                    var info = certificateManager.GetCertificateInfo(cert);
                    return new
                    {
                        thumbprint = info.Thumbprint,
                        subject = info.Subject,
                        issuer = info.Issuer,
                        serialNumber = info.SerialNumber,
                        validFrom = info.ValidFrom,
                        validTo = info.ValidTo,
                        daysUntilExpiration = info.DaysUntilExpiration,
                        hasPrivateKey = info.HasPrivateKey,
                        signatureAlgorithm = info.SignatureAlgorithm,
                        keySize = info.KeySize,
                        keyUsages = info.KeyUsages,
                        enhancedKeyUsages = info.EnhancedKeyUsages,
                        isExpiringSoon = certificateManager.IsExpiringSoon(cert, daysThreshold: 30)
                    };
                }).ToList();

                _logger.LogInformation("Found {Count} certificates", certList.Count);

                return Ok(new
                {
                    success = true,
                    count = certList.Count,
                    certificates = certList
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error listing certificates");
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        /// <summary>
        /// Valida un certificado específico
        /// GET /api/v1/as4/native/certificates/{thumbprint}/validate
        /// </summary>
        [HttpGet("certificates/{thumbprint}/validate")]
        public async Task<IActionResult> ValidateCertificate(
            string thumbprint,
            [FromServices] IAS4CertificateManager certificateManager)
        {
            try
            {
                _logger.LogInformation("Validating certificate with thumbprint: {Thumbprint}", thumbprint);

                var certificate = await certificateManager.LoadCertificateAsync(
                    thumbprint,
                    cancellationToken: HttpContext.RequestAborted);

                var validationResult = await certificateManager.ValidateCertificateChainAsync(
                    certificate,
                    cancellationToken: HttpContext.RequestAborted);

                var certInfo = certificateManager.GetCertificateInfo(certificate);

                return Ok(new
                {
                    success = true,
                    certificate = new
                    {
                        thumbprint = certInfo.Thumbprint,
                        subject = certInfo.Subject,
                        issuer = certInfo.Issuer,
                        validFrom = certInfo.ValidFrom,
                        validTo = certInfo.ValidTo,
                        daysUntilExpiration = certInfo.DaysUntilExpiration
                    },
                    validation = new
                    {
                        isValid = validationResult.IsValid,
                        isExpired = validationResult.IsExpired,
                        isRevoked = validationResult.IsRevoked,
                        revocationReason = validationResult.RevocationReason,
                        errors = validationResult.Errors,
                        warnings = validationResult.Warnings
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating certificate");
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        /// <summary>
        /// Obtiene los algoritmos de firma soportados
        /// GET /api/v1/as4/native/security/signature/algorithms
        /// </summary>
        [HttpGet("security/signature/algorithms")]
        public IActionResult GetSignatureAlgorithms(
            [FromServices] IAS4SignatureHandler signatureHandler)
        {
            try
            {
                var algorithms = signatureHandler.GetSupportedAlgorithms();

                return Ok(new
                {
                    success = true,
                    algorithms = algorithms.Select(a => new
                    {
                        algorithm = a.Algorithm.ToString(),
                        name = a.Name,
                        uri = a.Uri,
                        digestUri = a.DigestUri,
                        minimumKeySize = a.MinimumKeySize,
                        isRecommended = a.IsRecommended
                    })
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting signature algorithms");
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        /// <summary>
        /// Obtiene los algoritmos de cifrado soportados
        /// GET /api/v1/as4/native/security/encryption/algorithms
        /// </summary>
        [HttpGet("security/encryption/algorithms")]
        public IActionResult GetEncryptionAlgorithms(
            [FromServices] IAS4EncryptionHandler encryptionHandler)
        {
            try
            {
                var algorithms = encryptionHandler.GetSupportedAlgorithms();

                return Ok(new
                {
                    success = true,
                    algorithms = algorithms.Select(a => new
                    {
                        algorithm = a.Algorithm.ToString(),
                        name = a.Name,
                        uri = a.Uri,
                        keySize = a.KeySize,
                        mode = a.Mode,
                        isRecommended = a.IsRecommended
                    })
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting encryption algorithms");
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        private async Task<byte[]> ReadRequestBodyAsync()
        {
            using var memoryStream = new MemoryStream();
            await Request.Body.CopyToAsync(memoryStream);
            return memoryStream.ToArray();
        }
    }

    /// <summary>
    /// Request para búsqueda de mensajes
    /// </summary>
    public class AS4MessageSearchRequest
    {
        public string? PartyId { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public MessageStatus? Status { get; set; }
        public AS4MessageType? MessageType { get; set; }
        public string? Service { get; set; }
        public int MaxResults { get; set; } = 100;
        public int Skip { get; set; } = 0;
    }
}