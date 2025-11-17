using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Configuration.Settings;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Configuration.DependencyInjection;

/// <summary>
/// Punto de entrada unificado para registrar todos los servicios de AS4 Infrastructure.
/// Combina NativeProcessing y ProxyMode según la configuración.
/// </summary>
public static class AS4InfrastructureExtensions
{
    /// <summary>
    /// Registra todos los servicios de AS4 (NativeProcessing + ProxyMode).
    /// </summary>
    public static IServiceCollection AddAS4Infrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Configuración centralizada
        services.Configure<AS4Settings>(configuration.GetSection(AS4Settings.SectionName));

        // Registrar módulos por Bounded Context
        services.AddNativeProcessingServices(configuration);
        services.AddProxyModeServices(configuration);

        return services;
    }

    /// <summary>
    /// Registra solo los servicios de NativeProcessing.
    /// </summary>
    public static IServiceCollection AddAS4NativeProcessing(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        services.Configure<AS4Settings>(configuration.GetSection(AS4Settings.SectionName));
        services.AddNativeProcessingServices(configuration);
        return services;
    }

    /// <summary>
    /// Registra solo los servicios de ProxyMode.
    /// </summary>
    public static IServiceCollection AddAS4ProxyMode(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        services.Configure<AS4Settings>(configuration.GetSection(AS4Settings.SectionName));
        services.AddProxyModeServices(configuration);
        return services;
    }
}
