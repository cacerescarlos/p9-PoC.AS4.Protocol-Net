using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models.Enums;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models;

public class AS4MessageStats
{
    public int TotalMessages { get; set; }
    public int SuccessfulMessages { get; set; }
    public int FailedMessages { get; set; }
    public int PendingMessages { get; set; }
    public Dictionary<AS4MessageType, int> MessagesByType { get; set; } = new();
    public Dictionary<MessageStatus, int> MessagesByStatus { get; set; } = new();
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public double AverageProcessingTimeMs { get; set; }
}
