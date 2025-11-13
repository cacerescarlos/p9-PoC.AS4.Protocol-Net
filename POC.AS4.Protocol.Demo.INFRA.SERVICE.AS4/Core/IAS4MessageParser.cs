using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Models;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Core;

public interface IAS4MessageParser
{
    Task<AS4Message?> ParseAsync(byte[] rawContent, string? contentType);
    Task<bool> IsValidAS4MessageAsync(byte[] content);
    Task<List<AS4PayloadInfo>> ExtractPayloadsAsync(byte[] content, string? contentType);
    Task<AS4SecurityInfo?> ExtractSecurityInfoAsync(byte[] content);
}
