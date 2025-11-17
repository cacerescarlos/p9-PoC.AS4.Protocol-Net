namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models;

public class CertificateInfo
{
    public string Subject { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Thumbprint { get; set; } = string.Empty;
    public DateTime NotBefore { get; set; }
    public DateTime NotAfter { get; set; }
    public DateTime ValidFrom { get; set; }
    public DateTime ValidTo { get; set; }
    public int DaysUntilExpiration { get; set; }
    public string SerialNumber { get; set; } = string.Empty;
    public bool HasPrivateKey { get; set; }
    public string? SignatureAlgorithm { get; set; }
    public int KeySize { get; set; }
    public List<string> KeyUsages { get; set; } = new();
    public List<string> EnhancedKeyUsages { get; set; } = new();
}
