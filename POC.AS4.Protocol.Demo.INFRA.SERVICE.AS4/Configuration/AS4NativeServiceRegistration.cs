using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Core;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Native.Parsing;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Native.Processing;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Native.Profiles;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Native.Security;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Native.Storage;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Configuration
{
    /// <summary>
    /// Registra los servicios de procesamiento nativo AS4 (Fase 2)
    /// Incluye parsers, processors, security handlers y profile handlers
    /// </summary>
    public static class AS4NativeServiceRegistration
    {
        public static IServiceCollection AddAS4NativeProcessing(
            this IServiceCollection services, 
            IConfiguration configuration)
        {
            // Configuración
            services.Configure<AS4Settings>(configuration.GetSection(AS4Settings.SectionName));

            // Core Native Services (Scoped para lifecycle por request)
            services.AddScoped<IAS4MessageParser, AS4MessageParser>();
            services.AddScoped<IAS4MessageProcessor, AS4MessageProcessor>();
            services.AddScoped<IAS4SecurityHandler, AS4SecurityHandler>();
            
            // Storage Services (Mock en memoria - reemplazar en producción)
            services.AddSingleton<IAS4MessageRepository, AS4MessageRepository>(); // Singleton para mantener estado en memoria
            services.AddScoped<IAS4StateManager, AS4StateManager>();

            // Security Advanced Services (Certificados, Firmas, Cifrado)
            services.AddSingleton<IAS4CertificateManager, AS4CertificateManager>(); // Singleton para cache de certificados
            services.AddScoped<IAS4SignatureHandler, AS4SignatureHandler>();
            services.AddScoped<IAS4EncryptionHandler, AS4EncryptionHandler>();

            // Profile Handlers (Registrar todos los perfiles disponibles)
            services.AddScoped<IAS4ProfileHandler, PeppolProfileHandler>();
            services.AddScoped<IAS4ProfileHandler, eDeliveryProfileHandler>();
            services.AddScoped<IAS4ProfileHandler, GenericAS4ProfileHandler>();

            // Factory para seleccionar profile handler según el mensaje
            services.AddScoped<IAS4ProfileHandlerFactory, AS4ProfileHandlerFactory>();

            return services;
        }
    }

    /// <summary>
    /// Factory para seleccionar el handler de perfil AS4 apropiado
    /// basado en el contenido del mensaje (ProcessId, DocumentType)
    /// </summary>
    public interface IAS4ProfileHandlerFactory
    {
        Task<IAS4ProfileHandler?> GetHandlerAsync(string? processId, string? documentType);
        Task<IAS4ProfileHandler?> GetHandlerAsync(AS4Message message);
    }

    public class AS4ProfileHandlerFactory : IAS4ProfileHandlerFactory
    {
        private readonly IEnumerable<IAS4ProfileHandler> _handlers;
        private readonly ILogger<AS4ProfileHandlerFactory> _logger;

        public AS4ProfileHandlerFactory(
            IEnumerable<IAS4ProfileHandler> handlers, 
            ILogger<AS4ProfileHandlerFactory> logger)
        {
            _handlers = handlers ?? throw new ArgumentNullException(nameof(handlers));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<IAS4ProfileHandler?> GetHandlerAsync(string? processId, string? documentType)
        {
            if (string.IsNullOrEmpty(processId) && string.IsNullOrEmpty(documentType))
            {
                _logger.LogWarning("No processId or documentType provided for profile selection");
                return null;
            }

            foreach (var handler in _handlers)
            {
                try
                {
                    if (!string.IsNullOrEmpty(processId) && await handler.SupportsProcessIdAsync(processId))
                    {
                        _logger.LogDebug("Selected profile handler {Handler} for ProcessId {ProcessId}",
                            handler.ProfileName, processId);
                        return handler;
                    }

                    if (!string.IsNullOrEmpty(documentType) && await handler.SupportsDocumentTypeAsync(documentType))
                    {
                        _logger.LogDebug("Selected profile handler {Handler} for DocumentType {DocumentType}",
                            handler.ProfileName, documentType);
                        return handler;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error checking profile handler {Handler}", handler.ProfileName);
                }
            }

            _logger.LogWarning("No profile handler found for ProcessId {ProcessId}, DocumentType {DocumentType}",
                processId, documentType);
            return null;
        }

        public async Task<IAS4ProfileHandler?> GetHandlerAsync(AS4Message message)
        {
            if (message == null)
                throw new ArgumentNullException(nameof(message));

            var processId = message.CollaborationInfo?.Service;
            
            // Buscar DocumentType en las propiedades del mensaje
            string? documentType = null;
            if (message.Properties.TryGetValue("DocumentType", out var docType1))
            {
                documentType = docType1;
            }
            else if (message.Properties.TryGetValue("ProcessInst", out var docType2))
            {
                documentType = docType2;
            }

            return await GetHandlerAsync(processId, documentType);
        }
    }
}
