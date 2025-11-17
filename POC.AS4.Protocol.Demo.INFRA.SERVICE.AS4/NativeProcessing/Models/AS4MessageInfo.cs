using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models.Enums;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models;

public class AS4MessageInfo
{
    public string MessageId { get; set; } = string.Empty;
    public string? RefToMessageId { get; set; }
    public AS4MessageType MessageType { get; set; }
    public DateTime Timestamp { get; set; }
    public MessageStatus Status { get; set; }
    public string? From { get; set; }
    public string? To { get; set; }
    public string? FromPartyId { get; set; }
    public string? ToPartyId { get; set; }
    public string? Service { get; set; }
    public string? Action { get; set; }
    public string? ErrorMessage { get; set; }
    public int PayloadCount { get; set; }
    public long TotalSizeBytes { get; set; }
}
