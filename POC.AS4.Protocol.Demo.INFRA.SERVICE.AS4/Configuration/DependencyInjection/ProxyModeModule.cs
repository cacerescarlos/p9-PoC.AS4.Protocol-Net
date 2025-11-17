using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Configuration.Settings;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.ProxyMode.Contracts;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.ProxyMode;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.ProxyMode.Http;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Configuration.DependencyInjection;

/// <summary>
/// Módulo de Dependency Injection para el Bounded Context de ProxyMode.
/// Registra todos los servicios relacionados con el modo proxy/gateway AS4.
/// </summary>
public static class ProxyModeModule
{
    public static IServiceCollection AddProxyModeServices(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        // HTTP Client configurado para AS4
        services.AddHttpClient("AS4Client", client =>
        {
            client.DefaultRequestHeaders.Add("User-Agent", "AS4-Gateway/1.0");
            client.DefaultRequestHeaders.Add("Accept", "application/soap+xml, multipart/related, */*");
        })
        .ConfigurePrimaryHttpMessageHandler<AS4HttpClientHandler>();

        // HTTP Services
        services.AddScoped<AS4HttpClientHandler>();
        services.AddScoped<AS4HttpClientService>();
        
        // Proxy Service
        services.AddScoped<IAS4ProxyService, AS4ProxyService>();

        return services;
    }
}

/// <summary>
/// Handler personalizado para HttpClient con configuración AS4.
/// </summary>
public class AS4HttpClientHandler : HttpClientHandler
{
    private readonly AS4Settings _settings;

    public AS4HttpClientHandler(IOptions<AS4Settings> settings)
    {
        _settings = settings.Value;

        ServerCertificateCustomValidationCallback = (sender, cert, chain, sslPolicyErrors) =>
            !_settings.Transport.ValidateSSL || sslPolicyErrors == System.Net.Security.SslPolicyErrors.None;
        
        UseDefaultCredentials = false;
        UseCookies = false;
        UseProxy = _settings.Transport.UseProxy;
    }
}
