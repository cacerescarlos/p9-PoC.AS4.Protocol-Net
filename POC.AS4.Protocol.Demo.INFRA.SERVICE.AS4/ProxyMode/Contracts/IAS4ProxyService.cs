using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.ProxyMode.Models;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.ProxyMode.Contracts;

/// <summary>
/// Interface para el servicio proxy que delega el procesamiento AS4 a un backend externo.
/// Útil para integración con soluciones AS4 existentes (Holodeck B2B, Domibus, etc.).
/// </summary>
public interface IAS4ProxyService
{
    Task<AS4SendResponse> SendMessageAsync(AS4SendRequest request, CancellationToken cancellationToken = default);
    Task<AS4ProxyResponse> ReceiveMessageAsync(AS4ProxyRequest request, CancellationToken cancellationToken = default);
    Task<AS4ProxyResponse> ExtractMessageAsync(AS4ProxyRequest request, CancellationToken cancellationToken = default);
    Task<AS4HealthResponse> HealthCheckAsync(CancellationToken cancellationToken = default);
}
