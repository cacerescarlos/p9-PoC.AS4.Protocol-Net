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
    /// Handler para el perfil genérico AS4 (OASIS AS4 Profile Base)
    /// Implementa reglas mínimas según OASIS AS4 Profile v1.0 sin extensiones específicas
    /// 
    /// Referencias Oficiales:
    /// - OASIS AS4 Profile v1.0: http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/profiles/AS4-profile/v1.0/
    /// - ebMS3 Core Specification: http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/core/os/ebms_core-3.0-spec-os.pdf
    /// - OASIS ebXML Messaging: https://www.oasis-open.org/committees/tc_home.php?wg_abbrev=ebxml-msg
    /// - AS4 Conformance Clauses: http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/profiles/AS4-profile/v1.0/os/AS4-profile-v1.0-os.html#_Toc364461288
    /// 
    /// Características del perfil genérico AS4:
    /// - Profile más básico y flexible (sin restricciones de dominio específico)
    /// - Cumplimiento mínimo de OASIS ebMS3 Core
    /// - Party IDs: Cualquier formato, PartyIdType opcional
    /// - Signature: OPCIONAL (depende de la configuración)
    /// - Encryption: OPCIONAL (depende de la configuración)
    /// - Service/Action: Cualquier valor permitido
    /// - Properties: No hay propiedades obligatorias (a diferencia de PEPPOL/eDelivery)
    /// - Receipt: Soportado pero no obligatorio
    /// - PMode: Configurable por negociación
    /// 
    /// Casos de uso:
    /// - Comunicaciones B2B genéricas sin perfil específico
    /// - Prototipado y testing
    /// - Integraciones legacy que no cumplen perfiles específicos
    /// - Punto de partida antes de adoptar perfil especializado (PEPPOL/eDelivery)
    /// 
    /// Diferencias clave con otros perfiles:
    /// ┌─────────────────┬──────────────┬──────────────┬──────────────────┐
    /// │ Característica  │ Generic AS4  │ PEPPOL       │ eDelivery        │
    /// ├─────────────────┼──────────────┼──────────────┼──────────────────┤
    /// │ Signature       │ Opcional     │ Obligatorio  │ Obligatorio      │
    /// │ Encryption      │ Opcional     │ Opcional     │ Obligatorio      │
    /// │ Party ID Format │ Cualquiera   │ iso6523      │ URN              │
    /// │ Properties      │ Ninguna      │ 2 requeridas │ 2 requeridas     │
    /// │ Dominio         │ General      │ Procurement  │ Multi-dominio EU │
    /// │ Strictness      │ ⭐ Flexible  │ ⭐⭐ Medio   │ ⭐⭐⭐ Estricto │
    /// └─────────────────┴──────────────┴──────────────┴──────────────────┘
    /// </summary>
    public class GenericAS4ProfileHandler : IAS4ProfileHandler
    {
        private readonly ILogger<GenericAS4ProfileHandler> _logger;

        public string ProfileName => "Generic AS4";
        public string ProfileVersion => "1.0";

        // Algoritmos de firma soportados según OASIS AS4 Profile
        private static readonly HashSet<string> SupportedSignatureAlgorithms = new(StringComparer.OrdinalIgnoreCase)
        {
            "http://www.w3.org/2001/04/xmldsig-more#rsa-sha256",  // Recomendado
            "http://www.w3.org/2001/04/xmldsig-more#rsa-sha384",
            "http://www.w3.org/2001/04/xmldsig-more#rsa-sha512",
            "http://www.w3.org/2001/04/xmldsig-more#ecdsa-sha256",
            "http://www.w3.org/2001/04/xmldsig-more#ecdsa-sha384"
        };

        // Algoritmos de cifrado soportados según OASIS AS4 Profile
        private static readonly HashSet<string> SupportedEncryptionAlgorithms = new(StringComparer.OrdinalIgnoreCase)
        {
            "http://www.w3.org/2009/xmlenc11#aes128-gcm",         // Recomendado
            "http://www.w3.org/2009/xmlenc11#aes256-gcm",
            "http://www.w3.org/2001/04/xmlenc#aes128-cbc",
            "http://www.w3.org/2001/04/xmlenc#aes256-cbc"
        };

        // Roles estándar ebMS3
        private static readonly HashSet<string> StandardRoles = new(StringComparer.OrdinalIgnoreCase)
        {
            "http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/initiator",
            "http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/responder",
            "http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/defaultRole"
        };

        public GenericAS4ProfileHandler(ILogger<GenericAS4ProfileHandler> logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _logger.LogInformation("Generic AS4 Profile Handler initialized - Version {Version}", ProfileVersion);
        }

        public Task<bool> SupportsProcessIdAsync(string processId)
        {
            // Generic AS4 acepta cualquier ProcessId/Service
            // No hay restricciones específicas de formato o dominio
            var isSupported = !string.IsNullOrWhiteSpace(processId);

            _logger.LogDebug("ProcessId {ProcessId} support check: {IsSupported} (Generic accepts all)", 
                processId, isSupported);

            return Task.FromResult(isSupported);
        }

        public Task<bool> SupportsDocumentTypeAsync(string documentType)
        {
            // Generic AS4 acepta cualquier tipo de documento
            // Puede ser URN, MIME type, o identificador custom
            var isSupported = !string.IsNullOrWhiteSpace(documentType);

            _logger.LogDebug("DocumentType {DocumentType} support check: {IsSupported} (Generic accepts all)", 
                documentType, isSupported);

            return Task.FromResult(isSupported);
        }

        public async Task<AS4ValidationResult> ValidateMessageAsync(AS4Message message, CancellationToken cancellationToken = default)
        {
            var result = AS4ValidationResult.Success(ProfileName);

            _logger.LogDebug("Starting Generic AS4 profile validation for MessageId: {MessageId}", message.MessageId);

            try
            {
                // Validaciones MÍNIMAS según ebMS3 Core Specification

                // 1. MessageId requerido (ebMS3 Core obligatorio)
                if (string.IsNullOrWhiteSpace(message.MessageId))
                {
                    result.AddError("MessageId is required (ebMS3 Core)");
                }
                else if (message.MessageId.Length > 255)
                {
                    result.AddWarning("MessageId should not exceed 255 characters");
                }

                // 2. Timestamp requerido
                if (message.Timestamp == default)
                {
                    result.AddError("Timestamp is required (ebMS3 Core)");
                }

                // 3. From PartyId requerido
                if (string.IsNullOrWhiteSpace(message.From?.PartyId))
                {
                    result.AddError("From PartyId is required (ebMS3 Core)");
                }
                else
                {
                    // Validar formato básico (no hay restricciones específicas en Generic)
                    if (!await ValidatePartyIdFormatAsync(message.From.PartyId, message.From.PartyIdType))
                    {
                        result.AddWarning($"From PartyId has unusual format: {message.From.PartyId}");
                    }
                }

                // 4. To PartyId requerido
                if (string.IsNullOrWhiteSpace(message.To?.PartyId))
                {
                    result.AddError("To PartyId is required (ebMS3 Core)");
                }
                else
                {
                    if (!await ValidatePartyIdFormatAsync(message.To.PartyId, message.To.PartyIdType))
                    {
                        result.AddWarning($"To PartyId has unusual format: {message.To.PartyId}");
                    }
                }

                // 5. Service requerido (ebMS3 Core)
                if (message.CollaborationInfo == null || string.IsNullOrWhiteSpace(message.CollaborationInfo.Service))
                {
                    result.AddError("Service is required (ebMS3 Core)");
                }

                // 6. Action requerido (ebMS3 Core)
                if (message.CollaborationInfo == null || string.IsNullOrWhiteSpace(message.CollaborationInfo.Action))
                {
                    result.AddError("Action is required (ebMS3 Core)");
                }

                // 7. Validar Roles si están presentes
                if (!string.IsNullOrWhiteSpace(message.From?.Role) && 
                    !StandardRoles.Contains(message.From.Role))
                {
                    result.AddWarning($"From Role is not standard ebMS3 role: {message.From.Role}");
                }

                if (!string.IsNullOrWhiteSpace(message.To?.Role) && 
                    !StandardRoles.Contains(message.To.Role))
                {
                    result.AddWarning($"To Role is not standard ebMS3 role: {message.To.Role}");
                }

                // 8. Advertencias de seguridad (NO obligatorias en Generic)
                if (message.SecurityInfo == null || !message.SecurityInfo.IsSigned)
                {
                    result.AddWarning("Message is not signed. Consider enabling signature for security.");
                }

                if (message.SecurityInfo == null || !message.SecurityInfo.IsEncrypted)
                {
                    result.AddWarning("Message payloads are not encrypted. Consider enabling encryption for sensitive data.");
                }

                // 9. ConversationId recomendado para tracking
                if (message.CollaborationInfo == null || string.IsNullOrWhiteSpace(message.CollaborationInfo.ConversationId))
                {
                    result.AddWarning("ConversationId is recommended for message correlation");
                }
                else if (message.CollaborationInfo.ConversationId == message.MessageId)
                {
                    // Esto es válido para mensajes iniciales de conversación
                    _logger.LogDebug("ConversationId equals MessageId (initial message in conversation)");
                }

                // 10. Validar que exista al menos un payload (típico pero no obligatorio en ebMS3 Core)
                if (message.Payloads == null || !message.Payloads.Any())
                {
                    result.AddWarning("No payloads found. Empty messages are valid but unusual.");
                }

                // 11. Validar RefToMessageId si es un mensaje de respuesta
                if (!string.IsNullOrWhiteSpace(message.RefToMessageId))
                {
                    _logger.LogDebug("Message is a response to MessageId: {RefToMessageId}", message.RefToMessageId);
                    
                    // En Generic, solo advertimos si ConversationId no coincide
                    if (message.CollaborationInfo != null && 
                        !string.IsNullOrWhiteSpace(message.CollaborationInfo.ConversationId) && 
                        message.CollaborationInfo.ConversationId != message.RefToMessageId)
                    {
                        // Esto es esperado: ConversationId debería ser consistente en toda la conversación
                        _logger.LogDebug("ConversationId differs from RefToMessageId (expected for multi-message conversations)");
                    }
                }

                result.IsValid = !result.Errors.Any();

                _logger.LogInformation(
                    "Generic AS4 validation completed for MessageId {MessageId}: Valid={IsValid}, Errors={ErrorCount}, Warnings={WarningCount}",
                    message.MessageId, result.IsValid, result.Errors.Count, result.Warnings.Count);

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during Generic AS4 validation for MessageId: {MessageId}", message.MessageId);
                result.AddError($"Validation exception: {ex.Message}");
                result.IsValid = false;
                return result;
            }
        }

        public Task<AS4Message> TransformMessageAsync(AS4Message message, CancellationToken cancellationToken = default)
        {
            _logger.LogDebug("Applying Generic AS4 transformations to MessageId: {MessageId}", message.MessageId);

            // Transformaciones mínimas para cumplir ebMS3 Core

            // 1. Asegurar Roles por defecto si no están presentes
            if (string.IsNullOrWhiteSpace(message.From?.Role))
            {
                message.From.Role = "http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/initiator";
                _logger.LogDebug("Set default From.Role to initiator");
            }

            if (string.IsNullOrWhiteSpace(message.To?.Role))
            {
                message.To.Role = "http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/responder";
                _logger.LogDebug("Set default To.Role to responder");
            }

            // 2. Asegurar ConversationId si no existe (usar MessageId para mensajes iniciales)
            if (message.CollaborationInfo != null && string.IsNullOrWhiteSpace(message.CollaborationInfo.ConversationId))
            {
                message.CollaborationInfo.ConversationId = message.MessageId;
                _logger.LogDebug("Set ConversationId to MessageId (initial conversation message)");
            }

            // 3. Agregar propiedad de perfil para identificación
            if (!message.Properties.ContainsKey("Profile"))
            {
                message.Properties.Add("Profile", $"{ProfileName}:{ProfileVersion}");
            }

            // 4. Normalizar ServiceType si está presente
            if (message.CollaborationInfo != null && 
                !string.IsNullOrWhiteSpace(message.CollaborationInfo.ServiceType) && 
                !message.CollaborationInfo.ServiceType.Contains(":"))
            {
                // Agregar namespace por defecto si no tiene
                _logger.LogDebug("ServiceType provided without namespace: {ServiceType}", message.CollaborationInfo.ServiceType);
            }

            _logger.LogDebug("Generic AS4 transformations applied to MessageId: {MessageId}", message.MessageId);
            return Task.FromResult(message);
        }

        public Task<AS4SecurityConfig> GetSecurityConfigAsync(CancellationToken cancellationToken = default)
        {
            // Configuración de seguridad Generic AS4 (FLEXIBLE - todo opcional)
            var config = new AS4SecurityConfig
            {
                RequireSignature = false,       // OPCIONAL en Generic
                RequireEncryption = false,      // OPCIONAL en Generic
                SignatureAlgorithm = "http://www.w3.org/2001/04/xmldsig-more#rsa-sha256", // Si se usa, RSA-SHA256 recomendado
                DigestAlgorithm = "http://www.w3.org/2001/04/xmlenc#sha256",
                EncryptionAlgorithm = "http://www.w3.org/2009/xmlenc11#aes128-gcm", // Si se usa, AES-128-GCM recomendado
                RequireTimestamp = true,        // Recomendado pero no obligatorio
                TimestampTolerance = TimeSpan.FromMinutes(10) // Más tolerante que perfiles específicos
            };

            _logger.LogDebug("Generic AS4 security config (flexible): Signature={Sig}, Encryption={Enc}", 
                config.RequireSignature, config.RequireEncryption);

            return Task.FromResult(config);
        }

        public Task<bool> ValidatePartyIdFormatAsync(string partyId, string? partyIdType = null)
        {
            if (string.IsNullOrWhiteSpace(partyId))
                return Task.FromResult(false);

            // Generic AS4 acepta casi cualquier formato de PartyId
            // Solo validamos requisitos básicos:
            // 1. No puede estar vacío
            // 2. No debe exceder longitud razonable (255 caracteres según ebMS3)
            // 3. No debe contener caracteres de control

            var isValid = true;

            if (partyId.Length > 255)
            {
                _logger.LogWarning("PartyId exceeds recommended length of 255 characters: {Length}", partyId.Length);
                isValid = false;
            }

            // Verificar que no contenga caracteres de control
            if (partyId.Any(c => char.IsControl(c)))
            {
                _logger.LogWarning("PartyId contains control characters: {PartyId}", partyId);
                isValid = false;
            }

            // Validar PartyIdType si está presente (debe ser URI)
            if (!string.IsNullOrWhiteSpace(partyIdType))
            {
                if (!Uri.IsWellFormedUriString(partyIdType, UriKind.Absolute))
                {
                    _logger.LogWarning("PartyIdType should be a valid URI: {PartyIdType}", partyIdType);
                    // No invalidamos por esto en Generic, solo advertimos
                }
            }

            _logger.LogDebug("PartyId format validation (Generic): {PartyId} -> {IsValid}", partyId, isValid);
            return Task.FromResult(isValid);
        }

        /// <summary>
        /// Verifica si un algoritmo de firma es soportado
        /// </summary>
        public bool IsSupportedSignatureAlgorithm(string algorithm)
        {
            return SupportedSignatureAlgorithms.Contains(algorithm);
        }

        /// <summary>
        /// Verifica si un algoritmo de cifrado es soportado
        /// </summary>
        public bool IsSupportedEncryptionAlgorithm(string algorithm)
        {
            return SupportedEncryptionAlgorithms.Contains(algorithm);
        }

        /// <summary>
        /// Obtiene la lista de algoritmos de firma soportados
        /// </summary>
        public IReadOnlyCollection<string> GetSupportedSignatureAlgorithms()
        {
            return SupportedSignatureAlgorithms.ToList().AsReadOnly();
        }

        /// <summary>
        /// Obtiene la lista de algoritmos de cifrado soportados
        /// </summary>
        public IReadOnlyCollection<string> GetSupportedEncryptionAlgorithms()
        {
            return SupportedEncryptionAlgorithms.ToList().AsReadOnly();
        }
    }
}
