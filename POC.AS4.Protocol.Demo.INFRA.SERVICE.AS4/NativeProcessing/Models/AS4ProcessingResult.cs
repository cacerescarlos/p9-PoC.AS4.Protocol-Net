namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models;

public class AS4ProcessingResult
{
    public bool IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }
    public AS4Message? ProcessedMessage { get; set; }
    public AS4Receipt? GeneratedReceipt { get; set; }
    public List<string> ValidationErrors { get; set; } = new();
}
