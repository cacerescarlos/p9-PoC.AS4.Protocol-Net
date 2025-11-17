using System.Security.Cryptography.X509Certificates;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models;

public class CertificateValidationResult
{
    public bool IsValid { get; set; }
    public List<string> Errors { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public DateTime ValidFrom { get; set; }
    public DateTime ValidTo { get; set; }
    public DateTime? ExpirationDate { get; set; }
    public bool IsExpired { get; set; }
    public bool IsRevoked { get; set; }
    public X509ChainStatusFlags StatusFlags { get; set; }
    public string? RevocationReason { get; set; }
}
