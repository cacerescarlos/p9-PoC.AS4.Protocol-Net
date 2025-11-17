using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models.Enums;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models;

public class MessageSearchCriteria
{
    public string? MessageId { get; set; }
    public string? ConversationId { get; set; }
    public string? PartyId { get; set; }
    public AS4MessageType? MessageType { get; set; }
    public string? Service { get; set; }
    public MessageStatus? Status { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int? Skip { get; set; }
    public int? MaxResults { get; set; }
}
