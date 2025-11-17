using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Configuration.Settings;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Contracts;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Parsing;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Processing;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Profiles;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Security;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Storage;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Configuration.DependencyInjection;

/// <summary>
/// Módulo de Dependency Injection para el Bounded Context de NativeProcessing.
/// Registra todos los servicios relacionados con procesamiento nativo AS4.
/// </summary>
public static class NativeProcessingModule
{
    public static IServiceCollection AddNativeProcessingServices(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        // Core Services (Parsing, Processing, Security)
        services.AddScoped<IAS4MessageParser, AS4MessageParser>();
        services.AddScoped<IAS4MessageProcessor, AS4MessageProcessor>();
        services.AddScoped<IAS4SecurityHandler, AS4SecurityHandler>();
        
        // Storage Services (Mock en memoria)
        // TODO: Reemplazar con implementación persistente en producción
        services.AddSingleton<IAS4MessageRepository, AS4MessageRepository>();
        services.AddScoped<IAS4StateManager, AS4StateManager>();

        // Security Services (Certificados, Firmas, Cifrado)
        services.AddSingleton<IAS4CertificateManager, AS4CertificateManager>();
        services.AddScoped<IAS4SignatureHandler, AS4SignatureHandler>();
        services.AddScoped<IAS4EncryptionHandler, AS4EncryptionHandler>();

        // Profile Handlers
        services.AddScoped<IAS4ProfileHandler, PeppolProfileHandler>();
        services.AddScoped<IAS4ProfileHandler, eDeliveryProfileHandler>();
        services.AddScoped<IAS4ProfileHandler, GenericAS4ProfileHandler>();

        // Profile Handler Factory
        services.AddScoped<IAS4ProfileHandlerFactory, AS4ProfileHandlerFactory>();

        return services;
    }
}

/// <summary>
/// Factory para seleccionar el handler de perfil AS4 apropiado según el mensaje.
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
                _logger.LogError(ex, "Error checking profile handler {Handler}", handler.ProfileName);
            }
        }

        _logger.LogWarning("No profile handler found for ProcessId {ProcessId} or DocumentType {DocumentType}",
            processId, documentType);
        
        return _handlers.FirstOrDefault(h => h.ProfileName == "Generic");
    }

    public async Task<IAS4ProfileHandler?> GetHandlerAsync(AS4Message message)
    {
        var processId = message.CollaborationInfo?.Service;
        var documentType = message.CollaborationInfo?.Action;
        return await GetHandlerAsync(processId, documentType);
    }
}
