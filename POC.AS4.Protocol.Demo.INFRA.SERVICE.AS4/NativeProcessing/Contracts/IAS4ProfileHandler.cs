using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models.Enums;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models.Enums;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Contracts;

public interface IAS4ProfileHandler
{
    string ProfileName { get; }
    string ProfileVersion { get; }
    Task<bool> SupportsProcessIdAsync(string processId);
    Task<bool> SupportsDocumentTypeAsync(string documentType);
    Task<AS4ValidationResult> ValidateMessageAsync(AS4Message message, CancellationToken cancellationToken = default);
    Task<AS4SecurityConfig> GetSecurityConfigAsync(CancellationToken cancellationToken = default);
}
