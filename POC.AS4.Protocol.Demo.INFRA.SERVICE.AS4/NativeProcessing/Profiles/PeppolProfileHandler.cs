using Microsoft.Extensions.Logging;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Contracts;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models.Enums;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Profiles
{
    /// <summary>
    /// Handler para el perfil PEPPOL AS4
    /// Implementa reglas específicas según PEPPOL AS4 Profile v2.0
    /// 
    /// Referencias: 
    /// - PEPPOL AS4 Profile: https://docs.peppol.eu/edelivery/as4/specification/
    /// - PEPPOL Technical Specifications: https://docs.peppol.eu/edelivery/as4/
    /// - OpenPEPPOL: https://peppol.org/
    /// 
    /// Características principales:
    /// - Party IDs en formato: scheme::identifier (ej: "iso6523-actorid-upis::9915:test")
    /// - Documentos UBL (Invoice, CreditNote, Order, DespatchAdvice)
    /// - Signature obligatorio (RSA-SHA256)
    /// - Encryption opcional
    /// - Propiedades requeridas: originalSender, finalRecipient
    /// </summary>
    public class PeppolProfileHandler : IAS4ProfileHandler
    {
        private readonly ILogger<PeppolProfileHandler> _logger;

        // PEPPOL Process IDs conocidos según especificación PEPPOL
        private static readonly HashSet<string> PeppolProcessIds = new(StringComparer.OrdinalIgnoreCase)
        {
            // BIS Billing 3.0
            "urn:fdc:peppol.eu:2017:poacc:billing:01:1.0",
            "busdox-procid-ubl::urn:fdc:peppol.eu:2017:poacc:billing:01:1.0",
            
            // BIS Ordering 3.0
            "urn:fdc:peppol.eu:poacc:bis:ordering:3",
            "urn:fdc:peppol.eu:2017:poacc:ordering:01:1.0",
            
            // BIS Despatch Advice 3.0
            "urn:fdc:peppol.eu:poacc:bis:despatch_advice:3",
            "urn:fdc:peppol.eu:2017:poacc:despatchadvice:01:1.0",
            
            // BIS Catalogue 3.0
            "urn:fdc:peppol.eu:poacc:bis:catalogue:3",
            
            // BIS Order Response 3.0
            "urn:fdc:peppol.eu:poacc:bis:order_response:3"
        };

        // PEPPOL Document Types (UBL schemas)
        private static readonly HashSet<string> PeppolDocumentTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            "urn:oasis:names:specification:ubl:schema:xsd:Invoice-2::Invoice",
            "urn:oasis:names:specification:ubl:schema:xsd:CreditNote-2::CreditNote",
            "urn:oasis:names:specification:ubl:schema:xsd:Order-2::Order",
            "urn:oasis:names:specification:ubl:schema:xsd:OrderResponse-2::OrderResponse",
            "urn:oasis:names:specification:ubl:schema:xsd:DespatchAdvice-2::DespatchAdvice",
            "urn:oasis:names:specification:ubl:schema:xsd:Catalogue-2::Catalogue",
            "urn:oasis:names:specification:ubl:schema:xsd:ApplicationResponse-2::ApplicationResponse"
        };

        // PEPPOL Party ID Schemes válidos
        private static readonly HashSet<string> PeppolPartyIdSchemes = new(StringComparer.OrdinalIgnoreCase)
        {
            "iso6523-actorid-upis",
            "ean",
            "gln",
            "duns",
            "ovt",
            "dk:cvr",
            "it:vat",
            "no:orgnr",
            "se:orgnr",
            "fr:siren"
        };

        public string ProfileName => "PEPPOL";
        public string ProfileVersion => "2.0";

        public PeppolProfileHandler(ILogger<PeppolProfileHandler> logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public Task<bool> SupportsProcessIdAsync(string processId)
        {
            if (string.IsNullOrWhiteSpace(processId))
                return Task.FromResult(false);

            var isSupported = PeppolProcessIds.Contains(processId) ||
                            processId.Contains("peppol", StringComparison.OrdinalIgnoreCase) ||
                            processId.Contains("busdox-procid", StringComparison.OrdinalIgnoreCase);

            _logger.LogDebug("ProcessId '{ProcessId}' PEPPOL support: {IsSupported}",
                processId, isSupported);

            return Task.FromResult(isSupported);
        }

        public Task<bool> SupportsDocumentTypeAsync(string documentType)
        {
            if (string.IsNullOrWhiteSpace(documentType))
                return Task.FromResult(false);

            var isSupported = PeppolDocumentTypes.Contains(documentType) ||
                            documentType.Contains("urn:oasis:names:specification:ubl", StringComparison.OrdinalIgnoreCase);

            _logger.LogDebug("DocumentType '{DocumentType}' PEPPOL support: {IsSupported}",
                documentType, isSupported);

            return Task.FromResult(isSupported);
        }

        public async Task<AS4ValidationResult> ValidateMessageAsync(
            AS4Message message,
            CancellationToken cancellationToken = default)
        {
            var result = AS4ValidationResult.Success(ProfileName);

            try
            {
                _logger.LogInformation("Validating message {MessageId} against PEPPOL profile v{Version}",
                    message.MessageId, ProfileVersion);

                // 1. Validar Party IDs según formato PEPPOL
                if (message.From == null || string.IsNullOrWhiteSpace(message.From.PartyId))
                {
                    result.AddError("Sender PartyId is required in PEPPOL profile");
                }
                else if (!await ValidatePartyIdFormatAsync(message.From.PartyId, message.From.PartyIdType))
                {
                    result.AddError($"Invalid PEPPOL sender PartyId format: {message.From.PartyId}");
                }

                if (message.To == null || string.IsNullOrWhiteSpace(message.To.PartyId))
                {
                    result.AddError("Receiver PartyId is required in PEPPOL profile");
                }
                else if (!await ValidatePartyIdFormatAsync(message.To.PartyId, message.To.PartyIdType))
                {
                    result.AddError($"Invalid PEPPOL receiver PartyId format: {message.To.PartyId}");
                }

                // 2. Validar CollaborationInfo
                if (message.CollaborationInfo == null)
                {
                    result.AddError("CollaborationInfo is required in PEPPOL profile");
                }
                else
                {
                    // Validar Service (ProcessId)
                    if (string.IsNullOrEmpty(message.CollaborationInfo.Service))
                    {
                        result.AddError("Service/ProcessId is required in PEPPOL profile");
                    }
                    else if (!await SupportsProcessIdAsync(message.CollaborationInfo.Service))
                    {
                        result.AddWarning($"Service '{message.CollaborationInfo.Service}' is not a standard PEPPOL ProcessId");
                    }

                    // Validar Action
                    if (string.IsNullOrEmpty(message.CollaborationInfo.Action))
                    {
                        result.AddError("Action is required in PEPPOL profile");
                    }
                }

                // 3. Validar propiedades requeridas por PEPPOL
                var requiredProperties = new[] { "originalSender", "finalRecipient" };
                foreach (var prop in requiredProperties)
                {
                    if (!message.Properties.ContainsKey(prop))
                    {
                        result.AddError($"Required PEPPOL property '{prop}' is missing");
                    }
                }

                // 4. Validar payload
                if (message.Payloads == null || !message.Payloads.Any())
                {
                    result.AddError("At least one payload is required in PEPPOL profile");
                }
                else
                {
                    // Validar que el payload tenga MimeType válido
                    foreach (var payload in message.Payloads)
                    {
                        if (string.IsNullOrEmpty(payload.MimeType))
                        {
                            result.AddWarning($"Payload {payload.PartId} missing MimeType");
                        }
                        else if (!IsValidPeppolMimeType(payload.MimeType))
                        {
                            result.AddWarning($"Payload {payload.PartId} has non-standard MimeType: {payload.MimeType}");
                        }
                    }
                }

                // 5. Validar seguridad (PEPPOL requiere signature)
                if (message.SecurityInfo == null || !message.SecurityInfo.IsSigned)
                {
                    result.AddError("Digital signature is mandatory in PEPPOL profile");
                }

                // 6. Validar roles
                if (message.From?.Role != null && !IsValidPeppolRole(message.From.Role))
                {
                    result.AddWarning($"Sender role '{message.From.Role}' is not a standard PEPPOL role");
                }

                if (message.To?.Role != null && !IsValidPeppolRole(message.To.Role))
                {
                    result.AddWarning($"Receiver role '{message.To.Role}' is not a standard PEPPOL role");
                }

                result.IsValid = !result.Errors.Any();

                if (!result.IsValid)
                {
                    _logger.LogWarning("PEPPOL validation failed for message {MessageId}. Errors: {Errors}",
                        message.MessageId, string.Join("; ", result.Errors));
                }
                else if (result.Warnings.Any())
                {
                    _logger.LogWarning("PEPPOL validation passed with warnings for message {MessageId}. Warnings: {Warnings}",
                        message.MessageId, string.Join("; ", result.Warnings));
                }
                else
                {
                    _logger.LogInformation("Message {MessageId} successfully validated against PEPPOL profile",
                        message.MessageId);
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating PEPPOL message {MessageId}", message.MessageId);
                result.AddError($"Validation error: {ex.Message}");
                result.IsValid = false;
                return result;
            }
        }

        public Task<AS4Message> TransformMessageAsync(
            AS4Message message,
            CancellationToken cancellationToken = default)
        {
            _logger.LogDebug("Applying PEPPOL transformations to message {MessageId}", message.MessageId);

            // Asegurar que las propiedades PEPPOL estén presentes con valores por defecto si faltan
            if (!message.Properties.ContainsKey("compressionType"))
            {
                message.Properties["compressionType"] = "application/gzip";
                _logger.LogDebug("Added default compressionType for message {MessageId}", message.MessageId);
            }

            // Normalizar roles si no están presentes
            if (message.From != null && string.IsNullOrWhiteSpace(message.From.Role))
            {
                message.From.Role = "http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/initiator";
            }

            if (message.To != null && string.IsNullOrWhiteSpace(message.To.Role))
            {
                message.To.Role = "http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/responder";
            }

            return Task.FromResult(message);
        }

        public Task<AS4SecurityConfig> GetSecurityConfigAsync(CancellationToken cancellationToken = default)
        {
            // PEPPOL AS4 Profile security requirements según especificación
            return Task.FromResult(new AS4SecurityConfig
            {
                RequireSignature = true,
                RequireEncryption = false, // Opcional en PEPPOL v2.0
                SignatureAlgorithm = "http://www.w3.org/2001/04/xmldsig-more#rsa-sha256",
                DigestAlgorithm = "http://www.w3.org/2001/04/xmlenc#sha256",
                EncryptionAlgorithm = "http://www.w3.org/2009/xmlenc11#aes128-gcm",
                RequireTimestamp = true,
                TimestampTolerance = TimeSpan.FromMinutes(5)
            });
        }

        public Task<bool> ValidatePartyIdFormatAsync(string partyId, string? partyIdType = null)
        {
            if (string.IsNullOrWhiteSpace(partyId))
                return Task.FromResult(false);

            // PEPPOL PartyId debe tener formato: scheme::identifier
            // Ejemplo: "iso6523-actorid-upis::9915:test"
            var parts = partyId.Split("::", StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length != 2)
            {
                _logger.LogDebug("PartyId '{PartyId}' does not follow PEPPOL format (scheme::identifier)", partyId);
                return Task.FromResult(false);
            }

            var scheme = parts[0].ToLowerInvariant();
            var identifier = parts[1];

            // Validar que el scheme sea uno de los permitidos por PEPPOL
            var isValidScheme = PeppolPartyIdSchemes.Any(s =>
                scheme.Contains(s.ToLowerInvariant()));

            if (!isValidScheme)
            {
                _logger.LogDebug("PartyId scheme '{Scheme}' is not a valid PEPPOL scheme", scheme);
                return Task.FromResult(false);
            }

            // Validar que el identifier no esté vacío
            if (string.IsNullOrWhiteSpace(identifier))
            {
                _logger.LogDebug("PartyId identifier is empty in '{PartyId}'", partyId);
                return Task.FromResult(false);
            }

            return Task.FromResult(true);
        }

        /// <summary>
        /// Valida que el MimeType sea válido para PEPPOL
        /// </summary>
        private bool IsValidPeppolMimeType(string mimeType)
        {
            var validMimeTypes = new[]
            {
                "application/xml",
                "text/xml",
                "application/pdf",
                "application/gzip",
                "application/octet-stream"
            };

            return validMimeTypes.Any(mt => mimeType.StartsWith(mt, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Valida que el rol sea válido según PEPPOL/ebMS3
        /// </summary>
        private bool IsValidPeppolRole(string role)
        {
            var validRoles = new[]
            {
                "http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/initiator",
                "http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/responder",
                "http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/defaultRole"
            };

            return validRoles.Contains(role, StringComparer.OrdinalIgnoreCase);
        }
    }
}
