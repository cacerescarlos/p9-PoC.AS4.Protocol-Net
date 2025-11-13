using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Models;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Core;

public interface IAS4ProfileHandler
{
    string ProfileName { get; }
    string ProfileVersion { get; }
    Task<bool> SupportsProcessIdAsync(string processId);
    Task<bool> SupportsDocumentTypeAsync(string documentType);
    Task<AS4ValidationResult> ValidateMessageAsync(AS4Message message, CancellationToken cancellationToken = default);
    Task<AS4SecurityConfig> GetSecurityConfigAsync(CancellationToken cancellationToken = default);
}
