using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models.Enums;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models;

public class MessageState
{
    public string MessageId { get; set; } = string.Empty;
    public MessageStatus Status { get; set; }
    public DateTime Timestamp { get; set; }
    public string? Reason { get; set; }
}
