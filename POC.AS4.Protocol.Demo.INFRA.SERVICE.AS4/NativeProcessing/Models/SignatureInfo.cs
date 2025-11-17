namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models;

public class SignatureInfo
{
    public bool IsValid { get; set; }
    public string? Algorithm { get; set; }
    public string? CertificateThumbprint { get; set; }
    public DateTime? SigningTime { get; set; }
}
