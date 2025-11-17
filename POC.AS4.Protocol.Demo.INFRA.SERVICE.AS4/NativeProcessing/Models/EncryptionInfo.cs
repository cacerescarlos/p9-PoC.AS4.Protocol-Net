namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models;

public class EncryptionInfo
{
    public bool IsEncrypted { get; set; }
    public string? Algorithm { get; set; }
    public string? KeyWrapAlgorithm { get; set; }
    public List<string> Recipients { get; set; } = new();
    public string? EncryptionAlgorithm { get; set; }
    public List<string> RecipientIdentifiers { get; set; } = new();
}
