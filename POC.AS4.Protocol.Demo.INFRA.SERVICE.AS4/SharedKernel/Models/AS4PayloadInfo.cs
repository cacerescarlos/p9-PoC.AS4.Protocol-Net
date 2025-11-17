namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models;

public class AS4PayloadInfo
{
    public string PartId { get; set; } = string.Empty;
    public string ContentId { get; set; } = string.Empty;
    public string MimeType { get; set; } = string.Empty;
    public byte[] Content { get; set; } = Array.Empty<byte>();
    public Dictionary<string, string> Properties { get; set; } = new();
}
