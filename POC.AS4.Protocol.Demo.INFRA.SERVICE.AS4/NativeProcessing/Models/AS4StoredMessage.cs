using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models.Enums;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models;

public class AS4StoredMessage
{
    public string MessageId { get; set; } = string.Empty;
    public string? ConversationId { get; set; }
    public AS4Message Message { get; set; } = new();
    public MessageStatus Status { get; set; }
    public DateTime ReceivedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public DateTime? SentAt { get; set; }
    public DateTime? AcknowledgedAt { get; set; }
    public byte[] Content { get; set; } = Array.Empty<byte>();
    public string? ContentType { get; set; }
    public string? ErrorMessage { get; set; }
    public int RetryCount { get; set; }
    public string? ReceiptMessageId { get; set; }
    public Dictionary<string, string> Metadata { get; set; } = new();
}
