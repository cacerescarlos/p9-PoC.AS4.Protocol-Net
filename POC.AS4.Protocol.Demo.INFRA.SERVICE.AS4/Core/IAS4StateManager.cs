using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Models;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Core;

public interface IAS4StateManager
{
    bool IsValidTransition(MessageStatus fromStatus, MessageStatus toStatus);
    Task<AS4StateTransitionResult> TransitionAsync(string messageId, MessageStatus toStatus, string? reason = null, CancellationToken cancellationToken = default);
    Task<MessageStatus?> GetCurrentStatusAsync(string messageId, CancellationToken cancellationToken = default);
    Task<List<AS4StateTransition>> GetStateHistoryAsync(string messageId, CancellationToken cancellationToken = default);
    Task<bool> ShouldRetryAsync(string messageId, int maxRetries = 3, CancellationToken cancellationToken = default);
    Task<List<string>> GetMessageIdsByStatusAsync(MessageStatus status, CancellationToken cancellationToken = default);
}
