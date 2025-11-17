namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models;

public class AS4Receipt
{
    public string MessageId { get; set; } = string.Empty;
    public string RefToMessageId { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public byte[] ReceiptContent { get; set; } = Array.Empty<byte>();
    public bool IsNonRepudiation { get; set; }
}
