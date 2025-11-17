using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models.Enums;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models;

public class AS4Message
{
    public string MessageId { get; set; } = string.Empty;
    public string RefToMessageId { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public AS4MessageType MessageType { get; set; }

    public AS4PartyInfo? From { get; set; }
    public AS4PartyInfo? To { get; set; }
    public AS4CollaborationInfo? CollaborationInfo { get; set; }

    public List<AS4PayloadInfo> Payloads { get; set; } = new();
    public Dictionary<string, string> Properties { get; set; } = new();

    public byte[] RawContent { get; set; } = Array.Empty<byte>();
    public string? ContentType { get; set; }

    public AS4SecurityInfo? SecurityInfo { get; set; }
}
