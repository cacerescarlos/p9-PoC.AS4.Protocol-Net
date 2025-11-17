using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models.Enums;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models.Enums;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Contracts;

public interface IAS4MessageParser
{
    Task<AS4Message?> ParseAsync(byte[] rawContent, string? contentType);
    Task<bool> IsValidAS4MessageAsync(byte[] content);
    Task<List<AS4PayloadInfo>> ExtractPayloadsAsync(byte[] content, string? contentType);
    Task<AS4SecurityInfo?> ExtractSecurityInfoAsync(byte[] content);
}
