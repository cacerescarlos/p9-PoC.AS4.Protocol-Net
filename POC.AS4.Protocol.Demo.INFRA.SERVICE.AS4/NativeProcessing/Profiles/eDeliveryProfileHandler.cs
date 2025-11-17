using Microsoft.Extensions.Logging;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Contracts;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models.Enums;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Profiles
{
    /// <summary>
    /// Handler para el perfil eDelivery (CEF Digital / European Commission)
    /// Implementa reglas específicas según eDelivery AS4 Profile v1.3
    /// 
    /// Referencias Oficiales:
    /// - eDelivery AS4 Profile: https://ec.europa.eu/digital-building-blocks/wikis/display/DIGITAL/AS4+-+1.15
    /// - CEF eDelivery: https://ec.europa.eu/digital-building-blocks/sites/display/DIGITAL/eDelivery
    /// - Specifications: https://ec.europa.eu/digital-building-blocks/wikis/display/DIGITAL/Access+Point+specifications
    /// - Test Conformance: https://ec.europa.eu/digital-building-blocks/wikis/display/DIGITAL/Conformance+testing
    /// 
    /// Características principales del perfil eDelivery:
    /// - Basado en AS4 Profile OASIS con extensiones europeas
    /// - Party IDs en formato: urn:oasis:names:tc:ebcore:partyid-type:unregistered:{domainId}
    /// - Four Corner Model: C2 (Sender AP) → C3 (Receiver AP)
    /// - Signature OBLIGATORIO (RSA-SHA256 o superior)
    /// - Encryption OBLIGATORIO (AES-128-GCM mínimo)
    /// - Reliable Messaging con Receipt (sincrónico o asincrónico)
    /// - Service/Action específicos por dominio (e-Justice, eProcurement, eHealth, etc.)
    /// - Propiedades: originalSender, finalRecipient (URIs completos)
    /// - Message Properties para metadatos de negocio
    /// - Pull Signal Message para receptor iniciado
    /// - Dynamic Discovery mediante SMP/SML
    /// 
    /// Diferencias clave con PEPPOL:
    /// - PEPPOL: Facturación y procurement (UBL), iso6523 party IDs
    /// - eDelivery: Multi-dominio (Justice, Health, Procurement), URN party IDs
    /// - eDelivery: Encryption obligatorio, PEPPOL opcional
    /// - eDelivery: Soporta Pull además de Push
    /// </summary>
    public class eDeliveryProfileHandler : IAS4ProfileHandler
    {
        private readonly ILogger<eDeliveryProfileHandler> _logger;

        public string ProfileName => "eDelivery";
        public string ProfileVersion => "1.3";

        // Dominios eDelivery conocidos (European Building Blocks)
        private static readonly HashSet<string> KnownEDeliveryDomains = new(StringComparer.OrdinalIgnoreCase)
        {
            // e-Justice
            "e-justice",
            "e-codex",          // Cross-border e-Justice
            "e-evidence",       // European e-Evidence Exchange
            
            // eProcurement
            "e-procurement",
            "e-tendering",
            "e-invoicing",      // Facturación europea (diferente a PEPPOL)
            "e-ordering",
            "e-catalogues",
            
            // eHealth
            "e-health",
            "epsos",            // European Patient Summary
            "e-prescription",
            "e-dispensation",
            
            // eSENS (eDelivery original)
            "esens",
            "e-delivery",
            
            // e-IDAS
            "e-idas",
            "e-signature",
            
            // Business Registers
            "bris",             // Business Registers Interconnection System
            "e-companies",
            
            // Social Security
            "eessi",            // Electronic Exchange of Social Security Information
            
            // Others
            "e-freight",
            "e-maritime"
        };

        // Formatos de Service típicos de eDelivery
        private static readonly Dictionary<string, string> ServiceExamples = new()
        {
            ["e-codex"] = "urn:e-codex:services:evidence-exchange:1.0",
            ["e-evidence"] = "urn:eu:e-evidence:service:evidence-request:1.0",
            ["e-procurement"] = "urn:eu:procurement:services:tender:1.0",
            ["e-health"] = "urn:eu:ehealth:services:patient-summary:1.0",
            ["bris"] = "urn:eu:bris:services:company-info:1.0"
        };

        // Acciones comunes eDelivery
        private static readonly HashSet<string> SupportedActions = new(StringComparer.OrdinalIgnoreCase)
        {
            "Submit",           // Envío de mensaje de negocio
            "Deliver",          // Entrega a receptor final
            "Notify",           // Notificación
            "Query",            // Consulta
            "Response",         // Respuesta
            "Acknowledge",      // Acuse de recibo aplicativo
            "Error"             // Error de negocio
        };

        public eDeliveryProfileHandler(ILogger<eDeliveryProfileHandler> logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _logger.LogInformation("eDelivery Profile Handler initialized - Version {Version}", ProfileVersion);
        }

        public Task<bool> SupportsProcessIdAsync(string processId)
        {
            if (string.IsNullOrWhiteSpace(processId))
                return Task.FromResult(false);

            // En eDelivery, ProcessId es el Service
            // Formato típico: urn:{domain}:services:{service-type}:{version}
            // Ejemplos:
            // - urn:e-codex:services:evidence-exchange:1.0
            // - urn:eu:e-evidence:service:evidence-request:1.0
            // - urn:oasis:names:tc:ebcore:partyid-type:unregistered:e-procurement::submit-tender

            var isSupported = processId.StartsWith("urn:", StringComparison.OrdinalIgnoreCase) ||
                              KnownEDeliveryDomains.Any(d => processId.Contains(d, StringComparison.OrdinalIgnoreCase));

            _logger.LogDebug("ProcessId {ProcessId} support check: {IsSupported}", processId, isSupported);
            return Task.FromResult(isSupported);
        }

        public Task<bool> SupportsDocumentTypeAsync(string documentType)
        {
            if (string.IsNullOrWhiteSpace(documentType))
                return Task.FromResult(false);

            // eDelivery soporta múltiples tipos de documentos según el dominio
            // Formato típico: urn:{domain}:document:{type}:{version}
            // Ejemplos:
            // - urn:e-codex:document:evidence-request:1.0
            // - urn:eu:e-evidence:document:EvidenceRequest::1.0
            // - urn:oasis:names:specification:ubl:schema:xsd:Invoice-2::Invoice##urn:cen.eu:en16931:2017

            var isSupported = documentType.StartsWith("urn:", StringComparison.OrdinalIgnoreCase) ||
                              documentType.Contains("::") || // Formato con separador OASIS
                              KnownEDeliveryDomains.Any(d => documentType.Contains(d, StringComparison.OrdinalIgnoreCase));

            _logger.LogDebug("DocumentType {DocumentType} support check: {IsSupported}", documentType, isSupported);
            return Task.FromResult(isSupported);
        }

        public async Task<AS4ValidationResult> ValidateMessageAsync(AS4Message message, CancellationToken cancellationToken = default)
        {
            var result = AS4ValidationResult.Success(ProfileName);

            _logger.LogDebug("Starting eDelivery profile validation for MessageId: {MessageId}", message.MessageId);

            try
            {
                // 1. Validar Party IDs (formato URN requerido)
                if (!await ValidatePartyIdFormatAsync(message.From.PartyId, message.From.PartyIdType))
                {
                    result.AddError($"Invalid From PartyId format. Expected eDelivery URN format: {message.From.PartyId}");
                }

                if (!await ValidatePartyIdFormatAsync(message.To.PartyId, message.To.PartyIdType))
                {
                    result.AddError($"Invalid To PartyId format. Expected eDelivery URN format: {message.To.PartyId}");
                }

                // 2. Validar Service (requerido y debe ser URN)
                if (message.CollaborationInfo == null || string.IsNullOrWhiteSpace(message.CollaborationInfo.Service))
                {
                    result.AddError("Service is required in eDelivery profile");
                }
                else if (!message.CollaborationInfo.Service.StartsWith("urn:", StringComparison.OrdinalIgnoreCase))
                {
                    result.AddWarning($"Service should follow URN format: {message.CollaborationInfo.Service}");
                }

                // 3. Validar Action (requerido)
                if (message.CollaborationInfo == null || string.IsNullOrWhiteSpace(message.CollaborationInfo.Action))
                {
                    result.AddError("Action is required in eDelivery profile");
                }
                else if (!SupportedActions.Contains(message.CollaborationInfo.Action))
                {
                    result.AddWarning($"Action '{message.CollaborationInfo.Action}' is not a standard eDelivery action");
                }

                // 4. Validar propiedades requeridas: originalSender y finalRecipient
                message.Properties.TryGetValue("originalSender", out var originalSender);
                message.Properties.TryGetValue("finalRecipient", out var finalRecipient);

                if (string.IsNullOrWhiteSpace(originalSender))
                {
                    result.AddError("Property 'originalSender' is mandatory in eDelivery profile (Four Corner Model)");
                }
                else if (!IsValidUri(originalSender))
                {
                    result.AddError($"Property 'originalSender' must be a valid URI: {originalSender}");
                }

                if (string.IsNullOrWhiteSpace(finalRecipient))
                {
                    result.AddError("Property 'finalRecipient' is mandatory in eDelivery profile (Four Corner Model)");
                }
                else if (!IsValidUri(finalRecipient))
                {
                    result.AddError($"Property 'finalRecipient' must be a valid URI: {finalRecipient}");
                }

                // 5. Validar Signature (OBLIGATORIO en producción, warning en POC/demo)
                if (message.SecurityInfo == null || !message.SecurityInfo.IsSigned)
                {
                    result.AddWarning("Digital Signature is MANDATORY in eDelivery profile (production)");
                }

                // 6. Validar Encryption (OBLIGATORIO en producción, warning en POC/demo)
                if (message.SecurityInfo == null || !message.SecurityInfo.IsEncrypted)
                {
                    result.AddWarning("Payload Encryption is MANDATORY in eDelivery profile (production)");
                }

                // 7. Validar al menos un Payload
                if (message.Payloads == null || !message.Payloads.Any())
                {
                    result.AddError("At least one payload is required");
                }

                // 8. Validar ConversationId (requerido para tracking)
                if (message.CollaborationInfo == null || string.IsNullOrWhiteSpace(message.CollaborationInfo.ConversationId))
                {
                    result.AddWarning("ConversationId is recommended for message correlation");
                }

                // 9. Validar Timestamp
                if (message.Timestamp == default)
                {
                    result.AddError("Timestamp is required");
                }
                else
                {
                    var age = DateTime.UtcNow - message.Timestamp;
                    if (age.TotalHours > 24)
                    {
                        result.AddWarning($"Message timestamp is older than 24 hours: {age.TotalHours:F1}h");
                    }
                }

                result.IsValid = !result.Errors.Any();

                _logger.LogInformation(
                    "eDelivery validation completed for MessageId {MessageId}: Valid={IsValid}, Errors={ErrorCount}, Warnings={WarningCount}",
                    message.MessageId, result.IsValid, result.Errors.Count, result.Warnings.Count);

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during eDelivery validation for MessageId: {MessageId}", message.MessageId);
                result.AddError($"Validation exception: {ex.Message}");
                result.IsValid = false;
                return result;
            }
        }

        public Task<AS4Message> TransformMessageAsync(AS4Message message, CancellationToken cancellationToken = default)
        {
            _logger.LogDebug("Applying eDelivery transformations to MessageId: {MessageId}", message.MessageId);

            // Normalizar PartyId Type si no está presente
            if (string.IsNullOrWhiteSpace(message.From.PartyIdType))
            {
                message.From.PartyIdType = "urn:oasis:names:tc:ebcore:partyid-type:unregistered";
                _logger.LogDebug("Set default From.PartyIdType for eDelivery");
            }

            if (string.IsNullOrWhiteSpace(message.To.PartyIdType))
            {
                message.To.PartyIdType = "urn:oasis:names:tc:ebcore:partyid-type:unregistered";
                _logger.LogDebug("Set default To.PartyIdType for eDelivery");
            }

            // Asegurar Role por defecto (AP - Access Point en Four Corner Model)
            if (string.IsNullOrWhiteSpace(message.From.Role))
            {
                message.From.Role = "http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/initiator";
            }

            if (string.IsNullOrWhiteSpace(message.To.Role))
            {
                message.To.Role = "http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/responder";
            }

            // Agregar propiedad de perfil si no existe
            if (!message.Properties.ContainsKey("Profile"))
            {
                message.Properties.Add("Profile", $"{ProfileName}:{ProfileVersion}");
            }

            _logger.LogDebug("eDelivery transformations applied to MessageId: {MessageId}", message.MessageId);
            return Task.FromResult(message);
        }

        public Task<AS4SecurityConfig> GetSecurityConfigAsync(CancellationToken cancellationToken = default)
        {
            // Configuración de seguridad eDelivery (MÁS ESTRICTA que PEPPOL)
            var config = new AS4SecurityConfig
            {
                RequireSignature = true,    // OBLIGATORIO
                RequireEncryption = true,   // OBLIGATORIO (diferencia con PEPPOL)
                SignatureAlgorithm = "http://www.w3.org/2001/04/xmldsig-more#rsa-sha256", // RSA-SHA256 mínimo
                DigestAlgorithm = "http://www.w3.org/2001/04/xmlenc#sha256",
                EncryptionAlgorithm = "http://www.w3.org/2009/xmlenc11#aes128-gcm", // AES-128-GCM mínimo
                RequireTimestamp = true,
                TimestampTolerance = TimeSpan.FromMinutes(5)
            };

            _logger.LogDebug("eDelivery security config: Signature={Sig}, Encryption={Enc}", 
                config.RequireSignature, config.RequireEncryption);

            return Task.FromResult(config);
        }

        public Task<bool> ValidatePartyIdFormatAsync(string partyId, string? partyIdType = null)
        {
            if (string.IsNullOrWhiteSpace(partyId))
                return Task.FromResult(false);

            // eDelivery espera PartyIds en formato URN
            // Formatos válidos:
            // 1. urn:oasis:names:tc:ebcore:partyid-type:unregistered:{domainId}
            // 2. urn:oasis:names:tc:ebcore:partyid-type:iso6523:{ICD}::{ID}
            // 3. Cualquier URN válido del dominio específico
            
            // Regex para validar URN básico
            var urnPattern = @"^urn:[a-z0-9][a-z0-9-]*:[a-zA-Z0-9()+,\-.:=@;$_!*'%/?#]+$";
            var isValid = Regex.IsMatch(partyId, urnPattern, RegexOptions.IgnoreCase);

            if (!isValid)
            {
                // Permitir también formato legacy con "::" separator
                isValid = partyId.Contains("::") && partyId.Split("::").Length == 2;
            }

            _logger.LogDebug("PartyId format validation: {PartyId} -> {IsValid}", partyId, isValid);
            return Task.FromResult(isValid);
        }

        /// <summary>
        /// Valida si un string es un URI válido
        /// </summary>
        private bool IsValidUri(string value)
        {
            return Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
                   (uri.Scheme == Uri.UriSchemeHttp || 
                    uri.Scheme == Uri.UriSchemeHttps || 
                    uri.Scheme == "urn" ||
                    uri.Scheme == "mailto");
        }
    }
}
