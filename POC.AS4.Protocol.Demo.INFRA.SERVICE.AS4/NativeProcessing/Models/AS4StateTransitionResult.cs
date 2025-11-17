using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models.Enums;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models;

public class AS4StateTransitionResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public MessageStatus? OldStatus { get; set; }
    public MessageStatus? NewStatus { get; set; }
    
    public static AS4StateTransitionResult Failure(string errorMessage) => new() { Success = false, ErrorMessage = errorMessage };
    
    public static AS4StateTransitionResult Failure(string messageId, MessageStatus? oldStatus, MessageStatus? newStatus, string? additionalContext) => 
        new() { Success = false, ErrorMessage = $"MessageId: {messageId}, Context: {additionalContext}", OldStatus = oldStatus, NewStatus = newStatus };
}
