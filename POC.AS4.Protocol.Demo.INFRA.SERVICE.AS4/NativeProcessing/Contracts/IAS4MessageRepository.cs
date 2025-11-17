using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models.Enums;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models.Enums;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Contracts;

public interface IAS4MessageRepository
{
    Task<string> SaveMessageAsync(AS4Message message, MessageStatus status = MessageStatus.Draft, CancellationToken cancellationToken = default);
    Task<AS4StoredMessage?> GetMessageAsync(string messageId, CancellationToken cancellationToken = default);
    Task<bool> UpdateMessageStatusAsync(string messageId, MessageStatus newStatus, string? reason = null, CancellationToken cancellationToken = default);
    Task<string> SaveReceiptAsync(AS4Receipt receipt, CancellationToken cancellationToken = default);
    Task<AS4Receipt?> GetReceiptAsync(string refToMessageId, CancellationToken cancellationToken = default);
    Task<List<AS4MessageInfo>> SearchMessagesAsync(MessageSearchCriteria criteria, CancellationToken cancellationToken = default);
    Task<bool> MessageExistsAsync(string messageId, CancellationToken cancellationToken = default);
    Task<AS4MessageStats> GetStatsAsync(DateTime fromDate, DateTime toDate, CancellationToken cancellationToken = default);
    Task<int> CleanupOldMessagesAsync(TimeSpan maxAge, CancellationToken cancellationToken = default);
}
