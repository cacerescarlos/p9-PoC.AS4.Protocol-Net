using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models.Enums;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models.Enums;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Contracts;

public interface IAS4MessageProcessor
{
    Task<AS4ProcessingResult> ProcessInboundMessageAsync(byte[] messageContent, string? contentType, CancellationToken cancellationToken = default);
    Task<AS4ProcessingResult> ProcessOutboundMessageAsync(AS4Message message, CancellationToken cancellationToken = default);
    Task<AS4Message?> ParseAS4MessageAsync(byte[] content, string? contentType, CancellationToken cancellationToken = default);
    Task<bool> ValidateMessageStructureAsync(AS4Message message, CancellationToken cancellationToken = default);
    Task<AS4Receipt> GenerateReceiptAsync(AS4Message originalMessage, CancellationToken cancellationToken = default);
}
