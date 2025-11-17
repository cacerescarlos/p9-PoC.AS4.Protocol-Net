using System.Security.Cryptography.X509Certificates;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models;

public class SignatureVerificationResult
{
    public bool SignatureValid { get; set; }
    public bool CertificateValid { get; set; }
    public X509Certificate2? SignerCertificate { get; set; }
    public string? SignatureAlgorithm { get; set; }
    public List<string> Errors { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public bool IsValid { get; set; }
}
