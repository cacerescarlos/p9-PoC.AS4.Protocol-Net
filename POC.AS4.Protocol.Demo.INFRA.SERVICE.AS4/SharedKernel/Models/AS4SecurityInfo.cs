namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models;

public class AS4SecurityInfo
{
    public bool IsSigned { get; set; }
    public bool IsEncrypted { get; set; }
    public string? SignatureAlgorithm { get; set; }
    public string? EncryptionAlgorithm { get; set; }
    public DateTime? TimestampCreated { get; set; }
    public DateTime? TimestampExpires { get; set; }
    public string? CertificateThumbprint { get; set; }
}
